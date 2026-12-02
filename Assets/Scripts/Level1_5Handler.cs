using TMPro;
using UnityEngine;

// Chapter 2, The Logbooks. The plate in the police report is fake, so no garage's logbook has it: the
// detective has to read the real plate off the CCTV tape (CctvTape), match it against the three logbooks,
// and tell the Supervisor which garage had the car. That accusation decides the rest of the story (Accusation).
// The conversations call the public methods below from their nodes.
public class Level1_5Handler : MonoBehaviour
{
    const int Garages = 3;

    public GameObject inventory;
    public TextMeshProUGUI quest_text;
    public GameObject init_chat;
    public GameObject police_report;
    public GameObject joes_logbook;
    public GameObject sals_logbook;
    public GameObject murphys_logbook;
    public ConversationStarter joes_door;     // where each garage's logbook is handed over
    public ConversationStarter sal_chat;
    public ConversationStarter murphy_chat;
    public ConversationStarter accuse_chat;   // the Supervisor asks which garage had the car

    int logbooks;

    void Start()
    {
        quest_text.text = "Talk to the Supervisor";

        // The garages open after the briefing, and the Supervisor's question once the plate can be matched.
        foreach (var chat in new[] { joes_door, sal_chat, murphy_chat, accuse_chat }) chat.enabled = false;
    }

    void Update()
    {
        if (logbooks < Garages || accuse_chat.enabled) return;
        if (!CaseBoard.IsPinned(CctvTape.PlateStill))
        {
            quest_text.text = "None of the logs match. Is there another way to see that plate? (TAB)";
            return;
        }
        quest_text.text = "Match the plate to a logbook, then tell the Supervisor";
        accuse_chat.enabled = true;
    }

    public void InitLevel()
    {
        Destroy(init_chat);
        Give(police_report);
        quest_text.text = "Check the garage logbooks";
        foreach (var chat in new[] { joes_door, sal_chat, murphy_chat }) chat.enabled = true;
    }

    public void TakeJoesLogbook() => TakeLogbook(joes_door, joes_logbook);

    public void TakeSalsLogbook() => TakeLogbook(sal_chat, sals_logbook);

    public void TakeMurphysLogbook() => TakeLogbook(murphy_chat, murphys_logbook);

    // The Supervisor's question: its answers call one of these, then Levelhandler.NextLevel.
    public void AccuseJoe() => Accusation.AccuseJoe();

    public void AccuseSal() => Accusation.AccuseSal();

    void TakeLogbook(ConversationStarter chat, GameObject logbook)
    {
        Destroy(chat.gameObject);
        Give(logbook);
        logbooks++;
    }

    void Give(GameObject item)
    {
        Instantiate(item, item.transform.position, Quaternion.identity, inventory.transform);
    }
}
