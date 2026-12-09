using DialogueEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Soft typewriter ticks while dialogue text types itself out.
// The Dialogue Editor already reveals text letter by letter (ConversationManager > Scroll Text);
// this listens for each new letter and plays a short tick. The tick is generated in code.
public class DialogueTypeSound : MonoBehaviour
{
    const float Volume = 0.16f;
    const int LettersPerTick = 2;      // a tick on every letter is too busy at this typing speed
    const int TickSampleRate = 44100;
    const float TickSeconds = 0.03f;
    const int NoiseSeed = 345;

    static AudioClip tick;

    AudioSource source;
    int lastVisible;
    int lettersSinceTick;

    /// <summary>The tick, made once and shared with the other text that types itself out (QuestHud).</summary>
    public static AudioClip Tick
    {
        get
        {
            if (tick == null) tick = MakeTick();
            return tick;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

    static void Attach()
    {
        var manager = FindFirstObjectByType<ConversationManager>();
        if (manager == null || manager.GetComponent<DialogueTypeSound>() != null) return;
        manager.gameObject.AddComponent<DialogueTypeSound>();
    }

    void Start()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    void LateUpdate()
    {
        var manager = ConversationManager.Instance;
        if (manager == null || manager.DialogueText == null) return;

        var text = manager.DialogueText;
        int visible = text.maxVisibleCharacters;
        if (visible == lastVisible + 1 && visible <= text.text.Length)
        {
            char letter = text.text[visible - 1];
            if (!char.IsWhiteSpace(letter) && ++lettersSinceTick >= LettersPerTick)
            {
                lettersSinceTick = 0;
                source.pitch = Random.Range(0.9f, 1.15f);
                source.PlayOneShot(Tick, Volume * GameSettings.EffectsVolume);
            }
        }
        lastVisible = visible;
    }

    // A short burst of filtered noise with a fast decay: sounds like a soft key tap.
    static AudioClip MakeTick()
    {
        int samples = Mathf.RoundToInt(TickSampleRate * TickSeconds);
        var data = new float[samples];
        var rng = new System.Random(NoiseSeed);
        float smoothed = 0f;
        for (int i = 0; i < samples; i++)
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            smoothed = Mathf.Lerp(smoothed, noise, 0.35f); // take the harsh top end off
            float envelope = Mathf.Exp(-i / (samples * 0.18f));
            data[i] = smoothed * envelope;
        }
        var clip = AudioClip.Create("DialogueTick", samples, 1, TickSampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
