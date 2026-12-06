using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Marks an inspect hotspot with four corner brackets so players can see what to look at (Design/UI_Spec.md, 4.6).
// InspectHotspot adds this itself when its view opens. Unfound spots breathe in paper white and step out in
// oxblood under the pointer; the first click snaps the brackets in, turns them oxblood and pins a FOUND chip on
// the spot. A spot found on an earlier visit opens already settled, faint, with its chip.
[RequireComponent(typeof(InspectHotspot))]
public class HotspotGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    // The hotspot's corners in anchor space, bottom-left round to top-left. The bracket sprite is a bottom-left
    // corner, so each one turns a further quarter.
    static readonly Vector2[] Corners = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
    const float BracketSize = 32f;
    const float BreathSeconds = 1.6f;
    const float BreathMinAlpha = 0.45f;
    const float HoverStep = 4f;      // px outwards
    const float HoverSeconds = 0.1f;
    const float FoundStep = -6f;     // px inwards
    const float FindSeconds = 0.18f;
    const float SeenAlpha = 0.3f;    // found on an earlier visit
    static readonly Vector2 ChipSize = new Vector2(72, 24);

    InspectHotspot hotspot;
    Button button;
    readonly Image[] brackets = new Image[4];
    GameObject chip;
    float step;
    bool settled;   // found: the brackets have stopped breathing and no longer answer the pointer
    bool hovered;
    float hoverProgress;

    void Awake()
    {
        hotspot = GetComponent<InspectHotspot>();
        button = GetComponent<Button>();
        GetComponent<Image>().color = Color.clear;   // the old yellow box; it stays as the spot's click area

        for (int i = 0; i < Corners.Length; i++)
        {
            var bracket = UIBuild.Panel("Bracket", transform, UIBuild.Paper, raycast: false);
            bracket.anchorMin = bracket.anchorMax = Corners[i];
            bracket.pivot = Vector2.zero;   // the sprite's corner, so turning it keeps the corner in place
            bracket.sizeDelta = Vector2.one * BracketSize;
            bracket.localRotation = Quaternion.Euler(0f, 0f, 90f * i);
            brackets[i] = bracket.GetComponent<Image>();
            brackets[i].sprite = UITextures.Bracket;
        }

        var chipRect = UIBuild.Panel("Found", transform, UIBuild.Oxblood, raycast: false);
        chipRect.anchorMin = chipRect.anchorMax = new Vector2(0.5f, 1f);   // astride the spot's top edge
        chipRect.sizeDelta = ChipSize;
        UIBuild.Stretch(UIBuild.Text("Label", chipRect, "FOUND", UIBuild.Fonts.Label, 16f, UIBuild.Paper, 4f).rectTransform);
        chip = chipRect.gameObject;

        settled = hotspot.Found;
        chip.SetActive(settled);
        if (settled) Pose(FoundStep, UIBuild.WithAlpha(UIBuild.Paper, SeenAlpha));
    }

    void OnDisable()
    {
        hovered = false;
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;

    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    void Update()
    {
        if (settled) return;
        if (hotspot.Found)
        {
            settled = true;
            StartCoroutine(Find());
            return;
        }

        bool lit = hovered && button.interactable;
        hoverProgress = Mathf.MoveTowards(hoverProgress, lit ? 1f : 0f, Time.unscaledDeltaTime / HoverSeconds);
        float k = UITween.EaseOutCubic(hoverProgress);
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI / BreathSeconds);
        float alpha = Mathf.Lerp(Mathf.Lerp(BreathMinAlpha, 1f, wave), 1f, k);   // held bright under the pointer
        Pose(HoverStep * k, UIBuild.WithAlpha(Color.Lerp(UIBuild.Paper, UIBuild.Oxblood, k), alpha));
    }

    IEnumerator Find()
    {
        float startStep = step;
        Color startColor = brackets[0].color;
        yield return UITween.Run(FindSeconds, UITween.EaseOutBack, k =>
            Pose(Mathf.LerpUnclamped(startStep, FoundStep, k), Color.Lerp(startColor, UIBuild.Oxblood, k)));
        chip.SetActive(true);
    }

    /// <summary>Sets every bracket's colour and its distance outside the spot's corner (negative: inside).</summary>
    void Pose(float outwards, Color color)
    {
        step = outwards;
        for (int i = 0; i < brackets.Length; i++)
        {
            brackets[i].rectTransform.anchoredPosition = (Corners[i] * 2f - Vector2.one) * outwards;
            brackets[i].color = color;
        }
    }
}
