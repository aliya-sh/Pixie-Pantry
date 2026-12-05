using System.Collections;
using UnityEngine;

/// <summary>
/// A screen or pop-up that appears and disappears with a short animation: the backdrop
/// fades while the content pops in (scale 0.85 → 1 with a slight overshoot).
/// A hidden panel is SetActive(false), so it costs nothing and catches no taps.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class UIPanel : MonoBehaviour
{
    [Tooltip("The part that pops (e.g. the card). Empty = the whole panel only fades.")]
    [SerializeField] private RectTransform content;
    [SerializeField, Range(0.5f, 1f)] private float startScale = 0.85f;

    private CanvasGroup group;
    private Coroutine routine;

    public bool IsVisible { get; private set; }

    /// <summary>Raised when a Hide animation has finished.</summary>
    public event System.Action Hidden;

    private void Awake() => group = GetComponent<CanvasGroup>();

    public void SetContent(RectTransform popPart) => content = popPart;

    public void Show()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        gameObject.SetActive(true);
        transform.SetAsLastSibling(); // in front of everything else on the canvas
        IsVisible = true;
        group.blocksRaycasts = true;
        group.interactable = true;
        Run(ShowRoutine());
    }

    public void Hide()
    {
        if (!gameObject.activeInHierarchy) { IsVisible = false; return; }
        IsVisible = false;
        group.interactable = false; // no double taps while it fades out
        Run(HideRoutine());
    }

    /// <summary>Hidden at once, without animation (used when a screen is built).</summary>
    public void HideInstant()
    {
        IsVisible = false;
        gameObject.SetActive(false);
    }

    private IEnumerator ShowRoutine()
    {
        float time = UITheme.Active.PanelTime;
        group.alpha = 0f;
        if (content != null)
        {
            content.localScale = Vector3.one * startScale;
            StartCoroutine(UITween.Scale(content, startScale, 1f, time * 1.3f, true));
        }
        yield return UITween.Fade(group, 0f, 1f, time);
    }

    private IEnumerator HideRoutine()
    {
        float time = UITheme.Active.PanelTime * 0.7f;
        if (content != null) StartCoroutine(UITween.Scale(content, 1f, 0.92f, time, false));
        yield return UITween.Fade(group, group.alpha, 0f, time);
        gameObject.SetActive(false);
        Hidden?.Invoke();
    }

    private void Run(IEnumerator r)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(r);
    }
}
