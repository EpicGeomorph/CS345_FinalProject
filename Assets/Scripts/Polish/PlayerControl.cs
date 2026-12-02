using DialogueEditor;
using UnityEngine;

// Whether the player is free to act right now, shared by conversations, the "E" prompt,
// the case board, the CCTV tape and the ending, so they all agree.
public static class PlayerControl
{
    /// <summary>True while a conversation, the Inspect popup, the case board, the CCTV tape or the ending is on screen.</summary>
    public static bool Busy()
    {
        var conversation = ConversationManager.Instance;
        if (conversation != null && conversation.IsConversationActive) return true;
        if (InspectUI.Instance != null && InspectUI.Instance.IsOpen) return true;
        return CaseBoard.IsOpen || CctvTape.IsPlaying || CaseClosedScreen.IsShowing;
    }

    /// <summary>Stops the player walking (and their footsteps) while a full-screen menu is up, or lets them go again.</summary>
    public static void Freeze(bool frozen)
    {
        var player = Object.FindFirstObjectByType<PlayerHandler>();
        if (player == null) return;
        player.enabled = !frozen;
        if (frozen) player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
    }
}
