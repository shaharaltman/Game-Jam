using UnityEngine;
using UnityEngine.InputSystem;

// Moves the alien, makes him jump, plays animations and handles touching platforms and keys
public class PlayerScript : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float acceleration = 15f;
    [SerializeField] private float jumpSpeed = 8f;
    [SerializeField] private float momentumJumpBonus = 0.6f;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private AudioClip jumpSound;

    private Rigidbody2D rb;
    private float moveDirection;
    private bool jumpRequested;
    private bool isGrounded;
    private int groundContacts;

    // Gets the Rigidbody2D of the player
    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    // Called by the Input System when moving left / right
    public void OnMove(InputValue input)
    {
        moveDirection = input.Get<Vector2>().x;
    }

    // Called by the Input System when pressing jump
    public void OnJump(InputValue input)
    {
        jumpRequested = true;
    }

    // Applies movement and jumping with physics, and updates the animations
    private void FixedUpdate()
    {
        isGrounded = groundContacts > 0;
        Vector2 velocity = rb.linearVelocity;
        velocity.x = Mathf.MoveTowards(velocity.x, moveDirection * moveSpeed, acceleration * Time.fixedDeltaTime);

        animator.SetBool("IsMoving", Mathf.Abs(moveDirection) > 0.01f);

        if (jumpRequested)
        {
            jumpRequested = false;

            if (isGrounded)
            {
                // Running faster gives a higher jump
                velocity.y = jumpSpeed + Mathf.Abs(velocity.x) * momentumJumpBonus;
                gameManager.PlaySound(jumpSound);
                if (Mathf.Abs(moveDirection) > 0.01f)
                {
                    animator.SetTrigger("JumpSide");
                }
                else
                {
                    animator.SetTrigger("Jump");
                }
            }
        }

        rb.linearVelocity = velocity;

        animator.SetBool("IsGrounded", isGrounded && velocity.y <= 0f);

        if (Mathf.Abs(moveDirection) > 0.01f)
        {
            // Turn the alien to the walking direction
            spriteRenderer.flipX = moveDirection < 0f;
        }
    }

    // Landing on a platform gives score; touching a key collects it
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Ground"))
        {
            groundContacts++;
            if (rb.linearVelocity.y <= 0f && gameManager != null)
            {
                gameManager.OnPlayerLanded();
                gameManager.ScorePlatformLanding(other);
            }
        }
        else if (other.CompareTag("Key"))
        {
            other.gameObject.SetActive(false);
            if (gameManager != null)
            {
                gameManager.AddKey();
            }
        }
    }

    // Counts when the player leaves a platform
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Ground"))
        {
            groundContacts--;
            if (groundContacts < 0)
            {
                groundContacts = 0;
            }
        }
    }
}