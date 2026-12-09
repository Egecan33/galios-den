using System;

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
}
