using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Het infokaartje dat in AR boven het flesje zweeft (world space Canvas).
/// Het hartje en de sterren hebben een BoxCollider, zodat ScanManager ze kan aantikken
/// met een raycast (zoals de koffietas en de schoen in workshop 3).
/// Wat je aantikt, gaat via BeerDexBridge naar Firestore.
/// </summary>
[DefaultExecutionOrder(1000)]   // na Vuforia, zodat camera en etiket al op hun nieuwe plaats staan
public class ARInfoCard : MonoBehaviour
{
    private const float CardWidth = 600;
    private const float CardHeight = 820;

    private Beer beer;
    private BeerDexBridge userData;   // status per bier + opslaan via Flutter/Firestore
    private BeerTarget target;

    private Image heartImage;
    private Image closeImage;
    private Image catchImage;      // knop "Vang dit bier!"
    private Image resultImage;     // melding na het spel, op de plaats van de knop
    private Text resultText;
    private Image heartBox;
    private Image[] starImages = new Image[5];
    private bool built;

    // Gladgestreken plaats op het scherm (0 = midden, 0.5 = rand), hoogte (deel van het scherm) en afstand
    private Vector2 screenPos;
    private float screenHeight;
    private float smoothDepth;
    private float lastFollowTime = -100;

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

    // Zet het kaartje meteen op zijn plaats; daarna volgt LateUpdate het flesje.
    private void PlaceAboveBottle()
    {
        LookAtCamera look = GetComponent<LookAtCamera>();
        if (look == null) look = gameObject.AddComponent<LookAtCamera>();
        look.keepUpright = false;   // altijd recht op het scherm, ook als je de gsm of het flesje schuin houdt
        look.turnSpeed = 1000f;     // meteen draaien: het gladstrijken gebeurt hieronder

        // Was het flesje maar heel even kwijt? Dan niet verspringen, maar rustig verder volgen.
        bool snap = Time.time - lastFollowTime > 1f;
        if (Camera.main != null) FollowBottle(Camera.main, snap);
    }

    void LateUpdate()
    {
        if (target != null && Camera.main != null) FollowBottle(Camera.main, false);
    }

    // Het kaartje hangt boven het flesje zoals je het op het scherm ziet (niet volgens de hoek van het etiket),
    // is altijd groot genoeg om te lezen en blijft binnen het scherm.
    private void FollowBottle(Camera cam, bool snap)
    {
        Vector3 local = cam.transform.InverseTransformPoint(target.WorldCenter);
        if (local.z < 0.02f) return;   // achter de camera

        // Hoe groot is het beeld op 1 meter? (maal de afstand = grootte bij het flesje)
        float viewHeight = 2f / cam.projectionMatrix.m11;
        float viewWidth = 2f / cam.projectionMatrix.m00;
        float aspect = viewWidth / viewHeight;

        Vector2 bottle = new Vector2(local.x / (local.z * viewWidth), local.y / (local.z * viewHeight));
        float label = target.WorldHeight / (local.z * viewHeight);
        bool bottleInView = Mathf.Abs(bottle.x) < 0.5f && Mathf.Abs(bottle.y) < 0.5f;

        float height = Mathf.Min(Mathf.Clamp(label * 1.5f, 0.46f, 0.54f), 0.85f * aspect * CardHeight / CardWidth);
        Vector2 wanted = bottle + Vector2.up * (label * 0.6f + height * 0.5f);
        if (bottleInView)
        {
            float maxX = Mathf.Max(0f, 0.48f - height * CardWidth / CardHeight / aspect * 0.5f);
            float maxY = Mathf.Max(0f, 0.48f - height * 0.5f);
            wanted.x = Mathf.Clamp(wanted.x, -maxX, maxX);
            wanted.y = Mathf.Clamp(wanted.y, -maxY, maxY);
        }

        if (snap)
        {
            screenPos = wanted;
            screenHeight = height;
            smoothDepth = local.z;
        }
        else if (target.IsTracked)   // etiket even kwijt? Dan blijft het kaartje gewoon staan
        {
            // Kleine verschillen zijn trillingen van de tracking: heel traag volgen.
            // Grote verschillen zijn echte bewegingen: snel volgen.
            float move = Vector2.Distance(wanted, screenPos);
            float speed = Mathf.Lerp(0.8f, 10f, Mathf.InverseLerp(0.015f, 0.12f, move));
            screenPos = Vector2.Lerp(screenPos, wanted, 1f - Mathf.Exp(-speed * Time.deltaTime));
            float slow = 1f - Mathf.Exp(-1.5f * Time.deltaTime);
            screenHeight = Mathf.Lerp(screenHeight, height, slow);
            smoothDepth = Mathf.Lerp(smoothDepth, local.z, slow);
        }
        lastFollowTime = Time.time;

        // Iets dichter bij de camera dan het flesje (even groot op het scherm), zodat het er nooit in verdwijnt
        float depth = Mathf.Max(smoothDepth * 0.5f, smoothDepth - target.WorldWidth);
        float bob = Mathf.Sin(Time.time * 1.6f) * 0.004f;   // zacht zweven met een sinus (workshop 3)
        Vector3 cardLocal = new Vector3(screenPos.x * viewWidth, (screenPos.y + bob) * viewHeight, 1f) * depth;
        transform.position = cam.transform.TransformPoint(cardLocal);

        transform.localScale = Vector3.one * (screenHeight * viewHeight * depth / CardHeight);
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

        // Papieren kaart met dikke zwarte rand en harde schaduw, zoals de stickers in de Flutter-app
        Image paper = UIKit.Sticker(transform, "Background", UIKit.Paper, 6, 12);
        UIKit.Stretch((RectTransform)paper.transform.parent);

        // Rode kopbalk met brouwerij en naam (BeerHeader in Flutter)
        Image band = UIKit.Panel(paper.transform, "Band", UIKit.Red);
        UIKit.Top(band.rectTransform, 150);
        Text brewery = UIKit.Label(band.transform, database.GetBreweryName(beer).ToUpper(), 23, new Color32(0xF6, 0xE4, 0xDF, 0xFF));
        UIKit.Stretch(brewery.rectTransform, 28, 120, 18, 100);
        UIKit.Fit(brewery, 14);
        Text name = UIKit.Title(band.transform, beer.name, 50, UIKit.White);
        UIKit.Stretch(name.rectTransform, 28, 120, 50, 12);   // rechts plaats voor het kruisje
        UIKit.Fit(name, 24);
        Image line = UIKit.Panel(paper.transform, "Line", UIKit.Ink);
        UIKit.Top(line.rectTransform, 6, 150);

        // Kruisje rechtsboven om het kaartje te sluiten
        closeImage = UIKit.Sticker(transform, "Close", UIKit.White, 5, 5);
        UIKit.Place((RectTransform)closeImage.transform.parent, new Vector2(1, 1), new Vector2(-66, -80), new Vector2(78, 78));
        UIKit.Cross(closeImage.transform, 50, 9);
        AddCollider(closeImage.gameObject, 110);

        // Inhoud
        RectTransform body = UIKit.Rect(transform, "Body");
        UIKit.Stretch(body, 34, 34, 184, 248);
        UIKit.Column(body.gameObject, 10, 0);

        HorizontalLayoutGroup badges = UIKit.Row(body, 54, 14);
        badges.childForceExpandWidth = false;
        badges.childAlignment = TextAnchor.MiddleLeft;
        Badge(badges.transform, beer.style, 330);
        Badge(badges.transform, beer.abv.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "% alc.", 188);
        UIKit.Size(UIKit.Rect(body, "Space"), 2);

        UIKit.TasteBar(body, "Bitter", beer.bitter, 38);
        UIKit.TasteBar(body, "Zoet", beer.sweet, 38);
        UIKit.TasteBar(body, "Fruitig", beer.fruity, 38);
        UIKit.TasteBar(body, "Moutig", beer.malty, 38);
        UIKit.Size(UIKit.Rect(body, "Space"), 2);

        Fact(body, "Glas", beer.glass);
        Fact(body, "Schenken", beer.servingTemp);

        // Knop om het vangspel te starten (op de gsm is er geen toets C)
        catchImage = UIKit.Sticker(transform, "CatchButton", UIKit.Yellow);
        UIKit.Place((RectTransform)catchImage.transform.parent, new Vector2(0.5f, 0), new Vector2(0, 190), new Vector2(532, 88));
        UIKit.Stretch(UIKit.Title(catchImage.transform, "Vang dit bier!", 36, UIKit.Ink, TextAnchor.MiddleCenter).rectTransform);
        catchImage.gameObject.AddComponent<BoxCollider>().size = new Vector3(532, 92, 20);

        // Na één poging staat hier het resultaat in plaats van de knop
        resultImage = UIKit.Sticker(transform, "Result", UIKit.White, 5, 0);
        UIKit.Place((RectTransform)resultImage.transform.parent, new Vector2(0.5f, 0), new Vector2(0, 190), new Vector2(532, 88));
        resultText = UIKit.Title(resultImage.transform, "", 28, UIKit.Ink, TextAnchor.MiddleCenter);
        UIKit.Stretch(resultText.rectTransform, 12, 12, 0, 0);

        // Onderste rij: hartje + 5 sterren (met colliders om aan te tikken)
        heartBox = UIKit.Sticker(transform, "HeartBox", UIKit.White, 5, 5);
        UIKit.Place((RectTransform)heartBox.transform.parent, new Vector2(0, 0), new Vector2(78, 76), new Vector2(88, 88));
        heartImage = UIKit.Icon(heartBox.transform, "Heart", UIKit.Heart, UIKit.Ink, 58);
        UIKit.Place(heartImage.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58, 58));
        AddCollider(heartImage.gameObject, 100);

        for (int i = 0; i < 5; i++)
        {
            starImages[i] = UIKit.Icon(transform, "Star" + (i + 1), UIKit.Star, UIKit.Slot, 74);
            UIKit.Place(starImages[i].rectTransform, new Vector2(0, 0), new Vector2(188 + i * 85, 76), new Vector2(74, 74));
            AddCollider(starImages[i].gameObject, 84);
        }
    }

    // Geel plaatje met zwarte rand (NumBadge in Flutter)
    private void Badge(Transform parent, string text, float width)
    {
        Image badge = UIKit.Sticker(parent, "Badge", UIKit.Yellow, 4, 0);
        UIKit.Size(badge.transform.parent.GetComponent<Image>(), 54, width);
        Text t = UIKit.Number(badge.transform, text, 34, UIKit.Ink, TextAnchor.MiddleCenter);
        UIKit.Stretch(t.rectTransform, 10, 10, 2, 0);
        UIKit.Fit(t, 18);
    }

    private void Fact(Transform parent, string label, string value)
    {
        HorizontalLayoutGroup row = UIKit.Row(parent, 36, 5);
        row.childForceExpandWidth = false;
        UIKit.Size(UIKit.Title(row.transform, label, 23, UIKit.Ink), 36, 190);
        Text t = UIKit.Label(row.transform, value, 27, UIKit.Muted);
        UIKit.Size(t, 36).flexibleWidth = 1;
        UIKit.Fit(t, 16);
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

        bool favorite = userData.IsFavorite(beer.id);
        heartBox.color = favorite ? UIKit.Red : UIKit.White;
        heartImage.color = favorite ? UIKit.White : UIKit.Ink;
        int score = userData.GetScore(beer.id);
        for (int i = 0; i < 5; i++)
        {
            starImages[i].color = i < score ? UIKit.StarGold : UIKit.PaperDark;
        }

        // Je krijgt één poging per scan: daarna komt het resultaat in de plaats van de knop
        bool caught = userData.IsCaught(beer.id);
        bool canCatch = userData.CanCatch(beer.id);
        catchImage.transform.parent.gameObject.SetActive(canCatch);
        resultImage.transform.parent.gameObject.SetActive(!canCatch);
        resultImage.color = caught ? UIKit.White : UIKit.PaperDark;
        resultText.text = caught ? "GEVANGEN! IN JE BEERDEX" : "ONTSNAPT! SCAN OPNIEUW";
        resultText.color = caught ? UIKit.Red : UIKit.Muted;
    }

    /// <summary>Wordt opgeroepen door ScanManager als de raycast iets op dit kaartje raakt.</summary>
    /// <returns>true als er iets aangetikt werd.</returns>
    public bool HandleTap(Transform hit)
    {
        if (beer == null) return false;

        if (hit == closeImage.transform)
        {
            // ScanManager toont het opnieuw als je het flesje opnieuw scant (even uit beeld en terug)
            gameObject.SetActive(false);
            return true;
        }
        if (hit == catchImage.transform)
        {
            userData.StartCatchGame();   // verbergt het kaartje; na het spel komt het terug
            return true;
        }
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
