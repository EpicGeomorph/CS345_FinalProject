using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Restyles the level's objective line (QuestCanvas) at runtime into the "current lead" block of Design/UI_Spec.md (4.2),
// leaving the prefab and the level handlers that write quest_text untouched. When a handler sets a new objective,
// the old one is struck through, a NEW LEAD chip shows and the new one types in. A change waits while the chapter
// title is up or the HUD is faded out for a conversation, so the player is there to see it.
public class QuestHud : MonoBehaviour
{
    const string CanvasName = "QuestCanvas";
    const string Placeholder = "[ Quest Dialogue ]";   // the prefab's text, still there in levels with no objective
    const int SortingOrder = 20;                       // under the inventory (25) and everything that opens over the game

    static readonly Vector2 BlockPosition = new Vector2(40, -32);
    static readonly Vector2 BlockSize = new Vector2(560, 100);
    const float BackingAlpha = 0.8f;
    const float BlockFadeSeconds = 0.2f;
    static readonly Vector2 BarPosition = new Vector2(0, -18);
    static readonly Vector2 BarSize = new Vector2(4, 64);
    static readonly Vector2 LabelPosition = new Vector2(20, -12);
    static readonly Vector2 LabelSize = new Vector2(240, 24);
    static readonly Vector2 ChipSize = new Vector2(112, 24);
    static readonly Vector2 ObjectivePosition = new Vector2(20, -38);
    static readonly Vector2 ObjectiveSize = new Vector2(520, 56);   // room for two lines, even at the smallest size

    const int MaxLines = 2;
    const float StrikeHeight = 3f;
    const float StrikeRise = 0.3f;          // from the baseline towards the ascender: through the middle of the small letters
    const float StrikeSeconds = 0.3f;
    const float OldTextFadeSeconds = 0.2f;
    const float ChipHoldSeconds = 2f;
    const float ChipFadeSeconds = 0.4f;
    const float LettersPerSecond = 60f;
    const int LettersPerTick = 3;
    const float TickVolume = 0.3f;
    const float FlashSeconds = 0.3f;
    const float FlashLowAlpha = 0.3f;

    readonly Image[] strikes = new Image[MaxLines];

    TextMeshProUGUI objective;
    TextMeshProUGUI label;
    CanvasGroup block;
    CanvasGroup chip;
    Image bar;
    CanvasGroup hud;
    AudioSource sfx;

    string shown = string.Empty;    // the objective on screen
    string latest = string.Empty;   // the objective the level handler last set, which may still be waiting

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
        var canvas = GameObject.Find(CanvasName);
        if (canvas == null || canvas.GetComponent<QuestHud>() != null) return;
        canvas.AddComponent<QuestHud>();   // destroyed with the scene, like the canvas
    }

    // A new lead waits until the player is watching: not under the chapter title, nor while a conversation has the HUD faded.
    bool Held => ChapterCard.IsShowing || hud.alpha < 1f;

    IEnumerator Start()
    {
        GetComponent<Canvas>().sortingOrder = SortingOrder;
        UIBuild.ConfigureScaler(GetComponent<CanvasScaler>());   // the prefab's constant pixel size put the line off-screen
        hud = TryGetComponent(out CanvasGroup group) ? group : gameObject.AddComponent<CanvasGroup>();   // DialogueSkin fades it

        objective = GetComponentInChildren<TextMeshProUGUI>();
        BuildBlock((RectTransform)objective.transform.parent);
        StyleObjective();

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        // The handler may already have set the first objective; if not, LateUpdate catches it when it does.
        if (objective.text == Placeholder) objective.text = shown;

        while (true)
        {
            if (latest != shown && !Held) yield return Change(latest);
            else yield return null;
        }
    }

    void BuildBlock(RectTransform rect)
    {
        PlaceTopLeft(rect, BlockPosition, BlockSize);
        var backing = rect.GetComponent<Image>();
        backing.sprite = UITextures.HorizontalFade;
        backing.color = UIBuild.WithAlpha(UIBuild.InkPanel, BackingAlpha);
        backing.raycastTarget = false;
        block = rect.gameObject.AddComponent<CanvasGroup>();
        block.alpha = 0f;   // shown with the level's first lead

        var barRect = UIBuild.Panel("Bar", rect, UIBuild.Brass, raycast: false);
        PlaceTopLeft(barRect, BarPosition, BarSize);
        bar = barRect.GetComponent<Image>();

        label = UIBuild.Text("Label", rect, "CURRENT LEAD", UIBuild.Fonts.Label, 18f, UIBuild.Graphite, 10f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        PlaceTopLeft(label.rectTransform, LabelPosition, LabelSize);

        var chipRect = UIBuild.Panel("NewLead", rect, UIBuild.Brass, raycast: false);
        PlaceTopLeft(chipRect, LabelPosition, ChipSize);
        UIBuild.Stretch(UIBuild.Text("Label", chipRect, "NEW LEAD", UIBuild.Fonts.Label, 16f, UIBuild.Ink, 8f).rectTransform);
        chip = chipRect.gameObject.AddComponent<CanvasGroup>();
        chip.alpha = 0f;
    }

    void StyleObjective()
    {
        objective.font = UIBuild.Fonts.Reading;
        objective.fontStyle = FontStyles.Normal;
        objective.color = UIBuild.Paper;
        objective.enableAutoSizing = true;
        objective.fontSizeMin = 22f;
        objective.fontSizeMax = 28f;
        objective.alignment = TextAlignmentOptions.TopLeft;
        objective.textWrappingMode = TextWrappingModes.Normal;
        objective.overflowMode = TextOverflowModes.Ellipsis;
        objective.raycastTarget = false;
        PlaceTopLeft(objective.rectTransform, ObjectivePosition, ObjectiveSize);

        for (int i = 0; i < MaxLines; i++)
        {
            var strike = UIBuild.Panel("Strike", objective.transform, UIBuild.Brass, raycast: false);
            // Anchored on the objective's pivot (top-left), so a position here is a point in the text's own coordinates.
            strike.anchorMin = strike.anchorMax = new Vector2(0f, 1f);
            strike.pivot = new Vector2(0f, 0.5f);
            strike.gameObject.SetActive(false);
            strikes[i] = strike.GetComponent<Image>();
        }
    }

    // The handlers write quest_text directly. Keep what they wrote as the waiting lead and put the shown one back
    // before the frame is drawn, so the old line stays up to be struck through.
    void LateUpdate()
    {
        if (objective.text == shown) return;
        latest = objective.text;
        objective.text = shown;
    }

    IEnumerator Change(string next)
    {
        if (shown.Length > 0)
        {
            yield return StrikeThrough();
            yield return UITween.Run(OldTextFadeSeconds, UITween.EaseOutCubic, k =>
            {
                objective.alpha = 1f - k;
                foreach (var strike in strikes) strike.color = UIBuild.WithAlpha(UIBuild.Brass, 1f - k);
            });
            foreach (var strike in strikes) strike.gameObject.SetActive(false);
        }
        else
        {
            yield return UITween.Fade(block, 1f, BlockFadeSeconds);
        }

        shown = next;
        objective.text = next;
        objective.alpha = 1f;
        var chipShowing = StartCoroutine(ShowChip());
        StartCoroutine(UITween.Run(FlashSeconds, UITween.EaseInOutCubic,
            k => bar.color = UIBuild.WithAlpha(UIBuild.Brass, Mathf.Lerp(1f, FlashLowAlpha, Mathf.Sin(k * Mathf.PI)))));
        yield return TypeIn();
        yield return chipShowing;
    }

    /// <summary>Draws a brass line through each line of the old objective, left to right.</summary>
    IEnumerator StrikeThrough()
    {
        objective.ForceMeshUpdate();
        var info = objective.textInfo;
        int lines = Mathf.Min(info.lineCount, MaxLines);
        var widths = new float[lines];
        for (int i = 0; i < lines; i++)
        {
            var line = info.lineInfo[i];
            var strike = strikes[i];
            strike.color = UIBuild.Brass;
            strike.rectTransform.anchoredPosition = new Vector2(line.lineExtents.min.x, Mathf.Lerp(line.baseline, line.ascender, StrikeRise));
            strike.rectTransform.sizeDelta = new Vector2(0f, StrikeHeight);
            strike.gameObject.SetActive(true);
            widths[i] = line.lineExtents.max.x - line.lineExtents.min.x;
        }
        yield return UITween.Run(StrikeSeconds, UITween.EaseInOutCubic, k =>
        {
            for (int i = 0; i < lines; i++) strikes[i].rectTransform.sizeDelta = new Vector2(widths[i] * k, StrikeHeight);
        });
    }

    /// <summary>Swaps the label for the NEW LEAD chip, holds it, then fades back. The chip leaves before the label
    /// returns: the two words overlap, and fading them across each other reads as one garbled word.</summary>
    IEnumerator ShowChip()
    {
        chip.alpha = 1f;
        label.alpha = 0f;
        yield return UITween.Wait(ChipHoldSeconds);
        yield return UITween.Fade(chip, 0f, ChipFadeSeconds / 2f);
        yield return UITween.Run(ChipFadeSeconds / 2f, UITween.EaseInOutCubic, k => label.alpha = k);
    }

    IEnumerator TypeIn()
    {
        objective.ForceMeshUpdate();
        int length = objective.textInfo.characterCount;   // the letters shown, not the rich-text tags around them
        float typed = 0f;
        objective.maxVisibleCharacters = 0;
        while (objective.maxVisibleCharacters < length)
        {
            yield return null;
            typed += Time.unscaledDeltaTime * LettersPerSecond;
            int visible = Mathf.Min(length, (int)typed);
            if (visible / LettersPerTick > objective.maxVisibleCharacters / LettersPerTick)
            {
                sfx.PlayOneShot(DialogueTypeSound.Tick, TickVolume * GameSettings.EffectsVolume);
            }
            objective.maxVisibleCharacters = visible;
        }
    }

    static void PlaceTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
