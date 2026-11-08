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
        const int MaxFace = 6;

        /// <summary>How many dice the player holds, face up, to choose from.</summary>
        public const int HandSize = 3;

        readonly Random rng;
        readonly int[] hand = new int[HandSize];
        int[] faces = { 1, 2, 3, 4, 5, 6 };

        public LevelRules Rules { get; set; }
        public int Total { get; private set; }
        public int BustLimitBonus { get; set; }
        public int LuckyMultiplierBonus { get; set; }
        /// <summary>The faces a die can show. Changing them deals a fresh hand, so no old face lingers.</summary>
        public int[] Faces
        {
            get => faces;
            set
            {
                faces = value;
                DealHand();
            }
        }

        /// <summary>Which die in the hand the next throw uses.</summary>
        public int Selected { get; private set; }
        public int SelectedFace => hand[Selected];
        public int HandFace(int slot) => hand[slot];
        public float NudgeChance { get; set; }
        public bool BustKeepsHalf { get; set; }

        /// <summary>The chance that a bust stops exactly on the limit instead.</summary>
        public float PerfectChance { get; set; }

        /// <summary>What the last bust took away.</summary>
        public int LastLost { get; private set; }

        public int BustLimit => Rules.bustLimit + BustLimitBonus;
        public int LuckyMultiplier => Rules.luckyMultiplier + LuckyMultiplierBonus;
        public bool CanDetonate => Total > 0;

        public LuckMeter(LevelRules rules, Random rng)
        {
            Rules = rules;
            this.rng = rng;
            DealHand();
        }

        /// <summary>A random face, for dice that do not come from the hand.</summary>
        public int RollFace() => faces[rng.Next(faces.Length)];

        /// <summary>Throws the chosen die. A fresh one takes its place, so the hand always holds three.</summary>
        public int TakeDie()
        {
            int face = hand[Selected];
            hand[Selected] = RollFace();
            return face;
        }

        public void Select(int slot)
        {
            Selected = Math.Max(0, Math.Min(HandSize - 1, slot));
        }

        public void SelectNext(int step)
        {
            Selected = ((Selected + step) % HandSize + HandSize) % HandSize;
        }

        void DealHand()
        {
            for (int i = 0; i < HandSize; i++) hand[i] = RollFace();
        }

        /// <summary>Sometimes turns a landed die into the face that reaches a lucky number.</summary>
        public int Nudge(int face)
        {
            if (rng.NextDouble() >= NudgeChance) return face;

            foreach (int lucky in Rules.luckyNumbers)
            {
                int needed = lucky - Total;
                if (needed >= 1 && needed <= MaxFace) return needed;
            }
            return face;
        }

        /// <summary>Adds a landed die to the total. A bust wipes the total.</summary>
        public RollOutcome Add(int face)
        {
            Total += face;

            if (Total > BustLimit && rng.NextDouble() < PerfectChance) Total = BustLimit;

            if (Total > BustLimit)
            {
                int kept = BustKeepsHalf ? Total / 2 : 0;
                LastLost = Total - kept;
                Total = kept;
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
        /// <param name="alwaysLucky">Counts as lucky whatever the total is.</param>
        public Detonation Detonate(bool alwaysLucky)
        {
            if (!CanDetonate) throw new InvalidOperationException("Nothing to detonate.");

            bool lucky = alwaysLucky || Rules.Judge(Total) == Fortune.Lucky;
            int damage = lucky ? Total * LuckyMultiplier : Total;
            if (!lucky && Rules.evenBlastsAreWeak && Total % 2 == 0) damage = (damage + 1) / 2;
            Total = 0;
            return new Detonation(damage, lucky);
        }

        public void SetTotal(int total)
        {
            Total = total;
        }

        public void Clear()
        {
            Total = 0;
        }
    }
}
