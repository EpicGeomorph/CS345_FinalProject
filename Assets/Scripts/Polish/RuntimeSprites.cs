using UnityEngine;

// Sprites made in code for the lamp glow and the shop signs, so no art files are needed.
// Each one is built once, the first time it is used.
public static class RuntimeSprites
{
    const int GlowPixels = 64;

    static Sprite square;
    static Sprite glow;

    /// <summary>A plain white square, 1 world unit across.</summary>
    public static Sprite Square
    {
        get
        {
            if (square == null)
            {
                var texture = Texture2D.whiteTexture;
                square = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            }
            return square;
        }
    }

    /// <summary>A soft white circle that fades out towards its edge, 1 world unit across.</summary>
    public static Sprite Glow
    {
        get
        {
            if (glow == null)
            {
                var pixels = new Color32[GlowPixels * GlowPixels];
                float radius = GlowPixels / 2f;
                for (int y = 0; y < GlowPixels; y++)
                {
                    for (int x = 0; x < GlowPixels; x++)
                    {
                        float distance = Mathf.Clamp01(new Vector2(x + 0.5f - radius, y + 0.5f - radius).magnitude / radius);
                        float alpha = (1f - distance) * (1f - distance);
                        pixels[y * GlowPixels + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                    }
                }
                var texture = new Texture2D(GlowPixels, GlowPixels, TextureFormat.RGBA32, false);
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.SetPixels32(pixels);
                texture.Apply();
                glow = Sprite.Create(texture, new Rect(0, 0, GlowPixels, GlowPixels), new Vector2(0.5f, 0.5f), GlowPixels);
            }
            return glow;
        }
    }

    /// <summary>A tinted sprite of the given world size, drawn at a sorting order (same layer as the map).</summary>
    public static SpriteRenderer Place(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, Color color, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }
}
