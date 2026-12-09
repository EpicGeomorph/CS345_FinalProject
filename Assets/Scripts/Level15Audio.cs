using UnityEngine;
using UnityEngine.SceneManagement;

// Background audio for Level_1_5. Spawns itself when the scene loads, so nothing needs adding to the scene.
//   Outside (default, and after LeaveStation): New York street ambience   (Resources/Audio/NYC_Ambience)
//   Inside  (after EnterStation):              police station interior   (Resources/Audio/PoliceStation_Ambience)
// Level15Position.EnterStation / LeaveStation call Level15Audio.SetInside(...).
public class Level15Audio : MonoBehaviour
{
    const string SceneName = "Level_1_5";
    const string OutsideClip = "Audio/NYC_Ambience";
    const string InsideClip = "Audio/PoliceStation_Ambience";

    const float OutsideVolume = 0.1485f; // same level as the other levels' ambience
    const float InsideVolume = 0.09f;    // the station clip is ~1.6x louder than the street one, so this matches them
    const float FadeSeconds = 1.5f;

    static Level15Audio instance;

    AudioSource outside;
    AudioSource inside;
    float insideMix;     // 0 = outside, 1 = inside (crossfades between them)
    bool isInside;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || scene.name != SceneName || instance != null) return;
        new GameObject("Level15Audio").AddComponent<Level15Audio>(); // destroyed with the scene
    }

    /// <summary>Call with true when the player goes into the station, false when they leave.</summary>
    public static void SetInside(bool value)
    {
        if (instance != null) instance.isInside = value;
    }

    void Awake()
    {
        instance = this;
        outside = MakeSource(OutsideClip);
        inside = MakeSource(InsideClip);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    AudioSource MakeSource(string path)
    {
        var clip = Resources.Load<AudioClip>(path);
        if (clip == null) { Debug.LogWarning($"Level15Audio: couldn't find Resources/{path}"); return null; }

        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.priority = 200;
        s.volume = 0f;
        s.Play(); // both keep running so the station is "live" when you walk back in
        return s;
    }

    void Update()
    {
        insideMix = Mathf.MoveTowards(insideMix, isInside ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
        float levelFade = Mathf.Clamp01(Time.timeSinceLevelLoad / FadeSeconds); // fade in from silence with the scene

        if (outside != null) outside.volume = OutsideVolume * (1f - insideMix) * levelFade;
        if (inside != null) inside.volume = InsideVolume * insideMix * levelFade;
    }
}
