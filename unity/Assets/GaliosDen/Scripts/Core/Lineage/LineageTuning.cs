using System.Collections.Generic;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// How children are bred, from unity/DESIGN.md. Kept apart from the
    /// generator so the odds can be read, tuned and tested in one place.
    /// </summary>
    public static class LineageTuning
    {
        /// <summary>Generation of the founder and of any heir without a parent (the Daily Den's guest).</summary>
        public const int FirstGeneration = 1;

        /// <summary>Chance a child follows the parent's class instead of a random unlocked one.</summary>
        public const int ParentClassPercent = 40;

        /// <summary>Relative odds of a child carrying 0, 1 or 2 genes (15%, 55%, 30%).</summary>
        public static readonly IReadOnlyList<int> GeneCountWeights = new[] { 15, 55, 30 };

        /// <summary>An heir never carries more genes than this.</summary>
        public const int MaxGenes = 2;

        /// <summary>Chance a child with at least one gene slot takes one of the parent's genes.</summary>
        public const int InheritPercent = 50;

        /// <summary>Chance a child keeps the parent's hair colour; otherwise it is rolled.</summary>
        public const int HairFromParentPercent = 60;

        /// <summary>How far a child's skin tone may drift from the parent's, each way.</summary>
        public const int SkinToneNudge = 1;
    }

    /// <summary>
    /// The numbers behind the five class abilities. The rules that spend them
    /// live in the fight; the numbers live here so the codex text and the
    /// code can never disagree.
    /// </summary>
    public static class AbilityTuning
    {
        /// <summary>Focus pips (one per Perfect) that light the ability button.</summary>
        public const int FocusNeeded = 3;

        /// <summary>Bulwark: failed challenges that deal no damage.</summary>
        public const int BulwarkBlocks = 2;

        /// <summary>Riposte: multiplier on the next counter that lands.</summary>
        public const double RiposteMultiplier = 4;

        /// <summary>Quake: share of a common enemy's max HP dealt at once.</summary>
        public const double QuakeFraction = 0.25;

        /// <summary>Quake against a boss, smaller so a boss fight still builds up.</summary>
        public const double QuakeBossFraction = 0.12;

        /// <summary>Transmute: potions brewed.</summary>
        public const int TransmuteHealthPotions = 1;

        public const int TransmuteRagePotions = 1;

        /// <summary>Lullaby: attacks slowed, and their tempo.</summary>
        public const int LullabyAttacks = 3;

        public const double LullabySpeedScale = 0.7;
    }

    /// <summary>Numbers for the genes whose effect is a rule rather than a stat.</summary>
    public static class GeneTuning
    {
        /// <summary>Silver Tongue: the boss must be under this share of its max HP to take a Bargain.</summary>
        public const double BargainBossHpFraction = 0.5;

        /// <summary>Silver Tongue: share of carried gold a Bargain costs.</summary>
        public const double BargainGoldShare = 0.4;

        /// <summary>Haunted: the parent's ghost strikes for this share of the enemy's max HP as an encounter starts.</summary>
        public const double HauntStrikeFraction = 0.15;

        /// <summary>Tiny: share of failed challenges that whiff past the hero.</summary>
        public const int TinyDodgePercent = 25;

        /// <summary>Butterfingers: share of potions that slip and are wasted.</summary>
        public const int ButterfingersSlipPercent = 25;
    }
}
