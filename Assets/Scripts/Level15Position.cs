using UnityEngine;

public class Level15Position : MonoBehaviour
{
    public GameObject player;
    public GameObject enter;
    public GameObject leave;

    public void EnterStation()
    {
        SceneFader.Dip(() =>
        {
            player.transform.position = leave.transform.position;
            Level15Audio.SetInside(true);
        });
    }

    public void LeaveStation()
    {
        SceneFader.Dip(() =>
        {
            player.transform.position = enter.transform.position;
            Level15Audio.SetInside(false);
        });
    }
}
