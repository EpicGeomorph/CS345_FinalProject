using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The paper slip that says a clue was pinned to the case board (Design/UI_Spec.md, 4.5), or, when that clue
// completes the chapter's theory, that the theory is ready to test. CaseBoard.Pin calls Show. Slips wait while the
// chapter title or the board itself is up (and leave early when either appears), then play one at a time in the
// order they were pinned. While Inspect is open the slip drops to the bottom of the screen, so it never covers the
// window's title.
public class Toast : MonoBehaviour
{
    const int SortingOrder = 55;   // over Inspect (50), under pause (80)

    static readonly Vector2 TopPosition = new Vector2(0, -148);   // under the objective block and the letterbox
    static readonly Vector2 BottomPosition = new Vector2(0, 40);  // under the Inspect window, whose bottom InspectUI keeps at +120 or higher
    static readonly Vector2 SlipSize = new Vector2(640, 76);
    const float SlipTilt = -1f;
    const float ShadowSpread = 10f;
    const float ShadowAlpha = 0.5f;

    const float PinSize = 22f;
    const float DotSize = 14f;
    const float MarkX = 24f;                    // centre of the pin (or dot) from the slip's left edge
    const float ThumbLeft = 60f;
    const float ThumbSize = 52f;
    const float MountWidth = 2f;
    const float TextLeft = 128f;
    const float TextRight = 112f;               // room kept clear on the right for the keycap
    static readonly Vector2 KeySize = new Vector2(56, 32);
    const float KeyRight = 20f;
    const float LabelY = 18f;
    const float TitleY = -12f;

    const float EnterRise = 40f;
    const float EnterSeconds = 0.26f;
    const float HoldSeconds = 2.5f;
    const float QueuedHoldSeconds = 1.4f;       // shorter when more slips are waiting
    const float ExitRise = 20f;
    const float ExitSeconds = 0.3f;
    const float GapSeconds = 0.3f;
    const float PinPopSeconds = 0.2f;
    const float PinPopPeak = 1.15f;
    const float KeyPulseSeconds = 0.3f;
    const float KeyPulsePeak = 1.12f;
    const int KeyPulses = 2;

    static readonly Queue<(string title, Sprite picture, bool statement, bool newTheory)> waiting =
        new Queue<(string title, Sprite picture, bool statement, bool newTheory)>();

    RectTransform holder;   // follows the top or bottom spot
    RectTransform body;     // moves and fades within it
    CanvasGroup group;
    RectTransform pin;
    RectTransform dot;
    Image thumbnail;
    TextMeshProUGUI label;
    TextMeshProUGUI title;
    RectTransform key;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        waiting.Clear();
        var go = new GameObject("Toast");
        DontDestroyOnLoad(go);   // a pin just before a scene change still gets its slip in the next scene
        go.AddComponent<Toast>();
    }

    /// <summary>Queues a slip for a clue just pinned. Statement: the picture is a person's portrait.
    /// NewTheory: the pin completed the chapter's theory.</summary>
    public static void Show(string title, Sprite picture, bool statement, bool newTheory)
    {
        waiting.Enqueue((title, picture, statement, newTheory));
    }

    static bool Held => ChapterCard.IsShowing || CaseBoard.IsOpen;

    static bool InspectOpen => InspectUI.Instance != null && InspectUI.Instance.IsOpen;

    void Awake()
    {
        UIBuild.OverlayCanvas(gameObject, SortingOrder, clickable: false);
        Build();
    }

    IEnumerator Start()
    {
        while (true)
        {
            if (waiting.Count > 0 && !Held)
            {
                yield return Play(waiting.Dequeue());
                yield return UITween.Wait(GapSeconds);
            }
            else
            {
                yield return null;
            }
        }
    }

    void LateUpdate()
    {
        bool low = InspectOpen;
        holder.anchorMin = holder.anchorMax = holder.pivot = new Vector2(0.5f, low ? 0f : 1f);
        holder.anchoredPosition = low ? BottomPosition : TopPosition;
    }

    void Build()
    {
        holder = new GameObject("Holder", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(transform, false);
        holder.sizeDelta = SlipSize;

        body = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
        body.SetParent(holder, false);
        UIBuild.Stretch(body);
        group = body.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        // PaperGrain already blends AgedPaper into Paper, so the tiled grain is the slip's whole fill.
        var slip = UIBuild.Panel("Slip", body, Color.white, raycast: false);
        UIBuild.Stretch(slip);
        slip.localRotation = Quaternion.Euler(0f, 0f, SlipTilt);
        var paper = slip.GetComponent<Image>();
        paper.sprite = UITextures.PaperGrain;
        paper.type = Image.Type.Tiled;
        paper.pixelsPerUnitMultiplier = 2f;
        UIBuild.Shadow(slip, ShadowSpread, UIBuild.WithAlpha(UIBuild.Frame, ShadowAlpha));

        pin = UIBuild.Panel("Pin", slip, Color.white, raycast: false);
        pin.GetComponent<Image>().sprite = UITextures.Pin;
        PlaceLeft(pin, MarkX - PinSize / 2f, 0f, Vector2.one * PinSize);
        dot = UIBuild.Panel("Dot", slip, UIBuild.Brass, raycast: false);
        dot.GetComponent<Image>().sprite = UITextures.Dot;
        PlaceLeft(dot, MarkX - DotSize / 2f, 0f, Vector2.one * DotSize);

        var well = UIBuild.Panel("Well", slip, UIBuild.Soot, raycast: false);
        PlaceLeft(well, ThumbLeft, 0f, Vector2.one * ThumbSize);
        UIBuild.Border(well, UIBuild.Paper, MountWidth);
        var picture = UIBuild.Panel("Picture", well, Color.white, raycast: false);
        UIBuild.Stretch(picture);
        picture.offsetMin = Vector2.one * MountWidth;
        picture.offsetMax = -picture.offsetMin;
        thumbnail = picture.GetComponent<Image>();
        thumbnail.preserveAspect = true;

        float textWidth = SlipSize.x - TextLeft - TextRight;
        label = UIBuild.Text("Label", slip, "", UIBuild.Fonts.Label, 16f, UIBuild.FadedInk, 8f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        PlaceLeft(label.rectTransform, TextLeft, LabelY, new Vector2(textWidth, 22f));

        title = UIBuild.Typed("Title", slip, "", 28f, UIBuild.Ink, bold: true);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.enableAutoSizing = true;   // the new-theory sentence runs a little wider than the column at 28
        title.fontSizeMin = 24f;
        title.fontSizeMax = 28f;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Ellipsis;
        PlaceLeft(title.rectTransform, TextLeft, TitleY, new Vector2(textWidth, 36f));

        key = UIBuild.KeyChip("TAB", slip, KeySize, 18f, UIBuild.Ink, UIBuild.Paper);
        key.anchorMin = key.anchorMax = key.pivot = new Vector2(1f, 0.5f);
        key.anchoredPosition = new Vector2(-KeyRight, 0f);
    }

    IEnumerator Play((string title, Sprite picture, bool statement, bool newTheory) note)
    {
        label.text = note.newTheory ? "NEW THEORY" : "PINNED TO CASE BOARD";
        title.text = note.newTheory ? "Open the case board to test it" : note.title;
        thumbnail.sprite = note.picture;
        thumbnail.enabled = note.picture != null;   // a clue with no picture leaves the well empty
        // People are grey, clue art keeps its colour; the thumbnail is reused, so each slip sets its own look.
        if (note.statement)
        {
            UIBuild.Desaturate(thumbnail);
        }
        else
        {
            thumbnail.material = null;
            thumbnail.color = Color.white;
        }
        pin.gameObject.SetActive(!note.newTheory);
        dot.gameObject.SetActive(note.newTheory);
        pin.localScale = Vector3.zero;
        key.localScale = Vector3.one;

        Sfx.Play(Sfx.Cue.Toast);
        yield return UITween.Run(EnterSeconds, UITween.EaseOutBack, k =>
        {
            body.anchoredPosition = new Vector2(0f, EnterRise * (1f - k));
            group.alpha = k;
        });

        StartCoroutine(note.newTheory ? PulseKey() : Pop(pin, 0f, PinPopPeak, PinPopSeconds));
        // Opening the board (often because the slip asked for it) cuts the hold short, so the slip never covers it.
        float hold = waiting.Count > 0 ? QueuedHoldSeconds : HoldSeconds;
        for (float t = 0f; t < hold && !Held; t += Time.unscaledDeltaTime) yield return null;

        yield return UITween.Run(ExitSeconds, UITween.EaseInCubic, k =>
        {
            body.anchoredPosition = new Vector2(0f, ExitRise * k);
            group.alpha = 1f - k;
        });
    }

    IEnumerator PulseKey()
    {
        for (int i = 0; i < KeyPulses; i++) yield return Pop(key, 1f, KeyPulsePeak, KeyPulseSeconds);
    }

    /// <summary>Scales from start up to peak over the first half, then settles back to 1.</summary>
    static IEnumerator Pop(Transform target, float start, float peak, float seconds)
    {
        yield return UITween.Run(seconds, t => t, k =>
        {
            float scale = k < 0.5f
                ? Mathf.Lerp(start, peak, UITween.EaseOutCubic(k * 2f))
                : Mathf.Lerp(peak, 1f, UITween.EaseInOutCubic(k * 2f - 1f));
            target.localScale = Vector3.one * scale;
        });
    }

    /// <summary>Places rect by its left edge, x from the slip's left and y from its middle.</summary>
    static void PlaceLeft(RectTransform rect, float x, float y, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = size;
    }
}
