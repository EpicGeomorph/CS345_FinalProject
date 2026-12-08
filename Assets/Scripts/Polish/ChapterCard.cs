using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// A film-style chapter title as each level fades in (Design/UI_Spec.md, 4.8): ink letterbox bars close in,
// a soft band of smoke darkens the middle of the screen, a small "CHAPTER 2" line and a brass rule are drawn, then
// the chapter's name settles into place from wide letter spacing, over the case number. It holds, fades away with
// the bars and removes itself. A soft whoosh carries the bars in and a low impact lands with the name.
public class ChapterCard : MonoBehaviour
{
    /// <summary>Each level's chapter and title, in story order. The case board's heading reads them too.</summary>
    public static (string scene, string chapter, string title)[] Chapters => new[]
    {
        ("Tutorial", "PROLOGUE", "The 99th Precinct"),
        ("Level_1", "CHAPTER 1", "The Crash"),
        ("Level_1_5", "CHAPTER 2", "The Logbooks"),
        ("Level_2", "CHAPTER 3", Accusation.Garage),   // the garage the player named in Chapter 2
        ("Level_3", "CHAPTER 4", "The Factory"),
    };

    const int SortingOrder = 30;            // under the dialogue (35) and the "E" prompt (40)
    const string CaseNumber = "CASE No. 52-1130";

    const float BarHeight = 96f;
    const float ShadeHeight = 420f;
    const float ShadeFeather = 120f;        // each soft edge; the label and dateline sit just inside where the edges start to fade
    const float ShadeAlpha = 0.55f;
    const float BlockY = 40f;
    const float LabelY = 100f;
    const float RuleY = 76f;
    static readonly Vector2 RuleSize = new Vector2(240, 2);
    static readonly Vector2 TitleSize = new Vector2(1600, 130);
    const float DatelineY = -96f;
    const float TitleStartSpacing = 40f;
    const float TitleSpacing = 4f;

    const float StartDelay = 0.7f;          // let the scene fade in first
    const float BarSeconds = 0.45f;
    const float RuleSeconds = 0.3f;
    const float TitleSeconds = 1.2f;
    const float HoldSeconds = 2.2f;
    const float FadeSeconds = 0.9f;

    static ChapterCard showing;

    string chapter;
    string title;

    /// <summary>True from the level loading until its title has faded, so other UI can wait its turn.</summary>
    public static bool IsShowing => showing != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Spawn(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Spawn(scene);
    }

    static void Spawn(Scene scene)
    {
        if (FindFirstObjectByType<ChapterCard>() != null) return;
        foreach (var entry in Chapters)
        {
            if (entry.scene != scene.name) continue;
            showing = new GameObject("ChapterCard").AddComponent<ChapterCard>(); // destroyed with the scene
            showing.chapter = entry.chapter;
            showing.title = entry.title;
            return;
        }
    }

    IEnumerator Start()
    {
        UIBuild.OverlayCanvas(gameObject, SortingOrder, clickable: false);
        var group = gameObject.AddComponent<CanvasGroup>();   // the closing fade takes the text and the bars together

        // The block draws straight over the level, so the title crosses the player and the props behind it and the
        // grey dateline is lost; the band gives the text a steady dark ground. Built first, so it sits under the rest.
        var shade = Shade();
        var topBar = Bar("TopBar", 1f);
        var bottomBar = Bar("BottomBar", 0f);

        var block = new GameObject("Block", typeof(RectTransform)).GetComponent<RectTransform>();
        block.SetParent(transform, false);
        UIBuild.Place(block, new Vector2(0, BlockY), new Vector2(TitleSize.x, 0));

        var label = UIBuild.Text("Chapter", block, chapter, UIBuild.Fonts.Label, 24f, UIBuild.AgedPaper, 20f);
        UIBuild.Place(label.rectTransform, new Vector2(0, LabelY), new Vector2(TitleSize.x, 36));   // 1.5x the size: Oswald's line is tall
        label.alpha = 0f;

        var rule = UIBuild.Panel("Rule", block, UIBuild.Brass, raycast: false);
        UIBuild.Place(rule, new Vector2(0, RuleY), new Vector2(0, RuleSize.y));   // centre pivot, so it draws out from the middle

        // Anton's line is taller than this box. That is fine only because TMP's default overflow draws past the
        // box; Ellipsis or Truncate would draw nothing at all.
        var heading = UIBuild.Text("Title", block, title.ToUpperInvariant(), UIBuild.Fonts.Display, 104f, UIBuild.Paper, TitleStartSpacing);
        UIBuild.Place(heading.rectTransform, Vector2.zero, TitleSize);
        heading.textWrappingMode = TextWrappingModes.NoWrap;   // the wide opening spacing must not break the title onto two lines
        heading.alpha = 0f;

        var dateline = UIBuild.Text("Dateline", block, CaseNumber, 26f, UIBuild.Graphite, FontStyles.Italic);
        UIBuild.Place(dateline.rectTransform, new Vector2(0, DatelineY), new Vector2(TitleSize.x, 40));
        dateline.alpha = 0f;

        while (CctvTape.IsPlaying) yield return null; // Chapter 1 opens on the CCTV tape; the title follows it
        yield return UITween.Wait(StartDelay);
        Sfx.Play(Sfx.Cue.ChapterWhoosh);   // swells through the bars and the rule, peaking as the name comes in
        yield return UITween.Run(BarSeconds, UITween.EaseInOutCubic, k =>
        {
            topBar.sizeDelta = bottomBar.sizeDelta = new Vector2(0, BarHeight * k);
            shade.alpha = k;
        });
        yield return UITween.Run(RuleSeconds, UITween.EaseOutCubic, k =>
        {
            rule.sizeDelta = new Vector2(RuleSize.x * k, RuleSize.y);
            label.alpha = k;
        });
        Sfx.Play(Sfx.Cue.ChapterImpact);
        yield return UITween.Run(TitleSeconds, UITween.EaseOutCubic, k =>
        {
            heading.characterSpacing = Mathf.Lerp(TitleStartSpacing, TitleSpacing, k);
            heading.alpha = k;
            dateline.alpha = k;
        });
        yield return UITween.Wait(HoldSeconds);
        yield return UITween.Fade(group, 0f, FadeSeconds);
        Destroy(gameObject);
    }

    /// <summary>A full-width ink bar on the top (anchorY 1) or bottom (anchorY 0) edge, starting with no height.</summary>
    RectTransform Bar(string name, float anchorY)
    {
        var bar = UIBuild.Panel(name, transform, UIBuild.InkPanel, raycast: false);
        bar.anchorMin = new Vector2(0f, anchorY);
        bar.anchorMax = new Vector2(1f, anchorY);
        bar.pivot = new Vector2(0.5f, anchorY);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = Vector2.zero;
        return bar;
    }

    /// <summary>A full-width Smoke band centred on the block: solid in the middle, feathered to clear at top and bottom.</summary>
    CanvasGroup Shade()
    {
        var band = new GameObject("Shade", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        band.SetParent(transform, false);
        band.anchorMin = new Vector2(0f, 0.5f);
        band.anchorMax = new Vector2(1f, 0.5f);
        band.anchoredPosition = new Vector2(0, BlockY);
        band.sizeDelta = new Vector2(0, ShadeHeight);

        var smoke = UIBuild.WithAlpha(UIBuild.Smoke, ShadeAlpha);
        var core = UIBuild.Panel("Core", band, smoke, raycast: false);
        UIBuild.Stretch(core);
        core.offsetMin = new Vector2(0, ShadeFeather);
        core.offsetMax = new Vector2(0, -ShadeFeather);
        ShadeEdge(band, smoke, top: true);
        ShadeEdge(band, smoke, top: false);

        var group = band.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        return group;
    }

    /// <summary>One feathered edge of the shade band, solid where it meets the core.</summary>
    void ShadeEdge(RectTransform band, Color color, bool top)
    {
        var edge = UIBuild.Panel(top ? "TopEdge" : "BottomEdge", band, color, raycast: false);
        edge.GetComponent<Image>().sprite = UITextures.VerticalFade;
        float anchorY = top ? 1f : 0f;
        edge.anchorMin = new Vector2(0f, anchorY);
        edge.anchorMax = new Vector2(1f, anchorY);
        edge.anchoredPosition = new Vector2(0, top ? -ShadeFeather / 2f : ShadeFeather / 2f);
        edge.sizeDelta = new Vector2(0, ShadeFeather);
        // The fade is solid at its bottom, which already meets the core on the top edge; mirror it for the bottom one.
        if (!top) edge.localScale = new Vector3(1f, -1f, 1f);
    }
}
