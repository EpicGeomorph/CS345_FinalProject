using System.Collections.Generic;
using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Shows an "E" keycap and a verb above whatever the player can talk to or use right now (Design/UI_Spec.md,
// 4.4). The verb comes from the conversation's opening line: a door asks "Enter ...?" or "Leave ...?", the
// things in Things are looked at, and everyone else is talked to. It uses the same range as
// ConversationStarter, so the prompt is visible exactly when E works. It sits just above the top of the
// thing's sprite, breathes gently while shown, flashes red when E is pressed and is hidden whenever something
// else is on screen (PlayerControl.Busy).
public class InteractPrompt : MonoBehaviour
{
    const int SortingOrder = 40;            // under the case board (45) and the Inspect popup (50)

    // Speakers that are objects, not people: their conversations narrate what the detective sees.
    static readonly HashSet<string> Things = new HashSet<string> { "Car", "Victim", "Dead Body", "Cabinet", "Table", "Joe's Mechanic Shop" };
    static readonly string[] DoorWords = { "Enter", "Leave" };

    const float AboveArt = 0.35f;           // world units above the top of the sprite
    const float AboveSpot = 1.6f;           // world units above the conversation spot, when there is no sprite

    const float KeySize = 44f;
    const float KeyLip = 3f;                // the keycap's bottom lip; the letter sits on the face above it
    const float KeyOutline = 2f;
    const float VerbGap = 10f;
    static readonly Vector2 PillPadding = new Vector2(10, 6);
    const float PillAlpha = 0.7f;

    const float AppearSeconds = 0.15f;
    const float DisappearSeconds = 0.12f;
    const float AppearDrop = 8f;            // px below its spot that the prompt rises from
    const float PulseSeconds = 1.4f;
    const float PulseGrowth = 0.05f;
    const float FlashSeconds = 0.1f;

    readonly List<ConversationStarter> starters = new List<ConversationStarter>();
    Transform player;
    Camera cam;
    RectTransform canvasRect;
    RectTransform chip;
    CanvasGroup chipGroup;
    Image flash;
    TextMeshProUGUI letter;
    RectTransform pill;
    TextMeshProUGUI verb;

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
        starters.AddRange(FindObjectsByType<ConversationStarter>(FindObjectsSortMode.None));

        canvasRect = UIBuild.OverlayCanvas(gameObject, SortingOrder, clickable: false).GetComponent<RectTransform>();
        Build();
    }

    void Build()
    {
        chip = new GameObject("Prompt", typeof(RectTransform)).GetComponent<RectTransform>();
        chip.SetParent(transform, false);
        chip.anchorMin = chip.anchorMax = new Vector2(0.5f, 0.5f);
        chip.pivot = new Vector2(0.5f, 0f);   // stands on its spot and breathes upwards from there
        chipGroup = chip.gameObject.AddComponent<CanvasGroup>();
        chipGroup.alpha = 0f;

        var key = UIBuild.Panel("Key", chip, Color.white, raycast: false);   // the KeyCap sprite has its colours baked in
        PlaceLeft(key, 0f, Vector2.one * KeySize);
        var cap = key.GetComponent<Image>();
        cap.sprite = UITextures.KeyCap;
        cap.type = Image.Type.Sliced;

        var face = UIBuild.Panel("Flash", key, UIBuild.Oxblood, raycast: false);
        UIBuild.Stretch(face);
        face.offsetMin = new Vector2(KeyOutline, KeyOutline + KeyLip);
        face.offsetMax = -Vector2.one * KeyOutline;
        flash = face.GetComponent<Image>();
        flash.enabled = false;

        letter = UIBuild.Text("E", key, "E", UIBuild.Fonts.Label, 26f, UIBuild.Ink);
        UIBuild.Stretch(letter.rectTransform);
        letter.rectTransform.offsetMin = new Vector2(0f, KeyLip);   // centred on the face, not on the lip

        pill = UIBuild.Panel("Pill", chip, UIBuild.WithAlpha(UIBuild.InkPanel, PillAlpha), raycast: false);
        verb = UIBuild.Text("Verb", pill, "", UIBuild.Fonts.Label, 20f, UIBuild.Paper, 4f);
        verb.textWrappingMode = TextWrappingModes.NoWrap;   // the pill is sized from this; wrapping would measure at the last verb's width
        UIBuild.Stretch(verb.rectTransform);
        verb.rectTransform.offsetMin = PillPadding;
        verb.rectTransform.offsetMax = -PillPadding;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;

        // E starts the conversation this same frame, which makes the player busy; the prompt stays up for its
        // flash, so the press is seen, and then leaves.
        if (wanted && Input.GetKeyDown(KeyCode.E)) flashUntil = Time.unscaledTime + FlashSeconds;
        bool flashing = Time.unscaledTime < flashUntil;
        flash.enabled = flashing;
        letter.color = flashing ? UIBuild.Paper : UIBuild.Ink;   // ink on oxblood would be too dark to read

        ConversationStarter target = flashing ? shown : PlayerControl.Busy() ? null : Nearest();
        if (target != null && target != shown) Show(target);
        if (shown != null) spot = Spot();   // a finished conversation's starter is destroyed; keep its last spot

        wanted = target != null;
        shownAmount = Mathf.MoveTowards(shownAmount, wanted ? 1f : 0f, Time.unscaledDeltaTime / (wanted ? AppearSeconds : DisappearSeconds));
        float eased = UITween.EaseOutCubic(shownAmount);
        chipGroup.alpha = eased;
        if (shownAmount <= 0f || cam == null) return;

        Vector2 screen = cam.WorldToScreenPoint(spot);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local); // null: an overlay canvas has no camera
        chip.anchoredPosition = local + Vector2.down * (AppearDrop * (1f - eased));
        float pulse = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / PulseSeconds);
        chip.localScale = Vector3.one * (1f + PulseGrowth * pulse);
    }

    /// <summary>Moves the prompt to a new starter and rises it in from the start.</summary>
    void Show(ConversationStarter starter)
    {
        shown = starter;
        art = starter.GetComponentInParent<SpriteRenderer>();   // the starter's own sprite first, then its parents'
        verb.text = Verb(starter.GetComponent<NPCConversation>());
        shownAmount = 0f;

        Vector2 pillSize = new Vector2(verb.preferredWidth, verb.preferredHeight) + PillPadding * 2f;
        PlaceLeft(pill, KeySize + VerbGap, pillSize);
        chip.sizeDelta = new Vector2(KeySize + VerbGap + pillSize.x, KeySize);
    }

    /// <summary>ENTER or LEAVE for a door's question, LOOK for a thing, otherwise TALK.</summary>
    static string Verb(NPCConversation conversation)
    {
        if (conversation == null) return "TALK";
        var opening = conversation.Deserialize().Root;
        if (opening.Text.TrimEnd().EndsWith("?"))
        {
            foreach (var word in DoorWords)
            {
                if (opening.Text.StartsWith(word + " ")) return word.ToUpperInvariant();
            }
        }
        return Things.Contains(opening.Name) ? "LOOK" : "TALK";
    }

    /// <summary>The world point the prompt stands on: just above the top of the art, or above the spot itself.</summary>
    Vector3 Spot()
    {
        Vector3 position = shown.transform.position;
        if (art == null) return position + Vector3.up * AboveSpot;
        return new Vector3(position.x, art.bounds.max.y + AboveArt, position.z);
    }

    ConversationStarter Nearest()
    {
        if (player == null) return null;
        ConversationStarter best = null;
        float bestDistance = ConversationStarter.InteractRange;
        for (int i = starters.Count - 1; i >= 0; i--)
        {
            var starter = starters[i];
            if (starter == null) { starters.RemoveAt(i); continue; } // finished conversations get destroyed
            if (!starter.isActiveAndEnabled) continue;
            float distance = Vector3.Distance(player.position, starter.transform.position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = starter;
            }
        }
        return best;
    }

    /// <summary>Places rect by its left edge, x from the chip's left and centred on its height.</summary>
    static void PlaceLeft(RectTransform rect, float x, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = size;
    }
}
