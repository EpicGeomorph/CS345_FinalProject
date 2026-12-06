using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The ending of the game: the verdict as the front page of The Dirt Digger, the paper Leonardo wrote for.
// Levelhandler.NextLevel() calls CaseClosedScreen.Show() after Level_3. Builds its own UI in code, so nothing
// needs to be added to the scene. Which page prints depends on the garage the player accused (Accusation):
//   Joe's: Lombardi is convicted and Leonardo's story finally runs. CASE CLOSED, then Play Again / Quit.
//   Sal's: an innocent man is jailed and Lombardi walks. A closing card shows the truth, then the stamp
//          says THE WRONG MAN, with Reopen the Case (back to Level 1.5) / Quit.
public class CaseClosedScreen : MonoBehaviour
{
    const string FirstScene = "Tutorial";
    const string ReopenScene = "Level_1_5";
    const float ReadSeconds = 7f;   // time to read the wrong man's front page before the closing card

    readonly struct FrontPage
    {
        public readonly string headline;
        public readonly string subhead;
        public readonly string column;
        public readonly string byline;
        public readonly string body;

        public FrontPage(string headline, string subhead, string column, string byline, string body)
        {
            this.headline = headline;
            this.subhead = subhead;
            this.column = column;
            this.byline = byline;
            this.body = body;
        }
    }

    static readonly FrontPage Convicted = new FrontPage(
        "LOMBARDI CONVICTED IN JOURNALIST'S MURDER",
        "The mechanic who cut the brakes goes to prison. His confession seals the case against the crime boss.",
        "THE LOMBARDI FILES",
        "by Leonardo Divil",
        "Printed as he left it. For two years this reporter followed the Lombardi family's money from the docks " +
        "to City Hall. These are the files he died for.");

    static readonly FrontPage WrongMan = new FrontPage(
        "MECHANIC JAILED FOR JOURNALIST'S DEATH",
        "Crime boss walks free. \"The files prove a grudge, not a murder,\" judge rules.",
        "GARAGE OWNER SENTENCED",
        "by our staff reporter",
        "Sal, owner of Sal's Garage on Main Street, swore to the end that he turned the job down. Without a " +
        "confession, the case against Lombardi fell apart in an afternoon.");

    const string Truth = "Across town, Joe pays for his mother's medicine.\nIn cash.";

    static readonly Color StampRed = new Color(0.72f, 0.12f, 0.10f);
    static readonly Color Ink = new Color(0.12f, 0.1f, 0.08f);

    CanvasGroup blackout;
    CanvasGroup page;
    CanvasGroup truth;
    RectTransform stamp;
    CanvasGroup stampGroup;
    CanvasGroup buttons;

    static CaseClosedScreen showing;

    public static bool IsShowing => showing != null;

    public static void Show()
    {
        if (IsShowing) return;
        showing = new GameObject("CaseClosedScreen").AddComponent<CaseClosedScreen>();
    }

    void Start()
    {
        PlayerControl.Freeze(true); // no walking around behind the ending

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        BuildUI();
        StartCoroutine(Play());
    }

    void BuildUI()
    {
        UIBuild.OverlayCanvas(gameObject, 1000, clickable: true); // above the dialogue and inventory

        var black = UIBuild.Panel("Blackout", transform, Color.black);
        UIBuild.Stretch(black);
        blackout = black.gameObject.AddComponent<CanvasGroup>();
        blackout.alpha = 0f;

        page = BuildFrontPage(Accusation.WrongMan ? WrongMan : Convicted);

        var truthText = UIBuild.Text("Truth", transform, Truth, 44, UIBuild.Paper, FontStyles.Italic);
        UIBuild.Place(truthText.rectTransform, new Vector2(0, 80), new Vector2(1400, 160));
        truth = truthText.gameObject.AddComponent<CanvasGroup>();
        truth.alpha = 0f;

        // In the front page's bottom corner; on the wrong path, under the closing card once the page has gone.
        stamp = new GameObject("Stamp", typeof(RectTransform)).GetComponent<RectTransform>();
        stamp.SetParent(transform, false);
        UIBuild.Place(stamp, Accusation.WrongMan ? new Vector2(0, -120) : new Vector2(320, -280), new Vector2(640, 180));
        stamp.localRotation = Quaternion.Euler(0, 0, 8f);
        stampGroup = stamp.gameObject.AddComponent<CanvasGroup>();
        stampGroup.alpha = 0f;
        UIBuild.Border(stamp, StampRed, 8f);
        var stampText = UIBuild.Text("StampText", stamp,
            Accusation.WrongMan ? "CASE CLOSED\n<size=55%>THE WRONG MAN</size>" : "CASE CLOSED", 110, StampRed, FontStyles.Bold);
        UIBuild.Stretch(stampText.rectTransform);
        stampText.characterSpacing = 6;
        stampText.margin = new Vector4(24, 12, 24, 12);
        stampText.textWrappingMode = TextWrappingModes.NoWrap;   // each line shrinks to fit inside the border
        stampText.enableAutoSizing = true;
        stampText.fontSizeMax = 110;

        var row = new GameObject("Buttons", typeof(RectTransform)).GetComponent<RectTransform>();
        row.SetParent(transform, false);
        UIBuild.Place(row, new Vector2(0, -460), new Vector2(1000, 90));
        buttons = row.gameObject.AddComponent<CanvasGroup>();
        buttons.alpha = 0f;
        buttons.interactable = false;
        buttons.blocksRaycasts = false;
        if (Accusation.WrongMan) Button(row, "Reopen the Case", new Vector2(-240, 0), () => SceneFader.LoadScene(ReopenScene));
        else Button(row, "Play Again", new Vector2(-240, 0), () => SceneFader.LoadScene(FirstScene));
        Button(row, "Quit", new Vector2(240, 0), Quit);
    }

    /// <summary>A newspaper front page: the masthead, the headline and one column.</summary>
    CanvasGroup BuildFrontPage(FrontPage news)
    {
        var paper = UIBuild.Panel("FrontPage", transform, UIBuild.Paper, raycast: false);
        UIBuild.Place(paper, new Vector2(0, 40), new Vector2(1100, 820));

        PageText(paper, "THE DIRT DIGGER", 84, FontStyles.Bold, 360, 100).characterSpacing = 8;
        Rule(paper, 298);
        PageText(paper, "MAIN STREET EDITION          NOVEMBER 30          FIVE CENTS", 20, FontStyles.Bold, 272, 30);
        Rule(paper, 248);
        PageText(paper, news.headline, 62, FontStyles.Bold, 160, 160);
        PageText(paper, news.subhead, 30, FontStyles.Italic, 40, 80);
        Rule(paper, -10);
        PageText(paper, news.column, 36, FontStyles.Bold, -60, 50);
        PageText(paper, news.byline, 22, FontStyles.Italic, -102, 30);
        PageText(paper, news.body, 26, FontStyles.Normal, -165, 90);

        var group = paper.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        return group;
    }

    static TextMeshProUGUI PageText(Transform paper, string value, float size, FontStyles style, float y, float height)
    {
        var text = UIBuild.Text("Text", paper, value, size, Ink, style);
        UIBuild.Place(text.rectTransform, new Vector2(0, y), new Vector2(980, height));
        return text;
    }

    static void Rule(Transform paper, float y)
    {
        UIBuild.Place(UIBuild.Panel("Rule", paper, Ink, raycast: false), new Vector2(0, y), new Vector2(1000, 3));
    }

    IEnumerator Play()
    {
        yield return UITween.Fade(blackout, 1f, 1.5f);
        yield return UITween.Fade(page, 1f, 1.2f);
        if (Accusation.WrongMan)
        {
            yield return UITween.Wait(ReadSeconds);
            yield return UITween.Fade(page, 0f, 1f);
            yield return UITween.Fade(truth, 1f, 1.5f);
        }
        yield return UITween.Wait(0.8f);

        // Stamp slams down: starts big, snaps to size.
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.25f;
            float k = Mathf.Clamp01(t);
            stampGroup.alpha = k;
            stamp.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, k * k);
            yield return null;
        }
        stamp.localScale = Vector3.one;

        yield return UITween.Wait(1f);
        yield return UITween.Fade(buttons, 1f, 0.6f);
        buttons.interactable = true;
        buttons.blocksRaycasts = true;
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static void Button(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        var rect = UIBuild.Panel(label, parent, new Color(1f, 1f, 1f, 0.06f));
        UIBuild.Place(rect, position, new Vector2(420, 80));
        UIBuild.Border(rect, UIBuild.Paper, 2f);
        var button = rect.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 1f, 1f, 3f); // brightens the faint fill on hover
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        button.colors = colors;
        button.onClick.AddListener(onClick);
        var text = UIBuild.Text("Label", rect, label.ToUpper(), 32, UIBuild.Paper, FontStyles.Bold);
        text.characterSpacing = 6;
        UIBuild.Stretch(text.rectTransform);
    }
}
