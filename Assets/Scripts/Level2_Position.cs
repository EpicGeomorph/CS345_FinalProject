using UnityEngine;

public class Level2_Position : MonoBehaviour
{
    public GameObject player;
    public GameObject enter_r_chat;
    public GameObject leave_r_chat;
    public GameObject enter_m_chat;
    public GameObject leave_m_chat;

    public void EnterRestaurant()
    {
        SceneFader.Dip(() =>
        {
            player.transform.position = leave_r_chat.transform.position;
            AmbientAudio.SetIndoors(true);
            Rain.SetIndoors(true);
        });
    }

    public void LeaveRestaurant()
    {
        SceneFader.Dip(() =>
        {
            player.transform.position = enter_r_chat.transform.position;
            AmbientAudio.SetIndoors(false);
            Rain.SetIndoors(false);
        });
    }

    public void EnterMechanic()
    {
        SceneFader.Dip(() =>
        {
            player.transform.position = leave_m_chat.transform.position;
            AmbientAudio.SetIndoors(true);
            Rain.SetIndoors(true);
        });
    }

    public void LeaveMechanic()
    {
        SceneFader.Dip(() =>
        {
            player.transform.position = enter_m_chat.transform.position;
            AmbientAudio.SetIndoors(false);
            Rain.SetIndoors(false);
        });
    }
}
