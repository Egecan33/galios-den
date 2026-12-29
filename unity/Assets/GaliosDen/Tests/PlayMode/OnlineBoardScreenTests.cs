using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The board screen with the online boards behind a fake transport:
    /// online rows arriving, no network, a slow network, and the switch off
    /// in Settings; and its layout on a phone and a tall screen.
    /// </summary>
    public sealed class OnlineBoardScreenTests
    {
        /// <summary>A transport the test drives: answers at once, holds the answer, or fails.</summary>
        private sealed class FakeTransport : IBoardTransport
        {
            public enum Mode
            {
                Answer,
                Hold,
                Fail,
            }

            public Mode Behaviour = Mode.Answer;
            public string Rows = "[]";
            public readonly List<string> Paths = new List<string>();
            private readonly List<Action<TransportResult>> _held = new List<Action<TransportResult>>();

            public void Post(string path, string json, Action<TransportResult> done)
            {
                Paths.Add(path);
                switch (Behaviour)
                {
                    case Mode.Fail:
                        done(TransportResult.Failed());
                        break;
                    case Mode.Hold:
                        _held.Add(done);
                        break;
                    default:
                        done(Answer(path));
                        break;
                }
            }

            public int Held => _held.Count;

            public void Release()
            {
                var held = new List<Action<TransportResult>>(_held);
                _held.Clear();
                foreach (var done in held) done(new TransportResult(true, 200, Rows));
            }

            private TransportResult Answer(string path) =>
                path == OnlineLeaderboards.SubmitPath
                    ? new TransportResult(true, 200, "{\"accepted\":true,\"new_best\":true,\"rank\":1,\"total\":3}")
                    : new TransportResult(true, 200, Rows);
        }

        private FakeTransport _transport;

        private static string Row(int rank, string house, int score, bool mine, int total) =>
            $"{{\"rank\":{rank},\"house\":\"{house}\",\"score\":{score},\"floor\":6,\"blight\":0,\"escaped\":true,\"is_mine\":{(mine ? "true" : "false")},\"total\":{total},\"server_day\":338}}";

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeTransport();
            var many = Enumerable.Range(1, 10).Select(i => Row(i, "House Online " + (char)('A' + i - 1), 5000 - i * 100, false, 12)).ToList();
            many.Add(Row(12, "House Mine", 50, true, 12));
            _transport.Rows = "[" + string.Join(",", many) + "]";
            LiveBoards.Reset();
            LiveBoards.Remote = null;
            LiveBoards.RemoteFor = family => new OnlineLeaderboards(_transport, family.Live);
        }

        [TearDown]
        public void TearDown()
        {
            LiveBoards.RemoteFor = null;
            LiveBoards.Remote = null;
            LiveBoards.Reset();
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static IEnumerator Hall(Action<Progression> prepare = null)
        {
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 2, false);
                prepare?.Invoke(family);
            });
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
            yield return UiHarness.Wait(0.4f);
        }

        private static TodaySheet OpenBoards()
        {
            var page = UiHarness.Context.Hall.DescendPage;
            page.OpenToday(TodaySheet.Page.Boards);
            var sheet = page.TodaySheet;
            sheet.ShowBoard(BoardKind.DailyDen);
            return sheet;
        }

        private static IEnumerator Until(Func<bool> done, float seconds = 20f)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
        }

        [UnityTest]
        public IEnumerator Online_rows_arrive_with_the_notice_once_and_my_line_below_the_top()
        {
            yield return Hall();
            var family = UiHarness.Context.Progression;
            Assert.That(family.OnlineBoards, Is.True, "on by default");
            var sheet = OpenBoards();
            yield return Until(() => sheet.ShownPage != null && !sheet.ShownPage.Offline);
            Assert.That(sheet.ShownPage, Is.Not.Null);
            Assert.That(sheet.ShownPage.Offline, Is.False, "the online page never arrived");
            Assert.That(sheet.ShownPage.Entries[0].House, Is.EqualTo("House Online A"));
            Assert.That(sheet.ShownPage.Player, Is.Not.Null, "my own line below the top");
            Assert.That(sheet.ShownPage.PlayerRank, Is.EqualTo(12));
            Assert.That(sheet.BoardFooter, Does.Contain("12th of 12").And.Contain("online"));
            Assert.That(sheet.BoardStatus, Is.EqualTo(OnlineRules.Notice), "the notice, the first time");
            Assert.That(_transport.Paths, Does.Contain(OnlineLeaderboards.TopPath));
            yield return UiHarness.Resolution(390, 844);
            yield return UiHarness.Capture("online-board-390x844");

            sheet.Hide();
            yield return null;
            Assert.That(family.OnlineNoticeSeen, Is.True);
            sheet = OpenBoards();
            Assert.That(sheet.ShownPage, Is.Not.Null, "the cached page shows at once");
            Assert.That(sheet.ShownPage.Offline, Is.False);
            yield return Until(() => !sheet.BoardWaiting);
            Assert.That(sheet.BoardStatus, Is.Empty, "the notice is said once");
            sheet.Hide();
        }

        [UnityTest]
        public IEnumerator On_a_thin_board_the_dens_own_houses_say_so_and_a_players_does_not()
        {
            _transport.Rows = "[" + Row(1, "House Online A", 90000, false, 2) + "," + Row(2, "House Mine", 50, true, 2) + "]";
            yield return Hall(f => f.OnlineNoticeSeen = true);
            var sheet = OpenBoards();
            yield return Until(() => sheet.ShownPage != null && !sheet.ShownPage.Offline);
            yield return Until(() => !sheet.BoardWaiting);
            Assert.That(sheet.ShownPage.Entries.Count(e => e.IsRival), Is.EqualTo(FallbackLeaderboards.MinField - 2));
            Assert.That(sheet.BoardStatus, Is.EqualTo(OnlineRules.DenHouses));
            var rows = sheet.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "Board").Cast<Transform>().Where(t => t.name == "Row" && t.gameObject.activeSelf).ToList();
            for (int i = 0; i < sheet.ShownPage.Entries.Count; i++)
            {
                var entry = sheet.ShownPage.Entries[i];
                Assert.That(rows[i].Find("House").GetComponent<TMP_Text>().text, Does.StartWith(entry.House));
                Assert.That(rows[i].Find("Detail").GetComponent<TMP_Text>().text.StartsWith(OnlineRules.DenMark, StringComparison.Ordinal), Is.EqualTo(entry.IsRival), entry.House);
            }

            yield return UiHarness.Resolution(780, 1328);
            yield return UiHarness.Wait(0.4f);
            yield return UiHarness.Capture("online-board-thin-664");
            sheet.Hide();
        }

        [UnityTest]
        public IEnumerator Without_a_network_the_board_shows_this_device_and_one_plain_line()
        {
            _transport.Behaviour = FakeTransport.Mode.Fail;
            yield return Hall(f => f.OnlineNoticeSeen = true);
            var sheet = OpenBoards();
            yield return Until(() => sheet.ShownPage != null && !sheet.BoardWaiting);
            Assert.That(sheet.ShownPage.Offline, Is.True);
            Assert.That(sheet.ShownPage.Entries.All(e => e.IsRival || e.PlayerId == UiHarness.Context.Progression.Live.PlayerId), Is.True, "only this device's board");
            Assert.That(sheet.BoardStatus, Is.EqualTo(OnlineRules.Unavailable));
            sheet.Hide();
        }

        [UnityTest]
        public IEnumerator A_slow_network_never_holds_the_board_and_it_updates_when_the_answer_comes()
        {
            _transport.Behaviour = FakeTransport.Mode.Hold;
            yield return Hall(f => f.OnlineNoticeSeen = true);
            var sheet = OpenBoards();
            yield return Until(() => sheet.ShownPage != null, 10f);
            Assert.That(sheet.ShownPage, Is.Not.Null, "the board waited for the network");
            Assert.That(sheet.ShownPage.Offline, Is.True, "this device's board first");
            Assert.That(sheet.BoardWaiting, Is.True);
            Assert.That(sheet.BoardStatus, Is.Empty, "no complaint while waiting");
            yield return Until(() => _transport.Held > 0, 5f);
            _transport.Release();
            yield return Until(() => !sheet.BoardWaiting, 5f);
            Assert.That(sheet.ShownPage.Offline, Is.False, "the online answer replaced it");
            Assert.That(sheet.ShownPage.Entries[0].House, Is.EqualTo("House Online A"));

            // Too slow: after the timeout the board says it shows this device, and a late answer changes nothing.
            sheet.Hide();
            yield return null;
            var page = UiHarness.Context.Hall.DescendPage;
            page.OpenToday(TodaySheet.Page.Boards);
            sheet = page.TodaySheet;
            sheet.ShowBoard(BoardKind.Weekly);
            yield return Until(() => !sheet.BoardWaiting, (float)FallbackLeaderboards.DefaultTimeout + 15f);
            Assert.That(sheet.BoardStatus, Is.EqualTo(OnlineRules.Unavailable));
            Assert.That(sheet.ShownPage.Offline, Is.True);
            _transport.Release();
            yield return null;
            Assert.That(sheet.ShownPage.Offline, Is.True);
            sheet.Hide();
        }

        [UnityTest]
        public IEnumerator Switched_off_in_Settings_nothing_is_sent_or_fetched()
        {
            yield return Hall(f => f.OnlineNoticeSeen = true);
            var c = UiHarness.Context;
            var family = c.Progression;
            c.Settings.Show(!family.Muted, family.ReducedMotion, online: family.OnlineBoards);
            yield return null;
            Assert.That(c.Settings.OnlineSwitch.On, Is.True);
            c.Settings.OnlineSwitch.Toggle();
            Assert.That(family.OnlineBoards, Is.False);
            c.Settings.Close();
            yield return UiHarness.Wait(0.3f);

            _transport.Paths.Clear();
            var sheet = OpenBoards();
            yield return Until(() => sheet.ShownPage != null && !sheet.BoardWaiting);
            Assert.That(sheet.ShownPage.Offline, Is.True);
            Assert.That(sheet.BoardStatus, Is.EqualTo(OnlineRules.SwitchedOff));
            Assert.That(_transport.Paths, Is.Empty, "nothing fetched");
            LiveBoards.For(family).Submit(new LeaderboardEntry(family.Live.PlayerId, "House Mine", "", null, 10, 2, 0, BoardId.Daily(family.Live.Day), true), null);
            Assert.That(_transport.Paths, Is.Empty, "nothing sent");
            Assert.That(family.Live.Outbox, Is.Empty, "nothing queued to send later");
            sheet.Hide();

            var back = new Progression(family.ToSaveData());
            Assert.That(back.OnlineBoards, Is.False, "the switch is saved");
        }

        [UnityTest]
        public IEnumerator The_board_and_the_settings_switch_fit_a_phone_and_a_tall_screen()
        {
            yield return Hall();
            var c = UiHarness.Context;
            var sheet = OpenBoards();
            yield return Until(() => sheet.ShownPage != null && !sheet.ShownPage.Offline);
            foreach (var size in new[] { new Vector2Int(390, 844), new Vector2Int(1080, 1920) })
            {
                yield return UiHarness.Resolution(size.x, size.y);
                yield return new WaitForSecondsRealtime(0.4f);
                var screen = UiHarness.Find("TodaySheet").GetComponent<RectTransform>();
                var block = sheet.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "Board");
                var status = block.Find("Status").GetComponent<TextMeshProUGUI>();
                var footer = block.Find("Footer").GetComponent<TextMeshProUGUI>();
                var rows = block.Cast<Transform>().Where(t => t.name == "Row" && t.gameObject.activeSelf).Select(t => (RectTransform)t).ToList();
                Assert.That(rows.Count, Is.GreaterThanOrEqualTo(11), size + ": ten best and my own line");
                var parts = rows.Select(r => UiHarness.LocalRect(screen, r)).ToList();
                parts.Add(UiHarness.LocalRect(screen, footer.rectTransform));
                parts.Add(UiHarness.LocalRect(screen, status.rectTransform));
                for (int i = 0; i < parts.Count; i++)
                {
                    Assert.That(parts[i].xMin >= screen.rect.xMin - 1 && parts[i].xMax <= screen.rect.xMax + 1, Is.True, size + ": part " + i + " leaves the screen sideways");
                    for (int j = i + 1; j < parts.Count; j++) Assert.That(parts[i].Overlaps(parts[j]), Is.False, size + ": parts " + i + " and " + j + " overlap");
                }

                status.ForceMeshUpdate();
                Assert.That(status.text, Is.EqualTo(OnlineRules.Notice));
                Assert.That(status.isTextOverflowing, Is.False, size + ": the notice does not fit");
                Assert.That(status.preferredHeight, Is.LessThanOrEqualTo(status.rectTransform.rect.height + 1f), size + ": the notice does not fit");
                yield return UiHarness.Capture("online-board-layout-" + size.x + "x" + size.y);
            }

            sheet.Hide();
            yield return null;
            var family = c.Progression;
            c.Settings.Show(!family.Muted, family.ReducedMotion, online: family.OnlineBoards);
            foreach (var size in new[] { new Vector2Int(390, 844), new Vector2Int(1080, 1920) })
            {
                yield return UiHarness.Resolution(size.x, size.y);
                yield return new WaitForSecondsRealtime(0.5f);
                var parts = new List<string> { "Card/LanguageRow", "Card/MusicRow", "Card/EffectsRow", "Card/Visual sound cues", "Card/Reduced motion", "Card/GraphicsRow", "Card/Tips", "Card/Online", "Card/Reset tips", "Card/BackupRow", "Card/Reset all progress", "Card/CreditsRow", "Card/Close" };
                var problems = UiHarness.Problems("Settings", parts);
                Assert.That(problems, Is.Empty, size + ": " + string.Join("; ", problems));
                var screen = UiHarness.Find("Settings").GetComponent<RectTransform>();
                var card = UiHarness.LocalRect(screen, UiHarness.Find("Settings/Card").GetComponent<RectTransform>());
                Assert.That(card.yMin >= screen.rect.yMin - 1 && card.yMax <= screen.rect.yMax + 1, Is.True, size + ": the card leaves the screen");
                var hint = UiHarness.Find("Settings/Card/Online/Hint").GetComponent<TextMeshProUGUI>();
                hint.ForceMeshUpdate();
                Assert.That(hint.isTextTruncated, Is.False, size + ": the hint is cut");
                yield return UiHarness.Capture("online-settings-" + size.x + "x" + size.y);
            }

            c.Settings.Close();
        }
    }
}
