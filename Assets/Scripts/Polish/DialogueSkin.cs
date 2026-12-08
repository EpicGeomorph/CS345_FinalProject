using System.Collections;
using System.Collections.Generic;
using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Restyles the Dialogue Editor's conversation box at runtime into the ink panel of Design/UI_Spec.md (4.1),
// leaving ConversationManager and its prefab stock: a wide panel along the bottom with a mugshot card, the
// speaker's name and the line in a fixed-width column, and the options in a column on the right behind a hairline,
// starting level with the line (ChoiceRowSkin). A lone Continue or End is a small "[SPACE] CONTINUE" hint at the
// bottom-right of the text column instead. It adds number, arrow and Enter/Space keys, a letterbox bar and a
// reading shade, fades the HUD and holds the player still while anyone is talking.
// The manager keeps fading its own graphics, so everything added here copies the panel's alpha every frame.
public class DialogueSkin : MonoBehaviour
{
    const int SortingOrder = 35;            // over the HUD and the chapter card, under the "E" prompt (40)
    const int LetterboxOrder = 33;

    const float MaxPanelWidth = 1680f;
    const float ScreenMargin = 32f;         // each side
    const float PanelBottom = 24f;
    const float PanelHeight = 248f;         // grows only if the options need more room, which none do today
    const float PanelAlpha = 0.94f;
    const float PanelShadow = 24f;
    const float PanelShadowAlpha = 0.6f;
    const float Inset = 40f;                // right padding, and the text's left edge when nobody is pictured
    const float ColumnGap = 56f;            // between the text and the options, with the hairline in its middle
    const float DividerAlpha = 0.45f;

    static readonly Vector2 MugshotPosition = new Vector2(28, 24);
    static readonly Vector2 MugshotSize = new Vector2(196, 252);
    const float MugshotTilt = -2.5f;
    const float MugshotShadow = 14f;
    const float MugshotShadowAlpha = 0.5f;
    const float PhotoSize = 168f;
    const float SpeakerRise = 10f;
    const float SpeakerSeconds = 0.16f;
    const string CaseNumber = "CASE 52-1130";

    const float TextLeft = 252f;            // beside the mugshot
    const float NameTop = 22f;
    const float NameHeight = 32f;
    static readonly Vector2 NameBarSize = new Vector2(4, 22);
    const float NameBarGap = 12f;
    const float TextTop = 64f;              // the line's top, and the first option's
    const float TextBottom = 56f;           // above the hint, so a long last line never runs under it; the line's box
                                            // keeps this height whatever the panel does, so its size never changes

    const float RowsBottom = 20f;           // the lowest an option or the hint reaches
    const float ChoiceWidth = 528f;
    const float MaxRowHeight = 48f;
    const float MinRowHeight = 36f;         // four options squeeze to this to fit beside the line
    const float RowSpacing = 6f;
    const float HintHeight = 28f;
    const int NumberKeys = 9;               // keys 1 to 9 pick an option directly

    const float LetterboxHeight = 64f;
    const float AccusationHeight = 112f;
    const string AccusationTitle = "MAKE YOUR ACCUSATION";
    static readonly Vector2 AccusationRuleSize = new Vector2(64, 2);
    const float AccusationRuleGap = 24f;
    const float ShadeHeight = 540f;
    const float ShadeAlpha = 0.55f;
    const float HudOutSeconds = 0.2f;
    const float HudInSeconds = 0.3f;
    static readonly string[] HudCanvases = { "QuestCanvas", "InventoryCanvas" };

    const float ClickVolume = 0.6f;
    const float HoverVolume = 0.25f;

    readonly List<ChoiceRowSkin> rows = new List<ChoiceRowSkin>();
    readonly HashSet<string> warnedLines = new HashSet<string>();

    ConversationManager manager;
    RectTransform canvasRect;
    RectTransform panel;
    Image panelShadow;
    RectTransform mugshot;
    CanvasGroup mugshotGroup;
    Image nameBar;
    Image divider;
    Image shade;
    RectTransform letterbox;
    CanvasGroup accusationGroup;
    CanvasGroup[] hud;
    AudioSource sfx;
    AudioClip clickSound;
    AudioClip hoverSound;

    bool talking;
    float letterboxTarget;
    Sprite shownSpeaker;
    float speakerAlpha = 1f;
    string auditedLine;
    float auditedWidth;
    Coroutine letterboxTween;
    Coroutine hudTween;
    Coroutine speakerTween;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

    static void Attach()
    {
        var manager = ConversationManager.Instance;
        if (manager == null || manager.GetComponent<DialogueSkin>() != null) return;
        manager.gameObject.AddComponent<DialogueSkin>();   // destroyed with the scene, like the manager
    }

    void Start()
    {
        manager = GetComponent<ConversationManager>();

        // The manager re-applies these sprites every conversation and every button, so set its fields,
        // not the images. This also drops the gold DialoguePanel_Deco frame.
        manager.BackgroundImage = UITextures.InkCard;
        manager.BackgroundImageSliced = true;
        manager.OptionImage = UITextures.Row;
        manager.OptionImageSliced = true;

        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        canvas.sortingOrder = SortingOrder;
        UIBuild.ConfigureScaler(canvas.GetComponent<CanvasScaler>());
        canvasRect = (RectTransform)canvas.transform;
        UIBuild.Stretch((RectTransform)transform);   // the prefab is a small box mid-screen; the panel needs the whole canvas

        BuildPanel();
        BuildMugshot();
        StyleText();
        StyleRows();
        BuildLetterbox();
        hud = FindHud();

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        clickSound = Resources.Load<AudioClip>("Audio/UIClick");
        hoverSound = Resources.Load<AudioClip>("Audio/UIHover");

        ConversationManager.OnConversationStarted += OnConversationStarted;
        ConversationManager.OnConversationEnded += OnConversationEnded;
    }

    void OnDestroy()
    {
        ConversationManager.OnConversationStarted -= OnConversationStarted;
        ConversationManager.OnConversationEnded -= OnConversationEnded;
    }

    public void PlayClick() => sfx.PlayOneShot(clickSound, ClickVolume);

    public void PlayHover() => sfx.PlayOneShot(hoverSound, HoverVolume);

    void BuildPanel()
    {
        panel = manager.DialoguePanel;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, PanelBottom);
        panelShadow = UIBuild.Shadow(panel, PanelShadow, UIBuild.Frame);
    }

    void BuildMugshot()
    {
        mugshot = new GameObject("Mugshot", typeof(RectTransform)).GetComponent<RectTransform>();
        mugshot.SetParent(panel, false);
        mugshot.SetAsFirstSibling();
        mugshot.anchorMin = mugshot.anchorMax = mugshot.pivot = Vector2.zero;
        mugshot.anchoredPosition = MugshotPosition;
        mugshot.sizeDelta = MugshotSize;
        mugshot.localRotation = Quaternion.Euler(0f, 0f, MugshotTilt);
        mugshotGroup = mugshot.gameObject.AddComponent<CanvasGroup>();

        // PaperGrain already blends AgedPaper into Paper, so the tiled grain is the card's whole fill.
        var card = UIBuild.Panel("Card", mugshot, Color.white, raycast: false);
        UIBuild.Stretch(card);
        var paper = card.GetComponent<Image>();
        paper.sprite = UITextures.PaperGrain;
        paper.type = Image.Type.Tiled;
        paper.pixelsPerUnitMultiplier = 2f;
        UIBuild.Shadow(card, MugshotShadow, UIBuild.WithAlpha(UIBuild.Frame, MugshotShadowAlpha));
        UIBuild.Border(card, UIBuild.WithAlpha(UIBuild.Ink, 0.4f), 1f);

        var well = UIBuild.Panel("PhotoWell", card, UIBuild.Soot, raycast: false);
        PlaceFromTop(well, 14f + PhotoSize / 2f, Vector2.one * PhotoSize);
        var portrait = manager.NpcIcon;
        portrait.rectTransform.SetParent(well, false);
        UIBuild.Stretch(portrait.rectTransform);
        portrait.rectTransform.localRotation = Quaternion.identity;
        portrait.preserveAspect = true;

        PlaceFromTop(UIBuild.Panel("Rule", card, UIBuild.FadedInk, raycast: false), 192f, new Vector2(PhotoSize, 1f));
        var plate = UIBuild.Text("Plate", card, CaseNumber, UIBuild.Fonts.Label, 15f, UIBuild.FadedInk, 6f);
        PlaceFromTop(plate.rectTransform, 222f, new Vector2(PhotoSize, 24f));
    }

    void StyleText()
    {
        var name = manager.NameText;
        name.font = UIBuild.Fonts.Label;
        name.enableAutoSizing = false;
        name.fontSize = 26f;
        name.fontStyle = FontStyles.UpperCase;
        name.characterSpacing = 8f;
        name.color = UIBuild.AgedPaper;
        name.alignment = TextAlignmentOptions.MidlineLeft;
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.overflowMode = TextOverflowModes.Overflow;    // Oswald's line is taller than the row; Ellipsis would drop the whole name
        var nameRect = name.rectTransform;
        nameRect.anchorMin = nameRect.anchorMax = nameRect.pivot = new Vector2(0f, 1f);

        var bar = UIBuild.Panel("NameBar", panel, UIBuild.Brass, raycast: false);
        bar.anchorMin = bar.anchorMax = new Vector2(0f, 1f);
        bar.pivot = new Vector2(1f, 0.5f);
        bar.sizeDelta = NameBarSize;
        nameBar = bar.GetComponent<Image>();

        var line = manager.DialogueText;
        line.font = UIBuild.Fonts.Reading;
        line.fontStyle = FontStyles.Normal;
        line.color = UIBuild.Paper;
        line.alignment = TextAlignmentOptions.TopLeft;
        line.lineSpacing = 8f;
        line.enableAutoSizing = true;
        line.fontSizeMax = 34f;
        line.fontSizeMin = 24f;   // one floor for every line, so a line keeps its size when options appear
        line.overflowMode = TextOverflowModes.Ellipsis;
        var lineRect = line.rectTransform;
        lineRect.anchorMin = lineRect.anchorMax = lineRect.pivot = new Vector2(0f, 1f);
    }

    void StyleRows()
    {
        var options = manager.OptionsPanel;
        options.SetParent(panel, false);   // LayOutRows places it each frame: the option column, or the hint's corner

        // The panel is sized to fit its rows exactly (LateUpdate), so expanding gives each row the row height.
        var rowLayout = options.GetComponent<VerticalLayoutGroup>();
        rowLayout.spacing = RowSpacing;
        rowLayout.childAlignment = TextAnchor.UpperLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = true;

        var hairline = UIBuild.Panel("Divider", panel, Color.clear, raycast: false);
        hairline.anchorMin = hairline.anchorMax = hairline.pivot = new Vector2(0f, 1f);
        divider = hairline.GetComponent<Image>();
    }

    void BuildLetterbox()
    {
        var host = new GameObject("DialogueLetterbox");   // its own canvas, under the panel's; destroyed with the scene
        UIBuild.OverlayCanvas(host, LetterboxOrder, clickable: false);

        shade = UIBuild.Panel("ReadingShade", host.transform, Color.clear, raycast: false).GetComponent<Image>();
        shade.sprite = UITextures.VerticalFade;
        var shadeRect = shade.rectTransform;
        shadeRect.anchorMin = Vector2.zero;
        shadeRect.anchorMax = new Vector2(1f, 0f);
        shadeRect.pivot = new Vector2(0.5f, 0f);
        shadeRect.anchoredPosition = Vector2.zero;
        shadeRect.sizeDelta = new Vector2(0f, ShadeHeight);

        letterbox = UIBuild.Panel("TopBar", host.transform, UIBuild.InkPanel, raycast: false);
        letterbox.anchorMin = new Vector2(0f, 1f);
        letterbox.anchorMax = Vector2.one;
        letterbox.pivot = new Vector2(0.5f, 1f);
        letterbox.anchoredPosition = Vector2.zero;
        letterbox.sizeDelta = Vector2.zero;

        var title = new GameObject("Accusation", typeof(RectTransform)).GetComponent<RectTransform>();
        title.SetParent(letterbox, false);
        UIBuild.Stretch(title);
        accusationGroup = title.gameObject.AddComponent<CanvasGroup>();
        accusationGroup.alpha = 0f;
        var label = UIBuild.Text("Label", title, AccusationTitle, UIBuild.Fonts.Label, 22f, UIBuild.Paper, 16f);
        UIBuild.Stretch(label.rectTransform);
        float ruleX = label.preferredWidth / 2f + AccusationRuleGap + AccusationRuleSize.x / 2f;
        UIBuild.Place(UIBuild.Panel("RuleLeft", title, UIBuild.Brass, raycast: false), new Vector2(-ruleX, 0f), AccusationRuleSize);
        UIBuild.Place(UIBuild.Panel("RuleRight", title, UIBuild.Brass, raycast: false), new Vector2(ruleX, 0f), AccusationRuleSize);
    }

    static CanvasGroup[] FindHud()
    {
        var groups = new List<CanvasGroup>();
        foreach (var canvasName in HudCanvases)
        {
            var canvas = GameObject.Find(canvasName);
            if (canvas == null) continue;
            groups.Add(canvas.TryGetComponent(out CanvasGroup group) ? group : canvas.AddComponent<CanvasGroup>());
        }
        return groups.ToArray();
    }

    void OnConversationStarted()
    {
        talking = true;
        PlayerControl.Freeze(true);   // W/S and the arrows pick options here, and PlayerHandler reads them too
        manager.ScrollSpeed = GameSettings.ScrollSpeed;
        SetLetterbox(LetterboxHeight);
        hudTween = Restart(hudTween, FadeHud(0f, HudOutSeconds));
    }

    void OnConversationEnded()
    {
        talking = false;
        PlayerControl.Freeze(false);
        SetLetterbox(0f);
        hudTween = Restart(hudTween, FadeHud(1f, HudInSeconds));
    }

    void Update()
    {
        rows.RemoveAll(row => row == null);   // the manager destroys a node's buttons when it moves on
        if (!manager.IsConversationActive || rows.Count == 0) return;

        for (int i = 0; i < rows.Count && i < NumberKeys; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
            {
                manager.AlertHover(rows[i].ConversationButton);
                PressSelected();
                return;
            }
        }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) manager.SelectPreviousOption();
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) manager.SelectNextOption();
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) PressSelected();
    }

    void PressSelected()
    {
        var selected = rows.Find(row => row.ConversationButton.IsSelected);
        if (selected == null)
        {
            // The mouse leaving a row unselects it. A lone Continue or End still answers its SPACE keycap,
            // but an option is never picked without the player choosing it.
            if (rows[0].IsOption) return;
            selected = rows[0];
            manager.AlertHover(selected.ConversationButton);
        }
        selected.Press();
        manager.PressSelectedOption();
    }

    // LateUpdate, so the layout follows the buttons the manager made in its Update and the alphas it set there.
    void LateUpdate()
    {
        bool showing = panel.gameObject.activeSelf;
        float alpha = showing ? manager.DialogueBackground.color.a : 0f;
        shade.color = UIBuild.WithAlpha(Color.black, ShadeAlpha * alpha);
        panelShadow.gameObject.SetActive(showing);
        if (!showing)
        {
            accusationGroup.alpha = 0f;
            return;
        }

        CollectRows();
        bool choice = rows.Exists(row => row.IsOption);
        bool accusation = choice && rows.Exists(row => NamesAGarage(row.Text));
        for (int i = 0; choice && i < rows.Count; i++)
        {
            // The way out of the accusation is its last option, and it names no garage. Murphy's garage is
            // neither Joe's nor Sal's either, so "names neither" alone would not pick it out.
            rows[i].SetBackOut(accusation && i == rows.Count - 1 && !NamesAGarage(rows[i].Text));
        }

        // The manager gives no notice that options are coming, so every line is laid out beside the full
        // option column. A finished line then never re-wraps when its buttons appear.
        float width = Mathf.Min(MaxPanelWidth, canvasRect.rect.width - 2f * ScreenMargin);
        float textRight = width - Inset - ChoiceWidth - ColumnGap;
        float height = LayOutRows(choice, textRight);
        panel.sizeDelta = new Vector2(width, height);
        manager.DialogueBackground.canvasRenderer.SetAlpha(PanelAlpha);   // the manager owns the image's own alpha
        panelShadow.rectTransform.offsetMin = panel.offsetMin - Vector2.one * PanelShadow;
        panelShadow.rectTransform.offsetMax = panel.offsetMax + Vector2.one * PanelShadow;
        panelShadow.color = UIBuild.WithAlpha(UIBuild.Frame, PanelShadowAlpha * alpha);

        bool pictured = manager.NpcIcon.sprite != null && manager.NpcIcon.sprite != manager.BlankSprite;
        LayOutText(pictured ? TextLeft : Inset, textRight);
        divider.rectTransform.anchoredPosition = new Vector2(textRight + ColumnGap / 2f, -NameTop);
        divider.rectTransform.sizeDelta = new Vector2(1f, height - NameTop - RowsBottom);
        divider.color = UIBuild.WithAlpha(UIBuild.Graphite, DividerAlpha * alpha * (choice ? rows[0].Shown : 0f));
        ShowSpeaker(pictured);

        mugshotGroup.alpha = alpha * speakerAlpha;
        nameBar.color = UIBuild.WithAlpha(UIBuild.Brass, alpha);
        nameBar.enabled = manager.NameText.text.Length > 0;
        float accusationShown = (letterbox.sizeDelta.y - LetterboxHeight) / (AccusationHeight - LetterboxHeight);
        accusationGroup.alpha = alpha * Mathf.Clamp01(accusationShown);
        if (talking) SetLetterbox(accusation ? AccusationHeight : LetterboxHeight);

        AuditLine();
    }

    void CollectRows()
    {
        rows.Clear();
        foreach (Transform child in manager.OptionsPanel)
        {
            if (!child.gameObject.activeSelf) continue;
            if (!child.TryGetComponent(out ChoiceRowSkin row))
            {
                row = child.gameObject.AddComponent<ChoiceRowSkin>();
                row.Init(this, rows.Count);
            }
            rows.Add(row);
        }
    }

    /// <summary>
    /// Places the buttons for this node and returns the panel height they need. Options stack down the right-hand
    /// column from the line's top, squeezing towards MinRowHeight to fit beside the line; only more than four would
    /// grow the panel. A lone Continue or End is the hint, its right edge on the text column's.
    /// </summary>
    float LayOutRows(bool choice, float textRight)
    {
        var options = manager.OptionsPanel;
        if (!choice)
        {
            options.anchorMin = options.anchorMax = Vector2.zero;
            options.pivot = new Vector2(1f, 0f);
            options.anchoredPosition = new Vector2(textRight, RowsBottom);
            options.sizeDelta = new Vector2(rows.Count > 0 ? rows[0].PreferredWidth : 0f, HintHeight);
            return PanelHeight;
        }

        int count = rows.Count;
        float room = PanelHeight - TextTop - RowsBottom - RowSpacing * (count - 1);
        float rowHeight = Mathf.Clamp(room / count, MinRowHeight, MaxRowHeight);
        float rowsHeight = count * rowHeight + (count - 1) * RowSpacing;
        options.anchorMin = options.anchorMax = options.pivot = new Vector2(0f, 1f);
        options.anchoredPosition = new Vector2(textRight + ColumnGap, -TextTop);
        options.sizeDelta = new Vector2(ChoiceWidth, rowsHeight);
        return Mathf.Max(PanelHeight, TextTop + rowsHeight + RowsBottom);
    }

    void LayOutText(float left, float right)
    {
        var name = manager.NameText.rectTransform;
        name.anchoredPosition = new Vector2(left, -NameTop);
        name.sizeDelta = new Vector2(right - left, NameHeight);
        nameBar.rectTransform.anchoredPosition = new Vector2(left - NameBarGap, -NameTop - NameHeight / 2f);

        var line = manager.DialogueText;
        line.rectTransform.anchoredPosition = new Vector2(left, -TextTop);
        line.rectTransform.sizeDelta = new Vector2(right - left, PanelHeight - TextTop - TextBottom);
        if (line.font != UIBuild.Fonts.Reading) line.font = UIBuild.Fonts.Reading;   // the manager resets the font every line
    }

    /// <summary>Hides the card when nobody is pictured, and drops a new speaker's card in.</summary>
    void ShowSpeaker(bool pictured)
    {
        mugshot.gameObject.SetActive(pictured);
        UIBuild.Desaturate(manager.NpcIcon);   // full alpha too: the card's group carries the fade

        var speaker = manager.NpcIcon.sprite;
        if (speaker == shownSpeaker) return;
        shownSpeaker = speaker;
        if (!pictured) return;
        speakerTween = Restart(speakerTween, UITween.Run(SpeakerSeconds, UITween.EaseOutCubic, k =>
        {
            mugshot.anchoredPosition = MugshotPosition + Vector2.up * (SpeakerRise * (1f - k));
            speakerAlpha = k;
        }));
    }

    /// <summary>Warns once about a line too long for the panel even at the smallest size, so the writer can split it.</summary>
    void AuditLine()
    {
        var line = manager.DialogueText;
        float width = line.rectTransform.rect.width;
        if (line.text == auditedLine && Mathf.Approximately(width, auditedWidth)) return;
        auditedLine = line.text;
        auditedWidth = width;
        if (auditedLine.Length == 0) return;

        line.ForceMeshUpdate();
        if (line.isTextOverflowing && warnedLines.Add(auditedLine))
        {
            string start = auditedLine.Substring(0, Mathf.Min(40, auditedLine.Length));
            Debug.LogWarning($"Dialogue line does not fit the panel even at {line.fontSizeMin}pt; split it: \"{start}...\"");
        }
    }

    void SetLetterbox(float height)
    {
        if (Mathf.Approximately(height, letterboxTarget)) return;
        letterboxTarget = height;
        float from = letterbox.sizeDelta.y;
        bool closing = height == 0f;
        letterboxTween = Restart(letterboxTween, UITween.Run(closing ? 0.25f : 0.35f,
            closing ? UITween.EaseInCubic : UITween.EaseOutCubic,
            k => letterbox.sizeDelta = new Vector2(0f, Mathf.LerpUnclamped(from, height, k))));
    }

    IEnumerator FadeHud(float target, float seconds)
    {
        var from = new float[hud.Length];
        for (int i = 0; i < hud.Length; i++)
        {
            from[i] = hud[i].alpha;
            hud[i].blocksRaycasts = target > 0f;   // nothing invisible should take a click
        }
        yield return UITween.Run(seconds, UITween.EaseOutCubic, k =>
        {
            for (int i = 0; i < hud.Length; i++) hud[i].alpha = Mathf.Lerp(from[i], target, k);
        });
    }

    Coroutine Restart(Coroutine running, IEnumerator routine)
    {
        if (running != null) StopCoroutine(running);
        return StartCoroutine(routine);
    }

    static bool NamesAGarage(string text) => text.Contains(Accusation.JoesGarage) || text.Contains(Accusation.SalsGarage);

    /// <summary>Centres rect horizontally on the card, its centre centreY px below the card's top.</summary>
    static void PlaceFromTop(RectTransform rect, float centreY, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -centreY);
        rect.sizeDelta = size;
    }
}
