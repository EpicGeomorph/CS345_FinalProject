using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays a looping street ambience for the whole time a scene (mission) is active, and a quiet room tone while the
// player is inside a building. No setup needed: it spawns itself automatically when a listed scene loads.
// The clips live in Assets/Resources/Audio (the room tone in Audio/Sfx, made by Tools/sfx/generate_sfx.py).
// Both follow GameSettings.MusicVolume.
public class AmbientAudio : MonoBehaviour
{
    // Scene name -> street clip path inside a Resources folder (no extension). Null: the scene plays its own street
    // (Level3Music), and only the room tone is played here.
    static readonly (string scene, string clip)[] SceneAmbience =
    {
        ("Tutorial",  "Audio/NYC_Ambience"),
        ("Level_1",   "Audio/NYC_Ambience"),
        ("Level_1_5", "Audio/NYC_Ambience_Level2"),   // chapter 2 walks the same street as chapter 3
        ("Level_2",   "Audio/NYC_Ambience_Level2"),
        ("Level_3",   null),
    };
    const string RoomToneClip = "Audio/Sfx/RoomTone";

    const float Volume = 0.1485f; // 0.45 * 0.33
    const float FadeInSeconds = 2f;

    // Indoors (e.g. inside the restaurant or mechanic shop): the street quieter and muffled, like hearing it through
    // walls, and the room's own tone fades in.
    const float IndoorVolumeScale = 0.35f;
    const float OutdoorCutoff = 22000f;   // Hz, low-pass fully open
    const float IndoorCutoff = 600f;      // Hz
    const float IndoorFadeSeconds = 0.8f;
    const float RoomToneVolume = 0.12f;

    static AmbientAudio instance;
    AudioSource source;
    AudioLowPassFilter lowPass;
    AudioSource roomTone;   // on a child, so the street's low-pass doesn't muffle it too
    string currentClip;
    float fadeIn = 1f;      // 0..1, start-of-scene fade
    float indoorMix;        // 0 = outdoors, 1 = indoors
    bool indoors;

    /// <summary>The player went into a building (true) or back out (false). The street is muffled and the room tone
    /// comes up, and the scene's own weather and music (Rain, Level3Music) are told too, so a door needs only this call.</summary>
    public static void SetIndoors(bool value)
    {
        if (instance != null) instance.indoors = value;
        Rain.SetIndoors(value);
        Level3Music.SetInside(value);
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
        if (mode != LoadSceneMode.Single) return;

        int index = System.Array.FindIndex(SceneAmbience, entry => entry.scene == scene.name);
        if (index < 0)
        {
            // Mission is over / this scene has no ambience: stop it.
            if (instance != null) Destroy(instance.gameObject);
            return;
        }

        if (instance == null)
        {
            var go = new GameObject("AmbientAudio");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AmbientAudio>();
        }
        instance.indoors = false;   // every scene starts outdoors
        instance.indoorMix = 0f;
        instance.Play(SceneAmbience[index].clip);
    }

    void Awake()
    {
        var room = new GameObject("RoomTone");
        room.transform.SetParent(transform, false);
        roomTone = room.AddComponent<AudioSource>();
        roomTone.clip = Resources.Load<AudioClip>(RoomToneClip);
        if (roomTone.clip == null) Debug.LogWarning($"AmbientAudio: couldn't find Resources/{RoomToneClip}");
        roomTone.loop = true;
        roomTone.playOnAwake = false;
        roomTone.spatialBlend = 0f;
        roomTone.priority = 200;
        roomTone.volume = 0f;
        roomTone.Play();   // runs silent outdoors, so going in only has to raise it
    }

    void Play(string clipPath)
    {
        if (currentClip == clipPath && source != null && source.isPlaying) return; // keep looping seamlessly

        if (source == null) source = gameObject.AddComponent<AudioSource>();
        if (lowPass == null)
        {
            lowPass = gameObject.AddComponent<AudioLowPassFilter>(); // must sit after the AudioSource
            lowPass.cutoffFrequency = OutdoorCutoff;
            lowPass.lowpassResonanceQ = 1f;
        }
        currentClip = clipPath;
        source.Stop();
        if (clipPath == null) return;

        var clip = Resources.Load<AudioClip>(clipPath);
        if (clip == null) { Debug.LogWarning($"AmbientAudio: couldn't find Resources/{clipPath}"); return; }

        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D, same volume everywhere
        source.priority = 200;
        fadeIn = 0f;
        source.volume = 0f;
        source.Play();

        StopAllCoroutines();
        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        for (float t = 0; t < FadeInSeconds; t += Time.unscaledDeltaTime)
        {
            fadeIn = t / FadeInSeconds;
            yield return null;
        }
        fadeIn = 1f;
    }

    void Update()
    {
        indoorMix = Mathf.MoveTowards(indoorMix, indoors ? 1f : 0f, Time.unscaledDeltaTime / IndoorFadeSeconds);
        float music = GameSettings.MusicVolume;
        roomTone.volume = RoomToneVolume * indoorMix * music;

        source.volume = Volume * fadeIn * Mathf.Lerp(1f, IndoorVolumeScale, indoorMix) * music;
        // Sweep the cutoff on a log scale so the muffling sounds even.
        float logCut = Mathf.Lerp(Mathf.Log(OutdoorCutoff), Mathf.Log(IndoorCutoff), indoorMix);
        lowPass.cutoffFrequency = Mathf.Exp(logCut);
    }
}
