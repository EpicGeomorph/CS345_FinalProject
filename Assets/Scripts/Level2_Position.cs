using UnityEngine;

// The doors of chapter 3's street: the restaurant and the mechanic shop. Their conversations call these methods.
// Each door is heard opening going in and closing coming out, and the ambience follows the player in and out.
public class Level2_Position : MonoBehaviour
{
    public GameObject player;
    public GameObject enter_r_chat;
    public GameObject leave_r_chat;
    public GameObject enter_m_chat;
    public GameObject leave_m_chat;

    public void EnterRestaurant() => GoThrough(leave_r_chat, true);

    public void LeaveRestaurant() => GoThrough(enter_r_chat, false);

    public void EnterMechanic() => GoThrough(leave_m_chat, true);

    public void LeaveMechanic() => GoThrough(enter_m_chat, false);

    /// <summary>Moves the player to the other side of a door, inside (true) or out, under a dip to black.</summary>
    void GoThrough(GameObject spot, bool inside)
    {
        Sfx.Play(inside ? Sfx.Cue.DoorOpen : Sfx.Cue.DoorClose);
        SceneFader.Dip(() =>
        {
            player.transform.position = spot.transform.position;
            AmbientAudio.SetIndoors(inside);
        });
    }
}
