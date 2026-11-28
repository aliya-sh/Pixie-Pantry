using UnityEngine;

/// <summary>
/// The Ribbon Loop's shape: a closed path through waypoints (the brief's "waypoints" hint).
/// Every position on the loop is a single number d = distance along the path from the
/// Drop Gate (waypoint 0). That makes "has this slot passed the bowl?" a simple compare.
/// </summary>
public class LoopPath : MonoBehaviour
{
    [Header("Waypoints (waypoint 0 = Drop Gate)")]
    [Tooltip("Points of the closed loop, clockwise seen from above.")]
    [SerializeField] private Transform[] waypoints;

    [Header("Rounded-rectangle shape (used by Generate Waypoints)")]
    [SerializeField, Min(0.1f)] private float halfWidth = 4f;
    [SerializeField, Min(0.1f)] private float halfHeight = 2.5f;
    [SerializeField, Min(0.01f)] private float cornerRadius = 1.3f;
    [Tooltip("Straight pieces per rounded corner.")]
    [SerializeField, Min(1)] private int cornerSteps = 5;

    [Header("Gizmos")]
    [SerializeField, Min(0.01f)] private float gateGizmoRadius = 0.35f;

    // cumulative[i] = path distance from waypoint 0 to waypoint i.
    // cumulative[n] = full length (back to waypoint 0), because the loop is closed.
    private float[] cumulative;
    private float length;

    public float Length { get { EnsureBuilt(); return length; } }
    public Vector3 GatePoint => waypoints[0].position;
    public int WaypointCount => waypoints != null ? waypoints.Length : 0;

    private void Awake() => Build();

    /// <summary>Measures every segment once, so PointAt doesn't recompute distances each frame.</summary>
    public void Build()
    {
        int n = WaypointCount;
        cumulative = new float[n + 1];
        for (int i = 0; i < n; i++)
            cumulative[i + 1] = cumulative[i] + Vector3.Distance(P(i), P((i + 1) % n));
        length = cumulative[n];
    }

    private void EnsureBuilt()
    {
        if (cumulative == null || cumulative.Length != WaypointCount + 1) Build();
    }

    private Vector3 P(int i) => waypoints[i].position;

    /// <summary>Keeps any distance inside 0..Length (going round the loop again).</summary>
    public float Wrap(float d) => Mathf.Repeat(d, Length);

    /// <summary>World position at path distance d (straight line between waypoints).</summary>
    public Vector3 PointAt(float d)
    {
        EnsureBuilt();
        int n = WaypointCount;
        d = Wrap(d);
        for (int i = 0; i < n; i++)
        {
            if (d <= cumulative[i + 1])
            {
                float segment = cumulative[i + 1] - cumulative[i];
                float t = segment > 0f ? (d - cumulative[i]) / segment : 0f;
                return Vector3.Lerp(P(i), P((i + 1) % n), t);
            }
        }
        return P(0);
    }

    /// <summary>Path distance of the point on the loop closest to p (used for bowl serve points).</summary>
    public float ClosestDistance(Vector3 p)
    {
        EnsureBuilt();
        int n = WaypointCount;
        float best = 0f;
        float bestSqr = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = P(i);
            Vector3 ab = P((i + 1) % n) - a;
            // Project p onto segment a-b and clamp so it stays on the segment.
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            float sqr = (a + ab * t - p).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = cumulative[i] + t * (cumulative[i + 1] - cumulative[i]);
            }
        }
        return best;
    }

    /// <summary>
    /// Makes the waypoint children for a rounded rectangle: start at the top middle
    /// (the Drop Gate), then four quarter-circle corners clockwise seen from above.
    /// With the default numbers: 1 + 4 x 6 = 25 waypoints, length about 23.7.
    /// </summary>
    [ContextMenu("Generate Waypoints")]
    public void GenerateWaypoints()
    {
        // Remove old waypoints. DestroyImmediate because this runs in edit mode.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (!child.name.StartsWith("WP ")) continue;
            if (Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);
        }

        System.Collections.Generic.List<Vector3> points = ShapePoints(cornerSteps);
        waypoints = new Transform[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            var wp = new GameObject($"WP {i:00}").transform;
            wp.SetParent(transform, false);
            wp.localPosition = points[i];
            waypoints[i] = wp;
        }
        Build();

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this); // so the new array is saved with the scene
#endif
    }

    /// <summary>
    /// The rounded-rectangle outline in local space with 'steps' pieces per corner.
    /// Waypoints use cornerSteps (5); the belt's look uses many more so it is smooth.
    /// </summary>
    public System.Collections.Generic.List<Vector3> ShapePoints(int steps)
    {
        float cx = halfWidth - cornerRadius;  // corner centre x (2.7)
        float cz = halfHeight - cornerRadius; // corner centre z (1.2)
        var points = new System.Collections.Generic.List<Vector3> { new Vector3(0f, 0f, halfHeight) };
        AddArc(points, new Vector3(cx, 0f, cz), 90f, 0f, steps);
        AddArc(points, new Vector3(cx, 0f, -cz), 0f, -90f, steps);
        AddArc(points, new Vector3(-cx, 0f, -cz), -90f, -180f, steps);
        AddArc(points, new Vector3(-cx, 0f, cz), 180f, 90f, steps);
        return points;
    }

    private void AddArc(System.Collections.Generic.List<Vector3> points, Vector3 centre, float fromDeg, float toDeg, int steps)
    {
        for (int s = 0; s <= steps; s++)
        {
            float a = Mathf.Lerp(fromDeg, toDeg, (float)s / steps) * Mathf.Deg2Rad;
            points.Add(centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * cornerRadius);
        }
    }

    private void OnDrawGizmos()
    {
        int n = WaypointCount;
        if (n < 2) return;
        Gizmos.color = new Color(1f, 0.4f, 0.7f);
        for (int i = 0; i < n; i++)
        {
            if (waypoints[i] == null || waypoints[(i + 1) % n] == null) return;
            Gizmos.DrawLine(P(i), P((i + 1) % n));
        }
        Gizmos.color = new Color(0.3f, 0.85f, 0.6f);
        Gizmos.DrawSphere(GatePoint, gateGizmoRadius);
    }
}
