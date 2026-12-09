using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Restyles the level's inventory (InventoryCanvas) at runtime into the evidence strip of Design/UI_Spec.md (4.3),
// leaving the prefab and the handlers that drop items into it untouched. Each item is moved onto a tilted paper
// mount with its name underneath; a new one drops into place and keeps a brass dot until it is opened in Inspect.
// The strip hides under the case board; DialogueSkin fades the whole canvas during conversations.
public class InventoryHud : MonoBehaviour
{
    const string CanvasName = "InventoryCanvas";
    const int SortingOrder = 25;   // over the objective (20), under the chapter card (30) and everything that opens

    static readonly Vector2 StripPosition = new Vector2(40, -152);   // under the objective block
    const float StripWidth = 136f;
    const float StripHeader = 52f;   // the strip is this plus one item and its gap per item
    const float StripAlpha = 0.8f;
    const float StripBorderAlpha = 0.2f;
    static readonly Vector2 HeaderPosition = new Vector2(0, -18);
    static readonly Vector2 HeaderSize = new Vector2(StripWidth, 24);
    const int ListTop = 44;
    const float MountTilt = 2f;   // degrees, alternating left and right down the strip
    const float HideSeconds = 0.15f;
    const float HoverVolume = 0.25f;

    // Items, the gap between them and where the name sits under the item's centre. Past five they shrink to fit.
    const int RoomyCount = 5;
    static readonly (float item, float gap, float labelY) Roomy = (96f, 40f, -62f);
    static readonly (float item, float gap, float labelY) Compact = (72f, 32f, -50f);

    readonly List<Slot> slots = new List<Slot>();

    RectTransform strip;
    CanvasGroup stripGroup;
    RectTransform content;
    VerticalLayoutGroup layout;
    CanvasGroup hud;
    AudioSource sfx;
    AudioClip hoverSound;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

    static void Attach()
    {
        var canvas = GameObject.Find(CanvasName);
        if (canvas == null || canvas.GetComponent<InventoryHud>() != null) return;
        canvas.AddComponent<InventoryHud>();   // destroyed with the scene, like the canvas
    }

    // A new item waits to drop until the player can see the strip.
    bool Visible => hud.alpha >= 1f && stripGroup.alpha >= 1f;

    void Start()
    {
        GetComponent<Canvas>().sortingOrder = SortingOrder;
        UIBuild.ConfigureScaler(GetComponent<CanvasScaler>());   // match 0.5, like the objective it lines up with
        hud = TryGetComponent(out CanvasGroup group) ? group : gameObject.AddComponent<CanvasGroup>();   // DialogueSkin fades it

        // The prefab nests Border (the notepad) > List > Content, and the handlers instantiate items into Content.
        layout = GetComponentInChildren<VerticalLayoutGroup>();
        content = (RectTransform)layout.transform;
        var list = (RectTransform)content.parent;
        strip = (RectTransform)list.parent;
        BuildStrip();

        UIBuild.Stretch(list);
        list.localScale = Vector3.one;
        list.GetComponent<RectMask2D>().enabled = false;   // it would clip the tilted mounts, their drop and the names
        UIBuild.Stretch(content);
        layout.padding = new RectOffset(0, 0, ListTop, 0);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childForceExpandHeight = false;   // keep items at the top instead of spreading them down the strip

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        hoverSound = Resources.Load<AudioClip>("Audio/UIHover");

        Resize();
    }

    void BuildStrip()
    {
        strip.GetComponent<Image>().enabled = false;   // the teammates' notepad stays in the prefab, just unseen
        strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(0f, 1f);
        strip.anchoredPosition = StripPosition;
        stripGroup = strip.gameObject.AddComponent<CanvasGroup>();

        var fill = UIBuild.Panel("Strip", strip, UIBuild.WithAlpha(UIBuild.InkPanel, StripAlpha), raycast: false);
        fill.SetAsFirstSibling();   // behind List
        UIBuild.Stretch(fill);
        UIBuild.Border(fill, UIBuild.WithAlpha(UIBuild.Paper, StripBorderAlpha), 1f);

        var header = UIBuild.Text("Header", fill, "EVIDENCE", UIBuild.Fonts.Label, 16f, UIBuild.Graphite, 12f);
        header.rectTransform.anchorMin = header.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        header.rectTransform.anchoredPosition = HeaderPosition;
        header.rectTransform.sizeDelta = HeaderSize;
    }

    void Update()
    {
        // Anything in Content that is not a slot yet is an item a handler just added.
        for (int i = 0; i < content.childCount; i++)
        {
            var child = content.GetChild(i);
            if (!child.TryGetComponent(out Slot _)) Mount((RectTransform)child, i);
        }

        float shown = CaseBoard.IsOpen ? 0f : 1f;
        stripGroup.alpha = Mathf.MoveTowards(stripGroup.alpha, shown, Time.unscaledDeltaTime / HideSeconds);
    }

    void Mount(RectTransform item, int index)
    {
        var slot = new GameObject("Slot", typeof(RectTransform), typeof(CanvasGroup)).AddComponent<Slot>();
        slot.transform.SetParent(content, false);
        slot.transform.SetSiblingIndex(index);
        slot.Build(this, item, slots.Count % 2 == 0 ? -MountTilt : MountTilt);
        slots.Add(slot);
        Resize();
        slot.StartCoroutine(slot.Drop());
    }

    void Resize()
    {
        var size = slots.Count > RoomyCount ? Compact : Roomy;
        layout.spacing = size.gap;
        strip.sizeDelta = new Vector2(StripWidth, StripHeader + slots.Count * (size.item + size.gap));
        foreach (var slot in slots) slot.Resize(size.item, size.labelY);
    }

    void PlayHover() => sfx.PlayOneShot(hoverSound, HoverVolume * GameSettings.EffectsVolume);

    // One item in the strip: the paper mount it sits on, its name and the dot that marks it as not yet opened.
    sealed class Slot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        const float MountMargin = 4f;   // paper showing round the item
        const float MatteWidth = 2f;
        const float MountAlpha = 0.9f;
        const float BarWidth = 4f;
        const float DotSize = 14f;
        static readonly Vector2 LabelSize = new Vector2(136, 28);   // tall enough for Oswald's line, or TMP lays out nothing
        const float HoverScale = 1.06f;
        const float HoverSeconds = 0.1f;
        const float DropHeight = 40f;
        const float DropTilt = 12f;
        const float DropSeconds = 0.35f;

        // A click never selects the item, so Enter and Space can't open Inspect over the board or a conversation.
        static readonly Navigation NoNavigation = new Navigation { mode = Navigation.Mode.None };

        InventoryHud owner;
        RectTransform mount;
        RectTransform item;
        GameObject bar;
        TextMeshProUGUI label;   // only for items that open in Inspect, like the dot
        GameObject dot;
        string itemKey;
        float restTilt;
        bool hovered;
        float hoverProgress;

        public void Build(InventoryHud hud, RectTransform heldItem, float tilt)
        {
            owner = hud;
            item = heldItem;
            restTilt = tilt;

            mount = UIBuild.Panel("Mount", transform, UIBuild.WithAlpha(UIBuild.Paper, MountAlpha), raycast: false);
            var matte = new GameObject("Matte", typeof(RectTransform)).GetComponent<RectTransform>();
            matte.SetParent(mount, false);
            UIBuild.Stretch(matte);
            matte.offsetMin = Vector2.one * (MountMargin - MatteWidth);
            matte.offsetMax = -matte.offsetMin;
            UIBuild.Border(matte, UIBuild.Soot, MatteWidth);

            // Scaled rather than resized, so the item's own Button child keeps its place on it.
            item.SetParent(mount, false);
            UIBuild.Place(item, Vector2.zero, item.sizeDelta);
            item.localRotation = Quaternion.identity;
            item.GetComponentInChildren<Button>().navigation = NoNavigation;

            var barRect = UIBuild.Panel("Bar", mount, UIBuild.Brass, raycast: false);
            barRect.anchorMin = Vector2.zero;
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 0.5f);
            barRect.offsetMin = Vector2.zero;
            barRect.offsetMax = new Vector2(BarWidth, 0f);
            bar = barRect.gameObject;
            bar.SetActive(false);

            if (!item.TryGetComponent(out InspectableItem inspectable)) return;
            itemKey = inspectable.ItemKey;

            var dotRect = UIBuild.Panel("Unopened", mount, UIBuild.Brass, raycast: false);
            dotRect.GetComponent<Image>().sprite = UITextures.Dot;
            dotRect.anchorMin = dotRect.anchorMax = Vector2.one;   // centred on the top-right corner
            dotRect.anchoredPosition = Vector2.zero;
            dotRect.sizeDelta = Vector2.one * DotSize;
            dot = dotRect.gameObject;

            label = UIBuild.Text("Label", transform, inspectable.title, UIBuild.Fonts.Label, 18f, UIBuild.Graphite, 4f,
                FontStyles.UpperCase);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        public void Resize(float itemSize, float labelY)
        {
            ((RectTransform)transform).sizeDelta = Vector2.one * itemSize;
            mount.sizeDelta = Vector2.one * (itemSize + 2f * MountMargin);
            item.localScale = Vector3.one * (itemSize / item.rect.width);
            if (label != null) UIBuild.Place(label.rectTransform, new Vector2(0f, labelY), LabelSize);
        }

        /// <summary>Drops the mount in from above at a steep angle once the strip is on screen.</summary>
        public IEnumerator Drop()
        {
            var group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            while (!owner.Visible) yield return null;
            group.alpha = 1f;
            yield return UITween.Run(DropSeconds, UITween.EaseOutBack, k =>
            {
                mount.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(DropHeight, 0f, k));
                mount.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(DropTilt, restTilt, k));
            });
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            owner.PlayHover();
            bar.SetActive(true);
            if (label != null) label.color = UIBuild.Paper;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            bar.SetActive(false);
            if (label != null) label.color = UIBuild.Graphite;
        }

        void Update()
        {
            hoverProgress = Mathf.MoveTowards(hoverProgress, hovered ? 1f : 0f, Time.unscaledDeltaTime / HoverSeconds);
            mount.localScale = Vector3.one * Mathf.Lerp(1f, HoverScale, UITween.EaseOutCubic(hoverProgress));

            if (dot != null && dot.activeSelf && InspectUI.Instance != null && InspectUI.Instance.WasOpened(itemKey))
            {
                dot.SetActive(false);
            }
        }
    }
}
