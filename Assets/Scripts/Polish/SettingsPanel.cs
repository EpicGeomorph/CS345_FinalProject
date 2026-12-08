using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The settings card (Design/UI_Spec.md, 4.9), built by the pause menu and the title screen: master, effects and
// music volume as 10-step bars, text speed, film grain and fullscreen as chips, and BACK. Every change goes straight
// to GameSettings, which stores and applies it. The owner calls HandleKeys every frame the card is open, so the
// keys reach one screen only: up and down pick a row, left and right change it, Esc goes back.
public class SettingsPanel : MonoBehaviour
{
    static readonly Vector2 CardSize = new Vector2(720, 748);
    const float HeadingY = 302f;
    static readonly Vector2 HeadingSize = new Vector2(640, 66);   // 1.5x the size: Anton's line is tall
    const float HeadingRuleY = 260f;
    static readonly Vector2 HeadingRuleSize = new Vector2(120, 2);
    const float FirstRowY = 184f;
    const float RowSpacing = 64f;
    const float DividerY = -240f;
    const float DividerAlpha = 0.12f;
    const float BackY = -300f;
    static readonly Vector2 RowSize = new Vector2(640, 64);
    static readonly Vector2 LeadSize = new Vector2(6, 30);
    const float LabelLeft = 24f;
    const float SelectShift = 8f;            // the selected label also moves, so selection is never shown by colour alone

    const float ControlHeight = 48f;
    const float ChipWidth = 112f;
    const float OutlineAlpha = 0.2f;
    const int VolumeSteps = 10;
    const float BarWidth = 336f;             // as wide as three chips, so the controls line up
    static readonly Vector2 StepSize = new Vector2(26, 24);
    const float UnlitAlpha = 0.15f;
    static readonly Vector2 EscSize = new Vector2(56, 32);
    const float EscGap = 16f;
    static readonly string[] OnOff = { "ON", "OFF" };
    static readonly Navigation NoNavigation = new Navigation { mode = Navigation.Mode.None };   // a click never selects a cell, so Enter, Space and the arrows reach only HandleKeys

    const float ShowSeconds = 0.2f;
    const float ShowSlide = 40f;
    const float HideSeconds = 0.15f;
    const float SelectSeconds = 0.12f;
    const float HoverVolume = 0.25f;
    const float ClickVolume = 0.6f;

    // One row the player can change. Its value is an index read from and written to GameSettings: the chosen chip,
    // or for a volume bar how many steps are lit.
    sealed class Setting
    {
        public readonly Func<int> get;
        public readonly Action<int> set;
        public readonly int max;
        public readonly bool bar;
        public readonly List<Image> cells = new List<Image>();
        public readonly List<TextMeshProUGUI> words = new List<TextMeshProUGUI>();   // chips only

        public Setting(Func<int> get, Action<int> set, int max, bool bar)
        {
            this.get = get;
            this.set = set;
            this.max = max;
            this.bar = bar;
        }
    }

    // A row's label and lead bar, which ease in and out of the selected look.
    sealed class Entry
    {
        public readonly TextMeshProUGUI label;
        public readonly RectTransform lead;
        public float progress;

        public Entry(TextMeshProUGUI label, RectTransform lead)
        {
            this.label = label;
            this.lead = lead;
        }
    }

    readonly List<Setting> settings = new List<Setting>();
    readonly List<Entry> entries = new List<Entry>();   // the settings' rows, then BACK
    RectTransform card;
    CanvasGroup group;
    Vector2 restPosition;
    Action onBack;
    Coroutine fade;
    AudioSource sfx;
    AudioClip clickSound;
    AudioClip hoverSound;
    int selected;

    public bool IsOpen { get; private set; }

    int BackIndex => settings.Count;

    float NextRowY => FirstRowY - settings.Count * RowSpacing;

    /// <summary>Builds the card, hidden, centred at position in parent. onBack runs after BACK or Esc hides it.</summary>
    public static SettingsPanel Create(Transform parent, Vector2 position, Action onBack)
    {
        var card = UIBuild.Panel("Settings", parent, Color.white);   // InkCard has its colours baked in
        UIBuild.Place(card, position, CardSize);
        var image = card.GetComponent<Image>();
        image.sprite = UITextures.InkCard;
        image.type = Image.Type.Sliced;
        var panel = card.gameObject.AddComponent<SettingsPanel>();
        panel.Build(card, onBack);
        return panel;
    }

    /// <summary>Slides the card in, showing the settings as they are now, with the first row selected.</summary>
    public void Show()
    {
        IsOpen = true;
        selected = 0;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);   // a button clicked earlier would take Enter and Space
        foreach (var setting in settings) Paint(setting);
        group.blocksRaycasts = true;
        Play(UITween.Run(ShowSeconds, UITween.EaseOutCubic, k =>
        {
            group.alpha = k;
            card.anchoredPosition = restPosition + Vector2.right * (ShowSlide * (1f - k));
        }));
    }

    public void Hide()
    {
        IsOpen = false;
        group.blocksRaycasts = false;
        Play(UITween.Fade(group, 0f, HideSeconds));
    }

    /// <summary>The card's keys; its owner calls this each frame while the card is open.</summary>
    public void HandleKeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Back();
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Select((selected + entries.Count - 1) % entries.Count);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Select((selected + 1) % entries.Count);
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Step(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Step(1);
        else if (selected == BackIndex && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space))) Back();
    }

    void Build(RectTransform rect, Action back)
    {
        card = rect;
        restPosition = rect.anchoredPosition;
        onBack = back;
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.ignoreListenerPause = true;   // the pause menu silences everything else
        clickSound = Resources.Load<AudioClip>("Audio/UIClick");
        hoverSound = Resources.Load<AudioClip>("Audio/UIHover");

        var heading = UIBuild.Text("Heading", transform, "SETTINGS", UIBuild.Fonts.Display, 44f, UIBuild.Paper, 14f);
        UIBuild.Place(heading.rectTransform, new Vector2(0, HeadingY), HeadingSize);
        UIBuild.Place(UIBuild.Panel("Rule", transform, UIBuild.Brass, raycast: false), new Vector2(0, HeadingRuleY), HeadingRuleSize);

        AddBar("Master volume",
            () => Mathf.RoundToInt(GameSettings.MasterVolume * VolumeSteps), steps => GameSettings.MasterVolume = (float)steps / VolumeSteps);
        AddBar("Effects",
            () => Mathf.RoundToInt(GameSettings.EffectsVolume * VolumeSteps), steps => GameSettings.EffectsVolume = (float)steps / VolumeSteps);
        AddBar("Music",
            () => Mathf.RoundToInt(GameSettings.MusicVolume * VolumeSteps), steps => GameSettings.MusicVolume = (float)steps / VolumeSteps);
        AddChips("Text speed", new[] { "SLOW", "NORMAL", "FAST" },
            () => (int)GameSettings.TextSpeed, chip => GameSettings.TextSpeed = (GameSettings.Speed)chip);
        AddChips("Film grain", OnOff, () => GameSettings.FilmGrain ? 0 : 1, chip => GameSettings.FilmGrain = chip == 0);
        AddChips("Fullscreen", OnOff, () => GameSettings.Fullscreen ? 0 : 1, chip => GameSettings.Fullscreen = chip == 0);

        var divider = UIBuild.Panel("Divider", transform, UIBuild.WithAlpha(UIBuild.Paper, DividerAlpha), raycast: false);
        UIBuild.Place(divider, new Vector2(0, DividerY), new Vector2(RowSize.x, 1));
        AddBack();
        Refresh();
    }

    void AddBar(string label, Func<int> get, Action<int> set)
    {
        var setting = new Setting(get, set, VolumeSteps, bar: true);
        var control = Control(AddRow(label, NextRowY, UIBuild.Fonts.Reading, 26f, UIBuild.Paper, 0f), BarWidth);
        float pitch = BarWidth / VolumeSteps;
        for (int i = 0; i < VolumeSteps; i++)
        {
            var step = UIBuild.Panel("Step", Cell(control, setting, i, i * pitch, pitch), Color.white, raycast: false);
            UIBuild.Place(step, Vector2.zero, StepSize);
            setting.cells.Add(step.GetComponent<Image>());
        }
        settings.Add(setting);
    }

    void AddChips(string label, string[] options, Func<int> get, Action<int> set)
    {
        var setting = new Setting(get, set, options.Length - 1, bar: false);
        var control = Control(AddRow(label, NextRowY, UIBuild.Fonts.Reading, 26f, UIBuild.Paper, 0f), options.Length * ChipWidth);
        UIBuild.Border(control, UIBuild.WithAlpha(UIBuild.Paper, OutlineAlpha), 1f);   // the chips read as one segmented control
        for (int i = 0; i < options.Length; i++)
        {
            var chip = Cell(control, setting, i, i * ChipWidth, ChipWidth);
            var word = UIBuild.Text("Word", chip, options[i], UIBuild.Fonts.Label, 20f, UIBuild.Graphite, 4f);
            UIBuild.Stretch(word.rectTransform);
            setting.cells.Add(chip.GetComponent<Image>());
            setting.words.Add(word);
        }
        settings.Add(setting);
    }

    void AddBack()
    {
        var row = AddRow("BACK", BackY, UIBuild.Fonts.Label, 24f, UIBuild.Graphite, 8f);
        var button = row.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;   // the row draws its own selected look
        button.navigation = NoNavigation;
        button.onClick.AddListener(Back);

        var label = entries[BackIndex].label;
        var esc = UIBuild.KeyChip("ESC", label.rectTransform, EscSize, 18f, UIBuild.Soot, UIBuild.Paper);
        esc.anchorMin = esc.anchorMax = esc.pivot = new Vector2(0f, 0.5f);   // follows the label as it steps right
        esc.anchoredPosition = new Vector2(label.preferredWidth + EscGap, 0f);
    }

    /// <summary>A row of the card at height y: the area that selects it under the pointer, its lead bar and its label.</summary>
    RectTransform AddRow(string text, float y, TMP_FontAsset font, float size, Color color, float spacing)
    {
        int index = entries.Count;
        var row = UIBuild.Panel(text, transform, Color.clear);   // clear, but it catches the pointer anywhere on the row
        UIBuild.Place(row, new Vector2(0, y), RowSize);
        row.gameObject.AddComponent<PointerEnter>().entered = () => Select(index);

        var lead = UIBuild.Panel("Lead", row, UIBuild.Brass, raycast: false);
        lead.anchorMin = lead.anchorMax = lead.pivot = new Vector2(0f, 0.5f);
        lead.anchoredPosition = Vector2.zero;

        var label = UIBuild.Text("Label", row, text, font, size, color, spacing);
        label.alignment = TextAlignmentOptions.Left;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuild.Stretch(label.rectTransform);
        entries.Add(new Entry(label, lead));
        return row;
    }

    /// <summary>The area on the right of a row that holds its chips or steps.</summary>
    static RectTransform Control(RectTransform row, float width)
    {
        var control = new GameObject("Control", typeof(RectTransform)).GetComponent<RectTransform>();
        control.SetParent(row, false);
        control.anchorMin = control.anchorMax = control.pivot = new Vector2(1f, 0.5f);
        control.anchoredPosition = Vector2.zero;
        control.sizeDelta = new Vector2(width, ControlHeight);
        return control;
    }

    /// <summary>One clickable chip or volume step, x from the control's left edge.</summary>
    RectTransform Cell(RectTransform control, Setting setting, int index, float x, float width)
    {
        var cell = UIBuild.Panel("Cell", control, Color.clear);
        cell.anchorMin = cell.anchorMax = cell.pivot = new Vector2(0f, 0.5f);
        cell.anchoredPosition = new Vector2(x, 0f);
        cell.sizeDelta = new Vector2(width, ControlHeight);
        var button = cell.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;   // Paint draws the chosen look
        button.navigation = NoNavigation;
        button.onClick.AddListener(() => Pick(setting, index));
        return cell;
    }

    void Pick(Setting setting, int cell)
    {
        int value = setting.bar ? cell + 1 : cell;
        if (setting.bar && setting.get() == value) value = cell;   // clicking the top lit step turns it off, so the mouse can reach silence
        Change(setting, value);
    }

    void Step(int direction)
    {
        if (selected == BackIndex) return;
        var setting = settings[selected];
        int value = Mathf.Clamp(setting.get() + direction, 0, setting.max);
        if (value != setting.get()) Change(setting, value);
    }

    void Change(Setting setting, int value)
    {
        setting.set(value);
        Paint(setting);
        sfx.PlayOneShot(clickSound, ClickVolume * GameSettings.EffectsVolume);   // after the change, so a new volume is heard at its new level
    }

    void Paint(Setting setting)
    {
        int value = setting.get();
        for (int i = 0; i < setting.cells.Count; i++)
        {
            if (setting.bar)
            {
                setting.cells[i].color = i < value ? UIBuild.Brass : UIBuild.WithAlpha(UIBuild.Paper, UnlitAlpha);
                continue;
            }
            bool chosen = i == value;
            setting.cells[i].color = chosen ? UIBuild.Paper : Color.clear;
            setting.words[i].color = chosen ? UIBuild.Ink : UIBuild.Graphite;
        }
    }

    void Select(int index)
    {
        if (index == selected) return;
        selected = index;
        sfx.PlayOneShot(hoverSound, HoverVolume * GameSettings.EffectsVolume);
    }

    void Back()
    {
        sfx.PlayOneShot(clickSound, ClickVolume * GameSettings.EffectsVolume);
        Hide();
        onBack();
    }

    void Update()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            entry.progress = Mathf.MoveTowards(entry.progress, IsOpen && i == selected ? 1f : 0f, Time.unscaledDeltaTime / SelectSeconds);
        }
        Refresh();
    }

    /// <summary>Draws each row's selected look at its current progress.</summary>
    void Refresh()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            float k = UITween.EaseOutCubic(entry.progress);
            entry.lead.sizeDelta = new Vector2(LeadSize.x * k, LeadSize.y);
            entry.label.rectTransform.offsetMin = new Vector2(LabelLeft + SelectShift * k, 0f);
            if (i == BackIndex) entry.label.color = Color.Lerp(UIBuild.Graphite, UIBuild.Paper, k);
        }
    }

    void Play(IEnumerator routine)
    {
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(routine);
    }

    // Tells the card the pointer is over one of its rows, so the mouse and the keys share one selection.
    sealed class PointerEnter : MonoBehaviour, IPointerEnterHandler
    {
        public Action entered;

        public void OnPointerEnter(PointerEventData eventData) => entered();
    }
}
