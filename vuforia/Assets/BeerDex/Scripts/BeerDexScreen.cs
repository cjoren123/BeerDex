using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// De BeerDex (het album) in de losse Unity-testapp: een knop onderaan opent alle bieren,
/// gevangen = sticker, nog niet gevangen = leeg vakje. Zelfde ontwerp als collection.dart in Flutter.
/// In de Flutter-app wordt dit scherm niet gebruikt: daar is er al een albumpagina.
/// </summary>
public class BeerDexScreen : MonoBehaviour
{
    // Elke sticker staat een tikje anders, zoals echt geplakt (zelfde hoeken als in Flutter)
    private static readonly float[] Rotations = { 2f, -1.5f, 1f, -2f, 0.5f, 1.5f, -1f };
    private static readonly Color HeaderBlue = new Color32(0x25, 0x46, 0xA8, 0xFF);
    private static readonly Color KickerColor = new Color32(0xE9, 0xE4, 0xFA, 0xFF);

    private BeerDatabase database;
    private BeerDexBridge userData;
    private CatchGame catchGame;
    private RectTransform root;
    private GameObject page;
    private RectTransform openButton;
    private Text openText;
    private bool resetAsked;

    public bool IsOpen { get { return page != null; } }

    public void Init(BeerDatabase database, BeerDexBridge userData)
    {
        this.database = database;
        this.userData = userData;
        catchGame = GetComponent<CatchGame>();

        GameObject go = new GameObject("BeerDexCanvas");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        go.AddComponent<GraphicRaycaster>();
        root = (RectTransform)go.transform;

        // Zonder EventSystem werken knoppen en scrollen niet
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject events = new GameObject("EventSystem", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        Image button = UIKit.Sticker(root, "OpenBeerDex", UIKit.Yellow, 7, 10);
        openButton = (RectTransform)button.transform.parent;
        UIKit.Place(openButton, new Vector2(0.5f, 0), new Vector2(0, 120 + SafeBottom), new Vector2(640, 124));
        openText = UIKit.Title(button.transform, "", 42, UIKit.Ink, TextAnchor.MiddleCenter);
        UIKit.Stretch(openText.rectTransform);
        MakeButton(button, Open);
        RefreshButton();
    }

    // Raakt je vinger de knop onderaan? Dan mag ScanManager niet ook het kaartje erachter aantikken.
    public bool Covers(Vector2 screenPoint)
    {
        return IsOpen || (openButton.gameObject.activeSelf
            && RectTransformUtility.RectangleContainsScreenPoint(openButton, screenPoint, null));
    }

    void Update()
    {
        if (openButton == null) return;
        // Tijdens het vangspel ligt de dop onderaan: dan staat de knop in de weg
        bool show = !IsOpen && !catchGame.IsPlaying;
        if (openButton.gameObject.activeSelf != show)
        {
            openButton.gameObject.SetActive(show);
            if (show) RefreshButton();
        }
        // De terugknop van Android komt binnen als Escape
        if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    private void RefreshButton()
    {
        openText.text = "MIJN BEERDEX  " + CountCaught() + "/" + database.Count;
    }

    private int CountCaught()
    {
        int count = 0;
        foreach (Beer beer in database.GetAllBeers())
        {
            if (userData.IsCaught(beer.id)) count++;
        }
        return count;
    }

    public void Close()
    {
        if (page != null) Destroy(page);
        page = null;
    }

    public void Open()
    {
        Close();
        resetAsked = false;

        // Alfabetisch, zodat elk bier een vast nummer heeft (#001 is het eerste)
        List<Beer> beers = database.GetAllBeers();
        beers.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        Image paper = UIKit.Panel(root, "BeerDexPage", UIKit.Paper);
        UIKit.Stretch(paper.rectTransform);
        page = paper.gameObject;

        // Blauwe kopbalk (BeerHeader in Flutter)
        float top = SafeTop;
        Image header = UIKit.Panel(page.transform, "Header", HeaderBlue);
        UIKit.Top(header.rectTransform, 210 + top);
        Text kicker = UIKit.Label(header.transform, (CountCaught() + " van " + beers.Count + " gevangen").ToUpper(), 32, KickerColor);
        UIKit.Top(kicker.rectTransform, 50, top + 34);
        kicker.rectTransform.offsetMin += new Vector2(52, 0);
        Text title = UIKit.Title(header.transform, "Mijn BeerDex", 72, UIKit.White);
        UIKit.Top(title.rectTransform, 90, top + 88);
        title.rectTransform.offsetMin += new Vector2(52, 0);
        Image line = UIKit.Panel(page.transform, "Line", UIKit.Ink);
        UIKit.Top(line.rectTransform, 6, 210 + top);

        Image close = UIKit.Sticker(header.transform, "Close", UIKit.White, 6, 6);
        UIKit.Place((RectTransform)close.transform.parent, new Vector2(1, 1), new Vector2(-104, -top - 105), new Vector2(112, 112));
        UIKit.Cross(close.transform, 70, 13);
        MakeButton(close, Close);

        // Alle bieren in drie kolommen
        ScrollRect scroll;
        RectTransform content = UIKit.ScrollList(page.transform, out scroll, 40, 42);
        UIKit.Stretch((RectTransform)scroll.transform, 0, 0, 216 + top, 0);
        UIKit.Stretch(scroll.viewport);
        RectTransform grid = UIKit.Rect(content, "Grid");
        GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(308, 450);
        layout.spacing = new Vector2(32, 42);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 3;
        for (int i = 0; i < beers.Count; i++)
        {
            string number = "#" + (i + 1).ToString("000");
            RectTransform cell = UIKit.Rect(grid, beers[i].id);
            if (userData.IsCaught(beers[i].id)) BeerSticker(cell, beers[i], number, Rotations[i % Rotations.Length]);
            else EmptySlot(cell, beers[i], number);
        }

        // Alleen in de testapp: alles wissen, handig om het vangen nog eens te tonen
        Image reset = UIKit.Sticker(content, "Reset", UIKit.White, 6, 0);
        UIKit.Size(reset.transform.parent.GetComponent<Image>(), 110);
        Text resetText = UIKit.Title(reset.transform, "Testdata wissen", 32, UIKit.Ink, TextAnchor.MiddleCenter);
        UIKit.Stretch(resetText.rectTransform);
        MakeButton(reset, () =>
        {
            if (!resetAsked)
            {
                resetAsked = true;
                resetText.text = "ZEKER? TIK NOG EENS";
                resetText.color = UIKit.Red;
                return;
            }
            userData.ClearTestData();
            Open();
        });
        UIKit.Size(UIKit.Rect(content, "Space"), SafeBottom);
    }

    // Gevangen: sticker met etiket, naam, nummer, hartje en sterren (BeerCard in Flutter)
    private void BeerSticker(RectTransform cell, Beer beer, string number, float angle)
    {
        Image card = UIKit.Sticker(cell, "Sticker", UIKit.White, 5, 8);
        RectTransform edge = (RectTransform)card.transform.parent;
        UIKit.Stretch(edge);
        edge.localRotation = Quaternion.Euler(0, 0, angle);

        Image photo = UIKit.Panel(card.transform, "Photo", beer.GetColor());
        UIKit.Top(photo.rectTransform, 262, 12);
        photo.rectTransform.offsetMin += new Vector2(12, 0);
        photo.rectTransform.offsetMax -= new Vector2(12, 0);
        Texture2D label = Resources.Load<Texture2D>("Labels/" + beer.id);
        if (label != null)
        {
            RectTransform holder = UIKit.Rect(photo.transform, "Holder");
            UIKit.Stretch(holder, 12, 12, 12, 12);
            RawImage picture = UIKit.Rect(holder, "Label").gameObject.AddComponent<RawImage>();
            picture.texture = label;
            picture.raycastTarget = false;
            AspectRatioFitter fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = (float)label.width / label.height;
        }

        if (userData.IsFavorite(beer.id))
        {
            Image heart = UIKit.Icon(photo.transform, "Heart", UIKit.Heart, UIKit.Red, 50);
            UIKit.Place(heart.rectTransform, new Vector2(1, 1), new Vector2(-34, -34), new Vector2(50, 50));
        }

        Text name = UIKit.Title(card.transform, beer.name, 27, UIKit.Ink);
        UIKit.Top(name.rectTransform, 74, 284);
        name.rectTransform.offsetMin += new Vector2(14, 0);
        name.rectTransform.offsetMax -= new Vector2(88, 0);
        UIKit.Fit(name, 15);
        Text num = UIKit.Number(card.transform, number, 42, UIKit.Red, TextAnchor.MiddleRight);
        UIKit.Top(num.rectTransform, 74, 284);
        num.rectTransform.offsetMax -= new Vector2(14, 0);

        int score = userData.GetScore(beer.id);
        for (int i = 0; i < 5; i++)
        {
            Image star = UIKit.Icon(card.transform, "Star" + (i + 1), UIKit.Star, i < score ? UIKit.StarGold : UIKit.PaperDark, 42);
            UIKit.Place(star.rectTransform, new Vector2(0.5f, 0), new Vector2((i - 2) * 50, 38), new Vector2(42, 42));
        }
    }

    // Nog niet gevangen: leeg vakje met stippellijn (EmptySlot in Flutter)
    private void EmptySlot(RectTransform cell, Beer beer, string number)
    {
        Image slot = UIKit.Panel(cell, "Slot", UIKit.White);
        slot.sprite = UIKit.DashedSlot;
        UIKit.Stretch(slot.rectTransform);
        Text num = UIKit.Number(slot.transform, number, 82, UIKit.Slot, TextAnchor.MiddleCenter);
        UIKit.Stretch(num.rectTransform, 10, 10, 90, 180);
        Text style = UIKit.Label(slot.transform, beer.style.ToUpper(), 27, UIKit.Muted, TextAnchor.UpperCenter);
        UIKit.Stretch(style.rectTransform, 20, 20, 262, 20);
    }

    private void MakeButton(Image image, UnityEngine.Events.UnityAction action)
    {
        image.gameObject.AddComponent<Button>().onClick.AddListener(action);
    }

    // Plaats voor de camera-inkeping en de navigatiebalk van de gsm, in eenheden van het canvas
    private float UnitsPerPixel { get { return 1f / Mathf.Min(Screen.width / 1080f, Screen.height / 1920f); } }
    private float SafeTop { get { return (Screen.height - Screen.safeArea.yMax) * UnitsPerPixel; } }
    private float SafeBottom { get { return Screen.safeArea.yMin * UnitsPerPixel; } }
}
