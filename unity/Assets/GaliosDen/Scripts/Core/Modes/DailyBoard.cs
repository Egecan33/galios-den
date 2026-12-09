using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;

namespace GaliosDen.Core.Modes
{
    /// <summary>One line of the day's board: a house, what it banked and how deep it went.</summary>
    public sealed class BoardEntry
    {
        public BoardEntry(string house, string style, int score, int floor, bool escaped, bool isPlayer)
        {
            House = house ?? throw new ArgumentNullException(nameof(house));
            Style = style ?? string.Empty;
            Score = Math.Max(0, score);
            Floor = Math.Max(0, floor);
            Escaped = escaped;
            IsPlayer = isPlayer;
        }

        public string House { get; }

        /// <summary>How the house plays ("careful", "reckless"); empty for the player.</summary>
        public string Style { get; }

        /// <summary>Gold banked: the Daily Den's score. A fall banks nothing.</summary>
        public int Score { get; }

        /// <summary>The floor the run ended on; 0 when unknown (the player's saved best keeps only the score).</summary>
        public int Floor { get; }

        public bool Escaped { get; }
        public bool IsPlayer { get; }

        /// <summary>One short line under the house name: "Escaped floor 4", "Fell on floor 6".</summary>
        public string Detail => Floor <= 0 ? (IsPlayer ? "Your best today" : string.Empty)
            : (Escaped ? "Escaped floor " : "Fell on floor ") + Floor;
    }

    /// <summary>
    /// Rival houses that play the same Daily Den as the player: the same heir,
    /// the same den, the same seed. Their runs are simulated from the date
    /// alone, so every player sees the same rivals and the same scores on the
    /// same day, offline and on any platform. They give the day's board a
    /// field to beat before any online scores exist.
    /// </summary>
    public static class DailyRivals
    {
        private sealed class Rival
        {
            public Rival(string house, string style, PilotSkill skill, Func<BotPolicy> policy)
            {
                House = house;
                Style = style;
                Skill = skill;
                Policy = policy;
            }

            public string House { get; }
            public string Style { get; }
            public PilotSkill Skill { get; }
            public Func<BotPolicy> Policy { get; }
        }

        private const ulong RivalSalt = 0x3C6EF372FE94F82BUL;

        // Hands between Novice and Perfect, and every way of judging when to leave. A day's heir has no manor
        // and no gear, so the second boss (floor 6) is a wall for most hands: only the sharp and the reckless try it.
        private static readonly Rival[] Roster =
        {
            new Rival("House Ashgrove", "careful", PilotSkill.Human, () => BotPolicy.Pushing(4)),
            new Rival("House Merrow", "bold", PilotSkill.Human, () => BotPolicy.Pushing(5)),
            new Rival("House Oriel", "sharp", new PilotSkill(0.025, 0.035, 7.5), () => BotPolicy.Pushing(8)),
            new Rival("House Thorne", "green", PilotSkill.Novice, BotPolicy.Sensible),
            new Rival("House Corvin", "reckless", PilotSkill.Human, () => BotPolicy.Pushing(12)),
            new Rival("House Dunmere", "timid", PilotSkill.Human, () => BotPolicy.Pushing(2)),
            new Rival("House Larkspur", "steady", new PilotSkill(0.035, 0.05, 7), BotPolicy.Sensible),
            new Rival("House Brack", "greedy", new PilotSkill(0.06, 0.09, 5.5), () => BotPolicy.Pushing(int.MaxValue)),
            new Rival("House Vey", "dodger", PilotSkill.Human.Preferring(DefenseKind.Dodge), () => BotPolicy.Pushing(5)),
        };

        public static int Count => Roster.Length;

        /// <summary>One rival's run of the day's den. Deterministic for the date and the index.</summary>
        public static BoardEntry Play(int year, int month, int day, int index)
        {
            if (index < 0 || index >= Roster.Length) throw new ArgumentOutOfRangeException(nameof(index));
            var rival = Roster[index];
            var setup = RunSetup.ForDaily(new Progression(), year, month, day);
            ulong pilotSeed = DailyDen.SeedFor(year, month, day) ^ RivalSalt ^ ((ulong)(index + 1) * 0x9E3779B97F4A7C15UL);
            var run = RunSimulator.Simulate(setup, rival.Skill, rival.Policy(), pilotSeed);
            return new BoardEntry(rival.House, rival.Style, ModeCatalog.Score(run.Report), run.Floor, run.Escaped, false);
        }

        /// <summary>Every rival's run of the day.</summary>
        public static IReadOnlyList<BoardEntry> PlayAll(int year, int month, int day) =>
            Enumerable.Range(0, Roster.Length).Select(i => Play(year, month, day, i)).ToList();
    }

    /// <summary>Orders the day's board and places the player on it.</summary>
    public static class DailyBoard
    {
        /// <summary>Best first: more gold banked, then escaped before fallen, then deeper.</summary>
        public static IReadOnlyList<BoardEntry> Rank(IEnumerable<BoardEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            return entries
                .OrderByDescending(e => e.Score)
                .ThenByDescending(e => e.Escaped)
                .ThenByDescending(e => e.Floor)
                .ThenBy(e => e.IsPlayer ? 0 : 1)
                .ToList();
        }

        /// <summary>The rivals plus the player's best of the day (if they have played), ranked.</summary>
        public static IReadOnlyList<BoardEntry> With(IEnumerable<BoardEntry> rivals, string house, int playerBest, bool played)
        {
            if (rivals == null) throw new ArgumentNullException(nameof(rivals));
            var all = rivals.ToList();
            if (played) all.Add(new BoardEntry(string.IsNullOrEmpty(house) ? "Your house" : house, string.Empty, playerBest, 0, playerBest > 0, true));
            return Rank(all);
        }

        /// <summary>1-based place of the player on a ranked board; 0 when they are not on it.</summary>
        public static int PlaceOfPlayer(IReadOnlyList<BoardEntry> ranked)
        {
            if (ranked == null) throw new ArgumentNullException(nameof(ranked));
            for (int i = 0; i < ranked.Count; i++)
            {
                if (ranked[i].IsPlayer) return i + 1;
            }

            return 0;
        }
    }
}
