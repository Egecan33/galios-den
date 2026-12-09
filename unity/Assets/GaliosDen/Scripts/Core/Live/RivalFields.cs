using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;

namespace GaliosDen.Core.Live
{
    /// <summary>
    /// The simulated houses that fill the boards before (and beside) any
    /// online players. Each rival is a named house with a way of playing and
    /// a family stage (a new house, a half manor, a full manor with late
    /// gear); its run is played by <see cref="RunSimulator"/> from a seed made
    /// of the board, the period and its index, so every device sees the same
    /// field on the same day. Class boards field heirs of that class; the
    /// all-time class boards have six champions whose bests only grow, season
    /// by season (see <see cref="Champion"/>).
    /// </summary>
    public static class RivalFields
    {
        public const int ClassDailyCount = 8;
        public const int WeeklyCount = 8;
        public const int SeasonCount = 8;
        public const int ChampionCount = 6;

        /// <summary>Seasons a new save simulates back for the champions; older seasons are not replayed.</summary>
        public const int ChampionHistory = 6;

        private const ulong Salt = 0x9B05688C2B3E6C1FUL;

        private sealed class Style
        {
            public Style(string name, PilotSkill skill, int target, int stage)
            {
                Name = name;
                Skill = skill;
                Target = target;
                Stage = stage;
            }

            public string Name { get; }
            public PilotSkill Skill { get; }

            /// <summary>The floor it pushes to before leaving at a gate.</summary>
            public int Target { get; }

            /// <summary>0 new house, 1 half manor and early gear, 2 half manor and mid gear, 3 full manor and late gear.</summary>
            public int Stage { get; }
        }

        private static readonly string[] Houses =
        {
            "House Ashgrove", "House Merrow", "House Oriel", "House Thorne", "House Corvin", "House Dunmere",
            "House Larkspur", "House Brack", "House Vey", "House Halloway", "House Quill", "House Sorrel",
            "House Wren", "House Galt", "House Ember", "House Pike", "House Rook", "House Faye",
            "House Morrow", "House Selk", "House Tamsin", "House Yarrow", "House Bellmont", "House Crane",
        };

        private static readonly string[] RivalTitles = { "", "", "the Wanderer", "the Bold", "the Dauntless", "the Steadfast", "the Deep Delver" };

        private static readonly Style[] Styles =
        {
            new Style("careful", PilotSkill.Human, 4, 1),
            new Style("bold", PilotSkill.Human, 6, 2),
            new Style("sharp", new PilotSkill(0.025, 0.035, 7.5), 9, 2),
            new Style("green", PilotSkill.Novice, 3, 0),
            new Style("reckless", PilotSkill.Human, 12, 1),
            new Style("timid", PilotSkill.Human, 2, 1),
            new Style("steady", new PilotSkill(0.035, 0.05, 7), 7, 3),
            new Style("veteran", new PilotSkill(0.03, 0.045, 7), 10, 3),
        };

        private static readonly Dictionary<string, LeaderboardEntry> Cache = new Dictionary<string, LeaderboardEntry>();
        private const int CacheLimit = 600;

        public static int CountFor(BoardId board)
        {
            switch (board.Kind)
            {
                case BoardKind.DailyDen: return DailyRivals.Count;
                case BoardKind.ClassDaily: return ClassDailyCount;
                case BoardKind.Weekly: return WeeklyCount;
                case BoardKind.Season: return SeasonCount;
                default: return ChampionCount;
            }
        }

        /// <summary>A board's whole field (not the all-time boards: see <see cref="HouseLive.ChampionsOf"/>).</summary>
        public static List<LeaderboardEntry> For(BoardId board)
        {
            var list = new List<LeaderboardEntry>();
            int n = CountFor(board);
            for (int i = 0; i < n; i++) list.Add(Rival(board, i));
            return list;
        }

        /// <summary>One rival's entry on a board.</summary>
        public static LeaderboardEntry Rival(BoardId board, int index)
        {
            string key = board.Key + "#" + index;
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var entry = Play(board, index);
            if (Cache.Count >= CacheLimit) Cache.Clear();
            Cache[key] = entry;
            return entry;
        }

        private static LeaderboardEntry Play(BoardId board, int index)
        {
            if (board.Kind == BoardKind.DailyDen)
            {
                var date = LiveCalendar.DateOf(board.Period);
                var daily = DailyRivals.Play(date.Year, date.Month, date.Day, index);
                return new LeaderboardEntry("rival:" + board.Key + ":" + index, daily.House, string.Empty, null, daily.Score, daily.Floor, 0, board, daily.Escaped, true, daily.Style);
            }

            if (board.Kind == BoardKind.ClassAllTime) throw new ArgumentException("All-time fields are the champions'.", nameof(board));

            ulong seed = LiveRandom.Hash(board.Period, index, Salt ^ (ulong)board.Kind * 0x632BE59BD9B4E019UL ^ (ulong)(board.Class.HasValue ? (int)board.Class.Value + 1 : 0) * 0x8CB92BA72F3D8DD7UL);
            var style = Styles[(int)(seed % (ulong)Styles.Length)];
            if (board.Kind == BoardKind.Season && style.Stage < 2) style = Styles[6 + (int)(seed % 2)];
            var heroClass = board.Class ?? HeroClassCatalog.All[(int)((seed >> 8) % (ulong)HeroClassCatalog.All.Count)].Id;
            string house = Houses[(int)((seed >> 16) % (ulong)Houses.Length)];
            string title = RivalTitles[(int)((seed >> 24) % (ulong)RivalTitles.Length)];
            var run = Simulate(heroClass, style.Stage, style.Skill, style.Target, seed);
            int score = LiveScore.Open(run.Stats.FloorsCleared, run.DeepestCleared, run.Stats.DistinctBossesDefeated, run.GoldBanked, 0);
            if (board.Kind == BoardKind.Weekly) score = (int)Math.Round(score * WeeklyThemes.ForWeek(board.Period).WeeklyScaleFor(heroClass));
            return new LeaderboardEntry("rival:" + board.Key + ":" + index, house, title, heroClass, score, run.Floor, 0, board, run.Escaped, true, style.Name);
        }

        /// <summary>
        /// A champion of a class: a long-standing house whose season run is
        /// played with a family stage that grows with the season number. Its
        /// all-time best is the best of its season runs, so it never falls.
        /// </summary>
        public static int ChampionSeasonScore(HeroClassId heroClass, int champion, int season, out int floor, out bool escaped)
        {
            ulong seed = LiveRandom.Hash(season, champion, Salt ^ 0xC4CEB9FE1A3F5B2DUL ^ (ulong)((int)heroClass + 1) * 0x2545F4914F6CDD1DUL);
            int stage = Math.Min(3, 1 + Math.Max(0, season) / 4 + champion % 2);
            var skill = champion < 2 ? new PilotSkill(0.025, 0.035, 7.5) : champion < 4 ? new PilotSkill(0.03, 0.045, 7) : PilotSkill.Human;
            int target = 6 + champion + Math.Min(6, Math.Max(0, season) / 3);
            var run = Simulate(heroClass, stage, skill, target, seed);
            floor = run.Floor;
            escaped = run.Escaped;
            return LiveScore.Open(run.Stats.FloorsCleared, run.DeepestCleared, run.Stats.DistinctBossesDefeated, run.GoldBanked, 0);
        }

        public static string ChampionHouse(HeroClassId heroClass, int champion) => Houses[(int)(LiveRandom.Hash((int)heroClass, champion, Salt) % (ulong)Houses.Length)];

        public static string ChampionTitle(int champion) => champion == 0 ? "the Undying" : champion < 3 ? "the Deep Delver" : "the Dauntless";

        private static SimulatedRun Simulate(HeroClassId heroClass, int stage, PilotSkill skill, int target, ulong seed)
        {
            var heir = HeirGenerator.Stranger(1, 2, new SeededRandom(seed ^ 0x51ED));
            var manor = stage == 0 ? SimFamilies.NewManor() : stage == 3 ? SimFamilies.FullManor() : SimFamilies.HalfManor();
            IReadOnlyList<GearItem> gear = stage == 0 ? Array.Empty<GearItem>() : stage == 1 ? SimFamilies.EarlyGear() : stage == 2 ? SimFamilies.MidGear() : SimFamilies.LateGear();
            var profile = HeroProfileBuilder.For(heir)
                .WithClass(heroClass)
                .WithManor(manor)
                .WithHeirlooms(stage == 3 ? SimFamilies.ThreeHeirlooms : Array.Empty<HeirloomId>())
                .WithGear(gear)
                .ForMode(GameModeId.Bloodline)
                .Build();
            var setup = new RunSetup(profile, seed, GameModeId.Bloodline);
            return RunSimulator.Simulate(setup, skill, BotPolicy.Pushing(target), seed * 31UL + 7);
        }
    }
}
