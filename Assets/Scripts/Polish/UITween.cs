using System.Collections;
using UnityEngine;

// Coroutine helpers that run on unscaled game time, so they keep working if the game is paused
// (Time.timeScale = 0) and stay in step with the frames being drawn.
public static class UITween
{
    public static IEnumerator Fade(CanvasGroup group, float target, float seconds)
    {
        float start = group.alpha;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
        {
            group.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        group.alpha = target;
    }

    public static IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            yield return null;
        }
    }
}
