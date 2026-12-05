using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Makes a button feel physical: it sinks when pressed and springs back with a small pop
/// when released. It also announces every click (AnyClicked) so the audio system can play
/// one click sound for all buttons without each button knowing about audio.
/// </summary>
[RequireComponent(typeof(Button))]
public class ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    /// <summary>Raised for every click on any button that has this component.</summary>
    public static event System.Action AnyClicked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => AnyClicked = null;

    private Button button;
    private Coroutine routine;
    private bool pressed;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(() => AnyClicked?.Invoke());
    }

    private void OnDisable()
    {
        // A button hidden mid-press must not come back shrunk.
        pressed = false;
        transform.localScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.interactable) return;
        pressed = true;
        UITheme theme = UITheme.Active;
        Animate(UITween.Scale(transform, transform.localScale.x, theme.PressScale, theme.PressTime, false));
    }

    public void OnPointerUp(PointerEventData eventData) => Release();

    public void OnPointerExit(PointerEventData eventData) => Release();

    private void Release()
    {
        if (!pressed) return;
        pressed = false;
        Animate(UITween.Scale(transform, transform.localScale.x, 1f, UITheme.Active.PressTime * 3f, true));
    }

    private void Animate(IEnumerator tween)
    {
        if (!isActiveAndEnabled) return;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(tween);
    }
}
