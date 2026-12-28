using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The deep-floor targets (unity/DESIGN.md, "The family's legacy"; docs/BALANCE.md,
    /// "Depth and the wall"), measured on descents from floor 1 that never leave, with
    /// fixed seeds: a fresh house falls on floors 2 to 4, a half-built house gets about
    /// two thirds of the way, a maxed house beats the First Keeper in a clear majority
    /// of descents for the average player and almost always for a good one, and the
    /// Pact and the curses still beat a maxed house.
    /// </summary>
    public sealed class DepthTargetTests
    {
        private const int Runs = 300;

        private static RunBatch Descend(DepthReport.House house, PilotSkill skill, int runs = Runs) => DepthReport.Descents(house, skill, runs, false);

        private static double Median(RunBatch batch) => batch.Runs.Select(r => r.Floor).OrderBy(f => f).ElementAt(batch.Count / 2);

        private static double Beats(RunBatch batch, BossId boss) => batch.Rate(r => r.Stats.BossesDefeated.Contains(boss));

        private static double Reaches(RunBatch batch, int floor) => batch.Rate(r => r.Floor >= floor);

        [Test]
        public void A_fresh_house_falls_on_floors_2_to_4()
        {
            var fresh = DepthReport.Houses()[0];
            foreach (var (name, skill) in DepthReport.Players)
            {
                double median = Median(Descend(fresh, skill));
                TestContext.WriteLine($"fresh, {name}: median fall floor {median}");
                if (name != "good") Assert.That(median, Is.InRange(2, 4), name);
            }

            Assert.That(Median(Descend(fresh, DepthReport.Steady)), Is.InRange(2, 4), "the average player");
            Assert.That(Beats(Descend(fresh, PilotSkill.Human), BossId.Hexmother), Is.LessThan(0.1), "a fresh house never goes deep, even for a good player");
        }

        [Test]
        public void A_half_built_house_gets_about_two_thirds_of_the_way()
        {
            var half = DepthReport.Houses()[1];
            var average = Descend(half, DepthReport.Steady);
            TestContext.WriteLine($"half, average: reaches floor 9 {Reaches(average, 9):P0}, median fall {Median(average)}, Colossus {Beats(average, BossId.Colossus):P0}, First Keeper {Beats(average, BossId.FirstKeeper):P0}");
            Assert.That(Reaches(average, 9), Is.GreaterThan(0.7), "most average descents reach the Colossus (floor 9 of 15)");
            Assert.That(Median(average), Is.InRange(8, 12), "and fall around two thirds of the way");
            Assert.That(Beats(average, BossId.FirstKeeper), Is.LessThan(0.1), "the end is still out of reach");
        }

        [Test]
        public void A_maxed_house_beats_the_First_Keeper()
        {
            var maxed = DepthReport.Maxed();
            double average = Beats(Descend(maxed, DepthReport.Steady), BossId.FirstKeeper);
            double good = Beats(Descend(maxed, PilotSkill.Human), BossId.FirstKeeper);
            double struggling = Beats(Descend(maxed, PilotSkill.Novice), BossId.FirstKeeper);
            TestContext.WriteLine($"maxed: First Keeper struggling {struggling:P0}, average {average:P0}, good {good:P0}");
            Assert.That(average, Is.GreaterThan(0.6), "a clear majority for the average player");
            Assert.That(good, Is.GreaterThan(0.95), "almost always for a good one");
            Assert.That(struggling, Is.LessThan(0.2), "skill still matters");
        }

        [TestCase(null)]
        [TestCase("en")]
        [TestCase("tr")]
        [TestCase("de")]
        [TestCase("es")]
        [TestCase("it")]
        [TestCase("pt")]
        [TestCase("fr")]
        public void The_developer_house_opens_on_an_heir_who_beats_the_First_Keeper(string language)
        {
            // What the owner meets with ?dev=1 (the house's names follow the device's language, so its people do too):
            // the opening heir, at full might, without burdens or quirks, the most gifted of those.
            var opening = DepthReport.Opening(language);
            double average = Beats(Descend(opening, DepthReport.Steady), BossId.FirstKeeper);
            double good = Beats(Descend(opening, PilotSkill.Human), BossId.FirstKeeper);
            var dev = GaliosDen.Core.Meta.DevHouse.Build(GaliosDen.Core.Meta.DevHouse.DefaultSeed, language);
            var heir = dev.Bloodline.Current;
            TestContext.WriteLine($"dev opening heir ({language ?? "default"}) {heir.Name}, {heir.Class}, might {dev.Might(heir)}, genes [{string.Join(", ", heir.Genes)}]: First Keeper average {average:P0}, good {good:P0}");
            Assert.That(average, Is.GreaterThan(0.6), "a clear majority for the average player");
            Assert.That(good, Is.GreaterThan(0.95), "almost always for a good one");
        }

        [Test]
        public void The_Pact_and_the_curses_still_beat_a_maxed_house()
        {
            double plain = Beats(Descend(DepthReport.Maxed(), PilotSkill.Human, 200), BossId.FirstKeeper);
            // Whole descents that never leave, on past Ultimate Gabalio on floor 18 (Blight 30 swears Wardens' Wrath).
            // Measured December 2026 (gene-free Knight): First Keeper 100%, Blight 20 67%, Blight 30 0%, every curse 61%.
            double pact20 = Beats(Descend(DepthReport.Maxed(PactRules.Standard(20)), PilotSkill.Human, 200), BossId.FirstKeeper);
            double pact30 = Beats(Descend(DepthReport.Maxed(PactRules.Standard(30)), PilotSkill.Human, 200), BossId.FirstKeeper);
            double cursed = Beats(Descend(DepthReport.Maxed(allCurses: true), PilotSkill.Human, 200), BossId.FirstKeeper);
            TestContext.WriteLine($"maxed, good player: First Keeper {plain:P0}, Blight 20 {pact20:P0}, Blight 30 {pact30:P0}, every curse {cursed:P0}");
            Assert.That(pact20, Is.LessThan(plain * 0.75), "Blight 20 costs the maxed house a third of its wins");
            Assert.That(pact30, Is.LessThan(0.15), "Blight 30 is a wall even for it");
            Assert.That(cursed, Is.LessThan(plain * 0.8), "the curses still cost");
        }
    }
}
