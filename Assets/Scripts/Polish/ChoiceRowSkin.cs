using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The look of one button the ConversationManager spawns, added by DialogueSkin (Design/UI_Spec.md, 4.1).
// An option becomes a quiet numbered row that lifts, shifts right and gains an oxblood lead bar while it is
// selected. Continue and End become a small prompt: the word, a bobbing triangle and a SPACE key.
// The manager fades each button through its background image, so everything drawn here follows that alpha.
public class ChoiceRowSkin : MonoBehaviour
{
    /// <summary>The width a Continue prompt needs beside its word: the triangle, the SPACE key and the gaps.</summary>
    public const float PromptExtras = 96f;

    const float TextInset = 48f;         // room for the number
    const float TextRightPad = 12f;
    const float NumberX = 16f;
    const float RestTextAlpha = 0.78f;
    const float SelectShift = 8f;         // the selected text also moves, so selection is never shown by colour alone
    const float LeadWidth = 6f;
    const float LeadSeconds = 0.1f;
    const float ShiftSeconds = 0.12f;
    const float PressSeconds = 0.08f;
    const float PressAlpha = 0.25f;
    const float EnterSeconds = 0.14f;
    const float EnterStagger = 0.04f;
    const float EnterDrop = 8f;

    static readonly Vector2 KeySize = new Vector2(56, 32);
    const float TriangleSize = 14f;
    const float PromptGap = 10f;
    const float BobPixels = 4f;
    const float BobHertz = 1.6f;

    DialogueSkin owner;
    Image background;
    TextMeshProUGUI label;
    RectTransform body;
    CanvasGroup bodyGroup;
    Image fill;
    RectTransform lead;
    TextMeshProUGUI number;
    RectTransform triangle;
    float enterStart;
    float leadProgress;
    float shiftProgress;
    float pressedUntil = -1f;
    bool wasSelected;
    bool backOut;

    public UIConversationButton ConversationButton { get; private set; }

    public bool IsOption => ConversationButton.ButtonType == UIConversationButton.eButtonType.Option;

    public string Text => label.text;

    /// <summary>How wide a Continue prompt wants to be.</summary>
    public float PreferredWidth => label.preferredWidth + PromptExtras;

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
        else StylePrompt();
    }

    /// <summary>Marks the accusation's way out: no number, quieter text and no lead bar.</summary>
    public void SetBackOut(bool value)
    {
        backOut = value;
        number.enabled = !value;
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

        lead = UIBuild.Panel("Lead", body, UIBuild.Oxblood, raycast: false);
        lead.anchorMin = Vector2.zero;
        lead.anchorMax = new Vector2(0f, 1f);
        lead.pivot = new Vector2(0f, 0.5f);
        lead.anchoredPosition = Vector2.zero;
        lead.sizeDelta = Vector2.zero;

        number = UIBuild.Text("Number", body, $"{index + 1}.", UIBuild.Fonts.Label, 20f, UIBuild.Graphite);
        number.alignment = TextAlignmentOptions.MidlineLeft;
        var rect = number.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(NumberX, 0f);
        rect.sizeDelta = new Vector2(TextInset - NumberX, 0f);
    }

    void StylePrompt()
    {
        label.text = ConversationButton.ButtonType == UIConversationButton.eButtonType.End ? "END" : "CONTINUE";
        label.font = UIBuild.Fonts.Label;
        label.fontStyle = FontStyles.Normal;
        label.fontSize = 20f;
        label.characterSpacing = 8f;
        label.alignment = TextAlignmentOptions.MidlineRight;
        float extrasWithoutPad = KeySize.x + PromptGap + TriangleSize + PromptGap;
        label.rectTransform.offsetMin = new Vector2(PromptExtras - extrasWithoutPad, 0f);
        label.rectTransform.offsetMax = new Vector2(-extrasWithoutPad, 0f);

        var key = UIBuild.KeyChip("SPACE", body, KeySize, 18f, UIBuild.Soot, UIBuild.Paper);
        key.anchorMin = key.anchorMax = key.pivot = new Vector2(1f, 0.5f);
        key.anchoredPosition = Vector2.zero;
        UIBuild.Border(key, UIBuild.Graphite, 1f);   // Soot alone barely shows on the ink panel

        triangle = UIBuild.Panel("Triangle", body, UIBuild.Oxblood, raycast: false);
        triangle.GetComponent<Image>().sprite = UITextures.Triangle;
        triangle.anchorMin = triangle.anchorMax = triangle.pivot = new Vector2(1f, 0.5f);
        triangle.sizeDelta = Vector2.one * TriangleSize;
    }

    // LateUpdate, so this runs after the manager has written this frame's alpha in its Update.
    void LateUpdate()
    {
        float entered = UITween.EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - enterStart) / EnterSeconds));
        body.anchoredPosition = new Vector2(0f, -EnterDrop * (1f - entered));
        bodyGroup.alpha = background.color.a * entered;

        bool pressed = Time.unscaledTime < pressedUntil;
        if (!IsOption)
        {
            float bob = 0.5f * BobPixels * Mathf.Sin(Time.unscaledTime * BobHertz * 2f * Mathf.PI);
            triangle.anchoredPosition = new Vector2(-(KeySize.x + PromptGap), bob);
            label.color = UIBuild.Graphite;   // overrides the manager's fade on the text; the body's alpha carries it
            fill.color = pressed ? UIBuild.WithAlpha(UIBuild.AgedPaper, PressAlpha) : Color.clear;
            return;
        }

        bool selected = ConversationButton.IsSelected;
        if (selected && !wasSelected) owner.PlayHover();
        wasSelected = selected;

        float step = Time.unscaledDeltaTime;
        leadProgress = Mathf.MoveTowards(leadProgress, selected ? 1f : 0f, step / LeadSeconds);
        shiftProgress = Mathf.MoveTowards(shiftProgress, selected ? 1f : 0f, step / ShiftSeconds);
        float shift = UITween.EaseOutCubic(shiftProgress);

        fill.color = pressed ? UIBuild.WithAlpha(UIBuild.AgedPaper, PressAlpha) : UIBuild.WithAlpha(UIBuild.Lift, shift);
        lead.sizeDelta = new Vector2(backOut ? 0f : LeadWidth * leadProgress, 0f);
        label.color = UIBuild.WithAlpha(backOut ? UIBuild.Graphite : UIBuild.Paper, selected ? 1f : RestTextAlpha);
        label.rectTransform.offsetMin = new Vector2(TextInset + SelectShift * shift, 0f);
        label.rectTransform.offsetMax = new Vector2(-TextRightPad + SelectShift * shift, 0f);
    }
}
