using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Small helpers for building UI in code, shared by the screens in this folder, plus the one palette and the
// fonts every screen draws with (Design/UI_Spec.md, sections 2 and 3).
public static class UIBuild
{
    // Ink panels carry reading text, paper carries objects, and brass is the only accent: bars, keys, rules and marks.
    // On paper, text stays Ink and brass only marks. Oxblood is kept for stamps (CONFIRMED, CASE CLOSED) and red
    // lights in the world (the CCTV REC dot, the title screen's spire), and pen ink for the detective's handwriting on paper.
    public static readonly Color InkPanel = new Color32(0x12, 0x11, 0x10, 0xFF);
    public static readonly Color Soot = new Color32(0x1C, 0x1A, 0x18, 0xFF);
    public static readonly Color Lift = new Color32(0x2C, 0x29, 0x25, 0xFF);
    public static readonly Color Paper = new Color(0.93f, 0.89f, 0.80f);
    public static readonly Color AgedPaper = new Color32(0xD8, 0xCC, 0xAE, 0xFF);
    public static readonly Color Graphite = new Color32(0x8C, 0x85, 0x7A, 0xFF);   // text on dark only
    public static readonly Color Ink = new Color32(0x1E, 0x1A, 0x16, 0xFF);
    public static readonly Color FadedInk = new Color32(0x5A, 0x52, 0x48, 0xFF);
    public static readonly Color Oxblood = new Color32(0xA3, 0x20, 0x1B, 0xFF);    // stamps and red lights only; never text on dark
    public static readonly Color Brass = new Color32(0xC9, 0xA5, 0x5A, 0xFF);
    public static readonly Color PenInk = new Color32(0x1F, 0x2A, 0x44, 0xFF);     // handwriting on paper only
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

    const string DesaturatePath = "Materials/UIDesaturate";
    static readonly Color DesaturateTint = new Color(0.86f, 0.86f, 0.86f);   // only dims the colour; used if the material is missing
    static Material desaturate;
    static bool desaturateLoaded;

    /// <summary>Shows a person's picture in grey, since colour is kept for evidence. Also resets the image to full alpha.</summary>
    public static void Desaturate(Image image)
    {
        if (!desaturateLoaded)
        {
            desaturate = Resources.Load<Material>(DesaturatePath);
            if (desaturate == null) Debug.LogWarning($"Material '{DesaturatePath}' is not in a Resources folder; people are tinted instead.");
            desaturateLoaded = true;
        }
        image.material = desaturate;
        image.color = desaturate != null ? Color.white : DesaturateTint;
    }

    /// <summary>One sprite of a sliced sheet in a Resources folder, so any scene can show it.</summary>
    public static Sprite SheetSprite(string sheet, string spriteName)
    {
        foreach (var sprite in Resources.LoadAll<Sprite>(sheet))
        {
            if (sprite.name == spriteName) return sprite;
        }
        throw new MissingReferenceException($"No sprite '{spriteName}' in Resources/{sheet}.");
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

    /// <summary>
    /// A menu row, as on the pause menu and the title screen: a label in capitals beside a short lead bar. The menu
    /// decides which row is selected, so the mouse and the keys share one choice; the row only reports the pointer to
    /// it. The label sits left unless centred, and is Paper at rest unless restColor says otherwise.
    /// </summary>
    public static MenuRow Row(string label, Transform parent, Vector2 size, float fontSize, Action hovered, Action clicked,
        bool centred = false, Color? restColor = null)
    {
        var rect = Panel(label, parent, WithAlpha(Paper, 0f));   // the paper fill, and the pointer's target across the whole row
        rect.sizeDelta = size;
        var row = rect.gameObject.AddComponent<MenuRow>();
        row.Build(label, fontSize, hovered, clicked, centred, restColor ?? Paper);
        return row;
    }

    /// <summary>
    /// The look of a Row. At rest it is a label beside a graphite bar; selected, it fills with paper, the label
    /// turns ink and steps right and the bar turns brass, so selection is never shown by colour alone.
    /// </summary>
    public sealed class MenuRow : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        const float LabelLeft = 28f;
        const float LabelSpacing = 6f;
        const float SelectShift = 8f;
        static readonly Vector2 LeadSize = new Vector2(6, 30);
        const float StateSeconds = 0.12f;

        Image fill;
        Image lead;
        TextMeshProUGUI text;
        Action onHover;
        Action onClick;
        Color restColor;
        float labelRight;
        float progress;

        /// <summary>Whether this is the menu's current row. The row eases into or out of its selected look.</summary>
        public bool Selected { get; set; }

        public void Build(string label, float fontSize, Action hovered, Action clicked, bool centred, Color rest)
        {
            onHover = hovered;
            onClick = clicked;
            restColor = rest;
            labelRight = centred ? -LabelLeft : 0f;   // a centred label keeps the same margin on both sides, so it stays on the row's middle
            fill = GetComponent<Image>();

            var bar = Panel("Lead", transform, Graphite, raycast: false);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0f, 0.5f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = LeadSize;
            lead = bar.GetComponent<Image>();

            text = Text("Label", transform, "", Fonts.Label, fontSize, Paper, LabelSpacing);
            text.alignment = centred ? TextAlignmentOptions.Center : TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform);
            SetLabel(label);
            Apply();
        }

        /// <summary>Changes the words on the row, as for a "click again" check.</summary>
        public void SetLabel(string label) => text.text = label.ToUpperInvariant();

        public void OnPointerEnter(PointerEventData eventData) => onHover();

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) onClick();
        }

        void Update()
        {
            progress = Mathf.MoveTowards(progress, Selected ? 1f : 0f, Time.unscaledDeltaTime / StateSeconds);
            Apply();
        }

        void Apply()
        {
            float k = UITween.EaseOutCubic(progress);
            fill.color = WithAlpha(Paper, k);
            lead.color = Color.Lerp(Graphite, Brass, k);
            text.color = Color.Lerp(restColor, Ink, k);
            float shift = SelectShift * k;
            text.rectTransform.offsetMin = new Vector2(LabelLeft + shift, 0f);
            text.rectTransform.offsetMax = new Vector2(labelRight + shift, 0f);
        }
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
