using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The case board: press Tab to see every piece of evidence found so far, pinned to a corkboard
// as photos and joined with red string. Evidence is pinned when its item lands in the inventory
// (InspectableItem calls Pin), and stays pinned across levels until a new game starts.
public class CaseBoard : MonoBehaviour
{
    const string FirstScene = "Tutorial";
    const KeyCode ToggleKey = KeyCode.Tab;
    const float FadeSeconds = 0.15f;
    const float ToastSeconds = 2.5f;

    const int Columns = 4;
    static readonly Vector2 CardSize = new Vector2(250, 290);
    static readonly Vector2 CardSpacing = new Vector2(370, 350);
    static readonly float[] CardTilt = { -4f, 3f, -2f, 5f, -3f, 2f, 4f, -5f };
    static readonly Color Cork = new Color(0.45f, 0.32f, 0.2f);
    static readonly Color Frame = new Color(0.2f, 0.13f, 0.08f);
    static readonly Color StringRed = new Color(0.72f, 0.1f, 0.1f);
    static readonly Color Ink = new Color(0.12f, 0.1f, 0.08f);

    readonly struct Evidence
    {
        public readonly string key;
        public readonly string title;
        public readonly Sprite picture;

        public Evidence(string key, string title, Sprite picture)
        {
            this.key = key;
            this.title = title;
            this.picture = picture;
        }
    }

    static readonly List<Evidence> pinned = new List<Evidence>();
    static CaseBoard instance;

    CanvasGroup board;
    RectTransform cards;
    TextMeshProUGUI emptyText;
    CanvasGroup toast;
    TextMeshProUGUI toastText;
    Coroutine toastRoutine;
    Coroutine fadeRoutine;
    bool open;

    public static bool IsOpen => instance != null && instance.open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        pinned.Clear(); // a fresh play session starts with an empty board
        var go = new GameObject("CaseBoard");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CaseBoard>();
    }

    /// <summary>Pins an inventory item to the board (once) and shows a short "pinned" note.</summary>
    public static void Pin(InspectableItem item)
    {
        if (instance == null) return;
        foreach (var evidence in pinned)
        {
            if (evidence.key == item.ItemKey) return;
        }
        // The close-up picture if the item has one, otherwise its inventory icon.
        var button = item.GetComponentInChildren<Button>();
        Sprite picture = item.inspectSprite != null ? item.inspectSprite : button != null ? button.image.sprite : null;
        pinned.Add(new Evidence(item.ItemKey, item.title, picture));
        instance.ShowToast(item.title);
    }

    void Awake()
    {
        UIBuild.OverlayCanvas(gameObject, 45, clickable: true); // over the "E" prompt (40), under Inspect (50)
        BuildBoard();
        BuildToast();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == FirstScene) pinned.Clear(); // Play Again starts a new case
    }

    void Update()
    {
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
        if (open) LayOutCards();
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

        var cork = UIBuild.Panel("Cork", dim, Cork, raycast: false);
        UIBuild.Place(cork, Vector2.zero, new Vector2(1640, 960));
        UIBuild.Border(cork, Frame, 16f);

        var heading = UIBuild.Text("Heading", cork, "CASE BOARD", 44, UIBuild.Paper, FontStyles.Bold);
        UIBuild.Place(heading.rectTransform, new Vector2(0, 420), new Vector2(1000, 60));
        heading.characterSpacing = 16;

        var hint = UIBuild.Text("Hint", cork, "TAB  close", 22, UIBuild.Paper, FontStyles.Normal);
        UIBuild.Place(hint.rectTransform, new Vector2(0, -440), new Vector2(600, 30));

        emptyText = UIBuild.Text("Empty", cork, "No evidence yet. Search the scene and talk to people.", 30, UIBuild.Paper, FontStyles.Italic);
        UIBuild.Place(emptyText.rectTransform, Vector2.zero, new Vector2(1200, 60));

        cards = new GameObject("Cards", typeof(RectTransform)).GetComponent<RectTransform>();
        cards.SetParent(cork, false);
        UIBuild.Place(cards, new Vector2(0, -20), Vector2.zero);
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

    void ShowToast(string title)
    {
        toastText.text = $"Pinned to case board: <b>{title}</b>   (TAB)";
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine());
    }

    IEnumerator ToastRoutine()
    {
        yield return UITween.Fade(toast, 1f, 0.25f);
        yield return UITween.Wait(ToastSeconds);
        yield return UITween.Fade(toast, 0f, 0.6f);
    }

    /// <summary>Rebuilds the cards (rows of four), then the string from pin to pin, then the pins on top.</summary>
    void LayOutCards()
    {
        foreach (Transform child in cards) Destroy(child.gameObject);
        emptyText.enabled = pinned.Count == 0;

        var pins = new Vector2[pinned.Count];
        int rows = (pinned.Count + Columns - 1) / Columns;
        for (int i = 0; i < pinned.Count; i++)
        {
            int row = i / Columns;
            int inRow = Mathf.Min(Columns, pinned.Count - row * Columns);
            var position = new Vector2(
                (i % Columns - (inRow - 1) / 2f) * CardSpacing.x,
                ((rows - 1) / 2f - row) * CardSpacing.y);
            Card(pinned[i], position, CardTilt[i % CardTilt.Length]);
            pins[i] = position + new Vector2(0, CardSize.y / 2f - 14f);
        }
        for (int i = 1; i < pins.Length; i++) RedString(pins[i - 1], pins[i]);
        foreach (var pin in pins)
        {
            UIBuild.Place(UIBuild.Panel("Pin", cards, StringRed, raycast: false), pin, new Vector2(16, 16));
        }
    }

    void Card(Evidence evidence, Vector2 position, float tilt)
    {
        var card = UIBuild.Panel("Card", cards, UIBuild.Paper, raycast: false);
        UIBuild.Place(card, position, CardSize);
        card.localRotation = Quaternion.Euler(0, 0, tilt);

        var photo = UIBuild.Panel("Photo", card, evidence.picture != null ? Color.white : Ink, raycast: false);
        UIBuild.Place(photo, new Vector2(0, 22), CardSize - new Vector2(30, 90));
        var image = photo.GetComponent<Image>();
        image.sprite = evidence.picture;
        image.preserveAspect = true;

        var caption = UIBuild.Text("Caption", card, evidence.title, 24, Ink, FontStyles.Bold);
        UIBuild.Place(caption.rectTransform, new Vector2(0, -CardSize.y / 2f + 32f), new Vector2(CardSize.x - 20, 50));
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 14;
        caption.fontSizeMax = 24;
    }

    void RedString(Vector2 from, Vector2 to)
    {
        Vector2 span = to - from;
        var line = UIBuild.Panel("String", cards, StringRed, raycast: false);
        UIBuild.Place(line, (from + to) / 2f, new Vector2(span.magnitude, 3f));
        line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);
    }
}
