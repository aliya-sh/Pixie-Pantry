using UnityEngine;

/// <summary>
/// Spawns a downloaded model and makes it fit a given size, whatever scale the
/// artist exported it at. This is why models from different packs line up.
/// </summary>
public static class ModelFit
{
    /// <param name="targetSize">Wanted size of the largest side, in the parent's units.</param>
    /// <param name="sitOnGround">True: bottom at the parent's y. False: centred on it.</param>
    /// <param name="horizontalOnly">True: measure only width/depth (good for flat things like crates).</param>
    public static GameObject Spawn(GameObject prefab, Transform parent, float targetSize,
        bool sitOnGround, Vector3 rotation, bool horizontalOnly)
    {
        if (prefab == null) return null;

        GameObject model = Object.Instantiate(prefab, parent);
        model.name = prefab.name;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(rotation);
        model.transform.localScale = Vector3.one;

        // Tapping uses our own colliders, so the model's colliders would only get in the way.
        // Destroy() is not allowed in edit mode (the scene builder), so use DestroyImmediate there.
        foreach (Collider col in model.GetComponentsInChildren<Collider>())
        {
            if (Application.isPlaying) Object.Destroy(col);
            else Object.DestroyImmediate(col);
        }

        if (!TryGetBounds(model, out Bounds b)) return model;

        // Renderer bounds are in world units; divide by the parent's scale to get local units.
        float parentScale = parent != null ? parent.lossyScale.x : 1f;
        float size = horizontalOnly ? Mathf.Max(b.size.x, b.size.z)
                                    : Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        size /= parentScale;
        if (size > 0.0001f)
            model.transform.localScale = Vector3.one * (targetSize / size);

        // Measure again after scaling, then move the model so it is centred on the parent.
        TryGetBounds(model, out b);
        Vector3 anchor = parent != null ? parent.position : Vector3.zero;
        float yOffset = sitOnGround ? anchor.y - b.min.y : anchor.y - b.center.y;
        model.transform.position += new Vector3(anchor.x - b.center.x, yOffset, anchor.z - b.center.z);
        return model;
    }

    /// <summary>Combined world bounds of every renderer under 'go'. False if there are none.</summary>
    public static bool TryGetBounds(GameObject go, out Bounds bounds)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        bounds = new Bounds(go.transform.position, Vector3.zero);
        if (renderers.Length == 0) return false;

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return true;
    }
}
