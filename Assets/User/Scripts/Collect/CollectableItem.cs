using UnityEngine;

public class CollectableItem : MonoBehaviour
{
    private bool isCollected = false;
    private bool isPlayerInRange = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !isCollected)
        {
            isPlayerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
        }
    }

    private void Update()
    {
        if (isPlayerInRange && !isCollected && Input.GetKeyDown(KeyCode.E))
        {
            Collect();
        }
    }

    void Collect()
    {
        isCollected = true;
       // gameObject.SetActive(false);
        CollectionManager.Instance.AddCollectCount();

        // ========== ������ʰȡ����ʱ����Debuff���� ==========
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerDebuffState debuff = player.GetComponent<PlayerDebuffState>();
            debuff?.OnCollectItemWhileDebuff();
        }
    }
}
