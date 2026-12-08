using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Night-time lights on the street, added on every scene load without editing any scene:
//   - every street lamp gets a warm halo round its lantern and a real 2D light pooling round its foot
//   - the lit (yellow) windows of the apartment blocks spill a soft warm 2D light onto the wall round them
//   - the scene's global 2D light is turned down a little (or added, if the scene has none), so the pools read
//   - the shops in the table below get a big lit sign that flickers now and then
// Lamps and blocks are found by their sprite, so new ones placed in any level light up on their own. Shops are
// found by their object's name, since the three garages share one sprite but each has its own sign.
// Every sprite in the levels uses the lit sprite material, so the 2D lights reach the people standing in them; text
// (signs, menus) is never lit, so it stays as readable as before.
public class StreetLights : MonoBehaviour
{
    const float NightLight = 0.75f;                   // the global 2D light's intensity (1 = the art's own brightness)

    const string LampSprite = "StreetLamp_0";
    const float LanternHeight = 0.92f;                // lantern centre, as a fraction up the lamp sprite
    static readonly Color LampColor = new Color(1f, 0.85f, 0.55f);
    const float HaloAlpha = 0.35f;
    const float PoolRadius = 0.55f;                   // as a fraction of the lamp's height
    const float PoolIntensity = 0.7f;
    const float LightFalloff = 0.6f;                  // Light2D falloff: higher fades out sooner from the middle

    // The four apartment blocks share one drawing; these are its lit windows' centres, 0-1 across and up the sprite.
    static readonly string[] Blocks = { "BlueBuilding_0", "GreenBuilding_0", "PurpleBuilding_0", "RedBuilding_0" };
    static readonly Vector2[] LitWindows =
    {
        new Vector2(0.854f, 0.805f), new Vector2(0.137f, 0.723f), new Vector2(0.601f, 0.718f), new Vector2(0.400f, 0.633f),
        new Vector2(0.863f, 0.547f), new Vector2(0.397f, 0.352f), new Vector2(0.610f, 0.263f), new Vector2(0.840f, 0.262f),
        new Vector2(0.842f, 0.185f), new Vector2(0.377f, 0.099f),
    };
    static readonly Color WindowColor = new Color(1f, 0.78f, 0.45f);
    const float WindowRadius = 0.14f;                 // as a fraction of the block's width
    const float WindowIntensity = 0.5f;

    // Shop object, sign text, sign centre (0-1 across and up the sprite), sign width (fraction of the shop), colour.
    // Signs hang just above the doors: the camera only shows the bottom third of a shop from the street.
    static readonly (string shop, string text, Vector2 spot, float width, Color color)[] Signs =
    {
        ("MechanicStore_0", "JOE'S MECHANIC SHOP", new Vector2(0.69f, 0.31f), 0.56f, new Color(0.65f, 0.9f, 1f)),
        ("SalsGarage", "SAL'S GARAGE", new Vector2(0.69f, 0.31f), 0.56f, new Color(1f, 0.45f, 0.4f)),
        ("MurphysGarage", "MURPHY'S MOTOR REPAIR", new Vector2(0.69f, 0.31f), 0.56f, new Color(0.6f, 1f, 0.6f)),
        ("Restaurant_0", "RESTAURANT", new Vector2(0.5f, 0.34f), 0.5f, new Color(1f, 0.72f, 0.45f)),
    };
    const float SignAspect = 0.18f;                   // height / width
    static readonly Color SignBoard = new Color(0.06f, 0.06f, 0.08f, 0.92f);
    const float SignHaloAlpha = 0.3f;
    const float DimAlpha = 0.3f;                      // how far a sign drops when it flickers

    class Sign
    {
        public TextMeshPro text;
        public SpriteRenderer halo;
        public bool lit = true;
        public float timer;
    }

    readonly List<Sign> signs = new List<Sign>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Spawn();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Spawn();
    }

    static void Spawn()
    {
        if (FindFirstObjectByType<StreetLights>() != null) return;
        new GameObject("StreetLights").AddComponent<StreetLights>(); // destroyed with the scene
    }

    void Start()
    {
        bool lit = false;
        foreach (var sprite in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sprite.sprite == null) continue;
            string spriteName = sprite.sprite.name;
            if (spriteName == LampSprite)
            {
                AddLamp(sprite);
                lit = true;
            }
            if (System.Array.IndexOf(Blocks, spriteName) >= 0)
            {
                AddWindowGlows(sprite);
                lit = true;
            }
            foreach (var sign in Signs)
            {
                if (sprite.gameObject.name == sign.shop) AddSign(sprite, sign.text, sign.spot, sign.width, sign.color);
            }
        }
        if (lit) SetNightLight();
        enabled = signs.Count > 0; // only signs need a per-frame update
    }

    void AddLamp(SpriteRenderer lamp)
    {
        Bounds b = lamp.bounds;
        float h = b.size.y;
        var lantern = new Vector2(b.center.x, b.min.y + h * LanternHeight);
        var foot = new Vector2(b.center.x, b.min.y);
        RuntimeSprites.Place("LampHalo", transform, RuntimeSprites.Glow, lantern, Vector2.one * h * 0.75f,
            WithAlpha(LampColor, HaloAlpha), lamp.sortingOrder + 1);
        AddLight("LampPool", foot, h * PoolRadius, LampColor, PoolIntensity);
    }

    void AddWindowGlows(SpriteRenderer block)
    {
        Bounds b = block.bounds;
        float radius = b.size.x * WindowRadius;
        foreach (var window in LitWindows)
        {
            float across = block.flipX ? 1f - window.x : window.x;
            var centre = new Vector2(b.min.x + b.size.x * across, b.min.y + b.size.y * window.y);
            AddLight("WindowGlow", centre, radius, WindowColor, WindowIntensity);
        }
    }

    void AddLight(string name, Vector2 position, float radius, Color color, float intensity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = position;
        var light = go.AddComponent<Light2D>();   // a point light, on every sorting layer
        light.pointLightOuterRadius = radius;
        light.pointLightInnerRadius = 0f;
        light.falloffIntensity = LightFalloff;
        light.color = color;
        light.intensity = intensity;
    }

    /// <summary>Turns the scene's global 2D light down to NightLight, adding one if the scene has none.</summary>
    void SetNightLight()
    {
        bool found = false;
        foreach (var light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
        {
            if (light.lightType != Light2D.LightType.Global) continue;
            light.intensity = NightLight;
            found = true;
        }
        if (found) return;

        // Without any 2D light the renderer draws sprites unlit at full brightness; once the pools above exist it
        // lights them, and everything outside the pools would go black without a global light.
        var go = new GameObject("NightLight");
        go.transform.SetParent(transform, false);
        var night = go.AddComponent<Light2D>();
        night.lightType = Light2D.LightType.Global;
        night.intensity = NightLight;
    }

    void AddSign(SpriteRenderer shop, string label, Vector2 spot, float widthFraction, Color color)
    {
        Bounds b = shop.bounds;
        var size = new Vector2(b.size.x * widthFraction, b.size.x * widthFraction * SignAspect);
        var centre = new Vector2(b.min.x + b.size.x * spot.x, b.min.y + b.size.y * spot.y);
        int order = shop.sortingOrder;

        var halo = RuntimeSprites.Place("SignHalo", transform, RuntimeSprites.Glow, centre, new Vector2(size.x * 1.4f, size.y * 3f),
            WithAlpha(color, SignHaloAlpha), order + 1);
        RuntimeSprites.Place("SignBoard", transform, RuntimeSprites.Square, centre, size, SignBoard, order + 2);

        var text = new GameObject("SignText").AddComponent<TextMeshPro>();
        text.transform.SetParent(transform, false);
        text.transform.position = centre;
        text.rectTransform.sizeDelta = size * 0.86f;
        text.text = label;
        text.color = color;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 8;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = 0.5f;
        text.fontSizeMax = 40f;
        text.sortingOrder = order + 3;

        signs.Add(new Sign { text = text, halo = halo, timer = Random.Range(1f, 5f) });
    }

    void Update()
    {
        // Each sign stays lit for a few seconds, then blinks dim for a split second, like old neon.
        foreach (var sign in signs)
        {
            sign.timer -= Time.deltaTime;
            if (sign.timer > 0f) continue;
            sign.lit = !sign.lit;
            sign.timer = sign.lit ? Random.Range(1.5f, 6f) : Random.Range(0.04f, 0.14f);
            float brightness = sign.lit ? 1f : DimAlpha;
            sign.text.alpha = brightness;
            sign.halo.color = WithAlpha(sign.halo.color, SignHaloAlpha * brightness);
        }
    }

    static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
