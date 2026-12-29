using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>Power and Potential: a rule anyone can add up, true to how deep people really go, and silent about what is hidden.</summary>
    public sealed class PersonScoreTests
    {
        private static Progression House => FamilyScaleLayoutTests.House(16);

        private static IEnumerable<Heir> Blood => House.Bloodline.Living.Where(p => p.IsBlood);

        private static Bloodline Alone(out Heir person, int age, params GeneId[] genes)
        {
            person = new Heir(1, Heir.NoParent, 1, "Aras", HeroClassId.Duelist, genes, Array.Empty<GeneId>(), LineageTestKit.ParentLook);
            var house = Bloodline.Restore(new TestNursery(), "Demir", new[] { person }, 1);
            person.BirthYear = house.Year - age;
            return house;
        }

        private static void Seasoned(Heir person, int seasons) =>
            person.RestoreLife(person.BirthYear, person.Lifespan, null, Heir.NoParent, seasons, seasons, 0, 0, 0, 0);

        [Test]
        public void Every_class_gene_and_combo_has_its_points()
        {
            foreach (var info in HeroClassCatalog.All) Assert.That(() => PersonScore.Of(info.Id), Throws.Nothing, info.Id.ToString());
            foreach (var combo in GeneComboCatalog.All) Assert.That(PersonScore.Of(combo.Id), Is.GreaterThanOrEqualTo(0), combo.Id + ": a pair is never a punishment");
            foreach (var gene in GeneCatalog.All)
            {
                int points = PersonScore.Of(gene.Id);
                if (gene.Kind == GeneKind.Gift) Assert.That(points, Is.GreaterThanOrEqualTo(0), gene.Name + " is a gift");
                if (gene.Kind == GeneKind.Burden) Assert.That(points, Is.LessThan(0), gene.Name + " is a burden");
            }
        }

        [Test]
        public void Power_is_what_the_page_lists_put_on_the_scale()
        {
            foreach (var person in Blood)
            {
                var parts = PersonScore.Parts(House.Bloodline, person);
                int sum = PersonScore.Plain + parts.Sum(p => p.Points);
                Assert.That(PersonScore.RawPower(House.Bloodline, person), Is.EqualTo(sum), person.Name);
                Assert.That(PersonScore.Power(House.Bloodline, person), Is.EqualTo(PersonScore.OnScale(sum)), person.Name);
                Assert.That(parts.Count, Is.EqualTo(2 + person.Genes.Count + person.Combos.Count), person.Name);
            }

            var house = Alone(out var plain, 20);
            Assert.That(PersonScore.RawPower(house, plain), Is.EqualTo(PersonScore.Plain), "a plain person of an average class");
        }

        [Test]
        public void The_scale_keeps_the_order_and_its_ends_are_far()
        {
            Assert.That(PersonScore.OnScale(PersonScore.Middle), Is.EqualTo(50));
            int worst = GeneCatalog.All.Select(g => PersonScore.Of(g.Id)).OrderBy(p => p).Take(4).Sum() + PersonScore.Plain + PersonScore.OfMight(FamilyTuning.MightFloor);
            int perfect = PersonScore.Of(HeroClassId.Knight, new[] { GeneId.ThickSkull, GeneId.Stonehide, GeneId.EchoBlade }, FamilyTuning.MightCap);
            for (int raw = worst; raw <= perfect; raw++) Assert.That(PersonScore.OnScale(raw), Is.GreaterThanOrEqualTo(PersonScore.OnScale(raw - 1)), raw.ToString());
            Assert.That(PersonScore.OnScale(perfect), Is.EqualTo(PersonScore.Most), "the three best genes, the best class and a full veteran");
            Assert.That(PersonScore.OnScale(PersonScore.Of(HeroClassId.Knight, new[] { GeneId.ThickSkull }, 0)), Is.InRange(85, 95), "the best gene alone is not the end of the scale");
            for (int raw = 40; raw < 62; raw++) Assert.That(PersonScore.OnScale(raw), Is.GreaterThan(PersonScore.OnScale(raw - 1)), raw + ": where real people stand, every percent shows");
            Assert.That(PersonScore.OnScale(-500), Is.EqualTo(PersonScore.Least));
            Assert.That(PersonScore.OnScale(500), Is.EqualTo(PersonScore.Most));
        }

        [Test]
        public void In_real_houses_the_numbers_tell_people_apart()
        {
            // Forty houses play eight descents each, and everyone of the blood who is alive then is read.
            var powers = new List<int>();
            var ahead = new List<int>();
            for (ulong seed = 501; seed <= 540; seed++)
            {
                var house = FamilySimulator.Play(seed, PilotSkill.Human, BotPolicy.Greedy(), 8).Progression.Bloodline;
                foreach (var person in house.Living.Where(p => p.IsBlood && house.CheckSend(p) == SendCheck.Ok))
                {
                    powers.Add(PersonScore.Power(house, person));
                    ahead.Add(PersonScore.Potential(house, person) - PersonScore.Power(house, person));
                }
            }

            powers.Sort();
            int low = powers[powers.Count / 10], middle = powers[powers.Count / 2], high = powers[powers.Count * 9 / 10];
            TestContext.WriteLine($"{powers.Count} people: Power {low} to {high}, middle {middle}, best {powers.Last()}; Potential {ahead.Average():0.0} above it");
            Assert.That(high - low, Is.GreaterThanOrEqualTo(20), "the people of a real house differ");
            Assert.That(middle, Is.InRange(30, 50), "someone who has never been down has most of the way ahead");
            Assert.That(powers.Count(p => p >= 90), Is.LessThan(powers.Count / 20), "90 is rare");
            Assert.That(ahead.Average(), Is.GreaterThanOrEqualTo(10), "training and experience show");
        }

        [Test]
        public void The_page_says_what_makes_the_number_in_words()
        {
            var house = Alone(out var person, 20, GeneId.Stonehide, GeneId.Glutton);
            Assert.That(FamilyWords.PowerParts(house, person), Is.EqualTo("Depth against a plain heir: Duelist 0%  ·  Stonehide +10%  ·  Glutton -8%  ·  Might 0%"));
            Assert.That(FamilyWords.PotentialWords(house, person), Is.EqualTo("Potential: lessons at home, then 4 more seasons in the den."));
            person.BirthYear = house.Year - 47;
            Assert.That(FamilyWords.PotentialWords(house, person), Is.EqualTo("Potential: 3 more seasons in the den to their best."), "no years left for both");
            person.BirthYear = house.Year - 20;
            Seasoned(person, 2);
            Assert.That(FamilyWords.PotentialWords(house, person), Is.EqualTo("Potential: 2 more seasons in the den to their best."), "who has been down takes no lessons");
            Seasoned(person, 3);
            Assert.That(FamilyWords.PotentialWords(house, person), Is.EqualTo("Potential: 1 more season in the den to their best."));
            Seasoned(person, 4);
            Assert.That(FamilyWords.PotentialWords(house, person), Is.EqualTo("Potential: at their best now."));
        }

        [TestCase("tr", "Sıradan bir varise göre derinlik: Düellocu %0  ·  Taş Deri +%10  ·  Obur -%8  ·  Kudret %0")]
        [TestCase("it", "Profondità rispetto a un erede comune: Duellante 0%  ·  Pelle di pietra +10%  ·  Ghiottone -8%  ·  Vigore 0%")]
        public void Percents_are_written_the_way_each_language_writes_them(string language, string said)
        {
            var house = Alone(out var person, 20, GeneId.Stonehide, GeneId.Glutton);
            Loc.Reset();
            Loc.Register(Locale.LocInventory.Table(language));
            Loc.Use(language);
            try
            {
                Assert.That(Loc.Translate(FamilyWords.PowerParts(house, person)), Is.EqualTo(said));
            }
            finally
            {
                Loc.Reset();
            }
        }

        [Test]
        public void The_same_person_always_has_the_same_numbers()
        {
            var again = new Progression();
            again.Restore(House.ToSaveData());
            var copy = again.Bloodline;
            foreach (var person in Blood)
            {
                Assert.That(copy.TryGet(person.Id, out var twin), Is.True);
                Assert.That(PersonScore.Power(copy, twin), Is.EqualTo(PersonScore.Power(House.Bloodline, person)), person.Name);
                Assert.That(PersonScore.Potential(copy, twin), Is.EqualTo(PersonScore.Potential(House.Bloodline, person)), person.Name);
            }
        }

        [Test]
        public void More_power_goes_deeper()
        {
            // Sixty people drawn from a seed, any class, genes and might, play the same seeds with the same hands.
            // (The table's own measuring program compared ninety of them at three stages: correlation 0.95.)
            var random = new SeededRandom(7);
            var genes = GeneCatalog.All.Where(g => !g.IsViewOnly).Select(g => g.Id).ToArray();
            var people = new List<(HeroClassId Class, List<GeneId> Genes, int Might, int Power)>();
            for (int n = 0; n < 60; n++)
            {
                var hero = HeroClassCatalog.All[random.Range(0, HeroClassCatalog.All.Count - 1)].Id;
                int want = random.Range(0, 4), might = random.Range(-1, FamilyTuning.MightCap);
                var carried = new List<GeneId>();
                for (int tries = 0; tries < 40 && carried.Count < want; tries++)
                {
                    var gene = genes[random.Range(0, genes.Length - 1)];
                    if (!carried.Contains(gene) && GeneCatalog.CanJoin(gene, carried, true)) carried.Add(gene);
                }

                people.Add((hero, carried, might, PersonScore.Of(hero, carried, might)));
            }

            people = people.OrderByDescending(p => p.Power).ToList();
            double Depth(IEnumerable<(HeroClassId Class, List<GeneId> Genes, int Might, int Power)> group) => group.Average(person => Enumerable.Range(0, 60).Average(i =>
            {
                var profile = new HeroProfileBuilder().ForMode(GameModeId.Bloodline).WithClass(person.Class).WithGenes(person.Genes).WithMight(person.Might).WithManor(SimFamilies.HalfManor()).WithGear(SimFamilies.EarlyGear()).Build();
                return RunSimulator.Simulate(new RunSetup(profile, (ulong)(4000 + i)), PilotSkill.Human, BotPolicy.Greedy(), (ulong)(50 + i)).DeepestCleared;
            }));

            double strong = Depth(people.Take(20)), middle = Depth(people.Skip(20).Take(20)), weak = Depth(people.Skip(40));
            TestContext.WriteLine($"strongest third {strong:0.00} floors, middle {middle:0.00}, weakest {weak:0.00}");
            Assert.That(strong, Is.GreaterThan(middle));
            Assert.That(middle, Is.GreaterThan(weak));
            Assert.That(strong, Is.GreaterThan(weak * 1.1), "a higher number is worth more floors");
        }

        [Test]
        public void Potential_is_power_with_the_lessons_and_the_seasons_still_ahead()
        {
            var house = Alone(out var person, 20);
            Assert.That(PersonScore.RawPotential(house, person), Is.EqualTo(PersonScore.Plain + PersonScore.OfMight(FamilyTuning.VeteranCap + FamilyTuning.TaughtMightCap)));
            Assert.That(PersonScore.LessonsToBest(house, person), Is.True, "who was never down can still be taught");
            Assert.That(PersonScore.Potential(house, person) - PersonScore.Power(house, person), Is.GreaterThanOrEqualTo(12), "and it is a real step up");
            Assert.That(PersonScore.SeasonsToBest(house, person), Is.EqualTo(FamilyTuning.VeteranCap));
            Seasoned(person, 1);
            Assert.That(PersonScore.RawPotential(house, person), Is.EqualTo(PersonScore.Plain + PersonScore.OfMight(FamilyTuning.VeteranCap)), "the first descent ends the time for lessons");
            Assert.That(PersonScore.LessonsToBest(house, person), Is.False);
            Seasoned(person, FamilyTuning.VeteranCap);
            Assert.That(PersonScore.Potential(house, person), Is.EqualTo(PersonScore.Power(house, person)), "a full veteran is at their best");
            Assert.That(PersonScore.SeasonsToBest(house, person), Is.Zero);
        }

        [Test]
        public void Great_age_leaves_less_ahead()
        {
            var house = Alone(out var person, 47);
            int late = PersonScore.Potential(house, person);
            person.BirthYear = house.Year - 58;
            int old = PersonScore.Potential(house, person);
            Assert.That(old, Is.EqualTo(PersonScore.Power(house, person)), "nobody that old gets better");
            person.BirthYear = house.Year - 20;
            int young = PersonScore.Potential(house, person);
            Assert.That(young, Is.GreaterThan(late));
            Assert.That(late, Is.GreaterThan(old));
        }

        [Test]
        public void Lessons_under_way_count_for_what_they_will_teach()
        {
            var house = Alone(out var pupil, 12);
            var teacher = new Heir(2, 1, 2, "Selin", HeroClassId.Knight, Array.Empty<GeneId>(), Array.Empty<GeneId>(), LineageTestKit.ParentLook);
            Seasoned(teacher, 4);
            house = Bloodline.Restore(new TestNursery(), "Demir", new[] { pupil, teacher }, 2);
            teacher.BirthYear = house.Year - 40;
            pupil.BirthYear = house.Year - 12;
            int before = PersonScore.RawPotential(house, pupil);
            pupil.Training = TrainingState.CutShort;
            int never = PersonScore.RawPotential(house, pupil);
            pupil.TeacherId = teacher.Id;
            pupil.Training = TrainingState.Training;
            Assert.That(PersonScore.RawPotential(house, pupil), Is.EqualTo(PersonScore.Plain + PersonScore.OfMight(FamilyTuning.VeteranCap + Bloodline.HeadStartFrom(teacher))));
            Assert.That(PersonScore.RawPotential(house, pupil), Is.EqualTo(before), "a good teacher keeps the promise");
            Assert.That(FamilyWords.PotentialWords(house, pupil), Is.EqualTo("Potential: lessons at home, then 4 more seasons in the den."));
            Assert.That(PersonScore.RawPotential(house, pupil), Is.GreaterThan(never), "lessons cut short are not had again");
            Seasoned(teacher, 1);
            teacher.BirthYear = house.Year - 40;
            Assert.That(PersonScore.RawPotential(house, pupil), Is.InRange(never + 1, before - 1), "a green teacher teaches less");
        }

        [Test]
        public void Nobody_is_better_today_than_they_can_be()
        {
            foreach (var person in Blood)
            {
                Assert.That(PersonScore.RawPotential(House.Bloodline, person), Is.GreaterThanOrEqualTo(PersonScore.RawPower(House.Bloodline, person)), person.Name);
            }
        }

        [Test]
        public void The_numbers_say_nothing_about_how_long_someone_will_live()
        {
            var house = Alone(out var person, 45);
            person.Lifespan = 61;
            var early = (PersonScore.Power(house, person), PersonScore.Potential(house, person), PersonScore.SeasonsToBest(house, person));
            person.Lifespan = 88;
            Assert.That((PersonScore.Power(house, person), PersonScore.Potential(house, person), PersonScore.SeasonsToBest(house, person)), Is.EqualTo(early));
        }
    }
}
