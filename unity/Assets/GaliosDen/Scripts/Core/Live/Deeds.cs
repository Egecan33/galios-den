using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Live
{
    /// <summary>What a deed counts. Each is read from a recorded run or a family verb, never typed in.</summary>
    public enum DeedMetric
    {
        PerfectParries,
        Parries,
        Dodges,
        PerfectChainBeats,
        Counters,
        Perfects,
        Kills,
        ElitesDefeated,
        BossesDefeated,
        FloorsCleared,
        RoomsWon,
        RoomsPerfect,
        Escapes,

        /// <summary>The most gold banked by one escape (a best, not a sum).</summary>
        BestEscape,

        GoldBanked,
        ShadesLaidToRest,
        Repairs,
        LevelUps,

        /// <summary>Floors cleared by an heir of the deed's class.</summary>
        ClassFloors,

        /// <summary>Runs finished in the deed's mode.</summary>
        ModeRuns,

        /// <summary>Enemies defeated in the Gauntlet.</summary>
        GauntletKills,

        /// <summary>Daily Den runs that escaped with gold.</summary>
        DailyEscapes,

        /// <summary>Different days the Daily Den was played this week.</summary>
        DailyDays,

        /// <summary>Training Yard sessions finished.</summary>
        TrainingSessions,

        /// <summary>The longest run of PERFECT verdicts in one run (a best).</summary>
        PerfectStreak,

        /// <summary>The deepest floor reached in one run (a best).</summary>
        DeepestFloor,
    }

    /// <summary>What a family needs before a deed can be drawn for it.</summary>
    public enum DeedNeed
    {
        None,

        /// <summary>Has walked to floor 4 (elites).</summary>
        Elites,

        /// <summary>Has walked to floor 3 (the first boss).</summary>
        Boss,

        /// <summary>Owns gear.</summary>
        Gear,

        /// <summary>A fallen relative's shade is still walking.</summary>
        Shade,

        /// <summary>The deed's class is unlocked.</summary>
        Class,

        /// <summary>The deed's mode is unlocked.</summary>
        Mode,

        /// <summary>Has walked to the deed's <see cref="DeedInfo.Depth"/>.</summary>
        Depth,
    }

    /// <summary>One deed: what to do, how much, and what it needs.</summary>
    public sealed class DeedInfo
    {
        internal DeedInfo(string id, string text, DeedMetric metric, int target, DeedNeed need, bool hard)
        {
            Id = id;
            Text = text;
            Metric = metric;
            Target = target;
            Need = need;
            Hard = hard;
        }

        public string Id { get; }

        /// <summary>The line shown, e.g. "Land 10 PERFECT parries".</summary>
        public string Text { get; }

        public DeedMetric Metric { get; }

        public int Target { get; }

        public DeedNeed Need { get; }

        /// <summary>Harder deeds give more Renown.</summary>
        public bool Hard { get; }

        public HeroClassId? Class { get; internal set; }

        public GameModeId? Mode { get; internal set; }

        /// <summary>The floor for <see cref="DeedNeed.Depth"/>.</summary>
        public int Depth { get; internal set; }

        /// <summary>A best (most in one run), not a sum.</summary>
        public bool IsBest => Metric == DeedMetric.BestEscape || Metric == DeedMetric.PerfectStreak || Metric == DeedMetric.DeepestFloor;
    }

    /// <summary>
    /// The deed pools: 43 daily deeds across parries, dodges, chains, rooms,
    /// elites, bosses, escapes, shades, gear, every class and every mode, and
    /// 12 weekly deeds that take several sessions.
    /// </summary>
    public static class DeedCatalog
    {
        public const int DailyRenown = 80;
        public const int HardDailyRenown = 120;
        public const int DailyGold = 50;
        public const int DailyShards = 3;
        public const int DailySigils = 5;
        public const int WeeklyRenown = 300;
        public const int WeeklyGold = 150;
        public const int WeeklySigils = 15;

        private static readonly List<DeedInfo> DailyRows = new List<DeedInfo>();
        private static readonly List<DeedInfo> WeeklyRows = new List<DeedInfo>();
        private static readonly Dictionary<string, DeedInfo> ById = new Dictionary<string, DeedInfo>();

        static DeedCatalog()
        {
            Daily("parry-perfect-10", "Land 10 PERFECT parries", DeedMetric.PerfectParries, 10);
            Daily("parry-perfect-25", "Land 25 PERFECT parries", DeedMetric.PerfectParries, 25, hard: true);
            Daily("parries-30", "Parry 30 blows", DeedMetric.Parries, 30);
            Daily("dodge-15", "Dodge 15 attacks", DeedMetric.Dodges, 15);
            Daily("dodge-30", "Dodge 30 attacks", DeedMetric.Dodges, 30, hard: true);
            Daily("chain-12", "Land 12 PERFECT chain beats", DeedMetric.PerfectChainBeats, 12);
            Daily("chain-30", "Land 30 PERFECT chain beats", DeedMetric.PerfectChainBeats, 30, hard: true);
            Daily("counter-3", "Earn 3 counters", DeedMetric.Counters, 3);
            Daily("counter-8", "Earn 8 counters", DeedMetric.Counters, 8, hard: true);
            Daily("perfects-40", "Score 40 PERFECT verdicts", DeedMetric.Perfects, 40);
            Daily("streak-6", "Chain 6 PERFECT verdicts in a row", DeedMetric.PerfectStreak, 6);
            Daily("streak-12", "Chain 12 PERFECT verdicts in a row", DeedMetric.PerfectStreak, 12, hard: true);
            Daily("kills-25", "Defeat 25 enemies", DeedMetric.Kills, 25);
            Daily("kills-60", "Defeat 60 enemies", DeedMetric.Kills, 60, hard: true);
            Daily("elites-2", "Defeat 2 elites", DeedMetric.ElitesDefeated, 2, DeedNeed.Elites);
            Daily("elites-5", "Defeat 5 elites", DeedMetric.ElitesDefeated, 5, DeedNeed.Elites, true);
            Daily("boss-1", "Defeat a boss", DeedMetric.BossesDefeated, 1, DeedNeed.Boss);
            Daily("boss-2", "Defeat 2 bosses", DeedMetric.BossesDefeated, 2, DeedNeed.Boss, true);
            Daily("floors-6", "Clear 6 floors", DeedMetric.FloorsCleared, 6);
            Daily("floors-15", "Clear 15 floors", DeedMetric.FloorsCleared, 15, hard: true);
            Daily("rooms-2", "Win 2 event rooms", DeedMetric.RoomsWon, 2);
            Daily("rooms-5", "Win 5 event rooms", DeedMetric.RoomsWon, 5, hard: true);
            Daily("room-perfect", "Clear an event room PERFECT", DeedMetric.RoomsPerfect, 1);
            Daily("escape-150", "Escape with 150 gold or more", DeedMetric.BestEscape, 150);
            Daily("escape-400", "Escape with 400 gold or more", DeedMetric.BestEscape, 400, DeedNeed.Elites, true);
            Daily("escapes-2", "Escape the den twice", DeedMetric.Escapes, 2);
            Daily("banked-600", "Bank 600 gold in all", DeedMetric.GoldBanked, 600);
            Daily("shade-1", "Lay a fallen relative's shade to rest", DeedMetric.ShadesLaidToRest, 1, DeedNeed.Shade);
            Daily("repair-1", "Repair a piece of gear", DeedMetric.Repairs, 1, DeedNeed.Gear);
            Daily("levelup-1", "Level up a piece of gear", DeedMetric.LevelUps, 1, DeedNeed.Gear);
            foreach (var info in HeroClassCatalog.All)
            {
                var deed = Daily("class-" + info.Id.ToString().ToLowerInvariant(), $"Clear 3 floors with {("AEIOU".IndexOf(info.Id.ToString()[0]) >= 0 ? "an" : "a")} {info.Id}", DeedMetric.ClassFloors, 3, DeedNeed.Class);
                deed.Class = info.Id;
            }

            Daily("daily-1", "Play the Daily Den", DeedMetric.ModeRuns, 1, DeedNeed.Mode).Mode = GameModeId.DailyDen;
            Daily("daily-escape", "Bank gold in the Daily Den", DeedMetric.DailyEscapes, 1, DeedNeed.Mode).Mode = GameModeId.DailyDen;
            Daily("bossrush-1", "Play a Boss Rush", DeedMetric.ModeRuns, 1, DeedNeed.Mode).Mode = GameModeId.BossRush;
            Daily("gauntlet-15", "Defeat 15 enemies in the Gauntlet", DeedMetric.GauntletKills, 15, DeedNeed.Mode).Mode = GameModeId.Gauntlet;
            Daily("classic-1", "Play a Classic run", DeedMetric.ModeRuns, 1).Mode = GameModeId.Classic;
            Daily("training-1", "Finish a session in the Training Yard", DeedMetric.TrainingSessions, 1);
            var deep5 = Daily("deep-5", "Reach floor 5", DeedMetric.DeepestFloor, 5, DeedNeed.Depth);
            deep5.Depth = 4;
            var deep8 = Daily("deep-8", "Reach floor 8", DeedMetric.DeepestFloor, 8, DeedNeed.Depth, true);
            deep8.Depth = 7;

            Weekly("w-bosses-6", "Defeat 6 bosses", DeedMetric.BossesDefeated, 6, DeedNeed.Boss);
            Weekly("w-floors-40", "Clear 40 floors", DeedMetric.FloorsCleared, 40);
            Weekly("w-elites-12", "Defeat 12 elites", DeedMetric.ElitesDefeated, 12, DeedNeed.Elites);
            Weekly("w-parries-120", "Land 120 PERFECT parries", DeedMetric.PerfectParries, 120);
            Weekly("w-rooms-15", "Win 15 event rooms", DeedMetric.RoomsWon, 15);
            Weekly("w-escapes-8", "Escape the den 8 times", DeedMetric.Escapes, 8);
            Weekly("w-banked-3000", "Bank 3,000 gold in all", DeedMetric.GoldBanked, 3000);
            Weekly("w-daily-4", "Play the Daily Den on 4 days", DeedMetric.DailyDays, 4, DeedNeed.Mode).Mode = GameModeId.DailyDen;
            Weekly("w-kills-250", "Defeat 250 enemies", DeedMetric.Kills, 250);
            Weekly("w-chain-150", "Land 150 PERFECT chain beats", DeedMetric.PerfectChainBeats, 150);
            Weekly("w-shades-3", "Lay 3 shades to rest", DeedMetric.ShadesLaidToRest, 3, DeedNeed.Shade);
            Weekly("w-class-15", "Clear 15 floors with the week's class", DeedMetric.ClassFloors, 15, DeedNeed.Class);
        }

        public static IReadOnlyList<DeedInfo> DailyPool => DailyRows;

        public static IReadOnlyList<DeedInfo> WeeklyPool => WeeklyRows;

        public static DeedInfo Get(string id) => id != null && ById.TryGetValue(id, out var deed) ? deed : null;

        /// <summary>The week's class deed is the featured class's, or the Knight's in a week with none.</summary>
        public static HeroClassId WeekClass(WeeklyTheme theme) => theme?.Class ?? HeroClassId.Knight;

        /// <summary>What a daily deed pays: Renown and gold, and shards (second slot) or Sigils (third slot).</summary>
        public static Reward[] DailyRewards(DeedInfo deed, int slot)
        {
            var renown = Reward.Renown(deed.Hard ? HardDailyRenown : DailyRenown);
            if (slot % 3 == 1) return new[] { renown, Reward.Gold(DailyGold), Reward.Shards(DailyShards) };
            if (slot % 3 == 2) return new[] { renown, Reward.Gold(DailyGold), Reward.Sigils(DailySigils) };
            return new[] { renown, Reward.Gold(DailyGold) };
        }

        public static Reward[] WeeklyRewards() => new[] { Reward.Renown(WeeklyRenown), Reward.Gold(WeeklyGold), Reward.Sigils(WeeklySigils) };

        private static DeedInfo Daily(string id, string text, DeedMetric metric, int target, DeedNeed need = DeedNeed.None, bool hard = false) =>
            Add(DailyRows, new DeedInfo(id, text, metric, target, need, hard));

        private static DeedInfo Weekly(string id, string text, DeedMetric metric, int target, DeedNeed need = DeedNeed.None) =>
            Add(WeeklyRows, new DeedInfo(id, text, metric, target, need, true));

        private static DeedInfo Add(List<DeedInfo> list, DeedInfo deed)
        {
            ById.Add(deed.Id, deed);
            list.Add(deed);
            return deed;
        }
    }

    /// <summary>
    /// Draws the day's three deeds from the UTC day alone. The daily pool is
    /// dealt in blocks of fourteen days, three deeds a day, each deed at most
    /// once per block; a block's first two days never repeat the last two of
    /// the block before. So no deed comes back within three days.
    /// </summary>
    public static class DeedDraw
    {
        public const int PerDay = 3;
        public const int WeeklyCount = 3;

        private const ulong DailySalt = 0x1F83D9ABFB41BD6BUL;
        private const ulong WeeklySalt = 0x5BE0CD19137E2179UL;

        public static int BlockDays => DeedCatalog.DailyPool.Count / PerDay;

        /// <summary>The day's three deeds before the family's needs are checked.</summary>
        public static DeedInfo[] RawForDay(int day)
        {
            int block = LiveCalendar.FloorDiv(day, BlockDays);
            int slot = day - block * BlockDays;
            var order = BlockOrder(block);
            var pool = DeedCatalog.DailyPool;
            return new[] { pool[order[slot * PerDay]], pool[order[slot * PerDay + 1]], pool[order[slot * PerDay + 2]] };
        }

        /// <summary>
        /// The day's deeds for a family: the raw draw, with any deed it cannot
        /// do yet swapped for one it can that is not drawn today and was not
        /// in <paramref name="recent"/> (the ids of the last two days).
        /// </summary>
        public static List<DeedInfo> ForDay(int day, Func<DeedInfo, bool> canDo, ICollection<string> recent)
        {
            var raw = RawForDay(day);
            var picked = new List<DeedInfo>();
            foreach (var deed in raw)
            {
                if (canDo(deed)) picked.Add(deed);
            }

            int salt = 0;
            while (picked.Count < PerDay)
            {
                var swap = Substitute(day, salt++, canDo, picked, recent, raw);
                if (swap == null) break;
                picked.Add(swap);
            }

            return picked;
        }

        /// <summary>A deed the family can do, not in <paramref name="taken"/>, <paramref name="recent"/> or <paramref name="avoid"/>; chosen from the day.</summary>
        public static DeedInfo Substitute(int day, int salt, Func<DeedInfo, bool> canDo, ICollection<DeedInfo> taken, ICollection<string> recent, IEnumerable<DeedInfo> avoid)
        {
            var avoided = new HashSet<string>();
            if (avoid != null)
            {
                foreach (var deed in avoid) avoided.Add(deed.Id);
            }

            var pool = DeedCatalog.DailyPool;
            var order = LiveRandom.Permutation(pool.Count, LiveRandom.Hash(day, salt + 101, DailySalt));
            DeedInfo fallback = null;
            foreach (int i in order)
            {
                var deed = pool[i];
                if (taken.Contains(deed) || !canDo(deed)) continue;
                if (avoided.Contains(deed.Id) || (recent != null && recent.Contains(deed.Id)))
                {
                    if (fallback == null && !avoided.Contains(deed.Id) && !taken.Contains(deed)) fallback = deed;
                    continue;
                }

                return deed;
            }

            return fallback;
        }

        /// <summary>The week's three weekly deeds before needs are checked, then swapped for doable ones.</summary>
        public static List<DeedInfo> ForWeek(int week, Func<DeedInfo, bool> canDo)
        {
            var pool = DeedCatalog.WeeklyPool;
            var order = LiveRandom.Permutation(pool.Count, LiveRandom.Hash(week, WeeklySalt));
            var picked = new List<DeedInfo>();
            foreach (int i in order)
            {
                if (picked.Count == WeeklyCount) break;
                if (canDo(pool[i])) picked.Add(pool[i]);
            }

            return picked;
        }

        private static int[] BlockOrder(int block)
        {
            var pool = DeedCatalog.DailyPool;
            int n = pool.Count;
            var order = LiveRandom.Permutation(n, LiveRandom.Hash(block, DailySalt));
            var before = LiveRandom.Permutation(n, LiveRandom.Hash(block - 1, DailySalt));

            // The last two days of the block before stay as they were drawn (only heads and middles move), so this never recurses.
            var tail = new HashSet<int>();
            int tailStart = (BlockDays - 2) * PerDay;
            for (int i = tailStart; i < BlockDays * PerDay; i++) tail.Add(before[i]);

            int head = 2 * PerDay;
            int next = head;
            for (int i = 0; i < head; i++)
            {
                if (!tail.Contains(order[i])) continue;
                while (next < tailStart && tail.Contains(order[next])) next++;
                if (next >= tailStart) break;
                int t = order[i];
                order[i] = order[next];
                order[next] = t;
                next++;
            }

            return order;
        }
    }

    /// <summary>One deed in play: progress toward its target and whether it was claimed.</summary>
    public sealed class DeedState
    {
        internal DeedState(DeedInfo info, int slot, bool weekly)
        {
            Info = info;
            Slot = slot;
            Weekly = weekly;
        }

        public DeedInfo Info { get; }

        /// <summary>Its place in the day's or week's list (0 to 2); it sets the daily deed's reward.</summary>
        public int Slot { get; }

        public bool Weekly { get; }

        public int Progress { get; internal set; }

        public bool Claimed { get; internal set; }

        /// <summary>The class a weekly class deed asks for (the week's featured class).</summary>
        public HeroClassId? Class { get; internal set; }

        public bool Done => Progress >= Info.Target;

        public bool CanClaim => Done && !Claimed;

        public float Share => Info.Target <= 0 ? 1 : Math.Min(1f, Progress / (float)Info.Target);

        /// <summary>The deed's line with the week's class filled in.</summary>
        public string Text => Class.HasValue && Info.Metric == DeedMetric.ClassFloors && Weekly
            ? Info.Text.Replace("the week's class", "a " + Class.Value)
            : Info.Text;

        public Reward[] Rewards => Weekly ? DeedCatalog.WeeklyRewards() : DeedCatalog.DailyRewards(Info, Slot);
    }

    /// <summary>A deed that moved, for the result screen.</summary>
    public sealed class DeedProgress
    {
        internal DeedProgress(DeedState deed, int before)
        {
            Deed = deed;
            Before = before;
            After = deed.Progress;
        }

        public DeedState Deed { get; }
        public int Before { get; }
        public int After { get; }

        /// <summary>This run finished the deed.</summary>
        public bool Completed => Before < Deed.Info.Target && After >= Deed.Info.Target;
    }

    /// <summary>
    /// What one event adds to each metric. Built from a recorded run (the
    /// Training Yard gives only <see cref="DeedMetric.TrainingSessions"/>, so
    /// practice cannot fill a combat deed) or from one family verb.
    /// </summary>
    public sealed class DeedEvent
    {
        private readonly Dictionary<DeedMetric, int> _values = new Dictionary<DeedMetric, int>();

        public HeroClassId? Class { get; private set; }

        public GameModeId? Mode { get; private set; }

        /// <summary>The live day it happened on (for <see cref="DeedMetric.DailyDays"/>).</summary>
        public int Day { get; private set; }

        public int Get(DeedMetric metric) => _values.TryGetValue(metric, out int n) ? n : 0;

        public void Set(DeedMetric metric, int value)
        {
            if (value > 0) _values[metric] = value;
            else _values.Remove(metric);
        }

        public static DeedEvent Single(DeedMetric metric, int amount = 1)
        {
            var e = new DeedEvent();
            e.Set(metric, amount);
            return e;
        }

        public static DeedEvent FromRun(RunReport report, int banked, HeroClassId? heroClass, int day)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            var e = new DeedEvent { Mode = report.Mode, Day = day };
            var rules = ModeCatalog.RulesFor(report.Mode);
            if (rules.IsPractice)
            {
                e.Set(DeedMetric.TrainingSessions, 1);
                return e;
            }

            var s = report.Stats;
            bool escaped = report.Outcome == RunOutcome.Escaped;
            e.Class = heroClass;
            e.Set(DeedMetric.PerfectParries, s.PerfectParries);
            e.Set(DeedMetric.Parries, s.Parries);
            e.Set(DeedMetric.Dodges, s.Dodges);
            e.Set(DeedMetric.PerfectChainBeats, s.PerfectChainBeats);
            e.Set(DeedMetric.Counters, s.Counters);
            e.Set(DeedMetric.Perfects, s.Perfects);
            e.Set(DeedMetric.Kills, s.Kills);
            e.Set(DeedMetric.ElitesDefeated, s.ElitesDefeated);
            e.Set(DeedMetric.BossesDefeated, s.BossesDefeated.Count);
            e.Set(DeedMetric.FloorsCleared, s.FloorsCleared);
            e.Set(DeedMetric.RoomsWon, s.RoomsWon);
            e.Set(DeedMetric.RoomsPerfect, s.MinigamesPerfected.Count);
            e.Set(DeedMetric.ShadesLaidToRest, s.ShadesLaidToRest.Count);
            e.Set(DeedMetric.PerfectStreak, s.LongestPerfectStreak);
            e.Set(DeedMetric.DeepestFloor, rules.TracksDepth || report.Mode == GameModeId.DailyDen ? report.Floor : 0);
            e.Set(DeedMetric.ModeRuns, 1);
            if (heroClass.HasValue) e.Set(DeedMetric.ClassFloors, s.FloorsCleared);
            if (report.Mode == GameModeId.Gauntlet) e.Set(DeedMetric.GauntletKills, s.Kills);
            if (escaped)
            {
                e.Set(DeedMetric.Escapes, 1);
                e.Set(DeedMetric.BestEscape, banked);
                e.Set(DeedMetric.GoldBanked, banked);
                if (report.Mode == GameModeId.DailyDen && banked > 0) e.Set(DeedMetric.DailyEscapes, 1);
            }

            if (report.Mode == GameModeId.DailyDen) e.Set(DeedMetric.DailyDays, 1);
            return e;
        }
    }

    /// <summary>
    /// The family's deeds: today's three, this week's three, the day's one
    /// free reroll and the ids of the last days' deeds (so a reroll or a
    /// swap never brings back yesterday's deed).
    /// </summary>
    public sealed class DeedBook
    {
        public const int FreeRerolls = 1;

        private readonly List<DeedState> _daily = new List<DeedState>();
        private readonly List<DeedState> _weekly = new List<DeedState>();
        private readonly Dictionary<int, List<string>> _recent = new Dictionary<int, List<string>>();
        private readonly HashSet<int> _dailyDays = new HashSet<int>();

        public int Day { get; private set; } = int.MinValue;

        public int Week { get; private set; } = int.MinValue;

        public int RerollsUsed { get; private set; }

        public IReadOnlyList<DeedState> Daily => _daily;

        public IReadOnlyList<DeedState> Weekly => _weekly;

        public bool CanReroll => RerollsUsed < FreeRerolls;

        /// <summary>Days of this week the Daily Den was played.</summary>
        public IReadOnlyCollection<int> DailyDays => _dailyDays;

        /// <summary>Deals the day's and the week's deeds when the day or week turned. True when anything changed.</summary>
        public bool Roll(int day, Func<DeedInfo, bool> canDo, WeeklyTheme theme)
        {
            bool changed = false;
            if (day != Day)
            {
                Day = day;
                RerollsUsed = 0;
                _daily.Clear();
                var deeds = DeedDraw.ForDay(day, canDo, RecentIds(day));
                for (int i = 0; i < deeds.Count; i++) _daily.Add(new DeedState(deeds[i], i, false));
                Remember(day);
                changed = true;
            }

            int week = LiveCalendar.WeekOf(day);
            if (week != Week)
            {
                Week = week;
                _weekly.Clear();
                _dailyDays.Clear();
                var deeds = DeedDraw.ForWeek(week, canDo);
                for (int i = 0; i < deeds.Count; i++)
                {
                    var state = new DeedState(deeds[i], i, true);
                    if (deeds[i].Metric == DeedMetric.ClassFloors) state.Class = DeedCatalog.WeekClass(theme);
                    _weekly.Add(state);
                }

                changed = true;
            }

            return changed;
        }

        /// <summary>Swaps an unclaimed daily deed for another; the day's free reroll. Its progress starts over.</summary>
        public DeedState Reroll(int slot, Func<DeedInfo, bool> canDo)
        {
            if (!CanReroll || slot < 0 || slot >= _daily.Count || _daily[slot].Claimed) return null;
            var taken = new List<DeedInfo>();
            foreach (var d in _daily) taken.Add(d.Info);
            var swap = DeedDraw.Substitute(Day, 7 + RerollsUsed, canDo, taken, RecentIds(Day), null);
            if (swap == null) return null;
            RerollsUsed++;
            var state = new DeedState(swap, slot, false);
            _daily[slot] = state;
            Remember(Day);
            return state;
        }

        /// <summary>Adds an event to every open deed. Returns the deeds that moved.</summary>
        public List<DeedProgress> Apply(DeedEvent e)
        {
            var moved = new List<DeedProgress>();
            if (e == null) return moved;
            if (e.Get(DeedMetric.DailyDays) > 0)
            {
                if (!_dailyDays.Add(e.Day)) e.Set(DeedMetric.DailyDays, 0);
            }

            foreach (var deed in _daily) Add(deed, e, moved);
            foreach (var deed in _weekly) Add(deed, e, moved);
            return moved;
        }

        private static void Add(DeedState deed, DeedEvent e, List<DeedProgress> moved)
        {
            if (deed.Claimed || deed.Done) return;
            var info = deed.Info;
            if (info.Mode.HasValue && e.Mode != info.Mode.Value && info.Metric == DeedMetric.ModeRuns) return;
            var wantClass = deed.Class ?? info.Class;
            if (info.Metric == DeedMetric.ClassFloors && (!e.Class.HasValue || !wantClass.HasValue || e.Class.Value != wantClass.Value)) return;
            int value = e.Get(info.Metric);
            if (value <= 0) return;
            int before = deed.Progress;
            deed.Progress = info.IsBest ? Math.Max(deed.Progress, value) : deed.Progress + value;
            deed.Progress = Math.Min(deed.Progress, info.Target);
            if (deed.Progress != before) moved.Add(new DeedProgress(deed, before));
        }

        private HashSet<string> RecentIds(int day)
        {
            var ids = new HashSet<string>();
            for (int d = day - 2; d <= day; d++)
            {
                if (_recent.TryGetValue(d, out var list)) ids.UnionWith(list);
            }

            return ids;
        }

        private void Remember(int day)
        {
            var list = new List<string>();
            foreach (var d in _daily) list.Add(d.Info.Id);
            if (_recent.TryGetValue(day, out var old)) list.AddRange(old);
            _recent[day] = list;
            var stale = new List<int>();
            foreach (var key in _recent.Keys)
            {
                if (key < day - 3 || key > day) stale.Add(key);
            }

            foreach (var key in stale) _recent.Remove(key);
        }

        // Save support.

        internal IReadOnlyDictionary<int, List<string>> Recent => _recent;

        internal void Restore(int day, int week, int rerolls, IEnumerable<DeedState> daily, IEnumerable<DeedState> weekly, IEnumerable<KeyValuePair<int, List<string>>> recent, IEnumerable<int> dailyDays)
        {
            Day = day;
            Week = week;
            RerollsUsed = Math.Max(0, rerolls);
            _daily.AddRange(daily);
            _weekly.AddRange(weekly);
            foreach (var r in recent) _recent[r.Key] = r.Value;
            _dailyDays.UnionWith(dailyDays);
        }

        internal static DeedState Restored(DeedInfo info, int slot, bool weekly, int progress, bool claimed, HeroClassId? heroClass) =>
            new DeedState(info, slot, weekly) { Progress = Math.Max(0, Math.Min(info.Target, progress)), Claimed = claimed, Class = heroClass };
    }
}
