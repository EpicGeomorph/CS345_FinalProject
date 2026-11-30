using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The ending of the game. Levelhandler.NextLevel() calls CaseClosedScreen.Show() after Level_3.
// Builds its own UI in code, so nothing needs to be added to the scene:
// fades to black, stamps "CASE CLOSED", sums up the case, then offers Play Again / Quit.
public class CaseClosedScreen : MonoBehaviour
{
    const string FirstScene = "Tutorial";

    static readonly string[] CaseSummary =
    {
        "Victim: an investigative journalist.",
        "Cause: brake lines cut by a bribed mechanic.",
        "Paid for by: the Lombardi crime family.",
        "The files he died for are now evidence.",
    };

    static readonly Color StampRed = new Color(0.72f, 0.12f, 0.10f);

    CanvasGroup blackout;
    CanvasGroup content;
    RectTransform stamp;
    CanvasGroup stampGroup;
    CanvasGroup buttons;

    public static void Show()
    {
        if (FindFirstObjectByType<CaseClosedScreen>() != null) return;
        new GameObject("CaseClosedScreen").AddComponent<CaseClosedScreen>();
    }

    void Start()
    {
        // Stop the player walking around behind the ending.
        var player = FindFirstObjectByType<PlayerHandler>();
        if (player != null)
        {
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.linearVelocity = Vector2.zero;
            player.enabled = false;
        }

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

        var root = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        UIBuild.Stretch(root);
        content = root.gameObject.AddComponent<CanvasGroup>();
        content.alpha = 0f;

        var title = UIBuild.Text("Title", root, "THE LOMBARDI FILE", 46, UIBuild.Paper, FontStyles.Bold);
        UIBuild.Place(title.rectTransform, new Vector2(0, 300), new Vector2(1400, 80));
        title.characterSpacing = 12;

        var summary = UIBuild.Text("Summary", root, string.Join("\n", CaseSummary), 34, UIBuild.Paper, FontStyles.Normal);
        summary.lineSpacing = 25;
        UIBuild.Place(summary.rectTransform, new Vector2(0, 90), new Vector2(1400, 300));

        stamp = new GameObject("Stamp", typeof(RectTransform)).GetComponent<RectTransform>();
        stamp.SetParent(root, false);
        UIBuild.Place(stamp, new Vector2(0, -150), new Vector2(760, 170));
        stamp.localRotation = Quaternion.Euler(0, 0, 8f);
        stampGroup = stamp.gameObject.AddComponent<CanvasGroup>();
        stampGroup.alpha = 0f;
        UIBuild.Border(stamp, StampRed, 8f);
        var stampText = UIBuild.Text("StampText", stamp, "CASE CLOSED", 110, StampRed, FontStyles.Bold);
        UIBuild.Stretch(stampText.rectTransform);
        stampText.characterSpacing = 6;

        var row = new GameObject("Buttons", typeof(RectTransform)).GetComponent<RectTransform>();
        row.SetParent(root, false);
        UIBuild.Place(row, new Vector2(0, -380), new Vector2(800, 90));
        buttons = row.gameObject.AddComponent<CanvasGroup>();
        buttons.alpha = 0f;
        buttons.interactable = false;
        buttons.blocksRaycasts = false;
        Button(row, "Play Again", new Vector2(-190, 0), () => SceneFader.LoadScene(FirstScene));
        Button(row, "Quit", new Vector2(190, 0), Quit);
    }

    IEnumerator Play()
    {
        yield return UITween.Fade(blackout, 1f, 1.5f);
        yield return UITween.Fade(content, 1f, 1.2f);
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
        UIBuild.Place(rect, position, new Vector2(320, 80));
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
