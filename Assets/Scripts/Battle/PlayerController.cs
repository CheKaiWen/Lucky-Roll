using System.Collections.Generic;
using LuckyRoll.ArtAssets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LuckyNumber
{
    /// <summary>WASD to move, left click to throw a die, right click to detonate, Shift to dash.</summary>
    public class PlayerController : MonoBehaviour
    {
        const int StartingHp = 6;
        const float WheelStepSeconds = 0.12f;
        const float AutoAimReach = 1.3f;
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
        const int ReviveHp = 2;
        const float ReviveInvulnerableSeconds = 2f;
        const float SlowOnLuckySeconds = 2f;
        const float RicochetReach = 5f;
        const float BustNovaReach = 3f;
        const float DashHitReach = 1f;
        const int BrinkReach = 3;
        const int MaxMomentum = 8;
        const int LoopKills = 2;
        const float BrinkBonus = 0.5f;
        const float AimMarkerDistance = 1.1f;
        const float BlinkSpeed = 20f;
        const float LuckyPulseSpeed = 12f;
        const float TotalTextScale = 1.5f;
        const float TotalTextHeight = 1.35f;
        const float FeetOffset = 0.5f;
        const float TeleportGuardSeconds = 0.25f;
        const float ChargePerHit = 4f;
        const float ChargePerKill = 2f;
        const float ChargePerLuckyBlast = 20f;
        const int FifthBlast = 5;
        const int SixthHit = 6;
        const float EchoShare = 0.5f;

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
        List<TextMesh> totalOutline;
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
        float nextWheelStepAt;
        float movedAt;
        bool passingThroughEnemies;
        int freeLuckyBlastsLeft;
        int doubleDiceLeft;
        int bustGuardsLeft;
        int shieldsLeft;
        int momentumStacks;
        int lastBlastTotal;
        int storedBlastDamage;
        int blastsFired;
        int hitsScored;
        readonly HashSet<EnemyController> dashedThrough = new HashSet<EnemyController>();

        public PlayerStats Stats { get; } = new PlayerStats();
        public LuckMeter Meter { get; private set; }
        public AttackStyle Style { get; set; }

        /// <summary>The signature move is ready when this reaches AttackStyle.FullCharge.</summary>
        public float Charge { get; set; }

        /// <summary>How long the player has stood still, in seconds.</summary>
        public float StillFor => Time.time - movedAt;

        /// <summary>Where the player touches the ground.</summary>
        public Vector2 Feet => Position + Vector2.down * FeetOffset;

        public int MaxHp { get; private set; } = StartingHp;
        public int Hp { get; private set; } = StartingHp;
        public int LuckyBlasts { get; private set; }
        public int Busts { get; private set; }
        public int DiceDamage { get; private set; }
        public int BlastDamage { get; set; }
        public bool IsMoving => moveInput != Vector2.zero || IsDashing;
        public int FreeLuckyBlasts => freeLuckyBlastsLeft;
        public Vector2 Position => transform.position;
        public AttackEffects Effects => game.Effects;
        public ArenaGame Game => game;

        /// <summary>The way the player is facing.</summary>
        public Vector2 Aim => aimDirection;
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
            player.totalOutline = Greybox.AddWorldOutline(player.totalText);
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

        /// <summary>Puts the player at the start of a new room and refills the per-room upgrades.</summary>
        public void EnterRoom(Vector2 position)
        {
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector2.zero;

            freeLuckyBlastsLeft = Stats.luckyBlastsPerRoom;
            doubleDiceLeft = Stats.doubleDicePerRoom;
            bustGuardsLeft = Stats.bustGuardsPerRoom;
            shieldsLeft = Stats.shieldsPerRoom;
            Heal(Stats.roomHeal);
        }

        /// <summary>The total and curse end with the room; HP and upgrades stay.</summary>
        public void ClearRoomState()
        {
            Meter.SetTotal(Stats.keepHalfTotal ? Meter.Total / 2 : 0);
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
            MaxHp = Mathf.Max(1, MaxHp + amount);
            Hp = Mathf.Min(Hp, MaxHp);
            Heal(heal);
        }

        void Update()
        {
            ShowState();

            if (game.PlayerHasControl) Regenerate();

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            TouchPad touch = game.Touch;
            bool touching = touch.Active;
            if (!game.PlayerHasControl || !touching && (keyboard == null || mouse == null))
            {
                moveInput = Vector2.zero;
                return;
            }

            // A phone browser also sends mouse clicks for each tap, so the mouse is ignored while touch is in use.
            if (touching) SetAim(NearestEnemyDirection());
            else
            {
                UpdateAim(mouse.position.ReadValue());
                ChooseDie(keyboard, mouse);
            }

            if (IsStunned)
            {
                moveInput = Vector2.zero;
                return;
            }

            moveInput = touching ? touch.Move : ReadMove(keyboard);
            if (moveInput != Vector2.zero)
            {
                lastMove = moveInput;
                movedAt = Time.time;
            }

            if (touching ? touch.TakeDash() : keyboard.leftShiftKey.wasPressedThisFrame) Dash();
            if (IsDashing)
            {
                ShoulderCharge();
                return;
            }

            if (touching)
            {
                FollowTouch(touch);
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame) ThrowDie();
            if (mouse.rightButton.wasPressedThisFrame) Detonate();
            if (keyboard.qKey.wasPressedThisFrame) UseSignature();
        }

        /// <summary>
        /// Acts on the on-screen buttons. A throw that comes while a die is still out waits a moment
        /// instead of being lost, since a thumb cannot see the cooldown the way a mouse hand feels it.
        /// </summary>
        void FollowTouch(TouchPad touch)
        {
            if (touch.PeekThrow(out TouchRequest throwRequest) && CanThrow)
            {
                touch.TakeThrow();
                AimFor(throwRequest);
                ThrowDie();
            }

            if (touch.TakeBlast(out TouchRequest blastRequest))
            {
                AimFor(blastRequest);
                Detonate();
            }

            if (touch.TakeSignature()) UseSignature();
        }

        bool CanThrow => Time.time >= throwReadyAt && dieInFlight == null;

        void AimFor(TouchRequest request)
        {
            if (request.Aim == TouchAim.Point) UpdateAim(request.Value);
            else if (request.Aim == TouchAim.Direction) SetAim(request.Value.normalized);
            else SetAim(NearestEnemyDirection());
        }

        /// <summary>Toward the nearest enemy in reach, or the way the player last aimed.</summary>
        Vector2 NearestEnemyDirection()
        {
            EnemyController nearest = null;
            float best = Stats.dieRange * AutoAimReach;
            foreach (EnemyController enemy in game.Enemies)
            {
                if (enemy == null) continue;
                float distance = Vector2.Distance(enemy.transform.position, Position);
                if (distance < best)
                {
                    best = distance;
                    nearest = enemy;
                }
            }

            if (nearest != null) return ((Vector2)nearest.transform.position - Position).normalized;
            return moveInput != Vector2.zero ? moveInput : aimDirection;
        }

        /// <summary>The wheel steps through the hand, and 1, 2 and 3 pick a die directly.</summary>
        void ChooseDie(Keyboard keyboard, Mouse mouse)
        {
            int before = Meter.Selected;
            if (keyboard.digit1Key.wasPressedThisFrame) Meter.Select(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) Meter.Select(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) Meter.Select(2);

            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f && Time.unscaledTime >= nextWheelStepAt)
            {
                Meter.SelectNext(wheel < 0f ? 1 : -1);
                nextWheelStepAt = Time.unscaledTime + WheelStepSeconds;
            }

            if (Meter.Selected != before) GameSound.Play(GameSound.UiHover);
        }

        void FixedUpdate()
        {
            if (passingThroughEnemies && !IsDashing) SetPassThroughEnemies(false);

            if (Time.time < knockbackUntil) body.linearVelocity = knockback;
            else if (IsDashing) body.linearVelocity = dashDirection * (Stats.moveSpeed * DashSpeedScale);
            else body.linearVelocity = moveInput * (IsCursed && !Stats.curseNoSlow ? Stats.moveSpeed * CursedSpeedScale : Stats.moveSpeed) * game.GroundSpeedAt(Position);
        }

        /// <summary>Health slowly returns while the player is not being hit.</summary>
        void Regenerate()
        {
            if (Hp >= MaxHp || Time.time < nextRegenAt) return;

            nextRegenAt = Time.time + Stats.regenSeconds;
            Hp++;
            game.Feel.Popup(Position + Vector2.up * 1.7f, "+1", ArenaGame.Mend);
        }

        /// <summary>Health paid for a choice rather than a hit, so nothing guards against it.</summary>
        public void LoseHealth(int amount)
        {
            Hp = Mathf.Max(1, Hp - amount);
        }

        public void GrantLuckyBlast()
        {
            freeLuckyBlastsLeft++;
        }

        /// <summary>Moves the total by a set amount, as if a die had landed.</summary>
        public void AddToTotal(int amount)
        {
            Score(amount);
        }

        public void SetLuckyTotal(int total)
        {
            Meter.SetTotal(total);
            GameSound.Play(GameSound.LuckyReady);
            game.Feel.Popup(Position + Vector2.up * 1.7f, Loc.T("pop.lucky"), ArenaGame.Gold);
        }

        public void TeleportTo(Vector2 point)
        {
            transform.position = point;
            body.position = point;
            GuardFor(TeleportGuardSeconds);
        }

        public void GuardFor(float seconds)
        {
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
        }

        void AddCharge(float amount)
        {
            Charge = Mathf.Min(AttackStyle.FullCharge, Charge + amount * Stats.chargeScale);
        }

        void UseSignature()
        {
            if (Charge < AttackStyle.FullCharge)
            {
                GameSound.Play(GameSound.UiDeny);
                return;
            }

            Charge = 0f;
            StartThrowPose();
            Style.UseSignature(aimDirection);
        }

        /// <summary>A thief was caught, so its loot comes back.</summary>
        public void RecoverTotal(int total)
        {
            Meter.SetTotal(Mathf.Min(Meter.BustLimit, Meter.Total + total));
            game.Feel.Popup(Position + Vector2.up * 1.7f, Loc.F("toyol.back", total), ArenaGame.Gold);
        }

        public void OnDieMissed(Vector2 point)
        {
            game.Mechanic.OnDieMissed(point);
            Style.OnDieMissed(point);
            if (Stats.missAddsOne) Score(1);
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
            SetAim(offset.sqrMagnitude > 0.01f ? offset.normalized : aimDirection);
        }

        void SetAim(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f) aimDirection = direction.normalized;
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
            dashedThrough.Clear();
        }

        void ShoulderCharge()
        {
            if (Stats.dashDamage == 0) return;

            foreach (var enemy in game.EnemiesWithin(Position, DashHitReach))
                if (dashedThrough.Add(enemy)) enemy.TakeDamage(Stats.dashDamage, dashDirection);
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
            dieInFlight = Style.Throw(Position + aimDirection * AimMarkerDistance, aimDirection);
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
        /// <param name="scores">False for a die that deals damage without adding to the total.</param>
        public void OnDieLanded(EnemyController enemy, Vector2 direction, int face, bool scores)
        {
            if (scores) face = Meter.Nudge(face);
            int damage = DieDamage(face);
            int score = game.Mechanic.ScoreFor(enemy, enemy.Trait != null ? enemy.Trait.ScoreFor(face) : face);
            Vector2 hitPoint = enemy.transform.position;

            GameSound.Play(GameSound.DiceHit);
            game.Effects.Hit(hitPoint);
            enemy.TakeDamage(damage, direction, face);
            DiceDamage += damage;
            game.Feel.PopupSprite(hitPoint + Vector2.up * 1.3f, Art.Get("ui/die_" + face));
            game.Feel.HitStop(0.03f);
            game.Feel.Shake(0.12f);

            if (!scores) return;

            if (Stats.ricochet) Ricochet(enemy, hitPoint, direction, damage);
            AddCharge(ChargePerHit);
            Style.OnDieLanded(enemy, hitPoint, direction, damage);
            Score(score);
            OnHitScored(face);
        }

        /// <summary>A die landed on a lantern or similar: it scores, with no enemy involved.</summary>
        public void OnPropHit(int face)
        {
            face = Meter.Nudge(face);
            GameSound.Play(GameSound.DiceHit);
            Score(face);
            OnHitScored(face);
        }

        void OnHitScored(int face)
        {
            game.Mechanic.OnDieScored(face);

            hitsScored++;
            if (Stats.sixthHitCoins > 0 && hitsScored % SixthHit == 0) game.AddCoins(Stats.sixthHitCoins);
        }

        void Score(int amount)
        {
            if (amount == 0) return;

            Vector2 headline = Position + Vector2.up * 1.7f;
            switch (Meter.Add(Mathf.Max(amount, -Meter.Total)))
            {
                case RollOutcome.Lucky:
                    GameSound.Play(GameSound.LuckyReady);
                    game.Feel.Popup(headline, Loc.T("pop.lucky"), ArenaGame.Gold);
                    if (Stats.slowOnLucky) game.SlowEnemies(SlowOnLuckySeconds);
                    break;
                case RollOutcome.Cursed:
                    SufferCurse(headline);
                    break;
                case RollOutcome.Bust:
                    SufferBust(headline);
                    break;
            }

            if (Stats.fullHouse && Meter.Total == Meter.BustLimit) GrantLuckyBlast();
        }

        int DieDamage(int face)
        {
            int damage = face + Stats.dieDamageBonus + (IsCursed ? Stats.cursedDieDamage : 0) + momentumStacks;
            if (Stats.momentum) momentumStacks = Mathf.Min(MaxMomentum, momentumStacks + 1);
            if (doubleDiceLeft <= 0) return damage;

            doubleDiceLeft--;
            return damage * 2;
        }

        void Ricochet(EnemyController from, Vector2 hitPoint, Vector2 direction, int damage)
        {
            EnemyController next = game.NearestEnemy(hitPoint, from);
            if (next != null && Vector2.Distance(next.transform.position, hitPoint) <= RicochetReach)
                next.TakeDamage(Mathf.CeilToInt(damage / 2f), direction);
        }

        public void SufferCurse(Vector2 headline)
        {
            if (Stats.curseWards > 0)
            {
                Stats.curseWards--;
                game.Feel.Popup(headline, Loc.T("pop.warded"), ArenaGame.Calm);
                return;
            }
            if (Random.value < Stats.curseResistChance)
            {
                game.Feel.Popup(headline, Loc.T("pop.shrugged"), ArenaGame.Calm);
                return;
            }

            GameSound.Play(GameSound.Curse);
            cursedUntil = Time.time + Stats.curseSeconds;
            storedBlastDamage += Stats.curseBattery;
            if (Stats.curseHeals) Heal(1);
            game.Feel.Popup(headline, Loc.T("pop.cursed"), ArenaGame.Curse);
        }

        void SufferBust(Vector2 headline)
        {
            GameSound.Play(GameSound.Bust);
            Busts++;
            game.Feel.Shake(0.3f);
            game.Feel.Popup(headline, Loc.T("pop.bust"), ArenaGame.Calm);

            if (Stats.bustNovaDamagePercent > 0)
            {
                int damage = Meter.LastLost * Stats.bustNovaDamagePercent / 100;
                game.ShowBlast(Position, false, BustNovaReach);
                foreach (var enemy in game.EnemiesWithin(Position, BustNovaReach))
                    enemy.TakeDamage(damage, ((Vector2)enemy.transform.position - Position).normalized);
            }

            if (bustGuardsLeft > 0) bustGuardsLeft--;
            else stunUntil = Time.time + BustStunSeconds * Stats.bustStunScale;

            if (Stats.bustCostsHealth) TakeHit(Position, "cause.pact");
        }

        void Detonate()
        {
            if (!Meter.CanDetonate)
            {
                GameSound.Play(GameSound.UiDeny);
                return;
            }

            StartThrowPose();

            int total = Meter.Total;
            blastsFired++;
            bool naturallyLucky = Meter.Rules.Judge(total) == Fortune.Lucky;
            bool fifthIsFree = Stats.everyFifthBlastLucky && blastsFired % FifthBlast == 0;
            bool freeLucky = !naturallyLucky && (fifthIsFree || freeLuckyBlastsLeft > 0);
            if (freeLucky && !fifthIsFree) freeLuckyBlastsLeft--;

            int bonus = Stats.blastDamageBonus + storedBlastDamage;
            storedBlastDamage = 0;
            lastBlastTotal = total;
            Detonation blast = Meter.Detonate(freeLucky);
            if (Stats.brinkBonus && total >= Meter.BustLimit - BrinkReach) bonus += Mathf.CeilToInt(blast.Damage * BrinkBonus);
            if (Stats.luckyRefund && blast.IsLucky) Meter.SetTotal(total / 2);
            if (Stats.blastLeavesOne) Meter.SetTotal(Mathf.Max(1, Meter.Total));

            game.Mechanic.OnDetonated(total);
            Style.Fire(Position + aimDirection * AimMarkerDistance, aimDirection, blast, bonus);
        }

        /// <summary>A blast has gone off: deals its damage, then pays out on what it did.</summary>
        public void LandBlast(IReadOnlyList<EnemyController> targets, Vector2 center, Detonation blast, int bonus, float radius)
        {
            if (blast.IsLucky) OnLuckyBlast();

            int damage = Mathf.CeilToInt((blast.Damage + bonus) * Stats.blastDamageScale);
            int kills = 0;
            foreach (var enemy in targets)
            {
                enemy.TakeDamage(damage, ((Vector2)enemy.transform.position - center).normalized);
                BlastDamage += damage;

                if (enemy.Hp > 0) continue;
                kills++;
                if (Stats.chainReaction) game.EchoBlast(enemy.transform.position, Mathf.CeilToInt(damage * EchoShare), radius);
            }

            if (Stats.blastEcho) game.EchoBlast(center, Mathf.CeilToInt(damage * EchoShare), radius);
            if (Stats.jackpotLoop && blast.IsLucky && kills >= LoopKills) Meter.SetTotal(lastBlastTotal);
            Style.OnBlastLanded(center, damage, radius);
        }

        public void OnEnemyKilled()
        {
            AddCharge(ChargePerKill);

            if (Hp >= MaxHp || Random.value >= Stats.killHealChance) return;

            Heal(1);
            GameSound.Play(GameSound.LootCoin);
            game.Feel.Popup(Position + Vector2.up * 1.7f, "+1", ArenaGame.Mend);
        }

        void OnLuckyBlast()
        {
            LuckyBlasts++;
            AddCharge(ChargePerLuckyBlast);
            game.AddCoins(Stats.luckyBlastCoins);
            game.OnLuckyBlast();
            if (Stats.healOnLuckyBlast > 0) GameSound.Play(GameSound.LootCoin);
            Heal(Stats.healOnLuckyBlast);
        }

        /// <param name="causeKey">Shown with the damage, so it is always clear what did it.</param>
        public void TakeHit(Vector2 source, string causeKey)
        {
            if (IsInvulnerable || game.Ended) return;

            if (shieldsLeft > 0)
            {
                shieldsLeft--;
                invulnerableUntil = Time.time + HurtInvulnerableSeconds;
                game.Feel.Popup(Position + Vector2.up * 1.7f, Loc.T("pop.blocked"), ArenaGame.Calm);
                return;
            }

            Hp--;
            momentumStacks = 0;
            invulnerableUntil = Time.time + HurtInvulnerableSeconds;
            hurtPoseUntil = Time.time + HurtPoseSeconds;
            nextRegenAt = Time.time + RegenDelaySeconds;
            knockback = (Position - source).normalized * HurtKnockbackSpeed;
            knockbackUntil = Time.time + HurtKnockbackSeconds;
            game.Feel.HitStop(0.07f);
            game.Feel.Shake(0.5f);
            game.Feel.Popup(Position + Vector2.up * 1.7f, Loc.F("pop.hurt", Loc.T(causeKey)), ArenaGame.Hurt);

            if (Hp <= 0 && Stats.revives > 0)
            {
                Stats.revives--;
                Hp = ReviveHp;
                invulnerableUntil = Time.time + ReviveInvulnerableSeconds;
                game.Feel.Popup(Position + Vector2.up * 1.7f, Loc.T("pop.second_life"), ArenaGame.Mend);
                GameSound.Play(GameSound.LootUpgrade);
                return;
            }

            if (Hp <= 0)
            {
                game.OnPlayerDied(causeKey);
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
            foreach (TextMesh outline in totalOutline) outline.text = totalText.text;
            totalText.color = ArenaGame.FortuneColor(fortune, Color.white);

            float pulse = fortune == Fortune.Lucky ? 1f + 0.25f * Mathf.Sin(Time.unscaledTime * LuckyPulseSpeed) : 1f;
            totalText.transform.localScale = Vector3.one * (TotalTextScale * pulse);
        }
    }
}
