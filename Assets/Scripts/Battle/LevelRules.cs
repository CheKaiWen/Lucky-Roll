using System;

namespace LuckyNumber
{
    public enum Fortune { Normal, Lucky, Cursed }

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

        public static readonly LevelRules[] Journey = { Lantern(), Neon(), Temple() };

        static LevelRules Lantern() => new LevelRules
        {
            id = "china",
            regionName = "LANTERN NIGHT MARKET",
            bossName = "THE NIAN",
            bossHp = 60,
            luckyNumbers = new[] { 8 },
            cursedNumbers = new[] { 4 },
            combatMusic = GameSound.MusicChina,
            footstepCue = GameSound.FootstepStone,
        };

        static LevelRules Neon() => new LevelRules
        {
            id = "vegas",
            regionName = "NEON CASINO",
            bossName = "THE ONE-ARMED KING",
            bossHp = 80,
            luckyNumbers = new[] { 7 },
            cursedNumbers = new[] { 13 },
            bustLimit = 21,
            combatMusic = GameSound.MusicVegas,
            footstepCue = GameSound.FootstepWood,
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
        };

        public Fortune Judge(int total)
        {
            if (Array.IndexOf(cursedNumbers, total) >= 0) return Fortune.Cursed;
            if (Array.IndexOf(luckyNumbers, total) >= 0) return Fortune.Lucky;
            return Fortune.Normal;
        }
    }
}
