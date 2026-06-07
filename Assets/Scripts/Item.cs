using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Item : MonoBehaviour
{
    public float bonusPoints = 10f;

    private void Start()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true; // Ensure it's a trigger
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Remember to set the Player's tag to "Player" in the editor
        if (collision.CompareTag("Player"))
        {
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddPoints(bonusPoints);
                Debug.Log($"Collected Item! Added {bonusPoints} points. Total: {ScoreManager.Instance.CurrentPoints}");
            }
            Destroy(gameObject);
        }
    }
}
