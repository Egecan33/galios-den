using System;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Modes
{
    /// <summary>
    /// The day's shared challenge. The seed comes from the date alone, so
    /// every player gets the same heir and the same den on the same day, on
    /// any platform. The heir and the den draw from separate streams, so
    /// rolling the heir never shifts the den.
    /// </summary>
    public static class DailyDen
    {
        /// <summary>Genes the day's heir always carries.</summary>
        public const int GeneCount = 2;

        /// <summary>Daily bests kept in the save; older days are dropped.</summary>
        public const int KeepDays = 60;

        /// <summary>Id of the day's heir. It never joins the family tree.</summary>
        public const int HeirId = 0;

        private const ulong DateSalt = 0x6A09E667F3BCC909UL;
        private const ulong HeirSalt = 0xBB67AE8584CAA73BUL;

        /// <summary>The date as yyyymmdd, the key for daily bests. Throws for a date that does not exist.</summary>
        public static int DateKey(int year, int month, int day)
        {
            var date = new DateTime(year, month, day);
            return date.Year * 10000 + date.Month * 100 + date.Day;
        }

        public static ulong SeedFor(int year, int month, int day) => Mix((ulong)DateKey(year, month, day) ^ DateSalt);

        /// <summary>
        /// Today's date for the Daily Den: the UTC day of <paramref name="clock"/>, the same day
        /// the live side counts (<see cref="LiveCalendar.DayIndex"/>), so the day's den, its
        /// board and the deeds all turn over together at UTC midnight, for every player on Earth.
        /// </summary>
        public static DateTime Today(ILiveClock clock) =>
            LiveCalendar.Epoch.AddDays(LiveCalendar.DayIndex((clock ?? SystemClock.Instance).UtcNow));

        /// <summary>Today's key (yyyymmdd, UTC) for the daily bests.</summary>
        public static int TodayKey(ILiveClock clock)
        {
            var today = Today(clock);
            return DateKey(today.Year, today.Month, today.Day);
        }

        /// <summary>
        /// The day's heir: a random class and two genes, from outside the
        /// family. The same heir for everyone; only the name follows
        /// <paramref name="names"/>, the pack of the player's language.
        /// </summary>
        public static Heir HeirFor(ulong seed, NamePack names = null) =>
            HeirGenerator.Stranger(HeirId, GeneCount, new SeededRandom(Mix(seed ^ HeirSalt)), names);

        /// <summary>The random stream the day's run plays from.</summary>
        public static IRandom DenRandom(ulong seed) => new SeededRandom(seed);

        /// <summary>SplitMix64's finaliser: nearby dates give unrelated seeds.</summary>
        private static ulong Mix(ulong z)
        {
            unchecked
            {
                z += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
