using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>"They get stronger and stronger", bounded: might never trivialises the den or the economy.</summary>
    public sealed class LivingFamilyBalanceTests
    {
        [Test]
        public void Might_at_its_cap_helps_but_keeps_every_boss_a_real_fight()
        {
            var halfBare = FamilyReport.HalfManor(0, 300).Beats(BossId.Hexmother);
            var halfCap = FamilyReport.HalfManor(FamilyTuning.MightCap, 300).Beats(BossId.Hexmother);
            var late = FamilyReport.Late(FamilyTuning.MightCap, 300);
            var lateBare = FamilyReport.Late(0, 300);
            TestContext.WriteLine($"Hexmother {halfBare:P0} -> {halfCap:P0}; Shade Knight {lateBare.Beats(BossId.ShadeKnight):P0} -> {late.Beats(BossId.ShadeKnight):P0}; First Keeper {lateBare.Beats(BossId.FirstKeeper):P0} -> {late.Beats(BossId.FirstKeeper):P0}");

            Assert.That(halfCap, Is.GreaterThanOrEqualTo(halfBare - 0.05), "might never makes a fight harder");
            Assert.That(halfCap, Is.LessThan(0.70), "the Hexmother still beats a capped half-manor heir often");
            Assert.That(late.Beats(BossId.ShadeKnight), Is.LessThan(0.68), "Shade Knight");
            // Boss spoils lift the late family's First Keeper by about 10 points (22% to 34% in the bands): 0.38 became 0.48.
            Assert.That(late.Beats(BossId.FirstKeeper), Is.LessThan(0.48), "the First Keeper stays the wall");
        }

        [Test]
        public void A_living_family_grows_stays_housed_and_its_heirs_stay_under_the_cap()
        {
            var sims = FamilyReport.Families(6, 90);
            foreach (var sim in sims)
            {
                var house = sim.Progression.Bloodline;
                Assert.That(house.All.Count, Is.GreaterThan(30), "a long game fills the tree");
                Assert.That(house.LivingBlood, Is.InRange(1, FamilyTuning.HouseRoom + 1));
                Assert.That(sim.Runs.All(r => r.Might <= FamilyTuning.MightCap), Is.True);
                Assert.That(sim.Runs.All(r => r.Living > 0), Is.True, "the house never dies out");
                Assert.That(house.All.All(p => p.IsBlood || p.Descents == 0), Is.True, "no one who married in ever went down");
            }

            double meanMight = sims.Average(s => s.Runs.Average(r => r.Might));
            TestContext.WriteLine($"mean might {meanMight:F1}%");
            Assert.That(meanMight, Is.InRange(2, FamilyTuning.MightCap));
        }

        [Test, Explicit("Prints the tables for docs/BALANCE.md")]
        public void Print_the_living_family_tables()
        {
            TestContext.Progress.WriteLine(FamilyReport.Markdown(400, 12, 120));
        }
    }
}
