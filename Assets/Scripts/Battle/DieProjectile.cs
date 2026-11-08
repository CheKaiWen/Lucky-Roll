using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>A thrown die. Its face is set at the throw but only counts if it hits an enemy.</summary>
    public class DieProjectile : MonoBehaviour
    {
        const float Speed = 18f;
        const float SpinDegreesPerSecond = 900f;
        const float CatchDistance = 1f;
        const int EveryEnemy = 99;
        const float BounceFlightSeconds = 0.3f;

        PlayerController thrower;
        Rigidbody2D body;
        Vector2 direction;
        int face;
        float expiresAt;
        int piercesLeft;
        bool spent;
        bool boomerang;
        bool returning;
        float nextTrailAt;
        readonly HashSet<EnemyController> alreadyHit = new HashSet<EnemyController>();

        /// <summary>False for a die that deals damage without adding to the total.</summary>
        public bool Scores { get; set; } = true;

        public static DieProjectile Spawn(PlayerController thrower, Vector2 position, Vector2 direction, int face, float range)
        {
            var dieObject = new GameObject("Die");
            dieObject.transform.position = position;
            Greybox.AddSprite(dieObject, Art.Get("ui/die_blank"), thrower.Effects.DieTint, 20);

            var body = dieObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.linearVelocity = direction * Speed;

            dieObject.AddComponent<CircleCollider2D>().isTrigger = true;

            var die = dieObject.AddComponent<DieProjectile>();
            die.thrower = thrower;
            die.body = body;
            die.direction = direction;
            die.face = face;
            die.expiresAt = Time.time + range / Speed;
            die.piercesLeft = thrower.Stats.piercing;
            return die;
        }

        /// <summary>Flies out through everything, then back to the thrower. Only the way out scores.</summary>
        public void MakeBoomerang()
        {
            boomerang = true;
            piercesLeft = EveryEnemy;
        }

        void Update()
        {
            transform.Rotate(0f, 0f, SpinDegreesPerSecond * Time.deltaTime);
            if (spent) return;

            if (Time.time >= nextTrailAt)
            {
                nextTrailAt = Time.time + thrower.Effects.DieTrailStep;
                thrower.Effects.Trail(transform.position, direction);
            }

            if (returning) FlyHome();
            else if (Time.time >= expiresAt) EndFlight();
        }

        void FlyHome()
        {
            Vector2 toThrower = thrower.Position - (Vector2)transform.position;
            if (toThrower.magnitude <= CatchDistance)
            {
                spent = true;
                Destroy(gameObject);
                return;
            }

            direction = toThrower.normalized;
            body.linearVelocity = direction * Speed;
        }

        void EndFlight()
        {
            if (!boomerang)
            {
                Miss();
                return;
            }

            returning = true;
            Scores = false;
            alreadyHit.Clear();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (spent) return;

            var obstacle = other.GetComponent<Obstacle>();
            if (obstacle != null)
            {
                if (returning || obstacle.LetsDiceThrough) return;

                obstacle.Strike(thrower.Game);
                if (obstacle.Bounces) BounceOff(other.transform.position);
                else EndFlight();
                return;
            }

            var prop = other.GetComponent<RoomProp>();
            if (prop != null)
            {
                if (returning) return;

                prop.Hit?.Invoke(prop, face);
                if (boomerang)
                {
                    EndFlight();
                    return;
                }

                spent = true;
                Destroy(gameObject);
                return;
            }

            var enemy = other.GetComponent<EnemyController>();
            if (enemy != null)
            {
                if (!alreadyHit.Add(enemy)) return;

                thrower.OnDieLanded(enemy, direction, face, Scores);
                if (piercesLeft-- > 0) return;

                spent = true;
                Destroy(gameObject);
            }
            else if (other.attachedRigidbody == null && !returning)
            {
                EndFlight();
            }
        }

        /// <summary>Turns the die aside along the face it struck, and gives it a little more flight.</summary>
        void BounceOff(Vector2 bumper)
        {
            Vector2 away = (Vector2)transform.position - bumper;
            Vector2 normal = Mathf.Abs(away.x) > Mathf.Abs(away.y) ? new Vector2(Mathf.Sign(away.x), 0f) : new Vector2(0f, Mathf.Sign(away.y));
            direction = Vector2.Reflect(direction, normal);
            body.linearVelocity = direction * Speed;
            expiresAt = Mathf.Max(expiresAt, Time.time + BounceFlightSeconds);
        }

        void Miss()
        {
            spent = true;
            GameSound.Play(GameSound.DiceMiss);
            if (Scores) thrower.OnDieMissed(transform.position);
            Destroy(gameObject);
        }
    }
}
