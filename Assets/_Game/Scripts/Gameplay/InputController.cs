using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Turns a tap/click into "this crate was tapped". It does not decide whether the tap
/// is allowed; GameplayManager listens to CrateTapped and applies the rules.
/// Input is read in Update (never FixedUpdate), so no tap is ever missed.
/// </summary>
public class InputController : MonoBehaviour
{
    [Tooltip("Camera used for the tap ray. Empty = Camera.main.")]
    [SerializeField] private Camera cam;
    [Tooltip("Layers the tap ray can hit.")]
    [SerializeField] private LayerMask tapLayers = ~0;
    [Tooltip("How far the tap ray reaches.")]
    [SerializeField, Min(1f)] private float maxRayDistance = 200f;

    /// <summary>Raised when the player taps a crate (any crate; the rules come later).</summary>
    public event System.Action<Crate> CrateTapped;

    /// <summary>Switched off after a win or loss.</summary>
    public bool InputEnabled { get; set; } = true;

    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    private void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    private void Update()
    {
        if (!InputEnabled || cam == null) return;
        if (!TryGetTap(out Vector2 screenPos)) return;
        if (IsOverUI(screenPos)) return; // a button press must not also tap the crate behind it

        Ray ray = cam.ScreenPointToRay(screenPos);
        // Ignore triggers: the catch zones and the food's trigger spheres must never eat a tap.
        if (Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, tapLayers, QueryTriggerInteraction.Ignore))
        {
            // The collider is on the crate root, but GetComponentInParent also works if it's on a child.
            Crate crate = hit.collider.GetComponentInParent<Crate>();
            if (crate != null) CrateTapped?.Invoke(crate);
        }
    }

    /// <summary>True on the frame a mouse button or finger goes down.</summary>
    private bool TryGetTap(out Vector2 screenPos)
    {
#if ENABLE_INPUT_SYSTEM
        // Pointer = mouse, pen or touchscreen, whichever was used last.
        Pointer pointer = Pointer.current;
        if (pointer != null && pointer.press.wasPressedThisFrame)
        {
            screenPos = pointer.position.ReadValue();
            return true;
        }
#else
        if (Input.GetMouseButtonDown(0))
        {
            screenPos = Input.mousePosition;
            return true;
        }
#endif
        screenPos = default;
        return false;
    }

    /// <summary>Asks the EventSystem if any UI element is under the pointer.</summary>
    private bool IsOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = screenPos };
        uiHits.Clear();
        EventSystem.current.RaycastAll(data, uiHits);
        return uiHits.Count > 0;
    }
}
