using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One garden crate on the Pantry Shelf. It holds ingredients until it is tapped while
/// it is the front crate of its lane. A leaf-covered crate hides its food until it
/// reaches the front. Crates are built in code at runtime by Crate.Create().
/// </summary>
public class Crate : MonoBehaviour
{
    [Header("Body size")]
    [SerializeField, Min(0.1f)] private float bodyWidth = 1.8f;
    [SerializeField, Min(0.01f)] private float bodyHeight = 0.3f;
    [SerializeField, Min(0.1f)] private float bodyDepth = 0.85f;
    [Tooltip("Tap area is this much bigger than the body on X and Z (easier to hit).")]
    [SerializeField, Min(0f)] private float tapPadding = 0.1f;

    [Header("Ingredients")]
    [Tooltip("Gap between the centres of the food items in the crate.")]
    [SerializeField, Min(0.1f)] private float itemSpacing = 0.55f;
    [Tooltip("How far the food sinks into the crate.")]
    [SerializeField, Min(0f)] private float itemSink = 0.08f;

    [Header("Leaf cover")]
    [SerializeField, Min(0f)] private float coverExtraWidth = 0.05f;
    [SerializeField, Min(0.01f)] private float coverHeight = 0.5f;
    [SerializeField, Min(0.01f)] private float coverDepth = 0.9f;
    [SerializeField, Min(0f)] private float coverLift = 0.2f;

    [Header("Feedback")]
    [Tooltip("Brightness of crates that are not at the front (1 = normal).")]
    [SerializeField, Range(0f, 1f)] private float backBrightness = 0.55f;
    [Tooltip("Pop when a covered crate is revealed.")]
    [SerializeField] private float revealPop = 0.15f;
    [Tooltip("Negative = squash when a tap is refused.")]
    [SerializeField] private float rejectSquash = -0.12f;
    [SerializeField, Min(0.01f)] private float popTime = 0.2f;
    [SerializeField, Min(0f)] private float shakeAmount = 0.15f;
    [SerializeField, Min(0.01f)] private float shakeTime = 0.25f;

    private readonly List<Ingredient> items = new List<Ingredient>();
    private GameObject cover;
    private TintSet bodyTint;
    private Coroutine popRoutine;
    private Coroutine shakeRoutine;
    private Coroutine slideRoutine;

    /// <summary>The lane this crate sits in (set by CrateLane.Add).</summary>
    public CrateLane Lane { get; set; }
    public int ItemCount => items.Count;
    public bool IsCovered => cover != null;

    /// <summary>Builds a crate: model (or brown box), tap collider, food items and leaf cover.</summary>
    public static Crate Create(CrateData data, GameObject cratePrefab, Material crateMat,
        Material coverMat, Material ingredientMat, float ingredientSize, int maxLaps, float followSpeed)
    {
        var root = new GameObject("Crate");
        Crate crate = root.AddComponent<Crate>();

        // Body: the downloaded crate model fitted to the width, or a flat brown box.
        GameObject body;
        float top;
        if (cratePrefab != null)
        {
            body = ModelFit.Spawn(cratePrefab, root.transform, crate.bodyWidth, true, Vector3.zero, true);
            ModelFit.TryGetBounds(body, out Bounds b);
            top = b.max.y - root.transform.position.y; // world top -> height above the root
        }
        else
        {
            body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            Destroy(body.GetComponent<Collider>()); // the root has the one tap collider
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(crate.bodyWidth, crate.bodyHeight, crate.bodyDepth);
            body.transform.localPosition = new Vector3(0f, crate.bodyHeight / 2f, 0f);
            body.GetComponent<Renderer>().sharedMaterial = crateMat;
            top = crate.bodyHeight;
        }
        crate.bodyTint = new TintSet(body);

        // One BoxCollider on the root covers body + food, so a tap anywhere on it counts.
        var col = root.AddComponent<BoxCollider>();
        float colHeight = top + ingredientSize;
        col.size = new Vector3(crate.bodyWidth + crate.tapPadding, colHeight, crate.bodyDepth + crate.tapPadding);
        col.center = new Vector3(0f, colHeight / 2f, 0f);

        // Food in a row across the crate, centred: x = (i - (n-1)/2) * spacing.
        int n = data.Ingredients.Count;
        for (int i = 0; i < n; i++)
        {
            Ingredient item = Ingredient.Create(data.Ingredients[i], ingredientMat, ingredientSize, maxLaps, followSpeed);
            item.transform.SetParent(root.transform, false);
            item.transform.localPosition = new Vector3((i - (n - 1) / 2f) * crate.itemSpacing,
                top + ingredientSize / 2f - crate.itemSink, 0f);
            crate.items.Add(item);
        }

        // Leaf cover: a green lid; the food under it is hidden until the crate is revealed.
        if (data.Covered)
        {
            crate.cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.cover.name = "Leaf Cover";
            Destroy(crate.cover.GetComponent<Collider>());
            crate.cover.transform.SetParent(root.transform, false);
            crate.cover.transform.localScale = new Vector3(crate.bodyWidth + crate.coverExtraWidth, crate.coverHeight, crate.coverDepth);
            crate.cover.transform.localPosition = new Vector3(0f, top + crate.coverLift, 0f);
            crate.cover.GetComponent<Renderer>().sharedMaterial = coverMat;
            foreach (Ingredient item in crate.items) item.gameObject.SetActive(false);
        }
        return crate;
    }

    /// <summary>Front crates are full brightness; crates behind are dimmed. Reaching the front reveals a covered crate.</summary>
    public void SetFront(bool front)
    {
        bodyTint.Multiply(front ? 1f : backBrightness);
        if (front && IsCovered) Reveal();
    }

    private void Reveal()
    {
        Destroy(cover);
        cover = null;
        foreach (Ingredient item in items) item.gameObject.SetActive(true);
        Pop(revealPop);
    }

    /// <summary>Hands all ingredients to the caller (the conveyor) and leaves the crate empty.</summary>
    public List<Ingredient> Release()
    {
        var released = new List<Ingredient>(items);
        items.Clear();
        return released;
    }

    /// <summary>"No room!": squash and shake. Nothing is lost.</summary>
    public void PlayReject()
    {
        Pop(rejectSquash);
        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        if (slideRoutine != null) StopCoroutine(slideRoutine);
        // Shake around local (0,0,0): only the front crate can be tapped, and the front
        // row is at local zero. Using the current position could freeze a mid-slide spot.
        shakeRoutine = StartCoroutine(Juice.Shake(transform, Vector3.zero, shakeAmount, shakeTime));
    }

    /// <summary>Slides to a row position in the lane (stops any earlier slide first).</summary>
    public void SlideTo(Vector3 localTarget, float time)
    {
        if (slideRoutine != null) StopCoroutine(slideRoutine);
        slideRoutine = StartCoroutine(Juice.MoveLocal(transform, localTarget, time));
    }

    private void Pop(float amount)
    {
        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(Juice.Pop(transform, Vector3.one, amount, popTime));
    }
}
