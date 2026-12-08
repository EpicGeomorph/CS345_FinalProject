using System.Collections.Generic;
using UnityEngine;

// The game's sound effects, by name. Spawns itself once and lives across scene loads, so a cue played just before a
// scene change (a door, the iris closing) still finishes in the next one.
//   Sfx.Play(Sfx.Cue.PageTurn)                     - plays a cue once, at its own level times the effects volume
//   Sfx.Source(gameObject, Sfx.Cue.TapeBed, true)  - a source on the caller for a sound that must stop, pause or loop
//                                                    with it (the CCTV tape's sounds)
// Each cue's clip is Resources/Audio/Sfx/<cue name>, made by Tools/sfx/generate_sfx.py. A recorded sound saved under
// the same name (.wav or .ogg) replaces it with no code change.
public class Sfx : MonoBehaviour
{
    public enum Cue
    {
        ChapterWhoosh, ChapterImpact,                       // the chapter title card coming in and landing
        IrisClose, IrisOpen,                                // scene changes
        TapeInsert, TapeBed, TapeEngine, TapeScreech, TapeCrash, TapeStatic,   // the CCTV tape
        DoorOpen, DoorClose,                                // going in and out of buildings
        StampThud, PressRumble,                             // the ending's CASE CLOSED stamp and front page
        CaseFileOpen, CaseFileClose, PageTurn,              // the case file
        TagSelect, WordPlace, TheoryWrong, TheoryConfirmed, // building and testing a theory
        ClueFound,                                          // evidence pinned to the board
        DoorTag,                                            // pressing E at a door's tag
        ChoiceHover, ChoiceSelect,                          // dialogue choices
        Toast,                                              // the "pinned to case board" slip
    }

    const string Folder = "Audio/Sfx/";
    const int Voices = 8;   // one-shots that can sound at once; a ninth cuts the oldest

    // Each cue's level, and how far its pitch may wander either way, so repeated foley never sounds stamped out.
    static readonly Dictionary<Cue, (float volume, float pitchJitter)> Mix = new Dictionary<Cue, (float, float)>
    {
        { Cue.ChapterWhoosh, (0.45f, 0f) },
        { Cue.ChapterImpact, (0.55f, 0f) },
        { Cue.IrisClose, (0.3f, 0.03f) },
        { Cue.IrisOpen, (0.25f, 0.03f) },
        { Cue.TapeInsert, (0.6f, 0f) },
        { Cue.TapeBed, (0.18f, 0f) },
        { Cue.TapeEngine, (0.45f, 0f) },
        { Cue.TapeScreech, (0.3f, 0f) },
        { Cue.TapeCrash, (0.7f, 0f) },
        { Cue.TapeStatic, (0.35f, 0f) },
        { Cue.DoorOpen, (0.5f, 0.05f) },
        { Cue.DoorClose, (0.5f, 0.05f) },
        { Cue.StampThud, (0.8f, 0f) },
        { Cue.PressRumble, (0.4f, 0f) },
        { Cue.CaseFileOpen, (0.5f, 0.04f) },
        { Cue.CaseFileClose, (0.5f, 0.04f) },
        { Cue.PageTurn, (0.4f, 0.08f) },
        { Cue.TagSelect, (0.35f, 0.06f) },
        { Cue.WordPlace, (0.45f, 0.06f) },
        { Cue.TheoryWrong, (0.45f, 0f) },
        { Cue.TheoryConfirmed, (0.6f, 0f) },
        { Cue.ClueFound, (0.4f, 0f) },
        { Cue.DoorTag, (0.35f, 0.05f) },
        { Cue.ChoiceHover, (0.2f, 0.05f) },
        { Cue.ChoiceSelect, (0.4f, 0.05f) },
        { Cue.Toast, (0.35f, 0.03f) },
    };

    static Sfx instance;
    static readonly Dictionary<Cue, AudioClip> clips = new Dictionary<Cue, AudioClip>();

    AudioSource[] voices;
    int next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        var go = new GameObject("Sfx");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Sfx>();
    }

    /// <summary>Plays a cue once.</summary>
    public static void Play(Cue cue)
    {
        var clip = Clip(cue);
        if (instance == null || clip == null) return;
        var (volume, pitchJitter) = Mix[cue];
        var voice = instance.NextVoice();
        voice.clip = clip;
        voice.volume = volume * GameSettings.EffectsVolume;
        voice.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        voice.Play();
    }

    /// <summary>A new source on the owner, set up with the cue's clip and level, for the owner to play, pause and stop.
    /// It goes when the owner does.</summary>
    public static AudioSource Source(GameObject owner, Cue cue, bool loop)
    {
        var source = owner.AddComponent<AudioSource>();
        source.clip = Clip(cue);
        source.loop = loop;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = Mix[cue].volume * GameSettings.EffectsVolume;
        return source;
    }

    static AudioClip Clip(Cue cue)
    {
        if (clips.TryGetValue(cue, out var clip)) return clip;
        clip = Resources.Load<AudioClip>(Folder + cue);
        if (clip == null) Debug.LogWarning($"Sfx: couldn't find Resources/{Folder}{cue}");
        clips[cue] = clip;
        return clip;
    }

    void Awake()
    {
        voices = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].spatialBlend = 0f;
        }
    }

    /// <summary>The voice started longest ago: by then it has almost always finished.</summary>
    AudioSource NextVoice()
    {
        var voice = voices[next];
        next = (next + 1) % Voices;
        return voice;
    }
}
