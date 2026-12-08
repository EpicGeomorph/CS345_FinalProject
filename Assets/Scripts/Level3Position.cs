using UnityEngine;

// The factory door in chapter 4. Its conversations call these methods. The door is heard opening going in and
// closing coming out, and the ambience, rain and radio follow the player in and out (AmbientAudio.SetIndoors).
public class Level3Position : MonoBehaviour
{
    public GameObject player;
    public GameObject enter;
    public GameObject leave;

    public void EnterFactory() => GoThrough(leave, true);

    public void LeaveFactory() => GoThrough(enter, false);

    /// <summary>Moves the player to the other side of the door, inside (true) or out, under a dip to black.</summary>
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
