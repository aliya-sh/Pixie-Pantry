using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Turns 3D models into small UI pictures at runtime: each ingredient's model becomes the
/// icon on the Order Board, and Queen Mirabel's head becomes Pip's portrait. A hidden
/// "photo studio" (a camera far away from the board) photographs the model once into a
/// texture; the result is cached, so every icon is made only once per session.
/// The icons always match the real models, with no extra image files.
/// </summary>
public static class ModelIcons
{
    private const int Size = 160;                                          // icon texture size in pixels
    private const int Supersample = 2;                                     // rendered this many times bigger, then shrunk (smooth edges without MSAA)
    private static readonly Vector3 Studio = new Vector3(5000f, 0f, 5000f); // far outside the main camera's view

    private static readonly Dictionary<Object, Sprite> Cache = new Dictionary<Object, Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache()
    {
        foreach (Sprite s in Cache.Values)
        {
            if (s == null) continue;
            Object.Destroy(s.texture);
            Object.Destroy(s);
        }
        Cache.Clear();
    }

    /// <summary>Icon of an ingredient: its model, or its greybox shape in its colour.</summary>
    public static Sprite Ingredient(IngredientType type, Material baseMaterial)
    {
        if (type == null) return null;
        if (Cache.TryGetValue(type, out Sprite cached) && cached != null) return cached;

        Ingredient item = global::Ingredient.Create(type, baseMaterial, 1f, 0, 0f);
        item.enabled = false; // it is only posing for the photo
        Sprite sprite = Photograph(item.gameObject, new Vector3(0f, 0.75f, -1f), Vector3.zero, 0.62f, UITheme.Active.Panel);
        Dispose(item.gameObject);
        Cache[type] = sprite;
        return sprite;
    }

    /// <summary>
    /// Destroy only happens at the end of the frame, so when several pictures are taken in
    /// one frame (a whole list of cards) the earlier models would still stand in the studio
    /// and photobomb the next one. Hiding it first takes it out of the picture at once.
    /// </summary>
    private static void Dispose(GameObject model)
    {
        model.SetActive(false);
        Object.Destroy(model);
    }

    /// <summary>A whole decoration model (Pixie Garden), seen from a little above, filling the picture.</summary>
    public static Sprite Prop(GameObject prefab)
    {
        if (prefab == null) return null;
        if (Cache.TryGetValue(prefab, out Sprite cached) && cached != null) return cached;

        var holder = new GameObject("Prop Model");
        // Largest side 1 unit, standing on the ground, turned a little so it looks 3D.
        ModelFit.Spawn(prefab, holder.transform, 1f, true, new Vector3(0f, 200f, 0f), false);
        Sprite sprite = Photograph(holder, new Vector3(0f, 1.1f, -1.6f), new Vector3(0f, 0.45f, 0f), 0.62f, UITheme.Active.Panel);
        Dispose(holder);
        Cache[prefab] = sprite;
        return sprite;
    }

    /// <summary>A head-and-shoulders portrait of a character model (Pip / Queen Mirabel).</summary>
    public static Sprite Portrait(GameObject characterPrefab)
    {
        if (characterPrefab == null) return null;
        if (Cache.TryGetValue(characterPrefab, out Sprite cached) && cached != null) return cached;

        var holder = new GameObject("Portrait Model");
        // Fit to 1 unit tall, standing on the ground, turned to face the camera.
        ModelFit.Spawn(characterPrefab, holder.transform, 1f, true, new Vector3(0f, 180f, 0f), false);
        // An animated (skinned) mesh outside the main camera's view can be skipped by Unity;
        // this makes it always draw, so the one-off photo is never blank.
        foreach (SkinnedMeshRenderer skinned in holder.GetComponentsInChildren<SkinnedMeshRenderer>())
            skinned.updateWhenOffscreen = true;
        Sprite sprite = Photograph(holder, new Vector3(0f, 0.78f, -1.4f), new Vector3(0f, 0.74f, 0f), 0.3f, PortraitBackground);
        Dispose(holder);
        Cache[characterPrefab] = sprite;
        return sprite;
    }

    /// <summary>Lilac behind portraits: the same colour as the circles they sit in.</summary>
    public static Color PortraitBackground => Color.Lerp(UITheme.Active.Purple, Color.white, 0.6f);

    /// <summary>
    /// Puts 'subject' in the studio, points a camera at it from 'cameraOffset', renders one
    /// frame into a RenderTexture and copies it into a Texture2D sprite.
    /// </summary>

    private static Sprite Photograph(GameObject subject, Vector3 cameraOffset, Vector3 lookOffset, float orthoSize, Color background)
    {
        subject.transform.position = Studio;

        var camGo = new GameObject("Icon Camera");
        Camera cam = camGo.AddComponent<Camera>();
        cam.enabled = false; // renders only when asked
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        // Transparent background; if the pipeline drops alpha, the cream matches the UI cards anyway.
        // Transparent if the pipeline keeps alpha; otherwise it matches the circle behind the picture.
        cam.backgroundColor = new Color(background.r, background.g, background.b, 0f);
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 10f;
        // Keep the photo as plain as possible. On many Android phones a multisampled (MSAA) or
        // HDR target, or post-processing, makes the read-back below come out empty, so the
        // Pixie Garden showed blank cards. Smooth edges come from rendering bigger instead.
        cam.allowMSAA = false;
        cam.allowHDR = false;
        UniversalAdditionalCameraData urp = camGo.AddComponent<UniversalAdditionalCameraData>();
        urp.renderPostProcessing = false;
        urp.antialiasing = AntialiasingMode.None;
        urp.renderShadows = false;
        urp.requiresDepthTexture = false;
        urp.requiresColorTexture = false;
        camGo.transform.position = Studio + cameraOffset;
        camGo.transform.LookAt(Studio + lookOffset);

        int big = Size * Supersample;
        RenderTexture rt = RenderTexture.GetTemporary(big, big, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 1;
        cam.targetTexture = rt;

        // URP renders a single camera on request; the old Camera.Render() is the fallback.
        var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else cam.Render();

        // Shrink the big render to icon size on the GPU (bilinear = smooth edges), then read it.
        RenderTexture small = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32);
        small.filterMode = FilterMode.Bilinear;
        rt.filterMode = FilterMode.Bilinear;
        Graphics.Blit(rt, small);

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = small;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontUnloadUnusedAsset
        };
        tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        tex.Apply();
        RenderTexture.active = previous;

        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        RenderTexture.ReleaseTemporary(small);
        Object.Destroy(camGo);

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return sprite;
    }
}
