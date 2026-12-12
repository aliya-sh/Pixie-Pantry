using UnityEngine;

/// <summary>
/// One piece of food. It does not decide where to go: the conveyor gives it a target
/// point every frame, and the ingredient just moves towards it with MoveTowards.
/// It also shows Freshness: it fades to grey-brown with every lap.
/// </summary>
public class Ingredient : MonoBehaviour
{
    [Header("Freshness look")]
    [Tooltip("Colour of fully wilted food.")]
    [SerializeField] private Color wiltColor = new Color(0.42f, 0.38f, 0.33f);
    [Tooltip("How fast the food pulses on its last lap.")]
    [SerializeField, Min(0f)] private float pulseSpeed = 12f;
    [Tooltip("How much bigger it gets at the top of a pulse (0.25 = 25%).")]
    [SerializeField, Min(0f)] private float pulseAmount = 0.25f;

    public IngredientType Type { get; private set; }
    public int Laps { get; private set; }
    public IngredientState State { get; private set; } = IngredientState.InCrate;

    private int maxLaps;
    private float followSpeed;
    private Vector3 target;
    private Vector3 baseScale;
    private TintSet tint;
    private Coroutine hop;        // the running hop, so a catch zone can stop it
    private SphereCollider body;  // trigger collider: lets bowls and the pot catch it

    /// <summary>
    /// Builds an ingredient: the downloaded model if the type has one, otherwise a
    /// coloured greybox shape (cube, sphere...).
    /// </summary>
    public static Ingredient Create(IngredientType type, Material baseMaterial, float size,
        int maxLaps, float followSpeed)
    {
        GameObject go;
        if (type.ModelPrefab != null)
        {
            go = new GameObject(type.DisplayName);
            ModelFit.Spawn(type.ModelPrefab, go.transform, size * type.ModelScale, false,
                type.ModelRotation, false);
        }
        else
        {
            go = GameObject.CreatePrimitive(type.Shape);
            go.name = type.DisplayName;
            Destroy(go.GetComponent<Collider>()); // taps hit crates, not food
            go.transform.localScale = Vector3.one * size;
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = baseMaterial;
            r.material.color = type.Color; // .material = a copy just for this ingredient
        }

        Ingredient item = go.AddComponent<Ingredient>();
        item.Type = type;
        item.maxLaps = maxLaps;
        item.followSpeed = followSpeed;
        item.baseScale = go.transform.localScale;
        item.target = go.transform.position;
        item.tint = new TintSet(go); // after the colour is set, so "original" = the food colour

        // A small trigger sphere, so the physics catch zones on bowls and the pot notice it.
        // A trigger never pushes anything; Ignore Raycast keeps taps going to the crates.
        item.body = go.AddComponent<SphereCollider>();
        item.body.isTrigger = true;
        item.body.radius = 0.5f * size / Mathf.Max(0.0001f, go.transform.localScale.x);
        go.layer = TriggerCatcher.IgnoreRaycastLayer;
        return item;
    }

    /// <summary>Released from the crate: leave the crate and wait at a queue point.</summary>
    public void SetQueued(Vector3 queuePoint)
    {
        transform.SetParent(null, true); // keep the world position, stop following the crate
        State = IngredientState.Queued;
        target = queuePoint;
    }

    /// <summary>The conveyor calls this every frame with the point to move towards.</summary>
    public void SetTarget(Vector3 point) => target = point;

    public void EnterLoop() => State = IngredientState.OnLoop;

    /// <summary>One more lap done: fade a bit more towards the wilt colour.</summary>
    public void AddLap()
    {
        Laps++;
        if (maxLaps > 0)
            tint.LerpTo(wiltColor, (float)Laps / maxLaps);
    }

    /// <summary>Fully wilted look (used by the compost pot).</summary>
    /// <summary>Fresh again (Pixie Helper, Frost Charm): laps back to 0 and the original colour.</summary>
    public void ResetLaps()
    {
        Laps = 0;
        tint.Restore();
        transform.localScale = baseScale;
    }

    /// <summary>Parked on the Enchanted Shelf: it waits there and is not moved by the belt.</summary>
    public void Park(Vector3 spot, float time, float height) => HopTo(spot, time, height, null);

    public void ShowWilted()
    {
        transform.localScale = baseScale;
        tint.LerpTo(wiltColor, 1f);
    }

    /// <summary>Jump along a parabola to 'end', then call onLanded.</summary>
    public void HopTo(Vector3 end, float time, float height, System.Action onLanded)
    {
        State = IngredientState.Hopping;
        transform.localScale = baseScale; // stop any pulse mid-way
        if (hop != null) StopCoroutine(hop);
        hop = StartCoroutine(Juice.Hop(transform, end, time, height, onLanded));
    }

    /// <summary>
    /// A catch zone caught it in the air: stop the hop (so its onLanded never runs twice)
    /// and switch the collider off, because it has arrived.
    /// </summary>
    public void Caught()
    {
        if (hop != null) StopCoroutine(hop);
        hop = null;
        if (body != null) body.enabled = false;
    }

    private void Update()
    {
        if (State != IngredientState.Queued && State != IngredientState.OnLoop) return;

        // MoveTowards never overshoots, so food glides smoothly to its slot and stays there.
        transform.position = Vector3.MoveTowards(transform.position, target, followSpeed * Time.deltaTime);

        // Last lap before wilting: pulse as a warning. |sin| keeps it from shrinking.
        bool lastLap = maxLaps > 0 && Laps == maxLaps - 1 && State == IngredientState.OnLoop;
        if (lastLap)
            transform.localScale = baseScale * (1f + pulseAmount * Mathf.Abs(Mathf.Sin(Time.time * pulseSpeed)));
    }
}
