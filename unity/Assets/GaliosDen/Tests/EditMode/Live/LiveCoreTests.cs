using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The clock, the reward door and its ledger, Sigils, House Rank and the wardrobe.</summary>
    public sealed class LiveCoreTests
    {
        internal static Progression Family(int year = 2026, int month = 12, int day = 9, ulong seed = 5)
        {
            var family = Progression.NewGame(new SeededRandom(seed));
            family.Clock = FixedClock.On(year, month, day);
            return family;
        }

        // Time

        [Test]
        public void Days_weeks_and_seasons_count_from_one_monday()
        {
            Assert.That(LiveCalendar.DayIndex(new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc)), Is.EqualTo(0));
            Assert.That(LiveCalendar.DayIndex(new DateTime(2026, 1, 5, 23, 59, 59, DateTimeKind.Utc)), Is.EqualTo(0));
            Assert.That(LiveCalendar.DayIndex(new DateTime(2026, 1, 4, 23, 0, 0, DateTimeKind.Utc)), Is.EqualTo(-1));
            Assert.That(LiveCalendar.WeekOf(6), Is.EqualTo(0));
            Assert.That(LiveCalendar.WeekOf(7), Is.EqualTo(1));
            Assert.That(LiveCalendar.WeekOf(-1), Is.EqualTo(-1));
            Assert.That(LiveCalendar.SeasonOf(27), Is.EqualTo(0));
            Assert.That(LiveCalendar.SeasonOf(28), Is.EqualTo(1));
            Assert.That(LiveCalendar.DayOfWeek(LiveCalendar.DayIndex(new DateTime(2026, 12, 7, 5, 0, 0, DateTimeKind.Utc))), Is.EqualTo(0), "7 Dec 2026 is a Monday");
            Assert.That(LiveCalendar.DateKey(LiveCalendar.DayIndex(new DateTime(2026, 12, 9, 5, 0, 0, DateTimeKind.Utc))), Is.EqualTo(20261209));
        }

        [Test]
        public void The_calendar_never_moves_backwards_but_forgives_a_broken_clock()
        {
            var guard = new ClockGuard();
            Assert.That(guard.Observe(100), Is.EqualTo(100));
            Assert.That(guard.Observe(98), Is.EqualTo(100), "a clock set back reads as the latest day");
            Assert.That(guard.ClockWasBehind, Is.True);
            Assert.That(guard.Observe(101), Is.EqualTo(101));
            Assert.That(guard.Observe(101 - ClockGuard.ForgiveDays - 1), Is.EqualTo(101 - ClockGuard.ForgiveDays - 1), "a clock far behind is believed again");
        }

        [Test]
        public void A_day_already_claimed_stays_claimed_when_the_clock_goes_back()
        {
            var family = Family();
            var clock = (FixedClock)family.Clock;
            family.Live.Refresh();
            Assert.That(family.Live.ClaimHearth(out _), Is.Not.Null);
            clock.AddDays(-1);
            Assert.That(family.Live.CanClaimHearth, Is.False);
            Assert.That(family.Live.ClaimHearth(out _), Is.Null);
            clock.AddDays(-40);
            Assert.That(family.Live.Hearth.CanClaim(family.Live.Day), Is.True, "a broken clock is not locked out...");
            clock.AddDays(42);
            Assert.That(family.Live.ClaimHearth(out _), Is.Not.Null, "...and the next real day claims as usual");
            Assert.That(family.Live.Hearth.Claimed, Is.EqualTo(2));
        }

        // Rewards and the ledger

        [Test]
        public void Every_reward_kind_reaches_the_family_and_the_ledger()
        {
            var family = Family();
            int wallet = family.Wallet;
            int shards = family.Gear.Shards;
            Rewards.Grant(family, Reward.Gold(30), RewardSource.Rank);
            Rewards.Grant(family, Reward.Shards(4), RewardSource.Rank);
            Rewards.Grant(family, Reward.Sigils(7), RewardSource.Rank);
            var pack = Rewards.Grant(family, Reward.Pack(PackId.CryptCache), RewardSource.Rank);
            Rewards.Grant(family, Reward.Item(GearItem.Create("bone-handled-axe", GearRarity.Rare)), RewardSource.Rank);
            Rewards.Grant(family, Reward.Cosmetic("crest:ash"), RewardSource.Rank);
            Rewards.Grant(family, Reward.Title("title:bold"), RewardSource.Rank);

            Assert.That(family.Wallet, Is.EqualTo(wallet + 30));
            Assert.That(family.Gear.Shards, Is.GreaterThanOrEqualTo(shards + 4));
            Assert.That(family.Live.Sigils, Is.EqualTo(7));
            Assert.That(pack.Items.Count, Is.EqualTo(PackCatalog.Get(PackId.CryptCache).Slots.Count));
            Assert.That(family.Gear.Stash.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(family.Live.Wardrobe.Owns("crest:ash"), Is.True);
            Assert.That(family.Live.Wardrobe.Owns("title:bold"), Is.True);
            Assert.That(family.Live.Ledger.Total(RewardKind.Gold), Is.EqualTo(30));
            Assert.That(family.Live.Ledger.Total(RewardKind.Pack), Is.EqualTo(1));
            Assert.That(family.Live.Ledger.Lines.Count, Is.EqualTo(7));
        }

        [Test]
        public void Repeatable_rewards_stop_at_the_daily_cap_and_the_rest_becomes_renown()
        {
            var family = Family();
            int wallet = family.Wallet;
            int paid = 0;
            int renown = 0;
            for (int i = 0; i < 50; i++)
            {
                var r = Rewards.Grant(family, Reward.Gold(40), RewardSource.DailyDeed);
                paid += r.Granted;
                renown += r.RenownInstead;
            }

            Assert.That(paid, Is.EqualTo(RewardCaps.GoldPerDay));
            Assert.That(family.Wallet - wallet, Is.EqualTo(RewardCaps.GoldPerDay));
            Assert.That(renown, Is.EqualTo((50 * 40 - RewardCaps.GoldPerDay) * RewardCaps.RenownPerGold));

            for (int i = 0; i < 20; i++) Rewards.Grant(family, Reward.Shards(5), RewardSource.Hearth);
            Assert.That(family.Live.Ledger.Today(RewardKind.Shards, family.Live.Day), Is.EqualTo(RewardCaps.ShardsPerDay));

            ((FixedClock)family.Clock).AddDays(1);
            Assert.That(Rewards.Grant(family, Reward.Gold(40), RewardSource.DailyDeed).Granted, Is.EqualTo(40), "a new day, a new cap");
            Assert.That(Rewards.Grant(family, Reward.Gold(5000), RewardSource.Rank).Granted, Is.EqualTo(5000), "one-time tracks are not capped");
        }

        [Test]
        public void A_cosmetic_already_owned_turns_into_sigils()
        {
            var family = Family();
            Rewards.Grant(family, Reward.Cosmetic("crest:ash"), RewardSource.Rank);
            var again = Rewards.Grant(family, Reward.Cosmetic("crest:ash"), RewardSource.Rank);
            Assert.That(again.DuplicateSigils, Is.EqualTo(RewardCaps.DuplicateCosmeticSigils));
            Assert.That(family.Live.Sigils, Is.EqualTo(RewardCaps.DuplicateCosmeticSigils));
        }

        // House Rank

        [Test]
        public void The_rank_curve_climbs_over_months()
        {
            Assert.That(RankCurve.ToNext(1), Is.EqualTo(600));
            Assert.That(RankCurve.ToNext(49), Is.EqualTo(3480));
            Assert.That(RankCurve.TotalFor(RankCurve.MaxRank), Is.EqualTo(99960));
            Assert.That(RankCurve.RankFor(0), Is.EqualTo(1));
            Assert.That(RankCurve.RankFor(599), Is.EqualTo(1));
            Assert.That(RankCurve.RankFor(600), Is.EqualTo(2));
            Assert.That(RankCurve.RankFor(10_000_000), Is.EqualTo(RankCurve.MaxRank));
            double days = RankCurve.TotalFor(RankCurve.MaxRank) / 740.0;
            Assert.That(days, Is.InRange(100, 200), "a daily player reaches the top in about four to six months");
        }

        [Test]
        public void Every_rank_has_a_reward_and_the_track_alternates_kinds()
        {
            var kinds = new HashSet<RewardKind>();
            for (int rank = 2; rank <= RankCurve.MaxRank; rank++)
            {
                var step = RankTrack.At(rank);
                Assert.That(step, Is.Not.Null);
                Assert.That(step.Reward, Is.Not.Null, "rank " + rank);
                kinds.Add(step.Reward.Kind);
                var previous = RankTrack.At(rank - 1);
                if (previous != null && step.Reward.Kind == previous.Reward.Kind)
                {
                    Assert.That(step.Reward.Kind == RewardKind.Sigils || step.Reward.Kind == RewardKind.Shards, Is.False, "two currency ranks in a row at " + rank);
                }

                if (step.Reward.Kind == RewardKind.Cosmetic || step.Reward.Kind == RewardKind.Title) Assert.That(CosmeticCatalog.Exists(step.Reward.Id), Is.True, step.Reward.Id);
            }

            Assert.That(kinds, Is.SupersetOf(new[] { RewardKind.Sigils, RewardKind.Shards, RewardKind.Pack, RewardKind.Cosmetic, RewardKind.Title }));
            Assert.That(RankTrack.All.Count(s => s.Perk != null), Is.EqualTo(4));
            Assert.That(RankTrack.All.Any(s => s.Reward.Kind == RewardKind.Gold), Is.False, "the rank track never pays gold");
        }

        [Test]
        public void Renown_raises_the_rank_and_pays_the_track()
        {
            var family = Family();
            family.Live.Refresh();
            var r = Rewards.Grant(family, Reward.Renown(RankCurve.TotalFor(5)), RewardSource.Rank);
            Assert.That(family.Live.Rank, Is.EqualTo(5));
            Assert.That(r.RanksGained, Is.EqualTo(new[] { 2, 3, 4, 5 }));
            Assert.That(family.Live.Wardrobe.Owns("title:wanderer"), Is.True);
            Assert.That(family.Live.TakeTrackRewards().Count, Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void Rank_perks_apply_in_open_modes_and_never_in_the_daily_den()
        {
            var family = Family();
            var plain = family.BuildProfile(GameModeId.Bloodline);
            Rewards.Grant(family, Reward.Renown(RankCurve.TotalFor(RankCurve.MaxRank)), RewardSource.Rank);
            var ranked = family.BuildProfile(GameModeId.Bloodline);
            Assert.That(ranked.StartingHealthPotions, Is.EqualTo(plain.StartingHealthPotions));
            Assert.That(ranked.StartingRagePotions, Is.EqualTo(plain.StartingRagePotions));
            Assert.That(ranked.PotionHealScale, Is.EqualTo(plain.PotionHealScale * (1 + RankPerks.FlaskHeal)).Within(1e-9));
            Assert.That(ranked.StartingFocus, Is.EqualTo(plain.StartingFocus + 1));
            Assert.That(ranked.MaxHp, Is.GreaterThan(plain.MaxHp));
            Assert.That(ranked.MaxHp - plain.MaxHp, Is.LessThanOrEqualTo(2 * RankPerks.HeartHp + 2), "small and capped");

            var fresh = Family();
            var dailyFresh = RunSetup.ForDaily(fresh, 2026, 12, 9).Profile;
            var dailyRanked = RunSetup.ForDaily(family, 2026, 12, 9).Profile;
            Assert.That(dailyRanked.MaxHp, Is.EqualTo(dailyFresh.MaxHp));
            Assert.That(dailyRanked.StartingHealthPotions, Is.EqualTo(dailyFresh.StartingHealthPotions));
            Assert.That(dailyRanked.StartingFocus, Is.EqualTo(dailyFresh.StartingFocus));
        }

        [Test]
        public void Runs_give_renown_from_what_happened_and_practice_gives_none()
        {
            var report = new RunReport { Outcome = RunOutcome.Escaped, Floor = 3, GoldCarried = 300 };
            report.Stats.FloorsCleared = 3;
            report.Stats.BossesDefeated.Add(BossId.Galio);
            report.Stats.ElitesDefeated = 1;
            int renown = RenownRules.ForRun(report, 300, 0, false, null);
            Assert.That(renown, Is.EqualTo(3 * 10 + 50 + 15 + 20 + 30));
            var theme = WeeklyThemes.All.First(t => t.Boss == BossId.Galio);
            Assert.That(RenownRules.ForRun(report, 300, 0, false, theme), Is.EqualTo(renown + 50), "the boss of the week counts twice");

            var practice = new RunReport { Mode = GameModeId.TrainingYard, Outcome = RunOutcome.Escaped };
            practice.Stats.FloorsCleared = 50;
            practice.Stats.PerfectParries = 500;
            Assert.That(RenownRules.ForRun(practice, 0, 0, false, null), Is.EqualTo(0));

            var family = Family();
            var summary = family.Record(report);
            Assert.That(summary.Live.Renown, Is.GreaterThan(0));
            Assert.That(family.Live.Renown, Is.EqualTo(summary.Live.Renown));
        }

        // Sigils and the wardrobe

        [Test]
        public void The_catalog_has_the_first_set_and_sigils_buy_only_cosmetics()
        {
            Assert.That(CosmeticCatalog.OfKind(CosmeticKind.CrestColor).Count(), Is.GreaterThanOrEqualTo(6));
            Assert.That(CosmeticCatalog.OfKind(CosmeticKind.CrestShape).Count(), Is.GreaterThanOrEqualTo(6));
            Assert.That(CosmeticCatalog.OfKind(CosmeticKind.Cloak).Count(c => c.Source != CosmeticSource.Starter), Is.GreaterThanOrEqualTo(6));
            Assert.That(CosmeticCatalog.OfKind(CosmeticKind.Title).Where(t => t.Tier > 0).Select(t => t.Tier).Distinct().Count(), Is.EqualTo(4));
            Assert.That(CosmeticCatalog.OfKind(CosmeticKind.HallDecor).Count(c => c.Shape != CosmeticCatalog.DecorNone), Is.GreaterThanOrEqualTo(3));
            foreach (CosmeticKind kind in Enum.GetValues(typeof(CosmeticKind))) Assert.That(CosmeticCatalog.StarterOf(kind), Is.Not.Null);

            var family = Family();
            Assert.That(family.Live.Buy("crest:ivory"), Is.False, "no Sigils yet");
            Rewards.Grant(family, Reward.Sigils(100), RewardSource.Rank);
            int wallet = family.Wallet;
            Assert.That(family.Live.Buy("crest:ivory"), Is.True);
            Assert.That(family.Live.Sigils, Is.EqualTo(60));
            Assert.That(family.Live.Wardrobe.Worn(CosmeticKind.CrestColor).Id, Is.EqualTo("crest:ivory"));
            Assert.That(family.Live.Buy("crest:ivory"), Is.False, "owned already");
            Assert.That(family.Live.Buy("crest:ash"), Is.False, "a rank cosmetic cannot be bought");
            Assert.That(family.Wallet, Is.EqualTo(wallet), "Sigils never touch gold");
            Assert.That(family.Live.Wear("cloak:wine"), Is.False, "not owned");
        }
    }
}
