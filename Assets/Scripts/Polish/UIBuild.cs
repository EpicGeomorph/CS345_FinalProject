using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Small helpers for building UI in code (used by the fade, the "E" prompt, hotspot glow and the ending).
public static class UIBuild
{
    public static readonly Color Paper = new Color(0.93f, 0.89f, 0.80f);

    /// <summary>A screen-space overlay canvas on its own object, scaled for 1920x1080.</summary>
    public static Canvas OverlayCanvas(GameObject host, int sortingOrder, bool clickable)
    {
        var canvas = host.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = host.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        if (clickable) host.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Panel(string name, Transform parent, Color color, bool raycast = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return go.GetComponent<RectTransform>();
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string value, float size, Color color, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>Four thin lines around a rect, like a frame or a rubber stamp. Returns their images.</summary>
    public static Image[] Border(RectTransform rect, Color color, float width)
    {
        Vector2[] mins = { new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0) };
        Vector2[] maxs = { new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(1, 1) };
        var lines = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            var line = Panel("Border", rect, color, raycast: false);
            line.anchorMin = mins[i];
            line.anchorMax = maxs[i];
            line.sizeDelta = i < 2 ? new Vector2(0, width) : new Vector2(width, 0);
            line.anchoredPosition = Vector2.zero;
            lines[i] = line.GetComponent<Image>();
        }
        return lines;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
