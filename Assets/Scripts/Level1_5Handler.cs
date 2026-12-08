using TMPro;
using UnityEngine;

// Chapter 2, The Logbooks. The plate in the police report is fake, so no garage's logbook has it: the
// detective has to read the real plate off the CCTV tape (CctvTape), match it against the three logbooks,
// and tell the Supervisor which garage had the car. That accusation decides the rest of the story (Accusation).
// The objective names the garages west to east and strikes each one out once its logbook is taken.
// The conversations call the public methods below from their nodes.
public class Level1_5Handler : MonoBehaviour
{
    const string LogbooksObjective = "Check the garage logbooks: ";
    const string GarageSeparator = " · ";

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

    bool joesTaken;
    bool murphysTaken;
    bool salsTaken;
    bool askedForPlate;   // the objective already says no logbook matches

    void Start()
    {
        quest_text.text = "Talk to the Supervisor";

        // The garages open after the briefing, and the Supervisor's question once the plate can be matched.
        foreach (var chat in new[] { joes_door, sal_chat, murphy_chat, accuse_chat }) chat.enabled = false;
    }

    void Update()
    {
        if (!(joesTaken && murphysTaken && salsTaken) || accuse_chat.enabled) return;
        if (!CaseBoard.IsPinned(CctvTape.PlateStill))
        {
            // Written once: the objective HUD treats every write as a new lead.
            if (!askedForPlate) quest_text.text = "None of the logs match. Is there another way to see that plate? (TAB)";
            askedForPlate = true;
            return;
        }
        quest_text.text = "Match the plate to a logbook, then tell the Supervisor";
        accuse_chat.enabled = true;
    }

    public void InitLevel()
    {
        Destroy(init_chat);
        Give(police_report);
        ShowLogbooks();
        foreach (var chat in new[] { joes_door, sal_chat, murphy_chat }) chat.enabled = true;
    }

    public void TakeJoesLogbook()
    {
        joesTaken = true;
        TakeLogbook(joes_door, joes_logbook);
    }

    public void TakeSalsLogbook()
    {
        salsTaken = true;
        TakeLogbook(sal_chat, sals_logbook);
    }

    public void TakeMurphysLogbook()
    {
        murphysTaken = true;
        TakeLogbook(murphy_chat, murphys_logbook);
    }

    // The Supervisor's question: its answers call one of these, then Levelhandler.NextLevel.
    public void AccuseJoe() => Accusation.AccuseJoe();

    public void AccuseSal() => Accusation.AccuseSal();

    void TakeLogbook(ConversationStarter chat, GameObject logbook)
    {
        Destroy(chat.gameObject);
        Give(logbook);
        ShowLogbooks();
    }

    /// <summary>The logbooks objective, west to east, with the garages already checked struck out.</summary>
    void ShowLogbooks()
    {
        quest_text.text = LogbooksObjective + Garage("Joe's", joesTaken) + GarageSeparator
            + Garage("Murphy's", murphysTaken) + GarageSeparator + Garage("Sal's", salsTaken);
    }

    static string Garage(string name, bool taken) => taken ? "<s>" + name + "</s>" : name;

    void Give(GameObject item)
    {
        Instantiate(item, item.transform.position, Quaternion.identity, inventory.transform);
    }
}
