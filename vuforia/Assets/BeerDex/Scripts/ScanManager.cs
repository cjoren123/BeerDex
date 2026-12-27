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

    [Tooltip("Zo lang (in seconden) blijft het kaartje staan als het etiket even kwijt is.")]
    public float lostDelay = 1.5f;
    [Tooltip("Zo lang als Vuforia het flesje nog volgt in beeld, maar het etiket even niet herkent.")]
    public float extendedDelay = 4f;
    private float lastSeenTime;   // wanneer zag de camera het etiket van CurrentTarget voor het laatst?
    private BeerDexScreen album;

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
    }

    public void OnBeerFound(BeerTarget target)
    {
        if (!scanningEnabled || bridge == null || !bridge.IsReady) return;

        // Hetzelfde etiket was maar heel even kwijt: het kaartje staat er nog (of is weggeklikt), dus niets doen
        if (target == CurrentTarget && CurrentBeer != null && CurrentBeer.id == target.beerId) return;
        if (IsBusy) return;

        Beer beer = database.GetBeer(target.beerId);
        if (beer == null)
        {
            Debug.LogWarning("Geen bier met id '" + target.beerId + "' in Firestore.");
            bridge.Status("Onbekend bier: " + target.beerId);
            return;
        }

        if (CurrentTarget != null && CurrentTarget != target) CurrentTarget.HideCard();
        lastSeenTime = Time.time;
        CurrentTarget = target;
        CurrentBeer = beer;
        bridge.NewCatchChance(beer.id);   // opnieuw gescand: een ontsnapt bier mag je nog eens proberen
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

    // Vangspel bezig of BeerDex open: dan niets verbergen en niets nieuws scannen
    private bool IsBusy
    {
        get
        {
            if (album == null) album = GetComponent<BeerDexScreen>();
            return (catchGame != null && catchGame.IsPlaying) || (album != null && album.IsOpen);
        }
    }

    // Is het flesje echt weg? Dan verdwijnt het kaartje, en toont een nieuwe scan het opnieuw
    // (ook als je het met het kruisje had gesloten).
    private void CheckLost()
    {
        if (CurrentTarget.IsLabelVisible && CurrentTarget.IsInView) { lastSeenTime = Time.time; return; }

        bool stillFollowed = CurrentTarget.IsTracked && CurrentTarget.IsInView;
        if (Time.time - lastSeenTime < (stillFollowed ? extendedDelay : lostDelay)) return;
        CurrentTarget.HideCard();
        CurrentTarget = null;
        CurrentBeer = null;
        if (bridge != null) bridge.BeerLost();
    }

    // On Target Found komt op de gsm maar één keer (Vuforia blijft het flesje volgen).
    // Daarom kijken we zelf of er een etiket in beeld is als we er geen meer hebben.
    private void LookForLabel()
    {
        foreach (BeerTarget t in BeerTarget.All)
        {
            if (t == CurrentTarget || !t.IsLabelVisible || !t.IsInView || database.GetBeer(t.beerId) == null) continue;
            OnBeerFound(t);
            return;
        }
    }

    void Update()
    {
        if (!scanningEnabled) return;
        if (IsBusy) { lastSeenTime = Time.time; return; }   // het bier blijft "actief"
        if (CurrentTarget != null) CheckLost();
        if (CurrentTarget == null || Time.time - lastSeenTime > 0.5f) LookForLabel();
        if (CurrentTarget == null) return;
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame) return;
        if (album != null && album.Covers(Pointer.current.position.ReadValue())) return;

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

    // Na het vangspel het kaartje terug tonen, ook als het etiket net even kwijt is.
    public void ShowCardAgain()
    {
        if (CurrentTarget == null || CurrentBeer == null) return;
        lastSeenTime = Time.time;
        CurrentTarget.GetOrCreateCard().Show(CurrentBeer, CurrentTarget, database, bridge);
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
    private GameObject simulatedBottle;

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
        }
        // Flesje met het etiket van dit bier, voorkant naar de camera
        if (simulatedBottle != null) Destroy(simulatedBottle);
        Beer beer = database.GetBeer(beerId);
        simulatedBottle = BottleBuilder.Build(simulatedTarget.transform, beerId, beer != null ? beer.GetColor() : Color.white, 0.2f);
        simulatedBottle.transform.localRotation = Quaternion.Euler(0, 180, 0);
        if (CurrentTarget == simulatedTarget) CurrentTarget = null;   // telt als een nieuwe scan
        simulatedTarget.beerId = beerId;
        simulatedTarget.BeerFound();
    }
#endif
}
