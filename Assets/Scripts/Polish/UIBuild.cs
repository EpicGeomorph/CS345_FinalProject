using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Small helpers for building UI in code, shared by the screens in this folder, plus the one palette and the
// fonts every screen draws with (Design/UI_Spec.md, sections 2 and 3).
public static class UIBuild
{
    // Ink panels carry reading text, paper carries objects, and oxblood is the only accent.
    public static readonly Color InkPanel = new Color32(0x12, 0x11, 0x10, 0xFF);
    public static readonly Color Soot = new Color32(0x1C, 0x1A, 0x18, 0xFF);
    public static readonly Color Lift = new Color32(0x2C, 0x29, 0x25, 0xFF);
    public static readonly Color Paper = new Color(0.93f, 0.89f, 0.80f);
    public static readonly Color AgedPaper = new Color32(0xD8, 0xCC, 0xAE, 0xFF);
    public static readonly Color Graphite = new Color32(0x8C, 0x85, 0x7A, 0xFF);   // text on dark only
    public static readonly Color Ink = new Color32(0x1E, 0x1A, 0x16, 0xFF);
    public static readonly Color FadedInk = new Color32(0x5A, 0x52, 0x48, 0xFF);
    public static readonly Color Oxblood = new Color32(0xA3, 0x20, 0x1B, 0xFF);    // never text on dark
    public static readonly Color Felt = new Color32(0x3B, 0x33, 0x2B, 0xFF);
    public static readonly Color Frame = new Color32(0x15, 0x11, 0x0D, 0xFF);
    public static readonly Color Smoke = Color.black;

    /// <summary>The fonts, loaded once. A missing one falls back to the next plainest, so text always shows.</summary>
    public static class Fonts
    {
        const string DisplayPath = "Fonts & Materials/Anton SDF";
        const string LabelPath = "Fonts & Materials/Oswald Bold SDF";
        const string TypewriterPath = "Fonts/CourierPrime-Regular SDF";
        const string TypewriterBoldPath = "Fonts/CourierPrime-Bold SDF";

        static TMP_FontAsset display;
        static TMP_FontAsset label;
        static TMP_FontAsset typewriter;
        static TMP_FontAsset typewriterBold;
        static bool typewriterLoaded;

        /// <summary>Anton: titles, headlines and stamps.</summary>
        public static TMP_FontAsset Display
        {
            get
            {
                if (display == null) display = Load(DisplayPath, Label);
                return display;
            }
        }

        /// <summary>Oswald Bold: names, labels, keycaps and captions, always in capitals.</summary>
        public static TMP_FontAsset Label
        {
            get
            {
                if (label == null) label = Load(LabelPath, Reading);
                return label;
            }
        }

        /// <summary>Liberation Sans, TextMesh Pro's default: anything read as a sentence.</summary>
        public static TMP_FontAsset Reading => TMP_Settings.defaultFontAsset;

        /// <summary>Courier Prime if it has been added to the project, otherwise null. It is optional, so no warning.</summary>
        public static TMP_FontAsset Typewriter(bool bold)
        {
            if (!typewriterLoaded)
            {
                typewriter = Resources.Load<TMP_FontAsset>(TypewriterPath);
                typewriterBold = Resources.Load<TMP_FontAsset>(TypewriterBoldPath);
                typewriterLoaded = true;
            }
            return bold ? typewriterBold : typewriter;
        }

        static TMP_FontAsset Load(string path, TMP_FontAsset fallback)
        {
            var font = Resources.Load<TMP_FontAsset>(path);
            if (font != null) return font;
            Debug.LogWarning($"Font '{path}' is not in a Resources folder; using {fallback.name} instead.");
            return fallback;
        }
    }

    /// <summary>The same colour at a different opacity.</summary>
    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    /// <summary>A screen-space overlay canvas on its own object, scaled for 1920x1080.</summary>
    public static Canvas OverlayCanvas(GameObject host, int sortingOrder, bool clickable)
    {
        var canvas = host.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        ConfigureScaler(host.AddComponent<CanvasScaler>());
        if (clickable) host.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    /// <summary>Scales a canvas for 1920x1080, so every size in the spec means the same on any screen.</summary>
    public static void ConfigureScaler(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
    }

    public static RectTransform Panel(string name, Transform parent, Color color, bool raycast = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return go.GetComponent<RectTransform>();
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string value, float size, Color color, FontStyles style)
    {
        return Text(name, parent, value, Fonts.Reading, size, color, 0f, style);
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string value, TMP_FontAsset font, float size, Color color,
        float characterSpacing = 0f, FontStyles style = FontStyles.Normal)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.characterSpacing = characterSpacing;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>
    /// Text in the typed-document style: Courier Prime when the project has it, otherwise Liberation Sans.
    /// Sizes are given for Liberation; Courier Prime runs larger, so it is set 2 points smaller.
    /// </summary>
    public static TextMeshProUGUI Typed(string name, Transform parent, string value, float size, Color color, bool bold)
    {
        var text = Text(name, parent, value, Fonts.Reading, size, color);
        Typeset(text, size, bold);
        return text;
    }

    /// <summary>Gives existing text the typed-document style, with the same font choice and sizing as Typed.</summary>
    public static void Typeset(TextMeshProUGUI text, float size, bool bold)
    {
        var typewriter = Fonts.Typewriter(bold);
        text.font = typewriter != null ? typewriter : Fonts.Reading;
        text.fontSize = typewriter != null ? size - 2f : size;
        text.fontStyle = typewriter == null && bold ? FontStyles.Bold : FontStyles.Normal;
    }

    /// <summary>A keyboard key as a small filled chip with its name on it, such as "TAB" or "ESC".</summary>
    public static RectTransform KeyChip(string key, Transform parent, Vector2 size, float fontSize, Color fill, Color labelColor)
    {
        var chip = Panel(key, parent, fill, raycast: false);
        chip.sizeDelta = size;
        Stretch(Text("Label", chip, key, Fonts.Label, fontSize, labelColor).rectTransform);
        return chip;
    }

    /// <summary>
    /// A soft shadow just behind target, reaching spread px past each edge. It is a sibling rather than a child
    /// so that it draws under target's own image; it copies target's place once and does not follow it later.
    /// </summary>
    public static Image Shadow(RectTransform target, float spread, Color color)
    {
        var shadow = Panel("Shadow", target.parent, color, raycast: false);
        shadow.SetSiblingIndex(target.GetSiblingIndex());
        shadow.anchorMin = target.anchorMin;
        shadow.anchorMax = target.anchorMax;
        shadow.pivot = target.pivot;
        shadow.localRotation = target.localRotation;
        shadow.offsetMin = target.offsetMin - Vector2.one * spread;
        shadow.offsetMax = target.offsetMax + Vector2.one * spread;
        var image = shadow.GetComponent<Image>();
        image.sprite = UITextures.Shadow;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = UITextures.ShadowBorder / spread; // squeezes the sprite's soft edge into spread px
        return image;
    }

    /// <summary>Four thin lines around a rect, like a frame or a rubber stamp. Returns their images.</summary>
    public static Image[] Border(RectTransform rect, Color color, float width)
    {
        Vector2[] mins = { new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0) };
        Vector2[] maxs = { new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(1, 1) };
        var lines = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            var line = Panel("Border", rect, color, raycast: false);
            line.anchorMin = mins[i];
            line.anchorMax = maxs[i];
            line.sizeDelta = i < 2 ? new Vector2(0, width) : new Vector2(width, 0);
            line.anchoredPosition = Vector2.zero;
            lines[i] = line.GetComponent<Image>();
        }
        return lines;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
