using UnityEngine;

namespace LuckyNumber
{
    public enum EnemyKind { Chaser, Shooter, Boss }

    /// <summary>The enemy behaviours. Each region reskins these rather than adding new ones.</summary>
    public class EnemyController : MonoBehaviour
    {
        const int ChaserHp = 10;
        const int ShooterHp = 8;
        const float ChaserSpeed = 2.2f;
        const float ShooterSpeed = 1.8f;
        const float ShooterPreferredDistance = 5f;
        const float ShooterDistanceTolerance = 1f;
        const float ShootIntervalSeconds = 2.2f;
        const float FirstShotDelaySeconds = 1.5f;
        const float KnockbackSpeed = 6f;
        const float KnockbackSeconds = 0.1f;
        const float FlashSeconds = 0.08f;
        const float AnimationFrameSeconds = 0.3f;
        const float ColliderRadius = 0.45f;
        const float BossColliderRadius = 1.3f;
        const float BossMass = 1000f;

        static readonly Color FlashTint = new Color(3f, 3f, 3f);
        static readonly Color WindUpTint = new Color(1f, 0.55f, 0.55f);

        ArenaGame game;
        EnemyKind kind;
        Rigidbody2D body;
        SpriteRenderer sprite;
        Sprite[] frames;
        BossBrain boss;
        float nextShotAt;
        float knockbackUntil;
        float flashUntil;
        Vector2 knockbackVelocity;

        public Collider2D Collider { get; private set; }
        public int Hp { get; private set; }
        public int MaxHp { get; private set; }
        public bool IsBoss => kind == EnemyKind.Boss;

        public static int BaseHp(EnemyKind kind) => kind == EnemyKind.Shooter ? ShooterHp : ChaserHp;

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

            if (Time.time < flashUntil) sprite.color = FlashTint;
            else sprite.color = boss != null && boss.IsWindingUp ? WindUpTint : Color.white;

            if (game.Ended) return;

            boss?.Tick();

            if (kind == EnemyKind.Shooter && Time.time >= nextShotAt)
            {
                nextShotAt = Time.time + ShootIntervalSeconds;
                Vector2 toPlayer = game.Player.Position - (Vector2)transform.position;
                EnemyBullet.Spawn(transform.position, toPlayer.normalized);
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
            Vector2 toPlayer = game.Player.Position - (Vector2)transform.position;
            Vector2 direction = toPlayer.normalized;

            if (kind == EnemyKind.Chaser) return direction * ChaserSpeed;

            float distance = toPlayer.magnitude;
            if (distance > ShooterPreferredDistance + ShooterDistanceTolerance) return direction * ShooterSpeed;
            if (distance < ShooterPreferredDistance - ShooterDistanceTolerance) return -direction * ShooterSpeed;
            return Vector2.zero;
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            var player = collision.collider.GetComponent<PlayerController>();
            if (player != null) player.TakeHit(transform.position);
        }
    }
}
