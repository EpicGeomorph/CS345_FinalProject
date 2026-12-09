using System.Collections.Generic;
using DialogueEditor;
using UnityEngine;

// Starts its conversation when the player presses E close by, if it is the nearest one and nothing else is on
// screen (PlayerControl.Busy). A door's conversation only asks "Enter ...?" or "Leave ...?", so a door skips the
// question: E takes its Enter or Leave option straight away, and InteractPrompt shows the door's tag instead.
public class ConversationStarter : MonoBehaviour
{
    // How close the player must be to press E. InteractPrompt uses this too.
    public const float InteractRange = 1.7f;

    static readonly string[] DoorWords = { "Enter", "Leave" };
    const string GarageSpeaker = "Garage";   // Level 2's garage door, which opens onto the garage the player accused
    const float DoorSeconds = 0.6f;          // SceneFader's dip to black and back; E waits it out

    static readonly List<ConversationStarter> enabledStarters = new List<ConversationStarter>();
    static float doorwayUntil;

    [SerializeField] private NPCConversation myConversation;
    private GameObject player;
    private OptionNode doorway;              // a door's Enter or Leave option; null for everything else

    /// <summary>Who speaks the opening line. For a door, the place it belongs to.</summary>
    public string Speaker { get; private set; }

    public bool IsDoor => doorway != null;

    /// <summary>"Enter" or "Leave", for a door.</summary>
    public string DoorVerb => doorway.Text;

    /// <summary>The place a door belongs to: its speaker, or for the garage the name of the garage the player accused.</summary>
    public string Place => Speaker == GarageSpeaker ? Accusation.Garage : Speaker;

    /// <summary>
    /// The starter E would use now: the nearest enabled one within InteractRange of position. None while something
    /// else is on screen or the player is still going through a door.
    /// </summary>
    public static ConversationStarter Current(Vector3 position)
    {
        if (PlayerControl.Busy() || Time.unscaledTime < doorwayUntil) return null;
        ConversationStarter best = null;
        float bestDistance = InteractRange;
        foreach (var starter in enabledStarters)
        {
            float distance = Vector3.Distance(position, starter.transform.position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = starter;
            }
        }
        return best;
    }

    void Awake()
    {
        var opening = myConversation.Deserialize().Root;
        Speaker = opening.Name;
        doorway = DoorOption(opening);
    }

    void OnEnable() => enabledStarters.Add(this);

    void OnDisable() => enabledStarters.Remove(this);

    void Start()
    {
        player = GameObject.Find("Player");
    }

    void Update()
    {
        if (player == null || !Input.GetKeyDown(KeyCode.E) || Current(player.transform.position) != this) return;
        if (doorway == null)
        {
            ConversationManager.Instance.StartConversation(myConversation);
            return;
        }
        doorwayUntil = Time.unscaledTime + DoorSeconds;
        Sfx.Play(Sfx.Cue.DoorTag);
        doorway.Event.Invoke();
    }

    /// <summary>The option a door's question names, as "Enter" in "Enter Restaurant?"; null if this is no door.</summary>
    static OptionNode DoorOption(SpeechNode opening)
    {
        if (!opening.Text.TrimEnd().EndsWith("?")) return null;
        foreach (var word in DoorWords)
        {
            if (!opening.Text.StartsWith(word + " ")) continue;
            foreach (var connection in opening.Connections)
            {
                if (connection is OptionConnection option && option.OptionNode.Text == word) return option.OptionNode;
            }
        }
        return null;
    }
}
