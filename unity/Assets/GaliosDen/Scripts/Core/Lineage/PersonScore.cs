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
    /// It is counted in percent of depth: each class, gene, combo and point of
    /// might was played in the game's own run simulator against the same plain
    /// heir on the same seeds (three stages of a house, an average and a good
    /// player), and the table holds how much deeper or shallower it went. The
    /// sum is then put on a scale of 1 to 99 (<see cref="OnScale"/>) that is
    /// widest where the people of real houses stand. So the number is a rule,
    /// not an opinion: the same person always has the same one, and nothing
    /// hidden is in it. The manor, the gear and the heirlooms are the same for
    /// everyone who may go, so they do not count.
    /// </para>
    /// </summary>
    public static class PersonScore
    {
        /// <summary>The sum of a plain person of an average class, with no genes and no might, before the scale.</summary>
        public const int Plain = 50;

        /// <summary>
        /// The sum that reads 50: half of the way from a newcomer to what the same newcomer can become. Of 6,173 grown
        /// people of the blood in 3,200 simulated houses the middle one stood at 51, one in ten under 44 and one in ten over 58.
        /// </summary>
        public const int Middle = 55;

        /// <summary>How far from <see cref="Middle"/> the scale has used up 63% of what is left to its end.</summary>
        private const double Stretch = 20;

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

        /// <summary>Today's score, <see cref="Least"/> to <see cref="Most"/>: see <see cref="OnScale"/>.</summary>
        public static int Power(Bloodline bloodline, Heir person) => OnScale(RawPower(bloodline, person));

        /// <summary>The sum behind the Power, in percent of depth: what the page sorts by, so two people with the same number still have an order.</summary>
        public static int RawPower(Bloodline bloodline, Heir person) => Raw(person, Checked(bloodline).MightOf(person));

        /// <summary>The most Power this person can still reach: see <see cref="Best"/>.</summary>
        public static int Potential(Bloodline bloodline, Heir person) => OnScale(Best(bloodline, person).Raw);

        public static int RawPotential(Bloodline bloodline, Heir person) => Best(bloodline, person).Raw;

        /// <summary>How many more seasons the person needs to reach their potential; 0 when they are at their best or only lessons are left.</summary>
        public static int SeasonsToBest(Bloodline bloodline, Heir person) => Best(bloodline, person).Seasons;

        /// <summary>Whether lessons at home, under way or still to be had, are part of the potential.</summary>
        public static bool LessonsToBest(Bloodline bloodline, Heir person) => Best(bloodline, person).Lessons;

        /// <summary>What makes the Power, in percent of depth: class, genes, combos, might, in that order. With <see cref="Plain"/> they add up to <see cref="RawPower"/>.</summary>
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
        /// The best Power still ahead and the shortest way to it: today's, or what lessons at home and one season per
        /// descent make of it before the person is <see cref="FamilyTuning.LifespanMin"/>, the first age anybody may
        /// die at. A child counts from the age it may go. Someone who was never down and never taught can still have
        /// the lessons of a good teacher; lessons under way teach what their teacher knows. Both take their years.
        /// How long this person will really live is never looked at.
        /// </summary>
        private static (int Raw, int Seasons, bool Lessons) Best(Bloodline bloodline, Heir person)
        {
            var best = (Raw: RawPower(bloodline, person), Seasons: 0, Lessons: false);
            int age = bloodline.AgeOf(person);
            bool learning = person.Training == TrainingState.Training;
            bool mayLearn = person.Training == TrainingState.None && person.Descents == 0;
            if (!learning) Ahead(0, 0);
            if (learning) Ahead(Bloodline.HeadStartFrom(bloodline.TeacherOf(person)), FamilyTuning.TrainingSteps - person.TrainingDone);
            else if (mayLearn) Ahead(FamilyTuning.TaughtMightCap, FamilyTuning.TrainingSteps);
            return best;

            void Ahead(int taught, int steps)
            {
                int taughtAt = steps > 0 ? Math.Max(age, FamilyTuning.PupilAge) + steps * YearsPerDescent : age;
                int ready = Math.Max(FamilyTuning.ComingOfAge, taughtAt);
                for (int seasons = 0; seasons <= FamilyTuning.VeteranCap; seasons++)
                {
                    int then = ready + seasons * YearsPerDescent;
                    if (then > age && then >= FamilyTuning.LifespanMin) break;
                    int raw = Raw(person, bloodline.MightAhead(person, seasons, then - age, taught));
                    if (raw > best.Raw) best = (raw, seasons, taught > 0);
                }
            }
        }

        private static Bloodline Checked(Bloodline bloodline) => bloodline ?? throw new ArgumentNullException(nameof(bloodline));

        /// <summary>
        /// The number the page shows for a sum. It rises with every percent, fastest around <see cref="Middle"/>, and
        /// flattens towards both ends, so no gene or pair runs into 99 and people of one house do not all look alike.
        /// </summary>
        public static int OnScale(int raw)
        {
            double left = 50 * Math.Exp(-Math.Abs(raw - Middle) / Stretch);
            return Math.Max(Least, Math.Min(Most, (int)Math.Round(raw < Middle ? left : 100 - left, MidpointRounding.AwayFromZero)));
        }

        private static int Raw(Heir person, int might) => Of(person.Class, person.Genes, might);

        /// <summary>The sum behind the Power of anyone with this class, these genes and this might.</summary>
        public static int Of(HeroClassId hero, IReadOnlyCollection<GeneId> genes, int might)
        {
            int sum = Plain + Of(hero) + OfMight(might);
            foreach (var gene in genes) sum += Of(gene);
            foreach (var combo in GeneComboCatalog.CombosFor(genes)) sum += Of(combo);
            return sum;
        }
    }
}
