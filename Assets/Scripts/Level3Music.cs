using UnityEngine;
using UnityEngine.SceneManagement;

// Background audio for Level_3. Spawns itself when Level_3 loads, so nothing needs adding to the scene.
//   Outside (default, and after LeaveFactory): New York street ambience  (Resources/Audio/NYC_Ambience)
//   Inside  (after EnterFactory):              Italian song on the radio (Resources/Audio/Level3_Radio)
// The radio song comes from the "Radio_0" object: louder and panned toward it as the player gets close.
// Level3Position.EnterFactory / LeaveFactory call Level3Music.SetInside(...).
// Both follow GameSettings.MusicVolume.
public class Level3Music : MonoBehaviour
{
    const string SceneName = "Level_3";
    const string OutsideClip = "Audio/NYC_Ambience";
    const string RadioClip = "Audio/Level3_Radio";
    const string RadioObjectName = "Radio_0";

    const float OutsideVolume = 0.1485f;   // same level as the other levels' ambience
    const float RadioMaxVolume = 0.35f;    // right next to the radio
    const float RadioMinVolume = 0.12f;    // far side of the factory (still faintly audible)
    const float RadioFullDistance = 3f;    // world units
    const float RadioFarDistance = 20f;
    const float FadeSeconds = 1.5f;

    static Level3Music instance;

    AudioSource outside;
    AudioSource radio;
    Transform radioObject;
    Transform listener;
    float insideMix;      // 0 = outside, 1 = inside (fades between them)
    bool inside;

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
        new GameObject("Level3Music").AddComponent<Level3Music>(); // destroyed with the scene
    }

    /// <summary>Call with true when the player goes into the factory, false when they leave.</summary>
    public static void SetInside(bool value)
    {
        if (instance != null) instance.inside = value;
    }

    void Awake()
    {
        instance = this;
        outside = MakeSource(OutsideClip);
        radio = MakeSource(RadioClip);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    AudioSource MakeSource(string path)
    {
        var clip = Resources.Load<AudioClip>(path);
        if (clip == null) { Debug.LogWarning($"Level3Music: couldn't find Resources/{path}"); return null; }

        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.priority = 200;
        s.volume = 0f;
        s.Play(); // both keep running so the radio is "live" when you walk back in
        return s;
    }

    void Update()
    {
        // Start of the level fades in from silence; after that it crossfades between outside and inside.
        float target = inside ? 1f : 0f;
        insideMix = Mathf.MoveTowards(insideMix, target, Time.unscaledDeltaTime / FadeSeconds);
        float levelFade = Mathf.Clamp01(Time.timeSinceLevelLoad / FadeSeconds);
        float music = GameSettings.MusicVolume;

        if (outside != null)
            outside.volume = OutsideVolume * (1f - insideMix) * levelFade * music;

        if (radio != null)
            radio.volume = RadioVolume() * insideMix * levelFade * music;
    }

    float RadioVolume()
    {
        if (radioObject == null)
        {
            var go = GameObject.Find(RadioObjectName);
            if (go != null) radioObject = go.transform;
        }
        if (listener == null)
        {
            var player = FindFirstObjectByType<PlayerHandler>();
            if (player != null) listener = player.transform;
            else if (Camera.main != null) listener = Camera.main.transform;
        }
        if (radioObject == null || listener == null) { radio.panStereo = 0f; return RadioMaxVolume; }

        Vector2 offset = (Vector2)(radioObject.position - listener.position);
        float t = Mathf.InverseLerp(RadioFarDistance, RadioFullDistance, offset.magnitude);
        radio.panStereo = Mathf.Clamp(offset.x / RadioFarDistance, -0.6f, 0.6f);
        return Mathf.Lerp(RadioMinVolume, RadioMaxVolume, t * t);
    }
}
