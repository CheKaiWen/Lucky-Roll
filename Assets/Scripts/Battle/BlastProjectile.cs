using UnityEngine;

namespace LuckyNumber
{
    /// <summary>The detonated total: a big aimed die that explodes on whatever it reaches.</summary>
    public class BlastProjectile : MonoBehaviour
    {
        const float Speed = 14f;
        const float Range = 9f;
        const float LuckyRadiusScale = 1.6f;

        ArenaGame game;
        PlayerController thrower;
        Detonation blast;
        int bonusDamage;
        float radius;
        float expiresAt;
        float nextTrailAt;
        Vector2 heading;
        bool spent;

        public static void Spawn(ArenaGame game, PlayerController thrower, Vector2 position, Vector2 direction,
            Detonation blast, int bonusDamage, float radius)
        {
            var blastObject = new GameObject("Blast Die");
            blastObject.transform.position = position;
            Greybox.AddSprite(blastObject, Art.Get(blast.IsLucky ? "ui/blast_die_lucky" : "ui/blast_die"), Color.white, 21);

            var body = blastObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.linearVelocity = direction * Speed;

            blastObject.AddComponent<CircleCollider2D>().isTrigger = true;

            var projectile = blastObject.AddComponent<BlastProjectile>();
            projectile.game = game;
            projectile.thrower = thrower;
            projectile.blast = blast;
            projectile.bonusDamage = bonusDamage;
            projectile.radius = blast.IsLucky ? radius * LuckyRadiusScale : radius;
            projectile.expiresAt = Time.time + Range / Speed;
            projectile.heading = direction;
        }

        void Update()
        {
            if (Time.time >= expiresAt) Explode();

            if (Time.time >= nextTrailAt)
            {
                nextTrailAt = Time.time + game.Effects.BlastTrailStep;
                game.Effects.Trail(transform.position, heading);
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var obstacle = other.GetComponent<Obstacle>();
            if (obstacle != null && obstacle.LetsDiceThrough) return;
            if (other.GetComponent<EnemyController>() != null || other.attachedRigidbody == null) Explode();
        }

        void Explode()
        {
            if (spent) return;
            spent = true;

            Vector2 center = transform.position;
            GameSound.Play(blast.IsLucky ? GameSound.BlastLucky : GameSound.BlastNormal);
            game.Feel.HitStop(blast.IsLucky ? 0.12f : 0.05f);
            game.Feel.Shake(blast.IsLucky ? 1f : 0.45f);
            game.ShowBlast(center, blast.IsLucky, radius);
            thrower.LandBlast(game.EnemiesWithin(center, radius), center, blast, bonusDamage, radius);
            game.BreakObstacles(center, radius);
            Destroy(gameObject);
        }
    }
}
