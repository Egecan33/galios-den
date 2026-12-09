using System;

namespace GaliosDen.Core.Live
{
    /// <summary>
    /// Where the live side reads the time. The game uses the device clock
    /// (<see cref="SystemClock"/>); tests hand in a <see cref="FixedClock"/>.
    /// Everything is in UTC, so every player on Earth shares the same day.
    /// </summary>
    public interface ILiveClock
    {
        DateTime UtcNow { get; }
    }

    /// <summary>The device clock, read as UTC.</summary>
    public sealed class SystemClock : ILiveClock
    {
        public static readonly SystemClock Instance = new SystemClock();

        public DateTime UtcNow => DateTime.UtcNow;
    }

    /// <summary>A clock that says what it is told: for tests and the simulator.</summary>
    public sealed class FixedClock : ILiveClock
    {
        public FixedClock(DateTime utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTime UtcNow { get; set; }

        /// <summary>A clock at noon UTC on a date.</summary>
        public static FixedClock On(int year, int month, int day) => new FixedClock(new DateTime(year, month, day, 12, 0, 0, DateTimeKind.Utc));

        public void AddDays(int days) => UtcNow = UtcNow.AddDays(days);
    }

    /// <summary>
    /// Day, week and season numbers counted from one fixed Monday, so a day,
    /// a week and a season always start together on the same UTC midnight.
    /// Day 0 is Monday 5 January 2026; weeks are 7 days and seasons 28.
    /// </summary>
    public static class LiveCalendar
    {
        public const int DaysPerWeek = 7;
        public const int DaysPerSeason = 28;

        /// <summary>Day 0: Monday 5 January 2026, 00:00 UTC.</summary>
        public static readonly DateTime Epoch = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);

        public static int DayIndex(DateTime utc)
        {
            var date = utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : utc;
            return (int)Math.Floor((date.Date - Epoch).TotalDays);
        }

        public static int WeekOf(int day) => FloorDiv(day, DaysPerWeek);

        public static int SeasonOf(int day) => FloorDiv(day, DaysPerSeason);

        /// <summary>0 on Mondays, 6 on Sundays.</summary>
        public static int DayOfWeek(int day) => day - WeekOf(day) * DaysPerWeek;

        /// <summary>0 on a season's first day, 27 on its last.</summary>
        public static int DayOfSeason(int day) => day - SeasonOf(day) * DaysPerSeason;

        public static DateTime DateOf(int day) => Epoch.AddDays(day);

        /// <summary>yyyymmdd of a day, the key the Daily Den uses.</summary>
        public static int DateKey(int day)
        {
            var date = DateOf(day);
            return date.Year * 10000 + date.Month * 100 + date.Day;
        }

        /// <summary>The first day of a week or a season.</summary>
        public static int FirstDayOfWeek(int week) => week * DaysPerWeek;

        public static int FirstDayOfSeason(int season) => season * DaysPerSeason;

        /// <summary>Whole hours until the next UTC midnight, for a calm "new deeds in 5h" line.</summary>
        public static int HoursToNextDay(DateTime utc) => Math.Max(0, (int)Math.Ceiling((utc.Date.AddDays(1) - utc).TotalHours));

        public static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
    }

    /// <summary>
    /// The calendar never moves backwards. The device clock is trusted, but
    /// the latest day ever seen is remembered: a clock set back still reads
    /// as that day, so a day already claimed stays claimed. A clock that is
    /// more than <see cref="ForgiveDays"/> behind is a broken clock or a long
    /// trip with a reset phone, not a trick: the guard then follows the
    /// device again, and nothing claimed can be claimed twice because every
    /// claim is kept by its day number.
    /// </summary>
    public sealed class ClockGuard
    {
        /// <summary>A clock this many days behind the latest day seen is believed again.</summary>
        public const int ForgiveDays = 30;

        /// <summary>The latest day seen; int.MinValue before the first look.</summary>
        public int LatestDay { get; private set; } = int.MinValue;

        /// <summary>Set when the last reading was behind the latest day seen.</summary>
        public bool ClockWasBehind { get; private set; }

        /// <summary>The day to play: the device's day, or the latest seen when the device is a little behind.</summary>
        public int Today(ILiveClock clock)
        {
            if (clock == null) throw new ArgumentNullException(nameof(clock));
            return Observe(LiveCalendar.DayIndex(clock.UtcNow));
        }

        public int Observe(int deviceDay)
        {
            ClockWasBehind = LatestDay != int.MinValue && deviceDay < LatestDay;
            if (deviceDay >= LatestDay || LatestDay - deviceDay > ForgiveDays)
            {
                LatestDay = deviceDay;
                return deviceDay;
            }

            return LatestDay;
        }

        internal void Restore(int latestDay) => LatestDay = latestDay;
    }
}
