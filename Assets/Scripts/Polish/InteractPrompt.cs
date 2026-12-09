using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Shows what E does with whatever the player can talk to or use right now (Design/UI_Spec.md, 4.4). It asks
// ConversationStarter.Current, so the prompt is visible exactly when E works. Most things get an "E" keycap and a
// verb: the things in Things are looked at, and everyone else is talked to. A door gets a small paper tag instead,
// the place's name typed on it over a brass "E" key and ENTER or LEAVE. The prompt sits just above the top of the
// thing's sprite, breathes gently while shown, flashes brass when E is pressed and is hidden whenever something
// else is on screen (PlayerControl.Busy).
public class InteractPrompt : MonoBehaviour
{
    const int SortingOrder = 40;            // under the case board (45) and the Inspect popup (50)

    // Speakers that are objects, not people: their conversations narrate what the detective sees.
    static readonly HashSet<string> Things = new HashSet<string> { "Car", "Victim", "Dead Body", "Cabinet", "Table", "Joe's Mechanic Shop" };

    const float AboveArt = 0.35f;           // world units above the top of the sprite
    const float AboveSpot = 1.9f;           // world units above the conversation spot, when there is no sprite: clear of the detective's hat

    const float KeySize = 44f;
    const float KeyLip = 3f;                // the keycap's bottom lip; the letter sits on the face above it
    const float KeyOutline = 2f;
    const float VerbGap = 10f;
    static readonly Vector2 PillPadding = new Vector2(10, 6);
    const float PillAlpha = 0.7f;

    static readonly Vector2 TagPadding = new Vector2(20, 12);
    const float TagTilt = -2f;
    const float TagShadow = 10f;
    const float TagShadowAlpha = 0.5f;
    const float TagBorderAlpha = 0.4f;
    const float PlaceSize = 22f;            // typed, so Courier Prime sets it at 20
    const float PlaceHeight = 28f;
    const float TagRuleGap = 7f;            // above and below the rule under the place
    const float TagKeySize = 26f;
    const float TagVerbGap = 8f;
    const float WashAlpha = 0.45f;          // the brass that floods the paper while E flashes

    const float AppearSeconds = 0.15f;
    const float DisappearSeconds = 0.12f;
    const float AppearDrop = 8f;            // px below its spot that the prompt rises from
    const float PulseSeconds = 1.4f;
    const float PulseGrowth = 0.05f;
    const float FlashSeconds = 0.1f;

    Transform player;
    Camera cam;
    RectTransform canvasRect;
    RectTransform prompt;
    CanvasGroup promptGroup;

    RectTransform chip;
    Image flash;
    RectTransform pill;
    TextMeshProUGUI verb;

    RectTransform doorTag;
    Image wash;
    TextMeshProUGUI place;
    RectTransform placeRule;
    RectTransform doorAction;
    TextMeshProUGUI doorVerb;

    ConversationStarter shown;              // kept while the prompt fades out, so it fades where it was
    SpriteRenderer art;
    Vector3 spot;
    bool wanted;                            // whether the prompt was showing a starter last frame
    float shownAmount;                      // 0 hidden to 1 fully shown, before easing
    float flashUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Spawn();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Spawn();
    }

    static void Spawn()
    {
        if (FindFirstObjectByType<ConversationStarter>() == null) return; // no talking in this scene
        if (FindFirstObjectByType<InteractPrompt>() != null) return;
        new GameObject("InteractPrompt").AddComponent<InteractPrompt>(); // destroyed with the scene
    }

    void Start()
    {
        var handler = FindFirstObjectByType<PlayerHandler>();
        if (handler != null) player = handler.transform;

        canvasRect = UIBuild.OverlayCanvas(gameObject, SortingOrder, clickable: false).GetComponent<RectTransform>();
        prompt = new GameObject("Prompt", typeof(RectTransform)).GetComponent<RectTransform>();
        prompt.SetParent(transform, false);
        prompt.anchorMin = prompt.anchorMax = new Vector2(0.5f, 0.5f);
        prompt.pivot = new Vector2(0.5f, 0f);   // stands on its spot and breathes upwards from there
        prompt.sizeDelta = Vector2.zero;
        promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
        promptGroup.alpha = 0f;

        chip = StandingOnSpot("KeyPrompt");
        BuildChip();
        doorTag = StandingOnSpot("DoorTag");
        doorTag.localRotation = Quaternion.Euler(0f, 0f, TagTilt);
        BuildTag();
    }

    /// <summary>A child of the prompt whose bottom centre stands on the prompt's spot.</summary>
    RectTransform StandingOnSpot(string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(prompt, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    void BuildChip()
    {
        var key = UIBuild.Panel("Key", chip, Color.white, raycast: false);   // the KeyCap sprite has its colours baked in
        PlaceLeft(key, 0f, Vector2.one * KeySize);
        var cap = key.GetComponent<Image>();
        cap.sprite = UITextures.KeyCap;
        cap.type = Image.Type.Sliced;

        var face = UIBuild.Panel("Flash", key, UIBuild.Brass, raycast: false);
        UIBuild.Stretch(face);
        face.offsetMin = new Vector2(KeyOutline, KeyOutline + KeyLip);
        face.offsetMax = -Vector2.one * KeyOutline;
        flash = face.GetComponent<Image>();
        flash.enabled = false;

        var letter = UIBuild.Text("E", key, "E", UIBuild.Fonts.Label, 26f, UIBuild.Ink);   // ink reads on the paper face and on the brass flash
        UIBuild.Stretch(letter.rectTransform);
        letter.rectTransform.offsetMin = new Vector2(0f, KeyLip);   // centred on the face, not on the lip

        pill = UIBuild.Panel("Pill", chip, UIBuild.WithAlpha(UIBuild.InkPanel, PillAlpha), raycast: false);
        verb = UIBuild.Text("Verb", pill, "", UIBuild.Fonts.Label, 20f, UIBuild.Paper, 4f);
        verb.textWrappingMode = TextWrappingModes.NoWrap;   // the pill is sized from this; wrapping would measure at the last verb's width
        UIBuild.Stretch(verb.rectTransform);
        verb.rectTransform.offsetMin = PillPadding;
        verb.rectTransform.offsetMax = -PillPadding;
    }

    /// <summary>The door's tag: tilted paper with the place typed on it, a rule, then the brass key and the verb.</summary>
    void BuildTag()
    {
        // PaperGrain already blends AgedPaper into Paper, so the tiled grain is the tag's whole fill.
        var card = UIBuild.Panel("Card", doorTag, Color.white, raycast: false);
        UIBuild.Stretch(card);
        var paper = card.GetComponent<Image>();
        paper.sprite = UITextures.PaperGrain;
        paper.type = Image.Type.Tiled;
        paper.pixelsPerUnitMultiplier = 2f;
        UIBuild.Shadow(card, TagShadow, UIBuild.WithAlpha(UIBuild.Frame, TagShadowAlpha));   // stretched too, so it follows the tag's size
        UIBuild.Border(card, UIBuild.WithAlpha(UIBuild.Ink, TagBorderAlpha), 1f);

        wash = UIBuild.Panel("Wash", card, UIBuild.WithAlpha(UIBuild.Brass, WashAlpha), raycast: false).GetComponent<Image>();
        UIBuild.Stretch(wash.rectTransform);   // under the words, so they stay ink on brass
        wash.enabled = false;

        float top = TagPadding.y;
        place = UIBuild.Typed("Place", card, "", PlaceSize, UIBuild.Ink, bold: true);
        place.textWrappingMode = TextWrappingModes.NoWrap;   // the tag is sized from this
        PlaceFromTop(place.rectTransform, top, PlaceHeight);
        top += PlaceHeight + TagRuleGap;
        placeRule = UIBuild.Panel("Rule", card, UIBuild.FadedInk, raycast: false);
        PlaceFromTop(placeRule, top, 1f);
        top += 1f + TagRuleGap;
        doorAction = new GameObject("Action", typeof(RectTransform)).GetComponent<RectTransform>();
        doorAction.SetParent(card, false);
        PlaceFromTop(doorAction, top, TagKeySize);

        var key = UIBuild.KeyChip("E", doorAction, Vector2.one * TagKeySize, 17f, UIBuild.Brass, UIBuild.Ink);
        PlaceLeft(key, 0f, Vector2.one * TagKeySize);
        UIBuild.Border(key, UIBuild.Ink, KeyOutline);

        doorVerb = UIBuild.Text("Verb", doorAction, "", UIBuild.Fonts.Label, 16f, UIBuild.Ink, 6f);
        doorVerb.alignment = TextAlignmentOptions.MidlineLeft;
        doorVerb.textWrappingMode = TextWrappingModes.NoWrap;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;

        // E acts this same frame (ConversationStarter.Update runs first), which makes the player busy or sends them
        // through a door; the prompt stays up for its flash, so the press is seen, and then leaves.
        if (wanted && Input.GetKeyDown(KeyCode.E)) flashUntil = Time.unscaledTime + FlashSeconds;
        bool flashing = Time.unscaledTime < flashUntil;
        flash.enabled = flashing;
        wash.enabled = flashing;

        ConversationStarter target = flashing ? shown : player == null ? null : ConversationStarter.Current(player.position);
        if (target != null && target != shown) Show(target);
        if (shown != null) spot = Spot();   // a finished conversation's starter is destroyed; keep its last spot

        wanted = target != null;
        shownAmount = Mathf.MoveTowards(shownAmount, wanted ? 1f : 0f, Time.unscaledDeltaTime / (wanted ? AppearSeconds : DisappearSeconds));
        float eased = UITween.EaseOutCubic(shownAmount);
        promptGroup.alpha = eased;
        if (shownAmount <= 0f || cam == null) return;

        Vector2 screen = cam.WorldToScreenPoint(spot);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local); // null: an overlay canvas has no camera
        prompt.anchoredPosition = local + Vector2.down * (AppearDrop * (1f - eased));
        float pulse = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / PulseSeconds);
        prompt.localScale = Vector3.one * (1f + PulseGrowth * pulse);
    }

    /// <summary>Moves the prompt to a new starter, as a door's tag or as the key and verb, and rises it in from the start.</summary>
    void Show(ConversationStarter starter)
    {
        shown = starter;
        art = starter.GetComponentInParent<SpriteRenderer>();   // the starter's own sprite first, then its parents'
        shownAmount = 0f;
        chip.gameObject.SetActive(!starter.IsDoor);
        doorTag.gameObject.SetActive(starter.IsDoor);
        if (starter.IsDoor) FitTag(starter.Place.ToUpperInvariant(), starter.DoorVerb.ToUpperInvariant());
        else FitChip(Things.Contains(starter.Speaker) ? "LOOK" : "TALK");
    }

    void FitChip(string word)
    {
        verb.text = word;
        Vector2 pillSize = new Vector2(verb.preferredWidth, verb.preferredHeight) + PillPadding * 2f;
        PlaceLeft(pill, KeySize + VerbGap, pillSize);
        chip.sizeDelta = new Vector2(KeySize + VerbGap + pillSize.x, KeySize);
    }

    /// <summary>Sizes the tag to the wider of the place and the key with its verb; both are centred on it.</summary>
    void FitTag(string where, string action)
    {
        place.text = where;
        doorVerb.text = action;
        float verbWidth = doorVerb.preferredWidth;
        float actionWidth = TagKeySize + TagVerbGap + verbWidth;
        float width = Mathf.Max(place.preferredWidth, actionWidth);
        place.rectTransform.sizeDelta = new Vector2(width, PlaceHeight);
        placeRule.sizeDelta = new Vector2(width, 1f);
        doorAction.sizeDelta = new Vector2(actionWidth, TagKeySize);
        PlaceLeft(doorVerb.rectTransform, TagKeySize + TagVerbGap, new Vector2(verbWidth, TagKeySize));
        float height = PlaceHeight + TagRuleGap * 2f + 1f + TagKeySize;
        doorTag.sizeDelta = new Vector2(width, height) + TagPadding * 2f;
    }

    /// <summary>The world point the prompt stands on: just above the top of the art, or above the spot itself.</summary>
    Vector3 Spot()
    {
        Vector3 position = shown.transform.position;
        if (art == null) return position + Vector3.up * AboveSpot;
        return new Vector3(position.x, art.bounds.max.y + AboveArt, position.z);
    }

    /// <summary>Places rect by its left edge, x from its parent's left and centred on its height.</summary>
    static void PlaceLeft(RectTransform rect, float x, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = size;
    }

    /// <summary>Centres rect across the tag with its top edge top px below the tag's top.</summary>
    static void PlaceFromTop(RectTransform rect, float top, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -top);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
    }
}
