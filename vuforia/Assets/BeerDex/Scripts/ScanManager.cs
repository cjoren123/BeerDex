using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Regelt wat er gebeurt als een flesje herkend wordt:
/// het infokaartje tonen, de scan bewaren en tikken op het kaartje verwerken (raycast met Pointer.current,
/// zodat het werkt met de muis in de editor én met je vinger op de gsm).
/// </summary>
public class ScanManager : MonoBehaviour
{
    public bool scanningEnabled = false;   // pas actief als Flutter de bieren heeft doorgestuurd

    public BeerTarget CurrentTarget { get; private set; }
    public Beer CurrentBeer { get; private set; }

    private BeerDatabase database;
    private BeerDexBridge bridge;
    private SoundEffects sounds;
    private CatchGame catchGame;

    private string lastScannedId;
    private float lastScanTime = -100;

    void Awake()
    {
        database = GetComponent<BeerDatabase>();
        bridge = GetComponent<BeerDexBridge>();
        catchGame = GetComponent<CatchGame>();
        sounds = FindFirstObjectByType<SoundEffects>();
    }

    public void SetScanning(bool enabled)
    {
        scanningEnabled = enabled;
        if (!enabled)
        {
            foreach (BeerTarget t in FindObjectsByType<BeerTarget>(FindObjectsSortMode.None)) t.HideCard();
            CurrentTarget = null;
            CurrentBeer = null;
            lastScannedId = null;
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
        if (!scanningEnabled || bridge == null || !bridge.IsReady) return;
        if (catchGame != null && catchGame.IsPlaying) return;

        Beer beer = database.GetBeer(target.beerId);
        if (beer == null)
        {
            Debug.LogWarning("Geen bier met id '" + target.beerId + "' in Firestore.");
            bridge.Status("Onbekend bier: " + target.beerId);
            return;
        }

        CurrentTarget = target;
        CurrentBeer = beer;
        target.GetOrCreateCard().Show(beer, target, database, bridge);

        // Hetzelfde flesje dat even uit beeld was, tellen we niet opnieuw als scan
        if (beer.id != lastScannedId || Time.time - lastScanTime > 30)
        {
            bridge.AddScan(beer.id);
            if (sounds != null) sounds.Play(sounds.scan);
        }
        lastScannedId = beer.id;
        lastScanTime = Time.time;

        bridge.BeerFound(beer);
    }

    public void OnBeerLost(BeerTarget target)
    {
        if (target != CurrentTarget) return;
        if (catchGame != null && catchGame.IsPlaying) return;   // tijdens het vangen blijft het bier "actief"
        target.HideCard();
        CurrentTarget = null;
        CurrentBeer = null;
        if (bridge != null) bridge.BeerLost();
    }

    void Update()
    {
        if (!scanningEnabled || CurrentTarget == null) return;
        if (catchGame != null && catchGame.IsPlaying) return;
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame) return;

        Ray ray = Camera.main.ScreenPointToRay(Pointer.current.position.ReadValue());
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit))
        {
            ARInfoCard card = hit.transform.GetComponentInParent<ARInfoCard>();
            if (card != null && card.HandleTap(hit.transform))
            {
                if (sounds != null) sounds.Play(sounds.click);
            }
        }
    }

    // Kaartje opnieuw tekenen (bv. na vangen of als opslaan mislukt is).
    public void RefreshCard()
    {
        if (CurrentTarget != null && CurrentBeer != null)
        {
            CurrentTarget.GetOrCreateCard().Refresh();
        }
    }

#if UNITY_EDITOR
    // Alleen in de editor: een scan nabootsen zonder echt flesje.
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
        if (CurrentTarget == simulatedTarget) simulatedTarget.BeerLost();
        simulatedTarget.beerId = beerId;
        simulatedTarget.BeerFound();
    }
#endif
}
