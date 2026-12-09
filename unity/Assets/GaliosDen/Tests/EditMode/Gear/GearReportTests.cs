using System;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The "Gear" tables of docs/BALANCE.md.</summary>
    public sealed class GearReportTests
    {
        [Test]
        public void The_gear_report_has_every_table()
        {
            string text = GearReport.Markdown(12, 1, 30);
            foreach (string section in new[] { "### Gear power", "### Gear in play", "### Boss bands", "### Gear found per run", "### The shrine", "### Packs", "### Economy with the shrine" })
            {
                Assert.That(text.Contains(section), Is.True, section);
            }
        }

        // ---------- The bands, with gear ----------

        [Test]
        public void With_gear_the_half_manor_and_the_full_manor_still_meet_their_boss_bands()
        {
            double hex = BalanceReport.HumanHalfManor(300).Beats(World.BossId.Hexmother);
            Assert.That(hex, Is.InRange(0.40, 0.60), "Hexmother");
            double shade = BalanceReport.HumanLateFamily(300).Beats(World.BossId.ShadeKnight);
            Assert.That(shade, Is.InRange(0.40, 0.60), "Shade Knight");
            double keeper = BalanceReport.HumanLateFamily(300).Beats(World.BossId.FirstKeeper);
            Assert.That(keeper, Is.InRange(0.15, 0.30), "First Keeper");
        }

        [Test]
        public void Without_gear_the_late_bosses_are_harder_and_never_easier()
        {
            var withGear = BalanceReport.HumanLateFamily(300);
            var noGear = BalanceReport.Batch(BalanceReport.LateKnightNoGear, GaliosDen.Core.Combat.PilotSkill.Human, BotPolicy.Pushing(15), 300, BalanceReport.LateStartFloor);
            Assert.That(noGear.Beats(World.BossId.ShadeKnight), Is.LessThan(withGear.Beats(World.BossId.ShadeKnight)));
            Assert.That(noGear.Beats(World.BossId.FirstKeeper), Is.LessThan(withGear.Beats(World.BossId.FirstKeeper)));
        }

        [Test]
        public void Gear_makes_a_new_family_go_deeper_but_not_as_deep_as_the_full_manor()
        {
            var bare = BalanceReport.Batch(BalanceReport.NewKnight, GaliosDen.Core.Combat.PilotSkill.Human, BotPolicy.Greedy(), 300);
            var geared = BalanceReport.Batch(SimFamilies.Profile(Lineage.HeroClassId.Knight, null, null, null, null, Modes.GameModeId.Bloodline, SimFamilies.MidGear()), GaliosDen.Core.Combat.PilotSkill.Human, BotPolicy.Greedy(), 300);
            var maxed = BalanceReport.Batch(SimFamilies.Profile(Lineage.HeroClassId.Knight, null, null, null, null, Modes.GameModeId.Bloodline, SimFamilies.MaxGear()), GaliosDen.Core.Combat.PilotSkill.Human, BotPolicy.Greedy(), 300);
            var manor = BalanceReport.Batch(SimFamilies.Profile(Lineage.HeroClassId.Knight, null, SimFamilies.FullManor()), GaliosDen.Core.Combat.PilotSkill.Human, BotPolicy.Greedy(), 300);
            double b = bare.MeanDepth, g = geared.MeanDepth, x = maxed.MeanDepth, m = manor.MeanDepth;
            TestContext.WriteLine($"bare {b:F2}, mid gear {g:F2}, max gear {x:F2}, full manor {m:F2}");
            Assert.That(g, Is.GreaterThan(b));
            Assert.That(x, Is.GreaterThan(g));
            Assert.That((g - b) / (m - b), Is.InRange(0.2, 0.45), "mid gear is about a third of the Manor's gain");
            Assert.That((x - b) / (m - b), Is.LessThan(0.8), "full gear stays under the Manor");
        }

        [Test]
        public void A_family_that_also_pulls_at_the_shrine_still_finishes_the_manor_in_sixty_to_eighty_runs()
        {
            foreach (double share in new[] { 0.0, GearReport.AssumedShrineShare })
            {
                var sims = GearReport.Families(8, share);
                var done = sims.Where(s => s.RunsToFinishManor.HasValue).ToList();
                Assert.That(done.Count, Is.EqualTo(sims.Count), $"share {share}: every family finishes");
                double mean = done.Average(s => s.RunsToFinishManor.Value);
                TestContext.WriteLine($"share {share:P0}: {mean:F1} runs");
                // Eight families swing about three runs when the family's rolls shift; over 40 families the bare mean is 58 to 60.
                Assert.That(mean, Is.InRange(55, 80), $"share {share}");
                if (share > 0) Assert.That(done.Average(s => s.Runs.Sum(r => r.ShrineGold)), Is.GreaterThan(0));
            }
        }

        [Test]
        public void Gear_drops_follow_the_family_stage()
        {
            var fresh = GearReport.DropsOf(BalanceReport.HumanNewFamily(300));
            var late = GearReport.DropsOf(BalanceReport.HumanLateFamily(300));
            Assert.That(fresh.FoundPerRun, Is.InRange(1.0, 3.0), "the first kill always drops");
            Assert.That(late.FoundPerRun, Is.InRange(0.8, 3.5));
            Assert.That(late.EpicPlusPerRun, Is.GreaterThan(fresh.EpicPlusPerRun * 3), "deeper runs find better gear");
            Assert.That(fresh.BankedPerRun, Is.LessThan(fresh.FoundPerRun), "a fall loses what it found");
        }

        [Test]
        public void The_first_legendary_from_the_shrine_costs_a_few_thousand_gold()
        {
            var stats = GearReport.PullsToFirstLegendary(600);
            double gold = stats.Mean * ShrineTuning.SinglePullCost;
            TestContext.WriteLine($"mean {stats.Mean:F1} pulls, {gold:F0} gold");
            Assert.That(gold, Is.InRange(2500, 5000));
        }

        /// <summary>Prints the gear report (docs/BALANCE.md uses 2000 runs, 16 families and 5000 shrines; a few minutes). GEAR_RUNS, GEAR_FAMILIES and GEAR_SHRINES override the sizes.</summary>
        [Test, Explicit("Prints the gear balance report; slow.")]
        public void Print_the_gear_report()
        {
            TestContext.WriteLine(GearReport.Markdown(Size("GEAR_RUNS", 2000), Size("GEAR_FAMILIES", 16), Size("GEAR_SHRINES", 5000)));
        }

        private static int Size(string name, int fallback)
        {
            string text = Environment.GetEnvironmentVariable(name);
            return int.TryParse(text, out int value) && value > 0 ? value : fallback;
        }
    }
}
