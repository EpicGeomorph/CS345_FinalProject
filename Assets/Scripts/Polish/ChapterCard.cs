using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// A film-style chapter title as each level fades in: a small "CHAPTER 2" line, then the
// chapter's name typed out under it. It stays for a moment, fades away and removes itself.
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

    const float StartDelay = 0.7f;      // let the scene fade in first
    const float SecondsPerLetter = 0.05f;
    const float HoldSeconds = 2.2f;
    const float FadeSeconds = 1f;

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
        UIBuild.OverlayCanvas(gameObject, 30, clickable: false); // under the "E" prompt and the Inspect popup

        var root = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        UIBuild.Place(root, new Vector2(0, 270), new Vector2(1200, 160));
        var group = root.gameObject.AddComponent<CanvasGroup>();

        var label = UIBuild.Text("Chapter", root, chapter, 26, UIBuild.Paper, FontStyles.Bold);
        UIBuild.Place(label.rectTransform, new Vector2(0, 45), new Vector2(1200, 40));
        label.characterSpacing = 14;

        var line = UIBuild.Panel("Line", root, new Color(UIBuild.Paper.r, UIBuild.Paper.g, UIBuild.Paper.b, 0.6f), raycast: false);
        UIBuild.Place(line, new Vector2(0, 18), new Vector2(360, 2));

        var heading = UIBuild.Text("Title", root, title, 58, UIBuild.Paper, FontStyles.Normal);
        UIBuild.Place(heading.rectTransform, new Vector2(0, -30), new Vector2(1200, 80));
        heading.maxVisibleCharacters = 0;

        while (CctvTape.IsPlaying) yield return null; // Chapter 1 opens on the CCTV tape; the title follows it
        yield return UITween.Wait(StartDelay);
        for (int i = 1; i <= title.Length; i++)
        {
            heading.maxVisibleCharacters = i;
            yield return UITween.Wait(SecondsPerLetter);
        }
        yield return UITween.Wait(HoldSeconds);
        yield return UITween.Fade(group, 0f, FadeSeconds);
        Destroy(gameObject);
    }
}
