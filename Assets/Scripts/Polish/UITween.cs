using System;
using System.Collections;
using UnityEngine;

// Coroutine helpers that run on unscaled game time, so they keep working if the game is paused
// (Time.timeScale = 0) and stay in step with the frames being drawn. The easing curves take and
// return 0-1 progress, and can be handed to Run, Move, Scale and Rotate.
public static class UITween
{
    // The longest frame a tween counts. A scene load stalls one frame for most of a second; counted in full,
    // that frame would finish the fade, iris or title that opens the new scene before it is ever drawn.
    const float MaxStep = 0.05f;

    static float Step => Mathf.Min(Time.unscaledDeltaTime, MaxStep);

    public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

    public static float EaseInCubic(float t) => t * t * t;

    public static float EaseInOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

    public static float EaseInQuad(float t) => t * t;

    /// <summary>Overshoots the end by about 10% before settling, for things that drop or pop into place.</summary>
    public static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    /// <summary>Calls apply with eased progress every frame for the given time, ending on exactly 1.</summary>
    public static IEnumerator Run(float seconds, Func<float, float> ease, Action<float> apply)
    {
        for (float t = 0f; t < 1f; t += Step / seconds)
        {
            apply(ease(t));
            yield return null;
        }
        apply(1f);
    }

    public static IEnumerator Move(RectTransform rect, Vector2 target, float seconds, Func<float, float> ease)
    {
        Vector2 start = rect.anchoredPosition;   // read when the tween starts, not when it is made
        yield return Run(seconds, ease, k => rect.anchoredPosition = Vector2.LerpUnclamped(start, target, k));
    }

    public static IEnumerator Scale(Transform transform, float target, float seconds, Func<float, float> ease)
    {
        Vector3 start = transform.localScale;
        yield return Run(seconds, ease, k => transform.localScale = Vector3.LerpUnclamped(start, Vector3.one * target, k));
    }

    /// <summary>Turns to a z angle in degrees, the short way round.</summary>
    public static IEnumerator Rotate(Transform transform, float targetDegrees, float seconds, Func<float, float> ease)
    {
        float start = transform.localEulerAngles.z;
        float turn = Mathf.DeltaAngle(start, targetDegrees);
        yield return Run(seconds, ease, k => transform.localRotation = Quaternion.Euler(0f, 0f, start + turn * k));
    }

    public static IEnumerator Fade(CanvasGroup group, float target, float seconds)
    {
        float start = group.alpha;
        for (float t = 0f; t < 1f; t += Step / seconds)
        {
            group.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        group.alpha = target;
    }

    public static IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Step)
        {
            yield return null;
        }
    }
}
