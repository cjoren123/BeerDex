using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Alle schermen van BeerDex op één Canvas (Screen Space Overlay):
/// Login/registratie, Home, AR-scanner, Bierdetail, Mijn verzameling (BeerDex) en Profiel.
/// De schermen worden bij het opstarten in code opgebouwd met UIKit.
/// </summary>
public class AppUI : MonoBehaviour
{
    public enum Screen { Login, Home, Scanner, Detail, Collection, Profile }

    private BeerDatabase database;
    private UserDataManager userData;
    private ScanManager scanManager;
    private CatchGame catchGame;
    private SoundEffects sounds;

    private RectTransform safeArea;
    private Dictionary<Screen, GameObject> screens = new Dictionary<Screen, GameObject>();
    private Screen current = Screen.Login;
    private Screen beforeDetail = Screen.Home;

    // Login
    private bool registerMode;
    private InputField usernameField, passwordField, birthDateField;
    private Text loginError;
    private Button loginButton, loginTab, registerTab;
    private GameObject birthDateRow;

    // Inhoud die telkens opnieuw opgebouwd wordt
    private RectTransform homeContent, detailContent, collectionContent, profileContent;
    private ScrollRect homeScroll, detailScroll, collectionScroll, profileScroll;
    private Text detailTitle;

    // Scanner
    private GameObject scanHint, foundPanel, catchHud, resultPopup;
    private Text foundName, foundInfo, catchMessage, catchCaps, resultTitle, resultText;
    private Button catchButton;
    private Beer resultBeer;

    // Navigatie onderaan
    private GameObject navBar;
    private Dictionary<Screen, Image> navButtons = new Dictionary<Screen, Image>();

    // Toast-melding
    private GameObject toast;
    private Text toastText;
    private Coroutine toastRoutine;

    // Filters van de verzameling
    private int styleFilter = -1;      // -1 = alle stijlen
    private int breweryFilter = -1;    // -1 = alle brouwerijen

    private Beer detailBeer;

    void Start()
    {
        database = FindFirstObjectByType<BeerDatabase>();
        userData = FindFirstObjectByType<UserDataManager>();
        scanManager = FindFirstObjectByType<ScanManager>();
        catchGame = FindFirstObjectByType<CatchGame>();
        sounds = FindFirstObjectByType<SoundEffects>();

        Application.targetFrameRate = 60;
        EnsureEventSystem();
        BuildCanvas();
        BuildLogin();
        BuildHome();
        BuildScanner();
        BuildDetail();
        BuildCollection();
        BuildProfile();
        BuildNavBar();
        BuildToast();

        if (userData.TryAutoLogin()) ShowScreen(Screen.Home);
        else ShowScreen(Screen.Login);
    }

    void Update()
    {
        // Terugknop van Android (komt binnen als Escape)
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) GoBack();
        ApplySafeArea();
    }

    // ================================================================== basis

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private void BuildCanvas()
    {
        Canvas canvas = gameObject.GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        if (gameObject.GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

        safeArea = UIKit.Rect(transform, "SafeArea");
        UIKit.Stretch(safeArea);
    }

    private Rect lastSafeArea;
    private void ApplySafeArea()
    {
        Rect area = UnityEngine.Screen.safeArea;
        if (area == lastSafeArea || UnityEngine.Screen.width == 0) return;
        lastSafeArea = area;
        safeArea.anchorMin = new Vector2(area.xMin / UnityEngine.Screen.width, area.yMin / UnityEngine.Screen.height);
        safeArea.anchorMax = new Vector2(area.xMax / UnityEngine.Screen.width, area.yMax / UnityEngine.Screen.height);
        safeArea.offsetMin = Vector2.zero;
        safeArea.offsetMax = Vector2.zero;
    }

    // Een scherm met een (optionele) achtergrondkleur, over het hele beeld
    private GameObject NewScreen(Screen s, bool opaque)
    {
        Image bg = UIKit.Panel(safeArea, s + "Screen", opaque ? UIKit.Background : new Color(0, 0, 0, 0));
        bg.raycastTarget = opaque;
        UIKit.Stretch(bg.rectTransform);
        screens[s] = bg.gameObject;
        return bg.gameObject;
    }

    // Titelbalk met optionele terugknop
    private Text Header(Transform screen, string title, bool backButton, float height = 150)
    {
        Image bar = UIKit.Panel(screen, "Header", UIKit.Surface);
        UIKit.Top(bar.rectTransform, height);
        Text t = UIKit.Label(bar.transform, title, 52, UIKit.TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Stretch(t.rectTransform, 160, 160, 0, 0);
        if (backButton)
        {
            Button back = UIKit.Button(bar.transform, "‹ Terug", UIKit.SurfaceLight, UIKit.TextColor, GoBack, 32);
            UIKit.Place((RectTransform)back.transform, new Vector2(0, 0.5f), new Vector2(110, 0), new Vector2(190, 90));
        }
        return t;
    }

    private RectTransform Body(Transform screen, out ScrollRect scroll, float top, float bottom)
    {
        RectTransform content = UIKit.ScrollList(screen, out scroll, 24, 40);
        UIKit.Stretch((RectTransform)scroll.transform, 0, 0, top, bottom);
        return content;
    }

    public void ShowScreen(Screen s)
    {
        if (s != Screen.Login && !userData.IsLoggedIn) s = Screen.Login;
        if (s == Screen.Detail && current != Screen.Detail) beforeDetail = current;
        current = s;

        foreach (KeyValuePair<Screen, GameObject> pair in screens) pair.Value.SetActive(pair.Key == s);
        navBar.SetActive(s == Screen.Home || s == Screen.Collection || s == Screen.Profile);
        foreach (KeyValuePair<Screen, Image> pair in navButtons)
        {
            pair.Value.color = pair.Key == s ? UIKit.Accent : new Color(0, 0, 0, 0);
            pair.Value.GetComponentInChildren<Text>().color = pair.Key == s ? UIKit.Background : UIKit.TextMuted;
        }

        if (scanManager != null) scanManager.SetScanning(s == Screen.Scanner);

        switch (s)
        {
            case Screen.Login: RefreshLogin(); break;
            case Screen.Home: RefreshHome(); break;
            case Screen.Scanner: RefreshScanner(); break;
            case Screen.Detail: RefreshDetail(); break;
            case Screen.Collection: RefreshCollection(); break;
            case Screen.Profile: RefreshProfile(); break;
        }
    }

    private void GoBack()
    {
        Click();
        switch (current)
        {
            case Screen.Detail: ShowScreen(beforeDetail == Screen.Detail ? Screen.Home : beforeDetail); break;
            case Screen.Scanner:
                if (catchGame != null && catchGame.IsPlaying) { catchGame.StopGame(true); RefreshScanner(); }
                else ShowScreen(Screen.Home);
                break;
            case Screen.Collection:
            case Screen.Profile: ShowScreen(Screen.Home); break;
        }
    }

    private void Click()
    {
        if (sounds != null) sounds.Play(sounds.click);
    }

    public void OpenDetail(Beer beer)
    {
        detailBeer = beer;
        ShowScreen(Screen.Detail);
    }

    // ================================================================== login

    private void BuildLogin()
    {
        GameObject screen = NewScreen(Screen.Login, true);

        RectTransform col = UIKit.Rect(screen.transform, "Column");
        UIKit.Place(col, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 1500));
        VerticalLayoutGroup v = UIKit.Column(col.gameObject, 26, 0);
        v.childAlignment = TextAnchor.MiddleCenter;

        Image logo = UIKit.Icon(col, "Logo", UIKit.Circle, UIKit.Accent, 220);
        Text b = UIKit.Label(logo.transform, "B", 150, UIKit.Background, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Stretch(b.rectTransform);
        // Logo niet uitrekken: in een rij met vaste breedte zetten
        HorizontalLayoutGroup logoRow = UIKit.Row(col, 220, 0);
        logoRow.childForceExpandWidth = false;
        logoRow.childControlWidth = false;
        logo.transform.SetParent(logoRow.transform, false);

        Text title = UIKit.Label(col, "BeerDex", 120, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Size(title, 150);
        Text sub = UIKit.Label(col, "Scan. Ontdek. Verzamel.", 40, UIKit.TextMuted, TextAnchor.MiddleCenter);
        UIKit.Size(sub, 60);

        HorizontalLayoutGroup tabs = UIKit.Row(col, 100, 16);
        loginTab = UIKit.Button(tabs.transform, "Inloggen", UIKit.Accent, UIKit.Background, () => { Click(); SetRegisterMode(false); });
        registerTab = UIKit.Button(tabs.transform, "Registreren", UIKit.Surface, UIKit.TextColor, () => { Click(); SetRegisterMode(true); });

        usernameField = UIKit.Input(col, "Gebruikersnaam", InputField.ContentType.Standard);
        UIKit.Size(usernameField, 110);
        passwordField = UIKit.Input(col, "Wachtwoord", InputField.ContentType.Password);
        UIKit.Size(passwordField, 110);
        birthDateField = UIKit.Input(col, "Geboortedatum (dd/mm/jjjj)", InputField.ContentType.Standard);
        birthDateField.characterLimit = 10;
        UIKit.Size(birthDateField, 110);
        birthDateRow = birthDateField.gameObject;

        loginError = UIKit.Label(col, "", 32, UIKit.Danger, TextAnchor.MiddleCenter);
        UIKit.Size(loginError, 90);

        loginButton = UIKit.Button(col, "Inloggen", UIKit.Accent, UIKit.Background, SubmitLogin, 42);
        UIKit.Size(loginButton, 130);

        Text foot = UIKit.Label(col, "Enkel voor " + UserDataManager.MinimumAge + "+. Geniet, drink met mate.", 28, UIKit.TextMuted, TextAnchor.MiddleCenter);
        UIKit.Size(foot, 60);
    }

    private void SetRegisterMode(bool register)
    {
        registerMode = register;
        RefreshLogin();
    }

    private void RefreshLogin()
    {
        birthDateRow.SetActive(registerMode);
        UIKit.SetButtonText(loginButton, registerMode ? "Account aanmaken" : "Inloggen");
        loginTab.GetComponent<Image>().color = registerMode ? UIKit.Surface : UIKit.Accent;
        loginTab.GetComponentInChildren<Text>().color = registerMode ? UIKit.TextColor : UIKit.Background;
        registerTab.GetComponent<Image>().color = registerMode ? UIKit.Accent : UIKit.Surface;
        registerTab.GetComponentInChildren<Text>().color = registerMode ? UIKit.Background : UIKit.TextColor;
        loginError.text = "";
    }

    private void SubmitLogin()
    {
        Click();
        string error = registerMode
            ? userData.Register(usernameField.text, passwordField.text, birthDateField.text)
            : userData.Login(usernameField.text, passwordField.text);

        if (error != null)
        {
            loginError.text = error;
            return;
        }
        passwordField.text = "";
        ShowScreen(Screen.Home);
        ShowToast(registerMode ? "Welkom bij BeerDex, " + userData.Profile.username + "!" : "Welkom terug, " + userData.Profile.username + "!");
    }

    // ================================================================== home

    private void BuildHome()
    {
        GameObject screen = NewScreen(Screen.Home, true);
        homeContent = Body(screen.transform, out homeScroll, 0, 170);
    }

    private void RefreshHome()
    {
        UIKit.Clear(homeContent);
        int caught = userData.Profile.caught.Count;
        int total = database.GetAllBeers().Count;

        Text hello = UIKit.Label(homeContent, "Hallo, " + userData.Profile.username + "!", 64, UIKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.Size(hello, 110);
        Text progress = UIKit.Label(homeContent, caught + " van de " + total + " bieren gevangen", 36, UIKit.TextMuted);
        UIKit.Size(progress, 50);
        ProgressBar(homeContent, total > 0 ? (float)caught / total : 0);

        Button scan = UIKit.Button(homeContent, "Scan een flesje", UIKit.Accent, UIKit.Background, () => { Click(); ShowScreen(Screen.Scanner); }, 50);
        UIKit.Size(scan, 180);

        // Bier van de dag
        Beer today = database.GetBeerOfTheDay();
        if (today != null)
        {
            SectionTitle(homeContent, "Bier van de dag");
            Image card = UIKit.Panel(homeContent, "BeerOfTheDay", UIKit.Surface, true);
            VerticalLayoutGroup v = UIKit.Column(card.gameObject, 12, 36);
            Image band = UIKit.Panel(card.transform, "Band", today.GetColor(), true);
            UIKit.Size(band, 120);
            Text name = UIKit.Label(band.transform, today.name, 52, UIKit.Readable(today.GetColor()), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(name.rectTransform, 20, 20, 0, 0);
            Text info = UIKit.Label(card.transform, database.GetBreweryName(today) + "  •  " + today.style + "  •  " + today.abv.ToString("0.0") + "%", 32, UIKit.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Size(info, 50);
            Text desc = UIKit.Label(card.transform, today.description, 32, UIKit.TextColor);
            UIKit.Size(desc, 150);
            Beer captured = today;
            Button more = UIKit.Button(card.transform, "Bekijk dit bier", UIKit.SurfaceLight, UIKit.TextColor, () => { Click(); OpenDetail(captured); }, 34);
            UIKit.Size(more, 100);
        }

        // Recent gescand
        SectionTitle(homeContent, "Recent gescand");
        List<ScanEntry> recent = userData.GetRecentScans(5);
        if (recent.Count == 0)
        {
            Text empty = UIKit.Label(homeContent, "Nog niets gescand. Tik op 'Scan een flesje' en richt je camera op het etiket.", 32, UIKit.TextMuted);
            UIKit.Size(empty, 100);
        }
        foreach (ScanEntry scanEntry in recent)
        {
            Beer beer = database.GetBeer(scanEntry.beerId);
            if (beer == null) continue;
            BeerRow(homeContent, beer, "Gescand op " + scanEntry.date + (userData.IsCaught(beer.id) ? "  •  gevangen" : ""));
        }
        homeScroll.verticalNormalizedPosition = 1;
    }

    // ================================================================== scanner

    private void BuildScanner()
    {
        GameObject screen = NewScreen(Screen.Scanner, false);
        Header(screen.transform, "Scan een flesje", true, 150);

        // Hint als er nog geen flesje gevonden is
        Image hint = UIKit.Panel(screen.transform, "ScanHint", new Color(0, 0, 0, 0.6f), true);
        UIKit.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 260), new Vector2(940, 210));
        Text hintText = UIKit.Label(hint.transform, "Richt je camera op het etiket van een bierflesje.\nDraai het flesje gerust rond.", 36, UIKit.TextColor, TextAnchor.MiddleCenter);
        UIKit.Stretch(hintText.rectTransform, 30, 30, 10, 10);
        scanHint = hint.gameObject;

        // Paneel als er een bier gevonden is
        Image found = UIKit.Panel(screen.transform, "FoundPanel", new Color(0.11f, 0.08f, 0.06f, 0.92f), true);
        UIKit.Place(found.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(1000, 370));
        UIKit.Column(found.gameObject, 12, 30);
        foundName = UIKit.Label(found.transform, "", 50, UIKit.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.Size(foundName, 70);
        foundInfo = UIKit.Label(found.transform, "", 32, UIKit.TextMuted);
        UIKit.Size(foundInfo, 50);
        HorizontalLayoutGroup buttons = UIKit.Row(found.transform, 130, 20);
        UIKit.Button(buttons.transform, "Details", UIKit.SurfaceLight, UIKit.TextColor, () =>
        {
            Click();
            if (scanManager.CurrentBeer != null) OpenDetail(scanManager.CurrentBeer);
        }, 38);
        catchButton = UIKit.Button(buttons.transform, "Vang dit bier!", UIKit.Accent, UIKit.Background, StartCatch, 38);
        foundPanel = found.gameObject;

        // HUD tijdens het vangspel: boodschap bovenaan + stopknop onderaan
        RectTransform hudRoot = UIKit.Rect(screen.transform, "CatchHud");
        UIKit.Stretch(hudRoot);
        Image hud = UIKit.Panel(hudRoot, "Message", new Color(0, 0, 0, 0.6f), true);
        UIKit.Place(hud.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(1000, 230));
        hud.raycastTarget = false;
        UIKit.Column(hud.gameObject, 8, 24);
        catchMessage = UIKit.Label(hud.transform, "", 36, UIKit.TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Size(catchMessage, 100);
        catchCaps = UIKit.Label(hud.transform, "", 34, UIKit.Accent, TextAnchor.MiddleCenter);
        UIKit.Size(catchCaps, 50);
        Button stop = UIKit.Button(hudRoot, "Stop vangen", UIKit.SurfaceLight, UIKit.TextColor, () =>
        {
            Click();
            catchGame.StopGame(true);
            RefreshScanner();
        }, 34);
        UIKit.Place((RectTransform)stop.transform, new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(420, 110));
        catchHud = hudRoot.gameObject;

        // Resultaat na het vangen
        Image popup = UIKit.Panel(screen.transform, "ResultPopup", new Color(0.11f, 0.08f, 0.06f, 0.96f), true);
        UIKit.Place(popup.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920, 760));
        UIKit.Column(popup.gameObject, 20, 44);
        resultTitle = UIKit.Label(popup.transform, "", 80, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Size(resultTitle, 120);
        resultText = UIKit.Label(popup.transform, "", 38, UIKit.TextColor, TextAnchor.MiddleCenter);
        UIKit.Size(resultText, 220);
        Button toDex = UIKit.Button(popup.transform, "Bekijk in mijn BeerDex", UIKit.Accent, UIKit.Background, () =>
        {
            Click();
            resultPopup.SetActive(false);
            ShowScreen(Screen.Collection);
        }, 38);
        UIKit.Size(toDex, 120);
        Button again = UIKit.Button(popup.transform, "Verder scannen", UIKit.SurfaceLight, UIKit.TextColor, () =>
        {
            Click();
            resultPopup.SetActive(false);
            scanManager.SetScanning(true);
            RefreshScanner();
        }, 38);
        UIKit.Size(again, 120);
        resultPopup = popup.gameObject;
        resultPopup.SetActive(false);

#if UNITY_EDITOR
        // Alleen in de editor: knoppen om een scan na te bootsen zonder echt flesje
        HorizontalLayoutGroup test = UIKit.Row(screen.transform, 90, 12);
        UIKit.Place((RectTransform)test.transform, new Vector2(0.5f, 1), new Vector2(0, -215), new Vector2(1000, 90));
        List<Beer> all = database.GetAllBeers();
        int[] index = { 0 };
        Button simulate = UIKit.Button(test.transform, "Editor-test: scan " + all[0].name, new Color(0.3f, 0.3f, 0.6f), Color.white, null, 28);
        simulate.onClick.AddListener(() =>
        {
            scanManager.SimulateScan(all[index[0]].id);
            index[0] = (index[0] + 1) % all.Count;
            UIKit.SetButtonText(simulate, "Editor-test: scan " + all[index[0]].name);
        });
#endif
    }

    public void RefreshScanner()
    {
        if (current != Screen.Scanner) return;
        bool playing = catchGame != null && catchGame.IsPlaying;
        Beer beer = scanManager != null ? scanManager.CurrentBeer : null;
        bool popupOpen = resultPopup.activeSelf;

        scanHint.SetActive(beer == null && !playing && !popupOpen);
        foundPanel.SetActive(beer != null && !playing && !popupOpen);
        catchHud.SetActive(playing);

        if (beer != null)
        {
            foundName.text = beer.name;
            foundInfo.text = beer.style + "  •  " + beer.abv.ToString("0.0") + "%  •  " + database.GetBreweryName(beer);
            UIKit.SetButtonText(catchButton, userData.IsCaught(beer.id) ? "Nog eens vangen" : "Vang dit bier!");
        }
    }

    public void OnBeerScanned(Beer beer)
    {
        RefreshScanner();
    }

    public void OnBeerLost()
    {
        RefreshScanner();
    }

    private void StartCatch()
    {
        Click();
        if (scanManager.CurrentTarget == null || scanManager.CurrentBeer == null) return;
        catchGame.StartGame(scanManager.CurrentTarget, scanManager.CurrentBeer);
        RefreshScanner();
    }

    public void ShowCatchHud(Beer beer, int capsLeft, string message)
    {
        catchMessage.text = message;
        string dots = "";
        for (int i = 0; i < catchGame.caps; i++) dots += i < capsLeft ? "●  " : "○  ";
        catchCaps.text = "Doppen: " + dots.Trim();
        RefreshScanner();
    }

    public void OnBeerCaught(Beer beer, bool isNew)
    {
        resultBeer = beer;
        resultTitle.text = "Gevangen!";
        resultTitle.color = UIKit.Accent;
        resultText.text = beer.name + (isNew ? "\nstaat nu in je BeerDex!" : "\nzat al in je BeerDex. Goed gedaan!")
            + "\n\n" + userData.Profile.caught.Count + " / " + database.GetAllBeers().Count + " gevangen";
        resultPopup.SetActive(true);
        StartCoroutine(PopIn(resultPopup.transform));
        RefreshScanner();
    }

    public void OnBeerEscaped(Beer beer)
    {
        resultBeer = beer;
        resultTitle.text = "Ontsnapt!";
        resultTitle.color = UIKit.Danger;
        resultText.text = beer.name + " is weggehuppeld.\nScan het flesje opnieuw en probeer nog eens.";
        resultPopup.SetActive(true);
        StartCoroutine(PopIn(resultPopup.transform));
        RefreshScanner();
    }

    private IEnumerator PopIn(Transform t)
    {
        float time = 0;
        while (time < 0.3f)
        {
            time += Time.deltaTime;
            float x = time / 0.3f;
            // kleine "overshoot": eerst iets te groot, dan terug naar 1
            t.localScale = Vector3.one * (1 + Mathf.Sin(x * Mathf.PI) * 0.12f) * Mathf.Min(1, x * 1.5f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    // ================================================================== bierdetail

    private void BuildDetail()
    {
        GameObject screen = NewScreen(Screen.Detail, true);
        detailTitle = Header(screen.transform, "Bier", true);
        detailContent = Body(screen.transform, out detailScroll, 150, 0);
    }

    private void RefreshDetail()
    {
        UIKit.Clear(detailContent);
        Beer beer = detailBeer;
        if (beer == null) return;
        Brewery brewery = database.GetBrewery(beer.breweryId);
        detailTitle.text = beer.name;

        Image band = UIKit.Panel(detailContent, "Band", beer.GetColor(), true);
        UIKit.Size(band, 260);
        Text name = UIKit.Label(band.transform, beer.name, 72, UIKit.Readable(beer.GetColor()), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Stretch(name.rectTransform, 30, 30, 20, 90);
        Text by = UIKit.Label(band.transform, database.GetBreweryName(beer), 36, UIKit.Readable(beer.GetColor()), TextAnchor.MiddleCenter);
        UIKit.Bottom(by.rectTransform, 80, 20);

        // Favoriet + score
        HorizontalLayoutGroup actions = UIKit.Row(detailContent, 120, 20);
        Button fav = UIKit.Button(actions.transform, userData.IsFavorite(beer.id) ? "♥ Favoriet (tik om te verwijderen)" : "Bewaar als favoriet",
            userData.IsFavorite(beer.id) ? UIKit.Danger : UIKit.SurfaceLight, UIKit.TextColor, () =>
            {
                Click();
                userData.ToggleFavorite(beer.id);
                if (scanManager != null) scanManager.RefreshCard();
                RefreshDetail();
            }, 36);

        SectionTitle(detailContent, "Jouw score");
        StarRow(detailContent, beer);

        string caughtDate = userData.GetCaughtDate(beer.id);
        Text status = UIKit.Label(detailContent, caughtDate != null ? "Gevangen op " + caughtDate : "Nog niet gevangen. Scan het flesje en vang het!", 34,
            caughtDate != null ? UIKit.Success : UIKit.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.Size(status, 60);

        SectionTitle(detailContent, "Over dit bier");
        Text desc = UIKit.Label(detailContent, beer.description, 36, UIKit.TextColor);
        UIKit.Size(desc, 170);

        SectionTitle(detailContent, "Smaakprofiel");
        UIKit.TasteBar(detailContent, "Bitter", beer.bitter, UIKit.Accent, 60, 34);
        UIKit.TasteBar(detailContent, "Zoet", beer.sweet, UIKit.Accent, 60, 34);
        UIKit.TasteBar(detailContent, "Fruitig", beer.fruity, UIKit.Accent, 60, 34);
        UIKit.TasteBar(detailContent, "Moutig", beer.malty, UIKit.Accent, 60, 34);

        SectionTitle(detailContent, "Info");
        InfoRow(detailContent, "Stijl", beer.style);
        InfoRow(detailContent, "Alcohol", beer.abv.ToString("0.0") + "%");
        InfoRow(detailContent, "Glas", beer.glass);
        InfoRow(detailContent, "Temperatuur", beer.servingTemp);
        if (brewery != null)
        {
            InfoRow(detailContent, "Brouwerij", brewery.name);
            InfoRow(detailContent, "Gemeente", brewery.town);
            InfoRow(detailContent, "Opgericht", brewery.founded.ToString());
            InfoRow(detailContent, "Website", brewery.website);
        }

        SectionTitle(detailContent, "Persoonlijke notitie");
        InputField note = UIKit.Input(detailContent, "Bv. gedronken op café met vrienden...", InputField.ContentType.Standard);
        note.lineType = InputField.LineType.MultiLineNewline;
        note.textComponent.alignment = TextAnchor.UpperLeft;
        note.textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;
        ((Text)note.placeholder).alignment = TextAnchor.UpperLeft;
        UIKit.Size(note, 220);
        note.text = userData.GetNote(beer.id);
        note.onEndEdit.AddListener(value => userData.SetNote(beer.id, value));

        RectTransform space = UIKit.Rect(detailContent, "Space");
        UIKit.Size(space, 60);
        detailScroll.verticalNormalizedPosition = 1;
    }

    private void StarRow(Transform parent, Beer beer)
    {
        HorizontalLayoutGroup row = UIKit.Row(parent, 120, 16);
        row.childForceExpandWidth = false;
        row.childControlWidth = false;
        row.childAlignment = TextAnchor.MiddleLeft;
        int score = userData.GetScore(beer.id);
        for (int i = 1; i <= 5; i++)
        {
            int value = i;
            Image star = UIKit.Icon(row.transform, "Star" + i, UIKit.Star, i <= score ? UIKit.Accent : UIKit.SurfaceLight, 110);
            Button button = star.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() =>
            {
                Click();
                userData.SetScore(beer.id, userData.GetScore(beer.id) == value ? 0 : value);
                if (scanManager != null) scanManager.RefreshCard();
                RefreshDetail();
            });
        }
    }

    private void InfoRow(Transform parent, string label, string value)
    {
        HorizontalLayoutGroup row = UIKit.Row(parent, 60, 20);
        row.childForceExpandWidth = false;
        Text l = UIKit.Label(row.transform, label, 34, UIKit.TextMuted);
        UIKit.Size(l, 60, 300);
        Text v = UIKit.Label(row.transform, value, 34, UIKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.Size(v, 60).flexibleWidth = 1;
    }

    // ================================================================== mijn verzameling (BeerDex)

    private void BuildCollection()
    {
        GameObject screen = NewScreen(Screen.Collection, true);
        Header(screen.transform, "Mijn BeerDex", false);
        collectionContent = Body(screen.transform, out collectionScroll, 150, 170);
    }

    private void RefreshCollection()
    {
        UIKit.Clear(collectionContent);
        List<Beer> all = database.GetAllBeers();
        int caught = userData.Profile.caught.Count;

        Text count = UIKit.Label(collectionContent, caught + " / " + all.Count + " bieren gevangen", 40, UIKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.Size(count, 60);
        ProgressBar(collectionContent, all.Count > 0 ? (float)caught / all.Count : 0);

        // Filters: tik om door de opties te gaan
        List<string> styles = database.GetAllStyles();
        List<Brewery> breweries = database.GetAllBreweries();
        HorizontalLayoutGroup filters = UIKit.Row(collectionContent, 100, 16);
        UIKit.Button(filters.transform, "Stijl: " + (styleFilter < 0 ? "alle" : styles[styleFilter]), UIKit.Surface, UIKit.TextColor, () =>
        {
            Click();
            styleFilter++;
            if (styleFilter >= styles.Count) styleFilter = -1;
            RefreshCollection();
        }, 30);
        UIKit.Button(filters.transform, "Brouwerij: " + (breweryFilter < 0 ? "alle" : breweries[breweryFilter].name), UIKit.Surface, UIKit.TextColor, () =>
        {
            Click();
            breweryFilter++;
            if (breweryFilter >= breweries.Count) breweryFilter = -1;
            RefreshCollection();
        }, 30);

        // Raster met alle bieren
        RectTransform gridRect = UIKit.Rect(collectionContent, "Grid");
        GridLayoutGroup grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(316, 360);
        grid.spacing = new Vector2(22, 22);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperCenter;

        int shown = 0;
        for (int i = 0; i < all.Count; i++)
        {
            Beer beer = all[i];
            if (styleFilter >= 0 && beer.style != styles[styleFilter]) continue;
            if (breweryFilter >= 0 && beer.breweryId != breweries[breweryFilter].id) continue;
            Tile(gridRect, beer, i + 1);
            shown++;
        }
        if (shown == 0)
        {
            Text none = UIKit.Label(collectionContent, "Geen bieren met deze filter.", 34, UIKit.TextMuted, TextAnchor.MiddleCenter);
            UIKit.Size(none, 80);
        }
        collectionScroll.verticalNormalizedPosition = 1;
    }

    // Gevangen bier = in kleur, nog niet gevangen = silhouet met ???
    private void Tile(Transform parent, Beer beer, int number)
    {
        bool isCaught = userData.IsCaught(beer.id);
        Image tile = UIKit.Panel(parent, "Tile_" + beer.id, isCaught ? UIKit.Surface : new Color(0.13f, 0.1f, 0.08f), true);

        Text nr = UIKit.Label(tile.transform, "#" + number.ToString("00"), 26, UIKit.TextMuted, TextAnchor.UpperLeft);
        UIKit.Stretch(nr.rectTransform, 20, 20, 14, 0);

        Image circle = UIKit.Panel(tile.transform, "Circle", isCaught ? beer.GetColor() : new Color(0.22f, 0.18f, 0.15f));
        circle.sprite = UIKit.Circle;
        UIKit.Place(circle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(150, 150));
        Text initial = UIKit.Label(circle.transform, isCaught ? beer.name.Substring(0, 1) : "?", 80,
            isCaught ? UIKit.Readable(beer.GetColor()) : UIKit.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Stretch(initial.rectTransform);

        Text name = UIKit.Label(tile.transform, isCaught ? beer.name : "???", 30, isCaught ? UIKit.TextColor : UIKit.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Bottom(name.rectTransform, 90, 50);
        name.resizeTextForBestFit = true;
        name.resizeTextMinSize = 20;
        name.resizeTextMaxSize = 30;
        name.verticalOverflow = VerticalWrapMode.Truncate;
        Text style = UIKit.Label(tile.transform, isCaught ? beer.style : "nog niet gevangen", 24, UIKit.TextMuted, TextAnchor.MiddleCenter);
        UIKit.Bottom(style.rectTransform, 40, 16);

        if (userData.IsFavorite(beer.id) && isCaught)
        {
            Image heart = UIKit.Panel(tile.transform, "Fav", UIKit.Danger);
            heart.sprite = UIKit.Heart;
            UIKit.Place(heart.rectTransform, new Vector2(1, 1), new Vector2(-40, -40), new Vector2(44, 44));
        }

        Button button = tile.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() =>
        {
            Click();
            if (isCaught) OpenDetail(beer);
            else ShowToast("Nog niet gevangen. Scan dit bier en vang het om het te ontdekken!");
        });
    }

    // ================================================================== profiel / favorieten

    private void BuildProfile()
    {
        GameObject screen = NewScreen(Screen.Profile, true);
        Header(screen.transform, "Profiel", false);
        profileContent = Body(screen.transform, out profileScroll, 150, 170);
    }

    private void RefreshProfile()
    {
        UIKit.Clear(profileContent);
        UserProfile p = userData.Profile;

        HorizontalLayoutGroup top = UIKit.Row(profileContent, 200, 30);
        top.childForceExpandWidth = false;
        top.childControlWidth = false;
        top.childAlignment = TextAnchor.MiddleLeft;
        Image avatar = UIKit.Icon(top.transform, "Avatar", UIKit.Circle, UIKit.Accent, 180);
        Text letter = UIKit.Label(avatar.transform, p.username.Substring(0, 1).ToUpper(), 100, UIKit.Background, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Stretch(letter.rectTransform);
        Text who = UIKit.Label(top.transform, p.username + "\n<size=34><color=#C8B8A0>" + userData.GetUserAge() + " jaar</color></size>", 56, UIKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
        who.rectTransform.sizeDelta = new Vector2(700, 180);

        // Statistieken
        List<string> styles = new List<string>();
        foreach (CaughtBeer c in p.caught)
        {
            Beer b = database.GetBeer(c.beerId);
            if (b != null && !styles.Contains(b.style)) styles.Add(b.style);
        }
        HorizontalLayoutGroup row1 = UIKit.Row(profileContent, 190, 20);
        Stat(row1.transform, p.caught.Count.ToString(), "gevangen");
        Stat(row1.transform, p.scans.Count.ToString(), "keer gescand");
        HorizontalLayoutGroup row2 = UIKit.Row(profileContent, 190, 20);
        Stat(row2.transform, userData.GetFavorites().Count.ToString(), "favorieten");
        Stat(row2.transform, styles.Count + " / " + database.GetAllStyles().Count, "stijlen ontdekt");

        SectionTitle(profileContent, "Favoriete bieren");
        List<BeerRating> favorites = userData.GetFavorites();
        if (favorites.Count == 0)
        {
            Text none = UIKit.Label(profileContent, "Nog geen favorieten. Tik op het hartje bij een bier.", 32, UIKit.TextMuted);
            UIKit.Size(none, 70);
        }
        foreach (BeerRating r in favorites)
        {
            Beer beer = database.GetBeer(r.beerId);
            if (beer != null) BeerRow(profileContent, beer, beer.style + "  •  " + beer.abv.ToString("0.0") + "%");
        }

        SectionTitle(profileContent, "Mijn scores");
        List<BeerRating> scored = userData.GetScored();
        if (scored.Count == 0)
        {
            Text none = UIKit.Label(profileContent, "Nog geen scores gegeven.", 32, UIKit.TextMuted);
            UIKit.Size(none, 70);
        }
        foreach (BeerRating r in scored)
        {
            Beer beer = database.GetBeer(r.beerId);
            if (beer != null) BeerRow(profileContent, beer, r.score + " / 5 sterren" + (string.IsNullOrEmpty(r.note) ? "" : "  •  \"" + Shorten(r.note, 30) + "\""));
        }

        RectTransform space = UIKit.Rect(profileContent, "Space");
        UIKit.Size(space, 30);
        Button logout = UIKit.Button(profileContent, "Uitloggen", UIKit.SurfaceLight, UIKit.Danger, () =>
        {
            Click();
            userData.Logout();
            usernameField.text = "";
            passwordField.text = "";
            registerMode = false;
            ShowScreen(Screen.Login);
        }, 38);
        UIKit.Size(logout, 120);
        profileScroll.verticalNormalizedPosition = 1;
    }

    private void Stat(Transform parent, string value, string label)
    {
        Image box = UIKit.Panel(parent, "Stat", UIKit.Surface, true);
        Text v = UIKit.Label(box.transform, value, 64, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Stretch(v.rectTransform, 10, 10, 20, 70);
        Text l = UIKit.Label(box.transform, label, 30, UIKit.TextMuted, TextAnchor.MiddleCenter);
        UIKit.Bottom(l.rectTransform, 60, 20);
    }

    // ================================================================== navigatie, toast en kleine onderdelen

    private void BuildNavBar()
    {
        Image bar = UIKit.Panel(safeArea, "NavBar", UIKit.Surface);
        UIKit.Bottom(bar.rectTransform, 170);
        HorizontalLayoutGroup row = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(20, 20, 20, 30);
        row.spacing = 16;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = true;
        row.childForceExpandHeight = true;
        navBar = bar.gameObject;

        NavButton(bar.transform, Screen.Home, "Home");
        NavButton(bar.transform, Screen.Scanner, "Scan");
        NavButton(bar.transform, Screen.Collection, "BeerDex");
        NavButton(bar.transform, Screen.Profile, "Profiel");
    }

    private void NavButton(Transform parent, Screen s, string label)
    {
        Button b = UIKit.Button(parent, label, new Color(0, 0, 0, 0), UIKit.TextMuted, () => { Click(); ShowScreen(s); }, 34);
        navButtons[s] = b.GetComponent<Image>();
        if (s == Screen.Scanner)
        {
            // de scanknop valt op
            Image img = b.GetComponent<Image>();
            img.color = UIKit.AccentDark;
            navButtons.Remove(s);
            b.GetComponentInChildren<Text>().color = UIKit.TextColor;
        }
    }

    private void BuildToast()
    {
        Image t = UIKit.Panel(transform, "Toast", new Color(0.05f, 0.04f, 0.03f, 0.92f), true);
        UIKit.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 330), new Vector2(940, 150));
        t.raycastTarget = false;
        toastText = UIKit.Label(t.transform, "", 34, UIKit.TextColor, TextAnchor.MiddleCenter);
        UIKit.Stretch(toastText.rectTransform, 30, 30, 10, 10);
        toast = t.gameObject;
        toast.AddComponent<CanvasGroup>().blocksRaycasts = false;
        toast.SetActive(false);
    }

    public void ShowToast(string message)
    {
        if (toast == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(message));
    }

    private IEnumerator ToastRoutine(string message)
    {
        toastText.text = message;
        toast.SetActive(true);
        toast.transform.SetAsLastSibling();
        CanvasGroup group = toast.GetComponent<CanvasGroup>();
        group.alpha = 1;
        yield return new WaitForSeconds(2.5f);
        float time = 0;
        while (time < 0.4f)
        {
            time += Time.deltaTime;
            group.alpha = 1 - time / 0.4f;
            yield return null;
        }
        toast.SetActive(false);
    }

    private void SectionTitle(Transform parent, string title)
    {
        Text t = UIKit.Label(parent, title, 44, UIKit.Accent, TextAnchor.LowerLeft, FontStyle.Bold);
        UIKit.Size(t, 90);
    }

    private void ProgressBar(Transform parent, float value)
    {
        Image track = UIKit.Panel(parent, "Progress", UIKit.SurfaceLight, true);
        UIKit.Size(track, 30);
        Image fill = UIKit.Panel(track.transform, "Fill", UIKit.Accent, true);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
        fill.enabled = value > 0;
    }

    private void BeerRow(Transform parent, Beer beer, string subtitle)
    {
        Image row = UIKit.Panel(parent, "Row_" + beer.id, UIKit.Surface, true);
        UIKit.Size(row, 140);

        Image circle = UIKit.Panel(row.transform, "Circle", beer.GetColor());
        circle.sprite = UIKit.Circle;
        UIKit.Place(circle.rectTransform, new Vector2(0, 0.5f), new Vector2(80, 0), new Vector2(96, 96));

        Text name = UIKit.Label(row.transform, beer.name, 40, UIKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.Stretch(name.rectTransform, 160, 80, 14, 64);
        Text sub = UIKit.Label(row.transform, subtitle, 28, UIKit.TextMuted);
        UIKit.Stretch(sub.rectTransform, 160, 80, 74, 10);
        sub.horizontalOverflow = HorizontalWrapMode.Overflow;
        Text arrow = UIKit.Label(row.transform, "›", 70, UIKit.TextMuted, TextAnchor.MiddleCenter);
        UIKit.Place(arrow.rectTransform, new Vector2(1, 0.5f), new Vector2(-50, 4), new Vector2(60, 100));

        Button b = row.gameObject.AddComponent<Button>();
        b.onClick.AddListener(() => { Click(); OpenDetail(beer); });
    }

    private static string Shorten(string text, int max)
    {
        text = text.Replace("\n", " ");
        return text.Length <= max ? text : text.Substring(0, max) + "...";
    }
}
