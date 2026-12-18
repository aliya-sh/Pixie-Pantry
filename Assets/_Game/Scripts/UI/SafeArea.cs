using UnityEngine;

/// <summary>
/// Fits this RectTransform to the part of the screen nothing covers (Screen.safeArea):
/// no notch, punch-hole camera, rounded corner or gesture bar. Put it on a full-screen
/// child of the Canvas and build the HUD or menu inside it; backgrounds and dim overlays
/// stay outside it, so they still reach the very edges of the screen.
///
/// Anchors are fractions of the screen, so this works with any Canvas Scaler setting.
/// It re-checks every frame (cheap: four numbers compared) because the safe area changes
/// when the phone rotates, when the Device Simulator switches device, or when a foldable opens.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    [Tooltip("Keep clear of the notch / status bar at the top.")]
    [SerializeField] private bool top = true;
    [Tooltip("Keep clear of the gesture bar / home indicator at the bottom.")]
    [SerializeField] private bool bottom = true;
    [SerializeField] private bool left = true;
    [SerializeField] private bool right = true;

    private RectTransform rect;
    private Rect lastSafe;
    private Vector2Int lastScreen;

    /// <summary>Raised after the area changed (layouts that measure themselves can listen).</summary>
    public event System.Action Changed;

    private void OnEnable()
    {
        rect = (RectTransform)transform;
        Apply(true);
    }

    private void Update() => Apply(false);

    private void Apply(bool force)
    {
        Rect safe = Screen.safeArea;
        var screen = new Vector2Int(Screen.width, Screen.height);
        if (!force && safe == lastSafe && screen == lastScreen) return;
        lastSafe = safe;
        lastScreen = screen;
        if (screen.x <= 0 || screen.y <= 0) return;

        // Screen pixels -> 0..1 anchors.
        Vector2 min = safe.position;
        Vector2 max = safe.position + safe.size;
        min.x = left ? min.x / screen.x : 0f;
        min.y = bottom ? min.y / screen.y : 0f;
        max.x = right ? max.x / screen.x : 1f;
        max.y = top ? max.y / screen.y : 1f;

        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Changed?.Invoke();
    }
}
