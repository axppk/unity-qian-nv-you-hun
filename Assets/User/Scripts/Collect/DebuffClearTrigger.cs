using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class DebuffClearTrigger : MonoBehaviour
{
    private PlayerDebuffState playerDebuff;

    private void Start()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerDebuff = other.GetComponent<PlayerDebuffState>();
            playerDebuff?.ExitDebuffArea();
        }
    }
}
