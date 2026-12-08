using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The look of one button the ConversationManager spawns, added by DialogueSkin (Design/UI_Spec.md, 4.1).
// An option becomes a quiet row with a small keycap for its number key; while it is selected it lifts, its text
// steps right, a brass lead bar grows on its left and its keycap turns brass. Continue and End are not drawn as
// rows at all: they become a "[SPACE] CONTINUE" hint whose keycap flashes brass when pressed.
// The manager fades each button through its background image, so everything drawn here follows that alpha.
public class ChoiceRowSkin : MonoBehaviour
{
    const float LeadWidth = 4f;
    static readonly Vector2 NumberKeySize = new Vector2(26, 26);
    const float NumberKeyX = 16f;
    const float TextInset = 56f;          // the number key and the gaps round it
    const float TextRightPad = 12f;
    const float RestTextAlpha = 0.78f;
    const float RestKeyAlpha = 0.6f;      // the number key's outline at rest
    const float SelectShift = 6f;         // the selected text also moves, so selection is never shown by colour alone
    const float LiftPixels = 2f;
    const float LeadSeconds = 0.1f;
    const float ShiftSeconds = 0.12f;
    const float PressSeconds = 0.08f;
    const float PressAlpha = 0.25f;
    const float EnterSeconds = 0.14f;
    const float EnterStagger = 0.04f;
    const float EnterDrop = 8f;

    static readonly Vector2 HintKeySize = new Vector2(56, 24);
    const float HintGap = 10f;            // between the SPACE key and its word

    DialogueSkin owner;
    Image background;
    TextMeshProUGUI label;
    RectTransform body;
    CanvasGroup bodyGroup;
    Image fill;
    RectTransform lead;
    RectTransform key;
    Image keyFace;
    Image[] keyOutline;
    TextMeshProUGUI keyLabel;
    float enterStart;
    float leadProgress;
    float shiftProgress;
    float pressedUntil = -1f;
    bool wasSelected;
    bool backOut;

    public UIConversationButton ConversationButton { get; private set; }

    public bool IsOption => ConversationButton.ButtonType == UIConversationButton.eButtonType.Option;

    public string Text => label.text;

    /// <summary>How wide a Continue or End hint is: its key, the gap and its word.</summary>
    public float PreferredWidth => HintKeySize.x + HintGap + label.preferredWidth;

    /// <summary>How far the row has faded in, 0 to 1, so DialogueSkin can fade what belongs with the options.</summary>
    public float Shown => bodyGroup.alpha;

    /// <summary>Restyles the button. index is its place in the list, for its number and its turn to slide in.</summary>
    public void Init(DialogueSkin skin, int index)
    {
        owner = skin;
        ConversationButton = GetComponent<UIConversationButton>();
        background = GetComponent<Image>();
        label = GetComponentInChildren<TextMeshProUGUI>();
        wasSelected = ConversationButton.IsSelected;   // the manager selects the first row itself; that is not a hover
        enterStart = Time.unscaledTime + index * EnterStagger;
        GetComponent<Button>().onClick.AddListener(Press);

        // Everything moves inside a body, because the layout group owns the button's own position.
        body = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
        body.SetParent(transform, false);
        UIBuild.Stretch(body);
        bodyGroup = body.gameObject.AddComponent<CanvasGroup>();
        bodyGroup.alpha = 0f;
        fill = UIBuild.Panel("Fill", body, Color.clear, raycast: false).GetComponent<Image>();
        UIBuild.Stretch(fill.rectTransform);
        label.rectTransform.SetParent(body, false);
        UIBuild.Stretch(label.rectTransform);
        label.enableAutoSizing = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;

        if (IsOption) StyleOption(index);
        else StyleHint();
    }

    /// <summary>Marks the accusation's way out: no number key, quieter text and no lead bar.</summary>
    public void SetBackOut(bool value)
    {
        backOut = value;
        key.gameObject.SetActive(!value);
    }

    /// <summary>Flashes the row and clicks. Called for mouse clicks and for DialogueSkin's keys.</summary>
    public void Press()
    {
        pressedUntil = Time.unscaledTime + PressSeconds;
        owner.PlayClick();
    }

    void StyleOption(int index)
    {
        label.font = UIBuild.Fonts.Reading;
        label.fontStyle = FontStyles.Normal;
        label.enableAutoSizing = true;
        label.fontSizeMin = 20f;
        label.fontSizeMax = 26f;
        label.alignment = TextAlignmentOptions.MidlineLeft;

        lead = UIBuild.Panel("Lead", body, UIBuild.Brass, raycast: false);
        lead.anchorMin = Vector2.zero;
        lead.anchorMax = new Vector2(0f, 1f);
        lead.pivot = new Vector2(0f, 0.5f);
        lead.anchoredPosition = Vector2.zero;
        lead.sizeDelta = Vector2.zero;

        BuildKey((index + 1).ToString(), NumberKeySize, 16f, NumberKeyX);
    }

    void StyleHint()
    {
        // The manager's background image stays as the click target but draws nothing: no row behind the hint.
        background.type = Image.Type.Filled;
        background.fillAmount = 0f;

        label.text = ConversationButton.ButtonType == UIConversationButton.eButtonType.End ? "END" : "CONTINUE";
        label.font = UIBuild.Fonts.Label;
        label.fontStyle = FontStyles.Normal;
        label.fontSize = 16f;
        label.characterSpacing = 6f;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.overflowMode = TextOverflowModes.Overflow;   // the row is sized from this word, so it always fits
        label.rectTransform.offsetMin = new Vector2(HintKeySize.x + HintGap, 0f);

        BuildKey("SPACE", HintKeySize, 13f, 0f);
        keyLabel.characterSpacing = 4f;
    }

    /// <summary>A small dark keycap with a thin outline at x from the body's left, centred on its height.</summary>
    void BuildKey(string name, Vector2 size, float fontSize, float x)
    {
        key = UIBuild.KeyChip(name, body, size, fontSize, UIBuild.Soot, UIBuild.Paper);
        key.anchorMin = key.anchorMax = key.pivot = new Vector2(0f, 0.5f);
        key.anchoredPosition = new Vector2(x, 0f);
        keyFace = key.GetComponent<Image>();
        keyLabel = key.GetComponentInChildren<TextMeshProUGUI>();
        keyOutline = UIBuild.Border(key, UIBuild.Graphite, 1f);   // Soot alone barely shows on the ink panel
    }

    // LateUpdate, so this runs after the manager has written this frame's alpha in its Update.
    void LateUpdate()
    {
        float entered = UITween.EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - enterStart) / EnterSeconds));
        bodyGroup.alpha = background.color.a * entered;
        bool pressed = Time.unscaledTime < pressedUntil;

        if (!IsOption)
        {
            body.anchoredPosition = new Vector2(0f, -EnterDrop * (1f - entered));
            label.color = UIBuild.Graphite;   // overrides the manager's fade on the text; the body's alpha carries it
            keyFace.color = pressed ? UIBuild.Brass : UIBuild.Soot;
            keyLabel.color = pressed ? UIBuild.Ink : UIBuild.Paper;
            return;
        }

        bool selected = ConversationButton.IsSelected;
        if (selected && !wasSelected) owner.PlayHover();
        wasSelected = selected;

        float step = Time.unscaledDeltaTime;
        leadProgress = Mathf.MoveTowards(leadProgress, selected ? 1f : 0f, step / LeadSeconds);
        shiftProgress = Mathf.MoveTowards(shiftProgress, selected ? 1f : 0f, step / ShiftSeconds);
        float shift = UITween.EaseOutCubic(shiftProgress);

        body.anchoredPosition = new Vector2(0f, LiftPixels * shift - EnterDrop * (1f - entered));
        fill.color = pressed ? UIBuild.WithAlpha(UIBuild.AgedPaper, PressAlpha) : UIBuild.WithAlpha(UIBuild.Lift, shift);
        lead.sizeDelta = new Vector2(backOut ? 0f : LeadWidth * leadProgress, 0f);
        label.color = UIBuild.WithAlpha(backOut ? UIBuild.Graphite : UIBuild.Paper, selected ? 1f : RestTextAlpha);
        label.rectTransform.offsetMin = new Vector2(TextInset + SelectShift * shift, 0f);
        label.rectTransform.offsetMax = new Vector2(-TextRightPad + SelectShift * shift, 0f);

        Color outline = Color.Lerp(UIBuild.WithAlpha(UIBuild.Graphite, RestKeyAlpha), UIBuild.Brass, shift);
        foreach (var line in keyOutline) line.color = outline;
        keyLabel.color = Color.Lerp(UIBuild.Graphite, UIBuild.Brass, shift);
    }
}
