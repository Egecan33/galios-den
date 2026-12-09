using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The economy guard: the live side is a small top-up, never a second
    /// income, and nothing it gives can be turned into unbounded gold.
    /// </summary>
    public sealed class LiveEconomyTests
    {
        /// <summary>Upper bound on what the live side may add to a daily player's month of gold and of shards.</summary>
        public const double MaxUplift = 0.20;

        [Test]
        public void A_daily_player_who_claims_everything_earns_at_most_a_fifth_more_gold_and_shards()
        {
            var months = new[] { 1UL, 2UL, 3UL }.Select(seed => LiveEconomy.Month(seed)).ToList();
            foreach (var m in months)
            {
                TestContext.WriteLine($"runs {m.Runs}, run gold {m.RunGold}, live gold {m.LiveGold} + item gold {m.LiveItemGold} ({m.GoldUplift:P1}), run shards {m.RunShards}, live shards {m.LiveShards} ({m.ShardUplift:P1}), Sigils {m.Sigils}, rank {m.Rank}, deeds {m.DeedsClaimed}, gifts {m.GiftsClaimed}");
                Assert.That(m.GiftsClaimed, Is.EqualTo(m.Days), "a gift every day");
                Assert.That(m.DeedsClaimed, Is.GreaterThan(m.Days), "deeds were really played for");
            }

            double gold = months.Average(m => m.GoldUplift);
            double shards = months.Average(m => m.ShardUplift);
            TestContext.WriteLine($"Mean uplift: gold {gold:P1}, shards {shards:P1}");
            Assert.That(gold, Is.LessThanOrEqualTo(MaxUplift));
            Assert.That(shards, Is.LessThanOrEqualTo(MaxUplift));
            Assert.That(gold, Is.GreaterThan(0.02), "the top-up is still sweet");
        }

        [Test]
        public void No_day_can_pay_more_than_the_caps_however_much_is_claimed()
        {
            var family = LiveCoreTests.Family();
            int wallet = family.Wallet;
            for (int i = 0; i < 1000; i++)
            {
                Rewards.Grant(family, Reward.Gold(100), RewardSource.WeeklyDeed);
                Rewards.Grant(family, Reward.Shards(10), RewardSource.Hearth);
            }

            Assert.That(family.Wallet - wallet, Is.EqualTo(RewardCaps.GoldPerDay));
            Assert.That(family.Live.Ledger.Today(RewardKind.Shards, family.Live.Day), Is.EqualTo(RewardCaps.ShardsPerDay));
            Assert.That(RewardCaps.GoldPerDay * 28, Is.LessThan(LiveEconomy.RunsPerDay * 28 * 400 * MaxUplift), "even a month at the cap every day stays a top-up");
        }

        [Test]
        public void Rerolling_and_replaying_never_pay_twice()
        {
            var family = LiveCoreTests.Family();
            family.Live.Refresh();
            for (int i = 0; i < 10; i++) family.Live.Reroll(i % 3);
            Assert.That(family.Live.Deeds.RerollsUsed, Is.EqualTo(DeedBook.FreeRerolls));
            Assert.That(family.Live.Ledger.Lines, Is.Empty, "a reroll pays nothing");

            var deed = family.Live.Deeds.Daily.First(d => d.Info.Metric == DeedMetric.ModeRuns || d.Info.Metric != DeedMetric.Repairs);
            deed.Progress = deed.Info.Target;
            Assert.That(family.Live.Claim(deed), Is.Not.Null);
            for (int i = 0; i < 5; i++) Assert.That(family.Live.Claim(deed), Is.Null);
            Assert.That(family.Live.ClaimHearth(out _), Is.Not.Null);
            for (int i = 0; i < 5; i++) Assert.That(family.Live.ClaimHearth(out _), Is.Null);
        }

        [Test]
        public void Reward_gear_sells_for_little_and_sigils_buy_no_gold()
        {
            // The most a month's reward items could sell for is bounded by the packs of the tracks.
            int bound = 0;
            foreach (var step in RankTrack.All)
            {
                if (step.Reward.Kind == RewardKind.Pack) bound += PackCatalog.Get((PackId)Enum.Parse(typeof(PackId), step.Reward.Id)).ItemCount * GearTuning.SellValue(GearRarity.Legendary, 0, 1);
            }

            Assert.That(bound, Is.LessThan(ManorCatalog.TotalCost() / 4), "selling every rank pack at the best price is a small part of the Manor");
            Assert.That(CosmeticCatalog.All.All(c => c.Price >= 0), Is.True);
            Assert.That(Enum.GetNames(typeof(RewardKind)), Does.Not.Contain("Wallet"));
        }

        [Test]
        public void House_rank_perks_move_the_boss_bands_by_a_few_points_at_most()
        {
            var plain = LiveEconomy.BossBands(1, 400);

            var top = LiveEconomy.BossBands(RankCurve.MaxRank, 400);
            TestContext.WriteLine($"Hexmother {plain.hexmother:P1} -> {top.hexmother:P1}; Shade Knight {plain.shadeKnight:P1} -> {top.shadeKnight:P1}");
            Assert.That(top.hexmother - plain.hexmother, Is.LessThanOrEqualTo(0.05));
            Assert.That(top.shadeKnight - plain.shadeKnight, Is.LessThanOrEqualTo(0.05));
        }
    }
}
