using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Hulpfuncties om UI-elementen (Canvas, Text, Image, Button, InputField, ScrollRect) in code te maken,
/// met dezelfde UnityEngine.UI-componenten als het Canvas in Treasure Hunt (workshop 2).
/// De iconen (afgeronde rechthoek, cirkel, ster, hartje) worden ook in code getekend.
/// </summary>
public static class UIKit
{
    // Huisstijl "Verzamelalbum", dezelfde kleuren als AlbumColors in Flutter (album_style.dart)
    public static readonly Color Paper = new Color32(0xEF, 0xEB, 0xE1, 0xFF);
    public static readonly Color PaperDark = new Color32(0xD8, 0xD2, 0xC4, 0xFF);
    public static readonly Color Ink = new Color32(0x16, 0x15, 0x14, 0xFF);
    public static readonly Color Red = new Color32(0xD2, 0x3A, 0x2A, 0xFF);
    public static readonly Color Yellow = new Color32(0xF2, 0xC2, 0x30, 0xFF);
    public static readonly Color White = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
    public static readonly Color Muted = new Color32(0x6B, 0x65, 0x5C, 0xFF);
    public static readonly Color Slot = new Color32(0xA9, 0xA2, 0x96, 0xFF);
    public static readonly Color StarGold = new Color32(0xC9, 0x9A, 0x14, 0xFF);

    // Dezelfde lettertypes als in de Flutter-app (Resources/Fonts)
    private static Font bodyFont, titleFont, numberFont;
    public static Font BodyFont { get { return LoadFont(ref bodyFont, "Archivo"); } }
    public static Font TitleFont { get { return LoadFont(ref titleFont, "ArchivoBlack-Regular"); } }
    public static Font NumberFont { get { return LoadFont(ref numberFont, "BebasNeue-Regular"); } }

    private static Font LoadFont(ref Font font, string file)
    {
        if (font == null) font = Resources.Load<Font>("Fonts/" + file);
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return font;
    }

    // ------------------------------------------------------------------ sprites

    private static Sprite rounded, circle, star, heart, dashedSlot;

    public static Sprite Rounded { get { if (rounded == null) rounded = MakeRounded(64, 18); return rounded; } }
    public static Sprite Circle { get { if (circle == null) circle = MakeShape(128, CircleAlpha); return circle; } }
    public static Sprite Star { get { if (star == null) star = MakeShape(128, StarAlpha); return star; } }
    public static Sprite Heart { get { if (heart == null) heart = MakeShape(128, HeartAlpha); return heart; } }

    // Leeg vakje in het album: papier met een grijze stippellijn (_DashedBorder in Flutter)
    public static Sprite DashedSlot { get { if (dashedSlot == null) dashedSlot = MakeDashed(154, 225); return dashedSlot; } }

    private static Sprite MakeDashed(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color fill = new Color32(0xE5, 0xE0, 0xD3, 0xFF);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool side = x < 3 || x >= width - 3;
                bool edge = side || y < 3 || y >= height - 3;
                tex.SetPixel(x, y, edge && (side ? y : x) % 17 < 9 ? Slot : fill);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100);
    }

    private static Sprite MakeRounded(int size, int radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0);
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - d + 0.5f)));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    private delegate float AlphaFunction(float x, float y);

    private static Sprite MakeShape(int size, AlphaFunction alpha)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 4 samples per pixel voor zachte randen
                float a = 0;
                for (int s = 0; s < 4; s++)
                {
                    float px = (x + 0.25f + 0.5f * (s % 2)) / size * 2 - 1;
                    float py = (y + 0.25f + 0.5f * (s / 2)) / size * 2 - 1;
                    a += alpha(px, py);
                }
                tex.SetPixel(x, y, new Color(1, 1, 1, a / 4f));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
    }

    private static float CircleAlpha(float x, float y)
    {
        return x * x + y * y <= 0.96f ? 1 : 0;
    }

    private static float HeartAlpha(float x, float y)
    {
        // klassieke hartvergelijking (x² + y² - 1)³ - x²y³ <= 0
        x *= 1.25f; y = y * 1.25f + 0.15f;
        float a = x * x + y * y - 1;
        return a * a * a - x * x * y * y * y <= 0 ? 1 : 0;
    }

    private static float StarAlpha(float x, float y)
    {
        // punt-in-veelhoek voor een ster met 5 punten
        const int points = 5;
        Vector2[] poly = new Vector2[points * 2];
        for (int i = 0; i < points * 2; i++)
        {
            float r = i % 2 == 0 ? 0.98f : 0.42f;
            float angle = Mathf.PI / 2 + i * Mathf.PI / points;
            poly[i] = new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r - 0.06f);
        }
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].y > y) != (poly[j].y > y)) &&
                (x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                inside = !inside;
        }
        return inside ? 1 : 0;
    }

    // ------------------------------------------------------------------ basis

    public static RectTransform Rect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = parent != null ? parent.gameObject.layer : 5;
        return (RectTransform)go.transform;
    }

    public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    // Vast aan de bovenkant, volle breedte
    public static void Top(RectTransform rt, float height, float y = 0)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(0, -y - height);
        rt.offsetMax = new Vector2(0, -y);
    }

    // Vast aan de onderkant, volle breedte
    public static void Bottom(RectTransform rt, float height, float y = 0)
    {
        rt.anchorMin = new Vector2(0, 0);
        rt.anchorMax = new Vector2(1, 0);
        rt.pivot = new Vector2(0.5f, 0);
        rt.offsetMin = new Vector2(0, y);
        rt.offsetMax = new Vector2(0, y + height);
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    public static Image Panel(Transform parent, string name, Color color, bool rounded = false)
    {
        RectTransform rt = Rect(parent, name);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (rounded)
        {
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
        }
        return img;
    }

    public static Image Icon(Transform parent, string name, Sprite sprite, Color color, float size)
    {
        RectTransform rt = Rect(parent, name);
        rt.sizeDelta = new Vector2(size, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = size;
        le.preferredHeight = size;
        return img;
    }

    public static Text Label(Transform parent, string text, int size, Color color,
        TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
    {
        RectTransform rt = Rect(parent, "Text");
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = BodyFont;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public static Button Button(Transform parent, string text, Color color, Color textColor, UnityAction onClick, int fontSize = 34)
    {
        Image img = Panel(parent, "Button", color, true);
        Button button = img.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1, 1, 1, 1);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1);
        colors.selectedColor = Color.white;
        button.colors = colors;
        if (onClick != null) button.onClick.AddListener(onClick);

        Text label = Label(img.transform, text, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(label.rectTransform, 16, 16, 0, 0);
        return button;
    }

    public static void SetButtonText(Button button, string text)
    {
        Text t = button.GetComponentInChildren<Text>();
        if (t != null) t.text = text;
    }

    public static InputField Input(Transform parent, string placeholder, InputField.ContentType contentType)
    {
        Image bg = Panel(parent, "InputField", White, true);
        InputField field = bg.gameObject.AddComponent<InputField>();

        Text text = Label(bg.transform, "", 34, Ink);
        Stretch(text.rectTransform, 28, 28, 8, 8);
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;

        Text ph = Label(bg.transform, placeholder, 34, Muted, TextAnchor.MiddleLeft, FontStyle.Italic);
        Stretch(ph.rectTransform, 28, 28, 8, 8);

        field.textComponent = text;
        field.placeholder = ph;
        field.contentType = contentType;
        field.caretColor = Ink;
        return field;
    }

    public static LayoutElement Size(Component c, float height, float width = -1)
    {
        LayoutElement le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        // flexibleHeight = 0: anders rekt een VerticalLayoutGroup dit element uit om lege ruimte op te vullen
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; le.flexibleHeight = 0; }
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        return le;
    }

    public static VerticalLayoutGroup Column(GameObject go, float spacing, int padding)
    {
        VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = new RectOffset(padding, padding, padding, padding);
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return v;
    }

    public static HorizontalLayoutGroup Row(Transform parent, float height, float spacing)
    {
        RectTransform rt = Rect(parent, "Row");
        HorizontalLayoutGroup h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = true;
        h.childAlignment = TextAnchor.MiddleCenter;
        Size(rt, height);
        return h;
    }

    // Een verticale lijst die kan scrollen. Geeft de "Content" terug waar je items in zet.
    public static RectTransform ScrollList(Transform parent, out ScrollRect scroll, float spacing = 20, int padding = 32)
    {
        RectTransform root = Rect(parent, "ScrollView");
        scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30;

        RectTransform viewport = Rect(root, "Viewport");
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image vpImage = viewport.gameObject.AddComponent<Image>();
        vpImage.color = new Color(0, 0, 0, 0); // nodig om te kunnen slepen

        RectTransform content = Rect(viewport, "Content");
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;
        Column(content.gameObject, spacing, padding);
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        return content;
    }

    public static void Clear(Transform t)
    {
        List<GameObject> children = new List<GameObject>();
        foreach (Transform child in t) children.Add(child.gameObject);
        foreach (GameObject child in children)
        {
            child.SetActive(false);
            Object.Destroy(child);
        }
    }

    // Titel in Archivo Black, altijd in hoofdletters (AlbumText.title in Flutter)
    public static Text Title(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
    {
        Text t = Label(parent, text.ToUpper(), size, color, align);
        t.font = TitleFont;
        return t;
    }

    // Nummers en labels in Bebas Neue (AlbumText.number in Flutter)
    public static Text Number(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
    {
        Text t = Label(parent, text.ToUpper(), size, color, align);
        t.font = NumberFont;
        return t;
    }

    // Tekst kleiner maken als ze niet past
    public static void Fit(Text t, int minSize)
    {
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = minSize;
        t.resizeTextMaxSize = t.fontSize;
        t.verticalOverflow = VerticalWrapMode.Truncate;
    }

    // Kruisje uit twee gedraaide balkjes
    public static void Cross(Transform parent, float length, float thickness)
    {
        for (int i = 0; i < 2; i++)
        {
            Image bar = Panel(parent, "Cross", Ink);
            bar.raycastTarget = false;
            Place(bar.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(length, thickness));
            bar.transform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45 : -45);
        }
    }

    // Vlak met een dikke zwarte rand en een harde schaduw (stickerBox in Flutter).
    // Geeft het gekleurde vlak terug; de rand is de parent daarvan.
    public static Image Sticker(Transform parent, string name, Color color, float border = 5, float shadow = 8)
    {
        Image edge = Panel(parent, name, Ink);
        if (shadow > 0)
        {
            Shadow s = edge.gameObject.AddComponent<Shadow>();
            s.effectColor = Ink;
            s.effectDistance = new Vector2(shadow, -shadow);
            s.useGraphicAlpha = false;
        }
        Image fill = Panel(edge.transform, "Fill", color);
        Stretch(fill.rectTransform, border, border, border, border);
        return fill;
    }

    // Smaakbalkje in vijf blokjes, bv. BITTER ■■■□□ 3/5 (TasteBar in Flutter)
    public static void TasteBar(Transform parent, string label, int value, float height)
    {
        HorizontalLayoutGroup row = Row(parent, height, 5);
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        Size(Title(row.transform, label, 23, Ink), height, 150);
        for (int i = 0; i < 5; i++)
        {
            Image block = Panel(row.transform, "Block" + (i + 1), i < value ? Red : PaperDark);
            Size(block, height * 0.62f).flexibleWidth = 1;
        }
        Size(Number(row.transform, value + "/5", 34, Ink, TextAnchor.MiddleRight), height, 60);
    }

    public static Color Readable(Color background)
    {
        float lum = 0.299f * background.r + 0.587f * background.g + 0.114f * background.b;
        return lum > 0.55f ? Ink : White;
    }
}
