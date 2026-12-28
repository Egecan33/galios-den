using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;

namespace GaliosDen.Core.Lineage
{
    /// <summary>What happened at the manor while someone was below.</summary>
    public enum ChronicleKind
    {
        /// <summary>The years passed: the step's first line.</summary>
        YearsPassed,

        /// <summary>An unwed adult married on their own.</summary>
        Wedding,

        /// <summary>A child was born to a couple.</summary>
        Birth,

        /// <summary>A child of the blood turned sixteen and may go down.</summary>
        ComingOfAge,

        /// <summary>Someone died at home of old age.</summary>
        DeathOfAge,

        /// <summary>No one of the blood was left: a cousin of a cadet branch answered the summons.</summary>
        CadetSummoned,

        /// <summary>A teacher took a pupil.</summary>
        LessonsBegun,

        /// <summary>A pupil finished their lessons.</summary>
        LessonsFinished,

        /// <summary>Lessons stopped: the teacher died, or the pupil went down first.</summary>
        LessonsCutShort,

        /// <summary>Someone went down and did not come home: how the house went on.</summary>
        Missed,
    }

    /// <summary>
    /// One line of "Meanwhile at the manor": what, when, who. Text is in the
    /// game's voice and complete, so the screen and the tests read the same.
    /// </summary>
    public sealed class ChronicleEvent
    {
        public ChronicleEvent(ChronicleKind kind, int year, int personId, int otherId, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("A chronicle line needs words.", nameof(text));
            Kind = kind;
            Year = year;
            PersonId = personId;
            OtherId = otherId;
            Text = text;
        }

        public ChronicleKind Kind { get; }

        /// <summary>The year of the house it happened in.</summary>
        public int Year { get; }

        /// <summary>Who it happened to (the child, the bride or groom, the dead); -1 for the years' line.</summary>
        public int PersonId { get; }

        /// <summary>The other person in it (the spouse, a parent); -1 when none.</summary>
        public int OtherId { get; }

        public string Text { get; }

        public override string ToString() => Text;
    }

    /// <summary>The chronicle in one line, for the run summary.</summary>
    public static class ChronicleDigest
    {
        /// <summary>
        /// "4 years pass at home: it is Year 13 of the House. 1 birth, 1 wedding."
        /// Null when no years passed.
        /// </summary>
        public static string Line(int years, int year, IReadOnlyList<ChronicleEvent> chronicle)
        {
            if (years <= 0) return null;
            int births = 0, weddings = 0, deaths = 0, ofAge = 0, cadets = 0;
            if (chronicle != null)
            {
                foreach (var line in chronicle)
                {
                    switch (line.Kind)
                    {
                        case ChronicleKind.Birth: births++; break;
                        case ChronicleKind.Wedding: weddings++; break;
                        case ChronicleKind.DeathOfAge: deaths++; break;
                        case ChronicleKind.ComingOfAge: ofAge++; break;
                        case ChronicleKind.CadetSummoned: cadets++; break;
                    }
                }
            }

            var parts = new List<string>();
            Count(parts, births, "birth", "births");
            Count(parts, weddings, "wedding", "weddings");
            Count(parts, ofAge, "came of age", "came of age");
            Count(parts, deaths, "death", "deaths");
            Count(parts, cadets, "cousin summoned", "cousins summoned");
            if (parts.Count == 0) return (years == 1 ? "1 year passes" : years + " years pass") + $" at home: it is Year {year}.";
            return Loc.Format(years == 1 ? "{0} year passes at home: it is Year {1}. {counts}." : "{0} years pass at home: it is Year {1}. {counts}.",
                ("0", years), ("1", year), ("counts", Loc.Join(", ", parts)));
        }

        private static void Count(List<string> parts, int n, string one, string many)
        {
            if (n > 0) parts.Add(n + " " + (n == 1 ? one : many));
        }
    }
}
