using UnityEngine;

namespace LuckyNumber
{
    public enum EnemyKind { Chaser, Shooter, Boss }

    /// <summary>
    /// The enemy behaviours. Each region reskins these rather than adding new ones. Normal enemies
    /// always telegraph: a chaser hurts only with its lunge, and a shooter charges before it fires.
    /// </summary>
    public class EnemyController : MonoBehaviour
    {
        const float ChaserSpeed = 2.7f;
        const float ShooterSpeed = 1.8f;
        const float ChaserReach = 1.9f;
        const float WindUpSeconds = 0.45f;
        const float LungeSeconds = 0.2f;
        const float LungeSpeed = 9f;
        const float RecoverSeconds = 0.5f;
        const float ShooterPreferredDistance = 5f;
        const float ShooterDistanceTolerance = 1f;
        const float ShotChargeSeconds = 0.6f;
        const float ShotIntervalSeconds = 1.8f;
        const float FirstShotDelaySeconds = 1.5f;
        const float KnockbackSpeed = 6f;
        const float KnockbackSeconds = 0.1f;
        const float FlashSeconds = 0.08f;
        const float AnimationFrameSeconds = 0.3f;
        const float ColliderRadius = 0.45f;
        const float BossColliderRadius = 1.3f;
        const float BossMass = 1000f;
        const float SteerLookAhead = 1.2f;

        static readonly Color FlashTint = new Color(3f, 3f, 3f);
        static readonly Color WindUpTint = new Color(1f, 0.55f, 0.55f);
        static readonly RaycastHit2D[] SteerHits = new RaycastHit2D[6];

        enum Stance { Moving, WindingUp, Lunging, Recovering }

        ArenaGame game;
        EnemyKind kind;
        Rigidbody2D body;
        SpriteRenderer sprite;
        Sprite[] frames;
        BossBrain boss;
        Stance stance;
        float stanceUntil;
        float nextShotAt;
        float knockbackUntil;
        float flashUntil;
        Vector2 knockbackVelocity;
        Vector2 lungeDirection;

        public Collider2D Collider { get; private set; }
        public int Hp { get; private set; }
        public int MaxHp { get; private set; }
        public bool IsBoss => kind == EnemyKind.Boss;

        Vector2 ToPlayer => game.Player.Position - (Vector2)transform.position;

        public static EnemyController Spawn(ArenaGame game, EnemyKind kind, LevelRules region, Vector2 position, int hp)
        {
            string prefix = $"enemy/{region.id}_{kind.ToString().ToLowerInvariant()}";
            var enemyObject = new GameObject($"{region.id} {kind}");
            enemyObject.transform.position = position;

            var enemy = enemyObject.AddComponent<EnemyController>();
            enemy.game = game;
            enemy.kind = kind;
            enemy.Hp = enemy.MaxHp = hp;
            enemy.frames = new[] { Art.Get(prefix + "_0"), Art.Get(prefix + "_1") };
            enemy.sprite = Greybox.AddSprite(enemyObject, enemy.frames[0], Color.white, 10);
            enemy.nextShotAt = Time.time + FirstShotDelaySeconds;

            enemy.body = enemyObject.AddComponent<Rigidbody2D>();
            enemy.body.gravityScale = 0f;
            enemy.body.freezeRotation = true;

            var circle = enemyObject.AddComponent<CircleCollider2D>();
            circle.radius = enemy.IsBoss ? BossColliderRadius : ColliderRadius;
            enemy.Collider = circle;

            if (enemy.IsBoss)
            {
                enemy.body.mass = BossMass;
                enemy.boss = new BossBrain(game, enemy, region);
            }
            return enemy;
        }

        public void TakeDamage(int damage, Vector2 direction)
        {
            Hp -= damage;
            GameSound.Play(Hp <= 0 ? GameSound.EnemyDeath : GameSound.EnemyHit);
            flashUntil = Time.time + FlashSeconds;
            game.Feel.Popup((Vector2)transform.position + Vector2.up * 0.8f, damage.ToString(), Color.white);

            if (!IsBoss)
            {
                knockbackUntil = Time.time + KnockbackSeconds;
                knockbackVelocity = direction * KnockbackSpeed;
            }

            if (Hp <= 0)
            {
                game.OnEnemyDied(this);
                Destroy(gameObject);
            }
        }

        void Update()
        {
            sprite.sprite = frames[(int)(Time.time / AnimationFrameSeconds) % frames.Length];

            bool telegraphing = stance == Stance.WindingUp || (boss != null && boss.IsWindingUp);
            if (Time.time < flashUntil) sprite.color = FlashTint;
            else sprite.color = telegraphing ? WindUpTint : Color.white;

            if (game.Ended) return;

            boss?.Tick();
            if (kind == EnemyKind.Chaser) TickChaser();
            if (kind == EnemyKind.Shooter) TickShooter();
        }

        void Enter(Stance next, float seconds)
        {
            stance = next;
            stanceUntil = Time.time + seconds;
        }

        void TickChaser()
        {
            if (Time.time < stanceUntil) return;

            switch (stance)
            {
                case Stance.Moving:
                    if (ToPlayer.magnitude <= ChaserReach)
                    {
                        lungeDirection = ToPlayer.normalized;
                        Enter(Stance.WindingUp, WindUpSeconds);
                    }
                    break;
                case Stance.WindingUp:
                    Enter(Stance.Lunging, LungeSeconds);
                    break;
                case Stance.Lunging:
                    Enter(Stance.Recovering, RecoverSeconds);
                    break;
                case Stance.Recovering:
                    Enter(Stance.Moving, 0f);
                    break;
            }
        }

        void TickShooter()
        {
            if (Time.time < stanceUntil) return;

            if (stance == Stance.WindingUp)
            {
                EnemyBullet.Spawn(transform.position, ToPlayer.normalized);
                nextShotAt = Time.time + ShotIntervalSeconds - ShotChargeSeconds;
                Enter(Stance.Moving, 0f);
            }
            else if (Time.time >= nextShotAt)
            {
                Enter(Stance.WindingUp, ShotChargeSeconds);
            }
        }

        void FixedUpdate()
        {
            if (Time.time < knockbackUntil)
            {
                body.linearVelocity = knockbackVelocity;
                return;
            }

            if (game.Ended) body.linearVelocity = Vector2.zero;
            else body.linearVelocity = boss != null ? boss.Velocity : DesiredVelocity();
        }

        Vector2 DesiredVelocity()
        {
            if (stance == Stance.Lunging) return lungeDirection * LungeSpeed;
            if (stance != Stance.Moving) return Vector2.zero;

            Vector2 direction = ToPlayer.normalized;
            if (kind == EnemyKind.Chaser) return SteerAroundBlocks(direction) * ChaserSpeed;

            float distance = ToPlayer.magnitude;
            if (distance > ShooterPreferredDistance + ShooterDistanceTolerance) return SteerAroundBlocks(direction) * ShooterSpeed;
            if (distance < ShooterPreferredDistance - ShooterDistanceTolerance) return -direction * ShooterSpeed;
            return Vector2.zero;
        }

        /// <summary>No pathfinding: if a block is straight ahead, walk along its face instead.</summary>
        Vector2 SteerAroundBlocks(Vector2 direction)
        {
            int count = Collider.Cast(direction, SteerHits, SteerLookAhead);
            for (int i = 0; i < count; i++)
            {
                if (SteerHits[i].collider.attachedRigidbody != null) continue;

                Vector2 normal = SteerHits[i].normal;
                var along = new Vector2(-normal.y, normal.x);
                return Vector2.Dot(along, direction) >= 0f ? along : -along;
            }
            return direction;
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            var player = collision.collider.GetComponent<PlayerController>();
            if (player == null) return;

            if (IsBoss) player.TakeHit(transform.position, "BOSS");
            else if (stance == Stance.Lunging) player.TakeHit(transform.position, "LUNGE");
        }
    }
}
