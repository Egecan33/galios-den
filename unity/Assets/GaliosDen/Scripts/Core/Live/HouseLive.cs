using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Live
{
    /// <summary>A board the run improved: the house's best there before and after.</summary>
    public sealed class BoardMove
    {
        internal BoardMove(LeaderboardEntry entry, int before)
        {
            Entry = entry;
            Before = before;
        }

        /// <summary>The entry submitted (the run's score on that board).</summary>
        public LeaderboardEntry Entry { get; }

        public BoardId Board => Entry.Board;

        /// <summary>The house's best there before the run; 0 when it had none.</summary>
        public int Before { get; }

        public bool NewBest => Entry.Score > Before;
    }

    /// <summary>What the live side made of a recorded run, for the result screen.</summary>
    public sealed class LiveRunResult
    {
        internal LiveRunResult()
        {
        }

        public static readonly LiveRunResult Empty = new LiveRunResult();

        public int Renown { get; internal set; }

        public int RankBefore { get; internal set; }

        public int RankAfter { get; internal set; }

        public IReadOnlyList<int> RanksGained { get; internal set; } = Array.Empty<int>();

        /// <summary>Rank track rewards paid by those ranks.</summary>
        public IReadOnlyList<RewardResult> RankRewards { get; internal set; } = Array.Empty<RewardResult>();

        public IReadOnlyList<DeedProgress> Deeds { get; internal set; } = Array.Empty<DeedProgress>();

        /// <summary>The run's open score (0 for runs off the open boards).</summary>
        public int OpenScore { get; internal set; }

        /// <summary>The entries the run should be submitted with, already kept as local bests where they beat them.</summary>
        public IReadOnlyList<BoardMove> Boards { get; internal set; } = Array.Empty<BoardMove>();
    }

    /// <summary>The champions of a class's all-time board, as far as they have been played.</summary>
    internal sealed class ChampionRecord
    {
        public int UpTo = int.MinValue;
        public readonly int[] Best = new int[RivalFields.ChampionCount];
        public readonly int[] Floor = new int[RivalFields.ChampionCount];
        public readonly bool[] Escaped = new bool[RivalFields.ChampionCount];
    }

    /// <summary>
    /// The live side of a family, behind <see cref="Progression.Live"/>: the
    /// day (through the clock guard), House Rank and Renown, Sigils and the
    /// wardrobe, deeds, the Hearth, the season track, the reward ledger and
    /// the family's own board entries. Everything is decided from the UTC
    /// day, so it works offline.
    /// </summary>
    public sealed class HouseLive
    {
        /// <summary>Daily-board bests are kept this many days, weekly ones two weeks, season ones two seasons.</summary>
        public const int KeepDayBoards = 3;

        private readonly Progression _family;
        private readonly Dictionary<string, LeaderboardEntry> _bests = new Dictionary<string, LeaderboardEntry>();
        private readonly Dictionary<HeroClassId, ChampionRecord> _champions = new Dictionary<HeroClassId, ChampionRecord>();
        private readonly List<LeaderboardEntry> _outbox = new List<LeaderboardEntry>();

        internal HouseLive(Progression family)
        {
            _family = family;
        }

        /// <summary>The anonymous id this family is known by on online boards. Never personal.</summary>
        public string PlayerId { get; internal set; }

        /// <summary>
        /// A random GUID the online boards know this save by, or null until
        /// the first online submit makes one (<see cref="EnsureDeviceId"/>).
        /// It is sent only to the boards' own service, which keeps nothing
        /// but its hash.
        /// </summary>
        public string DeviceId { get; internal set; }

        /// <summary>The device id, made (and saved) the first time it is needed.</summary>
        public string EnsureDeviceId()
        {
            if (OnlineRules.IsDeviceId(DeviceId)) return DeviceId;
            DeviceId = OnlineRules.NewDeviceId();
            _family.NotifyChanged();
            return DeviceId;
        }

        public ClockGuard Guard { get; } = new ClockGuard();

        public int Sigils { get; internal set; }

        public int Renown { get; internal set; }

        public RewardLedger Ledger { get; } = new RewardLedger();

        public Wardrobe Wardrobe { get; } = new Wardrobe();

        public DeedBook Deeds { get; } = new DeedBook();

        public Hearth Hearth { get; } = new Hearth();

        public int SeasonIndex { get; internal set; } = int.MinValue;

        /// <summary>Renown earned this season, for its track.</summary>
        public int SeasonRenown { get; internal set; }

        /// <summary>Season tiers already paid.</summary>
        public int SeasonTiersPaid { get; internal set; }

        public IReadOnlyCollection<LeaderboardEntry> Bests => _bests.Values;

        public IReadOnlyList<LeaderboardEntry> Outbox => _outbox;

        // Time and rotations

        /// <summary>The live day: the device's UTC day, or the latest day seen if the clock went back.</summary>
        public int Day => Guard.Today(_family.Clock);

        /// <summary>The live day as a date. The Daily Den plays this one, so a clock set back brings no second den.</summary>
        public DateTime Today => LiveCalendar.DateOf(Day);

        /// <summary>The live day as yyyymmdd, the key of the Daily Den's bests.</summary>
        public int TodayKey => LiveCalendar.DateKey(Day);

        public int Week => LiveCalendar.WeekOf(Day);

        public MutatorInfo Mutator => Mutators.ForDay(Day);

        public WeeklyTheme Theme => WeeklyThemes.ForDay(Day);

        public SeasonInfo Season => Seasons.ForDay(Day);

        /// <summary>Turns the day, the week and the season over when they changed. Call before showing the Today sheet.</summary>
        public bool Refresh()
        {
            bool changed = Turn();
            if (changed) _family.NotifyChanged();
            return changed;
        }

        /// <summary>The turn-over without the change event (inside other verbs that raise it once).</summary>
        private bool Turn()
        {
            int day = Day;
            bool changed = Deeds.Roll(day, CanDo, WeeklyThemes.ForDay(day));
            int season = LiveCalendar.SeasonOf(day);
            if (season != SeasonIndex)
            {
                SeasonIndex = season;
                SeasonRenown = 0;
                SeasonTiersPaid = 0;
                changed = true;
            }

            if (Prune(day)) changed = true;
            return changed;
        }

        // House Rank

        public int Rank => RankCurve.RankFor(Renown);

        public RankPerks Perks => new RankPerks(Rank);

        public (int into, int need) RankProgress => RankCurve.Progress(Renown);

        // Deeds

        /// <summary>Whether the family can do a deed now (has the class, the mode, the depth...).</summary>
        public bool CanDo(DeedInfo deed)
        {
            var stats = _family.Stats;
            switch (deed.Need)
            {
                case DeedNeed.Elites: return stats.DeepestFloor >= 4;
                case DeedNeed.Boss: return stats.DeepestFloor >= 3;
                case DeedNeed.Gear: return _family.Gear.Stash.Count > 0;
                case DeedNeed.Shade:
                    foreach (var heir in _family.Bloodline.All)
                    {
                        if (heir.Fate == HeirFate.Fell && !heir.IsLaidToRest) return true;
                    }

                    return false;
                case DeedNeed.Class: return !deed.Class.HasValue || _family.Manor.IsUnlocked(deed.Class.Value);
                case DeedNeed.Mode: return !deed.Mode.HasValue || _family.IsModeUnlocked(deed.Mode.Value);
                case DeedNeed.Depth: return stats.DeepestFloor >= deed.Depth;
                default: return true;
            }
        }

        public DeedState Reroll(int slot)
        {
            Refresh();
            var state = Deeds.Reroll(slot, CanDo);
            if (state != null) _family.NotifyChanged();
            return state;
        }

        /// <summary>
        /// Claims a finished deed's rewards. Null when it is not finished or was claimed. The day
        /// turns first, so Renown claimed from a sheet left open over a season's end counts for
        /// the new season; the finished deed in hand still pays.
        /// </summary>
        public List<RewardResult> Claim(DeedState deed)
        {
            if (deed == null || !deed.CanClaim) return null;
            Turn();
            deed.Claimed = true;
            var source = deed.Weekly ? RewardSource.WeeklyDeed : RewardSource.DailyDeed;
            var results = new List<RewardResult>();
            foreach (var reward in deed.Rewards) results.Add(Apply(reward, source));
            _family.NotifyChanged();
            return results;
        }

        /// <summary>A family verb that counts for deeds (a repair, a level-up).</summary>
        internal void Note(DeedMetric metric)
        {
            Turn();
            Deeds.Apply(DeedEvent.Single(metric));
        }

        // The Hearth

        public bool CanClaimHearth => Hearth.CanClaim(Day);

        /// <summary>Claims today's gift. Null when it was already claimed today.</summary>
        public HearthClaim ClaimHearth(out List<RewardResult> results)
        {
            results = new List<RewardResult>();
            if (!CanClaimHearth) return null;
            Turn();
            var claim = Hearth.Claim(Day);
            if (claim == null) return null;
            results.Add(Apply(claim.Gift, RewardSource.Hearth));
            if (claim.StreakBonus != null) results.Add(Apply(claim.StreakBonus, RewardSource.Hearth));
            _family.NotifyChanged();
            return claim;
        }

        // Sigils and the wardrobe

        public bool CanBuy(string id)
        {
            var info = CosmeticCatalog.Get(id);
            return info != null && info.CanBuy && !Wardrobe.Owns(id) && Sigils >= info.Price;
        }

        /// <summary>Buys a cosmetic with Sigils and wears it.</summary>
        public bool Buy(string id)
        {
            if (!CanBuy(id)) return false;
            Sigils -= CosmeticCatalog.Get(id).Price;
            Wardrobe.Add(id);
            Wardrobe.Wear(id);
            _family.NotifyChanged();
            return true;
        }

        public bool Wear(string id)
        {
            if (!Wardrobe.Wear(id)) return false;
            _family.NotifyChanged();
            return true;
        }

        // Rewards

        /// <summary>Applies one reward (see <see cref="Rewards.Grant"/>): caps, ledger, rank-ups.</summary>
        internal RewardResult Apply(Reward reward, RewardSource source)
        {
            int day = Day;
            var result = new RewardResult(reward, source);
            bool capped = RewardCaps.IsCapped(source);
            switch (reward.Kind)
            {
                case RewardKind.Gold:
                case RewardKind.Shards:
                case RewardKind.Sigils:
                {
                    int amount = reward.Amount;
                    int granted = capped ? Math.Min(amount, Ledger.RoomToday(reward.Kind, day)) : amount;
                    int over = amount - granted;
                    if (reward.Kind == RewardKind.Gold) _family.AddLiveGold(granted);
                    else if (reward.Kind == RewardKind.Shards) _family.Gear.AddShards(granted);
                    else Sigils += granted;
                    Ledger.Note(day, source, reward.Kind, granted, null, capped);
                    result.Granted = granted;
                    result.OverCap = over;
                    if (over > 0)
                    {
                        result.RenownInstead = RewardCaps.RenownFor(reward.Kind, over);
                        result.RanksGained = AddRenown(result.RenownInstead, source, null);
                    }

                    break;
                }

                case RewardKind.Renown:
                {
                    result.Granted = reward.Amount;
                    Ledger.Note(day, source, RewardKind.Renown, reward.Amount, null, false);
                    result.RanksGained = AddRenown(reward.Amount, source, null);
                    break;
                }

                case RewardKind.Pack:
                {
                    if (!Enum.TryParse(reward.Id, out PackId pack) || !Enum.IsDefined(typeof(PackId), pack)) break;
                    var random = Rewards.PackRandom(day, Ledger.Total(RewardKind.Pack), _family.Gear.Pity.TotalPulls + Ledger.Lines.Count);
                    var grants = new List<GearGrant>();
                    foreach (var item in PackCatalog.Roll(PackCatalog.Get(pack), random)) grants.Add(_family.GrantLiveItem(item));
                    result.Items = grants;
                    result.Granted = 1;
                    Ledger.Note(day, source, RewardKind.Pack, 1, reward.Id, false);
                    break;
                }

                case RewardKind.Gear:
                {
                    var parts = reward.Id.Split(':');
                    if (parts.Length != 2 || !GearCatalog.TryGet(parts[0], out var info) || !Enum.TryParse(parts[1], out GearRarity rarity)) break;
                    result.Items = new[] { _family.GrantLiveItem(new GearItem(info, rarity)) };
                    result.Granted = 1;
                    Ledger.Note(day, source, RewardKind.Gear, 1, reward.Id, false);
                    break;
                }

                default:
                {
                    if (!CosmeticCatalog.Exists(reward.Id)) break;
                    if (Wardrobe.Add(reward.Id))
                    {
                        result.Granted = 1;
                        Ledger.Note(day, source, reward.Kind, 1, reward.Id, false);
                    }
                    else
                    {
                        result.DuplicateSigils = RewardCaps.DuplicateCosmeticSigils;
                        Sigils += result.DuplicateSigils;
                        Ledger.Note(day, source, RewardKind.Sigils, result.DuplicateSigils, reward.Id, false);
                    }

                    break;
                }
            }

            return result;
        }

        private readonly List<RewardResult> _rankPaid = new List<RewardResult>();

        /// <summary>Adds Renown, pays every rank and season tier it crosses. Returns the ranks reached.</summary>
        private List<int> AddRenown(int amount, RewardSource source, List<RewardResult> paid)
        {
            var gained = new List<int>();
            if (amount <= 0) return gained;
            int before = Rank;
            int laurelsBefore = RankCurve.LaurelsFor(Renown);
            Renown += amount;
            SeasonRenown += amount;
            int after = Rank;
            for (int r = before + 1; r <= after; r++)
            {
                gained.Add(r);
                var step = RankTrack.At(r);
                if (step?.Reward != null) (paid ?? _rankPaid).Add(Apply(step.Reward, RewardSource.Rank));
            }

            int laurels = RankCurve.LaurelsFor(Renown) - laurelsBefore;
            for (int i = 0; i < laurels; i++) (paid ?? _rankPaid).Add(Apply(Reward.Sigils(RankCurve.LaurelSigils), RewardSource.Rank));

            if (SeasonIndex != int.MinValue)
            {
                var track = Seasons.Track(Seasons.ForSeason(SeasonIndex));
                while (SeasonTiersPaid < track.Count && SeasonRenown >= track[SeasonTiersPaid].Renown)
                {
                    var tier = track[SeasonTiersPaid];
                    SeasonTiersPaid++;
                    (paid ?? _rankPaid).Add(Apply(tier.Reward, RewardSource.Season));
                }
            }

            return gained;
        }

        /// <summary>Rank and season rewards paid since the last call (for the claim moments).</summary>
        public List<RewardResult> TakeTrackRewards()
        {
            var list = new List<RewardResult>(_rankPaid);
            _rankPaid.Clear();
            return list;
        }

        // Runs

        /// <summary>Folds a recorded run into the live side: Renown, deeds, board bests.</summary>
        internal LiveRunResult OnRun(RunReport report, RunSummary summary, HeroClassId? heroClass, int discoveries, bool firstDailyToday)
        {
            Turn();
            int day = Day;
            var result = new LiveRunResult { RankBefore = Rank };
            bool escaped = report.Outcome == RunOutcome.Escaped;
            int banked = escaped ? report.GoldCarried : 0;

            result.Deeds = Deeds.Apply(DeedEvent.FromRun(report, banked, heroClass, day));

            int renown = RenownRules.ForRun(report, banked, discoveries, firstDailyToday, Theme);
            result.Renown = renown;
            var paid = new List<RewardResult>();
            if (renown > 0)
            {
                Ledger.Note(day, RewardSource.Run, RewardKind.Renown, renown, null, false);
                result.RanksGained = AddRenown(renown, RewardSource.Run, paid);
            }

            result.RankRewards = paid;
            result.RankAfter = Rank;
            result.Boards = BoardEntries(report, summary, heroClass, day);
            if (LiveScore.FeedsOpenBoards(report.Mode)) result.OpenScore = LiveScore.Open(report, summary);
            return result;
        }

        private List<BoardMove> BoardEntries(RunReport report, RunSummary summary, HeroClassId? heroClass, int day)
        {
            var moves = new List<BoardMove>();
            bool escaped = report.Outcome == RunOutcome.Escaped;
            string house = "House " + _family.Bloodline.FamilyName;
            string title = Wardrobe.Title;
            if (report.Mode == GameModeId.DailyDen)
            {
                int score = ModeCatalog.Score(report);
                int denDay = report.DailyDate > 0
                    ? LiveCalendar.DayIndex(new DateTime(report.DailyDate / 10000, report.DailyDate / 100 % 100, report.DailyDate % 100, 12, 0, 0, DateTimeKind.Utc))
                    : day;
                var entry = new LeaderboardEntry(PlayerId, house, title, null, score, report.Floor, 0, BoardId.Daily(denDay), escaped, resumes: report.Resumes);
                moves.Add(Keep(entry));
                return moves;
            }

            if (!LiveScore.FeedsOpenBoards(report.Mode) || !heroClass.HasValue) return moves;
            int blight = LiveScore.BlightOf(summary);
            int open = LiveScore.Open(report, summary);
            var cls = heroClass.Value;
            moves.Add(Keep(new LeaderboardEntry(PlayerId, house, title, cls, open, report.Floor, blight, BoardId.ClassToday(cls, day), escaped, resumes: report.Resumes)));
            moves.Add(Keep(new LeaderboardEntry(PlayerId, house, title, cls, open, report.Floor, blight, BoardId.ClassEver(cls), escaped, resumes: report.Resumes)));
            int weekly = (int)Math.Round(open * WeeklyThemes.ForDay(day).WeeklyScaleFor(cls));
            moves.Add(Keep(new LeaderboardEntry(PlayerId, house, title, cls, weekly, report.Floor, blight, BoardId.Week(LiveCalendar.WeekOf(day)), escaped, resumes: report.Resumes)));
            moves.Add(Keep(new LeaderboardEntry(PlayerId, house, title, cls, open, report.Floor, blight, BoardId.SeasonBoard(LiveCalendar.SeasonOf(day)), escaped, resumes: report.Resumes)));
            return moves;
        }

        private BoardMove Keep(LeaderboardEntry entry)
        {
            int before = BestOn(entry.Board)?.Score ?? 0;
            KeepBest(entry);
            return new BoardMove(entry, before);
        }

        // Boards

        /// <summary>The family's best entry on a board, or null.</summary>
        public LeaderboardEntry BestOn(BoardId board) => _bests.TryGetValue(board.Key, out var e) ? e : null;

        /// <summary>Keeps an entry when it beats the family's best on its board. True when it did.</summary>
        internal bool KeepBest(LeaderboardEntry entry)
        {
            if (entry == null || entry.PlayerId != PlayerId) return false;
            var old = BestOn(entry.Board);
            if (old != null && old.Score >= entry.Score) return false;
            _bests[entry.BoardKey] = entry;
            return true;
        }

        /// <summary>The champions of a class's all-time board: each one's best season run so far. Plays any seasons not yet played (at most <see cref="RivalFields.ChampionHistory"/> on a new save).</summary>
        public List<LeaderboardEntry> ChampionsOf(HeroClassId heroClass)
        {
            int season = LiveCalendar.SeasonOf(Day);
            if (!_champions.TryGetValue(heroClass, out var record))
            {
                record = new ChampionRecord();
                _champions[heroClass] = record;
            }

            int from = record.UpTo == int.MinValue ? season - RivalFields.ChampionHistory + 1 : record.UpTo + 1;
            for (int s = Math.Max(from, season - RivalFields.ChampionHistory + 1); s <= season; s++)
            {
                for (int c = 0; c < RivalFields.ChampionCount; c++)
                {
                    int score = RivalFields.ChampionSeasonScore(heroClass, c, s, out int floor, out bool escaped);
                    if (score <= record.Best[c]) continue;
                    record.Best[c] = score;
                    record.Floor[c] = floor;
                    record.Escaped[c] = escaped;
                }
            }

            if (season > record.UpTo)
            {
                record.UpTo = season;
                _family.NotifyChanged();
            }

            var board = BoardId.ClassEver(heroClass);
            var list = new List<LeaderboardEntry>();
            for (int c = 0; c < RivalFields.ChampionCount; c++)
            {
                list.Add(new LeaderboardEntry("rival:" + board.Key + ":" + c, RivalFields.ChampionHouse(heroClass, c), RivalFields.ChampionTitle(c), heroClass,
                    record.Best[c], record.Floor[c], 0, board, record.Escaped[c], true, "champion"));
            }

            return list;
        }

        internal void QueueOutbox(LeaderboardEntry entry)
        {
            if (entry == null || _outbox.Contains(entry)) return;
            _outbox.Add(entry);
            while (_outbox.Count > 20) _outbox.RemoveAt(0);
        }

        internal List<LeaderboardEntry> TakeOutbox()
        {
            var list = new List<LeaderboardEntry>(_outbox);
            _outbox.Clear();
            return list;
        }

        private bool Prune(int day)
        {
            var stale = new List<string>();
            int week = LiveCalendar.WeekOf(day);
            int season = LiveCalendar.SeasonOf(day);
            foreach (var pair in _bests)
            {
                var b = pair.Value.Board;
                bool old = (b.Kind == BoardKind.DailyDen || b.Kind == BoardKind.ClassDaily) ? b.Period < day - KeepDayBoards
                    : b.Kind == BoardKind.Weekly ? b.Period < week - 1
                    : b.Kind == BoardKind.Season && b.Period < season - 1;
                if (old) stale.Add(pair.Key);
            }

            foreach (var key in stale) _bests.Remove(key);
            return stale.Count > 0;
        }

        // Save support

        internal IEnumerable<KeyValuePair<HeroClassId, ChampionRecord>> Champions => _champions;

        internal void RestoreChampion(HeroClassId heroClass, ChampionRecord record) => _champions[heroClass] = record;

        internal void RestoreBest(LeaderboardEntry entry) => _bests[entry.BoardKey] = entry;

        internal void RestoreOutbox(LeaderboardEntry entry) => _outbox.Add(entry);
    }
}
