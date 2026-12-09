using TMPro;
using UnityEngine;

// Chapter 3. The waiter comes first, then the garage the player accused in Chapter 2 (Accusation). Joe
// confesses; Sal, who turned the job down, only looks guilty. Either way the mechanic hands over the
// mob's address. One garage interior serves both garages: whoever was accused is behind the counter.
public class Level2Handler : MonoBehaviour
{
    public GameObject enter_r;
    public GameObject enter_m;
    public TextMeshProUGUI quest_text;
    public GameObject init_chat;
    public GameObject init_waiter_chat;
    public GameObject joe;
    public GameObject sal;
    public ConversationStarter joe_chat;
    public ConversationStarter sal_chat;
    public ConversationStarter joe_return_chat;   // "You again?": Joe once the detective has walked out on him
    public Transform joes_door;
    public Transform sals_door;
    public GameObject final_chat;
    public GameObject wrong_man_final_chat;   // the same report to the Supervisor, but Sal never confessed
    public GameObject inventory;
    public GameObject address_item;
    public bool talkedToMechanic = false;
    public bool talkedToWaiter = false;
    public bool gotAddress = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        quest_text.text = "Talk to the Supervisor";

        joe.SetActive(!Accusation.WrongMan);
        sal.SetActive(Accusation.WrongMan);
        joe_chat.enabled = !Accusation.WrongMan;
        sal_chat.enabled = Accusation.WrongMan;
    }

    public void InitLevel()
    {
        Destroy(init_chat);
        quest_text.text = "Talk to the waiter";

        enter_r.transform.position = new Vector3(10.4f,5.26f,0);
    }

    // The end of the waiter's story: someone ordered the killing and paid a mechanic for it.
    public void HeardWaiter()
    {
        talkedToWaiter = true;
        Destroy(init_waiter_chat);
        Testimony.Pin(Testimony.WaiterTip);

        quest_text.text = "Go to " + Accusation.Garage;
        enter_m.transform.position = (Accusation.WrongMan ? sals_door : joes_door).position;
    }

    // "Fine. I'll be back." before Joe broke: from now on he greets the detective with the return chat.
    public void PutOffJoe()
    {
        joe_return_chat.transform.position = joe_chat.transform.position;
        Destroy(joe_chat.gameObject);
        joe_chat = joe_return_chat;
    }

    // The line where Joe breaks, by the photo or by his ma: the camera closes in on him until he has given his statement.
    public void JoeBreaks() => Cinematic.Focus(joe.transform);

    public void GotMechanicConfession()
    {
        Cinematic.Release();
        TookStatement(joe_chat, Testimony.JoeConfession);
    }

    public void GotSalsStatement() => TookStatement(sal_chat, Testimony.SalStatement);

    void TookStatement(ConversationStarter chat, string statement)
    {
        talkedToMechanic = true;
        Destroy(chat.gameObject);
        Testimony.Pin(statement);

        quest_text.text = "Inspect the Note";
        Instantiate(address_item, address_item.transform.position, Quaternion.identity, inventory.transform);
    }

    // Called by the Address note's inspect hotspot (Level2AddressInspectView > Hotspot_Address)
    public void GotAddress()
    {
        quest_text.text = CaseTheory.Prompt;
        gotAddress = true;

        CaseTheory.WhenSolved(() =>
        {
            quest_text.text = "Talk to the Supervisor";
            (Accusation.WrongMan ? wrong_man_final_chat : final_chat).transform.position = transform.position;
        });
    }
}
