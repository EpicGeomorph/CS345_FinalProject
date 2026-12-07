using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Film-noir finish on top of each scene's own Global Volume (which already drains most of the colour):
// dark vignette at the edges, light film grain, a bit more contrast and a faint warm sepia tint.
// Spawns a higher-priority global Volume on every scene load, so no scene needs editing.
// Only the settings below are overridden; everything else (e.g. the scene's saturation) is left alone.
// The grain follows the player's FILM GRAIN setting (GameSettings.FilmGrain), and switches at once when it changes.
public class NoirLook : MonoBehaviour
{
    const float Priority = 50f;

    const float VignetteIntensity = 0.42f;
    const float VignetteSmoothness = 0.5f;
    const float GrainIntensity = 0.32f;
    const float GrainResponse = 0.75f;   // higher = less grain in bright areas
    const float Contrast = 18f;
    static readonly Color SepiaHighlights = new Color(1f, 0.82f, 0.6f);
    static readonly Color CoolShadows = new Color(0.55f, 0.6f, 0.7f);
    const float SplitBalance = 10f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Apply();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Apply();
    }

    static void Apply()
    {
        if (FindFirstObjectByType<NoirLook>() != null) return;

        var cam = Camera.main;
        if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        var go = new GameObject("NoirLook"); // destroyed with the scene
        var look = go.AddComponent<NoirLook>();
        look.profile = BuildProfile(); // runtime-only profile, never saved to disk
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = Priority;
        volume.sharedProfile = look.profile;
    }

    VolumeProfile profile;

    /// <summary>Turns the film grain in the current scene's look on or off; GameSettings calls this as the setting changes.</summary>
    public static void ApplyGrain(bool enabled)
    {
        var look = FindFirstObjectByType<NoirLook>();
        if (look != null && look.profile.TryGet(out FilmGrain grain)) grain.active = enabled;
    }

    void OnDestroy()
    {
        if (profile != null) Destroy(profile);
    }

    static VolumeProfile BuildProfile()
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();

        var vignette = profile.Add<Vignette>();
        vignette.intensity.Override(VignetteIntensity);
        vignette.smoothness.Override(VignetteSmoothness);
        vignette.color.Override(Color.black);

        var grain = profile.Add<FilmGrain>();
        grain.type.Override(FilmGrainLookup.Medium3);
        grain.intensity.Override(GrainIntensity);
        grain.response.Override(GrainResponse);
        grain.active = GameSettings.FilmGrain;

        var adjustments = profile.Add<ColorAdjustments>();
        adjustments.contrast.Override(Contrast);

        var toning = profile.Add<SplitToning>();
        toning.highlights.Override(SepiaHighlights);
        toning.shadows.Override(CoolShadows);
        toning.balance.Override(SplitBalance);

        return profile;
    }
}
