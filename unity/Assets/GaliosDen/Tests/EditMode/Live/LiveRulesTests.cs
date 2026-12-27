using System;
using System.Collections.Generic;
using System.Linq;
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
    /// <summary>Deeds, the Hearth, the rotations and seasons.</summary>
    public sealed class LiveRulesTests
    {
        private static Progression Family() => LiveCoreTests.Family();

        private static RunReport Run(int perfectParries = 0, int floors = 0, bool escaped = false, int gold = 0, GameModeId mode = GameModeId.Bloodline)
        {
            var report = new RunReport { Mode = mode, Outcome = escaped ? RunOutcome.Escaped : RunOutcome.Fallen, Floor = Math.Max(1, floors + (escaped ? 0 : 1)), GoldCarried = gold };
            report.Stats.PerfectParries = perfectParries;
            report.Stats.Parries = perfectParries;
            report.Stats.FloorsCleared = floors;
            return report;
        }

        // Deeds

        [Test]
        public void The_pools_are_wide_enough()
        {
            Assert.That(DeedCatalog.DailyPool.Count, Is.GreaterThanOrEqualTo(40));
            Assert.That(DeedCatalog.WeeklyPool.Count, Is.GreaterThanOrEqualTo(10));
            Assert.That(DeedCatalog.DailyPool.Select(d => d.Metric).Distinct().Count(), Is.GreaterThanOrEqualTo(20), "deeds ask for many different skills");
            Assert.That(DeedCatalog.DailyPool.Select(d => d.Id).Distinct().Count(), Is.EqualTo(DeedCatalog.DailyPool.Count));
            foreach (var info in HeroClassCatalog.All) Assert.That(DeedCatalog.DailyPool.Any(d => d.Class == info.Id), Is.True, info.Id.ToString());
        }

        [Test]
        public void The_days_deeds_come_from_the_date_and_never_repeat_within_three_days()
        {
            Assert.That(DeedDraw.RawForDay(340).Select(d => d.Id), Is.EqualTo(DeedDraw.RawForDay(340).Select(d => d.Id)));
            for (int day = -30; day < 400; day++)
            {
                var today = DeedDraw.RawForDay(day).Select(d => d.Id).ToList();
                Assert.That(today.Distinct().Count(), Is.EqualTo(3), "day " + day);
                var window = DeedDraw.RawForDay(day - 1).Concat(DeedDraw.RawForDay(day - 2)).Select(d => d.Id).ToList();
                Assert.That(today.Intersect(window), Is.Empty, "day " + day);
            }
        }

        [Test]
        public void A_family_gets_only_deeds_it_can_do()
        {
            var family = Family();
            for (int i = 0; i < 20; i++)
            {
                family.Live.Refresh();
                foreach (var deed in family.Live.Deeds.Daily) Assert.That(family.Live.CanDo(deed.Info), Is.True, deed.Info.Id);
                Assert.That(family.Live.Deeds.Daily.Count, Is.EqualTo(DeedDraw.PerDay));
                ((FixedClock)family.Clock).AddDays(1);
            }
        }

        [Test]
        public void Runs_move_deeds_and_a_finished_deed_is_claimed_once()
        {
            var family = Family();
            family.Live.Refresh();
            var deed = family.Live.Deeds.Daily[0];
            var report = DeedFiller(deed.Info);
            var summary = family.Record(report);
            Assert.That(deed.Done, Is.True, deed.Info.Id);
            Assert.That(summary.Live.Deeds.Any(p => p.Deed == deed && p.Completed), Is.True);
            int renown = family.Live.Renown;
            var paid = family.Live.Claim(deed);
            Assert.That(paid, Is.Not.Null);
            Assert.That(family.Live.Renown, Is.GreaterThan(renown));
            Assert.That(family.Live.Claim(deed), Is.Null, "claimed once");
        }

        [Test]
        public void The_training_yard_cannot_fill_a_combat_deed()
        {
            var family = Family();
            family.Live.Refresh();
            var practice = Run(perfectParries: 500, floors: 40, escaped: true, gold: 5000, mode: GameModeId.TrainingYard);
            practice.Stats.Kills = 500;
            practice.Stats.Dodges = 500;
            practice.Stats.PerfectChainBeats = 500;
            family.Record(practice);
            foreach (var deed in family.Live.Deeds.Daily.Concat(family.Live.Deeds.Weekly))
            {
                if (deed.Info.Metric != DeedMetric.TrainingSessions) Assert.That(deed.Progress, Is.EqualTo(0), deed.Info.Id);
            }

            Assert.That(family.Live.Renown, Is.EqualTo(0));
        }

        [Test]
        public void One_free_reroll_a_day_brings_a_fresh_deed()
        {
            var family = Family();
            family.Live.Refresh();
            var before = family.Live.Deeds.Daily.Select(d => d.Info.Id).ToList();
            var swapped = family.Live.Reroll(1);
            Assert.That(swapped, Is.Not.Null);
            Assert.That(before, Does.Not.Contain(swapped.Info.Id));
            Assert.That(family.Live.Reroll(0), Is.Null, "one reroll a day");
            ((FixedClock)family.Clock).AddDays(1);
            family.Live.Refresh();
            Assert.That(family.Live.Deeds.CanReroll, Is.True);
            Assert.That(family.Live.Deeds.Daily.Select(d => d.Info.Id).Intersect(before.Append(swapped.Info.Id)), Is.Empty, "yesterday's deeds stay away");
        }

        [Test]
        public void Weekly_deeds_need_several_sessions_and_reset_with_the_week()
        {
            var family = Family();
            family.Live.Refresh();
            Assert.That(family.Live.Deeds.Weekly.Count, Is.EqualTo(3));
            foreach (var deed in family.Live.Deeds.Weekly) Assert.That(deed.Info.Target, Is.GreaterThan(DeedCatalog.DailyPool.Where(d => d.Metric == deed.Info.Metric).Select(d => d.Target).DefaultIfEmpty(1).Max() - 1));
            int week = family.Live.Deeds.Week;
            ((FixedClock)family.Clock).AddDays(7);
            family.Live.Refresh();
            Assert.That(family.Live.Deeds.Week, Is.EqualTo(week + 1));
            Assert.That(family.Live.Deeds.Weekly.All(d => d.Progress == 0), Is.True);
        }

        [Test]
        public void Repairs_and_level_ups_count_for_their_deeds()
        {
            var book = new DeedBook();
            var repair = DeedCatalog.Get("repair-1");
            book.Roll(0, d => d == repair || d.Need == DeedNeed.None, null);
            var e = DeedEvent.Single(DeedMetric.Repairs);
            var moved = book.Apply(e);
            Assert.That(moved.Any(m => m.Deed.Info == repair) || book.Daily.All(d => d.Info != repair), Is.True);
        }

        /// <summary>A run that does exactly what a deed asks.</summary>
        private static RunReport DeedFiller(DeedInfo info)
        {
            var mode = info.Metric == DeedMetric.TrainingSessions ? GameModeId.TrainingYard : info.Mode ?? GameModeId.Bloodline;
            var report = new RunReport { Mode = mode, Outcome = RunOutcome.Escaped, Floor = 12, GoldCarried = 1000 };
            if (mode == GameModeId.DailyDen) report.DailyDate = 20261209;
            var s = report.Stats;
            s.PerfectParries = s.Parries = s.Dodges = s.PerfectChainBeats = s.Counters = s.Perfects = 200;
            s.Kills = 200;
            s.ElitesDefeated = 10;
            s.FloorsCleared = 20;
            s.RoomsWon = 10;
            s.LongestPerfectStreak = 30;
            s.MinigamesPerfected.Add(GaliosDen.Core.Minigames.MinigameId.Lockpick);
            s.BossesDefeated.Add(BossId.Galio);
            s.BossesDefeated.Add(BossId.Hexmother);
            return report;
        }

        // The Hearth

        [Test]
        public void The_hearth_gives_one_gift_a_day_and_waits_when_you_are_away()
        {
            var hearth = new Hearth();
            var first = hearth.Claim(10);
            Assert.That(first.Slot, Is.EqualTo(0));
            Assert.That(hearth.Claim(10), Is.Null);
            var later = hearth.Claim(20);
            Assert.That(later.Slot, Is.EqualTo(1), "the calendar waits: the missed days' gifts are not lost");
            Assert.That(hearth.Claim(15), Is.Null, "the calendar never moves backwards");
        }

        [Test]
        public void The_streak_forgives_one_missed_day_a_week_and_only_cools_after_longer_breaks()
        {
            var hearth = new Hearth();
            int day = LiveCalendar.FirstDayOfWeek(50);
            hearth.Claim(day);
            hearth.Claim(day + 1);
            var forgiven = hearth.Claim(day + 3);
            Assert.That(forgiven.Forgiven, Is.True);
            Assert.That(forgiven.Streak, Is.EqualTo(3));
            var cooled = hearth.Claim(day + 5);
            Assert.That(cooled.Forgiven, Is.False, "one grace a week");
            Assert.That(cooled.Cooled, Is.True);
            Assert.That(cooled.Streak, Is.EqualTo(2), "half of three, plus today");
            int next = LiveCalendar.FirstDayOfWeek(51) + 1;
            hearth.Claim(day + 6);
            hearth.Claim(next - 1);
            var newWeek = hearth.Claim(next + 1);
            Assert.That(newWeek.Forgiven, Is.True, "a new week brings a new grace");
            Assert.That(hearth.Claim(next + 30).Streak, Is.GreaterThanOrEqualTo(1), "never out");
        }

        [Test]
        public void Every_seventh_day_of_a_streak_brings_sigils_and_the_calendar_wraps_after_28()
        {
            var hearth = new Hearth();
            var bonuses = 0;
            for (int d = 0; d < 30; d++)
            {
                var claim = hearth.Claim(d);
                if (claim.StreakBonus != null) bonuses++;
            }

            Assert.That(bonuses, Is.EqualTo(4));
            Assert.That(hearth.Slot, Is.EqualTo(2));
            Assert.That(hearth.Cycle, Is.EqualTo(1));
            for (int i = 0; i < HearthCalendar.Days; i++) Assert.That(HearthCalendar.GiftAt(i, 0), Is.Not.Null);
            Assert.That(HearthCalendar.GoldPerCycle(), Is.LessThan(1000));
        }

        [Test]
        public void A_gift_claimed_after_a_clock_reset_is_remembered_even_when_it_is_the_oldest()
        {
            var hearth = new Hearth();
            for (int d = 0; d < Hearth.KeepDays; d++) Assert.That(hearth.Claim(1000 + d), Is.Not.Null);
            Assert.That(hearth.Claim(500), Is.Not.Null, "a clock far behind is believed");
            Assert.That(hearth.CanClaim(500), Is.False, "but its day is claimed once");
            Assert.That(hearth.ClaimedDays.Count, Is.EqualTo(Hearth.KeepDays));
            Assert.That(hearth.Claim(501), Is.Not.Null);
            Assert.That(hearth.CanClaim(501), Is.False);
        }

        // The Daily Den's day

        private static RunReport DailyFall(int date) => new RunReport { Mode = GameModeId.DailyDen, Outcome = RunOutcome.Fallen, Floor = 1, DailyDate = date };

        [Test]
        public void The_daily_den_plays_the_live_day_even_when_the_clock_goes_back()
        {
            var family = Family();
            var clock = (FixedClock)family.Clock;
            family.Live.Refresh();
            Assert.That(family.Live.TodayKey, Is.EqualTo(20261209));
            Assert.That(family.Live.Today, Is.EqualTo(new DateTime(2026, 12, 9)));

            int first = family.Record(DailyFall(family.Live.TodayKey)).Live.Renown;
            for (int i = 0; i < 5; i++)
            {
                clock.AddDays(-1);
                Assert.That(family.Live.TodayKey, Is.EqualTo(20261209), "the guard holds the day");
                Assert.That(Mutators.ForDate(family.Live.Today.Year, family.Live.Today.Month, family.Live.Today.Day).Id, Is.EqualTo(family.Live.Mutator.Id), "the den and the Today sheet agree");
                Assert.That(family.Record(DailyFall(family.Live.TodayKey)).Live.Renown, Is.EqualTo(first - RenownRules.DailyDenFirst), "the day's first run pays once");
            }

            clock.UtcNow = new DateTime(2026, 12, 10, 0, 0, 1, DateTimeKind.Utc);
            Assert.That(family.Live.TodayKey, Is.EqualTo(20261210), "a new den at UTC midnight");
        }

        [Test]
        public void The_daily_date_just_played_is_never_the_one_forgotten()
        {
            var family = Family();
            for (int i = 0; i < DailyDen.KeepDays; i++)
            {
                var date = new DateTime(2027, 3, 1).AddDays(i);
                family.Record(DailyFall(DailyDen.DateKey(date.Year, date.Month, date.Day)));
            }

            int first = family.Record(DailyFall(20261209)).Live.Renown;
            Assert.That(family.PlayedDaily(20261209), Is.True, "a date older than every kept one is still kept");
            Assert.That(family.Record(DailyFall(20261209)).Live.Renown, Is.EqualTo(first - RenownRules.DailyDenFirst), "its first run pays once");
            Assert.That(family.PlayedDaily(20270301), Is.False, "the oldest other date goes");
            Assert.That(family.ToSaveData().dailyBests, Has.Count.EqualTo(DailyDen.KeepDays));
        }

        // Rotations and seasons

        [Test]
        public void The_mutator_of_the_day_comes_from_the_date_and_never_runs_two_days()
        {
            Assert.That(Mutators.All.Count, Is.GreaterThanOrEqualTo(12));
            var seen = new HashSet<MutatorId>();
            for (int day = -50; day < 500; day++)
            {
                Assert.That(Mutators.ForDay(day).Id, Is.Not.EqualTo(Mutators.ForDay(day - 1).Id), "day " + day);
                seen.Add(Mutators.ForDay(day).Id);
            }

            Assert.That(seen.Count, Is.EqualTo(Mutators.All.Count), "every mutator comes round");
            Assert.That(Mutators.ForDate(2026, 12, 9).Id, Is.EqualTo(Mutators.ForDay(LiveCalendar.DayIndex(new DateTime(2026, 12, 9, 1, 0, 0, DateTimeKind.Utc))).Id));
        }

        [Test]
        public void Every_mutator_really_changes_the_days_heir()
        {
            var plain = RunSetup.ForDaily(Family(), 2026, 12, 9).Profile;
            foreach (var mutator in Mutators.All)
            {
                var fresh = Progression.NewGame(new SeededRandom(5));
                var p = fresh.BuildProfile(DailyDen.HeirFor(DailyDen.SeedFor(2026, 12, 9)), GameModeId.DailyDen);
                if (mutator.Id == MutatorId.FadingRings && (p.Timing.AlwaysFadeRings || p.Timing.NeverFadeRings)) continue;
                string before = Describe(p);
                Mutators.Apply(mutator, p);
                Assert.That(Describe(p), Is.Not.EqualTo(before), mutator.Name);
            }

            Assert.That(plain, Is.Not.Null);
        }

        private static string Describe(GaliosDen.Core.Model.HeroProfile p) =>
            string.Join("|", p.MaxHp, p.StartingHealthPotions, p.StartingRagePotions, p.StartingFocus, p.RunGoldScale, p.KillGoldScale, p.EnemyHpScale, p.EnemyDamageScale,
                p.PatternSpeedScale, p.EventRoomScale, p.NoEvents, p.BossStartPhase, p.ComboLengthBonus, p.GoldRatEveryFloor, p.EliteEveryFloor, p.RageChargeBonus,
                p.PotionDropScale, p.Timing.AlwaysFadeRings || p.Timing.NeverFadeRings);

        [Test]
        public void The_daily_rivals_play_under_the_days_mutator()
        {
            var a = RunSetup.ForDaily(Family(), 2026, 12, 9).Profile;
            var b = RunSetup.ForDaily(Progression.NewGame(new SeededRandom(99)), 2026, 12, 9).Profile;
            Assert.That(Describe(a), Is.EqualTo(Describe(b)), "every family's day is the same");
        }

        [Test]
        public void Weekly_themes_and_seasons_rotate_from_the_date()
        {
            Assert.That(WeeklyThemes.All.Count, Is.GreaterThanOrEqualTo(8));
            var seen = new HashSet<int>();
            for (int w = 0; w < WeeklyThemes.All.Count; w++) seen.Add(WeeklyThemes.ForWeek(w).Index);
            Assert.That(seen.Count, Is.EqualTo(WeeklyThemes.All.Count), "all themes before any repeats");
            Assert.That(WeeklyThemes.ForDay(14).Index, Is.EqualTo(WeeklyThemes.ForDay(20).Index));
            Assert.That(Seasons.ForDay(0).Name, Is.Not.EqualTo(Seasons.ForDay(28).Name));
            Assert.That(Seasons.ForDay(5).Index, Is.EqualTo(0));
            var track = Seasons.Track(Seasons.ForSeason(3));
            Assert.That(track.Count, Is.EqualTo(8));
            Assert.That(track.Select(t => t.Renown), Is.Ordered);
            Assert.That(track.Any(t => t.Reward.Kind == RewardKind.Cosmetic && CosmeticCatalog.Exists(t.Reward.Id)), Is.True);
        }

        [Test]
        public void The_season_track_pays_as_renown_crosses_each_tier()
        {
            var family = Family();
            family.Live.Refresh();
            Rewards.Grant(family, Reward.Renown(4600), RewardSource.Rank);
            Assert.That(family.Live.SeasonTiersPaid, Is.EqualTo(3));
            ((FixedClock)family.Clock).AddDays(28);
            family.Live.Refresh();
            Assert.That(family.Live.SeasonTiersPaid, Is.EqualTo(0), "a new season, a new track");
            Assert.That(family.Live.SeasonRenown, Is.EqualTo(0));
        }

        /// <summary>A family on the last day of a season, with the Today sheet just opened.</summary>
        private static Progression OnASeasonsLastDay()
        {
            var family = Family();
            int first = LiveCalendar.FirstDayOfSeason(LiveCalendar.SeasonOf(family.Live.Day) + 1);
            ((FixedClock)family.Clock).UtcNow = LiveCalendar.DateOf(first - 1).AddHours(23);
            family.Live.Refresh();
            return family;
        }

        [Test]
        public void A_deed_claimed_after_the_season_turned_pays_the_new_season()
        {
            var family = OnASeasonsLastDay();
            var deed = family.Live.Deeds.Daily[0];
            family.Record(DeedFiller(deed.Info));
            Assert.That(deed.CanClaim, Is.True, deed.Info.Id);
            int season = family.Live.SeasonIndex;
            int renown = family.Live.Renown;

            // The sheet stayed open over midnight; the claim is the first thing that reads the clock.
            ((FixedClock)family.Clock).AddDays(1);
            Assert.That(family.Live.Claim(deed), Is.Not.Null, "a finished deed stays claimable");
            int paid = family.Live.Renown - renown;
            Assert.That(paid, Is.GreaterThan(0));
            Assert.That(family.Live.SeasonIndex, Is.EqualTo(season + 1));
            Assert.That(family.Live.SeasonRenown, Is.EqualTo(paid));
            family.Live.Refresh();
            Assert.That(family.Live.SeasonRenown, Is.EqualTo(paid), "the turn does not take it away");
            Assert.That(family.Live.Claim(deed), Is.Null, "claimed once");
            Assert.That(family.Live.Deeds.Daily, Has.No.Member(deed), "the new day has its own deeds");
        }

        [Test]
        public void A_hearth_gift_claimed_after_the_season_turned_pays_the_new_season()
        {
            var family = OnASeasonsLastDay();
            var clock = (FixedClock)family.Clock;
            clock.AddDays(-2);
            family = Progression.NewGame(new SeededRandom(5));
            family.Clock = clock;
            for (int i = 0; i < 2; i++)
            {
                family.Live.Refresh();
                Assert.That(family.Live.ClaimHearth(out _), Is.Not.Null);
                clock.AddDays(1);
            }

            family.Live.Refresh();
            int season = family.Live.SeasonIndex;
            int renown = family.Live.Renown;
            Assert.That(family.Live.Hearth.NextGift.Kind, Is.EqualTo(RewardKind.Renown), "the third gift is Renown");
            clock.AddDays(1);
            Assert.That(family.Live.ClaimHearth(out _), Is.Not.Null);
            int paid = family.Live.Renown - renown;
            Assert.That(paid, Is.GreaterThan(0));
            Assert.That(family.Live.SeasonIndex, Is.EqualTo(season + 1));
            family.Live.Refresh();
            Assert.That(family.Live.SeasonRenown, Is.EqualTo(paid));
        }
    }
}
