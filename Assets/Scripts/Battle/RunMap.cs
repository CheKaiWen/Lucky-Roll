using System;
using System.Collections.Generic;

namespace LuckyNumber
{
    public enum NodeKind { Battle, Elite, Shop, Shrine }

    /// <summary>The fixed shape of a level, and the random part of what each fight contains.</summary>
    public static class RunMap
    {
        public const int Floors = 10;
        public const int EndlessFloors = 4;

        /// <summary>How many floors harder each level of an endless run begins.</summary>
        public const int DepthPerEndlessStage = 3;

        const int ShrineFloor = 4;
        const int FirstEliteFloor = 3;
        const int SecondEliteFloor = 8;
        const int FirstWaveCount = 2;
        const int LaterWaveCount = 3;
        const int ThreeWaveDepth = 3;
        const int LayoutCount = 6;
        const int MaxWaveSize = 14;
        const int FirstSpecialDepth = 1;
        const int SecondSpecialDepth = 6;

        public static int FloorsIn(bool endless) => endless ? EndlessFloors : Floors;

        /// <summary>
        /// Every floor is a fight, apart from one shrine at the midpoint and a shop right before the
        /// boss. Neither can be picked to skip a fight, so the run's length is always the same.
        /// </summary>
        public static NodeKind NodeAt(int floor, bool endless)
        {
            int last = FloorsIn(endless) - 1;
            if (floor >= last) return NodeKind.Shop;
            if (endless) return floor == last - 1 ? NodeKind.Elite : NodeKind.Battle;
            if (floor == ShrineFloor) return NodeKind.Shrine;
            return floor == FirstEliteFloor || floor == SecondEliteFloor ? NodeKind.Elite : NodeKind.Battle;
        }

        public static int PickLayout(Random rng, int previous)
        {
            int layout = rng.Next(LayoutCount);
            return layout == previous ? (layout + 1) % LayoutCount : layout;
        }

        /// <summary>Enemy counts rise with the depth and the level's toughness, with a little variety.</summary>
        public static Wave[] MakeWaves(Random rng, LevelRules level, int depth)
        {
            int waveCount = depth < ThreeWaveDepth ? FirstWaveCount : LaterWaveCount;
            var waves = new Wave[waveCount];

            for (int i = 0; i < waveCount; i++)
            {
                int size = Math.Min(MaxWaveSize, 3 + level.toughness + depth / 2 + i + rng.Next(2));
                int shooters = (int)Math.Round(size * level.shooterShare);
                int specials = depth >= SecondSpecialDepth ? 2 : depth >= FirstSpecialDepth ? 1 : 0;
                waves[i] = new Wave(size - shooters, shooters, specials);
            }
            return waves;
        }
    }

    /// <summary>
    /// The order of levels in endless mode: every level once, shuffled, then shuffled again, with no
    /// level played twice in a row across the join.
    /// </summary>
    public class EndlessRun
    {
        readonly Random rng;
        readonly List<int> order = new List<int>();

        public int Position { get; private set; }
        public int Current => order[Position];
        public int[] Order => order.ToArray();

        public EndlessRun(Random rng)
        {
            this.rng = rng;
            Shuffle(-1);
        }

        public EndlessRun(Random rng, int[] savedOrder, int savedPosition)
        {
            this.rng = rng;
            order.AddRange(savedOrder);
            Position = savedPosition;
        }

        public int Next()
        {
            Position++;
            if (Position >= order.Count) Shuffle(order[order.Count - 1]);
            return Current;
        }

        void Shuffle(int notFirst)
        {
            order.Clear();
            for (int i = 0; i < LevelRules.Levels.Length; i++) order.Add(i);

            for (int i = order.Count - 1; i > 0; i--)
            {
                int other = rng.Next(i + 1);
                (order[i], order[other]) = (order[other], order[i]);
            }

            if (order[0] == notFirst) (order[0], order[1]) = (order[1], order[0]);
            Position = 0;
        }
    }
}
