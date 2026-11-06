using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Boss attack patterns, sharing one set of timers: the Nian charges, the slot machine
    /// fans shots and calls cards, and the bell rings out in circles.
    /// </summary>
    public class BossBrain
    {
        const float WindUpSeconds = 0.7f;
        const float ChargeSeconds = 1f;
        const float ChargeSpeed = 9f;
        const float ProwlSpeed = 1.8f;
        const float SwaySpeed = 2f;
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
        bool nextAttackIsAlternate;
        Vector2 chargeDirection;

        public bool IsWindingUp => Time.time < windUpUntil;
        public Vector2 Velocity { get; private set; }

        public BossBrain(ArenaGame game, EnemyController self, LevelRules region)
        {
            this.game = game;
            this.self = self;
            this.region = region;
            nextAttackAt = Time.time + AttackIntervalSeconds;
            nextSummonAt = Time.time + SummonIntervalSeconds;
        }

        public void Tick()
        {
            switch (region.id)
            {
                case "china": TickNian(); break;
                case "vegas": TickSlotMachine(); break;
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
