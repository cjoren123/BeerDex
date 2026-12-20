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
    // Kleuren van de app (bruin + goud, zoals bier)
    public static readonly Color Background = new Color32(0x1C, 0x14, 0x10, 0xFF);
    public static readonly Color Surface = new Color32(0x2B, 0x20, 0x19, 0xFF);
    public static readonly Color SurfaceLight = new Color32(0x3B, 0x2D, 0x23, 0xFF);
    public static readonly Color Accent = new Color32(0xF2, 0xA9, 0x00, 0xFF);
    public static readonly Color AccentDark = new Color32(0xB3, 0x6B, 0x00, 0xFF);
    public static readonly Color TextColor = new Color32(0xFF, 0xF4, 0xE0, 0xFF);
    public static readonly Color TextMuted = new Color32(0xC8, 0xB8, 0xA0, 0xFF);
    public static readonly Color Danger = new Color32(0xE5, 0x4B, 0x4B, 0xFF);
    public static readonly Color Success = new Color32(0x5C, 0xC2, 0x6B, 0xFF);

    private static Font font;
    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    // ------------------------------------------------------------------ sprites

    private static Sprite rounded, circle, star, heart;

    public static Sprite Rounded { get { if (rounded == null) rounded = MakeRounded(64, 18); return rounded; } }
    public static Sprite Circle { get { if (circle == null) circle = MakeShape(128, CircleAlpha); return circle; } }
    public static Sprite Star { get { if (star == null) star = MakeShape(128, StarAlpha); return star; } }
    public static Sprite Heart { get { if (heart == null) heart = MakeShape(128, HeartAlpha); return heart; } }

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
        t.font = Font;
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
        Image bg = Panel(parent, "InputField", SurfaceLight, true);
        InputField field = bg.gameObject.AddComponent<InputField>();

        Text text = Label(bg.transform, "", 34, TextColor);
        Stretch(text.rectTransform, 28, 28, 8, 8);
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;

        Text ph = Label(bg.transform, placeholder, 34, TextMuted, TextAnchor.MiddleLeft, FontStyle.Italic);
        Stretch(ph.rectTransform, 28, 28, 8, 8);

        field.textComponent = text;
        field.placeholder = ph;
        field.contentType = contentType;
        field.caretColor = Accent;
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

    // Balkje van 0 tot 5 voor het smaakprofiel
    public static void TasteBar(Transform parent, string label, int value, Color color, float height, int fontSize)
    {
        HorizontalLayoutGroup row = Row(parent, height, 16);
        row.childForceExpandWidth = false;

        Text name = Label(row.transform, label, fontSize, TextMuted);
        Size(name, height, fontSize * 5);

        Image track = Panel(row.transform, "Track", SurfaceLight, true);
        LayoutElement le = Size(track, height * 0.5f);
        le.flexibleWidth = 1;

        Image fill = Panel(track.transform, "Fill", color, true);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value / 5f), 1);
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
    }

    public static Color Readable(Color background)
    {
        float lum = 0.299f * background.r + 0.587f * background.g + 0.114f * background.b;
        return lum > 0.55f ? new Color(0.12f, 0.08f, 0.05f) : TextColor;
    }
}
