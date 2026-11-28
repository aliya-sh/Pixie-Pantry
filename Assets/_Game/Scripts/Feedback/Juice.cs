using System.Collections;
using UnityEngine;

/// <summary>
/// Tiny animation helpers written as coroutines (no DOTween allowed).
/// Each method returns an IEnumerator; the caller runs it with StartCoroutine(...).
/// Every loop checks "t == null" because an object can be destroyed mid-animation.
/// </summary>
public static class Juice
{
    /// <summary>
    /// Scale bump: grows by 'amount' and back to baseScale. A negative amount squashes.
    /// </summary>
    public static IEnumerator Pop(Transform t, Vector3 baseScale, float amount, float dur)
    {
        for (float time = 0f; time < dur; time += Time.deltaTime)
        {
            if (t == null) yield break;
            float k = time / dur;
            // sin(pi*k) goes 0 -> 1 -> 0, so the pop always ends back at the base size.
            t.localScale = baseScale * (1f + amount * Mathf.Sin(Mathf.PI * k));
            yield return null;
        }
        if (t != null) t.localScale = baseScale;
    }

    /// <summary>
    /// Random wobble on X and Z (the camera looks down, so Y movement is hard to see),
    /// fading out, then back to exactly baseLocalPos.
    /// </summary>
    public static IEnumerator Shake(Transform t, Vector3 baseLocalPos, float amp, float dur)
    {
        for (float time = 0f; time < dur; time += Time.deltaTime)
        {
            if (t == null) yield break;
            float fade = 1f - time / dur;
            Vector2 r = Random.insideUnitCircle * amp * fade;
            t.localPosition = baseLocalPos + new Vector3(r.x, 0f, r.y);
            yield return null;
        }
        // Return to the given slot, not to where the shake started.
        if (t != null) t.localPosition = baseLocalPos;
    }

    /// <summary>
    /// Parabola jump to 'end' (world space), then calls onLanded.
    /// Height formula 4h*k(1-k) is 0 at the start and end and exactly h in the middle.
    /// </summary>
    public static IEnumerator Hop(Transform t, Vector3 end, float dur, float height, System.Action onLanded)
    {
        if (t == null) yield break;
        Vector3 start = t.position;
        for (float time = 0f; time < dur; time += Time.deltaTime)
        {
            if (t == null) yield break;
            float k = time / dur;
            t.position = Vector3.Lerp(start, end, k) + Vector3.up * (4f * height * k * (1f - k));
            yield return null;
        }
        if (t == null) yield break;
        t.position = end;
        onLanded?.Invoke();
    }

    /// <summary>Smooth slide of localPosition to target (used when crates move forward).</summary>
    public static IEnumerator MoveLocal(Transform t, Vector3 target, float dur)
    {
        if (t == null) yield break;
        Vector3 start = t.localPosition;
        for (float time = 0f; time < dur; time += Time.deltaTime)
        {
            if (t == null) yield break;
            float k = Mathf.SmoothStep(0f, 1f, time / dur);
            t.localPosition = Vector3.Lerp(start, target, k);
            yield return null;
        }
        if (t != null) t.localPosition = target;
    }
}
