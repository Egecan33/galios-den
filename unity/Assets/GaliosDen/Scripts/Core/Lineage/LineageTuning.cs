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

        /// <summary>Relative odds of a child carrying 0, 1, 2 or 3 genes (10%, 45%, 35%, 10%).</summary>
        public static readonly IReadOnlyList<int> GeneCountWeights = new[] { 10, 45, 35, 10 };

        /// <summary>An heir never carries more genes than this.</summary>
        public const int MaxGenes = 3;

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
        /// <summary>Focus pips that light the ability button.</summary>
        public const int FocusNeeded = 3;

        /// <summary>Focus from a Perfect parry, a Good parry and a Perfect dodge (unity/DESIGN.md, the combat loop).</summary>
        public const int PerfectParryFocus = 2;

        public const int GoodParryFocus = 1;

        public const int PerfectDodgeFocus = 1;

        /// <summary>The ability never needs fewer pips than this, whatever trims it.</summary>
        public const int MinFocusNeeded = 1;

        /// <summary>Bulwark: failed challenges the shield takes, each at <see cref="BulwarkDamageScale"/>. It can be raised once per fight.</summary>
        public const int BulwarkBlocks = 2;

        /// <summary>Bulwark: share of a failed challenge's damage that still gets through the shield.</summary>
        public const double BulwarkDamageScale = 0.5;

        /// <summary>Riposte: multiplier on every beat of the next hero turn that lands, or on the next finisher, bomb return or reflected spell.</summary>
        public const double RiposteMultiplier = 4;

        /// <summary>Quake: share of a common enemy's max HP dealt at once.</summary>
        public const double QuakeFraction = 0.4;

        /// <summary>Quake against a boss, smaller so a boss fight still builds up.</summary>
        public const double QuakeBossFraction = 0.2;

        /// <summary>Transmute: potions brewed.</summary>
        public const int TransmuteHealthPotions = 1;

        public const int TransmuteRagePotions = 1;

        /// <summary>
        /// Lullaby: attacks slowed (more than any fight lasts: the rest of the
        /// fight), and their tempo. A slowed attack's windows stretch with it.
        /// </summary>
        public const int LullabyAttacks = 99;

        public const double LullabySpeedScale = 0.7;
    }

    /// <summary>
    /// Numbers for the genes and combos whose effect is a rule rather than a
    /// plain stat, and the rarity weights of the three kinds. The catalog
    /// rows read them, so the codex text, the profile and the fight agree.
    /// </summary>
    public static class GeneTuning
    {
        /// <summary>Rarity weight of a Gift: pure upside, so the rarest.</summary>
        public const double GiftWeight = 1;

        /// <summary>Rarity weight of a Burden: harder runs that pay in gold.</summary>
        public const double BurdenWeight = 2;

        /// <summary>Rarity weight of a Quirk: a trade, so the most common.</summary>
        public const double QuirkWeight = 2.5;

        /// <summary>
        /// Gene rolls are drawn in whole tickets so a seeded roll is exact on
        /// every platform: a weight of 2.5 is 5 tickets.
        /// </summary>
        public const int TicketsPerWeight = 2;

        /// <summary>A rare gene has two tickets in the draw whatever its kind: about one fresh gene in 117 (a Gift has as many, a Burden twice, a Quirk two and a half times).</summary>
        public const int RareTickets = 2;

        /// <summary>Silver Tongue: the boss must be under this share of its max HP to take a Bargain.</summary>
        public const double BargainBossHpFraction = 0.5;

        /// <summary>Silver Tongue: share of carried gold a Bargain costs.</summary>
        public const double BargainGoldShare = 0.4;

        /// <summary>Charmer combo: the cheaper Bargain.</summary>
        public const double CharmerBargainGoldShare = 0.25;

        /// <summary>Haunted: the parent's ghost strikes for this share of the enemy's max HP as an encounter starts.</summary>
        public const double HauntStrikeFraction = 0.15;

        /// <summary>Medium combo: ghost strikes per encounter.</summary>
        public const int MediumHauntStrikes = 2;

        /// <summary>Tiny: share of failed answers that whiff past the hero.</summary>
        public const int TinyWhiffPercent = 25;

        /// <summary>Sparrow combo: the larger whiff share.</summary>
        public const int SparrowWhiffPercent = 30;

        /// <summary>Butterfingers: share of potions that slip and are wasted.</summary>
        public const int ButterfingersSlipPercent = 25;

        /// <summary>Clumsy: chance a slash slips whatever the timing.</summary>
        public const double ClumsySlipChance = 0.10;

        /// <summary>Paranoid: chance per ring attack of a decoy ring.</summary>
        public const double ParanoidDecoyChance = 0.15;

        /// <summary>Paranoid: how much earlier every tell shows, in seconds.</summary>
        public const double ParanoidTellLeadSeconds = 0.15;

        /// <summary>Ember Blood: share of an attack roll a Perfect parry burns the attacker for.</summary>
        public const double EmberBurnFraction = 0.5;

        /// <summary>Echo Blade: share of a Perfect slash's damage its echo deals.</summary>
        public const double EchoSlashScale = 0.5;

        /// <summary>Multiplier of a Perfect slash in the chain.</summary>
        public const double ChainCritMultiplier = 2;

        /// <summary>Virtuoso combo: the stronger Perfect slash.</summary>
        public const double VirtuosoCritMultiplier = 2.5;

        /// <summary>Stubborn switches on under this share of max HP.</summary>
        public const double StubbornBelowHp = 0.65;

        /// <summary>Last Stand switches on under this share of max HP.</summary>
        public const double LastStandBelowHp = 0.25;

        /// <summary>Berserker switches on under this share of max HP.</summary>
        public const double BerserkerBelowHp = 0.5;

        /// <summary>Hypochondriac: a health potion drinks itself under this share of max HP.</summary>
        public const double HypochondriacBelowHp = 0.30;

        /// <summary>Late Bloomer and Early Riser change on this floor.</summary>
        public const int LateFloorsFrom = 7;

        /// <summary>Glutton: most potions of each kind carried.</summary>
        public const int GluttonPotionCap = 3;

        /// <summary>Glutton: gold per floor for each potion past the cap (10 * floor).</summary>
        public const int GluttonPotionGoldPerFloor = 10;

        /// <summary>Teetotaler: gold per floor for each rage potion found (12 * floor).</summary>
        public const int TeetotalerPotionGoldPerFloor = 12;

        // The later genes (51-60).

        /// <summary>Thick Skull: share of the first blow of a fight that gets through.</summary>
        public const double ThickSkullFirstBlowScale = 0.5;

        /// <summary>Grudge: multiplier of the slash after a blow lands on the hero.</summary>
        public const double GrudgeSlashScale = 2;

        /// <summary>Blood Feud combo: the stronger grudge slash.</summary>
        public const double BloodFeudSlashScale = 3;

        /// <summary>Hiccups: every this-many-th slash is lost.</summary>
        public const int HiccupEverySlashes = 4;

        /// <summary>Stage Fright: the Perfect window against bosses and elites.</summary>
        public const double StageFrightPerfectScale = 0.7;

        /// <summary>Sleepwalker: attacks parried for the hero as a fight starts, and slashes lost.</summary>
        public const int SleepwalkParries = 1;

        public const int SleepwalkMisses = 1;

        /// <summary>Dreamwalker combo: the sleepwalk parries two attacks.</summary>
        public const int DreamwalkerParries = 2;

        /// <summary>Pacifist: hero turns at the start of a fight whose slashes deal nothing, and the Focus a fight starts with.</summary>
        public const int PacifistQuietTurns = 1;

        public const int PacifistOpeningFocus = 2;

        /// <summary>Saint combo: fights start with this much Focus, enough for any class's ability.</summary>
        public const int SaintOpeningFocus = 9;

        /// <summary>Night Owl: damage on even and on odd floors.</summary>
        public const double NightOwlEvenFloorsScale = 1.25;

        public const double NightOwlOddFloorsScale = 0.85;

        /// <summary>Fanged: share of max HP every kill heals.</summary>
        public const double FangedKillHealFraction = 0.08;

        /// <summary>Gambler: a kill's gold is tossed: double this often, a quarter otherwise.</summary>
        public const int GamblerDoublePercent = 50;

        public const double GamblerWinScale = 2;

        public const double GamblerLoseScale = 0.25;

        /// <summary>High Roller combo: the better toss.</summary>
        public const int HighRollerDoublePercent = 65;

        /// <summary>Loudmouth: multiplies the chance that the fourth slot holds an elite.</summary>
        public const double LoudmouthEliteScale = 2;
    }
}
