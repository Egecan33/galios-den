using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>Prints docs/BALANCE.md's "Depth and the wall" tables (picked by name only).</summary>
    public sealed class DepthReportTests
    {
        [Test, Explicit("prints the depth tables")]
        public void Print_the_depth_report()
        {
            int runs = int.TryParse(System.Environment.GetEnvironmentVariable("DEPTH_RUNS"), out int n) ? n : 300;
            TestContext.WriteLine(DepthReport.Markdown(runs));
        }

        [Test, Explicit("sweeps pilots between Novice and Human")]
        public void Sweep_the_pilots()
        {
            int runs = int.TryParse(System.Environment.GetEnvironmentVariable("DEPTH_RUNS"), out int n) ? n : 200;
            var maxed = DepthReport.Houses()[2];
            for (int k = 0; k <= 6; k++)
            {
                double t = k / 6.0;
                var skill = new GaliosDen.Core.Combat.PilotSkill(0.09 + (0.045 - 0.09) * t, 0.15 + (0.06 - 0.15) * t, 4.5 + 2 * t);
                var b = DepthReport.Descents(maxed, skill, runs, false);
                double mean = 0;
                int keeper = 0;
                foreach (var r in b.Runs)
                {
                    mean += r.DeepestCleared;
                    if (r.Stats.BeatFirstKeeper) keeper++;
                }

                TestContext.WriteLine($"t={t:0.00} noise {skill.TimingNoise:0.000} mistakes {skill.MistakeChance:0.000} taps {skill.TapsPerSecond:0.0}: mean {mean / runs:0.0}, keeper {100.0 * keeper / runs:0}%");
            }
        }

        [Test, Explicit("prints the descents to finish the Manor and the legacy")]
        public void Print_the_pace()
        {
            int families = int.TryParse(System.Environment.GetEnvironmentVariable("DEPTH_RUNS"), out int n) ? n : 8;
            foreach (var (name, skill) in new[] { ("good", GaliosDen.Core.Combat.PilotSkill.Human), ("average", DepthReport.Steady) })
            {
                var sims = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(1, families),
                    f => FamilySimulator.Play((ulong)f, skill, BotPolicy.Sensible(), 260, false, GearReport.AssumedShrineShare)));
                foreach (var sim in sims)
                {
                    TestContext.WriteLine($"{name}: manor {sim.RunsToFinishManor?.ToString() ?? "-"}, legacy {sim.RunsToFinishLegacy?.ToString() ?? "-"}, steps at 65 {sim.Runs[64].LegacySteps}, at 100 {sim.Runs[99].LegacySteps}, earned {sim.Progression.LegacyEarned}, deepest {sim.Progression.DeepestFloor}, feats {sim.Progression.Feats.Earned.Count}");
                }
            }
        }

        [Test, Explicit("prints the maxed house against the Pact")]
        public void Print_the_pact_ladder()
        {
            foreach (int blight in new[] { 0, 10, 20, 30, 40, 50 })
            {
                var maxed = DepthReport.Descents(DepthReport.Maxed(GaliosDen.Core.Meta.PactRules.Standard(blight)), GaliosDen.Core.Combat.PilotSkill.Human, 150, false, BotPolicy.Pushing(15));
                var late = GaliosDen.Core.Simulation.PactReport.Late(blight, GaliosDen.Core.Combat.PilotSkill.Human, 150);
                TestContext.WriteLine($"blight {blight}: maxed good keeper {maxed.Rate(r => r.Stats.BeatFirstKeeper):P0}; late family {late.Rate(r => r.Stats.BeatFirstKeeper):P0}");
            }
        }

        [Test, Explicit("prints each pact condition at rank 1 against none on the endgame family")]
        public void Print_the_conditions()
        {
            var none = GaliosDen.Core.Simulation.PactReport.Late(new GaliosDen.Core.Meta.Pact(), GaliosDen.Core.Combat.PilotSkill.Human, 300);
            TestContext.WriteLine($"none: FK {none.Rate(r => r.Stats.BeatFirstKeeper):P1} SK {none.Rate(r => r.Stats.BossesDefeated.Contains(GaliosDen.Core.World.BossId.ShadeKnight)):P1} depth {none.MeanDepth:F2} esc {none.Rate(r => r.Escaped):P1} gold {none.MeanGold:F0}");
            foreach (var c in GaliosDen.Core.Meta.PactCatalog.All)
            {
                var b = GaliosDen.Core.Simulation.PactReport.Late(new GaliosDen.Core.Meta.Pact().With(c.Id, 1), GaliosDen.Core.Combat.PilotSkill.Human, 300);
                TestContext.WriteLine($"{c.Name} 1: FK {b.Rate(r => r.Stats.BeatFirstKeeper):P1} SK {b.Rate(r => r.Stats.BossesDefeated.Contains(GaliosDen.Core.World.BossId.ShadeKnight)):P1} depth {b.MeanDepth:F2} esc {b.Rate(r => r.Escaped):P1} gold {b.MeanGold:F0}");
            }
        }
    }
}
