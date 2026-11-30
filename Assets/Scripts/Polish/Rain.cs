using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Rain over the levels: two layers of slanted streaks scrolling down the screen (a far, fine layer and a
// near, faster one) plus a soft rain sound. Both layers share one small texture that just scrolls, so it costs almost nothing.
// Level2_Position and Level3Position call SetIndoors when the player goes through a door; the rain
// fades out and the sound drops while they are inside.
public class Rain : MonoBehaviour
{
    static readonly string[] RainyScenes = { "Tutorial", "Level_1", "Level_2", "Level_3" };

    const int TexturePixels = 256;
    const int StreakCount = 70;
    const float Slant = 12f;                       // degrees from vertical
    const float Overscan = 400f;                   // extra size around the screen, so the slanted layer covers it
    static readonly Color StreakColor = new Color(0.82f, 0.86f, 0.95f);
    const float NearTile = 380f, NearSpeed = 2.4f, NearAlpha = 0.55f;    // tile size in UI pixels, tiles per second
    const float FarTile = 190f, FarSpeed = 1.7f, FarAlpha = 0.35f;
    const float OutdoorVolume = 0.12f;
    const float IndoorVolume = 0.03f;
    const float IndoorFadeSeconds = 0.3f;          // done while the door's dip to black is still dark

    static Rain instance;
    static Texture2D streaks;
    static AudioClip sound;

    RawImage near;
    RawImage far;
    CanvasGroup group;
    AudioSource source;
    bool indoors;
    float indoorMix;                               // 0 = outdoors, 1 = indoors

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
        if (instance != null || System.Array.IndexOf(RainyScenes, scene.name) < 0) return;
        instance = new GameObject("Rain").AddComponent<Rain>(); // destroyed with the scene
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
        source.spatialBlend = 0f;
        source.volume = OutdoorVolume;
        source.Play();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        indoorMix = Mathf.MoveTowards(indoorMix, indoors ? 1f : 0f, Time.unscaledDeltaTime / IndoorFadeSeconds);
        group.alpha = 1f - indoorMix;
        source.volume = Mathf.Lerp(OutdoorVolume, IndoorVolume, indoorMix);
        if (indoorMix >= 1f) return; // nothing to scroll while it's hidden
        Scroll(far, FarSpeed);
        Scroll(near, NearSpeed);
    }

    static void Scroll(RawImage layer, float tilesPerSecond)
    {
        Rect uv = layer.uvRect;
        uv.y = Mathf.Repeat(uv.y + tilesPerSecond * Time.deltaTime, 1f);
        layer.uvRect = uv;
    }

    static RawImage Layer(string name, Transform parent, float tilePixels, float alpha)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        UIBuild.Stretch(rect);
        var image = go.GetComponent<RawImage>();
        image.texture = streaks;
        image.color = new Color(StreakColor.r, StreakColor.g, StreakColor.b, alpha);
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
            float strength = 0.35f + (float)random.NextDouble() * 0.65f;
            for (int j = 0; j < length; j++)
            {
                int y = (top - j + TexturePixels) % TexturePixels; // wraps, so the texture tiles seamlessly
                byte alpha = (byte)(255 * strength * (1f - (float)j / length));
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
}
