using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How one world looks: ground and sky colours, the light, decoration models and floating
/// particles. Every world (five levels each) has its own asset, so the board changes from a
/// spring meadow to a night mill, a frosty cellar and the queen's palace. Only looks:
/// the rules come from the PuzzleLevel.
/// </summary>
[CreateAssetMenu(fileName = "World", menuName = "Pixie Pantry/World Environment")]
public class WorldEnvironment : ScriptableObject
{
    [SerializeField] private string worldName = "New World";

    [Header("Colours and light")]
    [SerializeField] private Color groundColor = new Color(0.93f, 0.90f, 0.99f);
    [Tooltip("Camera background, seen past the edges of the ground.")]
    [SerializeField] private Color skyColor = new Color(0.80f, 0.74f, 0.93f);
    [SerializeField] private Color lightColor = Color.white;
    [SerializeField, Min(0f)] private float lightIntensity = 1.2f;
    [Tooltip("Flat ambient light: how bright the shadowed sides are.")]
    [SerializeField] private Color ambientColor = new Color(0.72f, 0.69f, 0.80f);

    [Header("Mood")]
    [SerializeField] private AmbientEffect effect = AmbientEffect.None;
    [SerializeField] private Color effectColor = Color.white;
    [Tooltip("Particles per second.")]
    [SerializeField, Min(0f)] private float effectRate = 6f;

    [Header("Decoration")]
    [SerializeField] private List<PropSpot> props = new List<PropSpot>();

    public string WorldName => worldName;
    public Color GroundColor => groundColor;
    public Color SkyColor => skyColor;
    public Color LightColor => lightColor;
    public float LightIntensity => lightIntensity;
    public Color AmbientColor => ambientColor;
    public AmbientEffect Effect => effect;
    public Color EffectColor => effectColor;
    public float EffectRate => effectRate;
    public IReadOnlyList<PropSpot> Props => props;

    /// <summary>Filled by the scene builder for a new asset (Inspector tuning is kept on rebuild).</summary>
    public void Configure(string worldName, Color ground, Color sky, Color light, float intensity, Color ambient,
        AmbientEffect effect, Color effectColor, float effectRate, List<PropSpot> props)
    {
        this.worldName = worldName;
        groundColor = ground;
        skyColor = sky;
        lightColor = light;
        lightIntensity = intensity;
        ambientColor = ambient;
        this.effect = effect;
        this.effectColor = effectColor;
        this.effectRate = effectRate;
        this.props = props;
    }
}
