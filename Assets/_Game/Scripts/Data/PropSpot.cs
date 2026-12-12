using System;
using UnityEngine;

/// <summary>One decoration model placed on the board (a tree, a windmill, a lantern...).</summary>
[Serializable]
public class PropSpot
{
    [Tooltip("The model to place. Empty = skipped.")]
    public GameObject model;
    [Tooltip("Where it stands on the ground (world units). Keep it off the loop, the crates and the HUD.")]
    public Vector3 position;
    [Tooltip("Size of its largest side, in world units.")]
    [Min(0.05f)] public float size = 1f;
    [Tooltip("Turn around the up axis, in degrees.")]
    public float turnY;

    public PropSpot(GameObject model, Vector3 position, float size, float turnY)
    {
        this.model = model;
        this.position = position;
        this.size = size;
        this.turnY = turnY;
    }
}
