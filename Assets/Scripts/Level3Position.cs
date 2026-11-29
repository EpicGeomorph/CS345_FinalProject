using UnityEngine;

public class Level3Position : MonoBehaviour
{
    public GameObject player;
    public GameObject enter;
    public GameObject leave;

    public void EnterFactory()
    {
        player.transform.position = leave.transform.position;
        Level3Music.SetInside(true);
    }

    public void LeaveFactory()
    {
        player.transform.position = enter.transform.position;
        Level3Music.SetInside(false);
    }
}
