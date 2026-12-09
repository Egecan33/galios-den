using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The online boards: the payload, the rules mirrored from the server, the JSON, the merge with the local board, the retry queue and the cache.</summary>
    public sealed class OnlineBoardTests
    {
        private const int Day = 338;
        private const string Device = "3f2a9c1e-7b4d-4e8a-9c3b-1d2e3f4a5b6c";

        /// <summary>A transport that records every POST and answers when told to.</summary>
        private sealed class FakeTransport : IBoardTransport
        {
            public readonly List<(string Path, string Json)> Posts = new List<(string, string)>();
            public readonly Queue<Action<TransportResult>> Waiting = new Queue<Action<TransportResult>>();
            public Func<string, string, TransportResult> Answer;

            public void Post(string path, string json, Action<TransportResult> done)
            {
                Posts.Add((path, json));
                if (Answer == null) Waiting.Enqueue(done);
                else done(Answer(path, json));
            }
        }

        private static Progression Family()
        {
            var family = LiveCoreTests.Family();
            OnlineRules.SetDeviceIdMaker(() => Device);
            family.Live.DeviceId = Device;
            return family;
        }

        private static LeaderboardEntry Entry(Progression family, BoardId board, int score, int floor = 4, bool escaped = true, int blight = 0, string house = "House Vey") =>
            new LeaderboardEntry(family.Live.PlayerId, house, "the Bold", board.Class, score, floor, blight, board, escaped);

        private static string Row(int rank, string house, long score, bool mine, int total, int floor = 5, bool escaped = true) =>
            $"{{\"rank\":{rank},\"house\":\"{house}\",\"score\":{score},\"floor\":{floor},\"blight\":0,\"escaped\":{(escaped ? "true" : "false")},\"is_mine\":{(mine ? "true" : "false")},\"total\":{total},\"server_day\":{Day}}}";

        [TearDown]
        public void RestoreIds() => OnlineRules.SetDeviceIdMaker(null);

        // The device id and the settings

        [Test]
        public void A_new_device_id_is_a_random_lower_case_v4_guid()
        {
            OnlineRules.SetDeviceIdMaker(null);
            string a = OnlineRules.NewDeviceId(), b = OnlineRules.NewDeviceId();
            Assert.That(OnlineRules.IsDeviceId(a), Is.True, a);
            Assert.That(a, Is.Not.EqualTo(b));
            Assert.That(OnlineRules.IsDeviceId("3F2A9C1E-7B4D-4E8A-9C3B-1D2E3F4A5B6C"), Is.False, "upper case");
            Assert.That(OnlineRules.IsDeviceId("3f2a9c1e-7b4d-1e8a-9c3b-1d2e3f4a5b6c"), Is.False, "not version 4");
            Assert.That(OnlineRules.IsDeviceId("0123456789abcdef"), Is.False, "the player id is not a device id");
            Assert.That(OnlineRules.IsDeviceId(null), Is.False);
        }

        [Test]
        public void The_device_id_and_the_online_switch_survive_a_save_and_old_saves_get_them()
        {
            var family = Family();
            Assert.That(family.OnlineBoards, Is.True, "on by default");
            Assert.That(family.OnlineNoticeSeen, Is.False);
            family.OnlineBoards = false;
            family.OnlineNoticeSeen = true;
            var back = new Progression(family.ToSaveData());
            Assert.That(back.Live.DeviceId, Is.EqualTo(Device));
            Assert.That(back.OnlineBoards, Is.False);
            Assert.That(back.OnlineNoticeSeen, Is.True);

            var old = family.ToSaveData();
            old.live.deviceId = null;
            old.settings.onlineOff = false;
            OnlineRules.SetDeviceIdMaker(null);
            var fresh = new Progression(old);
            Assert.That(fresh.Live.DeviceId, Is.Null, "no id until something is sent");
            string made = fresh.Live.EnsureDeviceId();
            Assert.That(OnlineRules.IsDeviceId(made), Is.True);
            Assert.That(made, Is.Not.EqualTo(Device));
            Assert.That(fresh.Live.EnsureDeviceId(), Is.EqualTo(made));
            Assert.That(new Progression(fresh.ToSaveData()).Live.DeviceId, Is.EqualTo(made));
            Assert.That(fresh.OnlineBoards, Is.True);
        }

        // The payload

        [Test]
        public void A_submit_sends_the_device_id_board_and_run_and_nothing_else()
        {
            var family = Family();
            var entry = Entry(family, BoardId.ClassToday(HeroClassId.Bard, Day), 1234, 6, false, 3, "House D'Arc-Vey");
            string json = ScorePayload.From(entry, Device).ToJson();
            Assert.That(json, Is.EqualTo("{\"p_device\":\"" + Device + "\",\"p_board\":\"class_day\",\"p_class\":\"Bard\",\"p_period\":338,\"p_house\":\"House D'Arc-Vey\",\"p_score\":1234,\"p_floor\":6,\"p_blight\":3,\"p_escaped\":false}"));
            Assert.That(json, Does.Not.Contain(family.Live.PlayerId), "the save's player id stays on the device");
            Assert.That(json, Does.Not.Contain("the Bold"), "titles are not sent");
            var daily = ScorePayload.From(Entry(family, BoardId.Daily(Day), 10), Device).ToJson();
            Assert.That(daily, Does.Contain("\"p_board\":\"daily\",\"p_class\":null,\"p_period\":338"));
            Assert.That(ScorePayload.TopJson(BoardId.ClassEver(HeroClassId.Knight), 10, Device),
                Is.EqualTo("{\"p_board\":\"class_all\",\"p_class\":\"Knight\",\"p_period\":0,\"p_limit\":10,\"p_device\":\"" + Device + "\"}"));
            Assert.That(ScorePayload.TopJson(BoardId.Week(48), 5, null), Does.EndWith("\"p_device\":null}"));
        }

        // The rules (the same as the server's)

        [Test]
        public void Periods_are_today_or_yesterday_by_the_board_kind()
        {
            Assert.That(OnlineRules.AcceptsPeriod(BoardId.Daily(Day), Day), Is.True);
            Assert.That(OnlineRules.AcceptsPeriod(BoardId.Daily(Day - 1), Day), Is.True, "a late submit");
            Assert.That(OnlineRules.AcceptsPeriod(BoardId.Daily(Day - 2), Day), Is.False);
            Assert.That(OnlineRules.AcceptsPeriod(BoardId.Daily(Day + 1), Day), Is.False);
            Assert.That(OnlineRules.AcceptsPeriod(BoardId.Week(LiveCalendar.WeekOf(Day)), Day), Is.True);
            int monday = LiveCalendar.FirstDayOfWeek(LiveCalendar.WeekOf(Day));
            Assert.That(OnlineRules.AcceptsPeriod(BoardId.Week(LiveCalendar.WeekOf(Day) - 1), monday), Is.True, "last week, on Monday");
            Assert.That(OnlineRules.AcceptsPeriod(BoardId.Week(LiveCalendar.WeekOf(Day) - 1), monday + 1), Is.False);
            Assert.That(OnlineRules.AcceptsPeriod(BoardId.SeasonBoard(LiveCalendar.SeasonOf(Day)), Day), Is.True);
            Assert.That(OnlineRules.AcceptsPeriod(BoardId.ClassEver(HeroClassId.Brute), Day), Is.True);
        }

        [TestCase("House Vey", true)]
        [TestCase("House D'Arc-Vey", true)]
        [TestCase("House Şahin Öz", true)]
        [TestCase("House Ab", true)]
        [TestCase("House A", false)]
        [TestCase("House Abcdefghijklmnopq", false)]
        [TestCase("House Vey7", false)]
        [TestCase("House <b>Vey</b>", false)]
        [TestCase("House Vey  Two", false)]
        [TestCase("House -Vey", false)]
        [TestCase("House Vey'", false)]
        [TestCase("Vey", false)]
        [TestCase("House Вей", false)]
        public void House_names_follow_the_game_s_own_rule(string house, bool ok) => Assert.That(OnlineRules.IsHouse(house), Is.EqualTo(ok));

        [Test]
        public void Every_name_the_game_cleans_is_one_the_server_takes()
        {
            foreach (var typed in new[] { "vey", "d'arc-vey", "inci", "Şahin öz", "Mueller", "ab", "Ærøskøbing" })
            {
                Assert.That(HouseName.Clean(typed, out string name, "tr"), Is.EqualTo(HouseNameCheck.Ok), typed);
                Assert.That(OnlineRules.IsHouse("House " + name), Is.True, name);
            }
        }

        [Test]
        public void Score_bounds_follow_the_rules_and_match_the_server_formula()
        {
            // The same numbers as private.max_gold and private.max_score in the migration.
            Assert.That(OnlineRules.MaxGold(1), Is.EqualTo(3500 * 1.3).Within(1e-6));
            Assert.That(OnlineRules.MaxGold(9), Is.EqualTo(3500 * 1.69 * 45).Within(1e-6));
            Assert.That(OnlineRules.MaxBosses(2), Is.EqualTo(0));
            Assert.That(OnlineRules.MaxBosses(15), Is.EqualTo(5));
            Assert.That(OnlineRules.MaxBosses(18), Is.EqualTo(6));
            Assert.That(OnlineRules.MaxScore(BoardKind.Weekly, 3, 10), Is.EqualTo((300 + 300 + OnlineRules.MaxGold(3) / 2) * 2 * 1.15 + 1).Within(1e-6));

            // Real runs fit: the best open score a run can make on a floor, at the highest Blight, stays inside.
            for (int floor = 1; floor <= OnlineRules.MaxFloor; floor++)
            {
                int open = LiveScore.Open(floor, floor, OnlineRules.MaxBosses(floor), (int)Math.Min(int.MaxValue / 4, OnlineRules.MaxGold(floor)), OnlineRules.MaxBlight);
                Assert.That(open, Is.LessThanOrEqualTo(OnlineRules.MaxScore(BoardKind.Season, floor, OnlineRules.MaxBlight)), "floor " + floor);
            }

            // The biggest bound still fits the game's int scores.
            Assert.That(OnlineRules.MaxScore(BoardKind.Weekly, OnlineRules.MaxFloor, OnlineRules.MaxBlight), Is.GreaterThan(int.MaxValue / 2.0),
                "a bound, not a target: deep runs are never refused for their score");
        }

        [Test]
        public void The_client_refuses_what_the_server_would_refuse()
        {
            var family = Family();
            string Check(LeaderboardEntry e, string device = Device) => OnlineRules.Check(ScorePayload.From(e, device), Day);
            Assert.That(Check(Entry(family, BoardId.Daily(Day), 400)), Is.Null);
            Assert.That(Check(Entry(family, BoardId.Daily(Day), 400), "nope"), Is.EqualTo("device"));
            Assert.That(Check(Entry(family, BoardId.Daily(Day - 2), 400)), Is.EqualTo("period"));
            Assert.That(Check(Entry(family, BoardId.Daily(Day), 400, house: "House 1337")), Is.EqualTo("house"));
            Assert.That(Check(Entry(family, BoardId.Daily(Day), 50000, 1)), Is.EqualTo("bounds"));
            Assert.That(Check(Entry(family, BoardId.Daily(Day), 10, 3, false)), Is.EqualTo("bounds"), "the Daily Den scores nothing after a death");
            Assert.That(Check(Entry(family, BoardId.Daily(Day), 10, 3, true, 2)), Is.EqualTo("bounds"), "no Blight on the fair board");
            Assert.That(Check(Entry(family, BoardId.Week(LiveCalendar.WeekOf(Day)), 700, 3, false, 5)), Is.Null);
            Assert.That(Check(Entry(family, BoardId.Daily(Day), 0, 0)), Is.EqualTo("bounds"), "floor 0");
        }

        // The JSON

        [Test]
        public void Board_rows_and_submit_answers_are_read_and_junk_is_not()
        {
            var rows = OnlineJson.Rows("[" + Row(1, "House \\\"Q\\\" \\u00d6z", 9000, false, 2) + ", " + Row(2, "House Vey", 120, true, 2, 3, false) + "]");
            Assert.That(rows, Has.Count.EqualTo(2));
            Assert.That(rows[0].House, Is.EqualTo("House \"Q\" Öz"));
            Assert.That(rows[0].Score, Is.EqualTo(9000));
            Assert.That(rows[1].IsMine, Is.True);
            Assert.That(rows[1].Escaped, Is.False);
            Assert.That(rows[1].Floor, Is.EqualTo(3));
            Assert.That(rows[1].ServerDay, Is.EqualTo(Day));
            Assert.That(OnlineJson.Rows("[]"), Is.Empty);

            var answer = OnlineJson.Submit("{\"accepted\": true, \"reason\": null, \"new_best\": true, \"rank\": 4, \"total\": 9, \"server_day\": 338}");
            Assert.That(answer.Accepted && answer.NewBest, Is.True);
            Assert.That(answer.Rank, Is.EqualTo(4));
            Assert.That(OnlineJson.Submit("{\"accepted\":false,\"reason\":\"bounds\",\"server_day\":338}").Reason, Is.EqualTo("bounds"));

            foreach (var junk in new[] { null, "", "<html>502</html>", "{\"message\":\"no\"}", "[1,2]", "[{\"rank\":1}]", "[{", "{\"accepted\":tru}" })
            {
                Assert.That(OnlineJson.Rows(junk), Is.Null, junk ?? "null");
            }

            Assert.That(OnlineJson.Submit("[]"), Is.Null);
        }

        // The client over a transport

        [Test]
        public void A_good_submit_is_posted_once_and_its_answer_read()
        {
            var family = Family();
            var transport = new FakeTransport { Answer = (p, j) => new TransportResult(true, 200, "{\"accepted\":true,\"reason\":null,\"new_best\":true,\"rank\":2,\"total\":5,\"server_day\":338}") };
            var online = new SupabaseLeaderboards(transport, family.Live);
            SubmitResult result = null;
            online.Submit(Entry(family, BoardId.Daily(Day), 400), r => result = r);
            Assert.That(transport.Posts.Single().Path, Is.EqualTo(SupabaseLeaderboards.SubmitPath));
            Assert.That(result.Accepted && result.NewBest && !result.Offline, Is.True);
            Assert.That(result.RankAfter, Is.EqualTo(2));
            Assert.That(online.ServerDay, Is.EqualTo(Day));
        }

        [Test]
        public void A_submit_the_server_would_refuse_is_never_sent_nor_queued()
        {
            var family = Family();
            var transport = new FakeTransport();
            var boards = new FallbackLeaderboards(new SupabaseLeaderboards(transport, family.Live), new LocalLeaderboards(family), family);
            SubmitResult result = null;
            boards.Submit(Entry(family, BoardId.Daily(Day), 99999, 1), r => result = r);
            Assert.That(transport.Posts, Is.Empty);
            Assert.That(result.Accepted, Is.False);
            Assert.That(result.Error, Is.EqualTo("bounds"));
            Assert.That(family.Live.Outbox, Is.Empty);
            Assert.That(family.Live.BestOn(BoardId.Daily(Day)).Score, Is.EqualTo(99999), "kept on this device all the same");
        }

        [Test]
        public void Failed_submits_wait_in_the_retry_queue_and_refusals_do_not()
        {
            var family = Family();
            var transport = new FakeTransport { Answer = (p, j) => TransportResult.Failed() };
            var boards = new FallbackLeaderboards(new SupabaseLeaderboards(transport, family.Live), new LocalLeaderboards(family), family);
            var daily = BoardId.Daily(Day);
            var week = BoardId.Week(LiveCalendar.WeekOf(Day));
            boards.Submit(Entry(family, daily, 400), null);
            transport.Answer = (p, j) => new TransportResult(true, 503, "busy");
            boards.Submit(Entry(family, week, 500, 3, false), null);
            Assert.That(family.Live.Outbox.Select(e => e.BoardKey), Is.EquivalentTo(new[] { daily.Key, week.Key }), "no answer and a 503 both wait");
            Assert.That(boards.Offline, Is.True);

            // The queue survives a save.
            var back = new Progression(family.ToSaveData());
            Assert.That(back.Live.Outbox.Count, Is.EqualTo(2));

            // A refusal (here the gateway's 400, then the server's own) is not queued again; a rate limit is.
            transport.Answer = (p, j) => new TransportResult(true, 400, "{\"message\":\"bad\"}");
            boards.Flush();
            Assert.That(family.Live.Outbox, Is.Empty);
            transport.Answer = (p, j) => new TransportResult(true, 200, "{\"accepted\":false,\"reason\":\"rate\",\"server_day\":338}");
            boards.Submit(Entry(family, daily, 450), null);
            Assert.That(family.Live.Outbox.Count, Is.EqualTo(1), "a rate limit is tried again later");
            transport.Answer = (p, j) => new TransportResult(true, 200, "{\"accepted\":true,\"new_best\":true,\"rank\":1,\"total\":1,\"server_day\":338}");
            boards.Flush();
            Assert.That(family.Live.Outbox, Is.Empty);
            Assert.That(boards.Offline, Is.False);
        }

        [Test]
        public void A_silent_network_answers_from_this_device_after_the_timeout()
        {
            var family = Family();
            var transport = new FakeTransport();
            var boards = new FallbackLeaderboards(new SupabaseLeaderboards(transport, family.Live), new LocalLeaderboards(family), family, 3);
            var board = BoardId.Daily(Day);
            BoardPage page = null;
            int calls = 0;
            boards.Tick(0);
            boards.Top(board, 10, p =>
            {
                page = p;
                calls++;
            });
            boards.Tick(2.9);
            Assert.That(page, Is.Null);
            boards.Tick(3.1);
            Assert.That(page.Offline, Is.True);
            Assert.That(page.Entries.All(e => e.IsRival || e.PlayerId == family.Live.PlayerId), Is.True, "only this device's board");
            transport.Waiting.Dequeue()(new TransportResult(true, 200, "[]"));
            Assert.That(calls, Is.EqualTo(1), "a late answer is dropped");
        }

        // The merge

        [Test]
        public void The_player_s_line_is_always_shown_even_before_the_server_has_it()
        {
            var family = Family();
            var board = BoardId.Daily(Day);
            var rows = new List<OnlineRow>();
            for (int i = 1; i <= 12; i++) rows.Add(new OnlineRow { Rank = i, House = "House R" + i, Score = 2000 - i * 100, Floor = 5, Escaped = true, Total = 12 });

            // Not on the server, not on this device: no line.
            var page = OnlineMerge.Page(board, rows.Take(10).ToList(), null, family.Live.PlayerId, 10);
            Assert.That(page.PlayerRank, Is.Zero);
            Assert.That(page.Entries.Count, Is.EqualTo(10));

            // Only on this device (offline when it ran): placed where it would rank.
            var mine = Entry(family, board, 1450);
            page = OnlineMerge.Page(board, rows.Take(10).ToList(), mine, family.Live.PlayerId, 10);
            Assert.That(page.PlayerRank, Is.EqualTo(6));
            Assert.That(page.Entries[5].PlayerId, Is.EqualTo(family.Live.PlayerId));
            Assert.That(page.Entries.Count, Is.EqualTo(10));
            Assert.That(page.Total, Is.EqualTo(13));

            // Low on the server: the page's own line below the top.
            var low = new List<OnlineRow>(rows.Take(10)) { new OnlineRow { Rank = 40, House = "House Vey", Score = 50, Floor = 2, Escaped = true, IsMine = true, Total = 44 } };
            page = OnlineMerge.Page(board, low, Entry(family, board, 50, 2), family.Live.PlayerId, 10);
            Assert.That(page.PlayerRank, Is.EqualTo(40));
            Assert.That(page.Player.Score, Is.EqualTo(50));
            Assert.That(page.Entries.Any(e => e.PlayerId == family.Live.PlayerId), Is.False);

            // The server has an older best than this device: this device's wins.
            page = OnlineMerge.Page(board, low, Entry(family, board, 1950), family.Live.PlayerId, 10);
            Assert.That(page.PlayerRank, Is.EqualTo(1));
            Assert.That(page.Entries[0].Score, Is.EqualTo(1950));
            Assert.That(page.Total, Is.EqualTo(44));

            // Other houses never carry anything but their name and run.
            Assert.That(page.Entries.Skip(1).All(e => e.PlayerId.StartsWith("online:") && e.Title == string.Empty), Is.True);
        }

        [Test]
        public void An_online_page_is_cached_and_a_thin_one_filled_with_rivals()
        {
            var family = Family();
            var board = BoardId.Daily(Day);
            var transport = new FakeTransport { Answer = (p, j) => new TransportResult(true, 200, "[" + Row(1, "House Online", 900, false, 2) + "," + Row(2, "House Vey", 300, true, 2) + "]") };
            var boards = new FallbackLeaderboards(new SupabaseLeaderboards(transport, family.Live), new LocalLeaderboards(family), family);
            Assert.That(boards.Cache.Get(board), Is.Null);
            BoardPage page = null;
            boards.Top(board, 10, p => page = p);
            Assert.That(page.Offline, Is.False);
            Assert.That(page.Entries[0].House, Is.EqualTo("House Online"));
            Assert.That(page.Entries.Count(e => e.PlayerId == family.Live.PlayerId), Is.EqualTo(1));
            Assert.That(page.Entries.Count, Is.EqualTo(FallbackLeaderboards.MinField));
            Assert.That(page.Entries.Count(e => e.IsRival), Is.EqualTo(FallbackLeaderboards.MinField - 2));
            Assert.That(boards.Cache.Get(board), Is.SameAs(page));

            // A failed fetch keeps the cache and answers offline.
            transport.Answer = (p, j) => TransportResult.Failed();
            BoardPage again = null;
            boards.Top(board, 10, p => again = p);
            Assert.That(again.Offline, Is.True);
            Assert.That(boards.Cache.Get(board), Is.SameAs(page));
        }
    }
}
