using System;
using System.Collections.Generic;

namespace LuckyNumber
{
    /// <summary>Numbers the upgrades change. Each starts at the planning doc's value.</summary>
    public class PlayerStats
    {
        public float moveSpeed = 4.5f;
        public float dashCooldown = 1.2f;
        public float throwInterval = 0.35f;
        public float dieRange = 9f;
        public float blastRadius = 1.25f;
        public float curseSeconds = 2f;
        public int dieDamageBonus;
        public int blastDamageBonus;
        public int healOnLuckyBlast;
    }

    public class Upgrade
    {
        public readonly string Name;
        public readonly string Description;
        public readonly Action<PlayerController> Apply;

        Upgrade(string name, string description, Action<PlayerController> apply)
        {
            Name = name;
            Description = description;
            Apply = apply;
        }

        static readonly Upgrade[] All =
        {
            new Upgrade("Sharp Corners", "Dice deal +1 damage. Your total still counts the face only.", p => p.Stats.dieDamageBonus += 1),
            new Upgrade("Light Feet", "Move 15% faster.", p => p.Stats.moveSpeed *= 1.15f),
            new Upgrade("Quick Step", "Dash recharges 30% faster.", p => p.Stats.dashCooldown *= 0.7f),
            new Upgrade("Lucky Charm", "+1 max HP and heal 2.", p => p.RaiseMaxHp(1, 2)),
            new Upgrade("Fast Wrist", "Throw 20% more often.", p => p.Stats.throwInterval *= 0.8f),
            new Upgrade("Long Throw", "Dice fly 30% farther.", p => p.Stats.dieRange *= 1.3f),
            new Upgrade("Wide Blast", "Blast radius +50%.", p => p.Stats.blastRadius *= 1.5f),
            new Upgrade("Golden Touch", "Lucky blasts multiply by 1 more.", p => p.Meter.LuckyMultiplierBonus += 1),
            new Upgrade("Steady Nerves", "Bust limit +2.", p => p.Meter.BustLimitBonus += 2),
            new Upgrade("Warding Bead", "Curses last half as long.", p => p.Stats.curseSeconds *= 0.5f),
            new Upgrade("Big Bang", "Blasts deal +4 damage.", p => p.Stats.blastDamageBonus += 4),
            new Upgrade("Second Wind", "Lucky blasts heal 1.", p => p.Stats.healOnLuckyBlast += 1),
        };

        /// <summary>Saves refer to an upgrade by its place in the list.</summary>
        public static int IndexOf(Upgrade upgrade) => Array.IndexOf(All, upgrade);
        public static Upgrade At(int index) => All[index];

        /// <summary>Draws random upgrades the run has not taken yet.</summary>
        public static List<Upgrade> Draw(List<Upgrade> taken, Random rng, int count)
        {
            var pool = new List<Upgrade>(All);
            pool.RemoveAll(taken.Contains);

            var drawn = new List<Upgrade>();
            while (drawn.Count < count && pool.Count > 0)
            {
                int index = rng.Next(pool.Count);
                drawn.Add(pool[index]);
                pool.RemoveAt(index);
            }
            return drawn;
        }
    }
}
