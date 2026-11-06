using System;

namespace LuckyNumber
{
    public enum RollOutcome { Normal, Lucky, Cursed, Bust }

    public readonly struct Detonation
    {
        public readonly int Damage;
        public readonly bool IsLucky;

        public Detonation(int damage, bool isLucky)
        {
            Damage = damage;
            IsLucky = isLucky;
        }
    }

    /// <summary>
    /// The running total the player builds by landing dice, and detonates when they choose.
    /// A special number only counts if the total lands exactly on it. No Unity dependency.
    /// </summary>
    public class LuckMeter
    {
        const int DieSides = 6;

        readonly Random rng;

        public LevelRules Rules { get; set; }
        public int Total { get; private set; }
        public int BustLimitBonus { get; set; }
        public int LuckyMultiplierBonus { get; set; }
        public int BustLimit => Rules.bustLimit + BustLimitBonus;
        public int LuckyMultiplier => Rules.luckyMultiplier + LuckyMultiplierBonus;
        public bool CanDetonate => Total > 0;

        public LuckMeter(LevelRules rules, Random rng)
        {
            Rules = rules;
            this.rng = rng;
        }

        /// <summary>The face of a die being thrown. It only counts if the die lands.</summary>
        public int RollFace() => rng.Next(1, DieSides + 1);

        /// <summary>Adds a landed die to the total. A bust wipes the total.</summary>
        public RollOutcome Add(int face)
        {
            Total += face;

            if (Total > BustLimit)
            {
                Total = 0;
                return RollOutcome.Bust;
            }

            switch (Rules.Judge(Total))
            {
                case Fortune.Lucky: return RollOutcome.Lucky;
                case Fortune.Cursed: return RollOutcome.Cursed;
                default: return RollOutcome.Normal;
            }
        }

        /// <summary>Spends the total as damage, multiplied if it sits on a lucky number.</summary>
        public Detonation Detonate()
        {
            if (!CanDetonate) throw new InvalidOperationException("Nothing to detonate.");

            bool lucky = Rules.Judge(Total) == Fortune.Lucky;
            int damage = lucky ? Total * LuckyMultiplier : Total;
            Total = 0;
            return new Detonation(damage, lucky);
        }

        public void Clear()
        {
            Total = 0;
        }
    }
}
