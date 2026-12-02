using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The case board: press Tab to see every piece of evidence found so far, pinned to a corkboard as photos.
// Evidence is pinned when its item lands in the inventory (InspectableItem calls Pin), when the CCTV tape
// has played, and when someone talks (Testimony). It stays pinned until a new case starts. A level played a
// second time (Reopen the Case) starts from the board as it was when that level first opened.
// Once every clue the chapter's theory (CaseTheory) needs is pinned, the theory appears across the top, so
// its claims never give the answers away early. Click a card to put it on the next open claim, click a
// claim to take its card back off. Red string runs from each card to the claim it backs up.
public class CaseBoard : MonoBehaviour
{
    static readonly string[] CaseStarts = { "Tutorial", "Level_1" };   // the prologue's case, then the main case
    const KeyCode ToggleKey = KeyCode.Tab;
    const float FadeSeconds = 0.15f;
    const float ToastSeconds = 2.5f;
    const string SolvedLine = "That's it. Time to tell the Supervisor.";

    static readonly Vector2 CorkSize = new Vector2(1600, 840);
    const float ScreenFill = 0.9f;          // the most of the screen's height (and width) the board may cover
    const int Columns = 5;                  // cards per row; more columns open up once two rows are full
    const float CardsWidth = 1500f;         // the widest a row of cards may get
    static readonly Vector2 CardSize = new Vector2(160, 190);
    static readonly Vector2 CardSpacing = new Vector2(240, 205);
    static readonly Vector2 CardsCentre = new Vector2(0, -140);
    static readonly float[] CardTilt = { -4f, 3f, -2f, 5f, -3f, 2f, 4f, -5f };
    static readonly Vector2 TheoryCentre = new Vector2(0, 225);
    static readonly Vector2 TheorySize = new Vector2(1480, 220);
    const float ClaimSpacing = 52f;
    const float SlotX = 450f;
    static readonly Vector2 SlotSize = new Vector2(500, 42);

    static readonly Color Cork = new Color(0.45f, 0.32f, 0.2f);
    static readonly Color Frame = new Color(0.2f, 0.13f, 0.08f);
    static readonly Color StringRed = new Color(0.72f, 0.1f, 0.1f);
    static readonly Color Ink = new Color(0.12f, 0.1f, 0.08f);
    static readonly Color FadedInk = new Color(0.12f, 0.1f, 0.08f, 0.45f);
    static readonly Color SlotColor = new Color(0f, 0f, 0f, 0.06f);

    readonly struct Evidence
    {
        public readonly string key;
        public readonly string title;
        public readonly Sprite picture;
        public readonly UnityAction open;    // the card's PLAY button does this (null: no button)

        public Evidence(string key, string title, Sprite picture, UnityAction open)
        {
            this.key = key;
            this.title = title;
            this.picture = picture;
            this.open = open;
        }
    }

    static readonly List<Evidence> pinned = new List<Evidence>();
    static readonly List<(string scene, List<Evidence> board)> levelStarts = new List<(string, List<Evidence>)>(); // in the order played
    static CaseBoard instance;

    CanvasGroup board;
    RectTransform cork;
    RectTransform theoryCard;
    RectTransform cards;
    RectTransform strings;
    RectTransform pins;
    TextMeshProUGUI emptyText;
    TextMeshProUGUI statusText;
    TextMeshProUGUI footer;
    CanvasGroup toast;
    TextMeshProUGUI toastText;
    Coroutine toastRoutine;
    Coroutine fadeRoutine;
    AudioSource audioSource;
    AudioClip clickSound;
    AudioClip solvedSound;
    bool open;

    public static bool IsOpen => instance != null && instance.open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        pinned.Clear(); // a fresh play session starts with an empty board
        levelStarts.Clear();
        CaseTheory.Reset();
        var go = new GameObject("CaseBoard");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CaseBoard>();
    }

    /// <summary>Pins an inventory item to the board (once) and shows a short "pinned" note.</summary>
    public static void Pin(InspectableItem item)
    {
        // The close-up picture if the item has one, otherwise its inventory icon.
        var button = item.GetComponentInChildren<Button>();
        Sprite picture = item.inspectSprite != null ? item.inspectSprite : button != null ? button.image.sprite : null;
        Pin(item.ItemKey, item.title, picture, null);
    }

    /// <summary>Pins evidence to the board (once) and shows a short "pinned" note. Open, if given, gets a PLAY button on the card.</summary>
    public static void Pin(string key, string title, Sprite picture, UnityAction open)
    {
        if (instance == null || IsPinned(key)) return;
        var theory = CaseTheory.Current;
        bool wasReady = Ready(theory);
        pinned.Add(new Evidence(key, title, picture, open));
        instance.ShowToast(!wasReady && Ready(theory)
            ? "New theory on the case board   (TAB)"
            : $"Pinned to case board: <b>{title}</b>   (TAB)");
    }

    public static bool IsPinned(string key)
    {
        foreach (var evidence in pinned)
        {
            if (evidence.key == key) return true;
        }
        return false;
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

    void Awake()
    {
        UIBuild.OverlayCanvas(gameObject, 45, clickable: true); // over the "E" prompt (40), under Inspect (50)
        audioSource = gameObject.AddComponent<AudioSource>();
        clickSound = Resources.Load<AudioClip>("Audio/UIClick");
        solvedSound = Resources.Load<AudioClip>("Audio/InspectSparkle");
        BuildBoard();
        BuildToast();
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
            levelStarts.Add((scene.name, new List<Evidence>(pinned)));
        }
        CaseTheory.LevelLoaded(scene.name);
        statusText.text = "";
    }

    void Update()
    {
        if (CctvTape.IsPlaying) return; // the tape plays over the board; its Esc skips the tape, not the board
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
        if (open)
        {
            FitToScreen();
            LayOut();
        }
        board.blocksRaycasts = open; // stops clicks reaching the inventory behind the board
        PlayerControl.Freeze(open);
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(UITween.Fade(board, open ? 1f : 0f, FadeSeconds));
    }

    void BuildBoard()
    {
        var dim = UIBuild.Panel("Board", transform, new Color(0f, 0f, 0f, 0.7f));
        UIBuild.Stretch(dim);
        board = dim.gameObject.AddComponent<CanvasGroup>();
        board.alpha = 0f;
        board.blocksRaycasts = false;

        cork = UIBuild.Panel("Cork", dim, Cork, raycast: false);
        UIBuild.Place(cork, Vector2.zero, CorkSize);
        UIBuild.Border(cork, Frame, 14f);

        var heading = UIBuild.Text("Heading", cork, "CASE BOARD", 36, UIBuild.Paper, FontStyles.Bold);
        UIBuild.Place(heading.rectTransform, new Vector2(0, 378), new Vector2(1000, 50));
        heading.characterSpacing = 16;

        statusText = UIBuild.Text("Status", cork, "", 24, UIBuild.Paper, FontStyles.Italic);
        UIBuild.Place(statusText.rectTransform, new Vector2(0, 88), new Vector2(1400, 36));

        footer = UIBuild.Text("Footer", cork, "", 20, UIBuild.Paper, FontStyles.Normal);
        UIBuild.Place(footer.rectTransform, new Vector2(0, -392), new Vector2(1000, 28));

        emptyText = UIBuild.Text("Empty", cork, "No evidence yet. Search the scene and talk to people.", 30, UIBuild.Paper, FontStyles.Italic);
        UIBuild.Place(emptyText.rectTransform, CardsCentre, new Vector2(1200, 60));

        // Drawn in this order: the theory, the cards, the string over them, the pins on top.
        theoryCard = Container("Theory", cork, TheoryCentre);
        cards = Container("Cards", cork, CardsCentre);
        strings = Container("Strings", cork, Vector2.zero);
        pins = Container("Pins", cork, Vector2.zero);
    }

    /// <summary>Shrinks the board if the screen is too short or narrow for it, so it never runs off the edges.</summary>
    void FitToScreen()
    {
        var screen = ((RectTransform)transform).rect.size;
        float scale = Mathf.Min(1f, screen.y * ScreenFill / CorkSize.y, screen.x * ScreenFill / CorkSize.x);
        cork.localScale = new Vector3(scale, scale, 1f);
    }

    static RectTransform Container(string name, Transform parent, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        UIBuild.Place(rect, position, Vector2.zero);
        return rect;
    }

    void BuildToast()
    {
        var panel = UIBuild.Panel("Toast", transform, new Color(0.08f, 0.08f, 0.1f, 0.85f), raycast: false);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0, -40); // above the quest line
        panel.sizeDelta = new Vector2(760, 56);
        UIBuild.Border(panel, UIBuild.Paper, 2f);
        toast = panel.gameObject.AddComponent<CanvasGroup>();
        toast.alpha = 0f;
        toastText = UIBuild.Text("Text", panel, "", 26, UIBuild.Paper, FontStyles.Normal);
        UIBuild.Stretch(toastText.rectTransform);
    }

    void ShowToast(string message)
    {
        toastText.text = message;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine());
    }

    IEnumerator ToastRoutine()
    {
        yield return UITween.Fade(toast, 1f, 0.25f);
        yield return UITween.Wait(ToastSeconds);
        yield return UITween.Fade(toast, 0f, 0.6f);
    }

    void CardClicked(string key)
    {
        string hint = CaseTheory.Place(key);
        statusText.text = hint ?? (CaseTheory.Solved ? SolvedLine : "");
        audioSource.PlayOneShot(CaseTheory.Solved ? solvedSound : clickSound);
        LayOut();
    }

    void ClaimClicked(int claim)
    {
        CaseTheory.Remove(claim);
        statusText.text = "";
        audioSource.PlayOneShot(clickSound);
        LayOut();
    }

    /// <summary>Rebuilds the theory, the cards (rows of five), the string from cards to claims, and the pins.</summary>
    void LayOut()
    {
        foreach (var container in new[] { theoryCard, cards, strings, pins })
        {
            foreach (Transform child in container) Destroy(child.gameObject);
        }
        var theory = CaseTheory.Current;
        bool ready = Ready(theory);
        bool choosing = ready && !theory.solved;
        emptyText.enabled = pinned.Count == 0;
        footer.text = choosing ? "Click a clue to put it on the theory   ·   TAB  close" : "TAB  close";

        // Never more than two rows of cards: past ten, the rows get longer and the cards closer together.
        var cardPins = new Dictionary<string, Vector2>();
        int columns = Mathf.Max(Columns, (pinned.Count + 1) / 2);
        float spacingX = Mathf.Min(CardSpacing.x, (CardsWidth - CardSize.x) / (columns - 1));
        int rows = (pinned.Count + columns - 1) / columns;
        for (int i = 0; i < pinned.Count; i++)
        {
            int row = i / columns;
            int inRow = Mathf.Min(columns, pinned.Count - row * columns);
            var position = new Vector2(
                (i % columns - (inRow - 1) / 2f) * spacingX,
                ((rows - 1) / 2f - row) * CardSpacing.y);
            var evidence = pinned[i];
            bool placeable = choosing && System.Array.IndexOf(theory.placed, evidence.key) < 0;
            Card(evidence, position, CardTilt[i % CardTilt.Length], placeable);
            cardPins[evidence.key] = CardsCentre + position + new Vector2(0, CardSize.y / 2f - 12f);
        }

        if (ready)
        {
            var slotEnds = BuildTheory(theory);
            for (int i = 0; i < theory.placed.Length; i++)
            {
                if (theory.placed[i] != null) RedString(cardPins[theory.placed[i]], slotEnds[i]);
            }
        }
        else if (theory != null)
        {
            var waiting = UIBuild.Text("Waiting", theoryCard, "Keep investigating. A theory comes together once every clue is found.", 26, UIBuild.Paper, FontStyles.Italic);
            UIBuild.Place(waiting.rectTransform, Vector2.zero, new Vector2(1400, 50));
        }
        foreach (var pin in cardPins.Values)
        {
            UIBuild.Place(UIBuild.Panel("Pin", pins, StringRed, raycast: false), pin, new Vector2(14, 14));
        }
    }

    /// <summary>The theory card: its title, one row per claim with a slot for a card. Returns where each slot's string ends.</summary>
    Vector2[] BuildTheory(CaseTheory.Theory theory)
    {
        var card = UIBuild.Panel("Card", theoryCard, UIBuild.Paper, raycast: false);
        UIBuild.Place(card, Vector2.zero, TheorySize);
        var title = UIBuild.Text("Title", card, "THEORY:   " + theory.title, 28, Ink, FontStyles.Bold);
        UIBuild.Place(title.rectTransform, new Vector2(0, TheorySize.y / 2f - 30f), new Vector2(TheorySize.x - 80f, 40));
        title.alignment = TextAlignmentOptions.Left;

        var ends = new Vector2[theory.claims.Length];
        float top = (theory.claims.Length - 1) / 2f * ClaimSpacing - 22f;
        for (int i = 0; i < theory.claims.Length; i++)
        {
            float y = top - i * ClaimSpacing;
            var claim = UIBuild.Text("Claim", card, theory.claims[i].text, 24, Ink, FontStyles.Normal);
            UIBuild.Place(claim.rectTransform, new Vector2(-260f, y), new Vector2(880f, 42f));
            claim.alignment = TextAlignmentOptions.Left;

            string key = theory.placed[i];
            bool removable = key != null && !theory.solved;
            var slot = UIBuild.Panel("Slot", card, SlotColor, raycast: removable);
            UIBuild.Place(slot, new Vector2(SlotX, y), SlotSize);
            UIBuild.Border(slot, Ink, 2f);
            var label = UIBuild.Text("Label", slot, key == null ? "click a clue below" : TitleOf(key), 22,
                key == null ? FadedInk : Ink, key == null ? FontStyles.Italic : FontStyles.Bold);
            UIBuild.Stretch(label.rectTransform);
            if (removable)
            {
                int index = i;
                slot.gameObject.AddComponent<Button>().onClick.AddListener(() => ClaimClicked(index));
            }
            ends[i] = TheoryCentre + new Vector2(SlotX - SlotSize.x / 2f, y);
        }

        if (theory.solved)
        {
            var stamp = UIBuild.Panel("Stamp", card, Color.clear, raycast: false);
            UIBuild.Place(stamp, new Vector2(SlotX - 30f, -10f), new Vector2(360, 84));
            stamp.localRotation = Quaternion.Euler(0, 0, -8f);
            UIBuild.Border(stamp, StringRed, 5f);
            UIBuild.Stretch(UIBuild.Text("Text", stamp, "CONFIRMED", 50, StringRed, FontStyles.Bold).rectTransform);
        }
        return ends;
    }

    static string TitleOf(string key)
    {
        foreach (var evidence in pinned)
        {
            if (evidence.key == key) return evidence.title;
        }
        return key;
    }

    void Card(Evidence evidence, Vector2 position, float tilt, bool placeable)
    {
        var card = UIBuild.Panel("Card", cards, UIBuild.Paper, raycast: placeable);
        UIBuild.Place(card, position, CardSize);
        card.localRotation = Quaternion.Euler(0, 0, tilt);
        if (placeable) card.gameObject.AddComponent<Button>().onClick.AddListener(() => CardClicked(evidence.key));

        var photoSize = CardSize - new Vector2(24, 70);
        var photo = UIBuild.Panel("Photo", card, evidence.picture != null ? Color.white : Ink, raycast: false);
        UIBuild.Place(photo, new Vector2(0, 16), photoSize);
        var image = photo.GetComponent<Image>();
        image.sprite = evidence.picture;
        image.preserveAspect = true;

        if (evidence.open != null)
        {
            var play = UIBuild.Panel("Play", card, Ink);
            UIBuild.Place(play, new Vector2(photoSize.x / 2f - 36f, 16f - photoSize.y / 2f + 16f), new Vector2(64, 24));
            play.gameObject.AddComponent<Button>().onClick.AddListener(evidence.open);
            UIBuild.Stretch(UIBuild.Text("Text", play, "PLAY", 16, UIBuild.Paper, FontStyles.Bold).rectTransform);
        }

        var caption = UIBuild.Text("Caption", card, evidence.title, 20, Ink, FontStyles.Bold);
        UIBuild.Place(caption.rectTransform, new Vector2(0, -CardSize.y / 2f + 24f), new Vector2(CardSize.x - 14, 36));
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 11;
        caption.fontSizeMax = 18;
    }

    void RedString(Vector2 from, Vector2 to)
    {
        Vector2 span = to - from;
        var line = UIBuild.Panel("String", strings, StringRed, raycast: false);
        UIBuild.Place(line, (from + to) / 2f, new Vector2(span.magnitude, 3f));
        line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);
    }
}
