using System;
using System.Collections.Generic;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.World
{
    /// <summary>The extra trait an elite gets on top of its own.</summary>
    public enum EliteTrait
    {
        Armor,
        Evasion,
        Thorns,
        Regeneration,
        LifeDrain,

        // Later traits.
        Warded,
        Frenzied,
        Thieving,
        Deathless,
    }

    /// <summary>
    /// Elites, the floor's mid-point test (unity/DESIGN.md): from floor 4 on,
    /// the fourth slot is an elite 35% of the time. An elite is a common of
    /// the biome with a gold outline, one extra trait it lacks, +50% HP, one
    /// more attack per combo, triple gold and a sure potion.
    /// </summary>
    public static class EliteRules
    {
        public const int FirstFloor = 4;

        /// <summary>The slot an elite may take (slots count from 1; 5 is the boss on a boss floor).</summary>
        public const int Slot = 4;

        public const int Percent = 35;

        public const double HpScale = 1.6;

        public const int ComboBonus = 1;

        public const int GoldScale = 3;

        public const bool AlwaysDropsPotion = true;

        /// <summary>Strength of each extra trait, matching the catalog's own armored, evasive and mending enemies.</summary>
        public const int ArmorGoodDamagePercent = 50;

        public const int EvasionPercent = 25;

        public const int RegenPercent = 5;

        /// <summary>Frenzied: how much harder it hits, in percent, once under <see cref="FrenzyBelowHp"/> of its max HP.</summary>
        public const int FrenzyPercent = 40;

        public const double FrenzyBelowHp = 0.5;

        /// <summary>Thieving: share of the hero's carried gold each blow takes, in percent.</summary>
        public const int StealPercent = 8;

        /// <summary>Deathless: share of max HP it gets up with, in percent.</summary>
        public const int RisesAtPercent = 35;

        /// <summary>The Gold Rat is loot, not a test, so it never turns elite.</summary>
        public const string NeverElite = "gold-rat";

        private static readonly EliteTrait[] Traits =
        {
            EliteTrait.Armor, EliteTrait.Evasion, EliteTrait.Thorns, EliteTrait.Regeneration, EliteTrait.LifeDrain,
            EliteTrait.Warded, EliteTrait.Frenzied, EliteTrait.Thieving, EliteTrait.Deathless,
        };

        public static IReadOnlyList<EliteTrait> AllTraits => Traits;

        /// <summary>True when an elite may take this slot of this floor.</summary>
        public static bool CanAppear(int floor, int slot) => floor >= FirstFloor && slot == Slot;

        /// <summary>One roll: true when this slot holds an elite. Draws nothing when one cannot appear.</summary>
        public static bool Rolls(int floor, int slot, IRandom random, double chanceScale = 1)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            return CanAppear(floor, slot) && random.Percent(ChancePercent(chanceScale));
        }

        /// <summary>The elite chance after Loudmouth's scale, in whole percent.</summary>
        public static int ChancePercent(double chanceScale) =>
            Math.Max(0, Math.Min(100, (int)Math.Round(Percent * chanceScale, MidpointRounding.AwayFromZero)));

        /// <summary>True for any enemy that may turn elite.</summary>
        public static bool CanBeElite(string enemyId) => enemyId != NeverElite;

        /// <summary>True when the enemy already has the trait, so giving it again would add nothing.</summary>
        public static bool Has(EnemyTraits traits, EliteTrait trait)
        {
            if (traits == null) throw new ArgumentNullException(nameof(traits));
            switch (trait)
            {
                case EliteTrait.Armor: return traits.GoodDamagePercent < 100;
                case EliteTrait.Evasion: return traits.DodgePercent > 0;
                case EliteTrait.Thorns: return traits.Thorns;
                case EliteTrait.Regeneration: return traits.RegenPercent > 0;
                case EliteTrait.LifeDrain: return traits.Vampiric;
                case EliteTrait.Warded: return traits.Warded;
                case EliteTrait.Frenzied: return traits.FrenzyPercent > 0;
                case EliteTrait.Thieving: return traits.StealPercent > 0;
                case EliteTrait.Deathless: return traits.RisesAtPercent > 0;
                default: throw new ArgumentOutOfRangeException(nameof(trait), trait, null);
            }
        }

        /// <summary>An extra trait the enemy lacks, uniformly; any trait if it has them all.</summary>
        public static EliteTrait PickTrait(EnemyTraits traits, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var missing = new List<EliteTrait>();
            foreach (var trait in Traits)
            {
                if (!Has(traits, trait)) missing.Add(trait);
            }

            var from = missing.Count > 0 ? (IReadOnlyList<EliteTrait>)missing : Traits;
            return from[random.Range(0, from.Count - 1)];
        }

        /// <summary>The elite's traits: the base plus the extra trait, and +50% HP over the base's own scale.</summary>
        public static EnemyTraits Apply(EnemyTraits traits, EliteTrait extra) =>
            AddTrait(traits, extra).WithStats((traits ?? throw new ArgumentNullException(nameof(traits))).HpScale * HpScale, traits.AttackScale);

        /// <summary>
        /// The traits with one more extra trait and nothing else (no HP): the
        /// Gilded Host pact gives an elite a second one this way.
        /// </summary>
        public static EnemyTraits AddTrait(EnemyTraits traits, EliteTrait extra)
        {
            if (traits == null) throw new ArgumentNullException(nameof(traits));
            EnemyTraits elite;
            switch (extra)
            {
                case EliteTrait.Armor:
                    elite = traits.WithArmor(Math.Min(traits.GoodDamagePercent, ArmorGoodDamagePercent));
                    break;
                case EliteTrait.Evasion:
                    elite = traits.WithDodge(Math.Max(traits.DodgePercent, EvasionPercent));
                    break;
                case EliteTrait.Thorns:
                    elite = traits.WithThorns();
                    break;
                case EliteTrait.Regeneration:
                    elite = traits.WithRegen(Math.Max(traits.RegenPercent, RegenPercent));
                    break;
                case EliteTrait.LifeDrain:
                    elite = traits.WithVampirism();
                    break;
                case EliteTrait.Warded:
                    elite = traits.WithWard();
                    break;
                case EliteTrait.Frenzied:
                    elite = traits.WithFrenzy(Math.Max(traits.FrenzyPercent, FrenzyPercent));
                    break;
                case EliteTrait.Thieving:
                    elite = traits.WithTheft(Math.Max(traits.StealPercent, StealPercent));
                    break;
                case EliteTrait.Deathless:
                    elite = traits.WithSecondLife(Math.Max(traits.RisesAtPercent, RisesAtPercent));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(extra), extra, null);
            }

            return elite;
        }

        /// <summary>The trait's name as the banner and the HUD write it.</summary>
        public static string NameOf(EliteTrait trait)
        {
            switch (trait)
            {
                case EliteTrait.Armor: return "Armored";
                case EliteTrait.Evasion: return "Evasive";
                case EliteTrait.Regeneration: return "Mending";
                case EliteTrait.LifeDrain: return "Life Drain";
                default: return trait.ToString();
            }
        }

        /// <summary>The trait's rule in a few words, for the line under an elite's name.</summary>
        public static string TellOf(EliteTrait trait)
        {
            switch (trait)
            {
                case EliteTrait.Armor: return "Good hits glance off";
                case EliteTrait.Evasion: return "Dodges some Good hits";
                case EliteTrait.Thorns: return "Good hits prick you back";
                case EliteTrait.Regeneration: return "Heals every turn";
                case EliteTrait.LifeDrain: return "Drinks the HP it takes";
                case EliteTrait.Warded: return "Eats your first slash each turn";
                case EliteTrait.Frenzied: return "Hits harder under half HP";
                case EliteTrait.Thieving: return "Its blows steal gold. Kill it to get it back";
                case EliteTrait.Deathless: return "Gets up once";
                default: throw new ArgumentOutOfRangeException(nameof(trait), trait, null);
            }
        }

        /// <summary>The elite's combo: one attack longer at both ends.</summary>
        public static ComboRange Combo(ComboRange normal) => new ComboRange(normal.Min + ComboBonus, normal.Max + ComboBonus);
    }
}
