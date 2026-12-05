using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every UI sprite is drawn in code with signed distance functions (Sdf): rounded panels,
/// a soft shadow, a coin and simple white icons (tinted by Image.color). No image files are
/// needed, every edge is smooth, and the whole game shares one consistent icon style.
/// Each sprite is made once and cached for the whole session.
/// </summary>
public static class UISprites
{
    private const int IconSize = 128;        // icon textures are 128 × 128
    private const float PixelsPerUnit = 100f; // matches the Canvas default, so 1 sprite px = 1 UI px

    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    // The sprites are kept across scene loads (DontUnloadUnusedAsset), so free them when a
    // new Play session starts instead of piling up copies in the Editor.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache()
    {
        foreach (Sprite s in Cache.Values)
        {
            if (s == null) continue;
            Object.Destroy(s.texture);
            Object.Destroy(s);
        }
        Cache.Clear();
    }

    // ---------- 9-sliced shapes (stretch to any size, corners stay round) ----------

    /// <summary>Rounded rectangle with a 48 px corner. Use Image.type = Sliced.</summary>
    public static Sprite Rounded => Get("rounded", () => NineSlice(48f, 0f));

    /// <summary>Blurred rounded rectangle, drawn under cards as a soft drop shadow.</summary>
    public static Sprite SoftShadow => Get("shadow", () => NineSlice(48f, 22f));

    /// <summary>Radius the Rounded sprite was drawn with (for Image.pixelsPerUnitMultiplier).</summary>
    public const float RoundedRadius = 48f;

    // ---------- icons (white, tinted by Image.color) ----------

    public static Sprite Circle => Icon("circle", p => Sdf.Circle(p, Vector2.zero, 0.46f));
    public static Sprite Star => Icon("star", p => Sdf.Polygon(p, Sdf.StarPoints(Vector2.zero, 0.47f, 0.2f, 5)));
    public static Sprite Sparkle => Icon("sparkle", p => Sdf.Polygon(p, Sdf.StarPoints(Vector2.zero, 0.47f, 0.1f, 4)));

    public static Sprite Pause => Icon("pause", p => Sdf.Union(
        Sdf.RoundBox(p, new Vector2(-0.14f, 0f), new Vector2(0.075f, 0.27f), 0.04f),
        Sdf.RoundBox(p, new Vector2(0.14f, 0f), new Vector2(0.075f, 0.27f), 0.04f)));

    public static Sprite Play => Icon("play", p => Sdf.Polygon(p, new[]
        { new Vector2(-0.16f, 0.27f), new Vector2(0.29f, 0f), new Vector2(-0.16f, -0.27f) }) - 0.03f);

    public static Sprite Check => Icon("check", p => Sdf.Union(
        Sdf.Segment(p, new Vector2(-0.25f, 0.01f), new Vector2(-0.07f, -0.18f), 0.12f),
        Sdf.Segment(p, new Vector2(-0.07f, -0.18f), new Vector2(0.27f, 0.2f), 0.12f)));

    public static Sprite Close => Icon("close", p => Sdf.Union(
        Sdf.Segment(p, new Vector2(-0.22f, -0.22f), new Vector2(0.22f, 0.22f), 0.12f),
        Sdf.Segment(p, new Vector2(-0.22f, 0.22f), new Vector2(0.22f, -0.22f), 0.12f)));

    public static Sprite Next => Icon("next", p => Sdf.Union(
        Sdf.Segment(p, new Vector2(-0.27f, 0f), new Vector2(0.12f, 0f), 0.11f),
        Sdf.Polygon(p, new[] { new Vector2(0.04f, 0.22f), new Vector2(0.32f, 0f), new Vector2(0.04f, -0.22f) }) - 0.02f));

    public static Sprite Home => Icon("home", p => Sdf.Subtract(
        Sdf.Polygon(p, new[]
        {
            new Vector2(-0.34f, 0f), new Vector2(0f, 0.32f), new Vector2(0.34f, 0f), new Vector2(0.25f, 0f),
            new Vector2(0.25f, -0.32f), new Vector2(-0.25f, -0.32f), new Vector2(-0.25f, 0f)
        }) - 0.02f,
        Sdf.RoundBox(p, new Vector2(0f, -0.21f), new Vector2(0.07f, 0.12f), 0.03f)));

    public static Sprite Gear => Icon("gear", GearShape);

    public static Sprite Bag => Icon("bag", p => Sdf.Union(
        Sdf.RoundBox(p, new Vector2(0f, -0.1f), new Vector2(0.31f, 0.25f), 0.08f),
        Sdf.Intersect(Sdf.Ring(p, new Vector2(0f, 0.12f), 0.15f, 0.07f), 0.12f - p.y)));

    public static Sprite Restart => Icon("restart", RestartShape);

    public static Sprite Lock => Icon("lock", p =>
    {
        float body = Sdf.RoundBox(p, new Vector2(0f, -0.13f), new Vector2(0.27f, 0.21f), 0.06f);
        float shackle = Mathf.Abs(Sdf.RoundBox(p, new Vector2(0f, 0.1f), new Vector2(0.17f, 0.2f), 0.17f)) - 0.045f;
        shackle = Sdf.Intersect(shackle, -0.05f - p.y); // only the top half of the loop
        float keyhole = Sdf.Union(Sdf.Circle(p, new Vector2(0f, -0.09f), 0.05f),
                                  Sdf.RoundBox(p, new Vector2(0f, -0.18f), new Vector2(0.022f, 0.06f), 0.01f));
        return Sdf.Subtract(Sdf.Union(body, shackle), keyhole);
    });

    public static Sprite Music => Icon("music", p => Sdf.Union(Sdf.Union(
        Sdf.Circle(p, new Vector2(-0.1f, -0.2f), 0.12f),
        Sdf.Segment(p, new Vector2(0.0f, -0.2f), new Vector2(0.0f, 0.3f), 0.075f)),
        Sdf.Segment(p, new Vector2(0.0f, 0.3f), new Vector2(0.2f, 0.14f), 0.075f)));

    public static Sprite Sound => Icon("sound", p =>
    {
        float speaker = Sdf.Polygon(p, new[]
        {
            new Vector2(-0.32f, -0.1f), new Vector2(-0.16f, -0.1f), new Vector2(0.02f, -0.26f),
            new Vector2(0.02f, 0.26f), new Vector2(-0.16f, 0.1f), new Vector2(-0.32f, 0.1f)
        });
        float waves = Sdf.Union(Sdf.Ring(p, new Vector2(0.02f, 0f), 0.17f, 0.06f),
                                Sdf.Ring(p, new Vector2(0.02f, 0f), 0.3f, 0.06f));
        waves = Sdf.Intersect(waves, 0.1f - p.x); // only the right-hand arcs
        return Sdf.Union(speaker, waves);
    });

    public static Sprite Clock => Icon("clock", p => Sdf.Union(Sdf.Union(
        Sdf.Ring(p, Vector2.zero, 0.33f, 0.09f),
        Sdf.Segment(p, Vector2.zero, new Vector2(0f, 0.18f), 0.07f)),
        Sdf.Segment(p, Vector2.zero, new Vector2(0.13f, 0f), 0.07f)));

    /// <summary>The Ribbon Loop: a rounded-rectangle outline (used on the Loop pill).</summary>
    public static Sprite Loop => Icon("loop", p =>
        Mathf.Abs(Sdf.RoundBox(p, Vector2.zero, new Vector2(0.4f, 0.26f), 0.22f)) - 0.07f);

    /// <summary>A shelf: three planks between two posts (Enchanted Shelf button).</summary>
    public static Sprite Shelf => Icon("shelf", p =>
    {
        float d = Sdf.RoundBox(p, new Vector2(0f, 0.24f), new Vector2(0.38f, 0.045f), 0.025f);
        d = Sdf.Union(d, Sdf.RoundBox(p, new Vector2(0f, -0.01f), new Vector2(0.38f, 0.045f), 0.025f));
        d = Sdf.Union(d, Sdf.RoundBox(p, new Vector2(0f, -0.26f), new Vector2(0.38f, 0.045f), 0.025f));
        d = Sdf.Union(d, Sdf.RoundBox(p, new Vector2(-0.35f, -0.02f), new Vector2(0.045f, 0.34f), 0.025f));
        return Sdf.Union(d, Sdf.RoundBox(p, new Vector2(0.35f, -0.02f), new Vector2(0.045f, 0.34f), 0.025f));
    });

    /// <summary>A wizard hat: Pip's fallback portrait when the queen model is missing.</summary>
    public static Sprite Hat => Icon("hat", p => Sdf.Union(
        Sdf.Polygon(p, new[] { new Vector2(-0.22f, -0.06f), new Vector2(0.1f, 0.42f), new Vector2(0.22f, -0.06f) }) - 0.02f,
        Sdf.RoundBox(p, new Vector2(0f, -0.12f), new Vector2(0.42f, 0.065f), 0.065f)));

    /// <summary>
    /// A vertical fade: transparent at the top, solid at the bottom. Stretched over a
    /// background (tinted, and flipped for the top edge) it softens the picture where text sits.
    /// </summary>
    public static Sprite VerticalFade => Get("fade", () =>
    {
        const int h = 256;
        var pixels = new Color[h];
        for (int y = 0; y < h; y++)
        {
            float k = 1f - (float)y / (h - 1);            // 1 at the bottom row, 0 at the top
            pixels[y] = new Color(1f, 1f, 1f, k * k * (3f - 2f * k)); // smoothstep: soft both ends
        }
        return ToSprite(pixels, 1, h, Vector4.zero);
    });

    /// <summary>A fairy wing: a big rounded upper lobe and a small lower lobe (white, tinted).</summary>
    public static Sprite Wing => Icon("wing", p =>
    {
        float upper = Ellipse(p, new Vector2(0.06f, 0.12f), new Vector2(0.26f, 0.34f));
        float lower = Ellipse(p, new Vector2(0.02f, -0.24f), new Vector2(0.16f, 0.2f));
        return Sdf.Union(upper, lower);
    });

    /// <summary>A soft glowing dot: bright in the middle, fading out (pixie halo).</summary>
    public static Sprite Glow => Get("glow", () => Colored(IconSize, (p, px) =>
    {
        float d = p.magnitude / 0.5f;           // 0 in the centre, 1 at the edge
        float a = Mathf.Clamp01(1f - d);
        return new Color(1f, 1f, 1f, a * a);    // squared: a soft, round falloff
    }));

    /// <summary>Approximate distance to an ellipse (good enough for soft icon edges).</summary>
    private static float Ellipse(Vector2 p, Vector2 centre, Vector2 radii)
    {
        Vector2 q = new Vector2((p.x - centre.x) / radii.x, (p.y - centre.y) / radii.y);
        return (q.magnitude - 1f) * Mathf.Min(radii.x, radii.y);
    }

    /// <summary>A gold coin in full colour (not tinted).</summary>
    public static Sprite Coin => Get("coin", () => Colored(IconSize, CoinColor));

    // ---------- shapes that need a few lines ----------

    private static float GearShape(Vector2 p)
    {
        float d = Sdf.Circle(p, Vector2.zero, 0.27f);
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI / 4f;
            // Rotate the point instead of the tooth, so one box shape serves all eight teeth.
            Vector2 r = new Vector2(p.x * Mathf.Cos(-a) - p.y * Mathf.Sin(-a), p.x * Mathf.Sin(-a) + p.y * Mathf.Cos(-a));
            d = Sdf.Union(d, Sdf.RoundBox(r, new Vector2(0.31f, 0f), new Vector2(0.08f, 0.065f), 0.025f));
        }
        return Sdf.Subtract(d, Sdf.Circle(p, Vector2.zero, 0.11f));
    }

    private static float RestartShape(Vector2 p)
    {
        const float radius = 0.26f;
        float ring = Sdf.Ring(p, Vector2.zero, radius, 0.1f);
        // Cut a gap out of the ring (top right) with a wedge...
        float from = 15f * Mathf.Deg2Rad, to = 80f * Mathf.Deg2Rad;
        float wedge = Sdf.Polygon(p, new[]
        {
            Vector2.zero, new Vector2(Mathf.Cos(from), Mathf.Sin(from)) * 0.6f,
            new Vector2(Mathf.Cos(to), Mathf.Sin(to)) * 0.6f
        });
        ring = Sdf.Subtract(ring, wedge);
        // ...and put an arrow head on one end of the gap.
        Vector2 c = new Vector2(Mathf.Cos(from), Mathf.Sin(from)) * radius;
        Vector2 n = c.normalized;                          // points away from the centre
        Vector2 t = new Vector2(-n.y, n.x);                // along the ring, anticlockwise
        float head = Sdf.Polygon(p, new[] { c + n * 0.15f, c + t * 0.16f, c - n * 0.15f });
        return Sdf.Union(ring, head);
    }

    private static Color CoinColor(Vector2 p, float px)
    {
        UITheme theme = UITheme.Active;
        float rim = Sdf.Coverage(Sdf.Circle(p, Vector2.zero, 0.47f), px);
        float face = Sdf.Coverage(Sdf.Circle(p, Vector2.zero, 0.39f), px);
        float ring = Sdf.Coverage(Sdf.Ring(p, Vector2.zero, 0.31f, 0.035f), px);
        float star = Sdf.Coverage(Sdf.Polygon(p, Sdf.StarPoints(Vector2.zero, 0.17f, 0.075f, 5)), px);
        float shine = Sdf.Coverage(Sdf.Circle(new Vector2(p.x * 1.4f, p.y), new Vector2(-0.2f, 0.17f), 0.1f), px);

        Color c = theme.GoldShade;
        c = Color.Lerp(c, theme.Gold, face);
        c = Color.Lerp(c, theme.GoldShade, ring * 0.7f);
        c = Color.Lerp(c, theme.GoldShade, star);
        c = Color.Lerp(c, Color.white, shine * 0.55f);
        c.a = rim;
        return c;
    }

    // ---------- texture makers ----------

    private static Sprite Get(string key, System.Func<Sprite> make)
    {
        // "== null" is also true for a sprite Unity destroyed, so a lost sprite is remade.
        if (!Cache.TryGetValue(key, out Sprite s) || s == null)
        {
            s = make();
            s.name = key;
            Cache[key] = s;
        }
        return s;
    }

    private static Sprite Icon(string key, System.Func<Vector2, float> shape) =>
        Get(key, () => Colored(IconSize, (p, px) => new Color(1f, 1f, 1f, Sdf.Coverage(shape(p), px))));

    /// <summary>Fills a square texture; p runs from -0.5 to 0.5, px = the size of one pixel in those units.</summary>
    private static Sprite Colored(int size, System.Func<Vector2, float, Color> colorAt)
    {
        var pixels = new Color[size * size];
        float px = 1f / size;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = colorAt(new Vector2((x + 0.5f) * px - 0.5f, (y + 0.5f) * px - 0.5f), px);
        return ToSprite(pixels, size, Vector4.zero);
    }

    /// <summary>A rounded rectangle whose corners don't stretch (9-slice borders = corner size).</summary>
    private static Sprite NineSlice(float radius, float blur)
    {
        int border = Mathf.CeilToInt(radius + blur + 2f);
        int size = border * 2 + 4;
        float half = size / 2f;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Sdf.RoundBox(p, new Vector2(half, half), new Vector2(half - blur - 1f, half - blur - 1f), radius);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Sdf.Coverage(d, Mathf.Max(1f, blur * 2f)));
            }
        return ToSprite(pixels, size, new Vector4(border, border, border, border));
    }

    private static Sprite ToSprite(Color[] pixels, int size, Vector4 border) => ToSprite(pixels, size, size, border);

    private static Sprite ToSprite(Color[] pixels, int width, int height, Vector4 border)
    {
        int size = width; // kept for the lines below
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontUnloadUnusedAsset // survives scene loads, so it is made only once
        };
        tex.SetPixels(pixels);
        tex.Apply();
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), PixelsPerUnit,
            0, SpriteMeshType.FullRect, border);
        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return sprite;
    }
}
