using LuckyRoll.ArtAssets;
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
        const float CursedSpeedScale = 0.8f;
        const float BustStunSeconds = 1f;
        const float ThrowPoseSeconds = 0.3f;
        const float HurtPoseSeconds = 0.35f;
        const int LowHp = 1;
        const float RegenDelaySeconds = 5f;
        const float RegenIntervalSeconds = 5f;
        const float AimMarkerDistance = 1.1f;
        const float BlinkSpeed = 20f;
        const float LuckyPulseSpeed = 12f;
        const float TotalTextScale = 1.5f;
        const float TotalTextHeight = 1.35f;

        static readonly Color CursedTint = new Color(0.75f, 0.5f, 1f);
        static readonly Vector2 ColliderSize = new Vector2(0.6f, 0.6f);
        static readonly Vector2 ColliderOffset = new Vector2(0f, -0.4f);

        // The clips run long for the action, so they are cut short rather than slowing play:
        // a throw starts part-way in, just before the arm comes over.
        const string IdleMotion = "idle";
        const string WalkMotion = "walk";
        const string ThrowMotion = "throw";
        const string HurtMotion = "hurt";
        const string DashMotion = "dash";
        const string DeathMotion = "death";
        const string SpeedParameter = "Speed";
        const float ThrowClipStart = 0.25f;
        const float VisualFeetY = -0.7f;

        ArenaGame game;
        Camera aimCamera;
        Rigidbody2D body;
        Collider2D bodyCollider;
        SpriteRenderer sprite;
        Animator animator;
        HeroAnimationSound heroSound;
        Transform aimMarker;
        TextMesh totalText;
        DieProjectile dieInFlight;

        string currentMotion;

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
        float hurtPoseUntil;
        float stunUntil;
        float cursedUntil;
        float invulnerableUntil;
        float nextRegenAt;
        bool passingThroughEnemies;

        public PlayerStats Stats { get; } = new PlayerStats();
        public LuckMeter Meter { get; private set; }
        public int MaxHp { get; private set; } = StartingHp;
        public int Hp { get; private set; } = StartingHp;
        public int LuckyBlasts { get; private set; }
        public int Busts { get; private set; }
        public Vector2 Position => transform.position;
        public bool IsDashing => Time.time < dashUntil;
        public bool IsStunned => Time.time < stunUntil;
        public bool IsCursed => Time.time < cursedUntil;
        bool IsInvulnerable => IsDashing || Time.time < invulnerableUntil;

        public static PlayerController Spawn(ArenaGame game, LuckMeter meter, Camera aimCamera, GameObject visualPrefab)
        {
            var playerObject = new GameObject("Player");

            var player = playerObject.AddComponent<PlayerController>();
            player.game = game;
            player.Meter = meter;
            player.aimCamera = aimCamera;
            player.AddVisual(visualPrefab);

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

            player.totalText = Greybox.AddWorldText(playerObject.transform, Vector3.up * TotalTextHeight, TotalTextScale, 50);
            return player;
        }

        /// <summary>
        /// The art sits on a child, with its feet on the collider, so the root stays physics only.
        /// This class chooses the motion, and the prefab's own audio is replaced by GameSound.
        /// </summary>
        void AddVisual(GameObject visualPrefab)
        {
            GameObject visual = Instantiate(visualPrefab, transform);
            visual.name = "Visual";
            visual.transform.localPosition = new Vector3(0f, VisualFeetY, 0f);

            Destroy(visual.GetComponent<HeroAnimationAudioEvents>());
            Destroy(visual.GetComponent<LuckyAudioPlayer>());

            sprite = visual.GetComponent<SpriteRenderer>();
            animator = visual.GetComponent<Animator>();
            heroSound = visual.AddComponent<HeroAnimationSound>();
        }

        /// <summary>Only the red traveller is drawn so far, so a region changes the footsteps.</summary>
        public void SetRegion(LevelRules region)
        {
            heroSound.FootstepCue = region.footstepCue;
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

        /// <summary>Sets health from a saved game.</summary>
        public void Restore(int hp, int maxHp)
        {
            MaxHp = maxHp;
            Hp = hp;
            nextRegenAt = Time.time + RegenDelaySeconds;
        }

        public void RaiseMaxHp(int amount, int heal)
        {
            MaxHp += amount;
            Heal(heal);
        }

        void Update()
        {
            ShowState();

            if (game.PlayerHasControl) Regenerate();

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

        /// <summary>Health slowly returns while the player is not being hit.</summary>
        void Regenerate()
        {
            if (Hp >= MaxHp || Time.time < nextRegenAt) return;

            nextRegenAt = Time.time + RegenIntervalSeconds;
            Hp++;
            game.Feel.Popup(Position + Vector2.up * 1.7f, "+1", ArenaGame.Mend);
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
            GameSound.Play(GameSound.Dash);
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
            StartThrowPose();
            dieInFlight = DieProjectile.Spawn(this, Position + aimDirection * AimMarkerDistance, aimDirection,
                Meter.RollFace(), Stats.dieRange);
        }

        /// <summary>Restarts the clip directly, because throws come faster than it plays.</summary>
        void StartThrowPose()
        {
            GameSound.Play(GameSound.ThrowDice);
            throwPoseUntil = Time.time + ThrowPoseSeconds;
            currentMotion = ThrowMotion;
            animator.Play(ThrowMotion, 0, ThrowClipStart);
        }

        /// <summary>Called by a die when it hits an enemy: its face plus bonuses is the damage.</summary>
        public void OnDieLanded(EnemyController enemy, Vector2 direction, int face)
        {
            GameSound.Play(GameSound.DiceHit);
            enemy.TakeDamage(face + Stats.dieDamageBonus, direction);
            game.Feel.PopupSprite((Vector2)enemy.transform.position + Vector2.up * 1.3f, Art.Get("ui/die_" + face));
            game.Feel.HitStop(0.03f);
            game.Feel.Shake(0.12f);

            Vector2 headline = Position + Vector2.up * 1.7f;
            switch (Meter.Add(face))
            {
                case RollOutcome.Lucky:
                    GameSound.Play(GameSound.LuckyReady);
                    game.Feel.Popup(headline, "LUCKY! Right click!", ArenaGame.Gold);
                    break;
                case RollOutcome.Cursed:
                    GameSound.Play(GameSound.Curse);
                    cursedUntil = Time.time + Stats.curseSeconds;
                    game.Feel.Popup(headline, "CURSED!", ArenaGame.Curse);
                    break;
                case RollOutcome.Bust:
                    GameSound.Play(GameSound.Bust);
                    Busts++;
                    stunUntil = Time.time + BustStunSeconds;
                    game.Feel.Shake(0.3f);
                    game.Feel.Popup(headline, "BUST! Total lost", ArenaGame.Calm);
                    break;
            }
        }

        void Detonate()
        {
            if (!Meter.CanDetonate)
            {
                GameSound.Play(GameSound.UiDeny);
                return;
            }

            StartThrowPose();
            BlastProjectile.Spawn(game, this, Position + aimDirection * AimMarkerDistance, aimDirection,
                Meter.Detonate(), Stats.blastDamageBonus, Stats.blastRadius);
        }

        public void OnLuckyBlast()
        {
            LuckyBlasts++;
            if (Stats.healOnLuckyBlast > 0) GameSound.Play(GameSound.LootCoin);
            Heal(Stats.healOnLuckyBlast);
        }

        /// <param name="cause">Shown with the damage, so it is always clear what did it.</param>
        public void TakeHit(Vector2 source, string cause)
        {
            if (IsInvulnerable || game.Ended) return;

            Hp--;
            invulnerableUntil = Time.time + HurtInvulnerableSeconds;
            hurtPoseUntil = Time.time + HurtPoseSeconds;
            nextRegenAt = Time.time + RegenDelaySeconds;
            knockback = (Position - source).normalized * HurtKnockbackSpeed;
            knockbackUntil = Time.time + HurtKnockbackSeconds;
            game.Feel.HitStop(0.07f);
            game.Feel.Shake(0.5f);
            game.Feel.Popup(Position + Vector2.up * 1.7f, "-1 " + cause, ArenaGame.Hurt);

            if (Hp <= 0)
            {
                game.OnPlayerDied();
                return;
            }

            GameSound.Play(GameSound.PlayerHurt);
            if (Hp <= LowHp) GameSound.PlayHurtAccent();
        }

        void ShowState()
        {
            ShowTotal();
            ShowMotion();

            Color color = IsCursed ? CursedTint : Color.white;
            bool blinkedOut = Hp > 0 && Time.time < invulnerableUntil && Mathf.Sin(Time.time * BlinkSpeed) > 0f;
            color.a = blinkedOut ? 0.3f : IsDashing ? 0.6f : 1f;
            sprite.color = color;
        }

        void ShowMotion()
        {
            animator.SetFloat(SpeedParameter, moveInput.magnitude);

            string motion = ChooseMotion();
            if (motion == currentMotion) return;

            currentMotion = motion;
            animator.Play(motion, 0, 0f);
        }

        string ChooseMotion()
        {
            if (Hp <= 0) return DeathMotion;
            if (IsDashing) return DashMotion;
            if (Time.time < throwPoseUntil) return ThrowMotion;
            if (Time.time < hurtPoseUntil) return HurtMotion;
            return moveInput != Vector2.zero ? WalkMotion : IdleMotion;
        }

        void ShowTotal()
        {
            int total = Meter.Total;
            Fortune fortune = Meter.Rules.Judge(total);
            totalText.text = total > 0 ? total.ToString() : "";
            totalText.color = ArenaGame.FortuneColor(fortune, Color.white);

            float pulse = fortune == Fortune.Lucky ? 1f + 0.25f * Mathf.Sin(Time.unscaledTime * LuckyPulseSpeed) : 1f;
            totalText.transform.localScale = Vector3.one * (TotalTextScale * pulse);
        }
    }
}
