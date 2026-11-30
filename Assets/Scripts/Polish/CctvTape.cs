using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Security-camera footage of the crash. It plays as Chapter 1 opens, then is pinned to the case board,
// where clicking it plays the tape again. The footage is rebuilt from the level's own sprites (road,
// street lamp, the car, the wrecked lamp post) behind a grainy CCTV overlay, so no video file is needed.
// The headlight glare hides the car's damage until the impact, and its tail lights stay dim the whole
// way: the driver never braked.
public class CctvTape : MonoBehaviour
{
    const string IntroScene = "Level_1";
    const string RoadSprite = "RoadStraight_0";
    const string LampSprite = "StreetLamp_0";
    const string CarSprite = "CrashedCar_0";
    const string WreckSprite = "WreckedLampPost_0";
    public const string Title = "CCTV Tape";      // also the tape's key on the case board

    // Layout, in canvas pixels (1920x1080, centre at 0,0).
    const float TileSize = 900f;
    const float RoadY = 60f;
    const float LaneY = RoadY - TileSize * 0.17f;
    const float CurbY = RoadY - TileSize * 0.42f;
    const float LampX = 480f, LampHeight = 520f;
    const float CarHeight = 165f;
    const float CarStartX = -1300f;
    const float ImpactTilt = -16f;
    static readonly Vector2 WreckPivot = new Vector2(0.73f, 0.02f);   // the wrecked post's base sits where the lamp stood
    static readonly Color Tint = new Color(0.78f, 0.86f, 0.78f);      // CCTV green-grey

    const float DriveSeconds = 3.2f;
    const float GrainAlpha = 0.14f, StaticAlpha = 0.85f;
    const float StartClock = 2 * 3600 + 13 * 60 + 38;                  // 02:13:38 AM, the night of the crash

    static Sprite road, lamp, car, wreck;
    static Texture2D scanlineTexture, grainTexture;
    static CctvTape playing;

    bool intro;            // the first showing freezes the player and pins the tape to the board afterwards
    bool closing;
    float clock;
    int shownSecond = -1;  // the clock text is only rebuilt when the second changes
    CanvasGroup group;
    RectTransform feed;
    RectTransform carRect;
    Image lampImage;
    Image headlights;
    Image flash;
    RawImage grain;
    TextMeshProUGUI rec;
    TextMeshProUGUI timestamp;

    public static bool IsPlaying => playing != null;

    /// <summary>Plays the tape again (the case board's CCTV card calls this).</summary>
    public static void Replay() => Play(false);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || scene.name != IntroScene) return;
        foreach (var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (renderer.sprite == null) continue;
            switch (renderer.sprite.name)
            {
                case RoadSprite: road = renderer.sprite; break;
                case LampSprite: lamp = renderer.sprite; break;
                case CarSprite: car = renderer.sprite; break;
                case WreckSprite: wreck = renderer.sprite; break;
            }
        }
        Play(true);
    }

    static void Play(bool intro)
    {
        if (IsPlaying) return;
        playing = new GameObject("CctvTape").AddComponent<CctvTape>(); // destroyed when the tape ends
        playing.intro = intro;
    }

    IEnumerator Start()
    {
        if (intro) PlayerControl.Freeze(true);
        Build();
        yield return Footage();
        yield return Close();
    }

    void OnDestroy()
    {
        if (playing == this) playing = null;
    }

    void Update()
    {
        clock += Time.unscaledDeltaTime;
        if ((int)clock != shownSecond)
        {
            shownSecond = (int)clock;
            timestamp.text = System.TimeSpan.FromSeconds(StartClock + shownSecond).ToString(@"hh\:mm\:ss") + " AM";
        }
        rec.enabled = Mathf.Repeat(clock, 1f) < 0.6f;
        grain.uvRect = new Rect(Random.value, Random.value, grain.uvRect.width, grain.uvRect.height); // the grain crawls
        if (!closing && Input.GetKeyDown(KeyCode.Escape))
        {
            StopAllCoroutines();
            StartCoroutine(Close());
        }
    }

    IEnumerator Footage()
    {
        yield return Static(0.4f);                 // the tape starts
        yield return UITween.Wait(1f);             // the empty street
        float carWidth = Width(car, CarHeight);
        float impactX = LampX - carWidth * 0.45f;
        for (float t = 0f; t < DriveSeconds; t += Time.unscaledDeltaTime)
        {
            float p = t / DriveSeconds;
            float swerve = Mathf.Sin(t * 9f) * 10f * p;   // fighting the wheel
            carRect.anchoredPosition = new Vector2(Mathf.Lerp(CarStartX, impactX, p * p), LaneY + swerve); // speeding up, never slowing
            yield return null;
        }

        carRect.anchoredPosition = new Vector2(impactX, LaneY);
        carRect.localRotation = Quaternion.Euler(0, 0, ImpactTilt);
        headlights.enabled = false;
        lampImage.sprite = wreck;
        lampImage.rectTransform.pivot = WreckPivot;
        lampImage.rectTransform.sizeDelta = new Vector2(Width(wreck, LampHeight), LampHeight);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
        {
            feed.anchoredPosition = Random.insideUnitCircle * 14f * (1f - t);   // the pole shakes the camera
            flash.color = new Color(1f, 1f, 1f, 0.6f * (1f - t));
            yield return null;
        }
        feed.anchoredPosition = Vector2.zero;
        flash.color = Color.clear;
        yield return UITween.Wait(2f);
        yield return Static(0.8f);                 // signal lost
    }

    IEnumerator Close()
    {
        closing = true;
        yield return UITween.Fade(group, 0f, 0.4f);
        if (intro)
        {
            PlayerControl.Freeze(false);
            CaseBoard.Pin(Title, Title, car, Replay);
        }
        Destroy(gameObject);
    }

    IEnumerator Static(float seconds)
    {
        grain.color = new Color(1f, 1f, 1f, StaticAlpha);
        yield return UITween.Wait(seconds);
        grain.color = new Color(1f, 1f, 1f, GrainAlpha);
    }

    void Build()
    {
        UIBuild.OverlayCanvas(gameObject, 900, clickable: false); // over all the game's UI, under the scene fade
        group = gameObject.AddComponent<CanvasGroup>();
        UIBuild.Stretch(UIBuild.Panel("Black", transform, Color.black, raycast: false));

        feed = new GameObject("Feed", typeof(RectTransform)).GetComponent<RectTransform>();
        feed.SetParent(transform, false);
        UIBuild.Stretch(feed);
        for (int i = -2; i <= 2; i++)
        {
            Picture("Road", feed, road, new Vector2(i * TileSize, RoadY), new Vector2(TileSize, TileSize), new Vector2(0.5f, 0.5f));
        }
        lampImage = Picture("Lamp", feed, lamp, new Vector2(LampX, CurbY), new Vector2(Width(lamp, LampHeight), LampHeight), new Vector2(0.5f, 0f));

        var carSize = new Vector2(Width(car, CarHeight), CarHeight);
        carRect = Picture("Car", feed, car, new Vector2(CarStartX, LaneY), carSize, new Vector2(0.5f, 0.5f)).rectTransform;
        Picture("TailLight", carRect, RuntimeSprites.Glow, new Vector2(-carSize.x * 0.45f, -carSize.y * 0.09f), Vector2.one * 50f, new Vector2(0.5f, 0.5f))
            .color = new Color(1f, 0.2f, 0.15f, 0.35f);   // dim: the brakes were never touched
        headlights = Picture("Headlights", carRect, RuntimeSprites.Glow, new Vector2(carSize.x * 0.46f, -carSize.y * 0.05f), Vector2.one * 380f, new Vector2(0.5f, 0.5f));
        headlights.color = new Color(1f, 1f, 0.95f, 1f);   // the glare hides the damage until the impact

        flash = UIBuild.Panel("Flash", feed, Color.clear, raycast: false).GetComponent<Image>();
        UIBuild.Stretch(flash.rectTransform);

        if (scanlineTexture == null) scanlineTexture = Scanlines();
        if (grainTexture == null) grainTexture = Grain();
        Overlay("Scanlines", scanlineTexture, new Rect(0f, 0f, 1f, 1080f / 3f));
        grain = Overlay("Grain", grainTexture, new Rect(0f, 0f, 1920f / 256f, 1080f / 256f));
        grain.color = new Color(1f, 1f, 1f, GrainAlpha);

        Label("Camera", "CAM 04   MAIN ST", new Vector2(-560f, 480f), TextAlignmentOptions.Left, UIBuild.Paper);
        rec = Label("Rec", "● REC", new Vector2(560f, 480f), TextAlignmentOptions.Right, new Color(1f, 0.25f, 0.2f));
        timestamp = Label("Time", "", new Vector2(-560f, -480f), TextAlignmentOptions.Left, UIBuild.Paper);
        Label("Skip", "ESC  skip", new Vector2(560f, -480f), TextAlignmentOptions.Right, new Color(1f, 1f, 1f, 0.5f));
    }

    static float Width(Sprite sprite, float height) => height * sprite.rect.width / sprite.rect.height;

    static Image Picture(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, Vector2 pivot)
    {
        var image = UIBuild.Panel(name, parent, Tint, raycast: false).GetComponent<Image>();
        image.sprite = sprite;
        UIBuild.Place(image.rectTransform, position, size);
        image.rectTransform.pivot = pivot;
        return image;
    }

    RawImage Overlay(string name, Texture2D texture, Rect uv)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(transform, false);
        UIBuild.Stretch(go.GetComponent<RectTransform>());
        var image = go.GetComponent<RawImage>();
        image.texture = texture;
        image.uvRect = uv;
        image.raycastTarget = false;
        return image;
    }

    TextMeshProUGUI Label(string name, string value, Vector2 position, TextAlignmentOptions alignment, Color color)
    {
        var text = UIBuild.Text(name, transform, value, 34, color, FontStyles.Bold);
        UIBuild.Place(text.rectTransform, position, new Vector2(700f, 50f));
        text.alignment = alignment;
        return text;
    }

    /// <summary>One dark line every three pixels, repeated down the screen.</summary>
    static Texture2D Scanlines()
    {
        var texture = new Texture2D(1, 3, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.SetPixels32(new[] { new Color32(0, 0, 0, 90), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) });
        texture.Apply();
        return texture;
    }

    /// <summary>Random grey specks; shifted every frame it looks like tape noise.</summary>
    static Texture2D Grain()
    {
        const int size = 256;
        var random = new System.Random(345);
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            byte value = (byte)random.Next(256);
            pixels[i] = new Color32(value, value, value, (byte)random.Next(256));
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
