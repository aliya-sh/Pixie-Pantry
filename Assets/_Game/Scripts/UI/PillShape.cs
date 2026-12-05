using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps a rounded Image fully round at both ends (a "pill"), whatever its size: the corner
/// radius is always half the height. Without it, a very large radius on a thin bar is squashed
/// by Unity into a pointed, lens-like shape.
/// </summary>
[RequireComponent(typeof(Image))]
public class PillShape : MonoBehaviour
{
    private Image image;

    private void Awake() => Apply();

    // Called by Unity whenever this RectTransform changes size.
    private void OnRectTransformDimensionsChange() => Apply();

    private void Apply()
    {
        if (image == null) image = GetComponent<Image>();
        float height = ((RectTransform)transform).rect.height;
        if (height <= 0f) return;
        // The sprite's corner is RoundedRadius px; the multiplier scales it to half the height.
        image.pixelsPerUnitMultiplier = UISprites.RoundedRadius / (height * 0.5f);
    }
}
