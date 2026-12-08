using UnityEngine;
using UnityEngine.SceneManagement;

// A thin night fog lying on the streets and drifting slowly along them, added on every scene load without editing any scene.
// Two layers of soft, stretched wisps (a big slow one and a smaller, quicker one) sit just over the ground: in front of
// the roads, behind everyone and everything standing on them. Each layer is one tiled sprite that follows the camera
// in whole tiles while its pattern drifts, so the fog stays put in the world and costs one draw call a layer.
// Fog only shows out on the streets: the interiors sit far from the roads, so it thins away as the camera goes
// through a door, and comes back on the way out. It is lit like the street, so it glows under the lamps.
public class GroundFog : MonoBehaviour
{
    static readonly string[] RoadSprites = { "RoadStraight_0", "RoadTurn_0", "StreetStraight_0", "StreetTurn_0" };
    const float OutdoorMargin = 6f;                 // world units round the roads that still count as outdoors
    const float FadeSeconds = 0.6f;                 // thinning away indoors, and back
    const float Lift = 0.05f;                       // towards the camera, so it draws over roads on the same sorting order

    const int TextureWidth = 128, TextureHeight = 64;
    const int Octaves = 4;
    const float WispLow = 0.42f, WispHigh = 0.82f;  // noise below Low is clear air; above High, the thickest fog
    const float PixelsPerUnit = 32f;
    static readonly Color FogColor = new Color(0.78f, 0.8f, 0.86f);

    // Tile size in world units, drift in world units per second, and opacity at the thickest.
    static readonly Vector2 FarTile = new Vector2(28f, 7f), FarDrift = new Vector2(0.25f, 0.02f);
    const float FarAlpha = 0.16f;
    static readonly Vector2 NearTile = new Vector2(16f, 4.5f), NearDrift = new Vector2(0.45f, -0.03f);
    const float NearAlpha = 0.11f;

    static Sprite wisps;

    class Layer
    {
        public SpriteRenderer renderer;
        public Vector2 tile;
        public Vector2 drift;
        public Vector2 offset;
        public float alpha;
        public Vector2Int tiles;
    }

    Camera cam;
    Bounds outdoors;
    float presence;
    Layer far;
    Layer near;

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
        if (FindFirstObjectByType<GroundFog>() != null) return;
        new GameObject("GroundFog").AddComponent<GroundFog>(); // destroyed with the scene
    }

    void Start()
    {
        cam = Camera.main;
        bool anyRoad = false;
        int groundOrder = 0;
        foreach (var sprite in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sprite.sprite == null || System.Array.IndexOf(RoadSprites, sprite.sprite.name) < 0) continue;
            if (anyRoad) outdoors.Encapsulate(sprite.bounds);
            else outdoors = sprite.bounds;
            anyRoad = true;
            groundOrder = Mathf.Max(groundOrder, sprite.sortingOrder);
        }
        if (!anyRoad || cam == null)
        {
            enabled = false; // no streets here (the main menu)
            return;
        }
        outdoors.Expand(OutdoorMargin * 2f);

        if (wisps == null) wisps = BuildWisps();
        far = MakeLayer("FarFog", FarTile, FarDrift, FarAlpha, groundOrder);
        near = MakeLayer("NearFog", NearTile, NearDrift, NearAlpha, groundOrder);
    }

    Layer MakeLayer(string name, Vector2 tile, Vector2 drift, float alpha, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        Vector2 native = wisps.bounds.size;
        go.transform.localScale = new Vector3(tile.x / native.x, tile.y / native.y, 1f);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = wisps;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.sortingOrder = order;
        renderer.enabled = false;
        return new Layer { renderer = renderer, tile = tile, drift = drift, alpha = alpha };
    }

    void LateUpdate()
    {
        Vector2 eye = cam.transform.position;
        bool outside = outdoors.Contains(new Vector3(eye.x, eye.y, outdoors.center.z));
        presence = Mathf.MoveTowards(presence, outside ? 1f : 0f, Time.deltaTime / FadeSeconds);

        float viewHeight = cam.orthographicSize * 2f;
        var view = new Vector2(viewHeight * cam.aspect, viewHeight);
        Follow(far, eye, view);
        Follow(near, eye, view);
    }

    /// <summary>Drifts a layer's pattern and moves the layer in whole tiles, so it always covers the view.</summary>
    void Follow(Layer layer, Vector2 eye, Vector2 view)
    {
        bool shown = presence > 0f;
        layer.renderer.enabled = shown;
        if (!shown) return;

        layer.offset.x = Mathf.Repeat(layer.offset.x + layer.drift.x * Time.deltaTime, layer.tile.x);
        layer.offset.y = Mathf.Repeat(layer.offset.y + layer.drift.y * Time.deltaTime, layer.tile.y);

        // The bottom-left corner lands on the drifting grid, a tile or two beyond the view's own corner.
        Vector2 reach = eye - view / 2f - layer.tile;
        var corner = new Vector2(
            reach.x - Mathf.Repeat(reach.x - layer.offset.x, layer.tile.x),
            reach.y - Mathf.Repeat(reach.y - layer.offset.y, layer.tile.y));
        layer.renderer.transform.position = new Vector3(corner.x, corner.y, -Lift);

        var tiles = new Vector2Int(
            Mathf.CeilToInt(view.x / layer.tile.x) + 2,
            Mathf.CeilToInt(view.y / layer.tile.y) + 2);
        if (tiles != layer.tiles)
        {
            layer.tiles = tiles;
            layer.renderer.size = Vector2.Scale(wisps.bounds.size, tiles); // whole tiles, so the pattern never slides
        }

        var color = FogColor;
        color.a = layer.alpha * presence;
        layer.renderer.color = color;
    }

    /// <summary>A tileable patch of soft wisps: wrapped value noise in a few octaves, thinned to clear gaps.</summary>
    static Sprite BuildWisps()
    {
        var random = new System.Random(345);
        var noise = new float[TextureWidth * TextureHeight];
        float amplitude = 1f;
        float total = 0f;
        for (int octave = 0; octave < Octaves; octave++)
        {
            int cellsX = 4 << octave, cellsY = 2 << octave;   // square cells; the layers stretch them sideways
            var lattice = new float[cellsX * cellsY];
            for (int i = 0; i < lattice.Length; i++) lattice[i] = (float)random.NextDouble();
            for (int y = 0; y < TextureHeight; y++)
            {
                for (int x = 0; x < TextureWidth; x++)
                {
                    float u = (float)x / TextureWidth * cellsX, v = (float)y / TextureHeight * cellsY;
                    int x0 = (int)u, y0 = (int)v;
                    int x1 = (x0 + 1) % cellsX, y1 = (y0 + 1) % cellsY;   // wraps, so the texture tiles seamlessly
                    float sx = Mathf.SmoothStep(0f, 1f, u - x0), sy = Mathf.SmoothStep(0f, 1f, v - y0);
                    float bottom = Mathf.Lerp(lattice[y0 * cellsX + x0], lattice[y0 * cellsX + x1], sx);
                    float top = Mathf.Lerp(lattice[y1 * cellsX + x0], lattice[y1 * cellsX + x1], sx);
                    noise[y * TextureWidth + x] += amplitude * Mathf.Lerp(bottom, top, sy);
                }
            }
            total += amplitude;
            amplitude *= 0.5f;
        }

        var pixels = new Color32[noise.Length];
        for (int i = 0; i < noise.Length; i++)
        {
            float thickness = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WispLow, WispHigh, noise[i] / total));
            pixels[i] = new Color32(255, 255, 255, (byte)(thickness * 255));
        }
        var texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, TextureWidth, TextureHeight), Vector2.zero, PixelsPerUnit, 0,
            SpriteMeshType.FullRect);
    }
}
