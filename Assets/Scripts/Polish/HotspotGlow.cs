using UnityEngine;
using UnityEngine.UI;

// A gentle pulsing gold frame around an inspect hotspot so players can see what to click.
// InspectHotspot adds this itself when its view opens. Once the hotspot has been used
// (its Button is no longer interactable) the frame stops pulsing and dims.
[RequireComponent(typeof(Button))]
public class HotspotGlow : MonoBehaviour
{
    static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
    const float FrameWidth = 3f;
    const float PulseSpeed = 2.6f;
    const float MinAlpha = 0.25f;
    const float MaxAlpha = 0.95f;
    const float UsedAlpha = 0.18f;
    const float PulseScale = 0.03f;   // the hotspot grows by up to 3% at the peak of each pulse

    Button button;
    Image[] frame;
    Vector3 baseScale;

    void Awake()
    {
        button = GetComponent<Button>();
        frame = UIBuild.Border((RectTransform)transform, Gold, FrameWidth);
        baseScale = transform.localScale;
    }

    void Update()
    {
        if (!button.interactable)
        {
            SetFrameAlpha(UsedAlpha);
            transform.localScale = baseScale;
            return;
        }
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * PulseSpeed);
        SetFrameAlpha(Mathf.Lerp(MinAlpha, MaxAlpha, wave));
        transform.localScale = baseScale * (1f + PulseScale * wave);
    }

    void SetFrameAlpha(float alpha)
    {
        foreach (var line in frame)
        {
            var c = line.color;
            c.a = alpha;
            line.color = c;
        }
    }
}
