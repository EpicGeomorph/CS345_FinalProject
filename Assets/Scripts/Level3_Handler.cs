using TMPro;
using UnityEngine;

public class Level3_Handler : MonoBehaviour
{
    public GameObject inventory;
    public TextMeshProUGUI quest_text;
    public GameObject init_chat;
    public GameObject searchwarrant;
    public GameObject cabinet_chat;
    public GameObject table_chat;
    public GameObject boss_init_chat;
    public GameObject boss_search_chat;
    public GameObject boss_final_chat;
    public GameObject private_files;
    public GameObject boss_defeat_chat;
    public GameObject finish_level_chat;

    public bool went_inside;
    public bool checked_documents;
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

    public void GiveSearchWarrant()
    {
        Instantiate(searchwarrant, searchwarrant.transform.position, Quaternion.identity, inventory.transform);
    }

    public void InitSearchChats()
    {
        quest_text.text = "Search around for clues";
        cabinet_chat.transform.position = new Vector3(-77.11f, 16.17f, 0);
        table_chat.transform.position = new Vector3(-77.48f,13.36f,0);

        boss_search_chat.transform.position = boss_init_chat.transform.position;
        Destroy(boss_init_chat);
    }

    public void CheckedDocument()
    {
        quest_text.text = "Confront the Mob Boss";
        checked_documents = true;

        boss_final_chat.transform.position = boss_search_chat.transform.position;
        Destroy(boss_search_chat);
    }

    public void TakeFiles()
    {
        Instantiate(private_files, private_files.transform.position, Quaternion.identity, inventory.transform);
        Destroy(cabinet_chat);
    }

    public void Confrontation()
    {
        quest_text.text = CaseTheory.Prompt;

        CaseTheory.WhenSolved(() =>
        {
            quest_text.text = "Talk to the Supervisor";
            finish_level_chat.transform.position = transform.position;
        });
        boss_defeat_chat.transform.position = boss_final_chat.transform.position;
        Destroy(boss_final_chat);
    }
}
