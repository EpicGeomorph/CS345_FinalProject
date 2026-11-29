using TMPro;
using UnityEngine;

public class Level3_Handler : MonoBehaviour
{
    public GameObject inventory;
    public TextMeshProUGUI quest_text;
    public GameObject init_chat;

    public bool went_inside;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        quest_text.text = "Talk to the Supervisor";
    }

    public void InitLevel()
    {
        Destroy(init_chat);
        quest_text.text = "Go Inside";
    }

    public void WentInside()
    {
        if (!went_inside)
        {
            quest_text.text = "Talk to the Goons";
        }

        went_inside = true;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
