using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Keeps the whole board visible on every screen shape. An orthographic camera's size is
/// half the visible HEIGHT, so on a phone taller than 16:9 the visible width shrinks and
/// the sides of the loop were cut off. This raises the size just enough that
/// 'boardHalfWidth' world units are always visible to the left and right of the centre.
/// On 16:9 and wider screens (tablets) it keeps the designed size.
/// Sits on the Cinemachine camera, because Cinemachine tells the real camera its size.
/// </summary>
[RequireComponent(typeof(CinemachineCamera))]
public class CameraFit : MonoBehaviour
{
    [Tooltip("Orthographic size the scene was designed with (1080 × 1920).")]
    [SerializeField, Min(0.1f)] private float designSize = 9f;
    [Tooltip("Half the width that must always be visible, in world units (the loop is 4 + half the belt).")]
    [SerializeField, Min(0.1f)] private float boardHalfWidth = 4.7f;

    private CinemachineCamera vcam;
    private float lastAspect = -1f;

    private void Awake()
    {
        vcam = GetComponent<CinemachineCamera>();
        Apply();
    }

    // Cheap check each frame: only does work when the screen shape changes (rotation,
    // Device Simulator switching phones, a foldable opening).
    private void Update() => Apply();

    private void Apply()
    {
        if (Screen.height <= 0) return;
        float aspect = (float)Screen.width / Screen.height;
        if (Mathf.Approximately(aspect, lastAspect)) return;
        lastAspect = aspect;

        float size = Mathf.Max(designSize, boardHalfWidth / aspect);
        LensSettings lens = vcam.Lens;
        lens.OrthographicSize = size;
        vcam.Lens = lens;

        // Cinemachine passes the size on in LateUpdate; set the real camera now as well, so
        // anything that measures the screen in Start (the compost tag) already sees it.
        Camera main = Camera.main;
        if (main != null && main.orthographic) main.orthographicSize = size;
    }
}
