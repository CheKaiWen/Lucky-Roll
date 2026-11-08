using UnityEngine;

namespace LuckyNumber
{
    public class EnemyBullet : MonoBehaviour
    {
        const float Speed = 4f;
        const float LifetimeSeconds = 6f;

        public static void Spawn(Vector2 position, Vector2 direction)
        {
            var bulletObject = new GameObject("Enemy Bullet");
            bulletObject.transform.position = position;
            Greybox.AddSprite(bulletObject, Art.Get("ui/bullet"), Color.white, 15);

            var body = bulletObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.linearVelocity = direction * Speed;

            bulletObject.AddComponent<CircleCollider2D>().isTrigger = true;
            bulletObject.AddComponent<EnemyBullet>();
            Destroy(bulletObject, LifetimeSeconds);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeHit(transform.position, "cause.bullet");
                Destroy(gameObject);
            }
            else if (other.attachedRigidbody == null)
            {
                var obstacle = other.GetComponent<Obstacle>();
                if (obstacle == null || !obstacle.LetsDiceThrough) Destroy(gameObject);
            }
        }
    }
}
