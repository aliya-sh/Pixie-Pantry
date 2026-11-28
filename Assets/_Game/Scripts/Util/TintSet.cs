using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tints every material of an object (and its children) while keeping its texture.
/// It remembers each material's original colour, so a tint is always measured from
/// the original and never "stacks" (darker and darker each frame).
///
/// Runtime only: renderer.materials makes copies of the materials, and doing that in
/// edit mode would leak copies into the scene.
/// </summary>
public class TintSet
{
    // URP Lit uses _BaseColor, glTF models use baseColorFactor, old shaders use _Color.
    private static readonly int[] ColorProps =
    {
        Shader.PropertyToID("_BaseColor"),
        Shader.PropertyToID("baseColorFactor"),
        Shader.PropertyToID("_Color")
    };

    private struct Entry
    {
        public Material material;
        public int property;
        public Color original;
    }

    private readonly List<Entry> entries = new List<Entry>();

    public TintSet(GameObject root)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("TintSet is runtime only; ignored in edit mode.");
            return;
        }

        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            // Particle systems have their own colours; leave them alone.
            if (r is ParticleSystemRenderer) continue;

            foreach (Material m in r.materials) // .materials = this object's own copies
            {
                foreach (int prop in ColorProps)
                {
                    if (!m.HasProperty(prop)) continue;
                    entries.Add(new Entry { material = m, property = prop, original = m.GetColor(prop) });
                    break; // use the first colour property found
                }
            }
        }
    }

    /// <summary>Blend from the original colour towards 'color' (t = 0 original, 1 full colour).</summary>
    public void LerpTo(Color color, float t)
    {
        foreach (Entry e in entries)
        {
            if (e.material == null) continue;
            Color c = Color.Lerp(e.original, color, t);
            c.a = e.original.a; // keep transparency as it was
            e.material.SetColor(e.property, c);
        }
    }

    /// <summary>Brightness: 1 = original, 0.5 = half as bright.</summary>
    public void Multiply(float k)
    {
        foreach (Entry e in entries)
        {
            if (e.material == null) continue;
            Color c = e.original * k;
            c.a = e.original.a;
            e.material.SetColor(e.property, c);
        }
    }

    /// <summary>Back to the original colours.</summary>
    public void Restore() => Multiply(1f);
}
