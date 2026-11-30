using UnityEngine;
using DialogueEditor;

public class ConversationStarter : MonoBehaviour
{
    // How close the player must be to press E. InteractPrompt uses this too.
    public const float InteractRange = 1.7f;

    [SerializeField] private NPCConversation myConversation;
    private GameObject player;

    void Start()
    {
        player = GameObject.Find("Player");
    }

    //private void OnTriggerStay(Collider other)
    //{
    //    if (other.CompareTag("Player"))
    //    {
    //        if (Input.GetKeyDown(KeyCode.E))
    //        {
    //            ConversationManager.Instance.StartConversation(myConversation);
    //        }
    //    }
    //}

    public void InitChat()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (player)
        {
            // Not while a conversation is already open, so E can't restart it halfway through.
            if (Vector3.Distance(player.transform.position, transform.position) < InteractRange && Input.GetKeyDown(KeyCode.E)
                && !ConversationManager.Instance.IsConversationActive)
            {
                ConversationManager.Instance.StartConversation(myConversation);
            }
        }
    }
}
