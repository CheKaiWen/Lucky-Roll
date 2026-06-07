using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    public GameObject itemPrefab;
    public GameObject obstaclePrefab; // If we want to add damaging obstacles later
    public float spawnRate = 2f;
    public float minY = -40f;
    public float maxY = 40f;
    public float spawnX = 50f;

    private float timer = 0f;

    void Update()
    {
        if (itemPrefab == null) return;

        timer += Time.deltaTime;
        if (timer >= spawnRate)
        {
            timer = 0f;
            SpawnObject(itemPrefab);
        }
    }

    private void SpawnObject(GameObject prefab)
    {
        float randomY = Random.Range(minY, maxY);
        Vector3 spawnPosition = new Vector3(spawnX, randomY, 0);
        GameObject spawned = Instantiate(prefab, spawnPosition, Quaternion.identity);
        
        // Ensure it has the ScrollObject script
        if (spawned.GetComponent<ScrollObject>() == null)
        {
            spawned.AddComponent<ScrollObject>();
        }
    }
}
