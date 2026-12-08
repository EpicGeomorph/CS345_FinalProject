using UnityEngine;

// The player's settings, kept in PlayerPrefs under "noir.*" so they last between runs. The settings page
// (SettingsPanel) changes them. Master volume and fullscreen are applied here, as soon as they change and again on every
// boot; film grain is handed to the current scene's NoirLook as it changes, and each new scene's look reads it.
// The effects and music volumes are read by the players themselves: Sfx as each cue starts, the music and ambience
// every frame, so a slider is heard as it moves. Text speed is only stored, for the dialogue to read.
public static class GameSettings
{
    public enum Speed { Slow, Normal, Fast }

    const string VolumeKey = "noir.MasterVolume";
    const string EffectsVolumeKey = "noir.EffectsVolume";
    const string MusicVolumeKey = "noir.MusicVolume";
    const string TextSpeedKey = "noir.TextSpeed";
    const string FilmGrainKey = "noir.FilmGrain";
    const string FullscreenKey = "noir.Fullscreen";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        AudioListener.volume = MasterVolume;
        Screen.fullScreen = Fullscreen;
    }

    /// <summary>0 to 1.</summary>
    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
            AudioListener.volume = MasterVolume;
        }
    }

    /// <summary>0 to 1: the sound effects (Sfx), under the master volume.</summary>
    public static float EffectsVolume
    {
        get => PlayerPrefs.GetFloat(EffectsVolumeKey, 1f);
        set => PlayerPrefs.SetFloat(EffectsVolumeKey, Mathf.Clamp01(value));
    }

    /// <summary>0 to 1: the music and the ambience of each street and room, under the master volume.</summary>
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        set => PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
    }

    public static Speed TextSpeed
    {
        get => (Speed)PlayerPrefs.GetInt(TextSpeedKey, (int)Speed.Normal);
        set => PlayerPrefs.SetInt(TextSpeedKey, (int)value);
    }

    /// <summary>ConversationManager.ScrollSpeed for the chosen text speed. It scales the time per letter, so slow is larger.</summary>
    public static float ScrollSpeed => TextSpeed switch
    {
        Speed.Slow => 1.6f,
        Speed.Fast => 0.55f,
        _ => 1f,
    };

    public static bool FilmGrain
    {
        get => PlayerPrefs.GetInt(FilmGrainKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(FilmGrainKey, value ? 1 : 0);
            NoirLook.ApplyGrain(value);
        }
    }

    /// <summary>Until the player picks, whatever the window already is, so boot never changes it uninvited.</summary>
    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        set
        {
            PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
            Screen.fullScreen = value;
        }
    }
}
