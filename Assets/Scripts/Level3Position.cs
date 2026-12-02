using UnityEngine;

public class Level3Position : MonoBehaviour
{
    public GameObject player;
    public GameObject enter;
    public GameObject leave;

    public void EnterFactory()
    {
        SceneFader.Dip(() =>
        {
            player.transform.position = leave.transform.position;
            Level3Music.SetInside(true);
            Rain.SetIndoors(true);
        });
    }

    public void LeaveFactory()
    {
        SceneFader.Dip(() =>
        {
            player.transform.position = enter.transform.position;
            Level3Music.SetInside(false);
            Rain.SetIndoors(false);
        });
    }
}
