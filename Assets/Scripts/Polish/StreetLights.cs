using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Night-time lights on the street, added on every scene load without editing any scene:
//   - every street lamp gets a warm halo round its lantern and a pool of light on the ground
//   - the shops in the table below get a big lit sign that flickers now and then
// Lamps are found by their sprite, so new ones placed in any level light up on their own. Shops are found by
// their object's name, since the three garages share one sprite but each has its own sign.
public class StreetLights : MonoBehaviour
{
    const string LampSprite = "StreetLamp_0";
    const float LanternHeight = 0.92f;                // lantern centre, as a fraction up the lamp sprite
    static readonly Color LampColor = new Color(1f, 0.85f, 0.55f);
    const float HaloAlpha = 0.35f;
    const float PoolAlpha = 0.18f;
    const int GroundOrder = 1;                        // above roads and floors (0), under people and props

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
        foreach (var sprite in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sprite.sprite == null) continue;
            if (sprite.sprite.name == LampSprite) AddLampGlow(sprite);
            foreach (var sign in Signs)
            {
                if (sprite.gameObject.name == sign.shop) AddSign(sprite, sign.text, sign.spot, sign.width, sign.color);
            }
        }
        enabled = signs.Count > 0; // only signs need a per-frame update
    }

    void AddLampGlow(SpriteRenderer lamp)
    {
        Bounds b = lamp.bounds;
        float h = b.size.y;
        var lantern = new Vector2(b.center.x, b.min.y + h * LanternHeight);
        var foot = new Vector2(b.center.x, b.min.y);
        RuntimeSprites.Place("LampHalo", transform, RuntimeSprites.Glow, lantern, Vector2.one * h * 0.75f,
            WithAlpha(LampColor, HaloAlpha), lamp.sortingOrder + 1);
        RuntimeSprites.Place("LampPool", transform, RuntimeSprites.Glow, foot, new Vector2(h * 0.9f, h * 0.35f),
            WithAlpha(LampColor, PoolAlpha), GroundOrder);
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
