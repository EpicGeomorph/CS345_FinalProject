using UnityEngine;

// The ink-black letterbox bars of a cinematic moment (Cinematic.Focus): they slide in from the top and bottom edges
// and back out on Release. Their canvas sits over the world and the HUD but under the dialogue, so the dialogue
// box and its own top bar stay readable on top of them. Made the first time they are needed in a scene.
public class CinematicBars : MonoBehaviour
{
    const int SortingOrder = 32;     // over the HUD (20, 25) and the chapter card (30), under the dialogue's bar (33) and box (35)
    const float BarHeight = 120f;    // UI pixels on the 1920x1080 canvas
    const float InSeconds = 0.8f;
    const float OutSeconds = 0.6f;

    static CinematicBars instance;

    RectTransform top;
    RectTransform bottom;
    bool wanted;
    float shown;                     // 0 = off screen, 1 = fully in

    /// <summary>Slides the bars in or out, making them first if this scene has none yet.</summary>
    public static void Show(bool show)
    {
        if (instance == null)
        {
            if (!show) return;
            instance = new GameObject("CinematicBars").AddComponent<CinematicBars>(); // destroyed with the scene
        }
        instance.wanted = show;
        instance.enabled = true;
    }

    void Awake()
    {
        UIBuild.OverlayCanvas(gameObject, SortingOrder, clickable: false);
        top = Bar("Top", 1f);
        bottom = Bar("Bottom", 0f);
    }

    RectTransform Bar(string name, float edge)
    {
        var bar = UIBuild.Panel(name, transform, UIBuild.InkPanel, raycast: false);   // the dialogue's own top bar is ink too, so they join
        bar.anchorMin = new Vector2(0f, edge);
        bar.anchorMax = new Vector2(1f, edge);
        bar.pivot = new Vector2(0.5f, edge);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = Vector2.zero;
        return bar;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        shown = Mathf.MoveTowards(shown, wanted ? 1f : 0f, Time.unscaledDeltaTime / (wanted ? InSeconds : OutSeconds));
        var size = new Vector2(0f, BarHeight * UITween.EaseInOutCubic(shown));
        top.sizeDelta = size;
        bottom.sizeDelta = size;
        if (!wanted && shown <= 0f) enabled = false; // nothing to move until the next Show
    }
}
