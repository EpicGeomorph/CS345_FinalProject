using UnityEngine;
using UnityEngine.SceneManagement;

// The aftermath of the crash in Level 1, added without editing the scene:
//   - smoke curling up from the crashed car's bonnet
//   - its hazard lights still blinking
//   - the lamp post it hit, sputtering on and off
// The car and the lamp post are found by their sprites, so the effects follow them wherever they're placed.
public class CrashSite : MonoBehaviour
{
    const string CarSprite = "CrashedCar_0";
    const string LampSprite = "WreckedLampPost_0";

    // Spots as 0-1 across and up a sprite, so they turn and scale with it.
    static readonly Vector2 Bonnet = new Vector2(0.9f, 0.42f);
    static readonly Vector2[] HazardSpots = { new Vector2(0.9f, 0.4f), new Vector2(0.03f, 0.3f) };
    static readonly Vector2 Lantern = new Vector2(0.12f, 0.92f);

    const int PuffCount = 12;
    const float PuffSeconds = 3.5f;                   // how long one puff takes to rise and fade away
    const float PuffRise = 2.6f;                      // world units
    const float PuffStartSize = 0.4f, PuffEndSize = 2.2f;
    const float Wind = 0.8f;                          // sideways drift over a puff's life
    const float Spread = 0.9f;                        // how far a puff can stray from the plume's middle
    static readonly Color Smoke = new Color(0.78f, 0.78f, 0.8f, 0.24f);

    const float BlinkSeconds = 0.5f;
    const float HazardSize = 1.2f;
    static readonly Color HazardColor = new Color(1f, 0.6f, 0.15f, 1f);

    const float LanternSize = 2.4f;
    const float BuzzSpeed = 9f;                       // how fast the broken lamp sputters
    static readonly Color LampColor = new Color(1f, 0.85f, 0.55f, 0.4f);

    SpriteRenderer[] puffs;
    float[] puffSway;
    Vector2 smokeOrigin;
    SpriteRenderer[] hazards;
    SpriteRenderer lantern;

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
        if (FindFirstObjectByType<CrashSite>() != null) return;
        new GameObject("CrashSite").AddComponent<CrashSite>(); // destroyed with the scene
    }

    void Start()
    {
        foreach (var sprite in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sprite.sprite == null) continue;
            if (sprite.sprite.name == CarSprite && puffs == null) AddCarEffects(sprite);
            if (sprite.sprite.name == LampSprite && lantern == null)
            {
                lantern = RuntimeSprites.Place("BrokenLantern", transform, RuntimeSprites.Glow, SpotOn(sprite, Lantern),
                    Vector2.one * LanternSize, LampColor, sprite.sortingOrder + 1);
            }
        }
        if (puffs == null && lantern == null) Destroy(gameObject); // no crash in this scene
    }

    void AddCarEffects(SpriteRenderer car)
    {
        int order = car.sortingOrder + 1;
        smokeOrigin = SpotOn(car, Bonnet);
        puffs = new SpriteRenderer[PuffCount];
        puffSway = new float[PuffCount];
        for (int i = 0; i < PuffCount; i++)
        {
            puffs[i] = RuntimeSprites.Place("Smoke", transform, RuntimeSprites.Glow, smokeOrigin, Vector2.zero, Smoke, order);
            puffSway[i] = Random.Range(-Spread, Spread);
        }
        hazards = new SpriteRenderer[HazardSpots.Length];
        for (int i = 0; i < HazardSpots.Length; i++)
        {
            hazards[i] = RuntimeSprites.Place("Hazard", transform, RuntimeSprites.Glow, SpotOn(car, HazardSpots[i]),
                Vector2.one * HazardSize, HazardColor, order);
        }
    }

    void Update()
    {
        if (puffs != null)
        {
            // Each puff is a fixed step through the same rise-and-fade cycle, so the plume never repeats in step.
            for (int i = 0; i < PuffCount; i++)
            {
                float t = Mathf.Repeat(Time.time / PuffSeconds + (float)i / PuffCount, 1f);
                var puff = puffs[i];
                float rise = 1f - (1f - t) * (1f - t);   // quick off the engine, slowing as it cools
                puff.transform.position = smokeOrigin + new Vector2(Wind * t * t + puffSway[i] * t, PuffRise * rise);
                puff.transform.localScale = Vector3.one * Mathf.Lerp(PuffStartSize, PuffEndSize, t);
                puff.color = new Color(Smoke.r, Smoke.g, Smoke.b, Smoke.a * Mathf.Sin(t * Mathf.PI));
            }
            bool blinkOn = Mathf.Repeat(Time.time, BlinkSeconds * 2f) < BlinkSeconds;
            foreach (var hazard in hazards) hazard.enabled = blinkOn;
        }
        if (lantern != null) lantern.enabled = Mathf.PerlinNoise(Time.time * BuzzSpeed, 0f) > 0.4f;
    }

    static Vector2 SpotOn(SpriteRenderer renderer, Vector2 spot)
    {
        Bounds b = renderer.sprite.bounds;
        return renderer.transform.TransformPoint(new Vector2(b.min.x + b.size.x * spot.x, b.min.y + b.size.y * spot.y));
    }
}
