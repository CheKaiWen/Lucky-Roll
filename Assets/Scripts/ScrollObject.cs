using UnityEngine;

public class ScrollObject : MonoBehaviour
{
    public float speed = 5f;

    void Update()
    {
        // Move object to the left
        transform.Translate(Vector3.left * speed * Time.deltaTime);

        // Destroy if it goes too far off-screen to the left
        if (transform.position.x < -100f)
        {
            Destroy(gameObject);
        }
    }
}
