using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Boss attack patterns, sharing one set of timers: the Nian charges, the slot machine fans
    /// shots and calls cards, the bell rings out in circles, the Vetala flits between perches, the
    /// Ifrit pours out a spiral of fire, and Koschei walks you down.
    /// </summary>
    public class BossBrain
    {
        const float WindUpSeconds = 0.7f;
        const float ChargeSeconds = 1f;
        const float ChargeSpeed = 9f;
        const float ProwlSpeed = 1.8f;
        const float SwaySpeed = 2f;
        const float GiantSpeed = 1.6f;
        const float PerchSpeed = 7f;
        const float PerchArrived = 0.4f;
        const float KoscheiSpeed = 1.3f;
        const float IfritOrbitRate = 0.5f;
        const float IfritOrbitWidth = 9f;
        const float IfritOrbitHeight = 4f;
        const float IfritCatchUp = 1.5f;
        const float StreamSeconds = 3f;
        const float StreamShotSeconds = 0.11f;
        const float StreamTurnDegrees = 31f;
        const float SwayRate = 0.4f;
        const float AttackIntervalSeconds = 3f;
        const float SummonIntervalSeconds = 8f;
        const int RingBullets = 12;
        const int FanBullets = 5;
        const float FanSpreadDegrees = 60f;
        const int SummonCount = 2;
        const int MaxEnemiesForSummon = 4;

        readonly ArenaGame game;
        readonly EnemyController self;
        readonly LevelRules region;

        float nextAttackAt;
        float nextSummonAt;
        float windUpUntil;
        float chargeUntil;
        float ringAngle;
        float streamUntil;
        float nextStreamShotAt;
        float streamAngle;
        bool nextAttackIsAlternate;
        Vector2 chargeDirection;
        Vector2 perch;

        public bool IsWindingUp => Time.time < windUpUntil;
        public Vector2 Velocity { get; private set; }

        public BossBrain(ArenaGame game, EnemyController self, LevelRules region)
        {
            this.game = game;
            this.self = self;
            this.region = region;
            nextAttackAt = Time.time + AttackIntervalSeconds;
            nextSummonAt = Time.time + SummonIntervalSeconds;
            perch = self.transform.position;
        }

        public void Tick()
        {
            if (self.IsStunned)
            {
                Velocity = Vector2.zero;
                return;
            }

            switch (region.id)
            {
                case "china": TickNian(); break;
                case "vegas": TickSlotMachine(); break;
                case "malaysia": TickGiant(); break;
                case "india": TickVetala(); break;
                case "arabia": TickIfrit(); break;
                case "russia": TickKoschei(); break;
                default: TickBell(); break;
            }
        }

        void TickNian()
        {
            Vector2 toPlayer = game.Player.Position - (Vector2)self.transform.position;

            if (Time.time < chargeUntil)
            {
                Velocity = chargeDirection * ChargeSpeed;
            }
            else if (IsWindingUp)
            {
                Velocity = Vector2.zero;
                chargeDirection = toPlayer.normalized;
            }
            else if (windUpUntil > 0f)
            {
                windUpUntil = 0f;
                chargeUntil = Time.time + ChargeSeconds;
            }
            else
            {
                Velocity = toPlayer.normalized * ProwlSpeed;
                if (Time.time >= nextAttackAt)
                {
                    nextAttackAt = Time.time + AttackIntervalSeconds + WindUpSeconds + ChargeSeconds;
                    windUpUntil = Time.time + WindUpSeconds;
                    FireRing();
                }
            }
        }

        void TickSlotMachine()
        {
            Velocity = new Vector2(Mathf.Sin(Time.time * SwayRate) * SwaySpeed, 0f);

            if (Time.time >= nextAttackAt)
            {
                nextAttackAt = Time.time + AttackIntervalSeconds * 0.75f;
                if (nextAttackIsAlternate) FireRing();
                else FireFan();
                nextAttackIsAlternate = !nextAttackIsAlternate;
            }
            TrySummon();
        }

        /// <summary>The giant walks you down, flinging stones and stamping marked ground.</summary>
        void TickGiant()
        {
            Vector2 toPlayer = game.Player.Position - (Vector2)self.transform.position;
            Velocity = toPlayer.normalized * GiantSpeed;

            if (Time.time >= nextAttackAt)
            {
                nextAttackAt = Time.time + AttackIntervalSeconds * 0.75f;
                if (nextAttackIsAlternate) game.DropSeals();
                else FireFan();
                nextAttackIsAlternate = !nextAttackIsAlternate;
            }
            TrySummon();
        }

        /// <summary>The Vetala never stays put: it swoops to a new perch and fires from there.</summary>
        void TickVetala()
        {
            Vector2 toPerch = perch - (Vector2)self.transform.position;
            Velocity = toPerch.magnitude > PerchArrived ? toPerch.normalized * PerchSpeed : Vector2.zero;

            if (Time.time < nextAttackAt) return;

            nextAttackAt = Time.time + AttackIntervalSeconds;
            perch = game.PickOpenPoint();
            if (nextAttackIsAlternate) FireRing();
            else FireFan();
            nextAttackIsAlternate = !nextAttackIsAlternate;
        }

        /// <summary>The Ifrit circles the room, pouring out a spiral, then burns the ground.</summary>
        void TickIfrit()
        {
            float angle = Time.time * IfritOrbitRate;
            var target = new Vector2(Mathf.Cos(angle) * IfritOrbitWidth, Mathf.Sin(angle) * IfritOrbitHeight);
            Velocity = (target - (Vector2)self.transform.position) * IfritCatchUp;

            if (Time.time < streamUntil)
            {
                if (Time.time < nextStreamShotAt) return;

                nextStreamShotAt = Time.time + StreamShotSeconds;
                streamAngle += StreamTurnDegrees;
                Fire(streamAngle);
                Fire(streamAngle + 180f);
                return;
            }

            if (Time.time < nextAttackAt) return;

            nextAttackAt = Time.time + StreamSeconds + AttackIntervalSeconds;
            streamUntil = Time.time + StreamSeconds;
            game.DropSeals();
            TrySummon();
        }

        /// <summary>Koschei is in no hurry. Nothing can hurt him until his death is found.</summary>
        void TickKoschei()
        {
            Vector2 toPlayer = game.Player.Position - (Vector2)self.transform.position;
            Velocity = toPlayer.normalized * KoscheiSpeed;

            if (Time.time >= nextAttackAt)
            {
                nextAttackAt = Time.time + AttackIntervalSeconds;
                if (nextAttackIsAlternate) game.DropSeals();
                else FireRing();
                nextAttackIsAlternate = !nextAttackIsAlternate;
            }
            TrySummon();
        }

        void TickBell()
        {
            Velocity = Vector2.zero;

            if (Time.time >= nextAttackAt)
            {
                nextAttackAt = Time.time + AttackIntervalSeconds;
                GameSound.Play(GameSound.Bell);
                if (nextAttackIsAlternate) game.DropSeals();
                else FireRing();
                nextAttackIsAlternate = !nextAttackIsAlternate;
            }
            TrySummon();
        }

        void TrySummon()
        {
            if (Time.time < nextSummonAt) return;

            nextSummonAt = Time.time + SummonIntervalSeconds;
            if (game.Enemies.Count >= MaxEnemiesForSummon) return;
            for (int i = 0; i < SummonCount; i++) game.SummonChaser();
        }

        void FireRing()
        {
            ringAngle += 180f / RingBullets;
            for (int i = 0; i < RingBullets; i++)
                Fire(ringAngle + 360f * i / RingBullets);
        }

        void FireFan()
        {
            Vector2 toPlayer = game.Player.Position - (Vector2)self.transform.position;
            float center = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
            for (int i = 0; i < FanBullets; i++)
                Fire(center - FanSpreadDegrees / 2f + FanSpreadDegrees * i / (FanBullets - 1));
        }

        void Fire(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            EnemyBullet.Spawn(self.transform.position, new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)));
        }
    }
}
