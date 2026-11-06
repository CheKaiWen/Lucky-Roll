using System;

namespace LuckyNumber
{
    public enum Fortune { Normal, Lucky, Cursed }

    /// <summary>One group of enemies. The next comes when this one is cleared.</summary>
    public struct Wave
    {
        public int chasers;
        public int shooters;

        public Wave(int chasers, int shooters)
        {
            this.chasers = chasers;
            this.shooters = shooters;
        }
    }

    public class RoomPlan
    {
        public readonly int layout;
        public readonly Wave[] waves;

        public RoomPlan(int layout, params Wave[] waves)
        {
            this.layout = layout;
            this.waves = waves;
        }
    }

    /// <summary>What the numbers mean in one region. Each region also picks its art by id.</summary>
    [Serializable]
    public class LevelRules
    {
        public string id;
        public string regionName;
        public string bossName;
        public int bossHp;
        public int[] luckyNumbers;
        public int[] cursedNumbers;
        /// <summary>Detonating on a lucky number multiplies the damage by this.</summary>
        public int luckyMultiplier = 3;
        /// <summary>Going over this total busts.</summary>
        public int bustLimit = 14;
        public string combatMusic;
        public string footstepCue;
        public int chaserHp;
        public int shooterHp;
        /// <summary>The normal rooms, in order. Each region teaches, then combines, then tests.</summary>
        public RoomPlan[] rooms;

        public static readonly LevelRules[] Journey = { Lantern(), Neon(), Temple() };

        static LevelRules Lantern() => new LevelRules
        {
            id = "china",
            regionName = "LANTERN NIGHT MARKET",
            bossName = "THE NIAN",
            bossHp = 60,
            luckyNumbers = new[] { 8, 18 },
            cursedNumbers = new[] { 4, 14 },
            bustLimit = 20,
            combatMusic = GameSound.MusicChina,
            footstepCue = GameSound.FootstepStone,
            chaserHp = 8,
            shooterHp = 6,
            rooms = new[]
            {
                new RoomPlan(Room.OpenLayout, new Wave(3, 0), new Wave(3, 1)),
                new RoomPlan(Room.PillarsLayout, new Wave(3, 1), new Wave(4, 2)),
                new RoomPlan(Room.CenterLayout, new Wave(4, 1), new Wave(4, 2), new Wave(5, 2)),
            },
        };

        static LevelRules Neon() => new LevelRules
        {
            id = "vegas",
            regionName = "NEON CASINO",
            bossName = "THE ONE-ARMED KING",
            bossHp = 84,
            luckyNumbers = new[] { 7, 21 },
            cursedNumbers = new[] { 13 },
            bustLimit = 21,
            combatMusic = GameSound.MusicVegas,
            footstepCue = GameSound.FootstepWood,
            chaserHp = 10,
            shooterHp = 8,
            rooms = new[]
            {
                new RoomPlan(Room.SplitLayout, new Wave(4, 1), new Wave(4, 2)),
                new RoomPlan(Room.CenterLayout, new Wave(4, 2), new Wave(3, 3), new Wave(5, 2)),
                new RoomPlan(Room.PillarsLayout, new Wave(5, 2), new Wave(4, 3), new Wave(6, 3)),
            },
        };

        // The bell needs 108 points of damage, one for each worldly desire the final toll clears.
        static LevelRules Temple() => new LevelRules
        {
            id = "japan",
            regionName = "MOUNTAIN TEMPLE",
            bossName = "THE CURSED BELL",
            bossHp = 108,
            luckyNumbers = new[] { 7 },
            cursedNumbers = new[] { 4, 9 },
            combatMusic = GameSound.MusicJapan,
            footstepCue = GameSound.FootstepWood,
            chaserHp = 12,
            shooterHp = 10,
            rooms = new[]
            {
                new RoomPlan(Room.PillarsLayout, new Wave(4, 2), new Wave(5, 2)),
                new RoomPlan(Room.SplitLayout, new Wave(4, 3), new Wave(5, 3), new Wave(3, 4)),
                new RoomPlan(Room.CenterLayout, new Wave(5, 3), new Wave(6, 3), new Wave(6, 4)),
            },
        };

        public Fortune Judge(int total)
        {
            if (Array.IndexOf(cursedNumbers, total) >= 0) return Fortune.Cursed;
            if (Array.IndexOf(luckyNumbers, total) >= 0) return Fortune.Lucky;
            return Fortune.Normal;
        }
    }
}
