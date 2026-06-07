using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    public float jumpForce = 5f;
    public float maxY = 50f;
    public float minY = -50f;
    
    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        // Ensure gravity is enabled
        rb.gravityScale = 1.5f; 
    }

    void Update()
    {
        KeyCode activeKey = KeyCode.Space;
        
        if (WeatherSystem.Instance != null)
        {
            activeKey = WeatherSystem.Instance.RequiredKey;
        }

        if (Input.GetKeyDown(activeKey))
        {
            // Apply upward force like Flappy Bird
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0); // Reset Y velocity for consistent jump height
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            
            // Notify score manager
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddClick();
            }
        }

        // Clamp Y position to stay within the room height limits
        Vector3 clampedPosition = transform.position;
        clampedPosition.y = Mathf.Clamp(clampedPosition.y, minY, maxY);
        transform.position = clampedPosition;
    }
}
