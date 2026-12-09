using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    /// <summary>The boards, the open score and its Blight seam, the network fallback, and the live save.</summary>
    public sealed class LiveBoardTests
    {
        private const int Day = 338;

        private static RunReport Escape(int floor, int gold, params BossId[] bosses)
        {
            var report = new RunReport { Outcome = RunOutcome.Escaped, Floor = floor, GoldCarried = gold };
            report.Stats.FloorsCleared = floor;
            report.Stats.BossesDefeated.AddRange(bosses);
            return report;
        }

        [Test]
        public void The_open_score_rewards_depth_bosses_and_gold_and_carries_the_blight_seam()
        {
            Assert.That(LiveScore.Open(3, 3, 1, 400, 0), Is.EqualTo(150 + 150 + 300 + 200));
            Assert.That(LiveScore.Multiplier(0), Is.EqualTo(1));
            Assert.That(LiveScore.Multiplier(5), Is.EqualTo(1.5).Within(1e-9));
            Assert.That(LiveScore.Open(3, 3, 1, 400, 5), Is.EqualTo(1200));
            Assert.That(LiveScore.BlightOf(null), Is.EqualTo(0));

            // Repeating floor 1 never adds up: a board keeps the best single run.
            var family = LiveCoreTests.Family();
            for (int i = 0; i < 30; i++)
            {
                if (family.NeedsHeir)
                {
                    family.OfferChildren(new SeededRandom((ulong)i + 1));
                    family.ChooseHeir(0);
                }

                family.Record(Escape(1, 40));
            }

            int best = family.Live.Bests.Where(e => e.Board.Kind == BoardKind.ClassAllTime).Max(e => e.Score);
            Assert.That(best, Is.EqualTo(LiveScore.Open(1, 1, 0, 40, 0)));
            Assert.That(family.Live.BestOn(BoardId.SeasonBoard(LiveCalendar.SeasonOf(family.Live.Day))).Score, Is.EqualTo(best));
        }

        [Test]
        public void Board_ids_round_trip_and_say_fair_or_open()
        {
            var ids = new[] { BoardId.Daily(5), BoardId.ClassToday(HeroClassId.Bard, 7), BoardId.ClassEver(HeroClassId.Brute), BoardId.Week(3), BoardId.SeasonBoard(2) };
            foreach (var id in ids)
            {
                Assert.That(BoardId.TryParse(id.Key, out var back), Is.True, id.Key);
                Assert.That(back, Is.EqualTo(id));
            }

            Assert.That(BoardId.Daily(5).Family, Is.EqualTo(BoardFamily.Fair));
            Assert.That(ids.Skip(1).All(b => b.Family == BoardFamily.Open), Is.True);
            Assert.That(BoardId.TryParse("class:Nobody:all", out _), Is.False);
        }

        [Test]
        public void A_bloodline_run_goes_on_its_class_boards_the_week_and_the_season_and_a_daily_den_run_only_on_the_fair_board()
        {
            var family = LiveCoreTests.Family();
            var summary = family.Record(Escape(4, 300, BossId.Galio));
            var keys = summary.Live.Boards.Select(m => m.Board.Kind).ToList();
            Assert.That(keys, Is.EquivalentTo(new[] { BoardKind.ClassDaily, BoardKind.ClassAllTime, BoardKind.Weekly, BoardKind.Season }));
            Assert.That(summary.Live.Boards.All(m => m.Entry.Class == family.Bloodline.Current.Class || m.Entry.Class == summary.Heir.Class), Is.True);

            var daily = new RunReport { Mode = GameModeId.DailyDen, Outcome = RunOutcome.Escaped, Floor = 3, GoldCarried = 250, DailyDate = 20261209 };
            var dailySummary = family.Record(daily);
            Assert.That(dailySummary.Live.Boards.Select(m => m.Board.Kind), Is.EqualTo(new[] { BoardKind.DailyDen }));
            Assert.That(dailySummary.Live.Boards[0].Entry.Score, Is.EqualTo(250));

            var rush = new RunReport { Mode = GameModeId.BossRush, Outcome = RunOutcome.Fallen, Floor = 6 };
            Assert.That(family.Record(rush).Live.Boards, Is.Empty, "Boss Rush keeps its own records");
        }

        [Test]
        public void Rival_fields_are_deterministic_per_board_and_day_and_field_the_boards_class()
        {
            var watch = Stopwatch.StartNew();
            var a = RivalFields.For(BoardId.ClassToday(HeroClassId.Duelist, Day));
            double first = watch.Elapsed.TotalMilliseconds;
            var again = RivalFields.For(BoardId.ClassToday(HeroClassId.Duelist, Day));
            var other = RivalFields.For(BoardId.ClassToday(HeroClassId.Duelist, Day + 1));
            TestContext.WriteLine($"A class field of {a.Count} rivals simulated in {first:0} ms");
            Assert.That(a.Count, Is.EqualTo(RivalFields.ClassDailyCount));
            Assert.That(a.Select(e => e.Score), Is.EqualTo(again.Select(e => e.Score)));
            Assert.That(a.All(e => e.Class == HeroClassId.Duelist && e.IsRival), Is.True);
            Assert.That(a.Select(e => e.Score + "/" + e.House), Is.Not.EqualTo(other.Select(e => e.Score + "/" + e.House)));
            Assert.That(a.Select(e => e.Score).Distinct().Count(), Is.GreaterThan(3), "a living field, not a wall of equal scores");
        }

        [Test]
        public void Champions_lead_the_all_time_boards_and_only_grow()
        {
            var family = LiveCoreTests.Family();
            var watch = Stopwatch.StartNew();
            var champions = family.Live.ChampionsOf(HeroClassId.Knight);
            TestContext.WriteLine($"Six champions over {RivalFields.ChampionHistory} seasons in {watch.Elapsed.TotalMilliseconds:0} ms");
            var daily = RivalFields.For(BoardId.ClassToday(HeroClassId.Knight, Day));
            Assert.That(champions.Max(c => c.Score), Is.GreaterThan(daily.Average(e => e.Score)), "champions stand above a day's field");
            var before = champions.Select(c => c.Score).ToList();
            ((FixedClock)family.Clock).AddDays(56);
            var later = family.Live.ChampionsOf(HeroClassId.Knight).Select(c => c.Score).ToList();
            for (int i = 0; i < before.Count; i++) Assert.That(later[i], Is.GreaterThanOrEqualTo(before[i]));

            // A strong player can pass them.
            var local = new LocalLeaderboards(family);
            var big = new LeaderboardEntry(family.Live.PlayerId, "House X", "", HeroClassId.Knight, later.Max() + 1, 15, 0, BoardId.ClassEver(HeroClassId.Knight), true);
            SubmitResult result = null;
            local.Submit(big, r => result = r);
            Assert.That(result.RankAfter, Is.EqualTo(1));
            Assert.That(result.Overtaken.Count, Is.EqualTo(RivalFields.ChampionCount));
        }

        [Test]
        public void Local_boards_rank_the_family_with_its_field_and_report_moves()
        {
            var family = LiveCoreTests.Family();
            var local = new LocalLeaderboards(family);
            var board = BoardId.Week(LiveCalendar.WeekOf(family.Live.Day));
            var field = local.Field(board);
            int median = field.OrderBy(e => e.Score).ElementAt(field.Count / 2).Score;

            SubmitResult low = null;
            local.Submit(new LeaderboardEntry(family.Live.PlayerId, "House X", "", HeroClassId.Knight, 1, 1, 0, board, false), r => low = r);
            Assert.That(low.RankAfter, Is.EqualTo(field.Count + 1), "field: " + string.Join(", ", field.Select(e => e.Score + " (floor " + e.Floor + ", " + e.Style + ")")));
            SubmitResult high = null;
            local.Submit(new LeaderboardEntry(family.Live.PlayerId, "House X", "", HeroClassId.Knight, median + 5, 6, 0, board, true), r => high = r);
            Assert.That(high.MovedUp, Is.True);
            Assert.That(high.Overtaken, Is.Not.Empty);
            SubmitResult worse = null;
            local.Submit(new LeaderboardEntry(family.Live.PlayerId, "House X", "", HeroClassId.Knight, 2, 1, 0, board, false), r => worse = r);
            Assert.That(worse.NewBest, Is.False, "a worse run never lowers the best");

            BoardPage around = null;
            local.Around(board, family.Live.PlayerId, 2, p => around = p);
            Assert.That(around.Entries.Any(e => e.PlayerId == family.Live.PlayerId), Is.True);
            Assert.That(around.PlayerRank, Is.EqualTo(high.RankAfter));
            Assert.That(around.Offline, Is.True);
        }

        [Test]
        public void The_fair_board_has_no_room_for_open_entries()
        {
            var family = LiveCoreTests.Family();
            family.Record(Escape(6, 900, BossId.Galio, BossId.Hexmother));
            var local = new LocalLeaderboards(family);
            var fair = local.Board(BoardId.Daily(family.Live.Day));
            Assert.That(fair.Any(e => e.PlayerId == family.Live.PlayerId), Is.False, "a Bloodline run never reaches the Daily Den board");
            Assert.That(fair.Count, Is.EqualTo(DailyRivals.Count));
        }

        // The network fallback

        private sealed class FakeRemote : ILeaderboards
        {
            public bool Answer = true;
            public List<LeaderboardEntry> Rows = new List<LeaderboardEntry>();
            public int Submits;

            public void Submit(LeaderboardEntry entry, Action<SubmitResult> done)
            {
                Submits++;
                if (Answer) done(new SubmitResult(true, true, 0, 1, null, false));
            }

            public void Top(BoardId board, int count, Action<BoardPage> done)
            {
                if (Answer) done(new BoardPage(board, Rows, 1, 0, Rows.Count, false));
            }

            public void Around(BoardId board, string playerId, int radius, Action<BoardPage> done) => Top(board, radius, done);
        }

        [Test]
        public void A_silent_network_falls_back_to_the_local_boards_and_queues_the_submission()
        {
            var family = LiveCoreTests.Family();
            var remote = new FakeRemote { Answer = false };
            var boards = new FallbackLeaderboards(remote, new LocalLeaderboards(family), family, 2);
            var board = BoardId.SeasonBoard(LiveCalendar.SeasonOf(family.Live.Day));
            BoardPage page = null;
            boards.Tick(0);
            boards.Top(board, 5, p => page = p);
            Assert.That(page, Is.Null, "waiting for the network");
            boards.Tick(1);
            Assert.That(page, Is.Null);
            boards.Tick(2.5);
            Assert.That(page, Is.Not.Null);
            Assert.That(page.Offline, Is.True);
            Assert.That(boards.Offline, Is.True);

            SubmitResult result = null;
            boards.Submit(new LeaderboardEntry(family.Live.PlayerId, "House X", "", HeroClassId.Knight, 999, 4, 0, board, true), r => result = r);
            boards.Tick(10);
            Assert.That(result, Is.Not.Null);
            Assert.That(family.Live.BestOn(board).Score, Is.EqualTo(999), "kept locally at once");
            Assert.That(family.Live.Outbox.Count, Is.EqualTo(1));

            remote.Answer = true;
            boards.Flush();
            Assert.That(family.Live.Outbox, Is.Empty);
            Assert.That(remote.Submits, Is.EqualTo(2));
            Assert.That(boards.Offline, Is.False);
        }

        [Test]
        public void A_thin_online_board_is_filled_with_local_rivals()
        {
            var family = LiveCoreTests.Family();
            var board = BoardId.Week(LiveCalendar.WeekOf(family.Live.Day));
            var remote = new FakeRemote();
            remote.Rows.Add(new LeaderboardEntry("abc", "House Online", "", HeroClassId.Bard, 5000, 9, 0, board, true));
            var boards = new FallbackLeaderboards(remote, new LocalLeaderboards(family), family);
            BoardPage page = null;
            boards.Top(board, 10, p => page = p);
            Assert.That(page.Offline, Is.False);
            Assert.That(page.Entries.Count, Is.EqualTo(FallbackLeaderboards.MinField));
            Assert.That(page.Entries[0].House, Is.EqualTo("House Online"));
            Assert.That(page.Entries.Skip(1).All(e => e.IsRival), Is.True);
        }

        // The save

        [Test]
        public void The_live_side_survives_a_save_round_trip()
        {
            var family = LiveCoreTests.Family();
            family.Live.Refresh();
            family.Live.ClaimHearth(out _);
            Rewards.Grant(family, Reward.Sigils(80), RewardSource.Rank);
            family.Live.Buy("cloak:midnight");
            Rewards.Grant(family, Reward.Renown(5000), RewardSource.Rank);
            family.Live.Reroll(0);
            family.Record(Escape(4, 300, BossId.Galio));
            family.Live.ChampionsOf(HeroClassId.Knight);
            family.Live.QueueOutbox(family.Live.Bests.First());

            var data = family.ToSaveData();
            var back = new Progression(data);
            back.Clock = family.Clock;
            Assert.That(back.Live.PlayerId, Is.EqualTo(family.Live.PlayerId));
            Assert.That(back.Live.Sigils, Is.EqualTo(family.Live.Sigils));
            Assert.That(back.Live.Renown, Is.EqualTo(family.Live.Renown));
            Assert.That(back.Live.Rank, Is.EqualTo(family.Live.Rank));
            Assert.That(back.Live.Wardrobe.Worn(CosmeticKind.Cloak).Id, Is.EqualTo("cloak:midnight"));
            Assert.That(back.Live.Hearth.Claimed, Is.EqualTo(1));
            Assert.That(back.Live.CanClaimHearth, Is.False);
            Assert.That(back.Live.Deeds.Daily.Select(d => d.Info.Id + d.Progress), Is.EqualTo(family.Live.Deeds.Daily.Select(d => d.Info.Id + d.Progress)));
            Assert.That(back.Live.Deeds.CanReroll, Is.False);
            Assert.That(back.Live.Bests.Count, Is.EqualTo(family.Live.Bests.Count));
            Assert.That(back.Live.Ledger.Total(RewardKind.Sigils), Is.EqualTo(family.Live.Ledger.Total(RewardKind.Sigils)));
            Assert.That(back.Live.ChampionsOf(HeroClassId.Knight).Select(c => c.Score), Is.EqualTo(family.Live.ChampionsOf(HeroClassId.Knight).Select(c => c.Score)));
            Assert.That(back.Live.Outbox.Count, Is.EqualTo(1));
            Assert.That(back.Live.Refresh(), Is.False, "nothing to turn over on the same day");
        }

        [Test]
        public void An_old_save_without_a_live_block_loads_fresh()
        {
            var data = LiveCoreTests.Family().ToSaveData();
            data.live = null;
            var family = new Progression(data);
            Assert.That(family.Live.PlayerId, Has.Length.EqualTo(16));
            Assert.That(family.Live.Rank, Is.EqualTo(1));
            Assert.That(family.Live.Sigils, Is.EqualTo(0));
            family.Clock = FixedClock.On(2026, 12, 9);
            Assert.That(family.Live.Refresh(), Is.True);
            Assert.That(family.Live.Deeds.Daily.Count, Is.EqualTo(3));
        }
    }
}
