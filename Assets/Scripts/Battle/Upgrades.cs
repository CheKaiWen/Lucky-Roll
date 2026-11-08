using System;
using System.Collections.Generic;
using System.Linq;

namespace LuckyNumber
{
    /// <summary>Numbers and switches the upgrades change. Each starts at the planning doc's value.</summary>
    public class PlayerStats
    {
        public float moveSpeed = 4.5f;
        public float dashCooldown = 1.2f;
        public float throwInterval = 0.35f;
        public float dieRange = 9f;
        public float blastRadius = 1.25f;
        public float curseSeconds = 2f;
        public float regenSeconds = 12f;
        public float bustStunScale = 1f;
        public float coinScale = 1f;
        public float enemyHpScale = 1f;
        public float blastDamageScale = 1f;
        public int dieDamageBonus;
        public int blastDamageBonus;
        public int healOnLuckyBlast;

        public int curseWards;
        public float curseResistChance;
        public int cursedDieDamage;
        public int curseBattery;
        public int luckyBlastsPerRoom;
        public int doubleDicePerRoom;
        public int bustGuardsPerRoom;
        public int bustNovaDamagePercent;
        public int shieldsPerRoom;
        public int revives;
        public int piercing;
        public int dashDamage;
        public float killHealChance;
        public bool ricochet;
        public bool blastEcho;
        public bool brinkBonus;
        public bool keepHalfTotal;
        public bool slowOnLucky;
        public bool luckyRefund;
        public bool curseNoSlow;
        public bool bustCostsHealth;
        public bool fullHouse;
        public bool chainReaction;
        public bool jackpotLoop;
        public bool momentum;

        public float chargeScale = 1f;
        public float shopDiscount;
        public float interest;
        public int bonusRoomCoins;
        public int luckyBlastCoins;
        public int killCoins;
        public int sixthHitCoins;
        public int roomHeal;
        public int shopHeal;
        public bool curseHeals;
        public bool missAddsOne;
        public bool blastLeavesOne;
        public bool everyFifthBlastLucky;
    }

    public enum Rarity { Common, Rare, Legendary, Pact, Curio }

    public class Upgrade
    {
        const int NoGroup = 0;
        const int DiceFaceGroup = 1;

        const string Attack = "attack";
        const string Blast = "blast";
        const string Luck = "luck";
        const string Curse = "curse";
        const string Bust = "bust";
        const string Move = "move";
        const string Survive = "survive";
        const string Dice = "dice";
        const string Curio = "curio";

        // These only add a number, so buying the same effect again in a shop stays meaningful.
        static readonly HashSet<string> Enhanceable = new HashSet<string>
        {
            "sharp", "feet", "step", "charm", "wrist", "long", "wide", "golden", "nerves", "bead", "bang", "wind",
            "temple", "eater", "beginner", "nudge", "strike", "pierce", "gloves", "charge", "shield", "life", "mend", "coin",
        };

        public readonly string Id;
        public readonly string Tag;
        public readonly Rarity Rarity;
        public readonly Action<PlayerController> Apply;
        public readonly int Group;

        public string Name => Loc.T($"buff.{Id}.name");
        public string Description => Loc.T($"buff.{Id}.desc");
        public string TagName => Loc.T("tag." + Tag);
        public bool IsCurio => Rarity == Rarity.Curio;
        public bool CanEnhance => Enhanceable.Contains(Id);

        Upgrade(string id, string tag, Rarity rarity, Action<PlayerController> apply, int group = NoGroup)
        {
            Id = id;
            Tag = tag;
            Rarity = rarity;
            Apply = apply;
            Group = group;
        }

        // Saves refer to these by position, so new upgrades go at the end.
        static readonly Upgrade[] All =
        {
            new Upgrade("sharp", Attack, Rarity.Common, p => p.Stats.dieDamageBonus += 1),
            new Upgrade("feet", Move, Rarity.Common, p => p.Stats.moveSpeed *= 1.15f),
            new Upgrade("step", Move, Rarity.Common, p => p.Stats.dashCooldown *= 0.7f),
            new Upgrade("charm", Survive, Rarity.Common, p => p.RaiseMaxHp(1, 2)),
            new Upgrade("wrist", Attack, Rarity.Common, p => p.Stats.throwInterval *= 0.8f),
            new Upgrade("long", Attack, Rarity.Common, p => p.Stats.dieRange *= 1.3f),
            new Upgrade("wide", Blast, Rarity.Common, p => p.Stats.blastRadius *= 1.5f),
            new Upgrade("golden", Luck, Rarity.Rare, p => p.Meter.LuckyMultiplierBonus += 1),
            new Upgrade("nerves", Bust, Rarity.Common, p => p.Meter.BustLimitBonus += 2),
            new Upgrade("bead", Curse, Rarity.Common, p => p.Stats.curseSeconds *= 0.5f),
            new Upgrade("bang", Blast, Rarity.Common, p => p.Stats.blastDamageBonus += 4),
            new Upgrade("wind", Luck, Rarity.Common, p => p.Stats.healOnLuckyBlast += 1),
            new Upgrade("temple", Curse, Rarity.Common, p => p.Stats.curseWards += 3),
            new Upgrade("skin", Curse, Rarity.Rare, p => p.Stats.curseResistChance = 0.5f),
            new Upgrade("eater", Curse, Rarity.Rare, p => p.Stats.cursedDieDamage += 3),
            new Upgrade("beginner", Luck, Rarity.Rare, p => p.Stats.luckyBlastsPerRoom += 2),
            new Upgrade("nudge", Luck, Rarity.Rare, p => p.Meter.NudgeChance += 0.25f),
            new Upgrade("double", Luck, Rarity.Rare, p => p.Stats.luckyRefund = true),
            new Upgrade("slow", Luck, Rarity.Common, p => p.Stats.slowOnLucky = true),
            new Upgrade("even", Dice, Rarity.Rare, p => p.Meter.Faces = new[] { 2, 4, 6 }, DiceFaceGroup),
            new Upgrade("odd", Dice, Rarity.Rare, p => p.Meter.Faces = new[] { 1, 3, 5 }, DiceFaceGroup),
            new Upgrade("strike", Attack, Rarity.Common, p => p.Stats.doubleDicePerRoom += 3),
            new Upgrade("ricochet", Attack, Rarity.Rare, p => p.Stats.ricochet = true),
            new Upgrade("pierce", Attack, Rarity.Rare, p => p.Stats.piercing += 1),
            new Upgrade("echo", Blast, Rarity.Rare, p => p.Stats.blastEcho = true),
            new Upgrade("brink", Blast, Rarity.Rare, p => p.Stats.brinkBonus = true),
            new Upgrade("gloves", Bust, Rarity.Common, p => p.Stats.bustGuardsPerRoom += 1),
            new Upgrade("insurance", Bust, Rarity.Rare, p => p.Meter.BustKeepsHalf = true),
            new Upgrade("nova", Bust, Rarity.Rare, p => p.Stats.bustNovaDamagePercent = 100),
            new Upgrade("piggy", Blast, Rarity.Rare, p => p.Stats.keepHalfTotal = true),
            new Upgrade("charge", Move, Rarity.Common, p => p.Stats.dashDamage += 5),
            new Upgrade("shield", Survive, Rarity.Common, p => p.Stats.shieldsPerRoom += 1),
            new Upgrade("life", Survive, Rarity.Rare, p => p.Stats.revives += 1),
            new Upgrade("mend", Survive, Rarity.Common, p => p.Stats.regenSeconds *= 0.5f),
            new Upgrade("coin", Survive, Rarity.Common, p => p.Stats.killHealChance += 0.15f),

            // Pacts pay well and cost something real, so they are a decision rather than a gift.
            new Upgrade("glass", Attack, Rarity.Pact, p => { p.Stats.dieDamageBonus += 4; p.RaiseMaxHp(-2, 0); }),
            new Upgrade("greed", Survive, Rarity.Pact, p => { p.Stats.coinScale *= 2f; p.Stats.enemyHpScale *= 1.25f; }),
            new Upgrade("reckless", Bust, Rarity.Pact, p => { p.Meter.BustLimitBonus += 6; p.Stats.bustStunScale *= 2f; }),
            new Upgrade("blood", Blast, Rarity.Pact, p => { p.Stats.blastDamageScale *= 1.5f; p.Stats.bustCostsHealth = true; }),

            // Legendaries change how a build plays, and are strongest with the right partners.
            new Upgrade("house", Bust, Rarity.Legendary, p => p.Stats.fullHouse = true),
            new Upgrade("chain", Blast, Rarity.Legendary, p => p.Stats.chainReaction = true),
            new Upgrade("perfect", Bust, Rarity.Legendary, p => p.Meter.PerfectChance = 0.5f),
            new Upgrade("loop", Luck, Rarity.Legendary, p => p.Stats.jackpotLoop = true),
            new Upgrade("battery", Curse, Rarity.Legendary, p => p.Stats.curseBattery += 8),
            new Upgrade("momentum", Attack, Rarity.Legendary, p => p.Stats.momentum = true),

            // Curios are kept for the whole run, come from elites and shops, and each has a quirk.
            new Upgrade("redpacket", Curio, Rarity.Curio, p => p.Stats.bonusRoomCoins += 8),
            new Upgrade("abacus", Curio, Rarity.Curio, p => p.Stats.shopDiscount += 0.2f),
            new Upgrade("loaded", Curio, Rarity.Curio, p => { p.Meter.Faces = new[] { 2, 3, 4, 5, 6 }; p.Stats.bustStunScale *= 1.5f; }, DiceFaceGroup),
            new Upgrade("chip", Curio, Rarity.Curio, p => p.Stats.luckyBlastCoins += 5),
            new Upgrade("omamori", Curio, Rarity.Curio, p => p.Stats.curseHeals = true),
            new Upgrade("maneki", Curio, Rarity.Curio, p => p.Stats.killCoins += 1),
            new Upgrade("guli", Curio, Rarity.Curio, p => p.Stats.missAddsOne = true),
            new Upgrade("ketupat", Curio, Rarity.Curio, p => p.Stats.roomHeal += 1),
            new Upgrade("shagun", Curio, Rarity.Curio, p => p.Stats.blastLeavesOne = true),
            new Upgrade("khamsa", Curio, Rarity.Curio, p => p.Stats.everyFifthBlastLucky = true),
            new Upgrade("samovar", Curio, Rarity.Curio, p => p.Stats.shopHeal += 1),
            new Upgrade("ticket", Curio, Rarity.Curio, p => p.Stats.sixthHitCoins += 4),
        };

        public static int IndexOf(Upgrade upgrade) => Array.IndexOf(All, upgrade);
        public static Upgrade At(int index) => All[index];
        public static int Count => All.Length;
        public static IEnumerable<Upgrade> Every => All;
    }

    /// <summary>
    /// What a run can still be offered. Rarer blessings grow likelier the longer they stay away,
    /// and tags the player already holds are favoured, so a build can actually come together.
    /// </summary>
    public class BlessingDeck
    {
        const int SetSize = 3;
        const int FullSetSize = 6;
        const float BaseRareChance = 0.18f;
        const float RarePity = 0.07f;
        const float BaseLegendaryChance = 0.02f;
        const float LegendaryPity = 0.02f;
        const float PactChance = 0.1f;
        const float SameTagWeight = 2f;
        const float FavouredTagWeight = 2f;

        readonly Random rng;
        readonly List<Upgrade> taken = new List<Upgrade>();
        readonly List<Upgrade> enhanced = new List<Upgrade>();
        int drawsSinceRare;
        int drawsSinceLegendary;

        public IReadOnlyList<Upgrade> Taken => taken;
        public IReadOnlyList<Upgrade> Enhanced => enhanced;

        /// <summary>The tag the player's style is offered more often.</summary>
        public string FavouredTag { get; set; }

        /// <summary>Added to the chance of a rare blessing, from talents.</summary>
        public float RareBonus { get; set; }

        public BlessingDeck(Random rng)
        {
            this.rng = rng;
        }

        public int CountOf(string tag) => taken.Count(upgrade => upgrade.Tag == tag);

        /// <summary>The next set bonus for a tag, or the top one if both are done.</summary>
        public static int NextSetSize(int count) => count < SetSize ? SetSize : FullSetSize;

        /// <summary>Records a blessing. Returns the set tier it just completed: 1, 2, or 0 for neither.</summary>
        public int Take(Upgrade upgrade)
        {
            taken.Add(upgrade);
            if (upgrade.IsCurio) return 0;

            int count = CountOf(upgrade.Tag);
            return count == SetSize ? 1 : count == FullSetSize ? 2 : 0;
        }

        public bool IsEnhanced(Upgrade upgrade) => enhanced.Contains(upgrade);

        /// <summary>Applies a held blessing's effect once more.</summary>
        public void Enhance(Upgrade upgrade, PlayerController player)
        {
            enhanced.Add(upgrade);
            upgrade.Apply(player);
        }

        public List<Upgrade> CanStillEnhance() => taken.Where(upgrade => upgrade.CanEnhance && !IsEnhanced(upgrade)).ToList();

        public Upgrade DrawCurio(List<Upgrade> alreadyOffered)
        {
            var pool = Upgrade.Every.Where(upgrade => upgrade.IsCurio && Available(upgrade, alreadyOffered)).ToList();
            return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
        }

        public List<Upgrade> Draw(int count, Rarity minimum)
        {
            var drawn = new List<Upgrade>();
            for (int i = 0; i < count; i++)
            {
                Upgrade next = DrawOne(minimum, drawn);
                if (next != null) drawn.Add(next);
            }
            return drawn;
        }

        Upgrade DrawOne(Rarity minimum, List<Upgrade> alreadyOffered)
        {
            var pool = Upgrade.Every.Where(upgrade => !upgrade.IsCurio && Available(upgrade, alreadyOffered)).ToList();
            if (pool.Count == 0) return null;

            Rarity wanted = RollRarity(minimum);
            var choices = pool.Where(upgrade => upgrade.Rarity == wanted).ToList();
            if (choices.Count == 0) choices = pool;

            Upgrade picked = Weighted(choices);
            if (picked.Rarity == Rarity.Rare) drawsSinceRare = 0;
            else if (picked.Rarity == Rarity.Legendary) drawsSinceLegendary = 0;
            return picked;
        }

        bool Available(Upgrade upgrade, List<Upgrade> alreadyOffered)
        {
            bool clashes = taken.Exists(had => had == upgrade || (upgrade.Group != 0 && had.Group == upgrade.Group));
            return !clashes && !alreadyOffered.Contains(upgrade);
        }

        Rarity RollRarity(Rarity minimum)
        {
            drawsSinceRare++;
            drawsSinceLegendary++;

            if (minimum == Rarity.Legendary) return Rarity.Legendary;

            double roll = rng.NextDouble();
            double legendary = BaseLegendaryChance + LegendaryPity * drawsSinceLegendary;
            double rare = BaseRareChance + RareBonus + RarePity * drawsSinceRare;

            if (roll < legendary) return Rarity.Legendary;
            if (roll < legendary + PactChance) return Rarity.Pact;
            if (minimum == Rarity.Rare || roll < legendary + PactChance + rare) return Rarity.Rare;
            return Rarity.Common;
        }

        Upgrade Weighted(List<Upgrade> choices)
        {
            var weights = choices.Select(upgrade => 1f + SameTagWeight * CountOf(upgrade.Tag)
                + (upgrade.Tag == FavouredTag ? FavouredTagWeight : 0f)).ToList();
            double roll = rng.NextDouble() * weights.Sum();

            for (int i = 0; i < choices.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0) return choices[i];
            }
            return choices[choices.Count - 1];
        }
    }

    /// <summary>What three, and then six, blessings of one tag add up to.</summary>
    public static class Synergy
    {
        public static void Apply(string tag, int tier, PlayerController player)
        {
            if (tier == 1) ApplyFirst(tag, player);
            else if (tier == 2) ApplySecond(tag, player);
        }

        static void ApplySecond(string tag, PlayerController player)
        {
            switch (tag)
            {
                case "attack": player.Stats.dieDamageBonus += 3; break;
                case "blast": player.Stats.blastDamageBonus += 10; break;
                case "luck": player.Stats.luckyBlastsPerRoom += 1; break;
                case "curse": player.Stats.curseResistChance = 1f; break;
                case "bust":
                    player.Meter.BustKeepsHalf = true;
                    player.Meter.BustLimitBonus += 2;
                    break;
                case "move": player.Stats.dashDamage += 10; break;
                case "survive": player.Stats.shieldsPerRoom += 1; break;
            }
        }

        static void ApplyFirst(string tag, PlayerController player)
        {
            switch (tag)
            {
                case "attack": player.Stats.dieDamageBonus += 2; break;
                case "blast":
                    player.Stats.blastDamageBonus += 5;
                    player.Stats.blastRadius += 0.5f;
                    break;
                case "luck": player.Meter.LuckyMultiplierBonus += 1; break;
                case "curse": player.Stats.curseNoSlow = true; break;
                case "bust": player.Meter.BustLimitBonus += 2; break;
                case "move": player.Stats.dashCooldown *= 0.7f; break;
                case "survive": player.RaiseMaxHp(2, 2); break;
            }
        }
    }
}
