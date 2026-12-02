using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Grows a UI element a little while the mouse is over it and shrinks it back when the mouse
// leaves, both with sine ease-in-out. Optionally calls a callback (e.g. a hover sound) on enter.
// Works on its own too: add it to any button in the Inspector and tweak the fields.
public class HoverGrow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] float hoverScale = 1.08f;
    [SerializeField] float seconds = 0.18f;

    Action onEnter;
    Selectable selectable;
    Vector3 baseScale;
    Coroutine tween;

    public void Setup(float scale, float duration, Action enterCallback)
    {
        hoverScale = scale;
        seconds = duration;
        onEnter = enterCallback;
    }

    void Awake()
    {
        baseScale = transform.localScale;
        selectable = GetComponent<Selectable>();
    }

    void OnDisable()
    {
        tween = null;
        transform.localScale = baseScale; // never come back stuck at the hover size
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable()) return;
        onEnter?.Invoke();
        TweenTo(baseScale * hoverScale);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        TweenTo(baseScale);
    }

    void TweenTo(Vector3 target)
    {
        if (!isActiveAndEnabled) return;
        if (tween != null) StopCoroutine(tween);
        tween = StartCoroutine(Tween(target));
    }

    IEnumerator Tween(Vector3 target)
    {
        Vector3 start = transform.localScale; // starts from wherever it is, so quick in/out stays smooth
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
        {
            float eased = -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f; // easeInOutSine
            transform.localScale = Vector3.LerpUnclamped(start, target, eased);
            yield return null;
        }
        transform.localScale = target;
        tween = null;
    }
}
