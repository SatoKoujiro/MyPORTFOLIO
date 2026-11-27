using UnityEngine;

public class MissionItem : MonoBehaviour
{
    private GameManager gameManager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void TryCollect(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() == null)
        {
            return;
        }

        gameManager.CollectKeycard();
        gameObject.SetActive(false);
    }

    public void Setup(GameManager manager)
    {
        gameManager = manager;
    }

    public void ResetItem()
    {
        gameObject.SetActive(true);
    }
}
