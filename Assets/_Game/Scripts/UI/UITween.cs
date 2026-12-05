using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Small UI animations as coroutines. They use Time.unscaledDeltaTime, so menus still
/// animate while the game is paused (Time.timeScale = 0). Juice is for the game world;
/// UITween is for screens.
/// </summary>
public static class UITween
{
    /// <summary>Ease that overshoots a little and settles: a friendly "pop".</summary>
    public static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        t -= 1f;
        return 1f + c3 * t * t * t + c1 * t * t;
    }

    public static float EaseOutCubic(float t)
    {
        t = 1f - t;
        return 1f - t * t * t;
    }

    public static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            if (group == null) yield break;
            group.alpha = Mathf.Lerp(from, to, EaseOutCubic(t / duration));
            yield return null;
        }
        if (group != null) group.alpha = to;
    }

    /// <summary>Scales from 'from' to 'to'; with overshoot it pops slightly past and settles.</summary>
    public static IEnumerator Scale(Transform target, float from, float to, float duration, bool overshoot)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            if (target == null) yield break;
            float k = t / duration;
            float eased = overshoot ? EaseOutBack(k) : EaseOutCubic(k);
            target.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, eased);
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one * to;
    }

    /// <summary>Slides a RectTransform between two anchored positions.</summary>
    public static IEnumerator Move(RectTransform target, Vector2 from, Vector2 to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            if (target == null) yield break;
            target.anchoredPosition = Vector2.LerpUnclamped(from, to, EaseOutBack(t / duration));
            yield return null;
        }
        if (target != null) target.anchoredPosition = to;
    }

    /// <summary>Counts a number up, e.g. coins earned: "+0" → "+52".</summary>
    public static IEnumerator CountUp(TMP_Text text, int from, int to, float duration, string format)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            if (text == null) yield break;
            int value = Mathf.RoundToInt(Mathf.Lerp(from, to, EaseOutCubic(t / duration)));
            text.text = string.Format(format, value);
            yield return null;
        }
        if (text != null) text.text = string.Format(format, to);
    }

    /// <summary>A quick bump bigger and back, e.g. when a counter changes.</summary>
    public static IEnumerator Punch(Transform target, float amount, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            if (target == null) yield break;
            target.localScale = Vector3.one * (1f + amount * Mathf.Sin(Mathf.PI * t / duration));
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
    }
}
