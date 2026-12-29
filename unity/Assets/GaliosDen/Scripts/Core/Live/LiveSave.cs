using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Live
{
    // Save records for the live side, in the style of SaveData: [Serializable]
    // classes with public fields and lists only, enums by name. A save from
    // before the live side has no "live" block and loads with a fresh one.

    /// <summary>The live side of the save.</summary>
    [Serializable]
    public sealed class LiveRecord
    {
        public string playerId;

        /// <summary>The random id the online boards know this save by (only its hash is stored there).</summary>
        public string deviceId;
        public int latestDay = int.MinValue;
        public int sigils;
        public int renown;

        public int ledgerDay = int.MinValue;
        public List<CountRecord> ledgerTotals = new List<CountRecord>();
        public List<CountRecord> ledgerToday = new List<CountRecord>();
        public List<LedgerLineRecord> ledgerLines = new List<LedgerLineRecord>();

        public List<string> cosmetics = new List<string>();
        public List<string> worn = new List<string>();

        public int deedDay = int.MinValue;
        public int deedWeek = int.MinValue;
        public int rerollsUsed;
        public List<DeedRecord> dailyDeeds = new List<DeedRecord>();
        public List<DeedRecord> weeklyDeeds = new List<DeedRecord>();
        public List<RecentDeedsRecord> recentDeeds = new List<RecentDeedsRecord>();
        public List<int> dailyDenDays = new List<int>();

        public int hearthClaimed;
        public int hearthStreak;
        public int hearthBest;
        public int hearthLastDay = int.MinValue;
        public int hearthGraceWeek = int.MinValue;
        public List<int> hearthDays = new List<int>();

        public int seasonIndex = int.MinValue;
        public int seasonRenown;
        public int seasonTiersPaid;

        public List<BoardEntryRecord> bests = new List<BoardEntryRecord>();
        public List<ChampionSaveRecord> champions = new List<ChampionSaveRecord>();
        public List<BoardEntryRecord> outbox = new List<BoardEntryRecord>();
    }

    [Serializable]
    public sealed class LedgerLineRecord
    {
        public int day;
        public string source;
        public string kind;
        public int amount;
        public string id;
    }

    [Serializable]
    public sealed class DeedRecord
    {
        public string id;
        public int slot;
        public int progress;
        public bool claimed;

        /// <summary>The weekly class deed's class; empty for others.</summary>
        public string heroClass;
    }

    [Serializable]
    public sealed class RecentDeedsRecord
    {
        public int day;
        public List<string> ids = new List<string>();
    }

    [Serializable]
    public sealed class BoardEntryRecord
    {
        public string board;
        public string house;
        public string title;
        public string heroClass;
        public int score;
        public int floor;
        public int blight;
        public bool escaped;

        /// <summary>Times the run was continued after the game was closed; missing (0) in older saves.</summary>
        public int resumes;
    }

    [Serializable]
    public sealed class ChampionSaveRecord
    {
        public string heroClass;
        public int upTo;
        public List<int> best = new List<int>();
        public List<int> floor = new List<int>();
        public List<bool> escaped = new List<bool>();
    }

    /// <summary>Converts the live side to and from its save records.</summary>
    internal static class LiveMapper
    {
        public static LiveRecord Save(HouseLive live)
        {
            var r = new LiveRecord
            {
                playerId = live.PlayerId,
                deviceId = live.DeviceId,
                latestDay = live.Guard.LatestDay,
                sigils = live.Sigils,
                renown = live.Renown,
                ledgerDay = live.Ledger.Day,
                deedDay = live.Deeds.Day,
                deedWeek = live.Deeds.Week,
                rerollsUsed = live.Deeds.RerollsUsed,
                hearthClaimed = live.Hearth.Claimed,
                hearthStreak = live.Hearth.Streak,
                hearthBest = live.Hearth.BestStreak,
                hearthLastDay = live.Hearth.LastDay,
                hearthGraceWeek = live.Hearth.GraceWeek,
                seasonIndex = live.SeasonIndex,
                seasonRenown = live.SeasonRenown,
                seasonTiersPaid = live.SeasonTiersPaid,
            };

            foreach (var t in live.Ledger.Totals) r.ledgerTotals.Add(new CountRecord { id = t.Key.ToString(), count = t.Value });
            foreach (var t in live.Ledger.TodayTotals) r.ledgerToday.Add(new CountRecord { id = t.Key.ToString(), count = t.Value });
            foreach (var l in live.Ledger.Lines) r.ledgerLines.Add(new LedgerLineRecord { day = l.Day, source = l.Source.ToString(), kind = l.Kind.ToString(), amount = l.Amount, id = l.Id });
            var owned = new List<string>(live.Wardrobe.Owned);
            owned.Sort(StringComparer.Ordinal);
            r.cosmetics = owned;
            foreach (var w in live.Wardrobe.WornIds) r.worn.Add(w.Value);
            r.worn.Sort(StringComparer.Ordinal);
            foreach (var d in live.Deeds.Daily) r.dailyDeeds.Add(Deed(d));
            foreach (var d in live.Deeds.Weekly) r.weeklyDeeds.Add(Deed(d));
            foreach (var pair in live.Deeds.Recent) r.recentDeeds.Add(new RecentDeedsRecord { day = pair.Key, ids = new List<string>(pair.Value) });
            r.recentDeeds.Sort((a, b) => a.day.CompareTo(b.day));
            r.dailyDenDays = new List<int>(live.Deeds.DailyDays);
            r.dailyDenDays.Sort();
            r.hearthDays = new List<int>(live.Hearth.ClaimedDays);
            foreach (var e in live.Bests) r.bests.Add(Entry(e));
            r.bests.Sort((a, b) => string.CompareOrdinal(a.board, b.board));
            foreach (var pair in live.Champions)
            {
                var c = new ChampionSaveRecord { heroClass = pair.Key.ToString(), upTo = pair.Value.UpTo };
                c.best.AddRange(pair.Value.Best);
                c.floor.AddRange(pair.Value.Floor);
                c.escaped.AddRange(pair.Value.Escaped);
                r.champions.Add(c);
            }

            r.champions.Sort((a, b) => string.CompareOrdinal(a.heroClass, b.heroClass));
            foreach (var e in live.Outbox) r.outbox.Add(Entry(e));
            return r;
        }

        public static void Load(LiveRecord r, HouseLive live, Func<IRandom> idRandom)
        {
            r = r ?? new LiveRecord();
            live.PlayerId = string.IsNullOrEmpty(r.playerId) ? NewPlayerId(idRandom()) : r.playerId;
            live.DeviceId = OnlineRules.IsDeviceId(r.deviceId) ? r.deviceId : null;
            if (r.latestDay != int.MinValue) live.Guard.Restore(r.latestDay);
            live.Sigils = Math.Max(0, r.sigils);
            live.Renown = Math.Max(0, r.renown);

            var totals = new List<KeyValuePair<RewardKind, int>>();
            foreach (var c in Items(r.ledgerTotals))
            {
                if (c != null && Enum.TryParse(c.id, out RewardKind k)) totals.Add(new KeyValuePair<RewardKind, int>(k, c.count));
            }

            var today = new List<KeyValuePair<RewardKind, int>>();
            foreach (var c in Items(r.ledgerToday))
            {
                if (c != null && Enum.TryParse(c.id, out RewardKind k)) today.Add(new KeyValuePair<RewardKind, int>(k, c.count));
            }

            var lines = new List<LedgerLine>();
            foreach (var l in Items(r.ledgerLines))
            {
                if (l == null || !Enum.TryParse(l.source, out RewardSource s) || !Enum.TryParse(l.kind, out RewardKind k)) continue;
                lines.Add(new LedgerLine(l.day, s, k, l.amount, l.id));
            }

            live.Ledger.Restore(r.ledgerDay, totals, today, lines);

            foreach (var id in Items(r.cosmetics)) live.Wardrobe.Add(id);
            foreach (var id in Items(r.worn)) live.Wardrobe.Wear(id);

            var daily = new List<DeedState>();
            foreach (var d in Items(r.dailyDeeds))
            {
                var info = DeedCatalog.Get(d?.id);
                if (info != null) daily.Add(DeedBook.Restored(info, d.slot, false, d.progress, d.claimed, null));
            }

            var weekly = new List<DeedState>();
            foreach (var d in Items(r.weeklyDeeds))
            {
                var info = DeedCatalog.Get(d?.id);
                if (info == null) continue;
                HeroClassId? cls = Enum.TryParse(d.heroClass, out HeroClassId c) && Enum.IsDefined(typeof(HeroClassId), c) ? c : (HeroClassId?)null;
                weekly.Add(DeedBook.Restored(info, d.slot, true, d.progress, d.claimed, cls));
            }

            var recent = new List<KeyValuePair<int, List<string>>>();
            foreach (var rd in Items(r.recentDeeds))
            {
                if (rd != null) recent.Add(new KeyValuePair<int, List<string>>(rd.day, new List<string>(Items(rd.ids))));
            }

            // A save whose deeds were lost (an old build) deals them again.
            bool dealt = daily.Count > 0;
            live.Deeds.Restore(dealt ? r.deedDay : int.MinValue, weekly.Count > 0 ? r.deedWeek : int.MinValue, r.rerollsUsed, daily, weekly, recent, Items(r.dailyDenDays));

            live.Hearth.Restore(r.hearthClaimed, r.hearthStreak, r.hearthBest, r.hearthLastDay, r.hearthGraceWeek, Items(r.hearthDays));
            live.SeasonIndex = r.seasonIndex;
            live.SeasonRenown = Math.Max(0, r.seasonRenown);
            live.SeasonTiersPaid = Math.Max(0, r.seasonTiersPaid);

            foreach (var e in Items(r.bests))
            {
                var entry = Entry(e, live.PlayerId);
                if (entry != null) live.RestoreBest(entry);
            }

            foreach (var c in Items(r.champions))
            {
                if (c == null || !Enum.TryParse(c.heroClass, out HeroClassId cls) || !Enum.IsDefined(typeof(HeroClassId), cls)) continue;
                var record = new ChampionRecord { UpTo = c.upTo };
                for (int i = 0; i < RivalFields.ChampionCount; i++)
                {
                    record.Best[i] = i < Items(c.best).Count ? c.best[i] : 0;
                    record.Floor[i] = i < Items(c.floor).Count ? c.floor[i] : 0;
                    record.Escaped[i] = i < Items(c.escaped).Count && c.escaped[i];
                }

                live.RestoreChampion(cls, record);
            }

            foreach (var e in Items(r.outbox))
            {
                var entry = Entry(e, live.PlayerId);
                if (entry != null) live.RestoreOutbox(entry);
            }
        }

        /// <summary>A random 16-hex-digit id: it names nothing about the player.</summary>
        public static string NewPlayerId(IRandom random)
        {
            var chars = new char[16];
            const string hex = "0123456789abcdef";
            for (int i = 0; i < chars.Length; i++) chars[i] = hex[random.Range(0, 15)];
            return new string(chars);
        }

        private static DeedRecord Deed(DeedState d) =>
            new DeedRecord { id = d.Info.Id, slot = d.Slot, progress = d.Progress, claimed = d.Claimed, heroClass = d.Class?.ToString() ?? string.Empty };

        private static BoardEntryRecord Entry(LeaderboardEntry e) =>
            new BoardEntryRecord
            {
                board = e.BoardKey,
                house = e.House,
                title = e.Title,
                heroClass = e.Class?.ToString() ?? string.Empty,
                score = e.Score,
                floor = e.Floor,
                blight = e.Blight,
                escaped = e.Escaped,
                resumes = e.Resumes,
            };

        private static LeaderboardEntry Entry(BoardEntryRecord r, string playerId)
        {
            if (r == null || !BoardId.TryParse(r.board, out var board)) return null;
            HeroClassId? cls = Enum.TryParse(r.heroClass, out HeroClassId c) && Enum.IsDefined(typeof(HeroClassId), c) ? c : (HeroClassId?)null;
            return new LeaderboardEntry(playerId, r.house, r.title, cls, r.score, r.floor, r.blight, board, r.escaped, resumes: r.resumes);
        }

        private static List<T> Items<T>(List<T> items) => items ?? new List<T>();
    }
}
