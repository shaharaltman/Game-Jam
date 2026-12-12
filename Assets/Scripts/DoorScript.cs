using UnityEngine;

// Exit door - tells the GameManager when the player reaches it
public class DoorScript : MonoBehaviour
{
    public GameManager gameManager;

    // When the player touches the door, try to win
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && gameManager != null)
        {
            gameManager.ReachDoor();
        }
    }
}