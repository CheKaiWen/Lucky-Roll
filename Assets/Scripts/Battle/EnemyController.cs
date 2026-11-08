using UnityEngine;

namespace LuckyNumber
{
    public enum EnemyKind { Chaser, Shooter, Boss, Special }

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
        const float EliteSize = 1.5f;
        const float EliteSpeed = 1.25f;
        const float FleeSpeed = 4.2f;
        const float FleeSeconds = 6f;
        const float DistractedReach = 0.5f;
        const int StunnedDamageScale = 2;
        const float CardTextHeight = 0.95f;
        const float CardTextSize = 1.6f;
        const float WedgeCheckSeconds = 0.8f;
        const float WedgeDistance = 0.5f;
        const float PacingCheckSeconds = 2.4f;
        const float PacingDistance = 1.5f;
        const float TagHeight = 0.95f;
        const float TagSize = 1.2f;
        const float ApproachGapSeconds = 0.2f;
        const float SidestepSeconds = 1.3f;
        const float SidestepDegrees = 120f;

        static readonly Color FlashTint = new Color(3f, 3f, 3f);
        static readonly Color WindUpTint = new Color(1f, 0.55f, 0.55f);
        static readonly Color EliteTint = new Color(1f, 0.85f, 0.45f);
        static readonly Color StunTint = new Color(0.6f, 0.75f, 1f);
        static readonly Color ThiefTint = new Color(0.75f, 0.5f, 1f);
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
        float stunUntil;
        float distractedUntil;
        float fleeUntil;
        float nextWedgeCheckAt;
        float nextPacingCheckAt;
        float lastApproachAt;
        float shieldedUntil;
        float sidestepUntil;
        Vector2 lastCheckedAt;
        Vector2 pacingFrom;
        Vector2 sidestep;
        Sprite[] disguise;
        Vector2 knockbackVelocity;
        Vector2 distraction;
        Vector2 lungeDirection;

        public Collider2D Collider { get; private set; }
        public EnemyTrait Trait { get; private set; }
        public bool IsTakingAim => stance == Stance.WindingUp;
        public int Hp { get; private set; }
        public int MaxHp { get; private set; }
        public int CardValue { get; private set; }
        public int StolenTotal { get; private set; }
        public bool IsElite { get; private set; }

        /// <summary>While true, nothing can hurt this enemy.</summary>
        public bool IsDeathless { get; set; }

        public bool IsBoss => kind == EnemyKind.Boss;
        public bool IsChaser => kind == EnemyKind.Chaser;
        public bool IsThief => StolenTotal > 0;
        public bool IsStunned => Time.time < stunUntil;

        Vector2 ToPlayer => game.Player.Position - (Vector2)transform.position;

        /// <param name="trait">What makes this enemy special, or null for the plain behaviour.</param>
        public static EnemyController Spawn(ArenaGame game, EnemyKind kind, LevelRules region, Vector2 position, int hp, bool elite, EnemyTrait trait = null)
        {
            string prefix = $"enemy/{region.id}_{kind.ToString().ToLowerInvariant()}";
            var enemyObject = new GameObject($"{region.id} {kind}");
            enemyObject.transform.position = position;

            var enemy = enemyObject.AddComponent<EnemyController>();
            enemy.game = game;
            enemy.kind = kind;
            enemy.Hp = enemy.MaxHp = hp;
            enemy.IsElite = elite;
            if (elite) enemyObject.transform.localScale = Vector3.one * EliteSize;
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

            enemy.Trait = trait;
            trait?.Bind(game, enemy);
            return enemy;
        }

        /// <summary>A short mark over its head, for what makes this enemy different.</summary>
        public void ShowTag(string tag)
        {
            TextMesh text = Greybox.AddWorldText(transform, Vector3.up * TagHeight, TagSize, 40);
            text.text = tag;
            text.color = ArenaGame.Gold;
            Greybox.AddWorldOutline(text);
        }

        /// <summary>Looks like this sprite until called again with null.</summary>
        public void Disguise(Sprite look)
        {
            disguise = look != null ? new[] { look } : null;
        }

        /// <summary>Takes half damage for this long.</summary>
        public void Shield(float seconds)
        {
            shieldedUntil = Time.time + seconds;
        }

        /// <summary>Goes with no reward, as when its summoner dies.</summary>
        public void Vanish()
        {
            if (this == null || Hp <= 0) return;

            game.OnEnemyEscaped(this);
            Destroy(gameObject);
        }

        /// <param name="face">The face of the die that landed, or 0 for anything else.</param>
        public void TakeDamage(int damage, Vector2 direction, int face = 0)
        {
            // Several effects can land in one frame, before a killed enemy has gone.
            if (Hp <= 0) return;

            if (IsDeathless)
            {
                game.Feel.Popup((Vector2)transform.position + Vector2.up * 1.8f, Loc.T("koschei.deathless"), ArenaGame.Curse);
                return;
            }

            if (IsStunned) damage *= StunnedDamageScale;
            if (Time.time < shieldedUntil) damage = Mathf.CeilToInt(damage / 2f);

            if (Trait != null)
            {
                damage = Trait.AdjustDamage(damage, face);
                if (damage <= 0)
                {
                    game.Feel.Popup((Vector2)transform.position + Vector2.up * 0.8f, Loc.T("pop.blocked"), ArenaGame.Calm);
                    return;
                }
            }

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
                if (IsThief) game.Player.RecoverTotal(StolenTotal);
                Trait?.OnDied();
                game.OnEnemyDied(this);
                Destroy(gameObject);
                return;
            }

            Trait?.OnDamaged();
        }

        /// <summary>Holds a card, whose number is what hitting this enemy scores.</summary>
        public void ShowCard(int value)
        {
            CardValue = value;
            TextMesh text = Greybox.AddWorldText(transform, Vector3.up * CardTextHeight, CardTextSize, 40);
            text.text = value.ToString();
            text.color = ArenaGame.Gold;
            Greybox.AddWorldOutline(text);
        }

        public void Stun(float seconds)
        {
            stunUntil = Time.time + seconds;
        }

        /// <summary>Runs off with the player's total until caught or out of sight.</summary>
        public void StealAndFlee(int total)
        {
            StolenTotal = total;
            fleeUntil = Time.time + FleeSeconds;
            Enter(Stance.Moving, 0f);
        }

        public void Distract(Vector2 point, float seconds)
        {
            distraction = point;
            distractedUntil = Time.time + seconds;
            Enter(Stance.Moving, 0f);
        }

        void Update()
        {
            Sprite[] look = disguise ?? frames;
            sprite.sprite = look[(int)(Time.time / AnimationFrameSeconds) % look.Length];

            bool telegraphing = stance == Stance.WindingUp || (boss != null && boss.IsWindingUp);
            if (Time.time < flashUntil) sprite.color = FlashTint;
            else if (IsStunned) sprite.color = StunTint;
            else if (IsThief) sprite.color = ThiefTint;
            else if (telegraphing) sprite.color = WindUpTint;
            else sprite.color = IsElite ? EliteTint : Color.white;
            if (Trait != null) sprite.color = Trait.Tint(sprite.color);

            if (game.Ended) return;

            if (IsThief && Time.time >= fleeUntil)
            {
                game.OnEnemyEscaped(this);
                Destroy(gameObject);
                return;
            }

            boss?.Tick();
            if (IsStunned || IsThief || Time.time < distractedUntil) return;

            Trait?.Tick();
            if (this == null || Hp <= 0 || (Trait != null && Trait.IsWaiting)) return;

            if (kind == EnemyKind.Chaser) TickChaser();
            if (kind == EnemyKind.Shooter && (Trait == null || Trait.Shoots)) TickShooter();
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

            if (game.Ended || IsStunned) body.linearVelocity = Vector2.zero;
            else body.linearVelocity = (boss != null ? boss.Velocity : DesiredVelocity()) * game.GroundSpeedAt(transform.position);
        }

        Vector2 DesiredVelocity()
        {
            if (IsThief) return -ToPlayer.normalized * FleeSpeed;

            if (Time.time < distractedUntil)
            {
                Vector2 toMarble = distraction - (Vector2)transform.position;
                return toMarble.magnitude > DistractedReach ? toMarble.normalized * ChaserSpeed : Vector2.zero;
            }

            if (Trait != null && Trait.Moves(out Vector2 ownMove)) return ownMove * game.EnemySpeedScale;

            if (stance == Stance.Lunging) return lungeDirection * LungeSpeed;
            if (stance != Stance.Moving) return Vector2.zero;

            Vector2 direction = ToPlayer.normalized;
            float pace = game.EnemySpeedScale * (IsElite ? EliteSpeed : 1f) * (Trait?.SpeedScale ?? 1f);
            if (kind == EnemyKind.Chaser) return Approach(direction) * (ChaserSpeed * pace);

            float distance = ToPlayer.magnitude;
            if (distance > ShooterPreferredDistance + ShooterDistanceTolerance) return Approach(direction) * (ShooterSpeed * pace);
            if (distance < ShooterPreferredDistance - ShooterDistanceTolerance) return -direction * (ShooterSpeed * pace);
            return Vector2.zero;
        }

        Vector2 Approach(Vector2 direction)
        {
            CheckIfWedged(direction);
            return Time.time < sidestepUntil ? sidestep : SteerAroundBlocks(direction);
        }

        /// <summary>
        /// Steering can pin an enemy in the corner between two obstacles, shuffling to and fro. If
        /// it has got almost nowhere while trying to walk, it strikes off at an angle for a moment.
        /// The longer check catches an enemy pacing up and down a wall, which the short one misses.
        /// </summary>
        void CheckIfWedged(Vector2 direction)
        {
            Vector2 here = transform.position;

            // Standing still for a lunge or a stun says nothing about being stuck.
            bool justStarted = Time.time - lastApproachAt > ApproachGapSeconds;
            lastApproachAt = Time.time;
            if (justStarted)
            {
                lastCheckedAt = pacingFrom = here;
                nextWedgeCheckAt = Time.time + WedgeCheckSeconds;
                nextPacingCheckAt = Time.time + PacingCheckSeconds;
                return;
            }

            bool wedged = false;
            if (Time.time >= nextWedgeCheckAt)
            {
                nextWedgeCheckAt = Time.time + WedgeCheckSeconds;
                wedged = Vector2.Distance(here, lastCheckedAt) < WedgeDistance;
                lastCheckedAt = here;
            }
            if (Time.time >= nextPacingCheckAt)
            {
                nextPacingCheckAt = Time.time + PacingCheckSeconds;
                wedged |= Vector2.Distance(here, pacingFrom) < PacingDistance;
                pacingFrom = here;
            }
            if (!wedged) return;

            float turn = Random.value < 0.5f ? SidestepDegrees : -SidestepDegrees;
            sidestep = Quaternion.Euler(0f, 0f, turn) * direction;
            sidestepUntil = Time.time + SidestepSeconds;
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

            if (IsBoss)
            {
                player.TakeHit(transform.position, "cause.boss");
                return;
            }
            if (Trait != null && Trait.HurtsOnTouch)
            {
                player.TakeHit(transform.position, "cause.touch");
                return;
            }
            if (stance != Stance.Lunging) return;

            Enter(Stance.Recovering, RecoverSeconds);
            if (kind != EnemyKind.Chaser || !game.Mechanic.OnChaserHit(this))
                player.TakeHit(transform.position, "cause.lunge");
        }
    }
}
