using UnityEngine;

namespace LuckyNumber
{
    /// <summary>A thrown die. Its face is set at the throw but only counts if it hits an enemy.</summary>
    public class DieProjectile : MonoBehaviour
    {
        const float Speed = 18f;
        const float SpinDegreesPerSecond = 900f;

        PlayerController thrower;
        Vector2 direction;
        int face;
        float expiresAt;
        bool spent;

        public static DieProjectile Spawn(PlayerController thrower, Vector2 position, Vector2 direction, int face, float range)
        {
            var dieObject = new GameObject("Die");
            dieObject.transform.position = position;
            Greybox.AddSprite(dieObject, Art.Get("ui/die_blank"), Color.white, 20);

            var body = dieObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.linearVelocity = direction * Speed;

            dieObject.AddComponent<CircleCollider2D>().isTrigger = true;

            var die = dieObject.AddComponent<DieProjectile>();
            die.thrower = thrower;
            die.direction = direction;
            die.face = face;
            die.expiresAt = Time.time + range / Speed;
            return die;
        }

        void Update()
        {
            transform.Rotate(0f, 0f, SpinDegreesPerSecond * Time.deltaTime);
            if (!spent && Time.time >= expiresAt) Miss();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (spent) return;

            var enemy = other.GetComponent<EnemyController>();
            if (enemy != null)
            {
                spent = true;
                thrower.OnDieLanded(enemy, direction, face);
                Destroy(gameObject);
            }
            else if (other.attachedRigidbody == null)
            {
                Miss();
            }
        }

        void Miss()
        {
            spent = true;
            GameSound.Play(GameSound.DiceMiss);
            Destroy(gameObject);
        }
    }
}
