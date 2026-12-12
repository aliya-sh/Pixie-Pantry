using System;
using UnityEngine;

/// <summary>
/// A physics trigger zone that catches hopping food (course topic: physics, trigger-based
/// collisions). Bowls and the Compost Pot put one on their landing point. When food's
/// collider enters the zone, Unity calls OnTriggerEnter, and the owner decides what to do.
///
/// Trigger messages need a Rigidbody on at least one of the two objects. The zone gets a
/// KINEMATIC Rigidbody: it never falls and is never pushed, and it never moves at all, so
/// no Rigidbody is ever moved by its Transform. The food only has a trigger collider.
/// </summary>
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public class TriggerCatcher : MonoBehaviour
{
    /// <summary>Raised when an ingredient's collider enters the zone.</summary>
    public event Action<Ingredient> Caught;

    /// <summary>Adds a catch zone of the given world-space radius to a GameObject.</summary>
    public static TriggerCatcher Add(GameObject go, float worldRadius)
    {
        var zone = go.GetComponent<SphereCollider>();
        if (zone == null) zone = go.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        // The radius is in local units, so divide by the object's scale.
        float scale = Mathf.Max(0.0001f, go.transform.lossyScale.x);
        zone.radius = worldRadius / scale;

        var body = go.GetComponent<Rigidbody>();
        if (body == null) body = go.AddComponent<Rigidbody>();
        body.isKinematic = true; // physics never moves it
        body.useGravity = false;

        go.layer = IgnoreRaycastLayer; // taps go to crates, never to this zone
        var catcher = go.GetComponent<TriggerCatcher>();
        return catcher != null ? catcher : go.AddComponent<TriggerCatcher>();
    }

    /// <summary>Unity's built-in "Ignore Raycast" layer.</summary>
    public const int IgnoreRaycastLayer = 2;

    private void OnTriggerEnter(Collider other)
    {
        // The collider is on the ingredient's root, but GetComponentInParent also covers children.
        Ingredient item = other.GetComponentInParent<Ingredient>();
        if (item != null) Caught?.Invoke(item);
    }
}
