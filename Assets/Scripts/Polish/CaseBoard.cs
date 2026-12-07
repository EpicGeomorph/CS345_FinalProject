using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The case board: press Tab to see every piece of evidence found so far, pinned to a felt board as photos
// (Design/UI_Spec.md, 4.7). Evidence is pinned when its item lands in the inventory (InspectableItem calls Pin),
// when the CCTV tape has played, and when someone talks (Testimony). It stays pinned until a new case starts.
// A level played a second time (Reopen the Case) starts from the board as it was when that level first opened.
// A chapter started from the main menu opens with what the earlier chapters would have pinned (MainCase).
// Two tabs show either this chapter's evidence (plus every statement and anything that plays back) or the whole case.
// Once every clue the chapter's theory (CaseTheory) needs is pinned, the theory appears across the top, so
// its claims never give the answers away early. Click a card to put it on the next open claim, click a
// claim to take its card back off. Red string runs from each card to the claim it backs up, and a proven
// theory is stamped CONFIRMED.
public class CaseBoard : MonoBehaviour
{
    static readonly string[] CaseStarts = { "Tutorial", "Level_1" };   // the prologue's case, then the main case
    const KeyCode ToggleKey = KeyCode.Tab;
    const string CaseNumber = "CASE No. 52-1130";
    const string Separator = "  ·  ";
    const string SolvedLine = "That's it. Time to tell the Supervisor.";
    const float HoverVolume = 0.25f;

    static readonly Vector2 BoardSize = new Vector2(1600, 940);
    const float ScreenFill = 0.9f;          // the most of the screen's height (and width) the board may cover
    const float FrameWidth = 16f;
    const float InnerShadowDepth = 32f;
    const float InnerShadowAlpha = 0.6f;
    const float DimAlpha = 0.7f;
    const float DimSeconds = 0.15f;
    const float OpenSeconds = 0.2f;
    const float OpenScale = 0.97f;
    const float CloseSeconds = 0.14f;

    static readonly Vector2 HeadingPosition = new Vector2(0, 430);
    static readonly Vector2 ChapterLinePosition = new Vector2(0, 398);
    const float TabsLeft = -760f;           // two tabs centred on -640 would run off the felt, so they start here
    const float TabsY = 430f;
    const float TabHeight = 48f;
    const float TabPadding = 12f;
    const float TabGap = 16f;
    const float UnderlineY = 8f;
    const float UnderlineHeight = 3f;

    // The theory card; positions on it are from its centre. Its top edge (+378) stays under the chapter line and its
    // bottom (+98) above the cards' grid.
    static readonly Vector2 TheoryCentre = new Vector2(0, 238);
    static readonly Vector2 TheorySize = new Vector2(1480, 280);
    const float TheoryShadow = 14f;
    const float ShadowAlpha = 0.5f;
    const float TextLeft = -700f;           // the THEORY label and the claims
    const float TitleLeft = -560f;
    const float TitleY = 100f;
    const float ClaimTop = 16f;
    const float ClaimSpacing = 56f;
    const float ClaimGap = 24f;             // between a claim and its slot
    const float TickSize = 22f;
    const float TickGap = 28f;              // from the tick's left edge to the claim
    const float SlotX = 450f;
    static readonly Vector2 SlotSize = new Vector2(520, 46);
    const float SlotPinSize = 12f;
    const float SlotPinX = 16f;             // from the slot's left edge
    const float SlotTextLeft = 32f;
    const float SlotTextRight = 12f;
    const float FromTagWidth = 88f;
    static readonly Color SlotColor = new Color(0f, 0f, 0f, 0.06f);

    // On the paper, clear of the slots and the card's top edge even when turned.
    static readonly Vector2 StampCentre = new Vector2(580, 92);
    static readonly Vector2 StampSize = new Vector2(260, 64);
    const float StampTilt = -7f;
    const float StampBorder = 4f;
    const float StampAlpha = 0.92f;
    const float StampWearAlpha = 0.35f;

    const float TickSeconds = 0.15f;
    const float TickStagger = 0.12f;
    const float SlamSeconds = 0.16f;
    const float SlamScale = 1.7f;
    const float SettleSeconds = 0.12f;      // the board shakes over the same time
    const float SettlePeak = 1.04f;
    const float ShakeDistance = 5f;
    const float ShakeSwings = 4f;           // half-turns of the shake
    const float TypeSpeed = 60f;            // letters per second

    // The status line sits in the narrow gap between the theory and the cards, on a dark plate so it stays
    // readable where it overlaps the top row of cards.
    static readonly Vector2 StatusPosition = new Vector2(0, 88);
    const float StatusHeight = 40f;
    const float StatusPadding = 24f;
    const float StatusAlpha = 0.8f;

    static readonly Vector2 CardSize = new Vector2(168, 200);
    static readonly Vector2 WellSize = new Vector2(148, 128);
    const float WellY = 24f;
    const float PictureInset = 4f;
    const float CaptionY = -70f;
    static readonly Vector2 CaptionSize = new Vector2(152, 52);
    const float StripHeight = 22f;
    const float PinDrop = 12f;              // the pin's centre below the card's top edge
    const float CardPinSize = 22f;
    const float CardShadow = 10f;
    const float HoverShadow = 18f;
    const float PlacedAlpha = 0.55f;
    static readonly Vector2 NewChipSize = new Vector2(52, 22);
    static readonly Vector2 NewChipPosition = new Vector2(64, 94);
    const float NewChipTilt = 8f;
    static readonly Vector2 PlaySize = new Vector2(64, 24);
    static readonly float[] CardTilt = { -4f, 3f, -2f, 5f, -3f, 2f, 4f, -5f };

    // The cards fit inside x +-760, y +90 to -336. A chapter with no theory has no theory card above them,
    // so its cards may rise to just under the heading.
    const float GridWidth = 1520f;
    const float GridTop = 90f;
    const float OpenGridTop = 360f;
    const float GridBottom = -336f;
    static readonly Vector2 CellSize = new Vector2(200, 213);   // two rows of full-size cards fill the height
    const float ScaleStep = 0.01f;

    static readonly Vector2 DetailPosition = new Vector2(0, -380);
    static readonly Vector2 DetailSize = new Vector2(1400, 64);
    const float DetailAlpha = 0.8f;
    const float DetailPadding = 32f;
    const float DetailGap = 20f;
    const float DetailTitleMax = 480f;
    const float DetailFadeSeconds = 0.1f;

    const float StringWidth = 3f;
    const float StringShadowWidth = 2f;
    static readonly Vector2 StringShadowOffset = new Vector2(2, -2);
    const float StringSeconds = 0.25f;

    readonly struct Evidence
    {
        public readonly string key;
        public readonly string title;
        public readonly Sprite picture;
        public readonly string detail;       // shown on hover: an item's description, a statement's quote
        public readonly string scene;        // where it was pinned, for the THIS CHAPTER tab
        public readonly UnityAction open;    // the card's PLAY button does this (null: no button)

        public Evidence(string key, string title, Sprite picture, string detail, string scene, UnityAction open)
        {
            this.key = key;
            this.title = title;
            this.picture = picture;
            this.detail = detail;
            this.scene = scene;
            this.open = open;
        }
    }

    static readonly List<Evidence> pinned = new List<Evidence>();
    static readonly List<(string scene, List<Evidence> board)> levelStarts = new List<(string, List<Evidence>)>(); // in the order played
    static int seenCount;      // how many cards the board had shown when it last closed; any after them are NEW
    static bool wholeCase;     // the WHOLE CASE tab is chosen
    static CaseBoard instance;

    CanvasGroup group;
    RectTransform board;
    TextMeshProUGUI chapterLine;
    readonly TextMeshProUGUI[] tabs = new TextMeshProUGUI[2];
    readonly RectTransform[] underlines = new RectTransform[2];
    RectTransform theoryCard;
    RectTransform cards;
    RectTransform strings;
    RectTransform pins;
    TextMeshProUGUI emptyText;
    RectTransform statusPlate;
    TextMeshProUGUI statusText;
    TextMeshProUGUI idleText;
    CanvasGroup hoverGroup;
    TextMeshProUGUI detailTitle;
    TextMeshProUGUI detailText;
    readonly List<Image> ticks = new List<Image>();
    CanvasGroup stamp;
    Coroutine fadeRoutine;
    Coroutine detailFade;
    Coroutine stringDraw;
    Coroutine solving;
    AudioSource audioSource;
    AudioClip clickSound;
    AudioClip hoverSound;
    AudioClip solvedSound;
    float fit = 1f;
    int laidOutCount;   // how many cards were pinned when the board was last laid out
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

    /// <summary>Opens the board, as Tab does.</summary>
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

    /// <summary>Pins evidence to the board (once). Detail shows while the card is hovered. Open, if given, gets a
    /// PLAY button on the card. Chapter: null for evidence found just now in this scene, which shows a short
    /// "pinned" note; otherwise the scene of the earlier chapter it comes from (MainCase), and it goes up quietly.</summary>
    public static void Pin(string key, string title, Sprite picture, string detail, UnityAction open, string chapter = null)
    {
        if (instance == null || IsPinned(key)) return;
        var theory = CaseTheory.Current;
        bool wasReady = Ready(theory);
        pinned.Add(new Evidence(key, title, picture, detail, chapter ?? SceneManager.GetActiveScene().name, open));
        if (chapter == null) Toast.Show(title, picture, Testimony.IsStatement(key), !wasReady && Ready(theory));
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

    /// <summary>True once every clue the theory needs is on the board, so showing its claims gives nothing away.</summary>
    static bool Ready(CaseTheory.Theory theory)
    {
        if (theory == null) return false;
        foreach (var claim in theory.claims)
        {
            if (!IsPinned(claim.Evidence)) return false;
        }
        return true;
    }

    static bool Proves(CaseTheory.Theory theory, string key)
    {
        foreach (var claim in theory.claims)
        {
            if (claim.Evidence == key) return true;
        }
        return false;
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

    static string Quoted(string text) => "\"" + text + "\"";

    void Awake()
    {
        UIBuild.OverlayCanvas(gameObject, 45, clickable: true); // over the "E" prompt (40), under Inspect (50)
        audioSource = gameObject.AddComponent<AudioSource>();
        clickSound = Resources.Load<AudioClip>("Audio/UIClick");
        hoverSound = Resources.Load<AudioClip>("Audio/UIHover");
        solvedSound = Resources.Load<AudioClip>("Audio/InspectSparkle");
        BuildBoard();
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
        seenCount = Mathf.Min(seenCount, pinned.Count); // cards pinned again after the board was cut back are new again
        CaseTheory.LevelLoaded(scene.name);
        StopSolve();
        ShowStatus("");
    }

    void Update()
    {
        if (CctvTape.IsPlaying) return; // the tape plays over the board; its Esc skips the tape, not the board
        if (open && pinned.Count != laidOutCount) LayOut(); // pausing the tape over the open board pins the plate
        if (SceneManager.GetActiveScene().name == "MainMenu") return; // no case board on the title screen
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
        group.blocksRaycasts = open; // stops clicks reaching the inventory behind the board
        PlayerControl.Freeze(open);
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        if (open)
        {
            FitToScreen();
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
            seenCount = laidOutCount;   // a card pinned since the last layout was never seen, so it stays NEW
            fadeRoutine = StartCoroutine(UITween.Fade(group, 0f, CloseSeconds));
        }
    }

    void BuildBoard()
    {
        var dim = UIBuild.Panel("Dim", transform, UIBuild.WithAlpha(UIBuild.Smoke, DimAlpha));
        UIBuild.Stretch(dim);
        group = dim.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        board = UIBuild.Panel("Board", dim, Color.white, raycast: false);
        UIBuild.Place(board, Vector2.zero, BoardSize);
        var felt = board.GetComponent<Image>();
        felt.sprite = UITextures.Felt;
        felt.type = Image.Type.Tiled;
        // The frame is centred on the board's edge, so the shadow starts where the frame's inner half ends.
        InnerShadow(board, FrameWidth / 2f, InnerShadowDepth, UIBuild.WithAlpha(UIBuild.Frame, InnerShadowAlpha));
        UIBuild.Border(board, UIBuild.Frame, FrameWidth);

        var heading = UIBuild.Text("Heading", board, "CASE BOARD", UIBuild.Fonts.Display, 44f, UIBuild.Paper, 14f);
        UIBuild.Place(heading.rectTransform, HeadingPosition, new Vector2(800, 60));
        chapterLine = UIBuild.Text("Chapter", board, "", UIBuild.Fonts.Label, 18f, UIBuild.Graphite, 10f);
        UIBuild.Place(chapterLine.rectTransform, ChapterLinePosition, new Vector2(900, 26));

        for (int i = 0; i < tabs.Length; i++)
        {
            var tab = UIBuild.Text("Tab", board, "", UIBuild.Fonts.Label, 20f, UIBuild.Graphite, 6f);
            tab.raycastTarget = true;
            tab.rectTransform.pivot = new Vector2(0f, 0.5f);
            bool showsWholeCase = i == 1;
            AddButton(tab.rectTransform, () => TabClicked(showsWholeCase));
            var underline = UIBuild.Panel("Underline", tab.rectTransform, UIBuild.Paper, raycast: false);
            underline.anchorMin = underline.anchorMax = underline.pivot = new Vector2(0.5f, 0f);
            underline.anchoredPosition = new Vector2(0f, UnderlineY);
            tabs[i] = tab;
            underlines[i] = underline;
        }

        var detailBar = UIBuild.Panel("Detail", board, UIBuild.WithAlpha(UIBuild.InkPanel, DetailAlpha), raycast: false);
        UIBuild.Place(detailBar, DetailPosition, DetailSize);
        idleText = UIBuild.Text("Idle", detailBar, "", 22f, UIBuild.Graphite, FontStyles.Normal);
        UIBuild.Stretch(idleText.rectTransform);
        var hover = new GameObject("Hover", typeof(RectTransform)).GetComponent<RectTransform>();
        hover.SetParent(detailBar, false);
        UIBuild.Stretch(hover);
        hoverGroup = hover.gameObject.AddComponent<CanvasGroup>();
        hoverGroup.alpha = 0f;
        detailTitle = UIBuild.Text("Title", hover, "", UIBuild.Fonts.Label, 22f, UIBuild.AgedPaper, 4f, FontStyles.UpperCase);
        detailText = UIBuild.Text("Text", hover, "", 24f, UIBuild.Paper, FontStyles.Normal);
        foreach (var text in new[] { detailTitle, detailText })
        {
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }

        emptyText = UIBuild.Text("Empty", board, "", 30, UIBuild.Paper, FontStyles.Italic);
        UIBuild.Place(emptyText.rectTransform, new Vector2(0f, (GridTop + GridBottom) / 2f), new Vector2(1200, 60));

        // Drawn in this order: the theory, the cards, the string over them, the pins on top, then the status line.
        theoryCard = Container("Theory", board, TheoryCentre);
        cards = Container("Cards", board, Vector2.zero);
        strings = Container("Strings", board, Vector2.zero);
        pins = Container("Pins", board, Vector2.zero);

        statusPlate = UIBuild.Panel("Status", board, UIBuild.WithAlpha(UIBuild.InkPanel, StatusAlpha), raycast: false);
        UIBuild.Place(statusPlate, StatusPosition, new Vector2(0f, StatusHeight));
        statusText = UIBuild.Text("Text", statusPlate, "", 24, UIBuild.Paper, FontStyles.Italic);
        UIBuild.Stretch(statusText.rectTransform);
        statusPlate.gameObject.SetActive(false);
    }

    /// <summary>Darkens the inside of each edge of rect, fading out over depth px, starting inset px in.</summary>
    static void InnerShadow(RectTransform rect, float inset, float depth, Color color)
    {
        foreach (var outward in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
        {
            bool across = outward.y != 0f;   // the top or bottom edge
            var anchor = new Vector2(0.5f, 0.5f) + outward / 2f;
            var strip = UIBuild.Panel("InnerShadow", rect, color, raycast: false);
            strip.anchorMin = across ? new Vector2(0f, anchor.y) : new Vector2(anchor.x, 0f);
            strip.anchorMax = across ? new Vector2(1f, anchor.y) : new Vector2(anchor.x, 1f);
            strip.sizeDelta = across ? new Vector2(-2f * inset, depth) : new Vector2(depth, -2f * inset);
            strip.anchoredPosition = -outward * (inset + depth / 2f);
            // The fades are solid at the bottom and the left; mirror them so the solid side meets its edge.
            strip.localScale = new Vector3(outward.x > 0f ? -1f : 1f, outward.y > 0f ? -1f : 1f, 1f);
            strip.GetComponent<Image>().sprite = across ? UITextures.VerticalFade : UITextures.HorizontalFade;
        }
    }

    /// <summary>Shrinks the board if the screen is too short or narrow for it, so it never runs off the edges.</summary>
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

    static void AddButton(RectTransform target, UnityAction onClick)
    {
        var button = target.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;   // the board draws its own states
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

    void TabClicked(bool showWholeCase)
    {
        wholeCase = showWholeCase;
        audioSource.PlayOneShot(clickSound);
        LayOut();
    }

    void CardClicked(string key)
    {
        string hint = CaseTheory.Place(key);
        audioSource.PlayOneShot(clickSound);
        LayOut(key);
        if (CaseTheory.Current.solved) solving = StartCoroutine(Solve());
        else ShowStatus(hint ?? "");
    }

    void ClaimClicked(int claim)
    {
        CaseTheory.Remove(claim);
        audioSource.PlayOneShot(clickSound);
        LayOut();
        ShowStatus("");
    }

    void ShowStatus(string text)
    {
        statusText.text = text;
        statusText.maxVisibleCharacters = int.MaxValue;
        statusPlate.gameObject.SetActive(text.Length > 0);
        if (text.Length > 0) statusPlate.sizeDelta = new Vector2(statusText.preferredWidth + 2f * StatusPadding, StatusHeight);
    }

    /// <summary>THIS CHAPTER: what was pinned in this scene, plus every statement, plus anything with a PLAY button,
    /// since replaying the tape is how Chapter 2 moves on. The theory's own evidence is a safety net; if it is ever
    /// needed the tab singles out an answer, so it warns.</summary>
    static List<Evidence> ChapterCards(CaseTheory.Theory theory)
    {
        string scene = SceneManager.GetActiveScene().name;
        var chapter = new List<Evidence>();
        foreach (var evidence in pinned)
        {
            if (evidence.scene == scene || Testimony.IsStatement(evidence.key) || evidence.open != null)
            {
                chapter.Add(evidence);
            }
            else if (theory != null && Proves(theory, evidence.key))
            {
                Debug.LogWarning($"'{evidence.key}' backs this chapter's theory but was pinned in {evidence.scene}, so the chapter tab shows it on its own.");
                chapter.Add(evidence);
            }
        }
        return chapter;
    }

    /// <summary>The largest card scale, up to 1, at which the rows fit between top and the grid's bottom, and the
    /// columns at that scale.</summary>
    static (float scale, int columns) GridFit(int count, float top)
    {
        for (float scale = 1f; ; scale -= ScaleStep)
        {
            int columns = Mathf.FloorToInt(GridWidth / (CellSize.x * scale));
            int rows = Mathf.CeilToInt((float)count / columns);
            if (rows * CellSize.y * scale <= top - GridBottom) return (scale, columns);
        }
    }

    /// <summary>Rebuilds the heading, tabs, theory, cards, string and pins. JustPlaced: the card whose string draws in.</summary>
    void LayOut(string justPlaced = null)
    {
        StopSolve();
        if (stringDraw != null) StopCoroutine(stringDraw);
        foreach (var container in new[] { theoryCard, cards, strings, pins })
        {
            foreach (Transform child in container) Destroy(child.gameObject);
        }
        var theory = CaseTheory.Current;
        bool ready = Ready(theory);
        bool choosing = ready && !theory.solved;
        var chapter = ChapterCards(theory);
        var shown = wholeCase ? pinned : chapter;

        var current = ChapterOf(SceneManager.GetActiveScene().name);
        chapterLine.text = current == null
            ? CaseNumber
            : CaseNumber + Separator + current.Value.chapter + Separator + current.Value.title.ToUpperInvariant();
        LayOutTabs(chapter.Count);
        emptyText.enabled = shown.Count == 0;
        emptyText.text = pinned.Count == 0
            ? "No evidence yet. Search the scene and talk to people."
            : "Nothing new this chapter. See WHOLE CASE.";
        idleText.text = choosing ? "Click a clue to put it on the theory" + Separator + "TAB  close" : "TAB  close";
        Hovered(null);

        var cardPins = new Dictionary<string, Vector2>();
        float top = theory == null ? OpenGridTop : GridTop;
        var (scale, columns) = GridFit(shown.Count, top);
        int rows = Mathf.CeilToInt((float)shown.Count / columns);
        var cell = CellSize * scale;
        float middle = (top + GridBottom) / 2f;
        for (int i = 0; i < shown.Count; i++)
        {
            int row = i / columns;
            int inRow = Mathf.Min(columns, shown.Count - row * columns);
            var centre = new Vector2((i % columns - (inRow - 1) / 2f) * cell.x, middle + ((rows - 1) / 2f - row) * cell.y);
            var pin = centre + new Vector2(0f, (CardSize.y / 2f - PinDrop) * scale);
            var evidence = shown[i];
            bool placed = theory != null && System.Array.IndexOf(theory.placed, evidence.key) >= 0;
            Card(evidence, pin, CardTilt[i % CardTilt.Length], scale, choosing && !placed, placed, IndexOf(evidence.key) >= seenCount);
            PinAt(pin, CardPinSize);
            cardPins[evidence.key] = pin;
        }

        if (ready)
        {
            BuildTheory(theory, cardPins, justPlaced);
        }
        else if (theory != null)
        {
            var waiting = UIBuild.Text("Waiting", theoryCard, "Keep investigating. A theory comes together once every clue is found.", 26, UIBuild.Paper, FontStyles.Italic);
            UIBuild.Place(waiting.rectTransform, Vector2.zero, new Vector2(1400, 50));
        }
        laidOutCount = pinned.Count;
    }

    void LayOutTabs(int chapterCount)
    {
        string[] labels = { $"THIS CHAPTER ({chapterCount})", $"WHOLE CASE ({pinned.Count})" };
        float left = TabsLeft;
        for (int i = 0; i < tabs.Length; i++)
        {
            bool active = (i == 1) == wholeCase;
            var tab = tabs[i];
            tab.text = labels[i];
            tab.color = active ? UIBuild.Paper : UIBuild.Graphite;
            float textWidth = tab.preferredWidth;
            tab.rectTransform.anchoredPosition = new Vector2(left, TabsY);
            tab.rectTransform.sizeDelta = new Vector2(textWidth + 2f * TabPadding, TabHeight);
            underlines[i].sizeDelta = new Vector2(textWidth, UnderlineHeight);
            underlines[i].gameObject.SetActive(active);
            left += textWidth + 2f * TabPadding + TabGap;
        }
    }

    void PinAt(Vector2 position, float size)
    {
        var pin = UIBuild.Panel("Pin", pins, Color.white, raycast: false);
        pin.GetComponent<Image>().sprite = UITextures.Pin;
        UIBuild.Place(pin, position, Vector2.one * size);
    }

    /// <summary>The theory card: its title, one row per claim with a tick and a slot for a card, string from each
    /// placed card to its slot, and the stamp once the theory is proven.</summary>
    void BuildTheory(CaseTheory.Theory theory, Dictionary<string, Vector2> cardPins, string justPlaced)
    {
        var card = UIBuild.Panel("Card", theoryCard, Color.white, raycast: false);
        UIBuild.Place(card, Vector2.zero, TheorySize);
        Grain(card.GetComponent<Image>());
        UIBuild.Shadow(card, TheoryShadow, UIBuild.WithAlpha(UIBuild.Frame, ShadowAlpha));

        var label = UIBuild.Text("Label", card, "THEORY", UIBuild.Fonts.Label, 22f, UIBuild.FadedInk, 8f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        PlaceLeft(label.rectTransform, TextLeft, TitleY, new Vector2(TitleLeft - TextLeft, 40));
        var title = UIBuild.Text("Title", card, theory.title, 32f, UIBuild.Ink, FontStyles.Bold);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        PlaceLeft(title.rectTransform, TitleLeft, TitleY, new Vector2(-TextLeft - TitleLeft, 44));

        ticks.Clear();
        float slotLeft = SlotX - SlotSize.x / 2f;
        for (int i = 0; i < theory.claims.Length; i++)
        {
            float y = ClaimTop - i * ClaimSpacing;
            var claim = UIBuild.Text("Claim", card, theory.claims[i].text, 26f, UIBuild.Ink, FontStyles.Normal);
            claim.alignment = TextAlignmentOptions.MidlineLeft;
            PlaceLeft(claim.rectTransform, TextLeft, y, new Vector2(slotLeft - ClaimGap - TextLeft, SlotSize.y));

            string key = theory.placed[i];
            bool removable = key != null && !theory.solved;
            var slot = UIBuild.Panel("Slot", card, key == null ? SlotColor : UIBuild.Ink, raycast: removable);
            UIBuild.Place(slot, new Vector2(SlotX, y), SlotSize);
            UIBuild.Border(slot, UIBuild.Ink, 2f);
            if (removable)
            {
                int index = i;
                AddButton(slot, () => ClaimClicked(index));
            }
            if (key == null)
            {
                UIBuild.Stretch(UIBuild.Text("Empty", slot, "click a clue below", 22f, UIBuild.FadedInk, FontStyles.Italic).rectTransform);
                continue;
            }

            var tick = UIBuild.Panel("Tick", card, UIBuild.Oxblood, raycast: false);
            PlaceLeft(tick, TextLeft - TickGap, y, Vector2.one * TickSize);
            var tickImage = tick.GetComponent<Image>();
            tickImage.sprite = UITextures.Tick;
            tickImage.type = Image.Type.Filled;   // so the solve sequence can draw it in from the left
            tickImage.fillMethod = Image.FillMethod.Horizontal;
            ticks.Add(tickImage);

            var evidence = pinned[IndexOf(key)];
            bool hidden = !cardPins.TryGetValue(key, out var cardPin);   // the tab has filtered its card out
            var name = UIBuild.Text("Title", slot, evidence.title, UIBuild.Fonts.Label, 22f, UIBuild.Paper, 0f, FontStyles.UpperCase);
            name.alignment = TextAlignmentOptions.MidlineLeft;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            UIBuild.Stretch(name.rectTransform);
            name.rectTransform.offsetMin = new Vector2(SlotTextLeft, 0f);
            name.rectTransform.offsetMax = new Vector2(-SlotTextRight - (hidden ? FromTagWidth : 0f), 0f);

            var slotPin = TheoryCentre + new Vector2(slotLeft + SlotPinX, y);
            PinAt(slotPin, SlotPinSize);
            if (!hidden)
            {
                RedString(cardPin, slotPin, key == justPlaced);
            }
            else if (ChapterOf(evidence.scene) is { } chapter)
            {
                var tag = UIBuild.Text("From", slot, "FROM " + chapter.chapter.Replace("CHAPTER", "CH"), UIBuild.Fonts.Label, 13f,
                    UIBuild.WithAlpha(UIBuild.Paper, 0.7f));
                tag.alignment = TextAlignmentOptions.MidlineRight;
                tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = tag.rectTransform.pivot = new Vector2(1f, 0.5f);
                tag.rectTransform.anchoredPosition = new Vector2(-SlotTextRight, 0f);
                tag.rectTransform.sizeDelta = new Vector2(FromTagWidth, SlotSize.y);
            }
        }

        stamp = theory.solved ? Stamp(card) : null;
    }

    static CanvasGroup Stamp(RectTransform card)
    {
        var rect = Container("Stamp", card, StampCentre);
        rect.sizeDelta = StampSize;
        rect.localRotation = Quaternion.Euler(0f, 0f, StampTilt);
        UIBuild.Border(rect, UIBuild.Oxblood, StampBorder);
        UIBuild.Stretch(UIBuild.Text("Text", rect, "CONFIRMED", UIBuild.Fonts.Display, 40f, UIBuild.Oxblood, 6f).rectTransform);
        var wear = UIBuild.Panel("Wear", rect, UIBuild.WithAlpha(UIBuild.Paper, StampWearAlpha), raycast: false);
        UIBuild.Stretch(wear);
        var speckle = wear.GetComponent<Image>();
        speckle.sprite = UITextures.Speckle;
        speckle.type = Image.Type.Tiled;
        var stampGroup = rect.gameObject.AddComponent<CanvasGroup>();
        stampGroup.alpha = StampAlpha;
        return stampGroup;
    }

    /// <summary>The proof lands: the ticks draw in, the stamp slams down, the board shakes and the solved line types out.</summary>
    IEnumerator Solve()
    {
        ShowStatus("");
        stamp.alpha = 0f;
        float drawSeconds = TickStagger * (ticks.Count - 1) + TickSeconds;
        yield return UITween.Run(drawSeconds, t => t, k =>
        {
            for (int i = 0; i < ticks.Count; i++)
            {
                ticks[i].fillAmount = UITween.EaseOutCubic(Mathf.Clamp01((k * drawSeconds - i * TickStagger) / TickSeconds));
            }
        });

        var stampRect = stamp.transform;
        yield return UITween.Run(SlamSeconds, UITween.EaseInQuad, k =>
        {
            stampRect.localScale = Vector3.one * Mathf.Lerp(SlamScale, 1f, k);
            stamp.alpha = k * StampAlpha;
        });
        audioSource.PlayOneShot(solvedSound);
        yield return UITween.Run(SettleSeconds, t => t, k =>
        {
            stampRect.localScale = Vector3.one * Mathf.Lerp(1f, SettlePeak, Mathf.Sin(k * Mathf.PI));
            board.anchoredPosition = new Vector2(Mathf.Sin(k * Mathf.PI * ShakeSwings) * ShakeDistance, 0f);
        });

        ShowStatus(SolvedLine);
        yield return UITween.Run(SolvedLine.Length / TypeSpeed, t => t,
            k => statusText.maxVisibleCharacters = Mathf.RoundToInt(k * SolvedLine.Length));
        solving = null;
    }

    /// <summary>Cuts the solve sequence short, leaving the board as the sequence ends.</summary>
    void StopSolve()
    {
        if (solving == null) return;
        StopCoroutine(solving);
        solving = null;
        board.anchoredPosition = Vector2.zero;
        ShowStatus(SolvedLine);
    }

    void Card(Evidence evidence, Vector2 pin, float tilt, float scale, bool placeable, bool placed, bool isNew)
    {
        // The card turns and grows about its pin, so the pin and its string stay put on hover.
        var holder = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(cards, false);
        UIBuild.Place(holder, pin, CardSize);
        holder.pivot = new Vector2(0.5f, 1f - PinDrop / CardSize.y);
        if (placed) holder.gameObject.AddComponent<CanvasGroup>().alpha = PlacedAlpha;

        var face = UIBuild.Panel("Face", holder, Color.white);   // catches the pointer on every card, for the detail bar
        UIBuild.Stretch(face);
        Grain(face.GetComponent<Image>());
        var shadow = UIBuild.Shadow(face, CardShadow, UIBuild.WithAlpha(UIBuild.Frame, ShadowAlpha));
        if (placeable) AddButton(face, () => CardClicked(evidence.key));
        holder.gameObject.AddComponent<CardHover>().Init(this, evidence, shadow, tilt, scale);

        bool statement = Testimony.IsStatement(evidence.key);
        var well = UIBuild.Panel("Well", face, UIBuild.Soot, raycast: false);
        UIBuild.Place(well, new Vector2(0f, WellY), WellSize);
        if (evidence.picture != null)
        {
            var photo = UIBuild.Panel("Photo", well, Color.white, raycast: false);
            UIBuild.Stretch(photo);
            photo.offsetMin = Vector2.one * PictureInset;
            photo.offsetMax = -photo.offsetMin;
            var image = photo.GetComponent<Image>();
            image.sprite = evidence.picture;
            image.preserveAspect = true;
            if (statement) UIBuild.Desaturate(image);   // people are grey; clue art keeps its colour
        }

        if (statement)
        {
            var strip = UIBuild.Panel("Statement", face, UIBuild.Ink, raycast: false);
            UIBuild.Place(strip, new Vector2(0f, WellY - (WellSize.y - StripHeight) / 2f), new Vector2(CardSize.x, StripHeight));
            UIBuild.Stretch(UIBuild.Text("Label", strip, "STATEMENT", UIBuild.Fonts.Label, 14f, UIBuild.Paper, 6f).rectTransform);

            var quote = UIBuild.Text("Quote", face, Quoted(evidence.detail), 14f, UIBuild.Ink, FontStyles.Italic);
            UIBuild.Place(quote.rectTransform, new Vector2(0f, CaptionY), CaptionSize);
            quote.alignment = TextAlignmentOptions.Top;
            quote.overflowMode = TextOverflowModes.Ellipsis;   // three lines fit; the rest is cut with an ellipsis
        }
        else
        {
            var caption = UIBuild.Text("Caption", face, evidence.title, UIBuild.Fonts.Label, 18f, UIBuild.Ink, 0f, FontStyles.UpperCase);
            UIBuild.Place(caption.rectTransform, new Vector2(0f, CaptionY), CaptionSize);
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 13f;
            caption.fontSizeMax = 18f;
        }

        if (evidence.open != null)
        {
            var play = UIBuild.Panel("Play", face, UIBuild.Ink);
            var corner = new Vector2(WellSize.x - PlaySize.x, -(WellSize.y - PlaySize.y)) / 2f + new Vector2(-PictureInset, PictureInset);
            UIBuild.Place(play, new Vector2(0f, WellY) + corner, PlaySize);   // the well's bottom-right corner
            AddButton(play, evidence.open);
            UIBuild.Stretch(UIBuild.Text("Text", play, "PLAY", UIBuild.Fonts.Label, 16f, UIBuild.Paper, 4f).rectTransform);
        }

        if (isNew)
        {
            var chip = UIBuild.Panel("New", face, UIBuild.Oxblood, raycast: false);
            UIBuild.Place(chip, NewChipPosition, NewChipSize);
            chip.localRotation = Quaternion.Euler(0f, 0f, NewChipTilt);
            UIBuild.Stretch(UIBuild.Text("Text", chip, "NEW", UIBuild.Fonts.Label, 15f, UIBuild.Paper, 4f).rectTransform);
        }
    }

    /// <summary>Shows a hovered card's title and detail in the bar under the cards, or the idle hint for null.</summary>
    void Hovered(Evidence? evidence)
    {
        if (detailFade != null) StopCoroutine(detailFade);
        hoverGroup.alpha = 0f;
        idleText.enabled = evidence == null;
        if (evidence == null) return;

        audioSource.PlayOneShot(hoverSound, HoverVolume);
        var shown = evidence.Value;
        string detail = shown.detail ?? "";
        detailTitle.text = shown.title;
        detailText.text = Testimony.IsStatement(shown.key) ? Quoted(detail) : detail;
        float left = -DetailSize.x / 2f + DetailPadding;
        float titleWidth = Mathf.Min(detailTitle.preferredWidth, DetailTitleMax);
        PlaceLeft(detailTitle.rectTransform, left, 0f, new Vector2(titleWidth, DetailSize.y));
        left += titleWidth + DetailGap;
        PlaceLeft(detailText.rectTransform, left, 0f, new Vector2(DetailSize.x / 2f - DetailPadding - left, DetailSize.y));
        detailFade = StartCoroutine(UITween.Fade(hoverGroup, 1f, DetailFadeSeconds));
    }

    /// <summary>Red string with a thin shadow from a card's pin to a slot. Draw: it runs out from the card.</summary>
    void RedString(Vector2 from, Vector2 to, bool draw)
    {
        var shadow = Line(from + StringShadowOffset, to + StringShadowOffset, StringShadowWidth, UIBuild.Frame);
        var line = Line(from, to, StringWidth, UIBuild.Oxblood);
        if (!draw) return;
        float length = (to - from).magnitude;
        stringDraw = StartCoroutine(UITween.Run(StringSeconds, UITween.EaseOutCubic, k =>
        {
            shadow.sizeDelta = new Vector2(length * k, StringShadowWidth);
            line.sizeDelta = new Vector2(length * k, StringWidth);
        }));
    }

    RectTransform Line(Vector2 from, Vector2 to, float width, Color color)
    {
        Vector2 span = to - from;
        var line = UIBuild.Panel("String", strings, color, raycast: false);
        UIBuild.Place(line, from, new Vector2(span.magnitude, width));
        line.pivot = new Vector2(0f, 0.5f);
        line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);
        return line;
    }

    // A card on the board: on hover it straightens, lifts and casts a deeper shadow, and the board shows its detail.
    sealed class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        const float Seconds = 0.12f;
        const float Grow = 1.06f;

        CaseBoard owner;
        Evidence evidence;
        RectTransform shadow;
        Image shadowImage;
        float tilt;
        float scale;
        bool hovered;
        float progress;

        public void Init(CaseBoard board, Evidence shown, Image cardShadow, float restTilt, float restScale)
        {
            owner = board;
            evidence = shown;
            shadowImage = cardShadow;
            shadow = cardShadow.rectTransform;
            tilt = restTilt;
            scale = restScale;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            owner.Hovered(evidence);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            owner.Hovered(null);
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
            float spread = Mathf.Lerp(CardShadow, HoverShadow, k);
            shadow.offsetMin = -Vector2.one * spread;
            shadow.offsetMax = Vector2.one * spread;
            shadowImage.pixelsPerUnitMultiplier = UITextures.ShadowBorder / spread;
        }
    }
}
