using UnityEngine;

/// <summary>
/// Draws a five-pointed star into a texture in code, so the win screen can show stars
/// without an image file. Made once and shared (static cache).
/// </summary>
public static class StarSprite
{
    private static Sprite cached;

    /// <param name="size">Texture width and height in pixels.</param>
    /// <param name="innerRatio">Inner corner radius / outer point radius (0.4 to 0.5 looks like a star).</param>
    public static Sprite Get(int size = 128, float innerRatio = 0.45f)
    {
        if (cached != null) return cached;

        // The 10 corners of the star: outer point, inner corner, outer point...
        // starting straight up and going round.
        var corners = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float radius = (i % 2 == 0 ? 1f : innerRatio) * 0.48f * size;
            corners[i] = new Vector2(size / 2f + Mathf.Cos(angle) * radius, size / 2f + Mathf.Sin(angle) * radius);
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        const int samples = 4; // 4x4 samples per pixel = smooth (anti-aliased) edges
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < samples; sy++)
                    for (int sx = 0; sx < samples; sx++)
                        if (Inside(corners, new Vector2(x + (sx + 0.5f) / samples, y + (sy + 0.5f) / samples)))
                            inside++;
                byte alpha = (byte)(255 * inside / (samples * samples));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha); // white: tinted by Image.color
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();

        cached = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return cached;
    }

    /// <summary>Point-in-polygon test: count how many edges a ray to the right crosses (odd = inside).</summary>
    private static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }
}
