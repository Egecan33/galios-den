using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Live
{
    /// <summary>
    /// The score of an open run, and the one seam for the Pact of Damnation:
    /// every open board multiplies by the run's Blight through here.
    /// </summary>
    public static class LiveScore
    {
        public const int PerFloorCleared = 50;
        public const int PerDepth = 50;
        public const int PerBoss = 300;

        /// <summary>Gold banked is worth half a point a coin.</summary>
        public const int GoldPerPoint = 2;

        /// <summary>Each Blight level adds this share to an open score.</summary>
        public const double BlightStep = 0.1;

        /// <summary>The run's Blight level: the pact it was sworn under (0 for none).</summary>
        public static int BlightOf(RunSummary s) => s == null ? 0 : s.Blight;

        public static double Multiplier(int blight) => 1 + BlightStep * Math.Max(0, blight);

        /// <summary>
        /// An open run's score: 50 a floor cleared, 50 a floor of depth reached
        /// (the deepest floor cleared), 300 a different boss beaten and half
        /// the gold banked, times the Blight multiplier. A board keeps a
        /// house's best single run, so repeating floor 1 never adds up.
        /// </summary>
        public static int Open(int floorsCleared, int deepestCleared, int distinctBosses, int banked, int blight)
        {
            double raw = PerFloorCleared * Math.Max(0, floorsCleared)
                + PerDepth * Math.Max(0, deepestCleared)
                + PerBoss * Math.Max(0, distinctBosses)
                + Math.Max(0, banked) / (double)GoldPerPoint;
            return (int)Math.Round(raw * Multiplier(blight), MidpointRounding.AwayFromZero);
        }

        public static int Open(RunReport report, RunSummary summary)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            bool escaped = report.Outcome == RunOutcome.Escaped;
            int deepest = escaped ? report.Floor : report.Floor - 1;
            int banked = escaped ? report.GoldCarried : 0;
            return Open(report.Stats.FloorsCleared, deepest, report.Stats.DistinctBossesDefeated, banked, summary == null ? 0 : BlightOf(summary));
        }

        /// <summary>Whether a mode's runs go on the open boards (the class, weekly and season boards).</summary>
        public static bool FeedsOpenBoards(GameModeId mode) => mode == GameModeId.Bloodline;
    }

    /// <summary>Which board.</summary>
    public enum BoardKind
    {
        /// <summary>The Daily Den: fair, the same heir and den for all.</summary>
        DailyDen,

        /// <summary>One class, one day.</summary>
        ClassDaily,

        /// <summary>One class, all time.</summary>
        ClassAllTime,

        Weekly,
        Season,
    }

    /// <summary>
    /// Fair boards give everyone the same heir and nothing from home; open
    /// boards let the family bring its manor, gear, rank perks and pact.
    /// </summary>
    public enum BoardFamily
    {
        Fair,
        Open,
    }

    /// <summary>A board and its period: a day, a week, a season, or all time.</summary>
    public readonly struct BoardId : IEquatable<BoardId>
    {
        public BoardId(BoardKind kind, int period, HeroClassId? heroClass = null)
        {
            Kind = kind;
            Period = kind == BoardKind.ClassAllTime ? 0 : period;
            Class = kind == BoardKind.ClassDaily || kind == BoardKind.ClassAllTime ? heroClass ?? HeroClassId.Knight : (HeroClassId?)null;
        }

        public BoardKind Kind { get; }

        /// <summary>The live day (daily boards), week, or season index; 0 for all time.</summary>
        public int Period { get; }

        public HeroClassId? Class { get; }

        public BoardFamily Family => Kind == BoardKind.DailyDen ? BoardFamily.Fair : BoardFamily.Open;

        /// <summary>Stable text key: "daily:340", "class:Bard:day:340", "class:Bard:all", "week:48", "season:12".</summary>
        public string Key
        {
            get
            {
                switch (Kind)
                {
                    case BoardKind.DailyDen: return "daily:" + Period;
                    case BoardKind.ClassDaily: return "class:" + Class + ":day:" + Period;
                    case BoardKind.ClassAllTime: return "class:" + Class + ":all";
                    case BoardKind.Weekly: return "week:" + Period;
                    default: return "season:" + Period;
                }
            }
        }

        public string Title
        {
            get
            {
                switch (Kind)
                {
                    case BoardKind.DailyDen: return "Daily Den";
                    case BoardKind.ClassDaily: return Class + ", today";
                    case BoardKind.ClassAllTime: return Class + ", all time";
                    case BoardKind.Weekly: return "This week";
                    default: return "This season";
                }
            }
        }

        public static BoardId Daily(int day) => new BoardId(BoardKind.DailyDen, day);

        public static BoardId ClassToday(HeroClassId heroClass, int day) => new BoardId(BoardKind.ClassDaily, day, heroClass);

        public static BoardId ClassEver(HeroClassId heroClass) => new BoardId(BoardKind.ClassAllTime, 0, heroClass);

        public static BoardId Week(int week) => new BoardId(BoardKind.Weekly, week);

        public static BoardId SeasonBoard(int season) => new BoardId(BoardKind.Season, season);

        public static bool TryParse(string key, out BoardId board)
        {
            board = default;
            if (string.IsNullOrEmpty(key)) return false;
            var parts = key.Split(':');
            int n;
            switch (parts[0])
            {
                case "daily" when parts.Length == 2 && int.TryParse(parts[1], out n):
                    board = Daily(n);
                    return true;
                case "week" when parts.Length == 2 && int.TryParse(parts[1], out n):
                    board = Week(n);
                    return true;
                case "season" when parts.Length == 2 && int.TryParse(parts[1], out n):
                    board = SeasonBoard(n);
                    return true;
                case "class" when parts.Length >= 3 && Enum.TryParse(parts[1], out HeroClassId c) && Enum.IsDefined(typeof(HeroClassId), c):
                    if (parts[2] == "all")
                    {
                        board = ClassEver(c);
                        return true;
                    }

                    if (parts.Length == 4 && parts[2] == "day" && int.TryParse(parts[3], out n))
                    {
                        board = ClassToday(c, n);
                        return true;
                    }

                    return false;
                default:
                    return false;
            }
        }

        public bool Equals(BoardId other) => Kind == other.Kind && Period == other.Period && Class == other.Class;

        public override bool Equals(object obj) => obj is BoardId other && Equals(other);

        public override int GetHashCode() => Key.GetHashCode();

        public override string ToString() => Key;
    }

    /// <summary>
    /// One line of a board, as a local or online board stores it: who, the
    /// score and how it was made. A house is shown by its name and title,
    /// never by anything personal.
    /// </summary>
    public sealed class LeaderboardEntry
    {
        public LeaderboardEntry(string playerId, string house, string title, HeroClassId? heroClass, int score, int floor, int blight, BoardId board, bool escaped, bool isRival = false, string style = null,
            int resumes = 0)
        {
            Resumes = Math.Max(0, resumes);
            PlayerId = playerId ?? throw new ArgumentNullException(nameof(playerId));
            House = string.IsNullOrEmpty(house) ? "A nameless house" : house;
            Title = title ?? string.Empty;
            Class = heroClass;
            Score = Math.Max(0, score);
            Floor = Math.Max(0, floor);
            Blight = Math.Max(0, blight);
            Board = board;
            Escaped = escaped;
            IsRival = isRival;
            Style = style ?? string.Empty;
        }

        /// <summary>The anonymous id saved with the family; "rival:..." for a simulated house.</summary>
        public string PlayerId { get; }

        public string House { get; }

        /// <summary>The title worn ("the Bold"), or empty.</summary>
        public string Title { get; }

        public HeroClassId? Class { get; }

        public int Score { get; }

        /// <summary>The floor the run ended on.</summary>
        public int Floor { get; }

        public int Blight { get; }

        public BoardId Board { get; }

        public string BoardKey => Board.Key;

        public int Period => Board.Period;

        public bool Escaped { get; }

        /// <summary>A simulated house of the offline field.</summary>
        public bool IsRival { get; }

        /// <summary>A rival's way of playing ("careful", "reckless"); empty for players.</summary>
        public string Style { get; }

        /// <summary>
        /// Times the run behind this score was continued after the game was
        /// closed. A continued run counts in full; the number is kept beside
        /// the score so a board can show it (unity/DESIGN.md, "Continuing a descent").
        /// </summary>
        public int Resumes { get; }

        /// <summary>The house with its title: "House Vey the Bold".</summary>
        public string Display => string.IsNullOrEmpty(Title) ? House : House + " " + Title;

        public string Detail => Floor <= 0 ? string.Empty : (Escaped ? "Escaped floor " : "Fell on floor ") + Floor;
    }

    /// <summary>A ranked slice of a board.</summary>
    public sealed class BoardPage
    {
        public BoardPage(BoardId board, IReadOnlyList<LeaderboardEntry> entries, int firstRank, int playerRank, int total, bool offline, LeaderboardEntry player = null)
        {
            Player = player;
            Board = board;
            Entries = entries ?? Array.Empty<LeaderboardEntry>();
            FirstRank = Math.Max(1, firstRank);
            PlayerRank = playerRank;
            Total = total;
            Offline = offline;
        }

        public BoardId Board { get; }

        /// <summary>Best first.</summary>
        public IReadOnlyList<LeaderboardEntry> Entries { get; }

        /// <summary>The rank of <see cref="Entries"/>[0].</summary>
        public int FirstRank { get; }

        /// <summary>The player's rank on the whole board; 0 when not on it.</summary>
        public int PlayerRank { get; }

        public int Total { get; }

        /// <summary>Served by the local boards because the online ones did not answer.</summary>
        public bool Offline { get; }

        /// <summary>The player's own line when it is below <see cref="Entries"/> (online pages); null otherwise.</summary>
        public LeaderboardEntry Player { get; }
    }

    /// <summary>What a submission did.</summary>
    public sealed class SubmitResult
    {
        public SubmitResult(bool accepted, bool newBest, int rankBefore, int rankAfter, IReadOnlyList<string> overtaken, bool offline, string error = null)
        {
            Accepted = accepted;
            NewBest = newBest;
            RankBefore = rankBefore;
            RankAfter = rankAfter;
            Overtaken = overtaken ?? Array.Empty<string>();
            Offline = offline;
            Error = error;
        }

        public bool Accepted { get; }

        /// <summary>The entry beat the house's best on that board.</summary>
        public bool NewBest { get; }

        /// <summary>Rank before, 0 when the house was not on the board.</summary>
        public int RankBefore { get; }

        public int RankAfter { get; }

        /// <summary>Houses passed, best first.</summary>
        public IReadOnlyList<string> Overtaken { get; }

        public bool MovedUp => NewBest && RankAfter > 0 && (RankBefore == 0 || RankAfter < RankBefore);

        public bool Offline { get; }

        /// <summary>Why a remote board refused or failed; null on success.</summary>
        public string Error { get; }
    }

    /// <summary>
    /// The boards, asynchronous so an online service can stand behind them:
    /// every call answers once through its callback, now (the local boards)
    /// or later (a network). See docs/LEADERBOARDS.md.
    /// </summary>
    public interface ILeaderboards
    {
        void Submit(LeaderboardEntry entry, Action<SubmitResult> done);

        void Top(BoardId board, int count, Action<BoardPage> done);

        /// <summary>The player's line with <paramref name="radius"/> lines above and below.</summary>
        void Around(BoardId board, string playerId, int radius, Action<BoardPage> done);
    }

    /// <summary>Orders a board: higher score, then escaped, then deeper, then players before rivals.</summary>
    public static class BoardRanking
    {
        public static List<LeaderboardEntry> Rank(IEnumerable<LeaderboardEntry> entries) =>
            entries.OrderByDescending(e => e.Score)
                .ThenByDescending(e => e.Escaped)
                .ThenByDescending(e => e.Floor)
                .ThenBy(e => e.IsRival ? 1 : 0)
                .ThenBy(e => e.PlayerId, StringComparer.Ordinal)
                .ToList();

        /// <summary>1-based rank of a player id; 0 when absent.</summary>
        public static int RankOf(IReadOnlyList<LeaderboardEntry> ranked, string playerId)
        {
            for (int i = 0; i < ranked.Count; i++)
            {
                if (ranked[i].PlayerId == playerId) return i + 1;
            }

            return 0;
        }

        public static BoardPage Slice(BoardId board, List<LeaderboardEntry> ranked, int from, int count, string playerId, bool offline)
        {
            from = Math.Max(0, Math.Min(from, Math.Max(0, ranked.Count - 1)));
            int n = Math.Max(0, Math.Min(count, ranked.Count - from));
            return new BoardPage(board, ranked.GetRange(from, n), from + 1, RankOf(ranked, playerId), ranked.Count, offline);
        }
    }

    /// <summary>
    /// The boards on this device: the rival field (simulated houses) plus
    /// the family's own best on each board, saved with the family. It
    /// answers at once. The fields are cached for the session; the game can
    /// warm them a rival at a time with <see cref="WarmOne"/> so no frame
    /// pays for a whole field.
    /// </summary>
    public sealed class LocalLeaderboards : ILeaderboards
    {
        private readonly Progression _family;
        private readonly Dictionary<string, List<LeaderboardEntry>> _fields = new Dictionary<string, List<LeaderboardEntry>>();
        private readonly Dictionary<string, int> _warming = new Dictionary<string, int>();

        public LocalLeaderboards(Progression family)
        {
            _family = family ?? throw new ArgumentNullException(nameof(family));
        }

        /// <summary>Whether a board's rival field is ready without simulating.</summary>
        public bool IsWarm(BoardId board) => _fields.ContainsKey(board.Key);

        /// <summary>Simulates one more rival of a board's field. True when the field is complete.</summary>
        public bool WarmOne(BoardId board)
        {
            if (_fields.ContainsKey(board.Key)) return true;
            if (board.Kind == BoardKind.ClassAllTime)
            {
                Field(board);
                return true;
            }

            _warming.TryGetValue(board.Key, out int next);
            if (next >= RivalFields.CountFor(board))
            {
                Field(board);
                _warming.Remove(board.Key);
                return true;
            }

            RivalFields.Rival(board, next);
            _warming[board.Key] = next + 1;
            return false;
        }

        /// <summary>The rivals of a board, simulated on first use.</summary>
        public IReadOnlyList<LeaderboardEntry> Field(BoardId board)
        {
            if (_fields.TryGetValue(board.Key, out var field)) return field;
            field = board.Kind == BoardKind.ClassAllTime
                ? _family.Live.ChampionsOf(board.Class.Value)
                : RivalFields.For(board);
            _fields[board.Key] = field;
            return field;
        }

        /// <summary>The whole board, ranked: the field and the family's best.</summary>
        public List<LeaderboardEntry> Board(BoardId board)
        {
            var all = new List<LeaderboardEntry>(Field(board));
            var mine = _family.Live.BestOn(board);
            if (mine != null) all.Add(mine);
            return BoardRanking.Rank(all);
        }

        public void Submit(LeaderboardEntry entry, Action<SubmitResult> done)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            var before = Board(entry.Board);
            int rankBefore = BoardRanking.RankOf(before, entry.PlayerId);
            var old = _family.Live.BestOn(entry.Board);
            bool newBest = _family.Live.KeepBest(entry);
            var after = Board(entry.Board);
            int rankAfter = BoardRanking.RankOf(after, entry.PlayerId);
            var passed = new List<string>();
            if (newBest)
            {
                int oldScore = old?.Score ?? -1;
                foreach (var e in Field(entry.Board))
                {
                    if (e.Score >= oldScore && e.Score < entry.Score) passed.Add(e.Display);
                }
            }

            done?.Invoke(new SubmitResult(true, newBest, rankBefore, rankAfter, passed, true));
        }

        public void Top(BoardId board, int count, Action<BoardPage> done)
        {
            var ranked = Board(board);
            done?.Invoke(BoardRanking.Slice(board, ranked, 0, count, _family.Live.PlayerId, true));
        }

        public void Around(BoardId board, string playerId, int radius, Action<BoardPage> done)
        {
            var ranked = Board(board);
            int rank = BoardRanking.RankOf(ranked, playerId);
            int from = rank <= 0 ? Math.Max(0, ranked.Count - radius - 1) : Math.Max(0, rank - 1 - radius);
            done?.Invoke(BoardRanking.Slice(board, ranked, from, radius * 2 + 1, playerId, true));
        }
    }

    /// <summary>
    /// An online board with the local boards behind it. Each call goes to
    /// <c>remote</c>; if no answer comes within the timeout (or it fails),
    /// the local answer is used, marked offline. A short online board (the
    /// first hours of a day) is filled up with the local rivals. Submissions
    /// are always kept locally first, then sent; the ones that fail wait in
    /// the family's outbox and are sent again later. The game calls
    /// <see cref="Tick"/> every frame with its clock.
    /// </summary>
    public sealed class FallbackLeaderboards : ILeaderboards
    {
        /// <summary>Seconds a remote call may take before the local answer is used.</summary>
        public const double DefaultTimeout = 4;

        /// <summary>A remote page with fewer houses than this is filled with local rivals.</summary>
        public const int MinField = 8;

        private sealed class Pending
        {
            public double Deadline;
            public Action Expire;
            public bool Done;
        }

        private readonly ILeaderboards _remote;
        private readonly LocalLeaderboards _local;
        private readonly Progression _family;
        private readonly double _timeout;
        private readonly List<Pending> _pending = new List<Pending>();
        private double _now;

        public FallbackLeaderboards(ILeaderboards remote, LocalLeaderboards local, Progression family, double timeout = DefaultTimeout)
        {
            _remote = remote;
            _local = local ?? throw new ArgumentNullException(nameof(local));
            _family = family ?? throw new ArgumentNullException(nameof(family));
            _timeout = timeout;
        }

        /// <summary>True once a remote call has timed out or failed, until one succeeds.</summary>
        public bool Offline { get; private set; }

        /// <summary>Whether an online service stands behind these boards (off when the player switched it off).</summary>
        public bool HasRemote => _remote != null;

        /// <summary>The last online page of each board this session, so a board opens at once with it.</summary>
        public OnlineBoardCache Cache { get; } = new OnlineBoardCache();

        /// <summary>Calls waiting for the network.</summary>
        public int Waiting => _pending.Count;

        /// <summary>Expires calls past their deadline and retries the outbox when online.</summary>
        public void Tick(double nowSeconds)
        {
            _now = nowSeconds;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var p = _pending[i];
                if (p.Done)
                {
                    _pending.RemoveAt(i);
                    continue;
                }

                if (_now < p.Deadline) continue;
                p.Done = true;
                _pending.RemoveAt(i);
                Offline = true;
                p.Expire();
            }
        }

        /// <summary>Sends the outbox again (call when the game regains focus or the network).</summary>
        public void Flush()
        {
            if (_remote == null) return;
            foreach (var entry in _family.Live.TakeOutbox()) SendRemote(entry, null);
        }

        public void Submit(LeaderboardEntry entry, Action<SubmitResult> done)
        {
            SubmitResult local = null;
            _local.Submit(entry, r => local = r);
            if (_remote == null)
            {
                done?.Invoke(local);
                return;
            }

            SendRemote(entry, remote => done?.Invoke(remote ?? local));
        }

        private void SendRemote(LeaderboardEntry entry, Action<SubmitResult> done)
        {
            var call = Begin(() =>
            {
                _family.Live.QueueOutbox(entry);
                done?.Invoke(null);
            });
            _remote.Submit(entry, r =>
            {
                if (call.Done) return;
                call.Done = true;
                if (r == null || !r.Accepted)
                {
                    Offline = r == null || r.Offline;
                    if (r == null || r.Offline) _family.Live.QueueOutbox(entry);
                    done?.Invoke(r);
                    return;
                }

                Offline = false;
                done?.Invoke(r);
            });
        }

        public void Top(BoardId board, int count, Action<BoardPage> done) =>
            Ask(board, done, d => _remote.Top(board, count, d), d => _local.Top(board, count, d), count);

        public void Around(BoardId board, string playerId, int radius, Action<BoardPage> done) =>
            Ask(board, done, d => _remote.Around(board, playerId, radius, d), d => _local.Around(board, playerId, radius, d), radius * 2 + 1);

        private void Ask(BoardId board, Action<BoardPage> done, Action<Action<BoardPage>> remote, Action<Action<BoardPage>> local, int count)
        {
            if (_remote == null)
            {
                local(done);
                return;
            }

            var call = Begin(() => local(done));
            remote(page =>
            {
                if (call.Done) return;
                call.Done = true;
                if (page == null || page.Offline)
                {
                    Offline = true;
                    local(done);
                    return;
                }

                Offline = false;
                var shown = page.Total < MinField ? Padded(board, page, count) : page;
                Cache.Put(shown);
                done?.Invoke(shown);
            });
        }

        /// <summary>A thin online board with the local rivals added (marked as rivals), so the first players of a day are not alone.</summary>
        private BoardPage Padded(BoardId board, BoardPage page, int count)
        {
            var all = new List<LeaderboardEntry>(page.Entries);
            if (page.Player != null) all.Add(page.Player);
            foreach (var rival in _local.Field(board))
            {
                if (all.Count >= MinField) break;
                all.Add(rival);
            }

            var ranked = BoardRanking.Rank(all);
            return BoardRanking.Slice(board, ranked, 0, count, _family.Live.PlayerId, false);
        }

        private Pending Begin(Action expire)
        {
            var p = new Pending { Deadline = _now + _timeout, Expire = expire };
            _pending.Add(p);
            return p;
        }
    }
}
