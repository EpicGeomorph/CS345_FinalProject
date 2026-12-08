using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Weather that follows the story: a drizzle on the night of the crash, dry streets while the case is
// worked, and a thunderstorm over the factory for the showdown. The rain stops when the case is closed.
// The rain is two layers of slanted streaks scrolling down the screen (a far, fine layer and a near,
// faster one) plus a soft rain sound. Both layers share one small texture that just scrolls, so it costs almost nothing.
// Level3Position calls SetIndoors when the player goes through the factory door; the rain
// fades out and the sound drops while they are inside. The rain and the thunder are ambience, so they follow
// GameSettings.MusicVolume.
public class Rain : MonoBehaviour
{
    // Scene, how hard it rains (1 = full), and whether there is thunder and lightning.
    static readonly (string scene, float strength, bool storm)[] Weather =
    {
        ("Level_1", 0.45f, false),  // the "slick roads" the evidence rules out
        ("Level_3", 1f, true),
    };

    const int TexturePixels = 256;
    const int StreakCount = 70;
    const float Slant = 12f;                       // degrees from vertical
    const float Overscan = 400f;                   // extra size around the screen, so the slanted layer covers it
    static readonly Color StreakColor = new Color(0.82f, 0.86f, 0.95f);
    const float NearTile = 380f, NearSpeed = 2.4f, NearAlpha = 0.55f;    // tile size in UI pixels, tiles per second
    const float FarTile = 190f, FarSpeed = 1.7f, FarAlpha = 0.35f;
    const float OutdoorVolume = 0.12f;
    const float IndoorVolume = 0.03f;
    const float CoverFadeSeconds = 0.3f;           // done while the door's dip to black is still dark

    const float MinLightningGap = 7f, MaxLightningGap = 18f;    // seconds between strikes
    const float FlashAlpha = 0.35f;
    const float ThunderVolume = 0.5f;
    const float IndoorThunderScale = 0.35f;        // heard through the factory walls

    static Rain instance;
    static Texture2D streaks;
    static AudioClip sound;
    static AudioClip thunderClip;

    float strength;
    bool storm;
    RawImage near;
    RawImage far;
    CanvasGroup group;
    AudioSource source;
    Image flash;
    AudioSource thunder;
    float nextLightning;
    bool indoors;
    float cover;                                   // 0 = out in the rain, 1 = sheltered from it

    public static void SetIndoors(bool value)
    {
        if (instance != null) instance.indoors = value;
    }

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
        if (instance != null) return;
        foreach (var entry in Weather)
        {
            if (entry.scene != scene.name) continue;
            instance = new GameObject("Rain").AddComponent<Rain>(); // destroyed with the scene
            instance.strength = entry.strength;
            instance.storm = entry.storm;
            return;
        }
    }

    void Start()
    {
        if (streaks == null) streaks = BuildStreaks();
        if (sound == null) sound = BuildSound();

        UIBuild.OverlayCanvas(gameObject, -1, clickable: false); // over the world, under every other UI
        var layers = new GameObject("Layers", typeof(RectTransform)).GetComponent<RectTransform>();
        layers.SetParent(transform, false);
        UIBuild.Stretch(layers);
        layers.offsetMin = -Vector2.one * Overscan;
        layers.offsetMax = Vector2.one * Overscan;
        layers.localRotation = Quaternion.Euler(0, 0, Slant);
        group = layers.gameObject.AddComponent<CanvasGroup>();
        far = Layer("Far", layers, FarTile, FarAlpha);
        near = Layer("Near", layers, NearTile, NearAlpha);

        source = gameObject.AddComponent<AudioSource>();
        source.clip = sound;
        source.loop = true;
        source.volume = 0f;
        source.Play();

        if (!storm) return;
        if (thunderClip == null) thunderClip = BuildThunder();
        flash = UIBuild.Panel("Lightning", transform, new Color(1f, 1f, 1f, 0f), raycast: false).GetComponent<Image>();
        UIBuild.Stretch(flash.rectTransform);
        thunder = gameObject.AddComponent<AudioSource>();
        thunder.clip = thunderClip;
        thunder.playOnAwake = false;
        nextLightning = Time.time + Random.Range(2f, MinLightningGap); // the first strike comes soon after arriving
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        bool closed = CaseClosedScreen.IsShowing;
        cover = Mathf.MoveTowards(cover, indoors || closed ? 1f : 0f, Time.unscaledDeltaTime / CoverFadeSeconds);
        group.alpha = 1f - cover;
        source.volume = strength * Mathf.Lerp(OutdoorVolume, closed ? 0f : IndoorVolume, cover) * GameSettings.MusicVolume;
        if (storm && !closed && Time.time >= nextLightning) StartCoroutine(Lightning());
        if (cover >= 1f) return; // nothing to scroll while it's hidden
        Scroll(far, FarSpeed);
        Scroll(near, NearSpeed);
    }

    /// <summary>A double flash (unseen indoors), then the thunder a moment later.</summary>
    IEnumerator Lightning()
    {
        nextLightning = Time.time + Random.Range(MinLightningGap, MaxLightningGap);
        float alpha = FlashAlpha * (1f - cover);
        SetFlash(alpha);
        yield return UITween.Wait(0.06f);
        SetFlash(0f);
        yield return UITween.Wait(0.08f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
        {
            SetFlash(alpha * 0.7f * (1f - t));
            yield return null;
        }
        SetFlash(0f);
        yield return UITween.Wait(Random.Range(0.3f, 1.2f)); // light travels faster than sound
        thunder.volume = ThunderVolume * (indoors ? IndoorThunderScale : 1f) * GameSettings.MusicVolume;
        thunder.Play();
    }

    void SetFlash(float alpha)
    {
        flash.color = new Color(1f, 1f, 1f, alpha);
    }

    static void Scroll(RawImage layer, float tilesPerSecond)
    {
        Rect uv = layer.uvRect;
        uv.y = Mathf.Repeat(uv.y + tilesPerSecond * Time.deltaTime, 1f);
        layer.uvRect = uv;
    }

    RawImage Layer(string name, Transform parent, float tilePixels, float alpha)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        UIBuild.Stretch(rect);
        var image = go.GetComponent<RawImage>();
        image.texture = streaks;
        image.color = new Color(StreakColor.r, StreakColor.g, StreakColor.b, alpha * strength);
        image.raycastTarget = false;
        var size = new Vector2(1920f, 1080f) + Vector2.one * Overscan * 2f; // canvas reference size plus overscan
        image.uvRect = new Rect(0f, 0f, size.x / tilePixels, size.y / tilePixels);
        return image;
    }

    /// <summary>A tileable texture of thin vertical streaks, each brightest at its bottom end.</summary>
    static Texture2D BuildStreaks()
    {
        var random = new System.Random(345);
        var pixels = new Color32[TexturePixels * TexturePixels];
        for (int i = 0; i < StreakCount; i++)
        {
            int x = random.Next(TexturePixels);
            int top = random.Next(TexturePixels);
            int length = 8 + random.Next(22);
            float streakStrength = 0.35f + (float)random.NextDouble() * 0.65f;
            for (int j = 0; j < length; j++)
            {
                int y = (top - j + TexturePixels) % TexturePixels; // wraps, so the texture tiles seamlessly
                byte alpha = (byte)(255 * streakStrength * (1f - (float)j / length));
                pixels[y * TexturePixels + x] = new Color32(255, 255, 255, alpha);
            }
        }
        var texture = new Texture2D(TexturePixels, TexturePixels, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    /// <summary>Three seconds of softened noise, which loops as steady rain.</summary>
    static AudioClip BuildSound()
    {
        const int rate = 22050;
        var random = new System.Random(345);
        var samples = new float[rate * 3];
        float smooth = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float noise = (float)random.NextDouble() * 2f - 1f;
            smooth += (noise - smooth) * 0.3f;   // low-pass: takes the hiss out of the noise
            samples[i] = smooth;
        }
        var clip = AudioClip.Create("Rain", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>Four seconds of thunder: a sharp crack that rolls off into a long, deep rumble.</summary>
    static AudioClip BuildThunder()
    {
        const int rate = 22050;
        var random = new System.Random(345);
        var samples = new float[rate * 4];
        float crack = 0f;
        float rumble = 0f;
        float peak = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            crack += (noise - crack) * 0.25f;      // light low-pass: the crack
            rumble += (noise - rumble) * 0.015f;   // heavy low-pass: the rumble
            float attack = Mathf.Min(1f, t / 0.04f);
            samples[i] = attack * (crack * Mathf.Exp(-t * 9f) + rumble * 8f * Mathf.Exp(-t * 1.1f));
            peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
        }
        for (int i = 0; i < samples.Length; i++) samples[i] /= peak;
        var clip = AudioClip.Create("Thunder", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
