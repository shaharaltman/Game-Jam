using UnityEngine;

// Laser that takes a life when the player touches it while it is on
public class LaserScript : MonoBehaviour
{
    public GameManager gameManager;
    [SerializeField] private Sprite[] activeSprites;
    [SerializeField, Min(0.1f)] private float hitInterval = 1f;

    private SpriteRenderer spriteRenderer;
    private float nextHitTime;

    // Gets the SpriteRenderer to check the laser animation frame
    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }
    
    // While the player stays in the laser and it is on, takes one life every hitInterval seconds
    private void OnTriggerStay2D(Collider2D other)
    {
        if (Time.time < nextHitTime || other.GetComponent<PlayerScript>() == null)
            return;

        foreach (Sprite sprite in activeSprites)
        {
            if (spriteRenderer.sprite == sprite)
            {
                gameManager.LoseLife();
                nextHitTime = Time.time + hitInterval;
                break;
            }
        }
    }
}