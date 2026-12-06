using System;
using UnityEngine;

// The UI's sprites, drawn in code so no art files are needed (Design/UI_Spec.md, section 5). Each one is built
// the first time it is used and then kept, so rebuilding a screen never makes new textures. Every random
// pattern starts from the same seed, so the paper and felt look the same in every run.
// White sprites are masks to be tinted through Image.color; the rest have their colours baked in.
public static class UITextures
{
    const int Seed = 1952;
    const float PixelsPerUnit = 100f;   // the canvas default, so one texture pixel is one reference pixel

    /// <summary>Width of the Shadow sprite's 9-slice border, in texture pixels.</summary>
    public const float ShadowBorder = 40f;

    static readonly Color Clear = new Color(1f, 1f, 1f, 0f);   // white, so filtering never greys a white edge

    static Sprite inkCard, row, shadow, paperGrain, felt, speckle, vignette, verticalFade, horizontalFade;
    static Sprite irisHole, cone, pin, bracket, keyCap, tick, triangle, dot;

    /// <summary>The ink panel with a 1950s title-card double rule, colours baked in. 9-slice, border 24.</summary>
    public static Sprite InkCard => Get(ref inkCard, () =>
    {
        Color rule = Color.Lerp(UIBuild.InkPanel, UIBuild.Paper, 0.35f);
        return Build(96, 96, Vector4.one * 24f, TextureWrapMode.Clamp, (x, y) =>
        {
            int edge = EdgeDistance(x, y, 96, 96);
            return edge == 10 || edge == 11 || edge == 18 ? rule : UIBuild.InkPanel;   // 2px rule, 6px gap, 1px rule
        });
    });

    /// <summary>A clear row with a faint 1px line along its bottom. 9-slice, border 12.</summary>
    public static Sprite Row => Get(ref row, () =>
        Build(48, 48, Vector4.one * 12f, TextureWrapMode.Clamp, (x, y) => y == 0 ? new Color(1f, 1f, 1f, 0.12f) : Clear));

    /// <summary>A soft-edged rectangle for drop shadows; UIBuild.Shadow sizes it. 9-slice, border ShadowBorder.</summary>
    public static Sprite Shadow => Get(ref shadow, () => Build(96, 96, Vector4.one * ShadowBorder, TextureWrapMode.Clamp, (x, y) =>
    {
        var fromCentre = new Vector2(Mathf.Abs(x + 0.5f - 48f), Mathf.Abs(y + 0.5f - 48f));
        float outside = Vector2.Max(Vector2.zero, fromCentre - Vector2.one * 8f).magnitude;
        return new Color(1f, 1f, 1f, 1f - Smoothstep(0f, 32f, outside));
    }));

    /// <summary>Mottled paper between AgedPaper and Paper with a few dark fibres. Tiles; use at pixelsPerUnitMultiplier 2.</summary>
    public static Sprite PaperGrain => Get(ref paperGrain, () =>
    {
        var random = new System.Random(Seed);
        var coarse = Gradients(random, 10);
        var fine = Gradients(random, 46);
        return Build(256, 256, Vector4.zero, TextureWrapMode.Repeat, (x, y) =>
        {
            float mottle = 0.6f * TilingPerlin(x, y, 256, coarse) + 0.4f * TilingPerlin(x, y, 256, fine);
            float hash = ((float)random.NextDouble() * 2f - 1f) * 0.03f;
            var color = Color.Lerp(UIBuild.AgedPaper, UIBuild.Paper, Mathf.Clamp01(0.7f + (mottle - 0.5f) * 1.2f + hash));
            return random.NextDouble() < 0.004 ? Color.Lerp(color, UIBuild.Ink, 0.5f) : color;
        });
    });

    /// <summary>The case board's felt: Felt with a little noise and a few lighter fibres. Tiles.</summary>
    public static Sprite Felt => Get(ref felt, () =>
    {
        var random = new System.Random(Seed);
        return Build(256, 256, Vector4.zero, TextureWrapMode.Repeat, (x, y) =>
        {
            float shade = 1f + ((float)random.NextDouble() * 2f - 1f) * 0.08f;
            var color = UIBuild.Felt * shade;
            color.a = 1f;
            return random.NextDouble() < 0.005 ? Color.Lerp(UIBuild.Felt, UIBuild.Paper, 0.25f) : color;
        });
    });

    /// <summary>Clumps of white specks over about a fifth of the area, for worn rubber stamps. Tiles.</summary>
    public static Sprite Speckle => Get(ref speckle, () =>
    {
        var random = new System.Random(Seed);
        var gradients = Gradients(random, 15);
        return Build(128, 128, Vector4.zero, TextureWrapMode.Repeat, (x, y) =>
            TilingPerlin(x, y, 128, gradients) > 0.68f || random.NextDouble() < 0.08 ? Color.white : Clear);
    });

    /// <summary>Clear in the middle, darkening towards the corners.</summary>
    public static Sprite Vignette => Get(ref vignette, () => Build(256, 256, Vector4.zero, TextureWrapMode.Clamp, (x, y) =>
    {
        float r = new Vector2(x + 0.5f - 128f, y + 0.5f - 128f).magnitude / (128f * Mathf.Sqrt(2f));
        return new Color(1f, 1f, 1f, Smoothstep(0.45f, 1f, r));
    }));

    /// <summary>Solid at the bottom, fading smoothly to clear at the top.</summary>
    public static Sprite VerticalFade => Get(ref verticalFade, () =>
        Build(1, 256, Vector4.zero, TextureWrapMode.Clamp, (x, y) => new Color(1f, 1f, 1f, 1f - Smoothstep(0f, 1f, (y + 0.5f) / 256f))));

    /// <summary>Solid at the left, fading evenly to clear at the right.</summary>
    public static Sprite HorizontalFade => Get(ref horizontalFade, () =>
        Build(256, 1, Vector4.zero, TextureWrapMode.Clamp, (x, y) => new Color(1f, 1f, 1f, 1f - (x + 0.5f) / 256f)));

    /// <summary>Solid with a soft-edged round hole in the middle, for the iris transition.</summary>
    public static Sprite IrisHole => Get(ref irisHole, () => Build(512, 512, Vector4.zero, TextureWrapMode.Clamp, (x, y) =>
    {
        float r = new Vector2(x + 0.5f - 256f, y + 0.5f - 256f).magnitude / 512f;
        return new Color(1f, 1f, 1f, Smoothstep(0.42f, 0.48f, r));
    }));

    /// <summary>A searchlight beam from the bottom centre, widening and fading as it goes up.</summary>
    public static Sprite Cone => Get(ref cone, () => Build(128, 512, Vector4.zero, TextureWrapMode.Clamp, (x, y) =>
    {
        float up = (y + 0.5f) / 512f;
        float across = Mathf.Abs(x + 0.5f - 64f) / 64f / up;   // 1 at the beam's edge at this height
        return new Color(1f, 1f, 1f, (1f - Smoothstep(0.7f, 1f, across)) * (1f - up));
    }));

    /// <summary>A red map pin seen from above, with a rim, a highlight and a small shadow. Colours baked in.</summary>
    public static Sprite Pin => Get(ref pin, () =>
    {
        const float radius = 11f;
        var centre = new Vector2(15f, 17f);
        var shadowCentre = centre + new Vector2(2f, -2f);
        var highlight = centre + new Vector2(-0.3f, 0.3f) * radius;
        var rim = Color.Lerp(UIBuild.Oxblood, Color.black, 0.55f);
        return Build(32, 32, Vector4.zero, TextureWrapMode.Clamp, (x, y) =>
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float distance = Vector2.Distance(p, centre);
            float disc = Mathf.Clamp01(radius - distance + 0.5f);
            float shade = 0.3f * Mathf.Clamp01(radius - Vector2.Distance(p, shadowCentre) + 0.5f) * (1f - disc);
            float alpha = disc + shade;
            if (alpha <= 0f) return Clear;

            float shine = 0.4f * (1f - Smoothstep(0f, radius * 0.6f, Vector2.Distance(p, highlight)));
            var head = Color.Lerp(Color.Lerp(UIBuild.Oxblood, Color.white, shine), rim, Mathf.Clamp01(distance - (radius - 1.5f)));
            var color = head * (disc / alpha);   // the shadow is black, so it only adds alpha
            color.a = alpha;
            return color;
        });
    });

    /// <summary>One corner bracket: an L with 22px legs, 3px thick, its corner at the sprite's bottom-left. Rotate for the other corners.</summary>
    public static Sprite Bracket => Get(ref bracket, () =>
        Build(32, 32, Vector4.zero, TextureWrapMode.Clamp, (x, y) => (y < 3 && x < 22) || (x < 3 && y < 22) ? Color.white : Clear));

    /// <summary>A keyboard key: Paper face, 2px Ink outline and a 3px AgedPaper lip along the bottom. 9-slice, border 12.</summary>
    public static Sprite KeyCap => Get(ref keyCap, () => Build(48, 48, Vector4.one * 12f, TextureWrapMode.Clamp, (x, y) =>
    {
        if (EdgeDistance(x, y, 48, 48) < 2) return UIBuild.Ink;
        return y < 5 ? UIBuild.AgedPaper : UIBuild.Paper;
    }));

    /// <summary>A check mark of two round-ended 4px strokes.</summary>
    public static Sprite Tick => Get(ref tick, () =>
    {
        Vector2 start = new Vector2(6f, 16f), corner = new Vector2(13f, 9f), end = new Vector2(26f, 23f);
        return Build(32, 32, Vector4.zero, TextureWrapMode.Clamp, (x, y) =>
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float distance = Mathf.Min(SegmentDistance(p, start, corner), SegmentDistance(p, corner, end));
            return new Color(1f, 1f, 1f, Mathf.Clamp01(2.5f - distance));
        });
    });

    /// <summary>A triangle pointing down.</summary>
    public static Sprite Triangle => Get(ref triangle, () =>
    {
        Vector2 tip = new Vector2(16f, 7f), right = new Vector2(27f, 25f), left = new Vector2(5f, 25f);   // anticlockwise
        return Build(32, 32, Vector4.zero, TextureWrapMode.Clamp, (x, y) =>
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float inside = Mathf.Min(InsideDistance(p, tip, right), InsideDistance(p, right, left), InsideDistance(p, left, tip));
            return new Color(1f, 1f, 1f, Mathf.Clamp01(inside + 0.5f));
        });
    });

    /// <summary>A round dot, for marking something the player has not looked at yet.</summary>
    public static Sprite Dot => Get(ref dot, () => Build(32, 32, Vector4.zero, TextureWrapMode.Clamp, (x, y) =>
        new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16f, 16f))))));

    static Sprite Get(ref Sprite cache, Func<Sprite> build)
    {
        if (cache == null) cache = build();
        return cache;
    }

    static Sprite Build(int width, int height, Vector4 border, TextureWrapMode wrap, Func<int, int, Color> pixel)
    {
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[y * width + x] = pixel(x, y);
            }
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = wrap;
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect, border);
    }

    /// <summary>The GLSL smoothstep: 0 below edge0, 1 above edge1, an S-curve between. (Mathf.SmoothStep is a different thing.)</summary>
    static float Smoothstep(float edge0, float edge1, float value)
    {
        float t = Mathf.Clamp01((value - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    /// <summary>How many pixels in from the nearest edge of the texture this pixel is.</summary>
    static int EdgeDistance(int x, int y, int width, int height)
    {
        return Mathf.Min(Mathf.Min(x, y), Mathf.Min(width - 1 - x, height - 1 - y));
    }

    /// <summary>A cells-by-cells lattice of random unit vectors for TilingPerlin. More cells make finer noise.</summary>
    static Vector2[,] Gradients(System.Random random, int cells)
    {
        var gradients = new Vector2[cells, cells];
        for (int y = 0; y < cells; y++)
        {
            for (int x = 0; x < cells; x++)
            {
                float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                gradients[x, y] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }
        return gradients;
    }

    /// <summary>Perlin noise in 0..1 over a size-pixel tile. The gradient lattice wraps at the tile's edge, so the
    /// texture tiles without seams and keeps the same contrast everywhere, which blending shifted copies would not.</summary>
    static float TilingPerlin(int x, int y, int size, Vector2[,] gradients)
    {
        int cells = gradients.GetLength(0);
        float cellX = (float)x * cells / size;
        float cellY = (float)y * cells / size;
        int x0 = Mathf.FloorToInt(cellX);
        int y0 = Mathf.FloorToInt(cellY);
        float tx = cellX - x0;
        float ty = cellY - y0;
        float Corner(int i, int j) => Vector2.Dot(gradients[(x0 + i) % cells, (y0 + j) % cells], new Vector2(tx - i, ty - j));
        float sx = Smoothstep(0f, 1f, tx);
        float bottom = Mathf.Lerp(Corner(0, 0), Corner(1, 0), sx);
        float top = Mathf.Lerp(Corner(0, 1), Corner(1, 1), sx);
        return 0.5f + Mathf.Lerp(bottom, top, Smoothstep(0f, 1f, ty)) * Mathf.Sqrt(0.5f);   // raw noise stays within +-sqrt(1/2)
    }

    static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    /// <summary>Signed distance of p to the left of the edge from a to b (inside, for an anticlockwise shape).</summary>
    static float InsideDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 edge = (b - a).normalized;
        Vector2 offset = p - a;
        return edge.x * offset.y - edge.y * offset.x;
    }
}
