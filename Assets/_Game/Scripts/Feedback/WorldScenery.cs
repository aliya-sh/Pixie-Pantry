using UnityEngine;

/// <summary>
/// Dresses the board for the current world when a level starts: ground and sky colours, the
/// sun's colour and brightness, the decoration models, and floating particles (petals,
/// pollen, fireflies, snow or sparkles). Called once by GameplayManager.Start; it only
/// changes looks, never the rules.
/// </summary>
public class WorldScenery : MonoBehaviour
{
    [Header("Scene parts it recolours (wired by the builder)")]
    [SerializeField] private Renderer ground;
    [SerializeField] private Camera cam;
    [SerializeField] private Light sun;
    [Tooltip("Soft round particle material (the same one the feedback bursts use).")]
    [SerializeField] private Material particleMaterial;

    [Header("Floating particles")]
    [Tooltip("Centre of the box the particles appear in (above the board).")]
    [SerializeField] private Vector3 effectCentre = new Vector3(0f, 4f, 1.5f);
    [Tooltip("Size of that box: wide and deep enough to cover the whole screen.")]
    [SerializeField] private Vector3 effectArea = new Vector3(11f, 1f, 16f);
    [SerializeField, Min(0.01f)] private float effectSize = 0.12f;

    [Header("Props")]
    [Tooltip("Props are pushed sideways until they fit inside ±this x. Keep it just under " +
             "CameraFit's board half-width (4.7), which is always visible on every screen.")]
    [SerializeField, Min(0.5f)] private float keepInsideHalfWidth = 4.6f;

    public void Apply(WorldEnvironment world)
    {
        if (world == null) return; // no worlds set up: keep the scene as built

        // renderer.material makes a copy for this scene only, so the saved Ground material
        // keeps its colour (the scene is reloaded on every restart anyway).
        if (ground != null) ground.material.color = world.GroundColor;
        if (cam != null) cam.backgroundColor = world.SkyColor;
        if (sun != null)
        {
            sun.color = world.LightColor;
            sun.intensity = world.LightIntensity;
        }
        RenderSettings.ambientLight = world.AmbientColor;

        PlaceProps(world);
        if (world.Effect != AmbientEffect.None && particleMaterial != null) MakeEffect(world);
    }

    private void PlaceProps(WorldEnvironment world)
    {
        var root = new GameObject("World Props").transform;
        root.SetParent(transform, false);
        foreach (PropSpot spot in world.Props)
        {
            if (spot == null || spot.model == null) continue;
            var anchor = new GameObject(spot.model.name).transform;
            anchor.SetParent(root, false);
            anchor.position = spot.position;
            // Scaled so its largest side is spot.size, standing on the ground.
            ModelFit.Spawn(spot.model, anchor, spot.size, true, new Vector3(0f, spot.turnY, 0f), false);
            KeepOnScreen(anchor);
        }
    }

    /// <summary>
    /// Slides a prop sideways so its whole model is inside the always-visible width.
    /// The camera only tilts around X, so world x is screen x. Without this a wide model
    /// near the edge was half cut off on tall, narrow phones.
    /// </summary>
    private void KeepOnScreen(Transform anchor)
    {
        Renderer[] renderers = anchor.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

        float shift = 0f;
        if (b.max.x > keepInsideHalfWidth) shift = keepInsideHalfWidth - b.max.x;
        else if (b.min.x < -keepInsideHalfWidth) shift = -keepInsideHalfWidth - b.min.x;
        anchor.position += new Vector3(shift, 0f, 0f);
    }

    /// <summary>
    /// One looping particle system over the board. Each effect only changes a few numbers:
    /// how fast the particles fall, how long they live and how much they wander.
    /// </summary>
    private void MakeEffect(WorldEnvironment world)
    {
        var go = new GameObject("Ambient " + world.Effect);
        go.transform.SetParent(transform, false);
        go.transform.position = effectCentre;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // set up first, then play

        // falling speed (gravity), lifetime, wander (noise), size multiplier
        float gravity = 0f, life = 6f, wander = 0.3f, size = 1f;
        switch (world.Effect)
        {
            case AmbientEffect.Petals: gravity = 0.02f; life = 8f; wander = 0.5f; size = 1.3f; break;
            case AmbientEffect.Pollen: gravity = 0f; life = 7f; wander = 0.4f; size = 0.7f; break;
            case AmbientEffect.Fireflies: gravity = -0.005f; life = 5f; wander = 0.8f; size = 1.1f; break;
            case AmbientEffect.Snow: gravity = 0.05f; life = 9f; wander = 0.25f; size = 1f; break;
            case AmbientEffect.Sparkles: gravity = 0f; life = 1.6f; wander = 0.1f; size = 1.2f; break;
        }

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.prewarm = true; // the effect is already everywhere when the level appears
        main.startLifetime = life;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(effectSize * size * 0.6f, effectSize * size * 1.2f);
        main.startColor = world.EffectColor;
        main.gravityModifier = gravity;
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = world.EffectRate;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = effectArea;

        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = wander;
        noise.frequency = 0.3f;

        // Fade in and out, so particles never pop on or off.
        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
        ps.Play();
    }
}
