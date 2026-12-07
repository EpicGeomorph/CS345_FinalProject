using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The ending of the game: the verdict as the front page of The Dirt Digger, the paper Leonardo wrote for
// (Design/UI_Spec.md, 4.12). Levelhandler.NextLevel() calls CaseClosedScreen.Show() after Level_3. Builds its own
// UI in code, so nothing needs to be added to the scene. The page spins in out of the dark and lands; which page
// prints depends on the garage the player accused (Accusation):
//   Joe's: Lombardi is convicted and Leonardo's story finally runs. CASE CLOSED slams onto the page's corner,
//          then Play Again / Quit.
//   Sal's: an innocent man is jailed and Lombardi walks. The page goes, CASE CLOSED / THE WRONG MAN slams down
//          and the truth types out above it, with Reopen the Case (back to Level 1.5) / Quit.
public class CaseClosedScreen : MonoBehaviour
{
    const int SortingOrder = 90;            // over every game screen and the pause menu (80), under the scene fade (100)
    const string FirstScene = "Tutorial";
    const string ReopenScene = "Level_1_5";
    const string JoeSprite = "Mechanic_0";
    const string SalSprite = "captainimage_0";

    // Everything but the blackout is laid out for a 1080-tall canvas and shrinks to fit a shorter one (ultrawide).
    const float LayoutHeight = 1080f;

    // The page, in its own coordinates (1120x900, centre at 0,0).
    const float PageY = 50f;
    static readonly Vector2 PageSize = new Vector2(1120, 900);
    const float PageShadow = 20f;
    const float ShadowAlpha = 0.6f;
    const float VignetteAlpha = 0.18f;
    // Rules on the tilted page alias into dashes below 2 screen pixels; the canvas scales to 0.67 at 1280x720,
    // so a thin rule is 3 units and the heavy one twice that.
    const float ThinRule = 3f;
    const float HeavyRule = 6f;
    const float CreaseAlpha = 0.2f;
    const float TextWidth = 980f;
    const float MastheadY = 368f;
    static readonly Vector2 MastheadSize = new Vector2(TextWidth, 144);   // 1.5x the size: Anton's line is tall
    const float HeavyRuleY = 318f;
    const float FolioY = 300f;
    static readonly Vector2 FolioSize = new Vector2(TextWidth, 30);
    const float LightRuleY = 282f;
    const float HeadlineY = 188f;
    static readonly Vector2 HeadlineSize = new Vector2(TextWidth, 210);   // two lines at most; a third shrinks the type
    const float HeadlineLineSpacing = -30f;  // Anton's own line is too loose for a stacked headline
    const float SubheadY = 60f;
    static readonly Vector2 SubheadSize = new Vector2(TextWidth, 76);
    const float ColumnsTop = 12f;
    const float ColumnsBottom = -420f;
    const float ColumnWidth = 470f;
    const float ColumnX = 255f;              // each column's centre, either side of the 40px gutter
    const float BodyLineSpacing = 8f;
    static readonly Vector2 PhotoWellSize = new Vector2(420, 300);
    const float PhotoWellY = -162f;
    const float PhotoInset = 12f;
    const float CaptionY = -330f;
    static readonly Vector2 CaptionSize = new Vector2(ColumnWidth, 30);
    const float ColumnHeadY = -36f;
    static readonly Vector2 ColumnHeadSize = new Vector2(ColumnWidth, 48);
    const float BylineY = -72f;
    static readonly Vector2 BylineSize = new Vector2(ColumnWidth, 30);
    const float BodyTop = -92f;

    // The stamp: on the page's bottom-right corner for Joe's ending, below the truth on the closing card for Sal's.
    static readonly Vector2 StampSize = new Vector2(560, 150);
    // Under the story, with only the border's 8px over the page's right and bottom edges: any deeper and the
    // wear specks would show as paper dots on the black beyond the page.
    static readonly Vector2 PageStampCentre = new Vector2(278, -340);
    static readonly Vector2 CardStampCentre = new Vector2(0, -120);
    const float StampTilt = -9f;
    const float StampBorder = 8f;
    const float StampAlpha = 0.92f;
    const float StampWearAlpha = 0.35f;
    const float StampFontSize = 96f;

    static readonly Vector2 TruthPosition = new Vector2(0, 80);
    static readonly Vector2 TruthSize = new Vector2(1400, 160);
    const float ButtonsY = -476f;
    static readonly Vector2 ButtonSize = new Vector2(360, 64);
    const float ButtonX = 200f;
    const float ButtonFontSize = 26f;
    const float OutlineWidth = 2f;

    const float BlackoutSeconds = 1.5f;
    const float SpinSeconds = 0.7f;
    const float SpinStartScale = 0.2f;
    const float SpinStartDegrees = 540f;
    const float PageTilt = -1.5f;
    const float StampDelay = 0.4f;           // after the page lands, or leaves
    const float ReadSeconds = 7f;            // time to read the wrong man's front page before the closing card
    const float PageFadeSeconds = 1f;
    const float SlamSeconds = 0.16f;
    const float SlamScale = 1.7f;
    const float SettleSeconds = 0.12f;
    const float SettlePeak = 1.04f;
    const float TruthSpeed = 30f;            // letters per second
    const float ButtonDelay = 0.6f;
    const float ButtonFadeSeconds = 0.4f;
    const float HoverVolume = 0.25f;
    const float ClickVolume = 0.6f;

    readonly struct FrontPage
    {
        public readonly string headline;
        public readonly string subhead;
        public readonly string column;
        public readonly string byline;
        public readonly string body;
        public readonly string caption;

        public FrontPage(string headline, string subhead, string column, string byline, string body, string caption)
        {
            this.headline = headline;
            this.subhead = subhead;
            this.column = column;
            this.byline = byline;
            this.body = body;
            this.caption = caption;
        }
    }

    static readonly FrontPage Convicted = new FrontPage(
        "LOMBARDI CONVICTED IN JOURNALIST'S MURDER",
        "The mechanic who cut the brakes goes to prison. His confession seals the case against the crime boss.",
        "THE LOMBARDI FILES",
        "by Leonardo Divil",
        "Printed as he left it. For two years this reporter followed the Lombardi family's money from the docks " +
        "to City Hall. These are the files he died for.",
        "The mechanic, taken into custody.");

    static readonly FrontPage WrongMan = new FrontPage(
        "MECHANIC JAILED FOR JOURNALIST'S DEATH",
        "Crime boss walks free. \"The files prove a grudge, not a murder,\" judge rules.",
        "GARAGE OWNER SENTENCED",
        "by our staff reporter",
        "Sal, owner of Sal's Garage on Main Street, swore to the end that he turned the job down. Without a " +
        "confession, the case against Lombardi fell apart in an afternoon.",
        "Sal, at sentencing.");

    const string Truth = "Across town, Joe pays for his mother's medicine.\nIn cash.";

    // Joe's and Sal's sprites, kept from the scene they stand in (Level 2): the ending plays in Level 3, where neither is.
    static Sprite joe;
    static Sprite sal;
    static CaseClosedScreen showing;

    CanvasGroup blackout;
    RectTransform fit;     // holds the page, the truth, the closing card's stamp and the buttons
    RectTransform sheet;
    CanvasGroup page;
    TextMeshProUGUI truth;
    CanvasGroup stamp;
    CanvasGroup buttons;
    UIBuild.MenuRow[] rows;
    AudioSource sfx;
    AudioClip clickSound;
    AudioClip hoverSound;

    public static bool IsShowing => showing != null;

    public static void Show()
    {
        if (IsShowing) return;
        showing = new GameObject("CaseClosedScreen").AddComponent<CaseClosedScreen>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || (joe != null && sal != null)) return;
        foreach (var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (renderer.sprite == null) continue;
            if (renderer.sprite.name == JoeSprite) joe = renderer.sprite;
            else if (renderer.sprite.name == SalSprite) sal = renderer.sprite;
        }
    }

    void Start()
    {
        PlayerControl.Freeze(true); // no walking around behind the ending

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        clickSound = Resources.Load<AudioClip>("Audio/UIClick");
        hoverSound = Resources.Load<AudioClip>("Audio/UIHover");

        BuildUI();
        StartCoroutine(Play());
    }

    void BuildUI()
    {
        UIBuild.OverlayCanvas(gameObject, SortingOrder, clickable: true);

        var black = UIBuild.Panel("Blackout", transform, UIBuild.Smoke);
        UIBuild.Stretch(black);
        blackout = black.gameObject.AddComponent<CanvasGroup>();
        blackout.alpha = 0f;

        fit = new GameObject("Fit", typeof(RectTransform)).GetComponent<RectTransform>();
        fit.SetParent(transform, false);
        UIBuild.Stretch(fit);

        BuildFrontPage(Accusation.WrongMan ? WrongMan : Convicted, Accusation.WrongMan ? sal : joe);

        truth = UIBuild.Text("Truth", fit, Truth, 44, UIBuild.Paper, FontStyles.Italic);
        UIBuild.Place(truth.rectTransform, TruthPosition, TruthSize);
        truth.maxVisibleCharacters = 0;   // typed out after the stamp

        // On the page the stamp's specks are paper; on the closing card they are the black around it.
        stamp = Accusation.WrongMan
            ? Stamp(fit, CardStampCentre, "CASE CLOSED\n<size=55%>THE WRONG MAN</size>", UIBuild.Smoke)
            : Stamp(sheet, PageStampCentre, "CASE CLOSED", UIBuild.Paper);

        var row = new GameObject("Buttons", typeof(RectTransform)).GetComponent<RectTransform>();
        row.SetParent(fit, false);
        UIBuild.Place(row, new Vector2(0, ButtonsY), new Vector2(ButtonX * 2 + ButtonSize.x, ButtonSize.y));
        buttons = row.gameObject.AddComponent<CanvasGroup>();
        buttons.alpha = 0f;
        buttons.interactable = false;
        buttons.blocksRaycasts = false;
        rows = new[]
        {
            Accusation.WrongMan
                ? Button(row, "Reopen the Case", -ButtonX, 0, () => SceneFader.LoadScene(ReopenScene))
                : Button(row, "Play Again", -ButtonX, 0, () => SceneFader.LoadScene(FirstScene)),
            Button(row, "Quit", ButtonX, 1, Quit),
        };
    }

    /// <summary>
    /// A newspaper front page on a sheet that spins as one: the masthead, the folio between its rules, the headline
    /// and subhead, then two ruled columns, the photo on the left and the story on the right.
    /// </summary>
    void BuildFrontPage(FrontPage news, Sprite photo)
    {
        sheet = new GameObject("Sheet", typeof(RectTransform)).GetComponent<RectTransform>();
        sheet.SetParent(fit, false);
        UIBuild.Place(sheet, new Vector2(0, PageY), PageSize);
        page = sheet.gameObject.AddComponent<CanvasGroup>();
        page.alpha = 0f;

        var paper = UIBuild.Panel("Page", sheet, Color.white, raycast: false);   // the grain is the whole fill
        UIBuild.Stretch(paper);
        var grain = paper.GetComponent<Image>();
        grain.sprite = UITextures.PaperGrain;
        grain.type = Image.Type.Tiled;
        grain.pixelsPerUnitMultiplier = 2f;
        UIBuild.Shadow(paper, PageShadow, UIBuild.WithAlpha(UIBuild.Frame, ShadowAlpha));
        var vignette = UIBuild.Panel("Vignette", paper, UIBuild.WithAlpha(UIBuild.Smoke, VignetteAlpha), raycast: false);
        UIBuild.Stretch(vignette);
        vignette.GetComponent<Image>().sprite = UITextures.Vignette;
        Rule(paper, Vector2.zero, new Vector2(ThinRule, PageSize.y), UIBuild.WithAlpha(UIBuild.FadedInk, CreaseAlpha));

        PageText(paper, "THE DIRT DIGGER", UIBuild.Fonts.Display, 96, UIBuild.Ink, new Vector2(0, MastheadY), MastheadSize)
            .characterSpacing = 6;
        Rule(paper, new Vector2(0, HeavyRuleY), new Vector2(TextWidth, HeavyRule), UIBuild.Ink);
        PageText(paper, "MAIN STREET EDITION          NOVEMBER 30          FIVE CENTS", UIBuild.Fonts.Label, 18, UIBuild.Ink,
            new Vector2(0, FolioY), FolioSize).characterSpacing = 4;
        Rule(paper, new Vector2(0, LightRuleY), new Vector2(TextWidth, ThinRule), UIBuild.Ink);
        var headline = PageText(paper, news.headline, UIBuild.Fonts.Display, 76, UIBuild.Ink, new Vector2(0, HeadlineY), HeadlineSize);
        headline.lineSpacing = HeadlineLineSpacing;
        headline.enableAutoSizing = true;
        headline.fontSizeMax = 76;
        PageText(paper, news.subhead, UIBuild.Fonts.Reading, 30, UIBuild.FadedInk, new Vector2(0, SubheadY), SubheadSize)
            .fontStyle = FontStyles.Italic;

        Rule(paper, new Vector2(0, ColumnsTop), new Vector2(TextWidth, ThinRule), UIBuild.Ink);
        Rule(paper, new Vector2(0, (ColumnsTop + ColumnsBottom) / 2f), new Vector2(ThinRule, ColumnsTop - ColumnsBottom), UIBuild.Ink);

        var well = UIBuild.Panel("PhotoWell", paper, UIBuild.Soot, raycast: false);
        UIBuild.Place(well, new Vector2(-ColumnX, PhotoWellY), PhotoWellSize);
        if (photo != null)
        {
            var picture = UIBuild.Panel("Photo", well, Color.white, raycast: false);
            UIBuild.Stretch(picture);
            picture.offsetMin = Vector2.one * PhotoInset;
            picture.offsetMax = -Vector2.one * PhotoInset;
            var image = picture.GetComponent<Image>();
            image.sprite = photo;
            image.preserveAspect = true;
            UIBuild.Desaturate(image);   // people are grey
        }
        PageText(paper, news.caption, UIBuild.Fonts.Reading, 18, UIBuild.FadedInk, new Vector2(-ColumnX, CaptionY), CaptionSize)
            .fontStyle = FontStyles.Italic;

        PageText(paper, news.column, UIBuild.Fonts.Label, 30, UIBuild.Ink, new Vector2(ColumnX, ColumnHeadY), ColumnHeadSize)
            .characterSpacing = 4;
        PageText(paper, news.byline, UIBuild.Fonts.Reading, 22, UIBuild.FadedInk, new Vector2(ColumnX, BylineY), BylineSize)
            .fontStyle = FontStyles.Italic;
        float bodyHeight = BodyTop - ColumnsBottom;
        var body = PageText(paper, news.body, UIBuild.Fonts.Reading, 24, UIBuild.Ink,
            new Vector2(ColumnX, BodyTop - bodyHeight / 2f), new Vector2(ColumnWidth, bodyHeight));
        body.alignment = TextAlignmentOptions.TopJustified;
        body.lineSpacing = BodyLineSpacing;
    }

    static TextMeshProUGUI PageText(Transform paper, string value, TMP_FontAsset font, float size, Color color, Vector2 position, Vector2 box)
    {
        var text = UIBuild.Text("Text", paper, value, font, size, color);
        UIBuild.Place(text.rectTransform, position, box);
        return text;
    }

    static void Rule(Transform paper, Vector2 position, Vector2 size, Color color)
    {
        UIBuild.Place(UIBuild.Panel("Rule", paper, color, raycast: false), position, size);
    }

    /// <summary>
    /// A worn rubber stamp, built like the case board's CONFIRMED: an oxblood border and Anton lettering under
    /// specks in the colour of what it is stamped on, so the ink looks patchy. Hidden until it slams.
    /// </summary>
    static CanvasGroup Stamp(Transform parent, Vector2 centre, string words, Color surface)
    {
        var rect = new GameObject("Stamp", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        UIBuild.Place(rect, centre, StampSize);
        rect.localRotation = Quaternion.Euler(0f, 0f, StampTilt);
        UIBuild.Border(rect, UIBuild.Oxblood, StampBorder);
        var text = UIBuild.Text("Text", rect, words, UIBuild.Fonts.Display, StampFontSize, UIBuild.Oxblood, 6f);
        UIBuild.Stretch(text.rectTransform);
        text.margin = new Vector4(24, 12, 24, 12);
        text.textWrappingMode = TextWrappingModes.NoWrap;   // each line shrinks to fit inside the border
        text.enableAutoSizing = true;
        text.fontSizeMax = StampFontSize;
        var wear = UIBuild.Panel("Wear", rect, UIBuild.WithAlpha(surface, StampWearAlpha), raycast: false);
        UIBuild.Stretch(wear);
        var speckle = wear.GetComponent<Image>();
        speckle.sprite = UITextures.Speckle;
        speckle.type = Image.Type.Tiled;
        var group = rect.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        return group;
    }

    IEnumerator Play()
    {
        yield return UITween.Fade(blackout, 1f, BlackoutSeconds);

        fit.localScale = Vector3.one * Mathf.Min(1f, ((RectTransform)transform).rect.height / LayoutHeight);   // the canvas has its size by now
        page.alpha = 1f;
        yield return UITween.Run(SpinSeconds, UITween.EaseOutCubic, k =>
        {
            sheet.localScale = Vector3.one * Mathf.Lerp(SpinStartScale, 1f, k);
            sheet.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(SpinStartDegrees, PageTilt, k));   // all the way round, not the short way
        });

        if (Accusation.WrongMan)
        {
            yield return UITween.Wait(ReadSeconds);
            yield return UITween.Fade(page, 0f, PageFadeSeconds);
        }
        yield return UITween.Wait(StampDelay);
        yield return Slam();

        if (Accusation.WrongMan)
        {
            yield return UITween.Run(Truth.Length / TruthSpeed, t => t,
                k => truth.maxVisibleCharacters = Mathf.RoundToInt(k * Truth.Length));
        }

        yield return UITween.Wait(ButtonDelay);
        yield return UITween.Fade(buttons, 1f, ButtonFadeSeconds);
        buttons.interactable = true;
        buttons.blocksRaycasts = true;
    }

    /// <summary>The stamp comes down big and faint, hits at full size and settles.</summary>
    IEnumerator Slam()
    {
        var rect = stamp.transform;
        yield return UITween.Run(SlamSeconds, UITween.EaseInQuad, k =>
        {
            rect.localScale = Vector3.one * Mathf.Lerp(SlamScale, 1f, k);
            stamp.alpha = k * StampAlpha;
        });
        yield return UITween.Run(SettleSeconds, t => t,
            k => rect.localScale = Vector3.one * Mathf.Lerp(1f, SettlePeak, Mathf.Sin(k * Mathf.PI)));
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>A menu row with a paper outline, so it reads as a button on the black before it is pointed at.</summary>
    UIBuild.MenuRow Button(Transform parent, string label, float x, int index, Action onClick)
    {
        var row = UIBuild.Row(label, parent, ButtonSize, ButtonFontSize, () => Select(index), () =>
        {
            sfx.PlayOneShot(clickSound, ClickVolume);
            onClick();
        }, centred: true);
        var rect = (RectTransform)row.transform;
        UIBuild.Place(rect, new Vector2(x, 0f), ButtonSize);
        UIBuild.Border(rect, UIBuild.Paper, OutlineWidth);
        return row;
    }

    void Select(int index)
    {
        if (rows[index].Selected) return;
        sfx.PlayOneShot(hoverSound, HoverVolume);
        for (int i = 0; i < rows.Length; i++) rows[i].Selected = i == index;
    }
}
