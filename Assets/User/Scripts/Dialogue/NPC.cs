using UnityEngine;

public class NPC : MonoBehaviour
{
    public DialogueData dialogueData;
    private bool canTalk;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (!DialogueManager.Instance.isDialogueActive && canTalk)
            {
                DialogueManager.Instance.StartDialogue(dialogueData);
            }
            else if (DialogueManager.Instance.isDialogueActive)
            {
                DialogueManager.Instance.NextLine();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            canTalk = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            canTalk = false;
            DialogueManager.Instance.EndDialogue();
        }
    }
}
