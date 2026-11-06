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

    /// <summary>
    /// One standalone level: what the numbers mean there and how hard it is. Each level also picks
    /// its art and its rule by id. The numbers are fiction inspired by some traditions.
    /// </summary>
    [Serializable]
    public class LevelRules
    {
        public string id;
        public int bossHp;
        public int[] luckyNumbers;
        public int[] cursedNumbers;
        /// <summary>Detonating on a lucky number multiplies the damage by this.</summary>
        public int luckyMultiplier = 3;
        /// <summary>Going over this total busts.</summary>
        public int bustLimit = 14;
        /// <summary>The narrator's language, and the first language on the intro screen.</summary>
        public Language language;
        public string combatMusic;
        public string footstepCue;
        public int chaserHp;
        public int shooterHp;
        /// <summary>Extra enemies in every wave.</summary>
        public int toughness;
        /// <summary>The share of each wave that shoots.</summary>
        public float shooterShare;
        /// <summary>A blast on an even total deals half damage.</summary>
        public bool evenBlastsAreWeak;
        /// <summary>The cursed number changes during play instead of being fixed.</summary>
        public bool cursedNumberMoves;

        public string Name => Loc.T($"level.{id}.name");
        public string BossName => Loc.T($"level.{id}.boss");
        public string Twist => Loc.T($"level.{id}.twist");
        public string DefeatLine => Loc.T("defeat." + id);
        public string LuckyText => string.Join(", ", luckyNumbers);
        public string CursedText => cursedNumberMoves ? MovingNumber : string.Join(", ", cursedNumbers);

        const string MovingNumber = "?";

        // In the order the player sees them: the list position plus one is the level number.
        public static readonly LevelRules[] Levels = { Lantern(), Neon(), Temple(), Kampung(), Kolam(), Bazaar(), Winter() };

        static LevelRules Lantern() => new LevelRules
        {
            id = "china",
            bossHp = 225,
            luckyNumbers = new[] { 8, 18 },
            cursedNumbers = new[] { 4, 14 },
            bustLimit = 20,
            language = Language.Chinese,
            combatMusic = GameSound.MusicChina,
            footstepCue = GameSound.FootstepStone,
            chaserHp = 8,
            shooterHp = 6,
            toughness = 0,
            shooterShare = 0.2f,
        };

        static LevelRules Neon() => new LevelRules
        {
            id = "vegas",
            bossHp = 300,
            luckyNumbers = new[] { 7, 21 },
            cursedNumbers = new[] { 13 },
            bustLimit = 21,
            language = Language.English,
            combatMusic = GameSound.MusicVegas,
            footstepCue = GameSound.FootstepWood,
            chaserHp = 10,
            shooterHp = 8,
            toughness = 1,
            shooterShare = 0.3f,
        };

        // Four rounds of 108, one for each worldly desire the toll clears.
        static LevelRules Temple() => new LevelRules
        {
            id = "japan",
            bossHp = 432,
            luckyNumbers = new[] { 7 },
            cursedNumbers = new[] { 4, 9 },
            language = Language.Japanese,
            combatMusic = GameSound.MusicJapan,
            footstepCue = GameSound.FootstepWood,
            chaserHp = 12,
            shooterHp = 10,
            toughness = 2,
            shooterShare = 0.35f,
        };

        // Four is lucky here, the reverse of level 1: empat sounds like dapat, to receive.
        // Malay custom has no agreed unlucky number, so 13 stands in as the one many avoid.
        static LevelRules Kampung() => new LevelRules
        {
            id = "malaysia",
            bossHp = 390,
            luckyNumbers = new[] { 4, 7 },
            cursedNumbers = new[] { 13 },
            bustLimit = 16,
            language = Language.Malay,
            combatMusic = GameSound.MusicChina,
            footstepCue = GameSound.FootstepWood,
            chaserHp = 12,
            shooterHp = 10,
            toughness = 3,
            shooterShare = 0.3f,
        };

        // A gift of money ends in one, 101 and not 100, because a round sum feels finished. So the
        // round totals are the bad ones and one more is lucky. The limit is the Vetala's 25 tales.
        static LevelRules Kolam() => new LevelRules
        {
            id = "india",
            bossHp = 501,
            luckyNumbers = new[] { 11, 21 },
            cursedNumbers = new[] { 10, 20 },
            bustLimit = 25,
            language = Language.Tamil,
            combatMusic = GameSound.MusicChina,
            footstepCue = GameSound.FootstepStone,
            chaserHp = 14,
            shooterHp = 12,
            toughness = 3,
            shooterShare = 0.3f,
        };

        // Five is the khamsa, the hand against the evil eye. No number is agreed to be unlucky in
        // Arab custom, so the game makes the eye itself the danger: it stares at a new number.
        static LevelRules Bazaar() => new LevelRules
        {
            id = "arabia",
            bossHp = 555,
            luckyNumbers = new[] { 5, 15 },
            cursedNumbers = new int[0],
            cursedNumberMoves = true,
            bustLimit = 20,
            language = Language.Arabic,
            combatMusic = GameSound.MusicJapan,
            footstepCue = GameSound.FootstepStone,
            chaserHp = 14,
            shooterHp = 12,
            toughness = 4,
            shooterShare = 0.35f,
        };

        // Odd numbers are for the living and even ones for funerals, 13 is the devil's dozen, and
        // the fairy-tale land lies thrice nine kingdoms away, which is where the limit comes from.
        static LevelRules Winter() => new LevelRules
        {
            id = "russia",
            bossHp = 333,
            luckyNumbers = new[] { 3, 9, 27 },
            cursedNumbers = new[] { 13 },
            evenBlastsAreWeak = true,
            bustLimit = 27,
            language = Language.Russian,
            combatMusic = GameSound.MusicVegas,
            footstepCue = GameSound.FootstepStone,
            chaserHp = 16,
            shooterHp = 14,
            toughness = 4,
            shooterShare = 0.3f,
        };

        public Fortune Judge(int total)
        {
            if (Array.IndexOf(cursedNumbers, total) >= 0) return Fortune.Cursed;
            if (Array.IndexOf(luckyNumbers, total) >= 0) return Fortune.Lucky;
            return Fortune.Normal;
        }
    }
}
