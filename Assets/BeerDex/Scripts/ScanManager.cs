using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Regelt wat er gebeurt als een flesje herkend wordt:
/// het infokaartje tonen, de scan bewaren en tikken op het kaartje verwerken (raycast met Pointer.current,
/// zodat het werkt met de muis in de editor én met je vinger op de gsm, zoals in workshop 3).
/// </summary>
public class ScanManager : MonoBehaviour
{
    public bool scanningEnabled = false;   // alleen in het scanscherm reageren we op flesjes

    public BeerTarget CurrentTarget { get; private set; }
    public Beer CurrentBeer { get; private set; }

    private BeerDatabase database;
    private UserDataManager userData;
    private AppUI appUI;
    private SoundEffects sounds;
    private CatchGame catchGame;

    private string lastScannedId;
    private float lastScanTime = -100;

    void Start()
    {
        database = FindFirstObjectByType<BeerDatabase>();
        userData = FindFirstObjectByType<UserDataManager>();
        appUI = FindFirstObjectByType<AppUI>();
        sounds = FindFirstObjectByType<SoundEffects>();
        catchGame = FindFirstObjectByType<CatchGame>();
    }

    public void SetScanning(bool enabled)
    {
        scanningEnabled = enabled;
        if (!enabled)
        {
            foreach (BeerTarget t in FindObjectsByType<BeerTarget>(FindObjectsSortMode.None)) t.HideCard();
            if (catchGame != null) catchGame.StopGame(false);
            CurrentTarget = null;
            CurrentBeer = null;
        }
        else
        {
            // Een flesje dat al in beeld was meteen tonen
            foreach (BeerTarget t in FindObjectsByType<BeerTarget>(FindObjectsSortMode.None))
            {
                if (t.IsTracked) { OnBeerFound(t); break; }
            }
        }
    }

    public void OnBeerFound(BeerTarget target)
    {
        if (!scanningEnabled || userData == null || !userData.IsLoggedIn) return;
        if (catchGame != null && catchGame.IsPlaying) return;

        Beer beer = database.GetBeer(target.beerId);
        if (beer == null)
        {
            Debug.LogWarning("Geen bier met id '" + target.beerId + "' in beers.json.");
            if (appUI != null) appUI.ShowToast("Onbekend bier: " + target.beerId);
            return;
        }

        CurrentTarget = target;
        CurrentBeer = beer;
        target.GetOrCreateCard().Show(beer, target, database, userData);

        // Hetzelfde flesje dat even uit beeld was, tellen we niet opnieuw als scan
        if (beer.id != lastScannedId || Time.time - lastScanTime > 30)
        {
            userData.AddScan(beer.id);
            if (sounds != null) sounds.Play(sounds.scan);
        }
        lastScannedId = beer.id;
        lastScanTime = Time.time;

        if (appUI != null) appUI.OnBeerScanned(beer);
    }

    public void OnBeerLost(BeerTarget target)
    {
        if (target != CurrentTarget) return;
        if (catchGame != null && catchGame.IsPlaying) return;   // tijdens het vangen blijft het bier "actief"
        target.HideCard();
        CurrentTarget = null;
        CurrentBeer = null;
        if (appUI != null) appUI.OnBeerLost();
    }

    void Update()
    {
        if (!scanningEnabled || CurrentTarget == null) return;
        if (catchGame != null && catchGame.IsPlaying) return;
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame) return;

        // Tik op een knop van de gewone UI? Dan niet in AR raycasten.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Ray ray = Camera.main.ScreenPointToRay(Pointer.current.position.ReadValue());
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit))
        {
            ARInfoCard card = hit.transform.GetComponentInParent<ARInfoCard>();
            if (card != null && card.HandleTap(hit.transform))
            {
                if (sounds != null) sounds.Play(sounds.click);
                if (appUI != null) appUI.RefreshScanner();
            }
        }
    }

    // Kaartje opnieuw tekenen (bv. na vangen of na een wijziging op de detailpagina).
    public void RefreshCard()
    {
        if (CurrentTarget != null && CurrentBeer != null)
        {
            ARInfoCard card = CurrentTarget.GetOrCreateCard();
            card.Refresh();
        }
    }

#if UNITY_EDITOR
    // Alleen in de editor: een scan nabootsen zonder echt flesje (handig om de UI te testen).
    private BeerTarget simulatedTarget;

    public void SimulateScan(string beerId)
    {
        if (simulatedTarget == null)
        {
            GameObject go = new GameObject("SimulatedTarget");
            Transform cam = Camera.main.transform;
            go.transform.position = cam.position + cam.forward * 0.45f - Vector3.up * 0.1f;
            simulatedTarget = go.AddComponent<BeerTarget>();
            simulatedTarget.hasMeasuredBounds = true;
            simulatedTarget.localSize = new Vector3(0.065f, 0.2f, 0.065f);
            simulatedTarget.localCenter = new Vector3(0, 0.1f, 0);
            GameObject bottle = BottleBuilder.Build(go.transform, new Color(0.25f, 0.13f, 0.05f), Color.white, 0.2f);
            bottle.name = "SimulatedBottle";
        }
        simulatedTarget.beerId = beerId;
        simulatedTarget.BeerFound();
    }
#endif
}
