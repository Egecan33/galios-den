using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;

namespace GaliosDen.Core.Lineage
{
    /// <summary>One thing that moves a person's Power, and by how much.</summary>
    public readonly struct ScorePart
    {
        public ScorePart(string name, int points)
        {
            Name = name;
            Points = points;
        }

        /// <summary>"Knight", "Thick Skull", "Might": what the game calls it, in English.</summary>
        public string Name { get; }

        public int Points { get; }
    }

    /// <summary>
    /// How good a person is at going down, in one number (unity/DESIGN.md,
    /// "Power and Potential"). <see cref="Power"/> is today's; <see cref="Potential"/>
    /// is the most the same person can still reach.
    /// <para>
    /// A point is one percent of depth: each class, gene, combo and point of
    /// might was played in the game's own run simulator against the same plain
    /// heir on the same seeds (three stages of a house, an average and a good
    /// player), and the table holds how much deeper or shallower it went. So
    /// the number is a rule, not an opinion: the same person always has the
    /// same one, and nothing hidden is in it. The manor, the gear and the
    /// heirlooms are the same for everyone who may go, so they do not count.
    /// </para>
    /// </summary>
    public static class PersonScore
    {
        /// <summary>A plain person of an average class, with no genes and no might.</summary>
        public const int Plain = 50;

        public const int Least = 1;
        public const int Most = 99;

        /// <summary>A point of might is this many points: +8% goes about 9% deeper.</summary>
        private const double PerMight = 1.2;

        /// <summary>Potential looks ahead by the middle of the 3 to 5 years a descent takes.</summary>
        public const int YearsPerDescent = (FamilyTuning.YearsPerDescentMin + FamilyTuning.YearsPerDescentMax) / 2;

        private static readonly Dictionary<HeroClassId, int> Classes = new Dictionary<HeroClassId, int>
        {
            [HeroClassId.Knight] = 5, [HeroClassId.Brute] = 1, [HeroClassId.Duelist] = 0, [HeroClassId.Alchemist] = -3, [HeroClassId.Bard] = -3,
        };

        private static readonly Dictionary<GeneId, int> Genes = new Dictionary<GeneId, int>
        {
            [GeneId.ThickSkull] = 45, [GeneId.Stonehide] = 10, [GeneId.EchoBlade] = 8, [GeneId.Bookworm] = 7, [GeneId.Sleepwalker] = 7,
            [GeneId.Gentle] = 6, [GeneId.Haunted] = 5, [GeneId.GlassCannon] = 4, [GeneId.Lightfoot] = 4, [GeneId.Pacifist] = 4,
            [GeneId.Paranoid] = 4, [GeneId.Sleepy] = 4, [GeneId.EmberBlood] = 3, [GeneId.Fanged] = 3, [GeneId.LateBloomer] = 3,
            [GeneId.Lucky] = 3, [GeneId.EagleEye] = 2, [GeneId.Giant] = 2, [GeneId.Grudge] = 2, [GeneId.Hoarder] = 2,
            [GeneId.Prodigy] = 2, [GeneId.Showboat] = 2, [GeneId.SteadyHands] = 2, [GeneId.BeastFriend] = 1, [GeneId.GhostTouched] = 1,
            [GeneId.HeavyStep] = 1, [GeneId.Hypochondriac] = 1, [GeneId.IronGut] = 1, [GeneId.NightOwl] = 1, [GeneId.PerfectPitch] = 1,
            [GeneId.Stubborn] = 1, [GeneId.Collector] = 0, [GeneId.EarlyRiser] = 0, [GeneId.Gambler] = 0, [GeneId.SilverTongue] = 0,
            [GeneId.Tiny] = 0, [GeneId.Berserker] = -1, [GeneId.Butterfingers] = -1, [GeneId.Loudmouth] = -1, [GeneId.ShakyHands] = -1,
            [GeneId.OldSoul] = -2, [GeneId.Clumsy] = -3, [GeneId.Hothead] = -3, [GeneId.StageFright] = -3, [GeneId.Magpie] = -5,
            [GeneId.Restless] = -5, [GeneId.Hiccups] = -6, [GeneId.Teetotaler] = -6, [GeneId.Glutton] = -8, [GeneId.NightBlind] = -8,
            [GeneId.CursedBlood] = -9, [GeneId.ThinSkinned] = -13,

            // Burdens of the eye, the ear and the hand: the simulator feels none of them, a player does.
            // They cost what their gold says, at the rate of the burdens it does feel.
            [GeneId.Squeamish] = -2, [GeneId.Colorblind] = -3, [GeneId.Daydreamer] = -3, [GeneId.MirrorHanded] = -3, [GeneId.Seasick] = -3,
            [GeneId.Optimist] = -4, [GeneId.ToneDeaf] = -4, [GeneId.Nearsighted] = -6, [GeneId.WordBlind] = -7, [GeneId.TopsyTurvy] = -8,
        };

        /// <summary>What a pair adds beyond its two genes.</summary>
        private static readonly Dictionary<GeneComboId, int> Combos = new Dictionary<GeneComboId, int>
        {
            [GeneComboId.Mountain] = 12, [GeneComboId.Sparrow] = 12, [GeneComboId.Dreamwalker] = 11, [GeneComboId.SecondSight] = 8,
            [GeneComboId.Medium] = 6, [GeneComboId.Virtuoso] = 5, [GeneComboId.TreasureNose] = 3, [GeneComboId.Elder] = 2,
            [GeneComboId.Wildfire] = 2, [GeneComboId.BloodFeud] = 1, [GeneComboId.Scribe] = 1, [GeneComboId.Charmer] = 0,
            [GeneComboId.HighRoller] = 0, [GeneComboId.LastStand] = 0, [GeneComboId.LostInFog] = 0, [GeneComboId.Saint] = 0,
        };

        public static int Of(HeroClassId hero) => Classes[hero];

        public static int Of(GeneId gene) => Genes[gene];

        public static int Of(GeneComboId combo) => Combos[combo];

        public static int OfMight(int might) => (int)Math.Round(PerMight * might, MidpointRounding.AwayFromZero);

        /// <summary>Today's score, <see cref="Least"/> to <see cref="Most"/>.</summary>
        public static int Power(Bloodline bloodline, Heir person) => Shown(Raw(person, Checked(bloodline).MightOf(person)));

        /// <summary>Power before it is kept inside 1 to 99: what the page sorts by, so two people at 99 still have an order.</summary>
        public static int RawPower(Bloodline bloodline, Heir person) => Raw(person, Checked(bloodline).MightOf(person));

        /// <summary>The most Power this person can still reach: see <see cref="Best"/>.</summary>
        public static int Potential(Bloodline bloodline, Heir person) => Shown(Best(bloodline, person).Raw);

        public static int RawPotential(Bloodline bloodline, Heir person) => Best(bloodline, person).Raw;

        /// <summary>How many more seasons the person needs to reach their potential; 0 when they are at their best or only lessons are left.</summary>
        public static int SeasonsToBest(Bloodline bloodline, Heir person) => Best(bloodline, person).Seasons;

        /// <summary>What makes the Power: class, genes, combos, might, in that order. With <see cref="Plain"/> they add up to <see cref="RawPower"/>.</summary>
        public static IReadOnlyList<ScorePart> Parts(Bloodline bloodline, Heir person)
        {
            int might = Checked(bloodline).MightOf(person);
            var parts = new List<ScorePart> { new ScorePart(person.ClassInfo.Name, Of(person.Class)) };
            foreach (var gene in person.Genes) parts.Add(new ScorePart(GeneCatalog.Get(gene).Name, Of(gene)));
            foreach (var combo in person.Combos) parts.Add(new ScorePart(GeneComboCatalog.Get(combo).Name, Of(combo)));
            parts.Add(new ScorePart("Might", OfMight(might)));
            return parts;
        }

        /// <summary>
        /// The best Power still ahead, and the fewest seasons to it: today's, or what one season
        /// per descent makes of it before the person is <see cref="FamilyTuning.LifespanMin"/>, the
        /// first age anybody may die at. A child counts from the age it may go; lessons under way
        /// count as finished. How long this person will really live is never looked at.
        /// </summary>
        private static (int Raw, int Seasons) Best(Bloodline bloodline, Heir person)
        {
            var best = (Raw: RawPower(bloodline, person), Seasons: 0);
            int age = bloodline.AgeOf(person);
            int wait = Math.Max(0, FamilyTuning.ComingOfAge - age);
            int taught = person.Training == TrainingState.Training ? Bloodline.HeadStartFrom(bloodline.TeacherOf(person)) : 0;
            for (int seasons = 0; seasons <= FamilyTuning.VeteranCap; seasons++)
            {
                int years = wait + seasons * YearsPerDescent;
                if (seasons > 0 && age + years >= FamilyTuning.LifespanMin) break;
                int raw = Raw(person, bloodline.MightAhead(person, seasons, years, taught));
                if (raw > best.Raw) best = (raw, seasons);
            }

            return best;
        }

        private static Bloodline Checked(Bloodline bloodline) => bloodline ?? throw new ArgumentNullException(nameof(bloodline));

        private static int Shown(int raw) => Math.Max(Least, Math.Min(Most, raw));

        private static int Raw(Heir person, int might) => Of(person.Class, person.Genes, might);

        /// <summary>The Power, before it is kept inside 1 to 99, of anyone with this class, these genes and this might.</summary>
        public static int Of(HeroClassId hero, IReadOnlyCollection<GeneId> genes, int might)
        {
            int sum = Plain + Of(hero) + OfMight(might);
            foreach (var gene in genes) sum += Of(gene);
            foreach (var combo in GeneComboCatalog.CombosFor(genes)) sum += Of(combo);
            return sum;
        }
    }
}
