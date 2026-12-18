using System.Collections;
using UnityEngine;
using TMPro;
using Unity.Cinemachine;

/// <summary>
/// All the "juice": sounds, particles, camera shake and number pops. It only LISTENS to
/// GameEvents, so the gameplay code never needs to know any of this exists.
/// Feedback types used: sound, particles, camera shake, number pops (4 of the 3 needed).
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class GameFeedback : MonoBehaviour
{
    [Header("Sound clips (empty = generated tone)")]
    [SerializeField] private AudioClip releaseClip;
    [SerializeField] private AudioClip chimeClip;
    [SerializeField] private AudioClip rejectClip;
    [SerializeField] private AudioClip wiltClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;

    [Header("Fallback tones")]
    [SerializeField] private GeneratedTone releaseTone = new GeneratedTone(520f, 780f, 0.12f, 18f, 0.4f);
    [SerializeField] private GeneratedTone chimeTone = new GeneratedTone(880f, 1320f, 0.25f, 10f, 0.4f);
    [SerializeField] private GeneratedTone rejectTone = new GeneratedTone(220f, 150f, 0.2f, 8f, 0.5f);
    [SerializeField] private GeneratedTone wiltTone = new GeneratedTone(400f, 200f, 0.3f, 6f, 0.45f);
    [SerializeField] private GeneratedTone winTone = new GeneratedTone(660f, 1320f, 0.6f, 3f, 0.45f);
    [SerializeField] private GeneratedTone loseTone = new GeneratedTone(330f, 110f, 0.6f, 3f, 0.5f);

    [Header("Music (optional)")]
    [SerializeField] private AudioClip musicClip;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.35f;

    [Header("Serve streak")]
    [Tooltip("Serves closer together than this count as a streak.")]
    [SerializeField, Min(0f)] private float streakWindow = 2f;
    [Tooltip("Highest number of semitones the chime climbs.")]
    [SerializeField, Min(0)] private int maxStreak = 6;

    [Header("Particles")]
    [SerializeField] private ParticleSystem serveBurst;
    [SerializeField] private ParticleSystem wiltPuff;
    [SerializeField, Min(0)] private int serveBurstCount = 24;
    [SerializeField, Min(0)] private int wiltPuffCount = 14;
    [SerializeField] private Color serveColor = Color.white;
    [SerializeField] private Color wiltColor = new Color(0.45f, 0.33f, 0.22f);

    [Header("Camera shake (Cinemachine impulse)")]
    [Tooltip("Sends the shake to the CinemachineCamera's Impulse Listener. Empty = the old code shake on cameraTransform.")]
    [SerializeField] private CinemachineImpulseSource impulse;
    [Tooltip("Only used when there is no impulse source (fallback).")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField, Min(0f)] private float rejectShake = 0.12f;
    [SerializeField, Min(0f)] private float loseShake = 0.35f;
    [SerializeField, Min(0.01f)] private float rejectShakeTime = 0.2f;
    [SerializeField, Min(0.01f)] private float loseShakeTime = 0.45f;

    [Header("Number pops")]
    [Tooltip("The Canvas RectTransform the pop texts are created in.")]
    [SerializeField] private RectTransform popLayer;
    [SerializeField, Min(1)] private float popSize = 58f;
    [SerializeField] private float popRise = 120f;
    [SerializeField, Min(0.05f)] private float popTime = 0.7f;
    [SerializeField] private Color servedColor = new Color(1f, 0.95f, 0.6f);
    [SerializeField] private Color noRoomColor = new Color(1f, 0.45f, 0.45f);
    [SerializeField] private Color wiltedTextColor = new Color(0.85f, 0.7f, 0.55f);
    [SerializeField] private Color outlineColor = new Color(0.17f, 0.14f, 0.31f);
    [Tooltip("Outline thickness as a fraction of the letter (TextMeshPro outline width).")]
    [SerializeField, Range(0f, 0.5f)] private float outlineWidth = 0.22f;
    [Tooltip("Size of the pop text box in reference pixels.")]
    [SerializeField] private Vector2 popBox = new Vector2(600f, 100f);

    private Material popMaterial;  // outlined font material shared by all pops
    private SimplePool<TextMeshProUGUI> popPool; // pops are re-used, never destroyed
    private AudioSource sfx;       // one-shots at normal pitch
    private AudioSource chime;     // its own source, because its pitch changes with the streak
    private Camera cam;
    private Vector3 cameraBasePos;
    private Coroutine shakeRoutine;
    private int serveStreak;
    private float lastServeTime = -999f;
    private int bowlCombo;
    private float lastBowlTime = -999f;

    private void Awake()
    {
        sfx = GetComponent<AudioSource>();
        sfx.playOnAwake = false;
        chime = gameObject.AddComponent<AudioSource>();
        chime.playOnAwake = false;
        // Route through the mixer's SFX group, so the Settings slider controls these sounds.
        sfx.outputAudioMixerGroup = AudioManager.Instance.SfxGroup;
        chime.outputAudioMixerGroup = AudioManager.Instance.SfxGroup;

        // Any empty clip slot gets a generated tone, so every event still makes a sound.
        if (releaseClip == null) releaseClip = releaseTone.Build("Release Tone");
        if (chimeClip == null) chimeClip = chimeTone.Build("Chime Tone");
        if (rejectClip == null) rejectClip = rejectTone.Build("Reject Tone");
        if (wiltClip == null) wiltClip = wiltTone.Build("Wilt Tone");
        if (winClip == null) winClip = winTone.Build("Win Tone");
        if (loseClip == null) loseClip = loseTone.Build("Lose Tone");

        if (musicClip != null)
        {
            AudioSource music = gameObject.AddComponent<AudioSource>();
            music.clip = musicClip;
            music.loop = true;
            music.volume = musicVolume;
            music.Play();
        }

        cam = Camera.main;
        if (cameraTransform == null && cam != null) cameraTransform = cam.transform;
        if (cameraTransform != null) cameraBasePos = cameraTransform.localPosition;
        BuildPopMaterial();
    }

    private void OnEnable()
    {
        GameEvents.CrateReleased += OnCrateReleased;
        GameEvents.CrateRejected += OnCrateRejected;
        GameEvents.IngredientServed += OnIngredientServed;
        GameEvents.BowlServed += OnBowlServed;
        GameEvents.IngredientWilted += OnIngredientWilted;
        GameEvents.LevelWon += OnLevelWon;
        GameEvents.LevelLost += OnLevelLost;
        GameEvents.IngredientRefreshed += OnRefreshed;
        GameEvents.BoosterUsed += OnBoosterUsed;
    }

    private void OnDisable()
    {
        GameEvents.CrateReleased -= OnCrateReleased;
        GameEvents.CrateRejected -= OnCrateRejected;
        GameEvents.IngredientServed -= OnIngredientServed;
        GameEvents.BowlServed -= OnBowlServed;
        GameEvents.IngredientWilted -= OnIngredientWilted;
        GameEvents.LevelWon -= OnLevelWon;
        GameEvents.LevelLost -= OnLevelLost;
        GameEvents.IngredientRefreshed -= OnRefreshed;
        GameEvents.BoosterUsed -= OnBoosterUsed;
    }

    private void OnRefreshed(Ingredient item)
    {
        chime.pitch = 1.5f;
        chime.PlayOneShot(chimeClip);
        Emit(serveBurst, item.transform.position, serveBurstCount / 2, servedColor);
        Pop("Fresh!", item.transform.position, servedColor);
    }

    private void OnBoosterUsed() => sfx.PlayOneShot(releaseClip);

    // ---------- Event reactions ----------

    private void OnCrateReleased(Crate crate) => sfx.PlayOneShot(releaseClip);

    private void OnCrateRejected(Crate crate)
    {
        sfx.PlayOneShot(rejectClip);
        Shake(rejectShake, rejectShakeTime);
        Haptics.Tap(); // felt as well as seen (Settings > Vibration)
        Pop("No room!", crate.transform.position, noRoomColor);
    }

    private void OnIngredientServed(Ingredient item, Bowl bowl)
    {
        // Quick serves raise the chime one semitone each: pitch = 2^(n/12).
        serveStreak = Time.time - lastServeTime <= streakWindow ? Mathf.Min(serveStreak + 1, maxStreak) : 0;
        lastServeTime = Time.time;
        chime.pitch = Mathf.Pow(2f, serveStreak / 12f);
        chime.PlayOneShot(chimeClip);
    }

    private void OnBowlServed(Bowl bowl)
    {
        bowlCombo = Time.time - lastBowlTime <= streakWindow ? bowlCombo + 1 : 1;
        lastBowlTime = Time.time;
        Emit(serveBurst, bowl.ReceivePoint.position, serveBurstCount, serveColor);
        Haptics.Tap();
        Pop(bowlCombo > 1 ? $"Served! x{bowlCombo}" : "Served!", bowl.transform.position, servedColor);
    }

    private void OnIngredientWilted(Ingredient item)
    {
        sfx.PlayOneShot(wiltClip);
        Emit(wiltPuff, item.transform.position, wiltPuffCount, wiltColor);
        Pop("Wilted!", item.transform.position, wiltedTextColor);
    }

    private void OnLevelWon(int stars, float time)
    {
        sfx.PlayOneShot(winClip);
        GameManager.Instance.Audio.PlayWinJingle(); // a little fanfare on top
        Haptics.Strong();
    }

    private void OnLevelLost(LoseReason reason)
    {
        sfx.PlayOneShot(loseClip);
        GameManager.Instance.Audio.PlayLoseJingle(); // a sad little tune on top
        Shake(loseShake, loseShakeTime);
        Haptics.Strong();
    }

    // ---------- Helpers ----------

    private void Shake(float amount, float time)
    {
        // Cinemachine: the impulse source sends a signal, the camera's Impulse Listener
        // shakes the view, and the brain puts the camera back afterwards by itself.
        if (impulse != null)
        {
            impulse.ImpulseDefinition.ImpulseDuration = time;
            impulse.GenerateImpulseWithForce(amount);
            return;
        }
        if (cameraTransform == null) return;
        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        // Always back to the saved start position, so shakes never drift the camera.
        shakeRoutine = StartCoroutine(Juice.Shake(cameraTransform, cameraBasePos, amount, time));
    }

    private static void Emit(ParticleSystem ps, Vector3 position, int count, Color color)
    {
        if (ps == null) return;
        // Emit() spawns particles right now at this spot, without moving the system.
        var p = new ParticleSystem.EmitParams
        {
            position = position,
            applyShapeToPosition = true,
            startColor = color
        };
        ps.Emit(p, count);
    }

    /// <summary>A floating word above a world position that rises and fades out.</summary>
    private void Pop(string message, Vector3 worldPos, Color color)
    {
        if (popLayer == null || cam == null) return;

        // World -> screen -> canvas position (null camera because the canvas is Overlay).
        Vector2 screen = cam.WorldToScreenPoint(worldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(popLayer, screen, null, out Vector2 local);

        // Pooled: a sleeping pop text is woken up instead of creating a new one.
        if (popPool == null) popPool = new SimplePool<TextMeshProUGUI>(CreatePop);
        TextMeshProUGUI text = popPool.Get();
        text.transform.SetAsLastSibling(); // drawn on top of the HUD
        text.text = message;
        text.color = color;
        text.rectTransform.anchoredPosition = local;

        StartCoroutine(RiseAndFade(text));
    }

    private TextMeshProUGUI CreatePop()
    {
        TextMeshProUGUI text = UIFactory.Text("Pop", popLayer, "", popSize, Color.white, TextAlignmentOptions.Center, true);
        text.rectTransform.sizeDelta = popBox;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        if (popMaterial != null) text.fontSharedMaterial = popMaterial;
        return text;
    }

    /// <summary>
    /// One outlined copy of the font material, shared by every pop. Setting the outline on
    /// each text instead would make a new material for every pop.
    /// </summary>
    private void BuildPopMaterial()
    {
        TMP_FontAsset fontAsset = UITheme.Active.Font;
        if (fontAsset == null) return;
        popMaterial = new Material(fontAsset.material) { name = "Pop Outline" };
        popMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
        popMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
        popMaterial.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
        popMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, outlineWidth * 0.5f); // keeps letters fat inside the outline
    }

    private void OnDestroy()
    {
        if (popMaterial != null) Destroy(popMaterial);
    }

    private IEnumerator RiseAndFade(TMP_Text text)
    {
        Vector2 start = text.rectTransform.anchoredPosition;
        Color c = text.color;
        for (float t = 0f; t < popTime; t += Time.deltaTime)
        {
            if (text == null) yield break;
            float k = t / popTime;
            text.rectTransform.anchoredPosition = start + Vector2.up * (popRise * k);
            c.a = 1f - k * k; // stays readable at first, then fades quickly
            text.color = c;
            yield return null;
        }
        popPool.Release((TextMeshProUGUI)text); // back to sleep, ready for the next pop
    }
}
