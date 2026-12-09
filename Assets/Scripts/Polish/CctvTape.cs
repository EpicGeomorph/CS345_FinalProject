using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Security-camera footage of the crash. It plays as Chapter 1 opens, then is pinned to the case board,
// where clicking it plays the tape again. The footage is rebuilt from the game's own sprites (road,
// street lamp, the car, the wrecked lamp post) behind a grainy CCTV overlay, so no video file is needed.
// Every chapter's street has the road and the lamp; the car and the wreck come from Resources, so the tape
// also plays in a chapter started from the main menu, where Chapter 1's street was never loaded.
// The headlight glare hides the car's damage until the impact, and its tail lights stay dim the whole
// way: the driver never braked.
// The tape is heard too: it clunks into the deck, hisses and hums under the picture, and the car's engine climbs
// from far off until its tyres scream through the swerve and it hits the post; static fills the gaps where the
// picture is snow.
// On a replay, Space pauses the tape and its sounds. Paused while the wreck sits under the lamp, E enhances the
// frame to show the car's real plate, which is pinned to the board: the plate on the wreck was swapped after the crash.
public class CctvTape : MonoBehaviour
{
    const string IntroScene = "Level_1";
    const string RoadSprite = "RoadStraight_0";
    const string LampSprite = "StreetLamp_0";
    const string CarSheet = "Sprites/CrashedCar";          // in Resources
    const string CarSprite = "CrashedCar_0";
    const string WreckSheet = "Sprites/WreckedLampPost";   // in Resources
    const string WreckSprite = "WreckedLampPost_0";
    public const string Title = "CCTV Tape";      // also the tape's key on the case board
    public const string PlateStill = "PlateStill"; // the enhanced plate's key on the case board
    const string Plate = "4KL 792";                // the car's real plate
    const string Date = "NOV 14";
    const string Source = "Main St. camera, " + Date;   // the tape's and the plate's detail on the case board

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
    const float ScreechSeconds = 1.1f;                                  // the tyres scream for the end of the drive, until the impact
    const float GrainAlpha = 0.14f, StaticAlpha = 0.85f;
    const float StartClock = 2 * 3600 + 13 * 60 + 38;                  // 02:13:38 AM, the night of the crash
    const float BlinkSeconds = 1f;                                      // REC shows this long, then hides as long
    const float CloseFlashAlpha = 0.3f;
    const float CloseFlashSeconds = 0.12f;

    // The HUD, after Design/UI_Spec.md 4.13: Oswald like a camera's caption, with key hints as keycaps.
    const int SortingOrder = 85;                                        // over the case board and the toast, under the ending (90) and the scene fade (100)
    const float HudFontSize = 28f;
    const float HudSpacing = 8f;
    const float HudAlpha = 0.9f;
    static readonly Vector2 HudSize = new Vector2(700f, 50f);
    const float HudMarginX = 50f;                                       // from the side of the screen to a HUD line's outer end
    const float HudMarginY = 60f;                                       // from the top or bottom of the screen to a HUD line's middle
    static readonly Vector2 PauseNotePosition = new Vector2(0f, 400f);
    const float RecDotSize = 20f;
    const float RecDotGap = 12f;
    const float HintFontSize = 20f;
    const float HintSpacing = 8f;
    static readonly Vector2 HintBox = new Vector2(240f, 32f);
    static readonly Vector2 KeySize = new Vector2(56f, 32f);
    static readonly Vector2 WideKeySize = new Vector2(80f, 32f);
    const float KeyFontSize = 18f;
    const float KeyGap = 10f;                                           // from a keycap to its word
    const float HintGap = 36f;                                          // between one hint and the next

    static Sprite road, lamp, car, wreck;
    static Texture2D scanlineTexture, grainTexture;
    static CctvTape playing;

    bool intro;            // the first showing freezes the player and pins the tape to the board afterwards
    bool closing;
    bool paused;
    bool readable;         // the wreck is under the lamp, so a paused frame shows the plate
    float clock;
    int shownSecond = -1;  // the clock text is only rebuilt when the second changes
    CanvasGroup group;
    RectTransform feed;
    RectTransform carRect;
    Image lampImage;
    Image headlights;
    Image flash;
    RawImage grain;
    RectTransform enhanced;
    GameObject rec;
    TextMeshProUGUI timestamp;
    TextMeshProUGUI pauseNote;
    AudioSource bed;       // hiss and hum the whole time, fading with the picture
    float bedVolume;
    AudioSource engine;
    AudioSource screech;
    AudioSource crash;
    AudioSource snow;
    AudioSource[] footageSounds;   // the sounds that hold with the frame while the tape is paused

    public static bool IsPlaying => playing != null;

    static Sprite Car => car != null ? car : car = UIBuild.SheetSprite(CarSheet, CarSprite);

    static Sprite Wreck => wreck != null ? wreck : wreck = UIBuild.SheetSprite(WreckSheet, WreckSprite);

    float Step => paused ? 0f : Time.unscaledDeltaTime;   // the tape's own clock, which stops while paused

    /// <summary>Plays the tape again (the case board's CCTV card calls this).</summary>
    public static void Replay() => Play(false);

    /// <summary>Pins the tape to the case board, where its PLAY button plays it again. Chapter: as for CaseBoard.Pin.</summary>
    public static void PinTape(string chapter = null) => CaseBoard.Pin(Title, Title, Car, Source, Replay, chapter);

    /// <summary>Pins the enhanced plate to the case board. Chapter: as for CaseBoard.Pin.</summary>
    public static void PinPlate(string chapter = null) => CaseBoard.Pin(PlateStill, "Plate " + Plate, Car, Source, null, chapter);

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
        foreach (var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (renderer.sprite == null) continue;
            switch (renderer.sprite.name)
            {
                case RoadSprite: road = renderer.sprite; break;
                case LampSprite: lamp = renderer.sprite; break;
            }
        }
        if (scene.name == IntroScene) Play(true);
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
        BuildSounds();
        Sfx.Play(Sfx.Cue.TapeInsert);
        bed.Play();
        yield return Footage();
        yield return Close();
    }

    void OnDestroy()
    {
        if (playing == this) playing = null;
    }

    void Update()
    {
        bed.volume = bedVolume * group.alpha;
        clock += Step;
        if ((int)clock != shownSecond)
        {
            shownSecond = (int)clock;
            timestamp.text = Date + "   " + System.TimeSpan.FromSeconds(StartClock + shownSecond).ToString(@"hh\:mm\:ss") + " AM";
        }
        rec.SetActive(!paused && Mathf.Repeat(clock, 2f * BlinkSeconds) < BlinkSeconds);
        grain.uvRect = new Rect(Random.value, Random.value, grain.uvRect.width, grain.uvRect.height); // the grain crawls
        if (closing) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            StopAllCoroutines();
            StartCoroutine(Close());
        }
        else if (!intro && Input.GetKeyDown(KeyCode.Space))
        {
            SetPaused(!paused);
        }
        else if (paused && readable && Input.GetKeyDown(KeyCode.E))
        {
            Enhance();
        }
    }

    void SetPaused(bool value)
    {
        paused = value;
        pauseNote.enabled = paused;
        pauseNote.text = readable ? "PAUSED      E  ENHANCE" : "PAUSED      TOO DARK TO READ THE PLATE";
        enhanced.gameObject.SetActive(false);
        foreach (var sound in footageSounds)
        {
            if (paused) sound.Pause();
            else sound.UnPause();
        }
    }

    void Enhance()
    {
        enhanced.gameObject.SetActive(true);
        pauseNote.text = "PAUSED      SPACE  RESUME";
        PinPlate();
    }

    /// <summary>Waits on the tape's own clock, so a pause holds the frame.</summary>
    IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Step) yield return null;
    }

    IEnumerator Footage()
    {
        yield return Static(0.4f);                 // the tape starts
        yield return Wait(1f);                     // the empty street
        float carWidth = Width(Car, CarHeight);
        float impactX = LampX - carWidth * 0.45f;
        bool skidding = false;
        engine.Play();
        for (float t = 0f; t < DriveSeconds; t += Step)
        {
            if (!skidding && t >= DriveSeconds - ScreechSeconds)
            {
                skidding = true;
                screech.Play();
            }
            float p = t / DriveSeconds;
            float swerve = Mathf.Sin(t * 9f) * 10f * p;   // fighting the wheel
            carRect.anchoredPosition = new Vector2(Mathf.Lerp(CarStartX, impactX, p * p), LaneY + swerve); // speeding up, never slowing
            yield return null;
        }

        carRect.anchoredPosition = new Vector2(impactX, LaneY);
        carRect.localRotation = Quaternion.Euler(0, 0, ImpactTilt);
        headlights.enabled = false;
        engine.Stop();
        screech.Stop();
        crash.Play();
        lampImage.sprite = Wreck;
        lampImage.rectTransform.pivot = WreckPivot;
        lampImage.rectTransform.sizeDelta = new Vector2(Width(Wreck, LampHeight), LampHeight);
        readable = true;                           // the wreck sits under the lamp, headlights out
        for (float t = 0f; t < 1f; t += Step / 0.35f)
        {
            feed.anchoredPosition = Random.insideUnitCircle * 14f * (1f - t);   // the pole shakes the camera
            flash.color = new Color(1f, 1f, 1f, 0.6f * (1f - t));
            yield return null;
        }
        feed.anchoredPosition = Vector2.zero;
        flash.color = Color.clear;
        yield return Wait(2f);
        readable = false;
        yield return Static(0.8f);                 // signal lost
    }

    IEnumerator Close()
    {
        closing = true;
        foreach (var sound in footageSounds) sound.Stop();   // a skipped tape cuts off mid-drive; the hiss fades with the picture
        enhanced.gameObject.SetActive(false);   // its 80% black sits over the feed and would swallow the flash
        yield return UITween.Run(CloseFlashSeconds, t => t, k => flash.color = UIBuild.WithAlpha(UIBuild.Paper, CloseFlashAlpha * (1f - k)));
        yield return UITween.Fade(group, 0f, 0.4f);
        if (intro)
        {
            PlayerControl.Freeze(false);
            PinTape();
        }
        Destroy(gameObject);
    }

    IEnumerator Static(float seconds)
    {
        grain.color = new Color(1f, 1f, 1f, StaticAlpha);
        snow.Play();
        yield return Wait(seconds);
        snow.Stop();
        grain.color = new Color(1f, 1f, 1f, GrainAlpha);
    }

    void Build()
    {
        // The black takes the pointer, so a replay over the case board can't place a clue on it unseen.
        UIBuild.OverlayCanvas(gameObject, SortingOrder, clickable: true);
        group = gameObject.AddComponent<CanvasGroup>();
        UIBuild.Stretch(UIBuild.Panel("Black", transform, Color.black));

        feed = new GameObject("Feed", typeof(RectTransform)).GetComponent<RectTransform>();
        feed.SetParent(transform, false);
        UIBuild.Stretch(feed);
        for (int i = -2; i <= 2; i++)
        {
            Picture("Road", feed, road, new Vector2(i * TileSize, RoadY), new Vector2(TileSize, TileSize), new Vector2(0.5f, 0.5f));
        }
        lampImage = Picture("Lamp", feed, lamp, new Vector2(LampX, CurbY), new Vector2(Width(lamp, LampHeight), LampHeight), new Vector2(0.5f, 0f));

        var carSize = new Vector2(Width(Car, CarHeight), CarHeight);
        carRect = Picture("Car", feed, Car, new Vector2(CarStartX, LaneY), carSize, new Vector2(0.5f, 0.5f)).rectTransform;
        Picture("TailLight", carRect, RuntimeSprites.Glow, new Vector2(-carSize.x * 0.45f, -carSize.y * 0.09f), Vector2.one * 50f, new Vector2(0.5f, 0.5f))
            .color = new Color(1f, 0.2f, 0.15f, 0.35f);   // dim: the brakes were never touched
        Picture("Plate", carRect, null, new Vector2(-carSize.x * 0.46f, -carSize.y * 0.14f), new Vector2(22f, 11f), new Vector2(0.5f, 0.5f)); // too small to read
        headlights = Picture("Headlights", carRect, RuntimeSprites.Glow, new Vector2(carSize.x * 0.46f, -carSize.y * 0.05f), Vector2.one * 380f, new Vector2(0.5f, 0.5f));
        headlights.color = new Color(1f, 1f, 0.95f, 1f);   // the glare hides the damage until the impact

        flash = UIBuild.Panel("Flash", feed, Color.clear, raycast: false).GetComponent<Image>();
        UIBuild.Stretch(flash.rectTransform);
        BuildEnhanced();

        if (scanlineTexture == null) scanlineTexture = Scanlines();
        if (grainTexture == null) grainTexture = Grain();
        Overlay("Scanlines", scanlineTexture, new Rect(0f, 0f, 1f, 1080f / 3f));
        grain = Overlay("Grain", grainTexture, new Rect(0f, 0f, 1920f / 256f, 1080f / 256f));
        grain.color = new Color(1f, 1f, 1f, GrainAlpha);

        InCorner(Label("Camera", "CAM 04   MAIN ST", TextAlignmentOptions.Left), new Vector2(0f, 1f));
        rec = BuildRec();
        timestamp = InCorner(Label("Time", "", TextAlignmentOptions.Left), Vector2.zero);
        if (intro) Hints(("ESC", "SKIP"));
        else Hints(("SPACE", "PAUSE"), ("ESC", "CLOSE"));
        pauseNote = Label("Paused", "", TextAlignmentOptions.Center);
        pauseNote.rectTransform.anchoredPosition = PauseNotePosition;
        pauseNote.enabled = false;
    }

    void BuildSounds()
    {
        bed = Sfx.Source(gameObject, Sfx.Cue.TapeBed, loop: true);
        bedVolume = bed.volume;
        engine = Sfx.Source(gameObject, Sfx.Cue.TapeEngine, loop: false);
        screech = Sfx.Source(gameObject, Sfx.Cue.TapeScreech, loop: false);
        crash = Sfx.Source(gameObject, Sfx.Cue.TapeCrash, loop: false);
        snow = Sfx.Source(gameObject, Sfx.Cue.TapeStatic, loop: true);
        footageSounds = new[] { engine, screech, crash, snow };
    }

    /// <summary>REC in the top-right corner behind an oxblood dot, the one red thing on the HUD; it blinks while the tape runs.</summary>
    GameObject BuildRec()
    {
        var label = InCorner(Label("Rec", "REC", TextAlignmentOptions.Right), Vector2.one);
        var dot = UIBuild.Panel("Dot", label.rectTransform, UIBuild.Oxblood, raycast: false);
        dot.GetComponent<Image>().sprite = UITextures.Dot;
        dot.anchorMin = dot.anchorMax = dot.pivot = new Vector2(1f, 0.5f);
        dot.anchoredPosition = new Vector2(-(label.preferredWidth + RecDotGap), 0f);
        dot.sizeDelta = Vector2.one * RecDotSize;
        return label.gameObject;
    }

    /// <summary>The key hints along the bottom-right, each a keycap and its word, laid out from the right edge leftwards.</summary>
    void Hints(params (string key, string word)[] hints)
    {
        float right = -HudMarginX;
        for (int i = hints.Length - 1; i >= 0; i--)
        {
            var word = UIBuild.Text(hints[i].word, transform, hints[i].word, UIBuild.Fonts.Label, HintFontSize, UIBuild.Graphite, HintSpacing);
            word.alignment = TextAlignmentOptions.Right;
            word.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceRightEdge(word.rectTransform, right, HintBox);
            right -= word.preferredWidth + KeyGap;

            var keySize = hints[i].key.Length > 3 ? WideKeySize : KeySize;
            var key = UIBuild.KeyChip(hints[i].key, transform, keySize, KeyFontSize, UIBuild.Soot, UIBuild.Paper);
            UIBuild.Border(key, UIBuild.Graphite, 1f);   // Soot alone barely shows on the dark footage
            PlaceRightEdge(key, right, keySize);
            right -= keySize.x + HintGap;
        }
    }

    /// <summary>Places a hint by its right edge, measured from the bottom-right corner like the other HUD corners.</summary>
    static void PlaceRightEdge(RectTransform rect, float right, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(right, HudMarginY);
        rect.sizeDelta = size;
    }

    /// <summary>The enhanced frame: the car's rear plate blown up, hidden until E is pressed on a paused frame.</summary>
    void BuildEnhanced()
    {
        enhanced = UIBuild.Panel("Enhanced", transform, new Color(0f, 0f, 0f, 0.8f), raycast: false);
        UIBuild.Stretch(enhanced);
        var plate = UIBuild.Panel("Plate", enhanced, Tint, raycast: false);
        UIBuild.Place(plate, new Vector2(0f, -20f), new Vector2(620f, 230f));
        UIBuild.Border(plate, Color.black, 10f);
        UIBuild.Stretch(UIBuild.Text("Number", plate, Plate, 130, Color.black, FontStyles.Bold).rectTransform);
        var label = UIBuild.Text("Label", enhanced, "ENHANCED  ×8   REAR PLATE", 34, UIBuild.Paper, FontStyles.Bold);
        UIBuild.Place(label.rectTransform, new Vector2(0f, 160f), new Vector2(900f, 50f));
        enhanced.gameObject.SetActive(false);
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

    TextMeshProUGUI Label(string name, string value, TextAlignmentOptions alignment)
    {
        var text = UIBuild.Text(name, transform, value, UIBuild.Fonts.Label, HudFontSize, UIBuild.WithAlpha(UIBuild.Paper, HudAlpha), HudSpacing);
        UIBuild.Place(text.rectTransform, Vector2.zero, HudSize);
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    /// <summary>Anchors a HUD box to a screen corner (0 or 1 on each axis) as far in from its edges as at 1920x1080,
    /// so a 4:3 or ultrawide screen never pushes it off.</summary>
    static TextMeshProUGUI InCorner(TextMeshProUGUI text, Vector2 corner)
    {
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = corner;
        var inward = Vector2.one - 2f * corner;   // +1 away from a left or bottom edge, -1 away from a right or top one
        rect.anchoredPosition = Vector2.Scale(inward, new Vector2(HudMarginX + HudSize.x / 2f, HudMarginY));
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
