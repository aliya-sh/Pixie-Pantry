using System.Collections;
using UnityEngine;

/// <summary>
/// Pixie Helper upgrade: a little fairy that flies round the Ribbon Loop. She is built in
/// code: a glowing body with a soft halo, two flapping wings and a sparkly trail. Every
/// 'interval' seconds she darts to the stalest food on the loop and sprinkles it fresh again
/// (its laps go back to 0), which protects it from wilting.
/// </summary>
public class PixieHelper : MonoBehaviour
{
    [Header("Flight")]
    [SerializeField, Min(0.1f)] private float flySpeed = 4.5f;
    [SerializeField, Min(0f)] private float flyHeight = 1.6f;
    [SerializeField, Min(0f)] private float bobAmount = 0.15f;
    [SerializeField, Min(0f)] private float bobSpeed = 5f;
    [Tooltip("Seconds to dart to the food and back when she sprinkles it.")]
    [SerializeField, Min(0.05f)] private float dartTime = 0.35f;

    [Header("Look")]
    [SerializeField] private Color bodyColor = new Color(1f, 0.92f, 0.75f);
    [SerializeField] private Color glowColor = new Color(0.75f, 1f, 0.95f, 0.75f);
    [SerializeField] private Color wingColor = new Color(0.72f, 0.9f, 1f, 0.8f);
    [SerializeField, Min(0f)] private float wingBeatSpeed = 28f;
    [SerializeField, Min(0.01f)] private float size = 0.55f;

    private LoopPath path;
    private LoopConveyor conveyor;
    private Transform cam;
    private Transform leftWing, rightWing;
    private float interval;
    private float distance;
    private float timer;
    private bool darting;

    /// <summary>Creates the fairy and starts her flight around the loop.</summary>
    public static PixieHelper Create(LoopPath path, LoopConveyor conveyor, float interval, Material bodyMaterial)
    {
        var root = new GameObject("Pixie Helper");
        PixieHelper pixie = root.AddComponent<PixieHelper>();
        pixie.path = path;
        pixie.conveyor = conveyor;
        pixie.interval = interval;
        pixie.cam = Camera.main != null ? Camera.main.transform : null;
        pixie.Build(bodyMaterial);
        return pixie;
    }

    private void Build(Material bodyMaterial)
    {
        Material spriteMat = new Material(Shader.Find("Sprites/Default")); // always included in builds

        // Halo: a big soft glow behind her
        Sprite(transform, "Halo", UISprites.Glow, glowColor, Vector3.zero, size * 1.6f, spriteMat, -1);

        // Wings: one sprite each, mirrored, slightly behind the body
        leftWing = Sprite(transform, "Left Wing", UISprites.Wing, wingColor, new Vector3(-0.13f, 0.05f, 0.02f) * size / 0.55f,
            size * 0.7f, spriteMat, 0).transform;
        rightWing = Sprite(transform, "Right Wing", UISprites.Wing, wingColor, new Vector3(0.13f, 0.05f, 0.02f) * size / 0.55f,
            size * 0.7f, spriteMat, 0).transform;
        rightWing.localScale = new Vector3(-rightWing.localScale.x, rightWing.localScale.y, 1f); // mirror

        // Body: a small glowing ball (lit, so it looks round)
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "Body";
        Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(transform, false);
        body.transform.localScale = Vector3.one * size * 0.32f;
        Renderer r = body.GetComponent<Renderer>();
        r.sharedMaterial = bodyMaterial;
        r.material.color = bodyColor; // its own copy

        // Sparkly trail that fades behind her
        TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
        trail.material = spriteMat;
        trail.time = 0.45f;
        trail.widthCurve = AnimationCurve.Linear(0f, size * 0.25f, 1f, 0f);
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(glowColor, 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Color color, Vector3 localPos,
        float worldSize, Material mat, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sharedMaterial = mat;
        sr.sortingOrder = order;
        float spriteSize = sprite.bounds.size.x; // sprites are 1.28 units wide at 100 px per unit
        go.transform.localScale = Vector3.one * (worldSize / spriteSize);
        return sr;
    }

    private void Update()
    {
        // Always face the camera, like a paper cut-out fairy.
        if (cam != null) transform.rotation = cam.rotation;

        // Wings beat: squash their width with a fast sine.
        float beat = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * wingBeatSpeed));
        SetWingWidth(leftWing, beat, 1f);
        SetWingWidth(rightWing, beat, -1f);

        if (darting) return;

        // Fly round the loop (faster than the belt) with a little bob up and down.
        distance = path.Wrap(distance + flySpeed * Time.deltaTime);
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        transform.position = path.PointAt(distance) + Vector3.up * (flyHeight + bob);

        timer += Time.deltaTime;
        if (timer < interval) return;
        timer = 0f;

        Ingredient stalest = conveyor.Stalest();
        if (stalest != null) StartCoroutine(Sprinkle(stalest));
    }

    private static void SetWingWidth(Transform wing, float beat, float mirror)
    {
        Vector3 s = wing.localScale;
        float baseWidth = Mathf.Abs(s.y); // wings were made square, so height = full width
        wing.localScale = new Vector3(baseWidth * beat * mirror, s.y, 1f);
    }

    /// <summary>Darts down to the food, makes it fresh, and flies back up to her path.</summary>
    private IEnumerator Sprinkle(Ingredient target)
    {
        darting = true;
        Vector3 start = transform.position;
        for (float t = 0f; t < dartTime && target != null; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(start, target.transform.position + Vector3.up * 0.4f, t / dartTime);
            yield return null;
        }
        if (target != null)
        {
            target.ResetLaps();
            GameEvents.RaiseIngredientRefreshed(target); // sparkles + "Fresh!" pop + chime
        }
        Vector3 back = path.PointAt(distance) + Vector3.up * flyHeight;
        Vector3 from = transform.position;
        for (float t = 0f; t < dartTime; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(from, back, t / dartTime);
            yield return null;
        }
        darting = false;
    }
}
