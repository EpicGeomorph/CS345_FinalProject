using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The pause menu (Design/UI_Spec.md, 4.9). Esc stops the game under a dark screen with PAUSED, the chapter and the
// rows RESUME, CASE BOARD, SETTINGS, MAIN MENU and QUIT down the left, picked with the mouse or the arrow keys.
// Time, sound and the player all stop while it is up. It never opens on the title screen, over the chapter title
// or over anything else that has the screen (PlayerControl.Busy), and the Esc that closes Inspect, the board or
// the tape never also opens it. MAIN MENU and QUIT ask for a second click. Spawns itself once and lives across
// scene loads.
public class PauseMenu : MonoBehaviour
{
    const int SortingOrder = 80;            // over the toast (55), under the ending (90)
    const string MainMenuScene = "MainMenu";
    const string CaseNumber = "CASE No. 52-1130";
    const string Separator = "  ·  ";
    const string ConfirmLabel = "Sure? Click again";

    const float DimAlpha = 0.7f;
    const float ColumnX = 160f;
    const float TitleY = 260f;
    static readonly Vector2 TitleSize = new Vector2(600, 132);   // 1.5x the size: Anton's line is tall
    const float RuleY = 200f;
    static readonly Vector2 RuleSize = new Vector2(160, 3);
    const float ChapterY = 168f;
    static readonly Vector2 ChapterSize = new Vector2(900, 30);
    const float FirstRowY = 100f;
    const float RowSpacing = 76f;
    static readonly Vector2 RowSize = new Vector2(460, 64);
    const float RowFontSize = 28f;
    static readonly Vector2 SettingsPosition = new Vector2(260, 0);

    const float FadeSeconds = 0.2f;
    const float RowSeconds = 0.2f;
    const float RowStagger = 0.04f;
    const float RowEnter = 24f;             // px left of its place that each row slides in from
    const float CloseSeconds = 0.15f;
    const float ConfirmSeconds = 3f;
    const float HoverVolume = 0.25f;
    const float ClickVolume = 0.6f;

    static PauseMenu instance;

    (string label, bool confirm, Action action)[] entries;
    UIBuild.MenuRow[] rows;
    CanvasGroup[] rowGroups;
    CanvasGroup group;
    CanvasGroup rowsGroup;
    TextMeshProUGUI chapterLine;
    SettingsPanel settings;
    Coroutine fade;
    AudioSource sfx;
    AudioClip clickSound;
    AudioClip hoverSound;
    int selected;
    int armed = -1;                         // the row waiting for its second click, or -1
    float armedUntil;
    bool open;
    bool leaving;                           // MAIN MENU was confirmed; the menu stays up until the title screen loads
    bool blockedLastFrame;

    public static bool IsOpen => instance != null && instance.open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        var go = new GameObject("PauseMenu");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PauseMenu>();
    }

    void Awake()
    {
        UIBuild.OverlayCanvas(gameObject, SortingOrder, clickable: true);
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.ignoreListenerPause = true;   // the menu's own clicks must still sound while it pauses everything else
        clickSound = Resources.Load<AudioClip>("Audio/UIClick");
        hoverSound = Resources.Load<AudioClip>("Audio/UIHover");
        entries = new (string, bool, Action)[]
        {
            ("Resume", false, Close),
            ("Case board", false, OpenCaseBoard),
            ("Settings", false, OpenSettings),
            ("Main menu", true, LeaveToMainMenu),
            ("Quit", true, Quit),
        };
        Build();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (!open) return;
        Time.timeScale = 1f;   // stopping play while paused must not leave the editor's time and sound stopped
        AudioListener.pause = false;
    }

    void Build()
    {
        var root = new GameObject("Root", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        UIBuild.Stretch(root);
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        UIBuild.Stretch(UIBuild.Panel("Dim", root, UIBuild.WithAlpha(UIBuild.Smoke, DimAlpha)));   // catches clicks meant for the game
        var vignette = UIBuild.Panel("Vignette", root, UIBuild.Smoke, raycast: false);
        UIBuild.Stretch(vignette);
        vignette.GetComponent<Image>().sprite = UITextures.Vignette;

        var column = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
        column.SetParent(root, false);
        column.anchorMin = column.anchorMax = column.pivot = new Vector2(0f, 0.5f);
        column.anchoredPosition = new Vector2(ColumnX, 0f);
        column.sizeDelta = Vector2.zero;

        var title = UIBuild.Text("Title", column, "PAUSED", UIBuild.Fonts.Display, 88f, UIBuild.Paper);
        PlaceLeft(title.rectTransform, TitleY, TitleSize);
        title.alignment = TextAlignmentOptions.Left;
        PlaceLeft(UIBuild.Panel("Rule", column, UIBuild.Brass, raycast: false), RuleY, RuleSize);
        chapterLine = UIBuild.Text("Chapter", column, "", UIBuild.Fonts.Label, 20f, UIBuild.Graphite, 12f);
        PlaceLeft(chapterLine.rectTransform, ChapterY, ChapterSize);
        chapterLine.alignment = TextAlignmentOptions.Left;
        chapterLine.textWrappingMode = TextWrappingModes.NoWrap;

        var rowsRect = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
        rowsRect.SetParent(column, false);
        PlaceLeft(rowsRect, 0f, Vector2.zero);
        rowsGroup = rowsRect.gameObject.AddComponent<CanvasGroup>();
        rows = new UIBuild.MenuRow[entries.Length];
        rowGroups = new CanvasGroup[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            int index = i;
            rows[i] = UIBuild.Row(entries[i].label, rowsRect, RowSize, RowFontSize, () => Select(index), () => Activate(index));
            PlaceLeft((RectTransform)rows[i].transform, RowY(i), RowSize);
            rowGroups[i] = rows[i].gameObject.AddComponent<CanvasGroup>();
        }

        settings = SettingsPanel.Create(root, SettingsPosition, () => rowsGroup.blocksRaycasts = true);
    }

    static float RowY(int index) => FirstRowY - index * RowSpacing;

    /// <summary>Places rect by its left edge at y, on the column's line.</summary>
    static void PlaceLeft(RectTransform rect, float y, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = size;
    }

    void Update()
    {
        if (!open)
        {
            if (Input.GetKeyDown(KeyCode.Escape) && CanOpen()) Open();
            return;
        }
        if (leaving) return;
        if (armed >= 0 && Time.unscaledTime > armedUntil) Disarm();
        if (settings.IsOpen)
        {
            settings.HandleKeys();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            sfx.PlayOneShot(clickSound, ClickVolume * GameSettings.EffectsVolume);
            Close();
        }
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Select((selected + rows.Length - 1) % rows.Length);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Select((selected + 1) % rows.Length);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) Activate(selected);
    }

    // Sampled after every Update, so an Esc that has just closed Inspect, the board or the tape finds this still true.
    void LateUpdate() => blockedLastFrame = PlayerControl.Busy();

    bool CanOpen()
    {
        return SceneManager.GetActiveScene().name != MainMenuScene && !PlayerControl.Busy() && !blockedLastFrame
            && !ChapterCard.IsShowing;
    }

    void Open()
    {
        open = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        PlayerControl.Freeze(true);
        sfx.PlayOneShot(clickSound, ClickVolume * GameSettings.EffectsVolume);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);   // a gameplay button clicked earlier would also take the menu's Enter and Space

        chapterLine.text = ChapterLine();
        selected = 0;
        for (int i = 0; i < rows.Length; i++) rows[i].Selected = i == selected;
        group.blocksRaycasts = true;
        rowsGroup.blocksRaycasts = true;
        Play(Reveal());
    }

    /// <summary>The backdrop fades in while the rows slide in from the left one after another.</summary>
    IEnumerator Reveal()
    {
        float startAlpha = group.alpha;   // reopened mid-close, it carries on from where the fade had got to
        float total = RowSeconds + RowStagger * (rows.Length - 1);
        yield return UITween.Run(total, t => t, k =>
        {
            float seconds = k * total;
            group.alpha = Mathf.Lerp(startAlpha, 1f, Mathf.Clamp01(seconds / FadeSeconds));
            for (int i = 0; i < rows.Length; i++)
            {
                float row = UITween.EaseOutCubic(Mathf.Clamp01((seconds - i * RowStagger) / RowSeconds));
                rowGroups[i].alpha = row;
                ((RectTransform)rows[i].transform).anchoredPosition = new Vector2(-RowEnter * (1f - row), RowY(i));
            }
        });
    }

    void Close()
    {
        Release();
        PlayerControl.Freeze(false);
        Play(UITween.Fade(group, 0f, CloseSeconds));
    }

    /// <summary>Starts time and sound again and lets go of the screen; the menu itself is hidden by the caller.</summary>
    void Release()
    {
        open = false;
        leaving = false;
        Disarm();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        group.blocksRaycasts = false;
    }

    /// <summary>A scene that loads with the menu up (MAIN MENU, or a fade that was already under way) starts unpaused.</summary>
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || !open) return;
        Release();
        if (settings.IsOpen) settings.Hide();
        if (fade != null) StopCoroutine(fade);
        group.alpha = 0f;
    }

    void Select(int index)
    {
        if (index == selected) return;
        rows[selected].Selected = false;
        selected = index;
        rows[selected].Selected = true;
        sfx.PlayOneShot(hoverSound, HoverVolume * GameSettings.EffectsVolume);
    }

    void Activate(int index)
    {
        sfx.PlayOneShot(clickSound, ClickVolume * GameSettings.EffectsVolume);
        if (entries[index].confirm && armed != index)
        {
            Disarm();
            armed = index;
            armedUntil = Time.unscaledTime + ConfirmSeconds;
            rows[index].SetLabel(ConfirmLabel);
            return;
        }
        Disarm();
        entries[index].action();
    }

    void Disarm()
    {
        if (armed < 0) return;
        rows[armed].SetLabel(entries[armed].label);
        armed = -1;
    }

    void OpenCaseBoard()
    {
        Close();
        CaseBoard.Open();
    }

    void OpenSettings()
    {
        rowsGroup.blocksRaycasts = false;   // the keys and the pointer belong to the card until it goes back
        settings.Show();
    }

    /// <summary>Time and sound start again at once so the fade to the title runs normally; the player stays frozen behind the menu.</summary>
    void LeaveToMainMenu()
    {
        leaving = true;
        rowsGroup.blocksRaycasts = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneFader.LoadScene(MainMenuScene);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>"CHAPTER 2 · THE LOGBOOKS" for the scene being played, or the case number in a scene without a chapter.</summary>
    static string ChapterLine()
    {
        string scene = SceneManager.GetActiveScene().name;
        foreach (var entry in ChapterCard.Chapters)
        {
            if (entry.scene == scene) return entry.chapter + Separator + entry.title.ToUpperInvariant();
        }
        return CaseNumber;
    }

    void Play(IEnumerator routine)
    {
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(routine);
    }
}
