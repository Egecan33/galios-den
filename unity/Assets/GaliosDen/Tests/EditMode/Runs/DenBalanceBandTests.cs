using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// DESIGN's balance bands on a small fixed sample, so a tuning change that
    /// breaks them fails CI. The margins are a little wider than DESIGN's
    /// because a few hundred runs are noisier than the report's thousands;
    /// docs/BALANCE.md holds the full numbers.
    /// </summary>
    public sealed class DenBalanceBandTests
    {
        private const int Runs = 200;

        private static RunBatch _novice;
        private static RunBatch _human;

        private static RunBatch Novice => _novice ?? (_novice = BalanceReport.NoviceNewFamily(Runs));

        private static RunBatch Human => _human ?? (_human = BalanceReport.HumanNewFamily(Runs, true));

        [Test]
        public void A_novice_usually_clears_the_first_floor_and_rarely_beats_galio()
        {
            TestContext.WriteLine($"novice: clears floor 1 {Novice.ClearsFirstFloor:P0}, beats Galio {Novice.Beats(BossId.Galio):P0}");
            Assert.That(Novice.ClearsFirstFloor, Is.GreaterThanOrEqualTo(0.72));
            Assert.That(Novice.Beats(BossId.Galio), Is.LessThanOrEqualTo(0.25));
        }

        [Test]
        public void A_human_clears_the_first_floor_and_beats_galio_about_half_the_time()
        {
            TestContext.WriteLine($"human: clears floor 1 {Human.ClearsFirstFloor:P0}, beats Galio {Human.Beats(BossId.Galio):P0}");
            Assert.That(Human.ClearsFirstFloor, Is.GreaterThanOrEqualTo(0.93));
            Assert.That(Human.Beats(BossId.Galio), Is.InRange(0.42, 0.68));
        }

        [Test]
        public void A_half_built_manor_beats_the_hexmother_about_half_the_time()
        {
            var half = BalanceReport.HumanHalfManor(Runs);
            TestContext.WriteLine($"half manor: beats the Hexmother {half.Beats(BossId.Hexmother):P0}");
            Assert.That(half.Beats(BossId.Hexmother), Is.InRange(0.37, 0.63));
        }

        [Test]
        public void A_full_manor_beats_the_shade_knight_about_half_the_time_and_the_first_keeper_sometimes()
        {
            var late = BalanceReport.HumanLateFamily(Runs);
            TestContext.WriteLine($"full manor: beats the Shade Knight {late.Beats(BossId.ShadeKnight):P0}, the First Keeper {late.Beats(BossId.FirstKeeper):P0}");
            Assert.That(late.Beats(BossId.ShadeKnight), Is.InRange(0.37, 0.63));
            // Boss spoils (the Shade Knight's +8 attack and half heal) lift the First Keeper from about 22% to 34%.
            Assert.That(late.Beats(BossId.FirstKeeper), Is.InRange(0.22, 0.44));
        }

        [Test]
        public void A_perfect_player_beats_every_boss()
        {
            var perfect = BalanceReport.PerfectNewFamily(60);
            foreach (BossId boss in new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight, BossId.FirstKeeper })
            {
                Assert.That(perfect.Beats(boss), Is.GreaterThanOrEqualTo(0.95), boss.ToString());
            }
        }

        [Test]
        public void Common_fights_take_two_to_four_exchanges_and_boss_fights_six_to_ten()
        {
            var won = Human.Won.ToList();
            double common = won.Where(e => !e.IsBoss).Average(e => e.Exchanges);
            double boss = won.Where(e => e.IsBoss).Average(e => e.Exchanges);
            TestContext.WriteLine($"exchanges: common {common:F2}, boss {boss:F2}");
            Assert.That(common, Is.InRange(2.0, 4.0));
            Assert.That(boss, Is.InRange(6.0, 10.0));
        }

        [Test]
        public void A_human_run_lasts_four_to_eight_minutes()
        {
            TestContext.WriteLine($"minutes per run: {Human.MeanMinutes:F1}");
            Assert.That(Human.MeanMinutes, Is.InRange(4.0, 8.0));
        }

        [Test]
        public void Every_class_goes_about_as_deep_as_the_knight()
        {
            var depth = HeroClassCatalog.All.ToDictionary(c => c.Id,
                c => BalanceReport.Batch(SimFamilies.Profile(c.Id), PilotSkill.Human, BotPolicy.Greedy(), Runs).MeanDepth);
            double knight = depth[HeroClassId.Knight];
            foreach (var pair in depth)
            {
                TestContext.WriteLine($"{pair.Key}: mean depth {pair.Value:F2} ({pair.Value / knight - 1:+0%;-0%})");
                Assert.That(pair.Value / knight, Is.InRange(0.85, 1.15), pair.Key.ToString());
            }
        }
    }
}
