using System.Collections.Generic;
using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Shows a small bobbing "E" key above whatever the player can talk to or use right now.
// It uses the same range as ConversationStarter, so the prompt is visible exactly when E works.
// Hidden while a conversation or the Inspect popup is open.
public class InteractPrompt : MonoBehaviour
{
    const float HeightAboveSpot = 1.6f;   // world units above the conversation spot
    const float BobPixels = 6f;
    const float BobSpeed = 3f;
    const float FadeSpeed = 8f;

    readonly List<ConversationStarter> starters = new List<ConversationStarter>();
    Transform player;
    Camera cam;
    Canvas canvas;
    RectTransform canvasRect;
    RectTransform key;
    CanvasGroup keyGroup;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Spawn(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Spawn(scene);
    }

    static void Spawn(Scene scene)
    {
        if (FindFirstObjectByType<ConversationStarter>() == null) return; // no talking in this scene
        if (FindFirstObjectByType<InteractPrompt>() != null) return;
        new GameObject("InteractPrompt").AddComponent<InteractPrompt>(); // destroyed with the scene
    }

    void Start()
    {
        var player = FindFirstObjectByType<PlayerHandler>();
        if (player != null) this.player = player.transform;
        starters.AddRange(FindObjectsByType<ConversationStarter>(FindObjectsSortMode.None));

        canvas = UIBuild.OverlayCanvas(gameObject, 40, clickable: false); // under the Inspect popup (50)
        canvasRect = canvas.GetComponent<RectTransform>();

        key = UIBuild.Panel("Key", transform, new Color(0.08f, 0.08f, 0.1f, 0.85f), raycast: false);
        key.sizeDelta = new Vector2(46, 46);
        key.anchorMin = key.anchorMax = new Vector2(0.5f, 0.5f);
        UIBuild.Border(key, UIBuild.Paper, 2f);
        var letter = UIBuild.Text("E", key, "E", 28, UIBuild.Paper, FontStyles.Bold);
        UIBuild.Stretch(letter.rectTransform);
        keyGroup = key.gameObject.AddComponent<CanvasGroup>();
        keyGroup.alpha = 0f;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        ConversationStarter nearest = Busy() ? null : Nearest();

        float targetAlpha = nearest != null ? 1f : 0f;
        keyGroup.alpha = Mathf.MoveTowards(keyGroup.alpha, targetAlpha, Time.unscaledDeltaTime * FadeSpeed);
        if (nearest == null || cam == null) return;

        Vector3 world = nearest.transform.position + Vector3.up * HeightAboveSpot;
        Vector2 screen = cam.WorldToScreenPoint(world);
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCamera, out Vector2 local);
        local.y += Mathf.Sin(Time.unscaledTime * BobSpeed) * BobPixels;
        key.anchoredPosition = local;
    }

    static bool Busy()
    {
        var conversation = ConversationManager.Instance;
        if (conversation != null && conversation.IsConversationActive) return true;
        return InspectUI.Instance != null && InspectUI.Instance.IsOpen;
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
}
