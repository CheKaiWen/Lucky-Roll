using UnityEngine;
using UnityEngine.InputSystem;

namespace LuckyNumber
{
    /// <summary>WASD to move, left click to throw a die, right click to detonate, Shift to dash.</summary>
    public class PlayerController : MonoBehaviour
    {
        const int StartingHp = 6;
        const float DashSpeedScale = 3f;
        const float DashSeconds = 0.15f;
        const float HurtInvulnerableSeconds = 0.7f;
        const float HurtKnockbackSpeed = 7f;
        const float HurtKnockbackSeconds = 0.1f;
        const float CursedSpeedScale = 0.6f;
        const float BustStunSeconds = 1f;
        const float ThrowPoseSeconds = 0.15f;
        const float WalkFrameSeconds = 0.1f;
        const float IdleFrameSeconds = 0.45f;
        const float AimMarkerDistance = 1.1f;
        const float BlinkSpeed = 20f;
        const float LuckyPulseSpeed = 12f;

        static readonly Color CursedTint = new Color(0.75f, 0.5f, 1f);
        static readonly Vector2 ColliderSize = new Vector2(0.6f, 0.6f);
        static readonly Vector2 ColliderOffset = new Vector2(0f, -0.4f);

        ArenaGame game;
        Camera aimCamera;
        Rigidbody2D body;
        Collider2D bodyCollider;
        SpriteRenderer sprite;
        Transform aimMarker;
        TextMesh totalText;
        DieProjectile dieInFlight;

        Sprite[] idleFrames;
        Sprite[] walkFrames;
        Sprite throwFrame;
        Sprite dashFrame;

        Vector2 moveInput;
        Vector2 lastMove = Vector2.right;
        Vector2 aimDirection = Vector2.right;
        Vector2 dashDirection;
        Vector2 knockback;
        float knockbackUntil;
        float dashUntil;
        float dashReadyAt;
        float throwReadyAt;
        float throwPoseUntil;
        float stunUntil;
        float cursedUntil;
        float invulnerableUntil;
        bool passingThroughEnemies;

        public PlayerStats Stats { get; } = new PlayerStats();
        public LuckMeter Meter { get; private set; }
        public int MaxHp { get; private set; } = StartingHp;
        public int Hp { get; private set; } = StartingHp;
        public Vector2 Position => transform.position;
        public bool IsDashing => Time.time < dashUntil;
        public bool IsStunned => Time.time < stunUntil;
        public bool IsCursed => Time.time < cursedUntil;
        bool IsInvulnerable => IsDashing || Time.time < invulnerableUntil;

        public static PlayerController Spawn(ArenaGame game, LuckMeter meter, Camera aimCamera)
        {
            var playerObject = new GameObject("Player");

            var player = playerObject.AddComponent<PlayerController>();
            player.game = game;
            player.Meter = meter;
            player.aimCamera = aimCamera;
            player.sprite = Greybox.AddSprite(playerObject, null, Color.white, 12);

            player.body = playerObject.AddComponent<Rigidbody2D>();
            player.body.gravityScale = 0f;
            player.body.freezeRotation = true;
            player.body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var box = playerObject.AddComponent<BoxCollider2D>();
            box.size = ColliderSize;
            box.offset = ColliderOffset;
            player.bodyCollider = box;

            var marker = new GameObject("Aim Marker");
            marker.transform.SetParent(playerObject.transform, false);
            marker.transform.localScale = Vector3.one * 0.2f;
            Greybox.AddSprite(marker, Greybox.Circle, Color.white, 13);
            player.aimMarker = marker.transform;

            player.totalText = Greybox.AddWorldText(playerObject.transform, Vector3.up * 1.15f, 0.7f, 50);
            return player;
        }

        /// <summary>Changes outfit for a new region.</summary>
        public void SetRegion(LevelRules region)
        {
            string prefix = $"player/{region.id}_";
            idleFrames = new[] { Art.Get(prefix + "idle_0"), Art.Get(prefix + "idle_1") };
            walkFrames = new[]
            {
                Art.Get(prefix + "walk_0"), Art.Get(prefix + "walk_1"),
                Art.Get(prefix + "walk_2"), Art.Get(prefix + "walk_3"),
            };
            throwFrame = Art.Get(prefix + "throw_0");
            dashFrame = Art.Get(prefix + "dash_0");
        }

        /// <summary>Puts the player at the start of a new room with nothing carried over.</summary>
        public void EnterRoom(Vector2 position)
        {
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector2.zero;
            ClearRoomState();
        }

        /// <summary>The total and curse end with the room; HP and upgrades stay.</summary>
        public void ClearRoomState()
        {
            Meter.Clear();
            cursedUntil = 0f;
            stunUntil = 0f;
        }

        public void Heal(int amount)
        {
            Hp = Mathf.Min(MaxHp, Hp + amount);
        }

        public void RaiseMaxHp(int amount, int heal)
        {
            MaxHp += amount;
            Heal(heal);
        }

        void Update()
        {
            ShowState();

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (!game.PlayerHasControl || keyboard == null || mouse == null)
            {
                moveInput = Vector2.zero;
                return;
            }

            UpdateAim(mouse.position.ReadValue());

            if (IsStunned)
            {
                moveInput = Vector2.zero;
                return;
            }

            moveInput = ReadMove(keyboard);
            if (moveInput != Vector2.zero) lastMove = moveInput;

            if (keyboard.leftShiftKey.wasPressedThisFrame) Dash();
            if (IsDashing) return;

            if (mouse.leftButton.wasPressedThisFrame) ThrowDie();
            if (mouse.rightButton.wasPressedThisFrame) Detonate();
        }

        void FixedUpdate()
        {
            if (passingThroughEnemies && !IsDashing) SetPassThroughEnemies(false);

            if (Time.time < knockbackUntil) body.linearVelocity = knockback;
            else if (IsDashing) body.linearVelocity = dashDirection * (Stats.moveSpeed * DashSpeedScale);
            else body.linearVelocity = moveInput * (IsCursed ? Stats.moveSpeed * CursedSpeedScale : Stats.moveSpeed);
        }

        static Vector2 ReadMove(Keyboard keyboard)
        {
            var move = Vector2.zero;
            if (keyboard.aKey.isPressed) move.x -= 1f;
            if (keyboard.dKey.isPressed) move.x += 1f;
            if (keyboard.sKey.isPressed) move.y -= 1f;
            if (keyboard.wKey.isPressed) move.y += 1f;
            return move.normalized;
        }

        void UpdateAim(Vector2 screenPosition)
        {
            Vector2 target = aimCamera.ScreenToWorldPoint(screenPosition);
            Vector2 offset = target - Position;
            if (offset.sqrMagnitude > 0.01f) aimDirection = offset.normalized;
            aimMarker.position = Position + aimDirection * AimMarkerDistance;
            sprite.flipX = aimDirection.x < 0f;
        }

        void Dash()
        {
            if (Time.time < dashReadyAt) return;

            dashDirection = moveInput != Vector2.zero ? moveInput : lastMove;
            dashUntil = Time.time + DashSeconds;
            dashReadyAt = Time.time + Stats.dashCooldown;
            SetPassThroughEnemies(true);
        }

        void SetPassThroughEnemies(bool ignore)
        {
            passingThroughEnemies = ignore;
            foreach (var enemy in game.Enemies)
                Physics2D.IgnoreCollision(bodyCollider, enemy.Collider, ignore);
        }

        void ThrowDie()
        {
            if (Time.time < throwReadyAt || dieInFlight != null) return;

            throwReadyAt = Time.time + Stats.throwInterval;
            throwPoseUntil = Time.time + ThrowPoseSeconds;
            dieInFlight = DieProjectile.Spawn(this, Position + aimDirection * AimMarkerDistance, aimDirection,
                Meter.RollFace(), Stats.dieRange);
        }

        /// <summary>Called by a die when it hits an enemy: its face plus bonuses is the damage.</summary>
        public void OnDieLanded(EnemyController enemy, Vector2 direction, int face)
        {
            enemy.TakeDamage(face + Stats.dieDamageBonus, direction);
            game.Feel.PopupSprite((Vector2)enemy.transform.position + Vector2.up * 1.3f, Art.Get("ui/die_" + face));
            game.Feel.HitStop(0.03f);
            game.Feel.Shake(0.12f);

            Vector2 headline = Position + Vector2.up * 1.7f;
            switch (Meter.Add(face))
            {
                case RollOutcome.Lucky:
                    game.Feel.Popup(headline, "LUCKY! Right click!", ArenaGame.Gold);
                    break;
                case RollOutcome.Cursed:
                    cursedUntil = Time.time + Stats.curseSeconds;
                    game.Feel.Popup(headline, "CURSED!", ArenaGame.Curse);
                    break;
                case RollOutcome.Bust:
                    stunUntil = Time.time + BustStunSeconds;
                    game.Feel.Shake(0.5f);
                    game.Feel.Popup(headline, "BUST!", ArenaGame.Curse);
                    break;
            }
        }

        void Detonate()
        {
            if (!Meter.CanDetonate) return;

            throwPoseUntil = Time.time + ThrowPoseSeconds;
            BlastProjectile.Spawn(game, this, Position + aimDirection * AimMarkerDistance, aimDirection,
                Meter.Detonate(), Stats.blastDamageBonus, Stats.blastRadius);
        }

        public void OnLuckyBlast()
        {
            Heal(Stats.healOnLuckyBlast);
        }

        public void TakeHit(Vector2 source)
        {
            if (IsInvulnerable || game.Ended) return;

            Hp--;
            invulnerableUntil = Time.time + HurtInvulnerableSeconds;
            knockback = (Position - source).normalized * HurtKnockbackSpeed;
            knockbackUntil = Time.time + HurtKnockbackSeconds;
            game.Feel.HitStop(0.07f);
            game.Feel.Shake(0.5f);
            game.Feel.Popup(Position + Vector2.up * 1.7f, "-1", ArenaGame.Curse);
            if (Hp <= 0) game.OnPlayerDied();
        }

        void ShowState()
        {
            ShowTotal();

            if (IsDashing) sprite.sprite = dashFrame;
            else if (Time.time < throwPoseUntil) sprite.sprite = throwFrame;
            else if (moveInput != Vector2.zero) sprite.sprite = walkFrames[(int)(Time.time / WalkFrameSeconds) % walkFrames.Length];
            else sprite.sprite = idleFrames[(int)(Time.time / IdleFrameSeconds) % idleFrames.Length];

            Color color = IsCursed ? CursedTint : Color.white;
            bool blinkedOut = Time.time < invulnerableUntil && Mathf.Sin(Time.time * BlinkSpeed) > 0f;
            color.a = blinkedOut ? 0.3f : IsDashing ? 0.6f : 1f;
            sprite.color = color;
        }

        void ShowTotal()
        {
            int total = Meter.Total;
            Fortune fortune = Meter.Rules.Judge(total);
            totalText.text = total > 0 ? total.ToString() : "";
            totalText.color = ArenaGame.FortuneColor(fortune, Color.white);

            float pulse = fortune == Fortune.Lucky ? 1f + 0.25f * Mathf.Sin(Time.unscaledTime * LuckyPulseSpeed) : 1f;
            totalText.transform.localScale = Vector3.one * (0.7f * pulse);
        }
    }
}
