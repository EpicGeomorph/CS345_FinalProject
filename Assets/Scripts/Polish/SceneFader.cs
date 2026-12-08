using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Scene changes as transitions instead of hard cuts (Design/UI_Spec.md, 4.11). Spawns itself once and lives
// across scene loads.
//   SceneFader.LoadScene("Level_2")  - where there is a player, an iris closes on them and the next scene opens
//                                      from the screen centre; elsewhere, a fade through black
//   SceneFader.Dip(() => ...)        - quick dip to black around an instant change (going through a door)
// The scene the game starts in fades in from black. Closing a scene swishes down and an iris opening swishes up;
// a dip is silent, since the door going through it makes its own sound.
public class SceneFader : MonoBehaviour
{
    const int SortingOrder = 100;           // over everything, the ending (90) and the CCTV tape (85) included

    public const float FadeOutSeconds = 0.5f;
    const float FadeInSeconds = 0.7f;
    const float LoadHoldSeconds = 0.15f;    // fully covered for a moment before the load, after a fade or an iris
    const float DipSeconds = 0.25f;
    const float DipHoldSeconds = 0.08f;

    const float IrisOpenSize = 6000f;       // px across; the hole then clears the far corner of the screen from anywhere on it
    const float IrisSeconds = 0.7f;
    const float SurroundSize = 10000f;      // the panels round the iris reach past the screen's edges wherever it is

    static SceneFader instance;

    RectTransform canvasRect;
    CanvasGroup black;
    RectTransform iris;
    bool busy;
    bool leftThroughIris;                   // the last scene closed on an iris, so the next one opens from one

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        var go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SceneFader>();
    }

    public static void LoadScene(string sceneName)
    {
        if (instance == null) { SceneManager.LoadScene(sceneName); return; }
        if (instance.busy) return;
        instance.StopAllCoroutines();   // a scene still opening would fight the closing over the same image
        var player = FindFirstObjectByType<PlayerHandler>();
        instance.StartCoroutine(player != null
            ? instance.IrisToScene(sceneName, player.transform.position)
            : instance.FadeToScene(sceneName));
    }

    public static void Dip(Action whileBlack)
    {
        if (instance == null || instance.busy) { whileBlack(); return; }
        instance.StartCoroutine(instance.DipRoutine(whileBlack));
    }

    void Awake()
    {
        canvasRect = UIBuild.OverlayCanvas(gameObject, SortingOrder, clickable: true).GetComponent<RectTransform>();
        var blackRect = UIBuild.Panel("Black", transform, Color.black);
        UIBuild.Stretch(blackRect);
        black = blackRect.gameObject.AddComponent<CanvasGroup>();
        black.alpha = 1f;
        BuildIris();
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(Fade(0f, FadeInSeconds)); // sceneLoaded doesn't fire for the scene the game starts in
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>
    /// A square with a round hole, plus a panel off each side of it, so only the hole shows the scene. The iris
    /// grows and shrinks through its size, not its scale, so the panels stay put against its edges.
    /// </summary>
    void BuildIris()
    {
        iris = UIBuild.Panel("Iris", transform, UIBuild.InkPanel);   // after the black, so it draws over it
        iris.anchorMin = iris.anchorMax = new Vector2(0.5f, 0.5f);
        iris.GetComponent<Image>().sprite = UITextures.IrisHole;
        Surround("Left", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.one * SurroundSize);
        Surround("Right", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), Vector2.one * SurroundSize);
        Surround("Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, SurroundSize));
        Surround("Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, SurroundSize));
        iris.gameObject.SetActive(false);
    }

    void Surround(string side, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        var panel = UIBuild.Panel(side, iris, UIBuild.InkPanel);
        panel.anchorMin = anchorMin;
        panel.anchorMax = anchorMax;
        panel.pivot = pivot;
        panel.sizeDelta = size;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        StopAllCoroutines();
        busy = false;
        StartCoroutine(leftThroughIris ? OpenIris() : Fade(0f, FadeInSeconds));
    }

    IEnumerator FadeToScene(string sceneName)
    {
        busy = true;
        Sfx.Play(Sfx.Cue.IrisClose);
        yield return Fade(1f, FadeOutSeconds);
        iris.gameObject.SetActive(false);   // an iris that was still opening is under the black now
        yield return UITween.Wait(LoadHoldSeconds);
        SceneManager.LoadScene(sceneName); // OnSceneLoaded fades back in
    }

    IEnumerator IrisToScene(string sceneName, Vector3 playerPosition)
    {
        busy = true;
        Sfx.Play(Sfx.Cue.IrisClose);
        iris.anchoredPosition = OnCanvas(playerPosition);
        if (!iris.gameObject.activeSelf) iris.sizeDelta = Vector2.one * IrisOpenSize; // an iris cut short while opening closes from where it is
        yield return IrisTo(0f, UITween.EaseInCubic);
        leftThroughIris = true;
        yield return UITween.Wait(LoadHoldSeconds);
        SceneManager.LoadScene(sceneName); // OnSceneLoaded opens the iris
    }

    IEnumerator OpenIris()
    {
        leftThroughIris = false;
        black.alpha = 0f;   // the closed iris already covers the screen, whatever a cut-short fade left behind
        black.blocksRaycasts = false;
        iris.anchoredPosition = Vector2.zero;
        Sfx.Play(Sfx.Cue.IrisOpen);
        yield return IrisTo(IrisOpenSize, UITween.EaseOutCubic);
    }

    IEnumerator IrisTo(float size, Func<float, float> ease)
    {
        iris.gameObject.SetActive(true);
        float start = iris.sizeDelta.x;
        yield return UITween.Run(IrisSeconds, ease, k => iris.sizeDelta = Vector2.one * Mathf.LerpUnclamped(start, size, k));
        iris.gameObject.SetActive(size < IrisOpenSize);   // fully open it covers nothing, so it goes rather than block clicks
    }

    /// <summary>Where a world point is on this canvas, measured from its centre; the centre if there is no camera.</summary>
    Vector2 OnCanvas(Vector3 worldPosition)
    {
        var cam = Camera.main;
        if (cam == null) return Vector2.zero;
        Vector2 screen = cam.WorldToScreenPoint(worldPosition);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local); // null: an overlay canvas has no camera
        return local;
    }

    IEnumerator DipRoutine(Action whileBlack)
    {
        busy = true;
        yield return Fade(1f, DipSeconds);
        whileBlack();
        yield return UITween.Wait(DipHoldSeconds);
        busy = false;
        yield return Fade(0f, DipSeconds);
    }

    IEnumerator Fade(float target, float seconds)
    {
        black.blocksRaycasts = true; // no clicking through a black or fading screen
        yield return UITween.Fade(black, target, seconds);
        black.blocksRaycasts = target > 0f;
    }
}
