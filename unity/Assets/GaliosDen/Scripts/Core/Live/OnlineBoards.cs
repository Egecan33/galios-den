using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GaliosDen.Core.Lineage;

namespace GaliosDen.Core.Live
{
    /// <summary>
    /// The online boards' rules, the same as the server's (backend/cloudflare/src/rules.js):
    /// which boards and periods exist, what a house name may be and the most a
    /// run can score on a floor. The client checks a submit with them first, so
    /// it never sends (or queues) what the server would refuse.
    /// </summary>
    public static class OnlineRules
    {
        /// <summary>The deepest floor a submit may claim. The den is endless; no run reaches this.</summary>
        public const int MaxFloor = 99;

        /// <summary>The Pact's highest Blight (every condition at its last rank).</summary>
        public const int MaxBlight = 50;

        /// <summary>The most gold a floor can pay, per floor of depth: five elite-rat-sized kills with every gold bonus (see docs/LEADERBOARDS.md).</summary>
        public const double GoldPerFloorDepth = 3500;

        /// <summary>The Whispering Idol's kill-gold multiplier; a run meets at most one per nine floors, plus one.</summary>
        public const double IdolScale = 1.3;

        public const double WeeklyBonus = 1.15;

        /// <summary>The sentence the board shows the first time it goes online.</summary>
        public const string Notice = "Your house name and score are shared on the online board.";

        /// <summary>The one line a board shows when the online board did not answer.</summary>
        public const string Unavailable = "Online board unavailable; showing this device only.";

        /// <summary>The line a board shows when the player turned Online off.</summary>
        public const string SwitchedOff = "Online is off in Settings; showing this device only.";

        /// <summary>The mark in the row of a simulated house, on a board where players' houses can stand beside it.</summary>
        public const string DenMark = "Of the den";

        /// <summary>The line under an online board that simulated houses help to fill.</summary>
        public const string DenHouses = "Houses \"of the den\" are the game's own, until more players come.";

        private static Func<string> _newDeviceId = () => Guid.NewGuid().ToString("D");

        /// <summary>A new random device id (a version 4 GUID, lower case).</summary>
        public static string NewDeviceId() => _newDeviceId();

        /// <summary>Replaces the id maker (tests); null restores the random one.</summary>
        public static void SetDeviceIdMaker(Func<string> maker) => _newDeviceId = maker ?? (() => Guid.NewGuid().ToString("D"));

        /// <summary>A lower-case version 4 GUID: "xxxxxxxx-xxxx-4xxx-[89ab]xxx-xxxxxxxxxxxx".</summary>
        public static bool IsDeviceId(string id)
        {
            if (id == null || id.Length != 36) return false;
            for (int i = 0; i < 36; i++)
            {
                char c = id[i];
                bool dash = i == 8 || i == 13 || i == 18 || i == 23;
                if (dash)
                {
                    if (c != '-') return false;
                    continue;
                }

                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            }

            return id[14] == '4' && "89ab".IndexOf(id[19]) >= 0;
        }

        /// <summary>The server's name of a board kind.</summary>
        public static string BoardName(BoardKind kind)
        {
            switch (kind)
            {
                case BoardKind.DailyDen: return "daily";
                case BoardKind.ClassDaily: return "class_day";
                case BoardKind.ClassAllTime: return "class_all";
                case BoardKind.Weekly: return "week";
                default: return "season";
            }
        }

        /// <summary>The class a board is about, as the server writes it ("" for boards of every class).</summary>
        public static string ClassName(BoardId board) => board.Class.HasValue ? board.Class.Value.ToString() : string.Empty;

        /// <summary>The periods a board takes on <paramref name="day"/>: today's, and yesterday's for late submits.</summary>
        public static bool AcceptsPeriod(BoardId board, int day)
        {
            switch (board.Kind)
            {
                case BoardKind.DailyDen:
                case BoardKind.ClassDaily:
                    return board.Period == day || board.Period == day - 1;
                case BoardKind.Weekly:
                    return board.Period == LiveCalendar.WeekOf(day) || board.Period == LiveCalendar.WeekOf(day - 1);
                case BoardKind.Season:
                    return board.Period == LiveCalendar.SeasonOf(day) || board.Period == LiveCalendar.SeasonOf(day - 1);
                default:
                    return board.Period == 0;
            }
        }

        /// <summary>The most gold a run that ended on <paramref name="floor"/> can carry out.</summary>
        public static double MaxGold(int floor)
        {
            if (floor < 1) return 0;
            return GoldPerFloorDepth * Math.Pow(IdolScale, floor / 9 + 1) * floor * (floor + 1) / 2.0;
        }

        /// <summary>Bosses a run can have beaten by <paramref name="floor"/>: one every third floor up to the First Keeper, then Ultimate Gabalio.</summary>
        public static int MaxBosses(int floor) => Math.Min(5, Math.Max(0, floor) / 3) + (floor >= 18 ? 1 : 0);

        /// <summary>The most a run that ended on <paramref name="floor"/> can score on a board of <paramref name="kind"/>.</summary>
        public static double MaxScore(BoardKind kind, int floor, int blight)
        {
            if (kind == BoardKind.DailyDen) return MaxGold(floor);
            double raw = (LiveScore.PerFloorCleared + LiveScore.PerDepth) * (double)floor + LiveScore.PerBoss * MaxBosses(floor) + MaxGold(floor) / LiveScore.GoldPerPoint;
            return raw * LiveScore.Multiplier(blight) * (kind == BoardKind.Weekly ? WeeklyBonus : 1) + 1;
        }

        /// <summary>"House " and a name of 2 to 16 drawn letters, with single spaces, hyphens or apostrophes between them.</summary>
        public static bool IsHouse(string house)
        {
            const string prefix = "House ";
            if (house == null || !house.StartsWith(prefix, StringComparison.Ordinal)) return false;
            int length = house.Length - prefix.Length;
            if (length < HouseName.MinLength || length > HouseName.MaxLength) return false;
            bool lastWasJoiner = true;
            for (int i = prefix.Length; i < house.Length; i++)
            {
                char c = house[i];
                bool joiner = c == ' ' || c == '-' || c == '\'';
                if (joiner)
                {
                    if (lastWasJoiner) return false;
                }
                else if (!NameLetters.IsDrawn(c) || !char.IsLetter(c))
                {
                    return false;
                }

                lastWasJoiner = joiner;
            }

            return !lastWasJoiner;
        }

        /// <summary>
        /// Why the server would refuse <paramref name="p"/> on <paramref name="day"/>
        /// ("device", "board", "period", "house", "bounds"), or null when it
        /// would take it. The server also refuses floods ("rate") and shows a
        /// name with a blocked word as "House Nameless"; those it decides alone.
        /// </summary>
        public static string Check(ScorePayload p, int day)
        {
            if (p == null || !IsDeviceId(p.Device)) return "device";
            if (p.Board.Kind == BoardKind.ClassDaily || p.Board.Kind == BoardKind.ClassAllTime)
            {
                if (!p.Board.Class.HasValue || !Enum.IsDefined(typeof(HeroClassId), p.Board.Class.Value)) return "board";
            }

            if (!AcceptsPeriod(p.Board, day)) return "period";
            if (!IsHouse(p.House)) return "house";
            bool daily = p.Board.Kind == BoardKind.DailyDen;
            if (p.Floor < 1 || p.Floor > MaxFloor || p.Blight < 0 || p.Blight > MaxBlight || p.Score < 0) return "bounds";
            if (daily && (p.Blight != 0 || (!p.Escaped && p.Score != 0))) return "bounds";
            if (p.Score > MaxScore(p.Board.Kind, p.Floor, p.Blight)) return "bounds";
            return null;
        }
    }

    /// <summary>What one submit sends: the device id, the board and the run. Nothing else.</summary>
    public sealed class ScorePayload
    {
        public string Device { get; private set; }

        public BoardId Board { get; private set; }

        public string House { get; private set; }

        public long Score { get; private set; }

        public int Floor { get; private set; }

        public int Blight { get; private set; }

        public bool Escaped { get; private set; }

        public static ScorePayload From(LeaderboardEntry entry, string device)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            return new ScorePayload
            {
                Device = device,
                Board = entry.Board,
                House = entry.House,
                Score = entry.Score,
                Floor = entry.Floor,
                Blight = entry.Blight,
                Escaped = entry.Escaped,
            };
        }

        /// <summary>The body of <c>rpc/submit_score</c>.</summary>
        public string ToJson()
        {
            var j = new StringBuilder(256);
            j.Append('{');
            OnlineJson.Field(j, "p_device", Device).Append(',');
            OnlineJson.Field(j, "p_board", OnlineRules.BoardName(Board.Kind)).Append(',');
            OnlineJson.Field(j, "p_class", Board.Class.HasValue ? Board.Class.Value.ToString() : null).Append(',');
            OnlineJson.Field(j, "p_period", Board.Period).Append(',');
            OnlineJson.Field(j, "p_house", House).Append(',');
            OnlineJson.Field(j, "p_score", Score).Append(',');
            OnlineJson.Field(j, "p_floor", Floor).Append(',');
            OnlineJson.Field(j, "p_blight", Blight).Append(',');
            OnlineJson.Field(j, "p_escaped", Escaped);
            j.Append('}');
            return j.ToString();
        }

        /// <summary>The body of <c>rpc/board_top</c>.</summary>
        public static string TopJson(BoardId board, int count, string device)
        {
            var j = new StringBuilder(160);
            j.Append('{');
            OnlineJson.Field(j, "p_board", OnlineRules.BoardName(board.Kind)).Append(',');
            OnlineJson.Field(j, "p_class", board.Class.HasValue ? board.Class.Value.ToString() : null).Append(',');
            OnlineJson.Field(j, "p_period", board.Period).Append(',');
            OnlineJson.Field(j, "p_limit", count).Append(',');
            OnlineJson.Field(j, "p_device", device);
            j.Append('}');
            return j.ToString();
        }
    }

    /// <summary>One row of <c>rpc/board_top</c>.</summary>
    public sealed class OnlineRow
    {
        public int Rank;
        public string House;
        public long Score;
        public int Floor;
        public int Blight;
        public bool Escaped;
        public bool IsMine;
        public int Total;
        public int ServerDay;
    }

    /// <summary>What a submit came back with.</summary>
    public sealed class OnlineSubmitAnswer
    {
        public bool Accepted;
        public string Reason;
        public bool NewBest;
        public int Rank;
        public int Total;
        public int ServerDay = int.MinValue;
    }

    /// <summary>
    /// A small JSON reader and writer for the server's few shapes (objects,
    /// arrays, strings, numbers, true, false, null), engine-free so the Core
    /// tests can run it.
    /// </summary>
    public static class OnlineJson
    {
        public static StringBuilder Field(StringBuilder j, string name, bool value) =>
            j.Append('"').Append(name).Append("\":").Append(value ? "true" : "false");

        public static StringBuilder Field(StringBuilder j, string name, string value)
        {
            j.Append('"').Append(name).Append("\":");
            if (value == null) return j.Append("null");
            j.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': j.Append("\\\""); break;
                    case '\\': j.Append("\\\\"); break;
                    case '\n': j.Append("\\n"); break;
                    case '\r': j.Append("\\r"); break;
                    case '\t': j.Append("\\t"); break;
                    default:
                        if (c < 0x20) j.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else j.Append(c);
                        break;
                }
            }

            return j.Append('"');
        }

        public static StringBuilder Field(StringBuilder j, string name, long value) =>
            j.Append('"').Append(name).Append("\":").Append(value.ToString(CultureInfo.InvariantCulture));

        /// <summary>Parses a JSON text; null when it is not JSON.</summary>
        public static object Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            int i = 0;
            try
            {
                var value = Value(text, ref i);
                Skip(text, ref i);
                return i == text.Length ? value : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        /// <summary>The rows of a <c>board_top</c> answer; null when the text is not a list of rows.</summary>
        public static List<OnlineRow> Rows(string text)
        {
            if (!(Parse(text) is List<object> list)) return null;
            var rows = new List<OnlineRow>(list.Count);
            foreach (var item in list)
            {
                if (!(item is Dictionary<string, object> o)) return null;
                var house = Str(o, "house");
                if (house == null) return null;
                rows.Add(new OnlineRow
                {
                    Rank = (int)Num(o, "rank"),
                    House = house,
                    Score = Num(o, "score"),
                    Floor = (int)Num(o, "floor"),
                    Blight = (int)Num(o, "blight"),
                    Escaped = Bool(o, "escaped"),
                    IsMine = Bool(o, "is_mine"),
                    Total = (int)Num(o, "total"),
                    ServerDay = (int)Num(o, "server_day"),
                });
            }

            return rows;
        }

        /// <summary>A <c>submit_score</c> answer; null when the text is not one.</summary>
        public static OnlineSubmitAnswer Submit(string text)
        {
            if (!(Parse(text) is Dictionary<string, object> o) || !o.ContainsKey("accepted")) return null;
            return new OnlineSubmitAnswer
            {
                Accepted = Bool(o, "accepted"),
                Reason = Str(o, "reason"),
                NewBest = Bool(o, "new_best"),
                Rank = (int)Num(o, "rank"),
                Total = (int)Num(o, "total"),
                ServerDay = o.ContainsKey("server_day") ? (int)Num(o, "server_day") : int.MinValue,
            };
        }

        /// <summary>The answer of a cloud save call; null when the text is not one.</summary>
        public static CloudAnswer Save(string text)
        {
            if (!(Parse(text) is Dictionary<string, object> o) || !o.ContainsKey("ok")) return null;
            return new CloudAnswer { Ok = Bool(o, "ok"), Reason = Str(o, "reason") ?? string.Empty, Rev = Num(o, "rev"), Code = Str(o, "code") ?? string.Empty };
        }

        internal static string Str(Dictionary<string, object> o, string key) => o.TryGetValue(key, out var v) ? v as string : null;

        internal static bool Bool(Dictionary<string, object> o, string key) => o.TryGetValue(key, out var v) && v is bool b && b;

        internal static long Num(Dictionary<string, object> o, string key)
        {
            if (!o.TryGetValue(key, out var v)) return 0;
            if (v is long l) return l;
            if (v is double d) return (long)Math.Round(d);
            return 0;
        }

        private static void Skip(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++;
        }

        private static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException();
            char c = s[i];
            if (c == '{') return Object(s, ref i);
            if (c == '[') return Array(s, ref i);
            if (c == '"') return String(s, ref i);
            if (Word(s, ref i, "true")) return true;
            if (Word(s, ref i, "false")) return false;
            if (Word(s, ref i, "null")) return null;
            return Number(s, ref i);
        }

        private static bool Word(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }

        private static Dictionary<string, object> Object(string s, ref int i)
        {
            var o = new Dictionary<string, object>(StringComparer.Ordinal);
            i++;
            Skip(s, ref i);
            if (i < s.Length && s[i] == '}')
            {
                i++;
                return o;
            }

            while (true)
            {
                Skip(s, ref i);
                if (i >= s.Length || s[i] != '"') throw new FormatException();
                string key = String(s, ref i);
                Skip(s, ref i);
                if (i >= s.Length || s[i] != ':') throw new FormatException();
                i++;
                o[key] = Value(s, ref i);
                Skip(s, ref i);
                if (i >= s.Length) throw new FormatException();
                if (s[i] == ',')
                {
                    i++;
                    continue;
                }

                if (s[i] != '}') throw new FormatException();
                i++;
                return o;
            }
        }

        private static List<object> Array(string s, ref int i)
        {
            var list = new List<object>();
            i++;
            Skip(s, ref i);
            if (i < s.Length && s[i] == ']')
            {
                i++;
                return list;
            }

            while (true)
            {
                list.Add(Value(s, ref i));
                Skip(s, ref i);
                if (i >= s.Length) throw new FormatException();
                if (s[i] == ',')
                {
                    i++;
                    continue;
                }

                if (s[i] != ']') throw new FormatException();
                i++;
                return list;
            }
        }

        private static string String(string s, ref int i)
        {
            var b = new StringBuilder();
            i++;
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return b.ToString();
                if (c != '\\')
                {
                    b.Append(c);
                    continue;
                }

                if (i >= s.Length) throw new FormatException();
                char e = s[i++];
                switch (e)
                {
                    case '"': b.Append('"'); break;
                    case '\\': b.Append('\\'); break;
                    case '/': b.Append('/'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'n': b.Append('\n'); break;
                    case 'r': b.Append('\r'); break;
                    case 't': b.Append('\t'); break;
                    case 'u':
                        if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code)) throw new FormatException();
                        b.Append((char)code);
                        i += 4;
                        break;
                    default: throw new FormatException();
                }
            }

            throw new FormatException();
        }

        private static bool IsOfNumber(char c) => (c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E';

        private static object Number(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && IsOfNumber(s[i])) i++;
            string n = s.Substring(start, i - start);
            if (n.Length == 0) throw new FormatException();
            if (long.TryParse(n, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long l)) return l;
            if (double.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) return d;
            throw new FormatException();
        }
    }

    /// <summary>What a POST came back with: no answer at all (network, timeout), or a status and a body.</summary>
    public sealed class TransportResult
    {
        public TransportResult(bool answered, int status, string body)
        {
            Answered = answered;
            Status = status;
            Body = body ?? string.Empty;
        }

        /// <summary>The server answered (any HTTP status). False on a network error or a timeout.</summary>
        public bool Answered { get; }

        public int Status { get; }

        public string Body { get; }

        public bool Ok => Answered && Status >= 200 && Status < 300;

        /// <summary>Worth trying again later: no answer, a server error, or too many calls (429).</summary>
        public bool Transient => !Answered || Status >= 500 || Status == 429 || Status == 408;

        public static TransportResult Failed() => new TransportResult(false, 0, null);
    }

    /// <summary>
    /// How the boards and the cloud save reach the network: one JSON POST to a
    /// path under the server's address ("rpc/board_top"), answered once, later. The
    /// game's transport uses UnityWebRequest; the tests use a fake.
    /// </summary>
    public interface IBoardTransport
    {
        void Post(string path, string json, Action<TransportResult> done);
    }

    /// <summary>The last online page of each board, so a board opens at once with what it last showed.</summary>
    public sealed class OnlineBoardCache
    {
        private readonly Dictionary<string, BoardPage> _pages = new Dictionary<string, BoardPage>();

        public void Put(BoardPage page)
        {
            if (page != null && !page.Offline) _pages[page.Board.Key] = page;
        }

        public BoardPage Get(BoardId board) => _pages.TryGetValue(board.Key, out var page) ? page : null;

        public int Count => _pages.Count;

        public void Clear() => _pages.Clear();
    }

    /// <summary>
    /// Builds a board page from the online rows and the family's own best:
    /// the player's own line is always there, even when the server does not
    /// have it yet (still in the outbox, or never sent).
    /// </summary>
    public static class OnlineMerge
    {
        /// <summary>Whether <paramref name="a"/> ranks above <paramref name="b"/> (score, then escaped, then deeper; a tie keeps the earlier one first).</summary>
        public static bool Beats(LeaderboardEntry a, LeaderboardEntry b)
        {
            if (a.Score != b.Score) return a.Score > b.Score;
            if (a.Escaped != b.Escaped) return a.Escaped;
            if (a.Floor != b.Floor) return a.Floor > b.Floor;
            return true;
        }

        /// <summary>Strictly better: a higher score, or the same score escaped, or the same deeper.</summary>
        public static bool Better(LeaderboardEntry a, LeaderboardEntry b)
        {
            if (a.Score != b.Score) return a.Score > b.Score;
            if (a.Escaped != b.Escaped) return a.Escaped;
            return a.Floor > b.Floor;
        }

        public static LeaderboardEntry Entry(OnlineRow row, BoardId board, string playerId) =>
            new LeaderboardEntry(row.IsMine ? playerId : "online:" + row.Rank, row.House, string.Empty, board.Class,
                (int)Math.Min(int.MaxValue, row.Score), row.Floor, row.Blight, board, row.Escaped);

        /// <summary>
        /// The top <paramref name="count"/> of a board from its online rows,
        /// with the player's line merged in: the better of the server's row
        /// and <paramref name="localBest"/>. When that line is below the top,
        /// it is the page's <see cref="BoardPage.Player"/>.
        /// </summary>
        public static BoardPage Page(BoardId board, IReadOnlyList<OnlineRow> rows, LeaderboardEntry localBest, string playerId, int count, bool offline = false)
        {
            count = Math.Max(1, count);
            var top = new List<LeaderboardEntry>();
            OnlineRow mineRow = null;
            int total = 0;
            foreach (var row in rows)
            {
                total = Math.Max(total, row.Total);
                if (row.IsMine)
                {
                    mineRow = row;
                    continue;
                }

                if (row.Rank <= count) top.Add(Entry(row, board, playerId));
            }

            LeaderboardEntry me = mineRow != null ? Entry(mineRow, board, playerId) : null;
            if (localBest != null && localBest.Board.Equals(board) && (me == null || Better(localBest, me)))
            {
                if (me == null) total++;
                me = localBest;
            }

            int playerRank = 0;
            LeaderboardEntry player = null;
            if (me != null)
            {
                int above = 0;
                while (above < top.Count && Beats(top[above], me)) above++;
                if (above < count)
                {
                    top.Insert(above, me);
                    if (top.Count > count) top.RemoveAt(top.Count - 1);
                    playerRank = above + 1;
                }
                else
                {
                    playerRank = Math.Max(count + 1, mineRow != null ? mineRow.Rank : total);
                    player = me;
                }
            }

            return new BoardPage(board, top, 1, playerRank, Math.Max(total, top.Count), offline, player);
        }
    }

    /// <summary>
    /// The boards on the game's own server (backend/cloudflare): two calls over a transport. Every answer
    /// comes back once through its callback. A network failure or a server
    /// error answers "offline" (the fallback then serves the local board and
    /// keeps the submit in the outbox); a refusal answers with its reason and
    /// is never sent again.
    /// </summary>
    public sealed class OnlineLeaderboards : ILeaderboards
    {
        public const string SubmitPath = "rpc/submit_score";
        public const string TopPath = "rpc/board_top";

        private readonly IBoardTransport _transport;
        private readonly HouseLive _live;

        public OnlineLeaderboards(IBoardTransport transport, HouseLive live)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _live = live ?? throw new ArgumentNullException(nameof(live));
        }

        /// <summary>The server's live day from its latest answer; <see cref="int.MinValue"/> before any.</summary>
        public int ServerDay { get; private set; } = int.MinValue;

        private int Day => ServerDay != int.MinValue ? ServerDay : _live.Day;

        public void Submit(LeaderboardEntry entry, Action<SubmitResult> done)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            var payload = ScorePayload.From(entry, _live.EnsureDeviceId());
            string reason = OnlineRules.Check(payload, Day);
            if (reason != null)
            {
                done?.Invoke(new SubmitResult(false, false, 0, 0, null, false, reason));
                return;
            }

            _transport.Post(SubmitPath, payload.ToJson(), r =>
            {
                if (!r.Ok)
                {
                    done?.Invoke(r.Transient ? new SubmitResult(false, false, 0, 0, null, true, "network") : new SubmitResult(false, false, 0, 0, null, false, "http-" + r.Status));
                    return;
                }

                var answer = OnlineJson.Submit(r.Body);
                if (answer == null)
                {
                    done?.Invoke(new SubmitResult(false, false, 0, 0, null, true, "answer"));
                    return;
                }

                if (answer.ServerDay != int.MinValue) ServerDay = answer.ServerDay;
                done?.Invoke(answer.Accepted
                    ? new SubmitResult(true, answer.NewBest, 0, answer.Rank, null, false, answer.Reason)
                    : new SubmitResult(false, false, 0, 0, null, answer.Reason == "rate", answer.Reason ?? "refused"));
            });
        }

        public void Top(BoardId board, int count, Action<BoardPage> done)
        {
            _transport.Post(TopPath, ScorePayload.TopJson(board, count, _live.DeviceId), r =>
            {
                var rows = r.Ok ? OnlineJson.Rows(r.Body) : null;
                if (rows == null)
                {
                    done?.Invoke(new BoardPage(board, null, 1, 0, 0, true));
                    return;
                }

                if (rows.Count > 0) ServerDay = rows[0].ServerDay;
                done?.Invoke(OnlineMerge.Page(board, rows, _live.BestOn(board), _live.PlayerId, count));
            });
        }

        /// <summary>The top of the board; the server adds the player's own line when it is lower.</summary>
        public void Around(BoardId board, string playerId, int radius, Action<BoardPage> done) => Top(board, Math.Max(1, radius * 2 + 1), done);
    }
}
