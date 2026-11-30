using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fades through black instead of hard cuts. Spawns itself once and lives across scene loads.
//   SceneFader.LoadScene("Level_2")  - fade out, load, fade in
//   SceneFader.Dip(() => ...)        - quick dip to black around an instant change (going through a door)
// Every scene also fades in from black when it starts.
public class SceneFader : MonoBehaviour
{
    const float SceneFadeSeconds = 0.6f;
    const float DipSeconds = 0.25f;
    const float DipHoldSeconds = 0.08f;

    static SceneFader instance;

    CanvasGroup group;
    bool busy;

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
        instance.StartCoroutine(instance.FadeToScene(sceneName));
    }

    public static void Dip(Action whileBlack)
    {
        if (instance == null || instance.busy) { whileBlack(); return; }
        instance.StartCoroutine(instance.DipRoutine(whileBlack));
    }

    void Awake()
    {
        UIBuild.OverlayCanvas(gameObject, 5000, clickable: true); // above everything, incl. the ending
        var black = UIBuild.Panel("Black", transform, Color.black);
        UIBuild.Stretch(black);
        group = black.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(Fade(0f, SceneFadeSeconds)); // sceneLoaded doesn't fire for the scene the game starts in
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        StopAllCoroutines();
        busy = false;
        StartCoroutine(Fade(0f, SceneFadeSeconds));
    }

    IEnumerator FadeToScene(string sceneName)
    {
        busy = true;
        yield return Fade(1f, SceneFadeSeconds);
        SceneManager.LoadScene(sceneName); // OnSceneLoaded fades back in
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
        group.blocksRaycasts = true; // no clicking through a black or fading screen
        yield return UITween.Fade(group, target, seconds);
        group.blocksRaycasts = target > 0f;
    }
}
