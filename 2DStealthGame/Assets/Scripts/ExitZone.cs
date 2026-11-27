using UnityEngine;

public class ExitZone : MonoBehaviour
{
    private GameManager gameManager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() != null)
        {
            gameManager.TryExtract();
        }
    }

    public void Setup(GameManager manager)
    {
        gameManager = manager;
    }
}
