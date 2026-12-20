using UnityEngine;
using Vuforia;

/// <summary>
/// Hangt aan een Vuforia Cylinder Target (het etiket van één bierflesje).
/// BeerFound() en BeerLost() koppel je aan "On Target Found" en "On Target Lost" van de
/// DefaultObserverEventHandler, net als DinoFound() en DinoLost() in Dino Battle (workshop 1).
/// </summary>
public class BeerTarget : MonoBehaviour
{
    [Tooltip("Id van het bier in beers.json. Leeg = de naam van het target in de Vuforia-database.")]
    public string beerId;

    [Header("Grootte van het flesje (wordt ingevuld door BeerDex > 2. Koppel bier-targets)")]
    public bool hasMeasuredBounds = false;
    public Vector3 localCenter = Vector3.zero;   // midden van het etiket in lokale coördinaten
    public Vector3 localSize = Vector3.zero;     // breedte x hoogte x diepte in lokale coördinaten

    public bool IsTracked { get; private set; }

    private ObserverBehaviour observer;
    private ARInfoCard infoCard;
    private ScanManager scanManager;

    void Start()
    {
        observer = GetComponent<ObserverBehaviour>();
        scanManager = FindFirstObjectByType<ScanManager>();
        if (string.IsNullOrEmpty(beerId) && observer != null) beerId = observer.TargetName;
        if (beerId != null) beerId = beerId.ToLower();
    }

    public void BeerFound()
    {
        IsTracked = true;
        if (scanManager == null) scanManager = FindFirstObjectByType<ScanManager>();
        if (scanManager != null) scanManager.OnBeerFound(this);
    }

    public void BeerLost()
    {
        IsTracked = false;
        if (scanManager != null) scanManager.OnBeerLost(this);
    }

    // ------------------------------------------------------------------ AR-infokaartje

    public ARInfoCard GetOrCreateCard()
    {
        if (infoCard == null)
        {
            GameObject cardObject = new GameObject("ARInfoCard");
            cardObject.transform.SetParent(transform, false);
            infoCard = cardObject.AddComponent<ARInfoCard>();
        }
        return infoCard;
    }

    public void HideCard()
    {
        if (infoCard != null) infoCard.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ afmetingen van het flesje

    // Lokale as die naar de dop van het flesje wijst.
    public Vector3 LocalUp
    {
        get { return observer is ImageTargetBehaviour ? Vector3.forward : Vector3.up; }
    }

    public Vector3 WorldUp
    {
        get { return transform.TransformDirection(LocalUp).normalized; }
    }

    // Hoogte van het etiket in wereldeenheden.
    public float WorldHeight
    {
        get
        {
            float local = Vector3.Dot(GetLocalSize(), Abs(LocalUp));
            return Mathf.Max(0.001f, local * transform.lossyScale.y);
        }
    }

    // Diameter van het flesje in wereldeenheden.
    public float WorldWidth
    {
        get { return Mathf.Max(0.001f, GetLocalSize().x * transform.lossyScale.x); }
    }

    public Vector3 WorldCenter
    {
        get { return transform.TransformPoint(GetLocalCenter()); }
    }

    // Bovenkant van het etiket (daar zetten we het kaartje boven).
    public Vector3 WorldTop
    {
        get { return WorldCenter + WorldUp * (WorldHeight * 0.5f); }
    }

    public Vector3 WorldBottom
    {
        get { return WorldCenter - WorldUp * (WorldHeight * 0.5f); }
    }

    private Vector3 GetLocalSize()
    {
        if (hasMeasuredBounds && localSize.sqrMagnitude > 0) return localSize;

        CylinderTargetBehaviour cylinder = observer as CylinderTargetBehaviour;
        if (cylinder != null)
        {
            float diameter = Mathf.Max(cylinder.TopDiameter, cylinder.BottomDiameter);
            return new Vector3(diameter, cylinder.SideLength, diameter);
        }
        ImageTargetBehaviour image = observer as ImageTargetBehaviour;
        if (image != null)
        {
            Vector2 size = image.GetSize();
            return new Vector3(size.x, 0.001f, size.y);
        }
        return new Vector3(0.07f, 0.2f, 0.07f);
    }

    private Vector3 GetLocalCenter()
    {
        if (hasMeasuredBounds && localSize.sqrMagnitude > 0) return localCenter;
        // Vuforia zet de cylinder target-mesh van y = 0 (onderkant) tot y = SideLength.
        if (observer is CylinderTargetBehaviour) return new Vector3(0, GetLocalSize().y * 0.5f, 0);
        return Vector3.zero;
    }

    private static Vector3 Abs(Vector3 v)
    {
        return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
