using System.Diagnostics;
using System.Linq;
using GaliosDen.Core.Modes;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class DailyBoardTests
    {
        [Test]
        public void Rivals_play_the_same_den_the_same_way_on_the_same_day()
        {
            var watch = Stopwatch.StartNew();
            var first = DailyRivals.PlayAll(2026, 12, 9);
            long ms = watch.ElapsedMilliseconds;
            var again = DailyRivals.PlayAll(2026, 12, 9);
            TestContext.WriteLine("nine rivals simulated in " + ms + " ms: " + string.Join(", ", first.Select(e => e.House + " " + e.Score + " " + e.Detail)));
            Assert.That(first.Count, Is.EqualTo(DailyRivals.Count));
            Assert.That(first.Select(e => e.Score + "/" + e.Floor).SequenceEqual(again.Select(e => e.Score + "/" + e.Floor)), Is.True);
            Assert.That(first.All(e => e.Floor >= 1 && !e.IsPlayer), Is.True);
        }

        [Test]
        public void The_daily_den_turns_over_with_the_live_day_at_utc_midnight()
        {
            // 23:30 UTC is already tomorrow east of Greenwich and still today in the west: the den follows UTC, like Today and the deeds.
            var late = new Live.FixedClock(new System.DateTime(2026, 12, 9, 23, 30, 0, System.DateTimeKind.Utc));
            Assert.That(DailyDen.Today(late), Is.EqualTo(new System.DateTime(2026, 12, 9)));
            Assert.That(DailyDen.TodayKey(late), Is.EqualTo(20261209));
            Assert.That(DailyDen.Today(late), Is.EqualTo(Live.LiveCalendar.Epoch.AddDays(Live.LiveCalendar.DayIndex(late.UtcNow))), "the den's day is the live side's day");

            late.UtcNow = late.UtcNow.AddMinutes(31);
            Assert.That(DailyDen.TodayKey(late), Is.EqualTo(20261210), "a new den at UTC midnight");
            Assert.That(Live.LiveCalendar.DayIndex(late.UtcNow) - Live.LiveCalendar.DayIndex(new System.DateTime(2026, 12, 9, 12, 0, 0, System.DateTimeKind.Utc)), Is.EqualTo(1));

            // A local reading of the same instant gives the same day.
            var local = new Live.FixedClock(late.UtcNow.ToLocalTime());
            Assert.That(DailyDen.TodayKey(local), Is.EqualTo(20261210));
            Assert.That(DailyDen.TodayKey(null), Is.EqualTo(DailyDen.TodayKey(Live.SystemClock.Instance)));
        }

        [Test]
        public void Another_day_gives_another_board()
        {
            var a = DailyRivals.PlayAll(2026, 12, 9).Select(e => e.Score + "/" + e.Floor);
            var b = DailyRivals.PlayAll(2026, 12, 10).Select(e => e.Score + "/" + e.Floor);
            Assert.That(a.SequenceEqual(b), Is.False);
        }

        [Test]
        public void The_field_spreads_out_over_a_week()
        {
            var days = Enumerable.Range(1, 7).SelectMany(d => DailyRivals.PlayAll(2026, 11, d)).ToList();
            Assert.That(days.Count(e => e.Escaped && e.Score > 0), Is.GreaterThan(days.Count / 4), "rivals almost never bank");
            Assert.That(days.Count(e => !e.Escaped), Is.GreaterThan(0), "no rival ever falls");
            Assert.That(days.Select(e => e.Score).Distinct().Count(), Is.GreaterThan(days.Count / 4), "scores bunch up");
        }

        [Test]
        public void The_board_ranks_gold_first_and_places_the_player()
        {
            var rivals = new[]
            {
                new BoardEntry("House A", "x", 120, 3, true, false),
                new BoardEntry("House B", "x", 0, 6, false, false),
                new BoardEntry("House C", "x", 300, 5, true, false),
            };
            var board = DailyBoard.With(rivals, "House of Oral", 150, true);
            Assert.That(board.Select(e => e.House).ToArray(), Is.EqualTo(new[] { "House C", "House of Oral", "House A", "House B" }));
            Assert.That(DailyBoard.PlaceOfPlayer(board), Is.EqualTo(2));
            Assert.That(DailyBoard.PlaceOfPlayer(DailyBoard.With(rivals, "House of Oral", 0, false)), Is.EqualTo(0));
            Assert.That(board[3].Detail, Is.EqualTo("Fell on floor 6"));
            Assert.That(board[0].Detail, Is.EqualTo("Escaped floor 5"));
        }
    }
}
