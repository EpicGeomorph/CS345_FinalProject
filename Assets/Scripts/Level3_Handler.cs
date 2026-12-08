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
    public GameObject boss_return_chat;   // Lombardi once he has turned the detective away: a short line, then the same choices
    public GameObject boss_search_chat;
    public GameObject boss_final_chat;
    public GameObject private_files;
    public GameObject real_plate;       // the plate Lombardi's men unscrewed from the wreck, hidden on the table
    public GameObject boss_defeat_chat;
    public GameObject finish_level_chat;

    public bool went_inside;
    public bool checked_documents;
    private Level3Position factory;
    private ConversationStarter factory_door;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        quest_text.text = "Talk to the Supervisor";

        // The factory stays shut until the Supervisor has handed over the search warrant.
        factory = FindFirstObjectByType<Level3Position>();
        factory_door = factory.enter.GetComponent<ConversationStarter>();
        factory_door.enabled = false;
    }

    // The briefing is over, so the factory opens. This runs as soon as the warrant is taken, so the briefing
    // can't linger on the Supervisor if the talk is cut short; "Will do" at its very end calls this again, which does nothing.
    public void InitLevel()
    {
        if (init_chat == null) return;
        Destroy(init_chat);
        quest_text.text = "Go Inside";
        factory_door.enabled = true;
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
        InitLevel();
    }

    // "Then I'll come back." or "I don't need one." at the warrant: the cabinet and table stay shut, and Lombardi
    // greets the detective's next try with the return chat.
    public void TurnedAway()
    {
        boss_return_chat.transform.position = boss_init_chat.transform.position;
        Destroy(boss_init_chat);
        boss_init_chat = boss_return_chat;
    }

    // "I don't need one.": Lombardi's goons walk the detective out of the factory. Walking back in is another try.
    public void ThrownOut()
    {
        quest_text.text = "Go back in and show Lombardi the warrant";
        factory.LeaveFactory();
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

    public void TakePlate()
    {
        Instantiate(real_plate, real_plate.transform.position, Quaternion.identity, inventory.transform);
        Destroy(table_chat);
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
