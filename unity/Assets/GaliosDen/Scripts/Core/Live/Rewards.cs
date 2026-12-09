using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Live
{
    /// <summary>What a live reward gives.</summary>
    public enum RewardKind
    {
        Gold,
        Shards,

        /// <summary>The prestige currency: it buys cosmetics and nothing else.</summary>
        Sigils,

        /// <summary>House Rank experience.</summary>
        Renown,

        /// <summary>One gear item, by key ("base-id:Rarity").</summary>
        Gear,

        /// <summary>A pack's items, by <see cref="PackId"/> name, opened for free.</summary>
        Pack,

        /// <summary>A cosmetic by id (crest, cloak, trail, Hall ornament).</summary>
        Cosmetic,

        /// <summary>A title by id (a cosmetic of kind <see cref="CosmeticKind.Title"/>).</summary>
        Title,
    }

    /// <summary>Where a reward came from. Repeatable sources share the daily caps; one-time tracks do not.</summary>
    public enum RewardSource
    {
        DailyDeed,
        WeeklyDeed,
        Hearth,
        Rank,
        Season,

        /// <summary>The Pact of Damnation's one-time boss bounties (paid by the pact branch).</summary>
        Pact,

        /// <summary>Renown from playing a run.</summary>
        Run,
    }

    /// <summary>One reward: a kind, an amount and, for items, an id.</summary>
    public sealed class Reward
    {
        public Reward(RewardKind kind, int amount, string id = null)
        {
            Kind = kind;
            Amount = Math.Max(0, amount);
            Id = id ?? string.Empty;
        }

        public RewardKind Kind { get; }

        /// <summary>How much of a currency; 1 for an item.</summary>
        public int Amount { get; }

        /// <summary>The item, pack, cosmetic or title id; empty for currencies.</summary>
        public string Id { get; }

        public static Reward Gold(int amount) => new Reward(RewardKind.Gold, amount);

        public static Reward Shards(int amount) => new Reward(RewardKind.Shards, amount);

        public static Reward Sigils(int amount) => new Reward(RewardKind.Sigils, amount);

        public static Reward Renown(int amount) => new Reward(RewardKind.Renown, amount);

        public static Reward Pack(PackId pack) => new Reward(RewardKind.Pack, 1, pack.ToString());

        public static Reward Cosmetic(string id) => new Reward(RewardKind.Cosmetic, 1, id);

        public static Reward Title(string id) => new Reward(RewardKind.Title, 1, id);

        public static Reward Item(GearItem item) => new Reward(RewardKind.Gear, 1, item.Key);

        public bool IsCurrency => Kind == RewardKind.Gold || Kind == RewardKind.Shards || Kind == RewardKind.Sigils || Kind == RewardKind.Renown;

        /// <summary>A short label: "40 gold", "5 Sigils", "Crypt Cache", "Ivory crest".</summary>
        public string Text
        {
            get
            {
                switch (Kind)
                {
                    case RewardKind.Gold: return Amount + " gold";
                    case RewardKind.Shards: return Amount + " shards";
                    case RewardKind.Sigils: return Amount + (Amount == 1 ? " Sigil" : " Sigils");
                    case RewardKind.Renown: return Amount + " Renown";
                    case RewardKind.Pack:
                        return Enum.TryParse(Id, out PackId pack) ? PackCatalog.Get(pack).Name : Id;
                    case RewardKind.Gear:
                        return GearCatalog.TryGet(Id.Split(':')[0], out var info) ? info.Name : Id;
                    default:
                        var cosmetic = CosmeticCatalog.Get(Id);
                        return cosmetic?.Name ?? Id;
                }
            }
        }

        public override string ToString() => Text;
    }

    /// <summary>What a grant did: what arrived, and what the daily cap turned into Renown.</summary>
    public sealed class RewardResult
    {
        internal RewardResult(Reward asked, RewardSource source)
        {
            Asked = asked;
            Source = source;
        }

        public Reward Asked { get; }

        public RewardSource Source { get; }

        /// <summary>The currency that arrived (all of it unless a cap cut it).</summary>
        public int Granted { get; internal set; }

        /// <summary>Currency over the day's cap, paid as Renown instead (never lost).</summary>
        public int OverCap { get; internal set; }

        /// <summary>Renown paid for <see cref="OverCap"/>.</summary>
        public int RenownInstead { get; internal set; }

        /// <summary>Items that arrived: pack contents or the gear item.</summary>
        public IReadOnlyList<GearGrant> Items { get; internal set; } = Array.Empty<GearGrant>();

        /// <summary>A cosmetic or title already owned: it turns into Sigils.</summary>
        public int DuplicateSigils { get; internal set; }

        /// <summary>House ranks gained by this grant's Renown.</summary>
        public IReadOnlyList<int> RanksGained { get; internal set; } = Array.Empty<int>();
    }

    /// <summary>
    /// The live side's daily caps. Only the repeatable sources (deeds and the
    /// Hearth) count: one-time tracks (rank, season, pact bounties) are
    /// finite by construction. Currency over a cap becomes Renown, so a claim
    /// never feels lost, and Renown is worth no gold.
    /// </summary>
    public static class RewardCaps
    {
        public const int GoldPerDay = 250;
        public const int ShardsPerDay = 12;
        public const int SigilsPerDay = 40;

        /// <summary>Renown paid for each gold, shard and Sigil over a cap.</summary>
        public const int RenownPerGold = 1;
        public const int RenownPerShard = 8;
        public const int RenownPerSigil = 4;

        /// <summary>Sigils for a cosmetic the family already owns.</summary>
        public const int DuplicateCosmeticSigils = 10;

        public static int CapFor(RewardKind kind)
        {
            switch (kind)
            {
                case RewardKind.Gold: return GoldPerDay;
                case RewardKind.Shards: return ShardsPerDay;
                case RewardKind.Sigils: return SigilsPerDay;
                default: return int.MaxValue;
            }
        }

        public static int RenownFor(RewardKind kind, int over)
        {
            switch (kind)
            {
                case RewardKind.Gold: return over * RenownPerGold;
                case RewardKind.Shards: return over * RenownPerShard;
                case RewardKind.Sigils: return over * RenownPerSigil;
                default: return 0;
            }
        }

        public static bool IsCapped(RewardSource source) =>
            source == RewardSource.DailyDeed || source == RewardSource.WeeklyDeed || source == RewardSource.Hearth;
    }

    /// <summary>One line of the ledger.</summary>
    public sealed class LedgerLine
    {
        public LedgerLine(int day, RewardSource source, RewardKind kind, int amount, string id)
        {
            Day = day;
            Source = source;
            Kind = kind;
            Amount = amount;
            Id = id ?? string.Empty;
        }

        public int Day { get; }
        public RewardSource Source { get; }
        public RewardKind Kind { get; }
        public int Amount { get; }
        public string Id { get; }
    }

    /// <summary>
    /// Every live reward ever granted: the totals by kind and source, today's
    /// capped totals, and the latest lines for the Today sheet. The economy
    /// guard tests read the totals.
    /// </summary>
    public sealed class RewardLedger
    {
        /// <summary>Lines kept for the sheet's history.</summary>
        public const int KeepLines = 40;

        private readonly Dictionary<RewardKind, int> _total = new Dictionary<RewardKind, int>();
        private readonly Dictionary<RewardKind, int> _today = new Dictionary<RewardKind, int>();
        private readonly Dictionary<RewardSource, int> _goldBySource = new Dictionary<RewardSource, int>();
        private readonly List<LedgerLine> _lines = new List<LedgerLine>();

        /// <summary>The day <see cref="Today"/> counts.</summary>
        public int Day { get; private set; } = int.MinValue;

        public IReadOnlyList<LedgerLine> Lines => _lines;

        public int Total(RewardKind kind) => _total.TryGetValue(kind, out int n) ? n : 0;

        /// <summary>Capped currency granted today (repeatable sources only).</summary>
        public int Today(RewardKind kind, int day) => day == Day && _today.TryGetValue(kind, out int n) ? n : 0;

        public int GoldFrom(RewardSource source) => _goldBySource.TryGetValue(source, out int n) ? n : 0;

        /// <summary>Room left under today's cap.</summary>
        public int RoomToday(RewardKind kind, int day) => Math.Max(0, RewardCaps.CapFor(kind) - Today(kind, day));

        internal void Note(int day, RewardSource source, RewardKind kind, int amount, string id, bool capped)
        {
            if (amount <= 0 && string.IsNullOrEmpty(id)) return;
            if (day != Day && capped)
            {
                Day = day;
                _today.Clear();
            }

            _total[kind] = Total(kind) + amount;
            if (capped) _today[kind] = Today(kind, day) + amount;
            if (kind == RewardKind.Gold) _goldBySource[source] = GoldFrom(source) + amount;
            _lines.Add(new LedgerLine(day, source, kind, amount, id));
            while (_lines.Count > KeepLines) _lines.RemoveAt(0);
        }

        internal void Restore(int day, IEnumerable<KeyValuePair<RewardKind, int>> totals, IEnumerable<KeyValuePair<RewardKind, int>> today, IEnumerable<LedgerLine> lines)
        {
            Day = day;
            foreach (var t in totals) _total[t.Key] = Math.Max(0, t.Value);
            foreach (var t in today) _today[t.Key] = Math.Max(0, t.Value);
            foreach (var line in lines) _lines.Add(line);
        }

        internal IEnumerable<KeyValuePair<RewardKind, int>> Totals => _total;

        internal IEnumerable<KeyValuePair<RewardKind, int>> TodayTotals => _today;
    }

    /// <summary>
    /// The one door every live reward walks through: deeds, the Hearth, the
    /// rank and season tracks, and the pact branch's bounties. It applies
    /// the daily caps, writes the ledger, raises the House Rank for Renown
    /// and fires <see cref="Progression.Changed"/> once.
    /// </summary>
    public static class Rewards
    {
        /// <summary>Grants one reward on the family's current live day.</summary>
        public static RewardResult Grant(Progression progression, Reward reward, RewardSource source)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            if (reward == null) throw new ArgumentNullException(nameof(reward));
            var result = progression.Live.Apply(reward, source);
            progression.NotifyChanged();
            return result;
        }

        /// <summary>Grants several rewards in order.</summary>
        public static List<RewardResult> GrantAll(Progression progression, IEnumerable<Reward> rewards, RewardSource source)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            var results = new List<RewardResult>();
            foreach (var reward in rewards) results.Add(progression.Live.Apply(reward, source));
            progression.NotifyChanged();
            return results;
        }

        /// <summary>A seed for opening a reward pack: stable for the save's state, so the same claim always opens the same way.</summary>
        internal static IRandom PackRandom(int day, int lines, int pulls) =>
            new SeededRandom(unchecked((ulong)(day * 92821L + lines * 68917L + pulls * 7919L + 0x5EA1)));
    }
}
