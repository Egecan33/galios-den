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

        /// <summary>The Gold Rat is loot, not a test, so it never turns elite.</summary>
        public const string NeverElite = "gold-rat";

        private static readonly EliteTrait[] Traits =
            { EliteTrait.Armor, EliteTrait.Evasion, EliteTrait.Thorns, EliteTrait.Regeneration, EliteTrait.LifeDrain };

        public static IReadOnlyList<EliteTrait> AllTraits => Traits;

        /// <summary>True when an elite may take this slot of this floor.</summary>
        public static bool CanAppear(int floor, int slot) => floor >= FirstFloor && slot == Slot;

        /// <summary>One roll: true when this slot holds an elite. Draws nothing when one cannot appear.</summary>
        public static bool Rolls(int floor, int slot, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            return CanAppear(floor, slot) && random.Percent(Percent);
        }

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
                default:
                    throw new ArgumentOutOfRangeException(nameof(extra), extra, null);
            }

            return elite;
        }

        /// <summary>The elite's combo: one attack longer at both ends.</summary>
        public static ComboRange Combo(ComboRange normal) => new ComboRange(normal.Min + ComboBonus, normal.Max + ComboBonus);
    }
}
