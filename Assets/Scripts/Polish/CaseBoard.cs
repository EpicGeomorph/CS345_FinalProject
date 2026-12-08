using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The case board: press Tab to open the case file, a sheet of paper on the desk with a folder tab for each page
// this chapter has. EVIDENCE (CaseBoardEvidence.cs) files everything found so far as luggage tags, with the chosen
// one's details beside them; THEORY (CaseBoardTheory.cs) is the chapter's theory, once every clue it needs is
// pinned; MAP (CaseBoardMap.cs) is a sketch of the street in The Logbooks. What the file says about each piece of
// evidence is in CaseNotes. Evidence is pinned when its item lands in the inventory (InspectableItem calls Pin),
// when the CCTV tape has played, and when someone talks (Testimony). It stays pinned until a new case starts.
// A level played a second time (Reopen the Case) starts from the board as it was when that level first opened.
// A chapter started from the main menu opens with what the earlier chapters would have pinned (MainCase).
public partial class CaseBoard : MonoBehaviour
{
    static readonly string[] CaseStarts = { "Tutorial", "Level_1" };   // the prologue's case, then the main case
    const string MapScene = "Level_1_5";                                // the one chapter with a street to sketch
    const KeyCode ToggleKey = KeyCode.Tab;
    const string CaseNumber = "CASE No. 52-1130";
    const string Separator = "  ·  ";
    const float HoverVolume = 0.25f;

    static readonly Vector2 BoardSize = new Vector2(1600, 940);
    const float ScreenFill = 0.9f;          // the most of the screen's height (and width) the board may cover
    const float FrameWidth = 8f;
    const float DimAlpha = 0.7f;
    const float DimSeconds = 0.15f;
    const float OpenSeconds = 0.2f;
    const float OpenScale = 0.97f;
    const float CloseSeconds = 0.14f;

    // The sheet lies on the felt blotter, with the page tabs standing on its top edge. Its content keeps
    // ContentRight from the middle, with a top row at TopRowY and a footer at FooterY.
    static readonly Vector2 SheetCentre = new Vector2(0, -36);
    static readonly Vector2 SheetSize = new Vector2(1540, 840);
    const float SheetShadow = 16f;
    const float ShadowAlpha = 0.6f;
    const float ContentRight = 730f;
    const float TopRowY = 350f;
    const float FooterY = -430f;
    const float PageTabsLeft = -750f;
    const float PageTabOverlap = 2f;        // the open page's tab reaches into the sheet, so the two meet without a seam
    const float PageTabHeight = 50f;
    const float PageTabPadding = 30f;
    const float PageTabGap = 8f;
    const float UnderlineHeight = 3f;
    const float UnderlineY = 10f;           // from the tab's bottom

    enum Page { Evidence, Theory, Map }
    static readonly string[] PageNames = { "EVIDENCE", "THEORY", "MAP" };

    readonly struct Evidence
    {
        public readonly string key;
        public readonly string title;
        public readonly Sprite picture;
        public readonly string detail;       // an item's description, a statement's quote
        public readonly UnityAction open;    // the page's PLAY button does this (null: no button)
        public readonly CaseNotes.Entry notes;

        public Evidence(string key, string title, Sprite picture, string detail, UnityAction open, CaseNotes.Entry notes)
        {
            this.key = key;
            this.title = title;
            this.picture = picture;
            this.detail = detail;
            this.open = open;
            this.notes = notes;
        }

        public bool IsStatement => notes.kind == CaseNotes.Kind.Statement;
    }

    static readonly List<Evidence> pinned = new List<Evidence>();
    static readonly List<(string scene, List<Evidence> board)> levelStarts = new List<(string, List<Evidence>)>(); // in the order played
    static int seenCount;          // how many tags the file had shown when it last closed; any after them are NEW
    static Page page;              // the page showing, kept while the file is closed
    static bool theoryOpened;      // this level's theory page has been seen since it appeared
    static CaseBoard instance;

    CanvasGroup group;
    RectTransform board;
    RectTransform tabs;
    RectTransform content;
    TextMeshProUGUI caseLine;
    Coroutine fadeRoutine;
    AudioSource audioSource;
    AudioClip clickSound;
    AudioClip hoverSound;
    AudioClip solvedSound;
    float fit = 1f;
    int laidOutCount;   // how many pieces of evidence were pinned when the file was last laid out
    int tagsShown;      // how many the evidence page has shown since the file opened
    bool open;

    public static bool IsOpen => instance != null && instance.open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        pinned.Clear(); // a fresh play session starts with an empty board
        levelStarts.Clear();
        seenCount = 0;
        CaseTheory.Reset();
        var go = new GameObject("CaseBoard");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CaseBoard>();
    }

    /// <summary>Opens the case file, as Tab does.</summary>
    public static void Open()
    {
        if (instance != null && !instance.open) instance.SetOpen(true);
    }

    /// <summary>Pins an inventory item to the board (once). Chapter: as for the other Pin.</summary>
    public static void Pin(InspectableItem item, string chapter = null)
    {
        // The close-up picture if the item has one, otherwise its inventory icon.
        var button = item.GetComponentInChildren<Button>();
        Sprite picture = item.inspectSprite != null ? item.inspectSprite : button != null ? button.image.sprite : null;
        Pin(item.ItemKey, item.title, picture, item.description, null, chapter);
    }

    /// <summary>Pins evidence to the board (once); CaseNotes must have an entry for its key. Detail is its
    /// description on the evidence page. Open, if given, gets a PLAY button there. Chapter: null for evidence found
    /// just now in this scene, which shows a short "pinned" note; otherwise the scene of the earlier chapter it comes
    /// from (MainCase), and it goes up quietly.</summary>
    public static void Pin(string key, string title, Sprite picture, string detail, UnityAction open, string chapter = null)
    {
        if (instance == null || IsPinned(key)) return;
        var theory = CaseTheory.Current;
        bool wasReady = Ready(theory);
        var evidence = new Evidence(key, title, picture, detail, open, CaseNotes.For(key));
        pinned.Add(evidence);
        if (chapter == null) Toast.Show(title, picture, evidence.IsStatement, !wasReady && Ready(theory));
    }

    public static bool IsPinned(string key) => IndexOf(key) >= 0;

    /// <summary>The evidence's place in the order it was pinned, counting from 1, or 0 if it is not on the board.</summary>
    public static int ExhibitNumber(string key) => IndexOf(key) + 1;

    // A plain loop, not FindIndex with a lambda: Level1_5Handler asks IsPinned every frame, and the lambda's
    // closure would allocate on each call.
    static int IndexOf(string key)
    {
        for (int i = 0; i < pinned.Count; i++)
        {
            if (pinned[i].key == key) return i;
        }
        return -1;
    }

    /// <summary>True once every clue the theory needs is on the board, so showing its page gives nothing away.</summary>
    static bool Ready(CaseTheory.Theory theory)
    {
        if (theory == null) return false;
        foreach (var claim in theory.claims)
        {
            if (!IsPinned(claim.Evidence)) return false;
        }
        return true;
    }

    /// <summary>The chapter a scene belongs to, or null for a scene without one.</summary>
    static (string scene, string chapter, string title)? ChapterOf(string scene)
    {
        foreach (var entry in ChapterCard.Chapters)
        {
            if (entry.scene == scene) return entry;
        }
        return null;
    }

    /// <summary>The pages this chapter's file has, in tab order.</summary>
    static List<Page> Pages()
    {
        var pages = new List<Page> { Page.Evidence };
        if (Ready(CaseTheory.Current)) pages.Add(Page.Theory);
        if (SceneManager.GetActiveScene().name == MapScene) pages.Add(Page.Map);
        return pages;
    }

    void Awake()
    {
        UIBuild.OverlayCanvas(gameObject, 45, clickable: true); // over the "E" prompt (40), under Inspect (50)
        audioSource = gameObject.AddComponent<AudioSource>();
        clickSound = Resources.Load<AudioClip>("Audio/UIClick");
        hoverSound = Resources.Load<AudioClip>("Audio/UIHover");
        solvedSound = Resources.Load<AudioClip>("Audio/InspectSparkle");
        BuildFile();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        int played = levelStarts.FindIndex(start => start.scene == scene.name);
        if (System.Array.IndexOf(CaseStarts, scene.name) >= 0)
        {
            pinned.Clear();
            levelStarts.Clear();
            CaseTheory.Reset();
            Accusation.Reset();
            // Saved as played, so the next chapter sees a normal run and keeps the board as the player built it.
            levelStarts.Add((scene.name, new List<Evidence>()));
        }
        else if (played >= 0)
        {
            // The level is being played again: back to the board it opened with, every theory unproven,
            // and the levels after it forget their boards so they're saved afresh this time round.
            pinned.Clear();
            pinned.AddRange(levelStarts[played].board);
            levelStarts.RemoveRange(played + 1, levelStarts.Count - played - 1);
            CaseTheory.Reset();
        }
        else
        {
            // Chapter select can open a chapter whose chapter before was never played in this run. The main case
            // starts afresh there, so another case's evidence (the prologue's) doesn't stay on the board.
            string previous = MainCase.ChapterBefore(scene.name);
            if (previous != null && levelStarts.FindIndex(start => start.scene == previous) < 0)
            {
                pinned.Clear();
                levelStarts.Clear();
                CaseTheory.Reset();
            }
            // Then whatever the earlier chapters would have pinned goes up before the starting board is saved. After
            // a normal run it is all there already. None of it is NEW: a cold start is no discovery.
            int found = pinned.Count;
            MainCase.PinEarlierChapters(scene.name);
            if (pinned.Count > found) seenCount = pinned.Count;
            levelStarts.Add((scene.name, new List<Evidence>(pinned)));
        }
        seenCount = Mathf.Min(seenCount, pinned.Count); // tags pinned again after the board was cut back are new again
        CaseTheory.LevelLoaded(scene.name);
        page = Page.Evidence;
        theoryOpened = false;
        StopSolve();
        feedback = "";
        chosenClaim = -1;
    }

    void Update()
    {
        if (CctvTape.IsPlaying) return; // the tape plays over the file; its Esc skips the tape, not the file
        if (open && pinned.Count != laidOutCount) LayOut(); // pausing the tape over the open file pins the plate
        if (SceneManager.GetActiveScene().name == "MainMenu") return; // no case file on the title screen
        if (Input.GetKeyDown(ToggleKey))
        {
            if (open) SetOpen(false);
            else if (!PlayerControl.Busy()) SetOpen(true);
        }
        else if (open && Input.GetKeyDown(KeyCode.Escape))
        {
            SetOpen(false);
        }
    }

    void SetOpen(bool value)
    {
        open = value;
        group.blocksRaycasts = open; // stops clicks reaching the inventory behind the file
        PlayerControl.Freeze(open);
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        if (open)
        {
            FitToScreen();
            tagsShown = seenCount;
            ChooseOpeningPage();
            LayOut();
            float startAlpha = group.alpha;
            fadeRoutine = StartCoroutine(UITween.Run(OpenSeconds, t => t, k =>
            {
                group.alpha = Mathf.Lerp(startAlpha, 1f, k * OpenSeconds / DimSeconds);   // the dim is done first
                board.localScale = Vector3.one * fit * Mathf.Lerp(OpenScale, 1f, UITween.EaseOutCubic(k));
            }));
        }
        else
        {
            seenCount = tagsShown;   // evidence the evidence page never showed stays NEW
            fadeRoutine = StartCoroutine(UITween.Fade(group, 0f, CloseSeconds));
        }
    }

    /// <summary>A theory that has just come together opens first, since its slip said to come and test it. Then new
    /// evidence, with the first NEW tag chosen. Otherwise the file opens where it was left.</summary>
    static void ChooseOpeningPage()
    {
        if (pinned.Count > seenCount)
        {
            ShowNewEvidence(pinned[seenCount].key);
            page = Page.Evidence;
        }
        if (Ready(CaseTheory.Current) && !theoryOpened) page = Page.Theory;
    }

    void BuildFile()
    {
        var dim = UIBuild.Panel("Dim", transform, UIBuild.WithAlpha(UIBuild.Smoke, DimAlpha));
        UIBuild.Stretch(dim);
        group = dim.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        board = UIBuild.Panel("Blotter", dim, Color.white, raycast: false);
        UIBuild.Place(board, Vector2.zero, BoardSize);
        var felt = board.GetComponent<Image>();
        felt.sprite = UITextures.Felt;
        felt.type = Image.Type.Tiled;
        UIBuild.Border(board, UIBuild.Frame, FrameWidth);

        var sheet = UIBuild.Panel("Sheet", board, Color.white, raycast: false);
        UIBuild.Place(sheet, SheetCentre, SheetSize);
        Grain(sheet.GetComponent<Image>());
        UIBuild.Shadow(sheet, SheetShadow, UIBuild.WithAlpha(UIBuild.Frame, ShadowAlpha));
        tabs = Container("Tabs", board, Vector2.zero);
        content = Container("Page", board, Vector2.zero);

        caseLine = UIBuild.Text("Case", board, "", UIBuild.Fonts.Label, 15f, UIBuild.FadedInk, 4f);
        caseLine.alignment = TextAlignmentOptions.MidlineLeft;
        PlaceLeft(caseLine.rectTransform, -ContentRight, FooterY, new Vector2(ContentRight, 24));
        var footer = UIBuild.Text("Close", board, "TAB  CLOSE", UIBuild.Fonts.Label, 15f, UIBuild.FadedInk, 4f);
        footer.alignment = TextAlignmentOptions.MidlineRight;
        PlaceLeft(footer.rectTransform, 0f, FooterY, new Vector2(ContentRight, 24));
    }

    /// <summary>Shrinks the file if the screen is too short or narrow for it, so it never runs off the edges.</summary>
    void FitToScreen()
    {
        var screen = ((RectTransform)transform).rect.size;
        fit = Mathf.Min(1f, screen.y * ScreenFill / BoardSize.y, screen.x * ScreenFill / BoardSize.x);
    }

    static RectTransform Container(string name, Transform parent, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        UIBuild.Place(rect, position, Vector2.zero);
        return rect;
    }

    /// <summary>Places rect by its left edge, x and y from its parent's centre.</summary>
    static void PlaceLeft(RectTransform rect, float left, float y, Vector2 size)
    {
        UIBuild.Place(rect, new Vector2(left, y), size);
        rect.pivot = new Vector2(0f, 0.5f);
    }

    /// <summary>Places rect by its top-left corner, x and y from its parent's centre.</summary>
    static void PlaceTopLeft(RectTransform rect, float left, float top, Vector2 size)
    {
        UIBuild.Place(rect, new Vector2(left, top), size);
        rect.pivot = new Vector2(0f, 1f);
    }

    static void AddButton(RectTransform target, UnityAction onClick)
    {
        var button = target.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;   // the file draws its own states
        button.navigation = new Navigation { mode = Navigation.Mode.None };   // a click never selects it, so Space can't press it again (or replay the tape)
        button.onClick.AddListener(onClick);
    }

    /// <summary>Paper with its grain, tiled at the grain's intended scale.</summary>
    static void Grain(Image image)
    {
        image.sprite = UITextures.PaperGrain;
        image.type = Image.Type.Tiled;
        image.pixelsPerUnitMultiplier = 2f;
    }

    /// <summary>Text in the detective's hand: pen ink, slanted.</summary>
    static TextMeshProUGUI Handwriting(string name, Transform parent, string value, float size)
    {
        return UIBuild.Text(name, parent, value, size, UIBuild.PenInk, FontStyles.Italic);
    }

    /// <summary>A small capitalised label, as over a section of a page.</summary>
    static TextMeshProUGUI Label(string name, Transform parent, string value, float size, Color color)
    {
        var label = UIBuild.Text(name, parent, value, UIBuild.Fonts.Label, size, color, 4f, FontStyles.UpperCase);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        return label;
    }

    /// <summary>A straight line of the given width from one point to another.</summary>
    static RectTransform Stroke(Transform parent, Vector2 from, Vector2 to, float width, Color color)
    {
        Vector2 span = to - from;
        var line = UIBuild.Panel("Stroke", parent, color, raycast: false);
        UIBuild.Place(line, from, new Vector2(span.magnitude, width));
        line.pivot = new Vector2(0f, 0.5f);
        line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);
        return line;
    }

    static void Clear(Transform container)
    {
        foreach (Transform child in container) Destroy(child.gameObject);
    }

    void PageClicked(Page clicked)
    {
        page = clicked;
        audioSource.PlayOneShot(clickSound);
        LayOut();
    }

    void Hovered()
    {
        audioSource.PlayOneShot(hoverSound, HoverVolume);
    }

    /// <summary>Rebuilds the page tabs, the footer and the page showing.</summary>
    void LayOut()
    {
        StopSolve();
        Clear(tabs);
        Clear(content);
        var pages = Pages();
        if (!pages.Contains(page)) page = Page.Evidence;
        if (page == Page.Theory) theoryOpened = true;
        LayOutPageTabs(pages);

        var current = ChapterOf(SceneManager.GetActiveScene().name);
        caseLine.text = current == null
            ? CaseNumber
            : CaseNumber + Separator + current.Value.chapter + Separator + current.Value.title.ToUpperInvariant();

        switch (page)
        {
            case Page.Evidence: LayOutEvidence(); break;
            case Page.Theory: LayOutTheory(CaseTheory.Current); break;
            case Page.Map: LayOutMap(); break;
        }
        laidOutCount = pinned.Count;
    }

    /// <summary>A folder tab for each page, standing on the sheet's top edge. The open page's tab is the sheet's own
    /// paper with a brass underline; the others are darker manila.</summary>
    void LayOutPageTabs(List<Page> pages)
    {
        float left = PageTabsLeft;
        float sheetTop = SheetCentre.y + SheetSize.y / 2f;
        foreach (var tabPage in pages)
        {
            bool active = tabPage == page;
            var tab = UIBuild.Panel("Tab", tabs, active ? Color.white : UIBuild.AgedPaper);
            if (active) Grain(tab.GetComponent<Image>());
            var label = UIBuild.Text("Label", tab, PageNames[(int)tabPage], UIBuild.Fonts.Label, 20f,
                active ? UIBuild.Ink : UIBuild.FadedInk, 6f);
            float width = label.preferredWidth + 2f * PageTabPadding;
            float bottom = active ? sheetTop - PageTabOverlap : sheetTop;
            UIBuild.Place(tab, new Vector2(left, bottom), new Vector2(width, PageTabHeight + sheetTop - bottom));
            tab.pivot = Vector2.zero;
            UIBuild.Stretch(label.rectTransform);
            if (active)
            {
                var underline = UIBuild.Panel("Underline", tab, UIBuild.Brass, raycast: false);
                underline.anchorMin = underline.anchorMax = underline.pivot = new Vector2(0.5f, 0f);
                underline.anchoredPosition = new Vector2(0f, UnderlineY);
                underline.sizeDelta = new Vector2(label.preferredWidth, UnderlineHeight);
            }
            else
            {
                var clicked = tabPage;
                AddButton(tab, () => PageClicked(clicked));
            }
            left += width + PageTabGap;
        }
    }

    // Something on a page that answers the pointer: on hover it straightens and grows a little, and the file plays
    // its hover sound if asked to.
    sealed class Lift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        const float Seconds = 0.12f;
        const float Grow = 1.05f;

        CaseBoard owner;
        float tilt;
        float scale;
        bool sound;
        bool hovered;
        float progress;

        public void Init(CaseBoard board, float restTilt, float restScale, bool hoverSound)
        {
            owner = board;
            tilt = restTilt;
            scale = restScale;
            sound = hoverSound;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            if (sound) owner.Hovered();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
        }

        void Update()
        {
            progress = Mathf.MoveTowards(progress, hovered ? 1f : 0f, Time.unscaledDeltaTime / Seconds);
            Apply();
        }

        void Apply()
        {
            float k = UITween.EaseOutCubic(progress);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(tilt, 0f, k));
            transform.localScale = Vector3.one * scale * Mathf.Lerp(1f, Grow, k);
        }
    }
}
