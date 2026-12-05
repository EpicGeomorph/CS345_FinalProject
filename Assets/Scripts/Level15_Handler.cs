using TMPro;
using UnityEngine;

public class Level15_Handler : MonoBehaviour
{
    public GameObject inventory;
    public TextMeshProUGUI quest_text;
    public GameObject cabinet_chat;
    public GameObject final_chat;
    public GameObject supervisor;
    public GameObject[] reports; // police report inventory items (Assets/InvItems/PoliceReport_*)

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        quest_text.text = "Search for the next location";
    }

    public void GiveReports()
    {
        foreach (GameObject report in reports)
        {
            Instantiate(report, report.transform.position, Quaternion.identity, inventory.transform);
        }

        quest_text.text = "Check the reports";
        Destroy(cabinet_chat);
    }

    public void DiscoveredCorrectShop()
    {
        quest_text.text = "Talk to the Supervisor";

        final_chat.transform.position = supervisor.transform.position;
    }
}
