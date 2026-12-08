using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The Inspect popup. Lives on the InspectCanvas prefab (Assets/Fabs/InspectCanvas.prefab).
/// Drop ONE InspectCanvas into each scene that needs inspecting.
///
/// Flow:
///   inventory item (InspectableItem) clicked  ->  InspectUI.Open(item)
///   hotspot (InspectHotspot) clicked          ->  Levelhandler.&lt;methodName&gt;()
///
/// The prefab holds the structure; Restyle gives it the ink-card look of Design/UI_Spec.md (4.6) when it wakes,
/// because that look is drawn from sprites made in code (UITextures) that a prefab cannot store.
/// </summary>
public class InspectUI : MonoBehaviour
{
    // Positions are from the window's centre, in 1920x1080 reference pixels.
    static readonly Vector2 WindowSize = new Vector2(1120, 840);
    const float ToastClearance = 120f;   // the window's bottom edge above the screen's, as at 1080: the toast drops in below it
    const float CardAlpha = 0.96f;
    const float ShadowSpread = 24f;
    const float ShadowAlpha = 0.6f;
    const float DimAlpha = 0.65f;
    static readonly Vector2 TagPosition = new Vector2(-470, 372);
    static readonly Vector2 TagSize = new Vector2(132, 44);
    const float TagTilt = -6f;
    static readonly Vector2 TitlePosition = new Vector2(0, 370);
    static readonly Vector2 TitleSize = new Vector2(800, 52);
    static readonly Vector2 RulePosition = new Vector2(0, 334);
    static readonly Vector2 RuleSize = new Vector2(120, 2);
    static readonly Vector2 WellPosition = new Vector2(0, 40);
    static readonly Vector2 WellSize = new Vector2(900, 520);
    const float WellRuleAlpha = 0.15f;
    const float PictureInset = 16f;
    static readonly Vector2 DescriptionPosition = new Vector2(0, -280);
    static readonly Vector2 DescriptionSize = new Vector2(920, 76);
    const float DescriptionMinSize = 24f;   // shrinks this far before a long description is cut short
    static readonly Vector2 FooterPosition = new Vector2(0, -362);
    static readonly Vector2 FooterSize = new Vector2(1000, 30);
    static readonly Vector2 ClosePosition = new Vector2(470, 370);
    static readonly Vector2 CloseSize = new Vector2(150, 48);
    static readonly Vector2 EscSize = new Vector2(52, 30);
    const float CloseLabelLeft = 16f;
    const float EscRight = 10f;
    static readonly Vector2 DetailPosition = new Vector2(40, -20);
    static readonly Vector2 DetailSize = new Vector2(720, 560);
    const float DetailTilt = 4f;
    static readonly Vector2 DetailPictureMin = new Vector2(32, 72);   // room under the picture for its hint
    static readonly Vector2 DetailPictureMax = new Vector2(-32, -32);
    const float DetailHintY = 36f;

    const float OpenSeconds = 0.2f;
    const float OpenScale = 0.96f;
    const float DimSeconds = 0.15f;
    const float CloseSeconds = 0.14f;
    const float TypeRate = 80f;   // characters per second when a hotspot rewrites the description
    const float HoverVolume = 0.25f;

    public static InspectUI Instance { get; private set; }

    [Header("References (already wired up in the prefab)")]
    [SerializeField] private GameObject popup;                 // dimmer + window, hidden when closed
    [SerializeField] private RectTransform window;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI footerText;
    [SerializeField] private RectTransform viewArea;           // inspect views get spawned in here
    [SerializeField] private Image fallbackImage;              // used when an item only has a sprite
    [SerializeField] private Button closeButton;
    [SerializeField] private Button backgroundButton;          // the dark area around the window

    [Header("Small picture popup (used by hotspots with a Popup Sprite)")]
    [SerializeField] private GameObject detailPopup;
    [SerializeField] private RectTransform detailFrame;
    [SerializeField] private Image detailImage;
    [SerializeField] private TextMeshProUGUI detailHintText;
    [SerializeField] private Button detailCloseButton;         // clicking anywhere on the popup closes it

    [Header("Behaviour")]
    [SerializeField] private bool closeWithEscape = true;
    [SerializeField] private bool closeOnBackgroundClick = true;

    [Header("Sound")]
    [Tooltip("Plays the first time each hotspot is clicked. Leave empty to use Resources/Audio/InspectSparkle.")]
    [SerializeField] private AudioClip discoverSound;
    [SerializeField, Range(0f, 1f)] private float discoverVolume = 0.6f;
    [Tooltip("Plays when an inventory item opens this window and when it is closed. Leave empty to use Resources/Audio/UIClick.")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.5f;
    private AudioSource sfxSource;
    private AudioSource clickSource;
    private AudioClip hoverSound;

    private GameObject currentView;
    private InspectHotspot[] hotspots = Array.Empty<InspectHotspot>();
    private InspectableItem currentItem;
    private Levelhandler levelHandler;

    // Fades and motion. A group that has stopped blocking raycasts is on its way out.
    private CanvasGroup popupGroup;
    private CanvasGroup windowGroup;
    private CanvasGroup detailGroup;
    private Image dimmer;
    private RectTransform exhibitTag;
    private TextMeshProUGUI exhibitText;
    private Coroutine popupMotion;
    private Coroutine detailMotion;
    private Coroutine typing;

    // Remembers which "only once" hotspots were already clicked, so they stay
    // found when the same item is opened again.
    private readonly HashSet<string> usedHotspots = new HashSet<string>();

    // Every hotspot that has been clicked at least once (used for the discover sound).
    private readonly HashSet<string> discoveredHotspots = new HashSet<string>();

    // Every item opened at least once, so the inventory can stop marking it as new.
    private readonly HashSet<string> openedItems = new HashSet<string>();

    public bool IsOpen => popup != null && popup.activeSelf;

    private bool DetailShown => detailPopup != null && detailPopup.activeSelf && detailGroup.blocksRaycasts;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("There is more than one InspectUI in the scene. Only one will be used.");
        }
        Instance = this;

        if (closeButton) closeButton.onClick.AddListener(Close);
        if (backgroundButton) backgroundButton.onClick.AddListener(() => { if (closeOnBackgroundClick) Close(); });
        if (detailCloseButton) detailCloseButton.onClick.AddListener(DismissDetail);

        if (discoverSound == null) discoverSound = Resources.Load<AudioClip>("Audio/InspectSparkle");
        if (clickSound == null) clickSound = Resources.Load<AudioClip>("Audio/UIClick");
        hoverSound = Resources.Load<AudioClip>("Audio/UIHover");
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.ignoreListenerPause = true; // still plays if the game is paused while inspecting

        clickSource = gameObject.AddComponent<AudioSource>();
        clickSource.playOnAwake = false;
        clickSource.spatialBlend = 0f;
        clickSource.ignoreListenerPause = true;

        Restyle();
        HideDetail();
        popup.SetActive(false);
    }

    void Start()
    {
        levelHandler = FindFirstObjectByType<Levelhandler>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (closeWithEscape && IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            // Esc closes the small picture popup first, then the whole Inspect UI.
            if (DetailShown) DismissDetail();
            else Close();
        }
    }

    /// <summary>Opens the popup for an inventory item.</summary>
    public void Open(InspectableItem item)
    {
        if (item == null) return;

        PlayClick(1.0f);

        ClearView();
        HideDetail();
        currentItem = item;
        openedItems.Add(item.ItemKey);

        titleText.text = item.title;
        if (typing != null) StopCoroutine(typing);
        descriptionText.maxVisibleCharacters = int.MaxValue; // a retype cut short by closing would hide the end
        descriptionText.text = item.description;

        int exhibit = CaseBoard.ExhibitNumber(item.ItemKey);
        exhibitTag.gameObject.SetActive(exhibit > 0);
        exhibitText.text = $"EXHIBIT {exhibit:00}";

        if (item.inspectView != null)
        {
            // Custom view prefab: image + clickable hotspots laid out in the editor.
            fallbackImage.gameObject.SetActive(false);
            currentView = Instantiate(item.inspectView, viewArea);

            RectTransform rt = currentView.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.localScale = Vector3.one;
            }

            hotspots = currentView.GetComponentsInChildren<InspectHotspot>(true);
            foreach (InspectHotspot hotspot in hotspots)
            {
                string key = item.ItemKey + "/" + hotspot.gameObject.name;
                hotspot.Bind(this, key, usedHotspots.Contains(key));
            }
        }
        else
        {
            // No view prefab: just show the picture.
            hotspots = Array.Empty<InspectHotspot>();
            fallbackImage.gameObject.SetActive(item.inspectSprite != null);
            fallbackImage.sprite = item.inspectSprite;
        }
        UpdateFooter();

        popup.SetActive(true);
        Restart(ref popupMotion, OpenMotion());
    }

    public void Close() => Close(true);

    private void Close(bool withClick)
    {
        if (!IsOpen || !popupGroup.blocksRaycasts) return; // already shut, or already fading out
        if (withClick) PlayClick(0.85f); // slightly lower pitch than opening
        Restart(ref popupMotion, CloseMotion());
    }

    /// <summary>Shows a picture in the small popup on top of the Inspect window.</summary>
    public void ShowDetail(Sprite sprite)
    {
        if (detailPopup == null || sprite == null) return;
        detailImage.sprite = sprite;
        detailPopup.SetActive(true);
        Restart(ref detailMotion, DetailOpenMotion());
    }

    /// <summary>Hides the small picture popup at once.</summary>
    public void HideDetail()
    {
        if (detailPopup == null) return;
        if (detailMotion != null) StopCoroutine(detailMotion);
        detailPopup.SetActive(false);
    }

    /// <summary>Fades the small picture popup away, for when the player closes it.</summary>
    private void DismissDetail()
    {
        if (DetailShown) Restart(ref detailMotion, DetailCloseMotion());
    }

    /// <summary>Called by InspectHotspot when it is clicked.</summary>
    public void HotspotClicked(InspectHotspot hotspot, string key)
    {
        // Click/sparkle sound, only the first time this box is inspected
        if (discoveredHotspots.Add(key) && discoverSound != null)
        {
            sfxSource.PlayOneShot(discoverSound, discoverVolume * GameSettings.EffectsVolume);
        }

        if (!string.IsNullOrEmpty(hotspot.description))
        {
            descriptionText.text = hotspot.description;
            Restart(ref typing, Retype());
        }

        if (hotspot.onlyOnce)
        {
            usedHotspots.Add(key);
            hotspot.SetUsed();
        }
        UpdateFooter();

        if (!string.IsNullOrEmpty(hotspot.methodName))
        {
            if (string.IsNullOrEmpty(hotspot.targetObject))
                CallLevelHandler(hotspot.methodName, hotspot.argument);
            else
                CallOnObject(hotspot.targetObject, hotspot.methodName, hotspot.argument);
        }

        hotspot.onClicked?.Invoke();

        if (hotspot.closeAfterClick)
        {
            Close(false); // the hotspot already made its own sound
        }
        else if (hotspot.popupSprite != null)
        {
            ShowDetail(hotspot.popupSprite);
        }
    }

    /// <summary>Tells the player how many of the view's marked spots they have found.</summary>
    private void UpdateFooter()
    {
        int found = 0;
        foreach (InspectHotspot hotspot in hotspots)
        {
            if (hotspot.Found) found++;
        }

        if (hotspots.Length == 0)
            footerText.text = "ESC  close";
        else if (found < hotspots.Length)
            footerText.text = $"Look closer at the marked spots  ·  {found} of {hotspots.Length} found  ·  ESC  close";
        else
            footerText.text = "All details found  ·  ESC  close";
    }

    private void PlayClick(float pitch)
    {
        if (clickSound == null || clickSource == null) return;
        // Clicks have their own AudioSource so changing pitch never affects the sparkle
        clickSource.pitch = pitch;
        clickSource.PlayOneShot(clickSound, clickVolume * GameSettings.EffectsVolume);
    }

    private void PlayHover()
    {
        if (hoverSound != null) sfxSource.PlayOneShot(hoverSound, HoverVolume * GameSettings.EffectsVolume);
    }

    private void CallOnObject(string objectName, string methodName, string argument)
    {
        GameObject target = GameObject.Find(objectName);
        if (target == null)
        {
            Debug.LogWarning($"InspectUI: no active GameObject named '{objectName}' in the scene, " +
                             $"so '{methodName}' could not be called.");
            return;
        }

        if (string.IsNullOrEmpty(argument))
            target.SendMessage(methodName, SendMessageOptions.RequireReceiver);
        else
            target.SendMessage(methodName, argument, SendMessageOptions.RequireReceiver);
    }

    /// <summary>Lets other scripts check whether a hotspot was already found,
    /// e.g. InspectUI.Instance.WasUsed("Level1_Wallet/Hotspot_Photo").</summary>
    public bool WasUsed(string key) => usedHotspots.Contains(key);

    /// <summary>Lets other scripts check whether an item was opened here yet,
    /// e.g. InspectUI.Instance.WasOpened("Level1_Wallet").</summary>
    public bool WasOpened(string itemKey) => openedItems.Contains(itemKey);

    private void CallLevelHandler(string methodName, string argument)
    {
        if (levelHandler == null)
        {
            levelHandler = FindFirstObjectByType<Levelhandler>();
        }

        if (levelHandler == null)
        {
            Debug.LogWarning($"InspectUI: no Levelhandler in this scene, so '{methodName}' could not be called. " +
                             "Add a GameObject with the Levelhandler script to the scene.");
            return;
        }

        // RequireReceiver logs an error if Levelhandler has no public method with that name,
        // which makes typos easy to spot in the Console.
        if (string.IsNullOrEmpty(argument))
        {
            levelHandler.SendMessage(methodName, SendMessageOptions.RequireReceiver);
        }
        else
        {
            levelHandler.SendMessage(methodName, argument, SendMessageOptions.RequireReceiver);
        }
    }

    private void ClearView()
    {
        if (currentView != null)
        {
            Destroy(currentView);
            currentView = null;
        }
    }

    private void Restart(ref Coroutine slot, IEnumerator routine)
    {
        if (slot != null) StopCoroutine(slot);
        slot = StartCoroutine(routine);
    }

    // The dimmer fades in while the window grows from slightly small. On a canvas shorter than 1080 (ultrawide)
    // the window also shrinks to keep its bottom edge clear of the toast.
    private IEnumerator OpenMotion()
    {
        popupGroup.alpha = 1f;
        popupGroup.blocksRaycasts = true;
        var canvas = (RectTransform)window.GetComponentInParent<Canvas>().rootCanvas.transform;
        float fit = Mathf.Min(1f, (canvas.rect.height / 2f - ToastClearance) / (WindowSize.y / 2f));
        yield return UITween.Run(OpenSeconds, t => t, t =>
        {
            dimmer.color = UIBuild.WithAlpha(UIBuild.Smoke, DimAlpha * Mathf.Clamp01(t * OpenSeconds / DimSeconds));
            float k = UITween.EaseOutCubic(t);
            windowGroup.alpha = k;
            window.localScale = Vector3.one * fit * Mathf.Lerp(OpenScale, 1f, k);
        });
    }

    // The view is cleared only once it has faded, so the window never empties while still visible.
    private IEnumerator CloseMotion()
    {
        popupGroup.blocksRaycasts = false;
        yield return UITween.Fade(popupGroup, 0f, CloseSeconds);
        ClearView();
        HideDetail();
        currentItem = null;
        popup.SetActive(false);
    }

    private IEnumerator DetailOpenMotion()
    {
        detailGroup.blocksRaycasts = true;
        yield return UITween.Run(OpenSeconds, UITween.EaseOutCubic, k =>
        {
            detailGroup.alpha = k;
            detailFrame.localScale = Vector3.one * Mathf.Lerp(OpenScale, 1f, k);
        });
    }

    private IEnumerator DetailCloseMotion()
    {
        detailGroup.blocksRaycasts = false;
        yield return UITween.Fade(detailGroup, 0f, CloseSeconds);
        detailPopup.SetActive(false);
    }

    private IEnumerator Retype()
    {
        descriptionText.ForceMeshUpdate(); // counts the new text's characters now rather than at the next redraw
        int count = descriptionText.textInfo.characterCount;
        for (float shown = 0f; shown < count; shown += Time.unscaledDeltaTime * TypeRate)
        {
            descriptionText.maxVisibleCharacters = (int)shown;
            yield return null;
        }
        descriptionText.maxVisibleCharacters = int.MaxValue;
    }

    private void Restyle()
    {
        popupGroup = popup.AddComponent<CanvasGroup>();
        dimmer = backgroundButton.image;

        UIBuild.Place(window, Vector2.zero, WindowSize);
        InkCard(window, blocksClicks: true);
        windowGroup = window.gameObject.AddComponent<CanvasGroup>();

        titleText.font = UIBuild.Fonts.Label;
        titleText.fontSize = 40f;
        titleText.characterSpacing = 6f;
        titleText.fontStyle = FontStyles.UpperCase;
        titleText.color = UIBuild.Paper;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.overflowMode = TextOverflowModes.Overflow;   // Oswald's line is taller than the row; Ellipsis would drop the whole title
        UIBuild.Place(titleText.rectTransform, TitlePosition, TitleSize);
        UIBuild.Place(UIBuild.Panel("Rule", window, UIBuild.Brass, raycast: false), RulePosition, RuleSize);

        // View prefabs are laid out for the view area's size in the prefab, so the area is scaled to fit the well
        // rather than stretched, which keeps every hotspot over its part of the picture.
        var well = UIBuild.Panel("Well", window, UIBuild.Soot, raycast: false);
        UIBuild.Place(well, WellPosition, WellSize);
        Vector2 viewSize = viewArea.rect.size;
        viewArea.SetParent(well, false);
        UIBuild.Place(viewArea, Vector2.zero, viewSize);
        viewArea.localScale = Vector3.one * Mathf.Min(WellSize.x / viewSize.x, WellSize.y / viewSize.y);
        var picture = fallbackImage.rectTransform;   // a plain picture has no hotspots, so it may use the whole well
        picture.SetParent(well, false);
        UIBuild.Stretch(picture);
        picture.offsetMin = Vector2.one * PictureInset;
        picture.offsetMax = -picture.offsetMin;
        UIBuild.Border(well, UIBuild.WithAlpha(UIBuild.Paper, WellRuleAlpha), 1f);   // after the art, so it frames it

        UIBuild.Typeset(descriptionText, 30f, bold: false);
        descriptionText.color = UIBuild.Paper;
        descriptionText.alignment = TextAlignmentOptions.Center;
        descriptionText.enableAutoSizing = true;
        descriptionText.fontSizeMax = descriptionText.fontSize;
        descriptionText.fontSizeMin = DescriptionMinSize;
        descriptionText.overflowMode = TextOverflowModes.Ellipsis;
        UIBuild.Place(descriptionText.rectTransform, DescriptionPosition, DescriptionSize);

        StyleHint(footerText);
        UIBuild.Place(footerText.rectTransform, FooterPosition, FooterSize);

        exhibitTag = UIBuild.Panel("ExhibitTag", window, Color.white, raycast: false);
        UIBuild.Place(exhibitTag, TagPosition, TagSize);
        exhibitTag.localRotation = Quaternion.Euler(0f, 0f, TagTilt);
        var paper = exhibitTag.GetComponent<Image>();
        paper.sprite = UITextures.PaperGrain;
        paper.type = Image.Type.Tiled;
        paper.pixelsPerUnitMultiplier = 2f;
        exhibitText = UIBuild.Text("Label", exhibitTag, "", UIBuild.Fonts.Label, 20f, UIBuild.Ink, 4f);
        UIBuild.Stretch(exhibitText.rectTransform);

        RestyleClose();
        RestyleDetail();
        detailPopup.transform.SetAsLastSibling();   // over the parts added above
    }

    // The red X becomes a CLOSE label with an ESC key beside it; CloseHover inverts it under the pointer.
    private void RestyleClose()
    {
        var close = (RectTransform)closeButton.transform;
        UIBuild.Place(close, ClosePosition, CloseSize);
        closeButton.transition = Selectable.Transition.None;

        var label = closeButton.GetComponentInChildren<TextMeshProUGUI>();
        label.text = "CLOSE";
        label.font = UIBuild.Fonts.Label;
        label.fontSize = 20f;
        label.characterSpacing = 6f;
        label.fontStyle = FontStyles.Normal;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        UIBuild.Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(CloseLabelLeft, 0f);
        label.rectTransform.offsetMax = new Vector2(-(EscRight + EscSize.x), 0f);

        var esc = UIBuild.KeyChip("ESC", close, EscSize, 18f, UIBuild.Soot, UIBuild.Paper);
        esc.anchorMin = esc.anchorMax = esc.pivot = new Vector2(1f, 0.5f);
        esc.anchoredPosition = new Vector2(-EscRight, 0f);

        close.gameObject.AddComponent<CloseHover>().Init(closeButton.image, label, PlayHover);
    }

    private void RestyleDetail()
    {
        detailGroup = detailPopup.AddComponent<CanvasGroup>();
        UIBuild.Place(detailFrame, DetailPosition, DetailSize);
        detailFrame.localRotation = Quaternion.Euler(0f, 0f, DetailTilt);
        InkCard(detailFrame, blocksClicks: false);   // a click on the card still reaches the popup's close-anywhere button

        var picture = detailImage.rectTransform;
        UIBuild.Stretch(picture);
        picture.offsetMin = DetailPictureMin;
        picture.offsetMax = DetailPictureMax;

        StyleHint(detailHintText);
        detailHintText.rectTransform.anchoredPosition = new Vector2(0f, DetailHintY);   // along the card's bottom
    }

    /// <summary>
    /// Turns a plain window into an ink card with a soft shadow. Both are the window's first children rather than
    /// its own image, so they grow and fade with it.
    /// </summary>
    private static void InkCard(RectTransform frame, bool blocksClicks)
    {
        frame.GetComponent<Image>().enabled = false;
        var card = UIBuild.Panel("Card", frame, UIBuild.WithAlpha(Color.white, CardAlpha), blocksClicks);
        card.SetAsFirstSibling();
        UIBuild.Stretch(card);
        var image = card.GetComponent<Image>();
        image.sprite = UITextures.InkCard;   // colours baked in, so it is drawn untinted
        image.type = Image.Type.Sliced;
        UIBuild.Shadow(card, ShadowSpread, UIBuild.WithAlpha(UIBuild.Frame, ShadowAlpha));
    }

    private static void StyleHint(TextMeshProUGUI text)
    {
        text.font = UIBuild.Fonts.Reading;
        text.fontSize = 22f;
        text.fontStyle = FontStyles.Normal;
        text.color = UIBuild.Graphite;
        text.alignment = TextAlignmentOptions.Center;
    }

    // Fills the close button with paper and turns its label to ink while the pointer is over it.
    private sealed class CloseHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        const float Seconds = 0.1f;

        Image fill;
        TextMeshProUGUI label;
        Action onEnter;
        bool hovered;
        float progress;

        public void Init(Image fillImage, TextMeshProUGUI labelText, Action enterCallback)
        {
            fill = fillImage;
            label = labelText;
            onEnter = enterCallback;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            onEnter();
        }

        public void OnPointerExit(PointerEventData eventData) => hovered = false;

        // The popup can close under the pointer, so it must not reopen still lit.
        void OnDisable()
        {
            hovered = false;
            progress = 0f;
            Apply();
        }

        void Update()
        {
            progress = Mathf.MoveTowards(progress, hovered ? 1f : 0f, Time.unscaledDeltaTime / Seconds);
            Apply();
        }

        void Apply()
        {
            fill.color = UIBuild.WithAlpha(UIBuild.Paper, progress);   // clear at rest, but still catches clicks
            label.color = Color.Lerp(UIBuild.Paper, UIBuild.Ink, progress);
        }
    }
}
