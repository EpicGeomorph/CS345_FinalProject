using UnityEngine;
using UnityEngine.SceneManagement;

// Slow breathing on the people standing about the levels: each one's sprite grows a touch taller and settles again
// every few seconds, each at their own pace and phase so a crowd never breathes in step.
// People are found by their sprite (the prefixes below), so anyone placed in any level breathes on their own;
// the dead and the detective (who has his walk bob, WalkBob) are left out. Only the scale moves, never the position.
public class IdleBreathing : MonoBehaviour
{
    static readonly string[] PeopleSprites =
    {
        "Civ1_", "Civ2_", "captainimage_", "Mechanic_", "Waiter_", "DeeRat_", "Level3Witness", "AimaMobster_", "SupervisorIdle_",
    };
    const float Depth = 0.012f;            // how much taller at the top of a breath (1.2%)
    const float BreathSeconds = 3.6f;
    const float PaceSpread = 0.15f;        // each person breathes up to 15% faster or slower than that

    Transform[] people;
    Vector3[] restScales;
    float[] rates;                         // radians per second
    float[] phases;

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
        if (FindFirstObjectByType<IdleBreathing>() != null) return;
        new GameObject("IdleBreathing").AddComponent<IdleBreathing>(); // destroyed with the scene
    }

    void Start()
    {
        // Inactive people too: some only appear later in a level (Level2Handler shows Joe or Sal).
        var sprites = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int count = 0;
        foreach (var sprite in sprites)
        {
            if (IsPerson(sprite)) count++;
        }
        enabled = count > 0;
        if (count == 0) return;

        people = new Transform[count];
        restScales = new Vector3[count];
        rates = new float[count];
        phases = new float[count];
        int i = 0;
        foreach (var sprite in sprites)
        {
            if (!IsPerson(sprite)) continue;
            people[i] = sprite.transform;
            restScales[i] = sprite.transform.localScale;
            rates[i] = 2f * Mathf.PI / BreathSeconds * Random.Range(1f - PaceSpread, 1f + PaceSpread);
            phases[i] = Random.Range(0f, 2f * Mathf.PI);
            i++;
        }
    }

    static bool IsPerson(SpriteRenderer renderer)
    {
        if (renderer.sprite == null) return false;
        foreach (var prefix in PeopleSprites)
        {
            if (renderer.sprite.name.StartsWith(prefix, System.StringComparison.Ordinal)) return true;
        }
        return false;
    }

    void Update()
    {
        float now = Time.time;
        for (int i = 0; i < people.Length; i++)
        {
            if (people[i] == null) continue; // destroyed by the level
            Vector3 rest = restScales[i];
            float breath = 0.5f - 0.5f * Mathf.Cos(now * rates[i] + phases[i]);
            people[i].localScale = new Vector3(rest.x, rest.y * (1f + Depth * breath), rest.z);
        }
    }
}
