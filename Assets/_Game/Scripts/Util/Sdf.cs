using UnityEngine;

/// <summary>
/// Signed distance functions: for a point p, how far it is from a shape's edge
/// (negative = inside). Icons are drawn by asking, for every pixel, "how far am I from the
/// shape?" and turning that into opacity. Edges come out smooth at any size.
/// Formulas follow Inigo Quilez's well-known 2D distance functions.
/// </summary>
public static class Sdf
{
    public static float Circle(Vector2 p, Vector2 centre, float radius) => (p - centre).magnitude - radius;

    /// <summary>A ring (circle outline) of the given thickness.</summary>
    public static float Ring(Vector2 p, Vector2 centre, float radius, float thickness) =>
        Mathf.Abs(Circle(p, centre, radius)) - thickness * 0.5f;

    /// <summary>Box with rounded corners; halfSize = half its width and height.</summary>
    public static float RoundBox(Vector2 p, Vector2 centre, Vector2 halfSize, float radius)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x - centre.x), Mathf.Abs(p.y - centre.y)) - halfSize + Vector2.one * radius;
        Vector2 outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
        return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
    }

    /// <summary>A thick line from a to b with round ends.</summary>
    public static float Segment(Vector2 p, Vector2 a, Vector2 b, float thickness)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - thickness * 0.5f;
    }

    /// <summary>Any closed polygon (corners in order).</summary>
    public static float Polygon(Vector2 p, Vector2[] v)
    {
        float d = Vector2.Dot(p - v[0], p - v[0]);
        float sign = 1f;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
        {
            Vector2 e = v[j] - v[i];
            Vector2 w = p - v[i];
            Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
            d = Mathf.Min(d, Vector2.Dot(b, b));
            bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) sign = -sign;
        }
        return sign * Mathf.Sqrt(d);
    }

    /// <summary>Corners of a star with 'points' tips, starting straight up.</summary>
    public static Vector2[] StarPoints(Vector2 centre, float outer, float inner, int points)
    {
        var v = new Vector2[points * 2];
        for (int i = 0; i < v.Length; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / points;
            float r = i % 2 == 0 ? outer : inner;
            v[i] = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }
        return v;
    }

    public static float Union(float a, float b) => Mathf.Min(a, b);
    public static float Subtract(float a, float cut) => Mathf.Max(a, -cut);
    public static float Intersect(float a, float b) => Mathf.Max(a, b);

    /// <summary>Distance → opacity, with a soft edge 'softness' wide (1 pixel = crisp anti-aliasing).</summary>
    public static float Coverage(float distance, float softness) =>
        Mathf.Clamp01(0.5f - distance / Mathf.Max(softness, 0.0001f));
}
