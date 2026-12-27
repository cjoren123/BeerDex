using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Scripting;

/// <summary>
/// Brug tussen Flutter en Unity (zoals MatchMakerBridge in workshop 3).
/// Hangt aan het GameObject "FlutterBridge": Flutter roept de methodes aan met sendToUnity("FlutterBridge", ...).
///
/// Flutter -> Unity: RequestReady, LoadBeers, StartCatch, CommitSave, CancelSave, ClearSession
/// Unity -> Flutter: ready, tracking, save, saved, status, catch, error
///
/// Unity schrijft zelf naar Firestore (REST :commit). Voor elke schrijfactie vraagt Unity met "save"
/// een vers ID-token aan Flutter; Flutter antwoordt met CommitSave (of CancelSave).
/// </summary>
[Preserve]
public class BeerDexBridge : MonoBehaviour
{
    class BeerStatus
    {
        public bool favorite;
        public int rating;
        public bool caught;
        public bool escaped;   // vangspel verloren sinds de laatste scan (niet in Firestore)
    }

    class PendingWrite
    {
        public string id;
        public string beerId;
        public string field;      // favorite, rating, caught of scan
        public JObject value;     // Firestore-waarde (leeg bij scan)
        public string valueText;  // voor het bericht "saved" naar Flutter
        public Action undo;       // lokale wijziging terugdraaien als opslaan mislukt
    }

    string sessionId = "", projectId = "", uid = "";
    readonly Dictionary<string, BeerStatus> statuses = new Dictionary<string, BeerStatus>();
    readonly Queue<PendingWrite> queue = new Queue<PendingWrite>();
    PendingWrite current;
    bool waitingForToken;
    float tokenDeadline;
    bool editorTest;

    BeerDatabase database;
    ScanManager scanManager;
    CatchGame catchGame;

    public bool IsReady { get; private set; }

    void Awake()
    {
        database = GetComponent<BeerDatabase>();
        scanManager = GetComponent<ScanManager>();
        catchGame = GetComponent<CatchGame>();
    }

    // Package Name van de losse Unity-testapp. In de Flutter-app is dat be.thomasmore.beerdex.
    const string TestAppId = "com.beerdex.app";

    void Start()
    {
        // In de editor en in de losse testapp (Build And Run) is er geen Flutter:
        // na 1 seconde laden we de testdata uit Resources/beers.json.
        if (Application.isEditor || Application.identifier == TestAppId) Invoke(nameof(StartEditorTest), 1f);
    }

    void StartEditorTest()
    {
        if (IsReady) return;
        editorTest = true;
        sessionId = "editor";
        projectId = uid = "editor";
        database.LoadEditorTestData();
        LoadTestData();
        if (!Application.isEditor) Screen.orientation = ScreenOrientation.Portrait;
        gameObject.AddComponent<BeerDexScreen>().Init(database, this);
        IsReady = true;
        scanManager.SetScanning(true);
        Debug.Log("BeerDex editor-test: " + database.Count + " bieren geladen. "
            + "Toets 1-9 = scan een bier, C = vangspel starten. Opslaan gebeurt alleen lokaal.");
    }

    // ------------------------------------------------------------------ testdata bewaren (zonder Flutter)

    // In de Flutter-app staat dit in Firestore. De testapp heeft geen login, dus daar bewaren we het
    // op de gsm zelf met PlayerPrefs, zodat je vangsten en sterren er nog zijn als je de app heropent.
    const string TestDataKey = "beerdex_testdata";

    void LoadTestData()
    {
        statuses.Clear();
        string json = PlayerPrefs.GetString(TestDataKey, "");
        if (json == "") return;
        foreach (var pair in JObject.Parse(json))
        {
            statuses[pair.Key] = new BeerStatus {
                favorite = (bool)pair.Value["favorite"],
                rating = (int)pair.Value["rating"],
                caught = (bool)pair.Value["caught"]
            };
        }
    }

    void SaveTestData()
    {
        var data = new JObject();
        foreach (var pair in statuses)
        {
            data[pair.Key] = new JObject {
                ["favorite"] = pair.Value.favorite, ["rating"] = pair.Value.rating, ["caught"] = pair.Value.caught
            };
        }
        PlayerPrefs.SetString(TestDataKey, data.ToString(Newtonsoft.Json.Formatting.None));
        PlayerPrefs.Save();
    }

    public void ClearTestData()
    {
        if (!editorTest) return;
        statuses.Clear();
        PlayerPrefs.DeleteKey(TestDataKey);
        scanManager.RefreshCard();
    }

    // ------------------------------------------------------------------ berichten naar Flutter

    void Emit(string type, string message = "", string beerId = "",
        string writeId = "", string field = "", string value = "")
    {
        string json = new JObject {
            ["type"] = type, ["sessionId"] = sessionId, ["message"] = message,
            ["beerId"] = beerId, ["writeId"] = writeId, ["field"] = field, ["value"] = value
        }.ToString(Newtonsoft.Json.Formatting.None);
#if UNITY_EDITOR
        Debug.Log(json); // Uitgaande berichten bevatten nooit een token.
#else
        if (editorTest) Debug.Log(json);   // losse testapp: geen Flutter om naar te sturen
        else SendToFlutter.Send(json);
#endif
    }

    public void Status(string message) { Emit("status", message); }

    public void BeerFound(Beer beer) { Emit("tracking", beer.name, beer.id); }

    public void BeerLost() { Emit("tracking", "Richt je camera op het etiket", ""); }

    public void CatchStarted(Beer beer, int caps)
    {
        Emit("catch", "Veeg omhoog om de dop te gooien! (" + caps + " doppen)", beer.id, value: "started");
    }

    public void CatchEnded(Beer beer, bool caught)
    {
        if (!caught) Get(beer.id).escaped = true;
        Emit("catch", caught ? beer.name + " is gevangen!" : beer.name + " is ontsnapt...",
            beer.id, value: caught ? "caught" : "escaped");
    }

    // ------------------------------------------------------------------ berichten van Flutter

    static bool ValidSegment(string value)
    {
        return Regex.IsMatch(value ?? "", @"^[A-Za-z0-9_-]{1,128}$");
    }

    [Preserve]
    public void RequestReady(string newSession)
    {
        if (sessionId != newSession)
        {
            ResetExperience();
            sessionId = newSession;
        }
        Emit("ready");
    }

    [Preserve]
    public void LoadBeers(string json)
    {
        // Nooit binnenkomende JSON loggen.
        var data = JObject.Parse(json);
        if ((string)data["sessionId"] != sessionId || IsReady) return;
        string project = (string)data["projectId"];
        string user = (string)data["uid"];
        var beers = data["beers"] as JArray;
        if (!ValidSegment(project) || !ValidSegment(user) || beers == null)
        {
            Fail("Ongeldig bericht LoadBeers.");
            return;
        }

        var list = new List<Beer>();
        foreach (JObject item in beers)
        {
            if (!ValidSegment((string)item["id"])) { Fail("Ongeldig bier-id."); return; }
            list.Add(item.ToObject<Beer>());
        }

        statuses.Clear();
        if (data["statuses"] is JObject statusData)
        {
            foreach (var pair in statusData)
            {
                var s = pair.Value as JObject;
                if (s == null) continue;
                statuses[pair.Key] = new BeerStatus {
                    favorite = (bool?)s["favorite"] ?? false,
                    rating = (int?)s["rating"] ?? 0,
                    caught = (bool?)s["caught"] ?? false
                };
            }
        }

        projectId = project;
        uid = user;
        database.SetBeers(list);
        IsReady = true;
        editorTest = false;
        scanManager.SetScanning(true);
        Status("Richt je camera op het etiket van een flesje");
    }

    [Preserve]
    public void StartCatch(string json)
    {
        var data = JObject.Parse(json);
        if ((string)data["sessionId"] != sessionId) return;
        StartCatchGame();
    }

    // Ook opgeroepen door de knop "Vang dit bier!" op het AR-kaartje
    public void StartCatchGame()
    {
        if (catchGame.IsPlaying) return;
        if (scanManager.CurrentTarget == null || scanManager.CurrentBeer == null)
        {
            Status("Scan eerst een flesje");
            return;
        }
        string beerId = scanManager.CurrentBeer.id;
        if (!CanCatch(beerId))
        {
            Status(IsCaught(beerId) ? "Dit bier heb je al gevangen" : "Ontsnapt! Scan het flesje opnieuw");
            return;
        }
        catchGame.StartGame(scanManager.CurrentTarget, scanManager.CurrentBeer);
    }

    [Preserve]
    public void CommitSave(string json)
    {
        var data = JObject.Parse(json);
        if (!waitingForToken || current == null || (string)data["sessionId"] != sessionId
            || (string)data["writeId"] != current.id) return;
        string token = (string)data["idToken"];
        if (string.IsNullOrWhiteSpace(token)) { WriteFailed("Meld je opnieuw aan."); return; }

        waitingForToken = false;
        StartCoroutine(FirestoreRest.Commit(projectId, token, BuildWrite(current),
            WriteSucceeded, WriteFailed));
    }

    [Preserve]
    public void CancelSave(string json)
    {
        var data = JObject.Parse(json);
        if (waitingForToken && current != null && (string)data["sessionId"] == sessionId
            && (string)data["writeId"] == current.id)
            WriteFailed("Geen Firebase-token gekregen. Controleer je verbinding en login.");
    }

    [Preserve]
    public void ClearSession(string expectedSession)
    {
        if (expectedSession != sessionId) return;
        ResetExperience();
        sessionId = "";
    }

    // ------------------------------------------------------------------ status per bier (voor het AR-kaartje)

    BeerStatus Get(string beerId)
    {
        BeerStatus s;
        if (!statuses.TryGetValue(beerId, out s))
        {
            s = new BeerStatus();
            statuses[beerId] = s;
        }
        return s;
    }

    public bool IsFavorite(string beerId) { return Get(beerId).favorite; }
    public int GetScore(string beerId) { return Get(beerId).rating; }
    public bool IsCaught(string beerId) { return Get(beerId).caught; }

    public void NewCatchChance(string beerId) { Get(beerId).escaped = false; }

    // Eén poging per scan: niet meer als het gevangen of ontsnapt is
    public bool CanCatch(string beerId) { return !Get(beerId).caught && !Get(beerId).escaped; }

    public void ToggleFavorite(string beerId)
    {
        var s = Get(beerId);
        bool old = s.favorite;
        s.favorite = !old;
        Enqueue(beerId, "favorite", FirestoreRest.Bool(s.favorite), s.favorite ? "true" : "false",
            () => s.favorite = old);
    }

    // 0 = score weggehaald
    public void SetScore(string beerId, int score)
    {
        var s = Get(beerId);
        int old = s.rating;
        s.rating = Mathf.Clamp(score, 0, 5);
        Enqueue(beerId, "rating", FirestoreRest.Int(s.rating), s.rating.ToString(),
            () => s.rating = old);
    }

    public void AddCaught(string beerId)
    {
        var s = Get(beerId);
        bool old = s.caught;
        s.caught = true;
        Enqueue(beerId, "caught", FirestoreRest.Bool(true), "true", () => s.caught = old);
    }

    public void AddScan(string beerId)
    {
        Enqueue(beerId, "scan", null, "", null);
    }

    // ------------------------------------------------------------------ schrijfwachtrij

    void Enqueue(string beerId, string field, JObject value, string valueText, Action undo)
    {
        queue.Enqueue(new PendingWrite {
            id = Guid.NewGuid().ToString("N"), beerId = beerId, field = field,
            value = value, valueText = valueText, undo = undo
        });
        ProcessQueue();
    }

    void ProcessQueue()
    {
        if (current != null || queue.Count == 0) return;
        current = queue.Dequeue();

        if (editorTest)
        {
            Debug.Log("Editor-test: zou opslaan: " + current.field + " = " + current.valueText + " voor " + current.beerId);
            SaveTestData();
            WriteSucceeded();
            return;
        }

        waitingForToken = true;
        tokenDeadline = Time.realtimeSinceStartup + 30;
        Emit("save", writeId: current.id, beerId: current.beerId, field: current.field);
    }

    JObject BuildWrite(PendingWrite write)
    {
        if (write.field == "scan")
            return FirestoreRest.ScanWrite(projectId, uid, write.id, write.beerId);
        return FirestoreRest.UserBeerWrite(projectId, uid, write.beerId, write.field, write.value);
    }

    void WriteSucceeded()
    {
        var done = current;
        current = null;
        waitingForToken = false;
        Emit("saved", beerId: done.beerId, writeId: done.id, field: done.field, value: done.valueText);
        ProcessQueue();
    }

    void WriteFailed(string message)
    {
        var failed = current;
        current = null;
        waitingForToken = false;
        if (failed != null && failed.undo != null)
        {
            failed.undo();
            scanManager.RefreshCard();
        }
        Fail(message);
        ProcessQueue();
    }

    void Fail(string message)
    {
        Emit("error", message);
    }

    void Update()
    {
        if (waitingForToken && Time.realtimeSinceStartup > tokenDeadline)
            WriteFailed("Login-aanvraag duurde te lang. Probeer opnieuw.");

#if UNITY_EDITOR
        // Testen zonder gsm: 1-9 = scan het zoveelste bier, C = vangspel starten.
        if (!IsReady || Keyboard.current == null) return;
        for (int i = 0; i < 9; i++)
        {
            if (!Keyboard.current[Key.Digit1 + i].wasPressedThisFrame) continue;
            var beers = database.GetAllBeers();
            if (i < beers.Count) scanManager.SimulateScan(beers[i].id);
        }
        if (Keyboard.current.cKey.wasPressedThisFrame) StartCatchGame();
#endif
    }

    void ResetExperience()
    {
        StopAllCoroutines();
        CancelInvoke();
        if (catchGame != null) catchGame.StopGame(false);
        if (scanManager != null) scanManager.SetScanning(false);
        if (database != null) database.Clear();
        statuses.Clear();
        queue.Clear();
        current = null;
        waitingForToken = false;
        IsReady = false;
        editorTest = false;
        projectId = uid = "";
    }
}
