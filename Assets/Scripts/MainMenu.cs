using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The title screen (Design/UI_Spec.md, 4.10). Builds itself in code, like the screens in Scripts/Polish:
//   - the skyscraper at night, a searchlight swaying behind it and a red light blinking on its spire
//   - "NOIR 1952" between two thin rules over "THE LOMBARDI FILES", settling in as the menu opens
//   - PLAY      -> Tutorial
//   - CHAPTERS  -> every chapter, named as on its title card, and BACK
//   - SETTINGS  -> the settings card the pause menu uses
//   - QUIT
// Rows are picked with the mouse or the arrow keys and Enter or Space; Esc steps back.
// Put this on one object in the MainMenu scene and assign the skyscraper sprite in the Inspector.
public class MainMenu : MonoBehaviour
{
    [Tooltip("Drawn behind the title.")]
    [SerializeField] Sprite skyscraper;

    const string FirstScene = "Tutorial";
    const string Separator = "  ·  ";

    static readonly Color Night = new Color(0.035f, 0.035f, 0.045f);
    static readonly Color TowerTint = new Color(0.42f, 0.42f, 0.47f);
    const float TowerY = -40f;
    static readonly Vector2 TowerSize = new Vector2(480, 1080);
    static readonly Vector2 ConeSize = new Vector2(900, 1080);
    const float ConeAlpha = 0.07f;
    const float ConeSwayDegrees = 3f;
    const float ConeSwaySeconds = 9f;
    const float VignetteAlpha = 0.7f;
    const float BeaconArtPixels = 6f;        // the spire's light is 6x6 pixels in the art, so the beacon covers it at any scale
    const float BeaconArtDrop = 4f;          // art pixels from the top of the art down to the light's centre
    const float BeaconCycle = 2f;
    const float BeaconFade = 0.4f;
    const float BeaconHold = 0.6f;

    const string Title = "NOIR 1952";
    const float TitleY = 170f;
    const float TitleFontSize = 168f;
    static readonly Vector2 TitleSize = new Vector2(1600, 260);   // 1.5x the size: Anton's line is tall
    const float TitleSpacing = 28f;
    const float TitleStartSpacing = 40f;
    const float TitleShadowAlpha = 0.85f;
    static readonly Vector2 TitleShadowOffset = new Vector2(6, -6);
    const float RuleGap = 60f;               // from the top and bottom of the title's capitals
    static readonly Vector2 RuleSize = new Vector2(1100, 2);
    const float RuleAlpha = 0.4f;
    const string Tagline = "THE LOMBARDI FILES";
    const float TaglineDrop = 34f;           // from the lower rule down to the tagline's centre
    static readonly Vector2 TaglineSize = new Vector2(800, 36);

    const float FirstRowY = -60f;
    const float RowSpacing = 80f;
    static readonly Vector2 MainRowSize = new Vector2(420, 64);
    const float MainRowFontSize = 30f;
    static readonly Vector2 ChapterRowSize = new Vector2(520, 64);
    const float ChapterRowFontSize = 26f;    // the longest name fits a 520 row with room for the selected step
    const float ColumnGap = 24f;
    static readonly Vector2 BackRowSize = new Vector2(240, 64);
    const float BackFontSize = 24f;

    const float TitleSeconds = 1f;
    const float RuleSeconds = 0.5f;
    const float RowSeconds = 0.2f;
    const float RowStagger = 0.08f;
    const float RowRise = 16f;               // px below its place that each row rises from
    const float PanelFadeSeconds = 0.25f;

    // Music: Assets/Resources/Audio/MainMenu_Jazz.ogg, looping for as long as the menu is up.
    const string MusicClip = "Audio/MainMenu_Jazz";
    const float MusicVolume = 0.5f;
    const float MusicFadeInSeconds = 2.5f;
    const float MusicFadeOutSeconds = SceneFader.FadeOutSeconds; // silent by the time the screen is black

    const string HoverClip = "Audio/UIHover";
    const float HoverVolume = 0.25f;
    const string ClickClip = "Audio/UIClick";
    const float ClickVolume = 0.6f;

    // One screen of rows, the main menu or the chapter grid. Each row runs its action when chosen.
    sealed class Page
    {
        public CanvasGroup group;
        public readonly List<UIBuild.MenuRow> rows = new List<UIBuild.MenuRow>();
        public readonly List<Action> actions = new List<Action>();
        public int selected;
    }

    readonly Page main = new Page();
    readonly Page chapters = new Page();
    Page current;                            // the page taking the keys and the pointer; null while the menu changes
    CanvasGroup titleGroup;
    TextMeshProUGUI title;
    TextMeshProUGUI titleShadow;
    RectTransform[] rules;
    TextMeshProUGUI tagline;
    RectTransform cone;
    Image beacon;
    SettingsPanel settings;
    AudioSource music;
    float musicLevel;                        // the music's level along its fades, before the music volume setting
    Coroutine musicFade;
    AudioSource sfx;
    AudioClip hoverSound;
    AudioClip clickSound;

    void Awake()
    {
        Time.timeScale = 1f;

        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Night;
        }

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        SetUpAudio();
        UIBuild.OverlayCanvas(gameObject, 10, clickable: true);
        BuildBackground();
        BuildTitle();
        BuildMainRows();
        BuildChapterRows();
        settings = SettingsPanel.Create(transform, Vector2.zero, () => StartCoroutine(BackFromSettings()));
        StartCoroutine(Intro());
    }

    // ---------------------------------------------------------------- layout

    void BuildBackground()
    {
        UIBuild.Stretch(UIBuild.Panel("Night", transform, Night, raycast: false));

        cone = UIBuild.Panel("Searchlight", transform, UIBuild.WithAlpha(UIBuild.Paper, ConeAlpha), raycast: false);
        cone.GetComponent<Image>().sprite = UITextures.Cone;
        cone.anchorMin = cone.anchorMax = cone.pivot = new Vector2(0.5f, 0f);
        cone.anchoredPosition = Vector2.zero;
        cone.sizeDelta = ConeSize;

        if (skyscraper != null)
        {
            var building = UIBuild.Panel("Skyscraper", transform, TowerTint, raycast: false);
            var image = building.GetComponent<Image>();
            image.sprite = skyscraper;
            image.preserveAspect = true;
            // Rises from the bottom of the screen up past the title.
            building.anchorMin = building.anchorMax = building.pivot = new Vector2(0.5f, 0f);
            building.anchoredPosition = new Vector2(0f, TowerY);
            building.sizeDelta = TowerSize;
            beacon = BuildBeacon(building);
        }

        var vignette = UIBuild.Panel("Vignette", transform, UIBuild.WithAlpha(UIBuild.Smoke, VignetteAlpha), raycast: false);
        UIBuild.Stretch(vignette);
        vignette.GetComponent<Image>().sprite = UITextures.Vignette;
    }

    /// <summary>A red light laid over the one drawn on the spire, so the art's own light seems to blink.</summary>
    Image BuildBeacon(RectTransform building)
    {
        Rect art = skyscraper.rect;
        float scale = Mathf.Min(TowerSize.x / art.width, TowerSize.y / art.height);   // preserveAspect fits the art inside the rect, centred
        float artTop = (TowerSize.y + art.height * scale) / 2f;
        var light = UIBuild.Panel("Beacon", building, UIBuild.Oxblood, raycast: false);
        light.anchorMin = light.anchorMax = new Vector2(0.5f, 0f);
        light.anchoredPosition = new Vector2(0f, artTop - BeaconArtDrop * scale);
        light.sizeDelta = Vector2.one * (BeaconArtPixels * scale);
        return light.GetComponent<Image>();
    }

    void BuildTitle()
    {
        var root = new GameObject("Title", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        UIBuild.Stretch(root);
        titleGroup = root.gameObject.AddComponent<CanvasGroup>();

        titleShadow = TitleText("Shadow", root, UIBuild.WithAlpha(UIBuild.Smoke, TitleShadowAlpha), TitleShadowOffset);
        title = TitleText("Text", root, UIBuild.Paper, Vector2.zero);

        var face = UIBuild.Fonts.Display.faceInfo;
        float capHalf = TitleFontSize * face.capLine / face.pointSize / 2f;   // TMP centres the line, which puts the capitals' middle on TitleY
        rules = new RectTransform[2];
        for (int i = 0; i < rules.Length; i++)
        {
            float y = TitleY + (i == 0 ? 1f : -1f) * (capHalf + RuleGap);
            rules[i] = UIBuild.Panel("Rule", root, UIBuild.WithAlpha(UIBuild.Paper, RuleAlpha), raycast: false);
            UIBuild.Place(rules[i], new Vector2(0f, y), new Vector2(0f, RuleSize.y));   // the intro draws it outward
        }

        tagline = UIBuild.Text("Tagline", root, Tagline, UIBuild.Fonts.Label, 22f, UIBuild.Graphite, 16f);
        UIBuild.Place(tagline.rectTransform, new Vector2(0f, rules[1].anchoredPosition.y - TaglineDrop), TaglineSize);
        tagline.alpha = 0f;
    }

    static TextMeshProUGUI TitleText(string name, Transform parent, Color color, Vector2 offset)
    {
        var text = UIBuild.Text(name, parent, Title, UIBuild.Fonts.Display, TitleFontSize, color, TitleStartSpacing);
        UIBuild.Place(text.rectTransform, new Vector2(0f, TitleY) + offset, TitleSize);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;   // the settling spacing starts wider than the box
        text.alpha = 0f;
        return text;
    }

    void BuildMainRows()
    {
        main.group = PageGroup("Main");
        AddMainRow("Play", () => Load(FirstScene));
        AddMainRow("Chapters", () => StartCoroutine(Switch(main, chapters)));
        AddMainRow("Settings", () => StartCoroutine(OpenSettings()));
        AddMainRow("Quit", Quit);
    }

    void AddMainRow(string label, Action action)
    {
        AddRow(main, label, new Vector2(0f, RowY(main.rows.Count)), MainRowSize, MainRowFontSize, UIBuild.Paper, action);
    }

    /// <summary>The chapters two to a line in story order, a last odd one centred under them, then BACK.</summary>
    void BuildChapterRows()
    {
        chapters.group = PageGroup("Chapters");
        chapters.group.alpha = 0f;

        var entries = ChapterCard.Chapters;
        float columnX = (ChapterRowSize.x + ColumnGap) / 2f;
        for (int i = 0; i < entries.Length; i++)
        {
            bool alone = i == entries.Length - 1 && i % 2 == 0;
            float x = alone ? 0f : (i % 2 == 0 ? -columnX : columnX);
            string scene = entries[i].scene;
            string label = entries[i].chapter.Replace("CHAPTER", "CH") + Separator + entries[i].title;
            AddRow(chapters, label, new Vector2(x, RowY(i / 2)), ChapterRowSize, ChapterRowFontSize, UIBuild.Paper, () => Load(scene));
        }
        AddRow(chapters, "Back", new Vector2(0f, RowY((entries.Length + 1) / 2)), BackRowSize, BackFontSize, UIBuild.Graphite, BackToMain);
    }

    static float RowY(int line) => FirstRowY - line * RowSpacing;

    CanvasGroup PageGroup(string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        UIBuild.Stretch(rect);
        var group = rect.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;   // until the page takes the keys
        return group;
    }

    void AddRow(Page page, string label, Vector2 position, Vector2 size, float fontSize, Color restColor, Action action)
    {
        int index = page.rows.Count;
        var row = UIBuild.Row(label, page.group.transform, size, fontSize, () => Select(page, index), () => Activate(page, index),
            centred: true, restColor: restColor);
        UIBuild.Place((RectTransform)row.transform, position, size);
        row.Selected = index == page.selected;
        page.rows.Add(row);
        page.actions.Add(action);
    }

    // ---------------------------------------------------------------- motion

    /// <summary>The title settles in from wide spacing, the rules draw outward from the middle, then the rows rise in turn.</summary>
    IEnumerator Intro()
    {
        // The rows hide first: they wait out the title and the rules before rising in.
        var rows = main.rows;
        var groups = new CanvasGroup[rows.Count];
        var places = new Vector2[rows.Count];
        for (int i = 0; i < rows.Count; i++)
        {
            groups[i] = rows[i].gameObject.AddComponent<CanvasGroup>();
            groups[i].alpha = 0f;
            places[i] = Position(rows[i]);
        }

        yield return UITween.Run(TitleSeconds, UITween.EaseOutCubic, k =>
        {
            title.characterSpacing = titleShadow.characterSpacing = Mathf.Lerp(TitleStartSpacing, TitleSpacing, k);
            title.alpha = k;
            titleShadow.alpha = TitleShadowAlpha * k;
        });

        yield return UITween.Run(RuleSeconds, UITween.EaseOutCubic, k =>
        {
            foreach (var rule in rules) rule.sizeDelta = new Vector2(RuleSize.x * k, RuleSize.y);
            tagline.alpha = k;
        });

        float total = RowSeconds + RowStagger * (rows.Count - 1);
        yield return UITween.Run(total, t => t, k =>
        {
            for (int i = 0; i < rows.Count; i++)
            {
                float row = UITween.EaseOutCubic(Mathf.Clamp01((k * total - i * RowStagger) / RowSeconds));
                groups[i].alpha = row;
                ((RectTransform)rows[i].transform).anchoredPosition = places[i] + Vector2.down * (RowRise * (1f - row));
            }
        });
        Enter(main);
    }

    void Update()
    {
        cone.localRotation = Quaternion.Euler(0f, 0f, ConeSwayDegrees * Mathf.Sin(2f * Mathf.PI * Time.unscaledTime / ConeSwaySeconds));
        if (beacon != null) beacon.color = UIBuild.WithAlpha(UIBuild.Oxblood, BeaconAlpha(Time.unscaledTime % BeaconCycle));
        music.volume = musicLevel * GameSettings.MusicVolume;

        if (settings.IsOpen) settings.HandleKeys();
        else if (current != null) HandleKeys();
    }

    /// <summary>Fades on, holds, fades off, then stays dark for the rest of the cycle.</summary>
    static float BeaconAlpha(float t) => Mathf.Clamp01(Mathf.Min(t / BeaconFade, (2f * BeaconFade + BeaconHold - t) / BeaconFade));

    void HandleKeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && current == chapters)
        {
            PlayClick();
            BackToMain();
        }
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Step(Vector2.up);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Step(Vector2.down);
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Step(Vector2.left);
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Step(Vector2.right);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            Activate(current, current.selected);
    }

    /// <summary>Moves to the nearest row in the direction of the key, so the arrows follow the chapter grid as it is drawn.</summary>
    void Step(Vector2 direction)
    {
        Vector2 from = Position(current.rows[current.selected]);
        int best = current.selected;
        float bestScore = float.MaxValue;
        for (int i = 0; i < current.rows.Count; i++)
        {
            Vector2 offset = Position(current.rows[i]) - from;
            float along = Vector2.Dot(offset, direction);
            if (along <= 0f) continue;
            float score = along + 2f * Mathf.Abs(offset.x * direction.y - offset.y * direction.x);   // straight ahead beats off to the side
            if (score < bestScore)
            {
                bestScore = score;
                best = i;
            }
        }
        Select(current, best);
    }

    static Vector2 Position(UIBuild.MenuRow row) => ((RectTransform)row.transform).anchoredPosition;

    void Select(Page page, int index)
    {
        if (page != current || index == page.selected) return;
        page.rows[page.selected].Selected = false;
        page.selected = index;
        page.rows[index].Selected = true;
        PlayHover();
    }

    void Activate(Page page, int index)
    {
        if (page != current) return;
        PlayClick();
        page.actions[index]();
    }

    void Enter(Page page)
    {
        page.group.blocksRaycasts = true;
        current = page;
    }

    /// <summary>Takes the keys and the pointer away from the page, so nothing is chosen twice while the menu changes.</summary>
    void Leave(Page page)
    {
        page.group.blocksRaycasts = false;
        current = null;
    }

    void BackToMain() => StartCoroutine(Switch(chapters, main));

    IEnumerator Switch(Page from, Page to)
    {
        Leave(from);
        yield return UITween.Fade(from.group, 0f, PanelFadeSeconds);
        yield return UITween.Fade(to.group, 1f, PanelFadeSeconds);
        Enter(to);
    }

    /// <summary>The settings card takes the middle of the screen, so the title and the rows step aside for it.</summary>
    IEnumerator OpenSettings()
    {
        Leave(main);
        StartCoroutine(UITween.Fade(titleGroup, 0f, PanelFadeSeconds));
        yield return UITween.Fade(main.group, 0f, PanelFadeSeconds);
        settings.Show();
    }

    IEnumerator BackFromSettings()
    {
        StartCoroutine(UITween.Fade(titleGroup, 1f, PanelFadeSeconds));
        yield return UITween.Fade(main.group, 1f, PanelFadeSeconds);
        Enter(main);
    }

    void Load(string scene)
    {
        Leave(current);   // no double choices during the fade
        FadeMusicTo(0f, MusicFadeOutSeconds);
        SceneFader.LoadScene(scene);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------------------------------------------------------- audio

    void SetUpAudio()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>(MusicClip);
        music.loop = true;
        music.playOnAwake = false;
        music.volume = 0f;
        if (music.clip != null)
        {
            music.Play();
            FadeMusicTo(MusicVolume, MusicFadeInSeconds);
        }
        else Debug.LogWarning("MainMenu: couldn't find Resources/" + MusicClip);

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        hoverSound = Resources.Load<AudioClip>(HoverClip);
        clickSound = Resources.Load<AudioClip>(ClickClip);
    }

    void FadeMusicTo(float target, float seconds)
    {
        if (musicFade != null) StopCoroutine(musicFade);
        musicFade = StartCoroutine(FadeMusic(target, seconds));
    }

    IEnumerator FadeMusic(float target, float seconds)
    {
        float start = musicLevel;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
        {
            musicLevel = Mathf.Lerp(start, target, t);
            yield return null;
        }
        musicLevel = target;
    }

    void PlayHover()
    {
        if (hoverSound == null) return;
        sfx.pitch = UnityEngine.Random.Range(0.97f, 1.03f); // tiny variation so repeated hovers don't sound robotic
        sfx.PlayOneShot(hoverSound, HoverVolume * GameSettings.EffectsVolume);
    }

    void PlayClick()
    {
        if (clickSound == null) return;
        sfx.pitch = 1f;
        sfx.PlayOneShot(clickSound, ClickVolume * GameSettings.EffectsVolume);
    }
}
