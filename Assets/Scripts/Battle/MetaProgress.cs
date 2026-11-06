using System.Linq;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>One node of the talent tree, bought with luck shards from the main menu.</summary>
    public class Talent
    {
        public readonly string Id;
        public readonly int MaxLevel;
        public readonly int BaseCost;
        public readonly int Branch;
        public readonly int Tier;
        public readonly Talent Parent;

        public Talent(string id, int maxLevel, int baseCost, int branch, int tier, Talent parent)
        {
            Id = id;
            MaxLevel = maxLevel;
            BaseCost = baseCost;
            Branch = branch;
            Tier = tier;
            Parent = parent;
        }

        public string Name => Loc.T($"talent.{Id}.name");
        public string Description => Loc.T($"talent.{Id}.desc");
        public int Level => PlayerPrefs.GetInt(MetaProgress.TalentKey + Id, 0);
        public bool IsMaxed => Level >= MaxLevel;
        public int NextCost => BaseCost * (Level + 1);

        /// <summary>A node opens once the one above it is learned and enough of the tree is.</summary>
        public bool IsOpen => (Parent == null || Parent.Level > 0) && MetaProgress.LevelsLearned >= LevelsNeeded;

        public int LevelsNeeded => Tier * MetaProgress.LevelsPerTier;
    }

    /// <summary>What survives a death: luck shards and the talent tree they buy into.</summary>
    public static class MetaProgress
    {
        public const string TalentKey = "LuckyRoll.Talent.";
        public const int LevelsPerTier = 3;
        public const int Branches = 4;
        const string ShardKey = "LuckyRoll.Shards";

        // Four branches of four tiers. Each node needs the one above it, and each tier needs
        // three more levels learned anywhere in the tree.
        public static readonly Talent Sturdy = new Talent("hp", 3, 20, 0, 0, null);
        public static readonly Talent Recovery = new Talent("recovery", 2, 30, 0, 1, Sturdy);
        public static readonly Talent Guard = new Talent("guard", 1, 90, 0, 2, Recovery);
        public static readonly Talent LastStand = new Talent("laststand", 1, 160, 0, 3, Guard);

        public static readonly Talent PocketMoney = new Talent("coins", 3, 15, 1, 0, null);
        public static readonly Talent Haggler = new Talent("haggle", 3, 20, 1, 1, PocketMoney);
        public static readonly Talent Interest = new Talent("interest", 2, 50, 1, 2, Haggler);
        public static readonly Talent ShardHoard = new Talent("hoard", 2, 80, 1, 3, Interest);

        public static readonly Talent FastHands = new Talent("throw", 3, 20, 2, 0, null);
        public static readonly Talent HeavyDice = new Talent("heavy", 2, 40, 2, 1, FastHands);
        public static readonly Talent Focus = new Talent("focus", 2, 50, 2, 2, HeavyDice);
        public static readonly Talent BigBang = new Talent("bigbang", 2, 80, 2, 3, Focus);

        public static readonly Talent SecondLook = new Talent("reroll", 3, 25, 3, 0, null);
        public static readonly Talent LuckyStar = new Talent("rare", 3, 30, 3, 1, SecondLook);
        public static readonly Talent FourthCard = new Talent("cards", 1, 90, 3, 2, LuckyStar);
        public static readonly Talent HeadStart = new Talent("start", 1, 120, 3, 3, FourthCard);

        // In reading order: tier by tier, one per branch.
        public static readonly Talent[] All =
        {
            Sturdy, PocketMoney, FastHands, SecondLook,
            Recovery, Haggler, HeavyDice, LuckyStar,
            Guard, Interest, Focus, FourthCard,
            LastStand, ShardHoard, BigBang, HeadStart,
        };

        public static int Shards => PlayerPrefs.GetInt(ShardKey, 0);
        public static int LevelsLearned => All.Sum(talent => talent.Level);

        public static void AddShards(int amount)
        {
            PlayerPrefs.SetInt(ShardKey, Shards + amount);
            PlayerPrefs.Save();
        }

        /// <summary>Buys the next level of a talent, if it is open and can be afforded.</summary>
        public static bool TryBuy(Talent talent)
        {
            if (talent.IsMaxed || !talent.IsOpen || Shards < talent.NextCost) return false;

            PlayerPrefs.SetInt(ShardKey, Shards - talent.NextCost);
            PlayerPrefs.SetInt(TalentKey + talent.Id, talent.Level + 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
