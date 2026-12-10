using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The economy targets (docs/BALANCE.md, "Economy ledger"), measured over the
    /// first 30 descents of 20 seeded families for a weak, an average and a strong player.
    /// </summary>
    public sealed class EconomyLedgerTests
    {
        private const int Families = 20;

        private static readonly Dictionary<string, EconomyLedger> Cache = new Dictionary<string, EconomyLedger>();

        private static EconomyLedger Ledger(LedgerPlayer player)
        {
            if (!Cache.TryGetValue(player.Name, out var ledger))
            {
                ledger = EconomyLedger.Play(player, Families, EconomyLedger.EarlyDescents);
                Cache[player.Name] = ledger;
            }

            return ledger;
        }

        private static IEnumerable<FamilyRunLog> Early(EconomyLedger ledger) => ledger.Families.SelectMany(f => f.Runs);

        [Test]
        public void A_new_player_takes_an_item_home_from_the_first_descent()
        {
            foreach (var player in LedgerPlayer.All)
            {
                Assert.That(Ledger(player).FirstDescentItemShare, Is.AtLeast(0.9), player.Name);
            }
        }

        [Test]
        public void A_player_who_dies_early_still_banks_about_an_item_a_descent()
        {
            double perDescent = Early(Ledger(LedgerPlayer.Weak)).Average(r => r.GearBanked);
            TestContext.WriteLine($"weak: {perDescent:F2} items a descent");
            Assert.That(perDescent, Is.InRange(0.8, 1.6));
            Assert.That(Early(Ledger(LedgerPlayer.Average)).Average(r => r.GearBanked), Is.InRange(1.8, 3.5), "deeper runs bring two or three");
        }

        [Test]
        public void The_first_rare_comes_early_the_first_epic_later_and_legendaries_stay_rare()
        {
            var average = Ledger(LedgerPlayer.Average);
            double rare = average.MedianFirst(GearRarity.Rare, 200), epic = average.MedianFirst(GearRarity.Epic, 200);
            TestContext.WriteLine($"average: first Rare {rare}, first Epic {epic}, Legendary by 30 {average.ShareWith(GearRarity.Legendary, 30):P0}");
            Assert.That(rare, Is.InRange(2, 8));
            // The legacy's first steps (Vigor and Edge within the first three descents) take a new family deeper
            // sooner: the first Epic came at descent 9 before the deep-floor pass and comes at 6 now.
            Assert.That(epic, Is.InRange(5, 20));
            // 20 families move this by a family or two (0.05 each) when the family's rolls shift; over 100 families Strong is 0.34.
            foreach (var player in LedgerPlayer.All)
            {
                Assert.That(Ledger(player).ShareWith(GearRarity.Legendary, 30), Is.AtMost(0.45),player.Name + ": a Legendary in the first 30 descents is a rare event");
            }
        }

        [Test]
        public void There_is_something_to_buy_at_almost_every_return()
        {
            foreach (var player in new[] { LedgerPlayer.Average, LedgerPlayer.Strong })
            {
                double longest = Ledger(player).LongestDeadStretch(EconomyLedger.EarlyDescents);
                TestContext.WriteLine($"{player.Name}: longest stretch with nothing bought {longest:F1}");
                Assert.That(longest, Is.AtMost(3), player.Name);
            }

            // The novice of the simulator never gets better hands, so its stretches are longer; they were 18 descents before the retune.
            Assert.That(Ledger(LedgerPlayer.Weak).LongestDeadStretch(EconomyLedger.EarlyDescents), Is.AtMost(10));
        }

        [Test]
        public void Shards_pay_for_about_a_level_every_descent_or_two()
        {
            foreach (var player in new[] { LedgerPlayer.Average, LedgerPlayer.Strong })
            {
                double levels = Early(Ledger(player)).Average(r => r.LevelsGained);
                TestContext.WriteLine($"{player.Name}: {levels:F2} levels a descent");
                Assert.That(levels, Is.InRange(0.5, 1.2), player.Name);
            }
        }

        [Test]
        public void Repairs_cost_a_small_share_of_what_a_run_brings()
        {
            foreach (var player in LedgerPlayer.All)
            {
                var runs = Early(Ledger(player)).ToList();
                double share = runs.Sum(r => r.RepairGold) / (double)Math.Max(1, runs.Sum(r => r.RunGold));
                TestContext.WriteLine($"{player.Name}: repairs take {share:P0} of run gold");
                Assert.That(share, Is.AtMost(player.Name == LedgerPlayer.Weak.Name ? 0.35 : 0.12), player.Name);
            }
        }

        [Test]
        public void Every_den_event_prize_is_a_visible_share_of_its_floor()
        {
            var yield = EconomyLedger.FloorYield(30);
            int[] prizes = { 15, DenEventTuning.PerfectsGoldPerFloor, 25, 30, 40, DenEventTuning.VowGoldPerFloor, DenEventTuning.UntouchedGoldPerFloor, DenEventTuning.BowlGoldPerFloor };
            for (int floor = DenEventTuning.FirstFloor; floor <= 15; floor++)
            {
                if (Rules.Balance.IsBossFloor(floor) || double.IsNaN(yield[floor])) continue;
                foreach (int n in prizes)
                {
                    double share = DenEventTuning.Gold(n, floor) / yield[floor];
                    Assert.That(share, Is.AtLeast(0.08), $"a {n} * floor prize on floor {floor} pays {DenEventTuning.Gold(n, floor)} of {yield[floor]:F0}");
                }
            }
        }

        [Test]
        public void The_first_shiny_comes_around_descent_ten_to_twenty()
        {
            foreach (var player in new[] { LedgerPlayer.Average, LedgerPlayer.Strong })
            {
                double median = Ledger(player).MedianFirstShiny(EconomyLedger.EarlyDescents);
                Assert.That(median, Is.InRange(8, 22), player.Name);
            }
        }
    }
}
