using UnityEngine;

/// <summary>
/// Pixie Helper upgrade: a small glowing pixie that circles above the Ribbon Loop. Every
/// 'interval' seconds she sprinkles dust on the stalest food on the loop, making it fresh
/// again (its laps go back to 0), which protects it from wilting.
/// </summary>
public class PixieHelper : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float flySpeed = 4.5f;
    [SerializeField, Min(0f)] private float flyHeight = 1.6f;
    [SerializeField, Min(0f)] private float bobAmount = 0.15f;
    [SerializeField, Min(0f)] private float bobSpeed = 5f;
    [SerializeField] private Color glow = new Color(0.65f, 1f, 0.9f);

    private LoopPath path;
    private LoopConveyor conveyor;
    private float interval;
    private float distance;
    private float timer;

    /// <summary>Creates the pixie: a little glowing ball that flies around the loop.</summary>
    public static PixieHelper Create(LoopPath path, LoopConveyor conveyor, float interval, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Pixie Helper";
        Destroy(go.GetComponent<Collider>());
        go.transform.localScale = Vector3.one * 0.28f;
        PixieHelper pixie = go.AddComponent<PixieHelper>();
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.material.color = pixie.glow; // its own copy, so other objects keep their colour
        pixie.path = path;
        pixie.conveyor = conveyor;
        pixie.interval = interval;
        return pixie;
    }

    private void Update()
    {
        // Fly round the loop (faster than the belt) with a little bob up and down.
        distance = path.Wrap(distance + flySpeed * Time.deltaTime);
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        transform.position = path.PointAt(distance) + Vector3.up * (flyHeight + bob);

        timer += Time.deltaTime;
        if (timer < interval) return;
        timer = 0f;

        Ingredient stalest = conveyor.Stalest();
        if (stalest == null) return; // nothing has aged yet
        stalest.ResetLaps();
        GameEvents.RaiseIngredientRefreshed(stalest);
    }
}
