using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Het infokaartje dat in AR boven het flesje zweeft (world space Canvas).
/// Het hartje en de sterren hebben een BoxCollider, zodat ScanManager ze kan aantikken
/// met een raycast (zoals de koffietas en de schoen in workshop 3).
/// Wat je aantikt, gaat via BeerDexBridge naar Firestore.
/// </summary>
public class ARInfoCard : MonoBehaviour
{
    private const float CardWidth = 600;
    private const float CardHeight = 820;

    private Beer beer;
    private BeerDexBridge userData;   // status per bier + opslaan via Flutter/Firestore
    private BeerTarget target;

    private Image heartImage;
    private Image[] starImages = new Image[5];
    private Text statusText;
    private bool built;

    public void Show(Beer beer, BeerTarget target, BeerDatabase database, BeerDexBridge userData)
    {
        this.beer = beer;
        this.target = target;
        this.userData = userData;

        if (built) UIKit.Clear(transform);
        Build(database);
        built = true;

        PlaceAboveBottle();
        gameObject.SetActive(true);
        Refresh();
    }

    // Zet het kaartje net boven het flesje en schaal het op de grootte van het flesje.
    private void PlaceAboveBottle()
    {
        float bottleHeight = target.WorldHeight;
        float worldHeight = bottleHeight * 0.85f;                 // kaartje = 85% van de hoogte van het etiket
        float scale = worldHeight / CardHeight;
        float parentScale = Mathf.Max(0.0001f, transform.parent.lossyScale.x);
        transform.localScale = Vector3.one * (scale / parentScale);

        Vector3 worldPos = target.WorldTop + target.WorldUp * (worldHeight * 0.5f + bottleHeight * 0.12f);
        transform.position = worldPos;

        Bobbing bobbing = GetComponent<Bobbing>();
        if (bobbing == null) bobbing = gameObject.AddComponent<Bobbing>();
        bobbing.bobSpeed = 1.6f;
        bobbing.bobHeight = 0.025f;
        bobbing.scale = bottleHeight / parentScale;
        bobbing.ResetStartY();

        LookAtCamera look = GetComponent<LookAtCamera>();
        if (look == null) look = gameObject.AddComponent<LookAtCamera>();
        look.keepUpright = true;
        if (Camera.main != null)
        {
            Vector3 dir = transform.position - Camera.main.transform.position;
            dir.y = 0;
            if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    private void Build(BeerDatabase database)
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2;
        }
        RectTransform root = (RectTransform)transform;
        root.sizeDelta = new Vector2(CardWidth, CardHeight);
        root.pivot = new Vector2(0.5f, 0.5f);

        Color beerColor = beer.GetColor();

        // Achtergrond
        Image bg = UIKit.Panel(transform, "Background", new Color(0.11f, 0.08f, 0.06f, 0.92f), true);
        UIKit.Stretch(bg.rectTransform);

        // Gekleurde band bovenaan in de kleur van het bier
        Image band = UIKit.Panel(transform, "Band", beerColor, true);
        UIKit.Top(band.rectTransform, 150);
        Text name = UIKit.Label(band.transform, beer.name, 54, UIKit.Readable(beerColor), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Stretch(name.rectTransform, 20, 20, 10, 50);
        name.resizeTextForBestFit = true;
        name.resizeTextMinSize = 30;
        name.resizeTextMaxSize = 54;
        name.verticalOverflow = VerticalWrapMode.Truncate;
        Text brewery = UIKit.Label(band.transform, database.GetBreweryName(beer), 26, UIKit.Readable(beerColor), TextAnchor.MiddleCenter);
        UIKit.Bottom(brewery.rectTransform, 50, 8);

        // Inhoud
        RectTransform body = UIKit.Rect(transform, "Body");
        UIKit.Stretch(body, 34, 34, 170, 150);
        UIKit.Column(body.gameObject, 12, 0);

        HorizontalLayoutGroup chips = UIKit.Row(body, 56, 14);
        Chip(chips.transform, beer.style);
        Chip(chips.transform, beer.abv.ToString("0.0") + "% alc.");

        UIKit.TasteBar(body, "Bitter", beer.bitter, UIKit.Accent, 40, 26);
        UIKit.TasteBar(body, "Zoet", beer.sweet, UIKit.Accent, 40, 26);
        UIKit.TasteBar(body, "Fruitig", beer.fruity, UIKit.Accent, 40, 26);
        UIKit.TasteBar(body, "Moutig", beer.malty, UIKit.Accent, 40, 26);

        Text glass = UIKit.Label(body, "Glas: " + beer.glass + "\nSchenken op " + beer.servingTemp, 26, UIKit.TextColor);
        UIKit.Size(glass, 74);

        statusText = UIKit.Label(body, "", 26, UIKit.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.Size(statusText, 36);

        // Onderste rij: hartje + 5 sterren (met colliders om aan te tikken)
        RectTransform bottom = UIKit.Rect(transform, "Actions");
        UIKit.Bottom(bottom, 130, 10);
        HorizontalLayoutGroup row = bottom.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = 10;
        row.childControlWidth = false;
        row.childControlHeight = false;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        heartImage = UIKit.Icon(bottom, "Heart", UIKit.Heart, UIKit.TextMuted, 92);
        AddCollider(heartImage.gameObject, 100);
        RectTransform gap = UIKit.Rect(bottom, "Gap");
        gap.sizeDelta = new Vector2(24, 10);
        for (int i = 0; i < 5; i++)
        {
            starImages[i] = UIKit.Icon(bottom, "Star" + (i + 1), UIKit.Star, UIKit.TextMuted, 72);
            AddCollider(starImages[i].gameObject, 80);
        }

        Text hint = UIKit.Label(transform, "Tik op het hartje of de sterren", 22, UIKit.TextMuted, TextAnchor.MiddleCenter);
        UIKit.Bottom(hint.rectTransform, 30, 128);
    }

    private void Chip(Transform parent, string text)
    {
        Image chip = UIKit.Panel(parent, "Chip", UIKit.SurfaceLight, true);
        Text t = UIKit.Label(chip.transform, text, 26, UIKit.TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Stretch(t.rectTransform, 10, 10, 0, 0);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 16;
        t.resizeTextMaxSize = 26;
    }

    private void AddCollider(GameObject go, float size)
    {
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(size, size, 20);
    }

    // Kleuren van hartje, sterren en status opnieuw zetten.
    public void Refresh()
    {
        if (beer == null || userData == null || heartImage == null) return;

        heartImage.color = userData.IsFavorite(beer.id) ? UIKit.Danger : UIKit.TextMuted;
        int score = userData.GetScore(beer.id);
        for (int i = 0; i < 5; i++)
        {
            starImages[i].color = i < score ? UIKit.Accent : new Color(1, 1, 1, 0.25f);
        }
        statusText.text = userData.IsCaught(beer.id) ? "Gevangen! Staat in je BeerDex" : "Nog niet gevangen";
        statusText.color = userData.IsCaught(beer.id) ? UIKit.Success : UIKit.Accent;
    }

    /// <summary>Wordt opgeroepen door ScanManager als de raycast iets op dit kaartje raakt.</summary>
    /// <returns>true als er iets aangetikt werd.</returns>
    public bool HandleTap(Transform hit)
    {
        if (beer == null) return false;

        if (hit == heartImage.transform)
        {
            userData.ToggleFavorite(beer.id);
            StartCoroutine(Pop(hit));
            Refresh();
            return true;
        }
        for (int i = 0; i < 5; i++)
        {
            if (hit == starImages[i].transform)
            {
                int score = i + 1;
                // Nog eens op dezelfde ster tikken = score weghalen
                userData.SetScore(beer.id, userData.GetScore(beer.id) == score ? 0 : score);
                StartCoroutine(Pop(hit));
                Refresh();
                return true;
            }
        }
        return false;
    }

    // Klein "pop"-effect: even groter en terug
    private System.Collections.IEnumerator Pop(Transform t)
    {
        float time = 0;
        while (time < 0.25f)
        {
            time += Time.deltaTime;
            float s = 1 + Mathf.Sin(time / 0.25f * Mathf.PI) * 0.35f;
            t.localScale = Vector3.one * s;
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
