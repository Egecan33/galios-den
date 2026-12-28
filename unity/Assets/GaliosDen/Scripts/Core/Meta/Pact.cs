using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// The twenty conditions of the Pact of Damnation, in the order the pact
    /// sheet lists them (grouped by the boss that unlocks them). Stored by
    /// name in saves, so the order may change.
    /// </summary>
    public enum PactConditionId
    {
        WhettedFangs,
        BloatedFlesh,
        BitterDraughts,
        WitheredHeir,
        GateToll,
        QuickenedPulse,

        NarrowPath,
        ForkedTongues,
        VeiledDen,
        RustAndRot,

        StoneSkin,
        GildedHost,
        BloodFury,
        SleepingRelics,

        EndlessLitany,
        WardensWrath,
        SealedGate,
        TaintedBlood,

        Hourglass,
        ColdHearth,
    }

    /// <summary>One rank of a condition: what it adds to the Blight and its one-line rule.</summary>
    public sealed class PactRank
    {
        internal PactRank(int points, string rule)
        {
            Points = points;
            Rule = rule;
        }

        /// <summary>Blight this rank adds on top of the ranks below it.</summary>
        public int Points { get; }

        /// <summary>The whole rule at this rank, short enough for a phone.</summary>
        public string Rule { get; }
    }

    /// <summary>A condition of the pact: its name, its flavour, which boss unlocks it and its ranks.</summary>
    public sealed class PactCondition
    {
        internal PactCondition(PactConditionId id, string name, string flavor, BossId unlockedBy, params PactRank[] ranks)
        {
            Id = id;
            Name = name;
            Flavor = flavor;
            UnlockedBy = unlockedBy;
            Ranks = ranks;
        }

        public PactConditionId Id { get; }

        public string Name { get; }

        /// <summary>A line of lore for the Codex.</summary>
        public string Flavor { get; }

        /// <summary>The boss whose first fall opens this condition.</summary>
        public BossId UnlockedBy { get; }

        /// <summary>Ranks 1 to <see cref="MaxRank"/> (index 0 is rank 1).</summary>
        public IReadOnlyList<PactRank> Ranks { get; }

        public int MaxRank => Ranks.Count;

        /// <summary>Blight of the condition sworn at <paramref name="rank"/> (0 for rank 0).</summary>
        public int PointsAt(int rank)
        {
            int points = 0;
            for (int i = 0; i < Math.Min(rank, Ranks.Count); i++) points += Ranks[i].Points;
            return points;
        }

        /// <summary>The rule at <paramref name="rank"/>; the first rank's rule for rank 0.</summary>
        public string RuleAt(int rank) => Ranks[Math.Max(0, Math.Min(Ranks.Count - 1, rank - 1))].Rule;

        /// <summary>The most Blight this condition can add.</summary>
        public int MaxPoints => PointsAt(MaxRank);
    }

    /// <summary>
    /// Every condition of the Pact of Damnation with its ranks. The numbers
    /// behind each rule live in <see cref="PactTuning"/>; see unity/DESIGN.md
    /// ("Pact of Damnation") for why each one is priced as it is.
    /// </summary>
    public static class PactCatalog
    {
        private static readonly PactCondition[] Conditions =
        {
            // Gabalio's chapter: open as soon as the pact is (the Bone Colossus opens it).
            new PactCondition(PactConditionId.WhettedFangs, "Whetted Fangs", "The den sharpens what it keeps for your family.", BossId.Galio,
                R(1, "Enemies hit 6% harder"), R(1, "Enemies hit 12% harder"), R(1, "Enemies hit 18% harder")),
            new PactCondition(PactConditionId.BloatedFlesh, "Bloated Flesh", "Everything below has fed well on your kin.", BossId.Galio,
                R(1, "Enemies have 8% more health"), R(1, "Enemies have 16% more health"), R(1, "Enemies have 24% more health")),
            new PactCondition(PactConditionId.BitterDraughts, "Bitter Draughts", "The flasks taste of grave dirt.", BossId.Galio,
                R(1, "One health potion fewer to start"), R(1, "One potion fewer; potions heal 30% less"), R(1, "One potion fewer; potions heal 50% less")),
            new PactCondition(PactConditionId.WitheredHeir, "Withered Heir", "The child is sworn thin before the first step.", BossId.Galio,
                R(1, "Max health 6% lower"), R(1, "Max health 12% lower")),
            new PactCondition(PactConditionId.GateToll, "The Gate's Toll", "The gate takes its share of whatever leaves the den.", BossId.Galio,
                R(1, "Escaping keeps 85% of the gold carried"), R(1, "Escaping keeps 70% of the gold carried")),
            new PactCondition(PactConditionId.QuickenedPulse, "Quickened Pulse", "The den's heart beats faster when you are near.", BossId.Galio,
                R(2, "Enemy attacks 3% faster"), R(2, "Enemy attacks 6% faster")),

            // The Hexmother.
            new PactCondition(PactConditionId.NarrowPath, "Narrow Path", "Fate leaves less room to slip through.", BossId.Hexmother,
                R(1, "Timing windows 5% narrower"), R(1, "Timing windows 10% narrower"), R(1, "Timing windows 15% narrower")),
            new PactCondition(PactConditionId.ForkedTongues, "Forked Tongues", "Every blow may hide a lie.", BossId.Hexmother,
                R(1, "1 combo in 3 hides an extra feint"), R(1, "2 combos in 3 hide an extra feint")),
            new PactCondition(PactConditionId.VeiledDen, "Veiled Den", "The candles gutter when you look too hard.", BossId.Hexmother,
                R(1, "Every ring fades halfway, and false rings appear")),
            new PactCondition(PactConditionId.RustAndRot, "Rust and Rot", "Iron forgets it was ever a blade.", BossId.Hexmother,
                R(2, "Gear gives half its health and attack, and wears out twice as fast")),

            // The Bone Colossus.
            new PactCondition(PactConditionId.StoneSkin, "Stone Skin", "Only a true blow finds the flesh beneath.", BossId.Colossus,
                R(1, "GOOD hits deal 65%"), R(1, "GOOD hits deal 45%")),
            new PactCondition(PactConditionId.GildedHost, "Gilded Host", "The den dresses its servants in your gold.", BossId.Colossus,
                R(1, "Elites from floor 2, 75% of the time, with no extra loot"), R(1, "Up to two elites a floor, each with two extra traits")),
            new PactCondition(PactConditionId.BloodFury, "Blood Fury", "A wounded thing of the den does not run.", BossId.Colossus,
                R(1, "Under half health, foes rage: +1 attack, +25% damage"), R(1, "Under half health, foes rage: +1 attack, +50% damage")),
            new PactCondition(PactConditionId.SleepingRelics, "Sleeping Relics", "The heirlooms stay on the mantel, dreaming.", BossId.Colossus,
                R(2, "Heirlooms do nothing")),

            // The Shade Knight.
            new PactCondition(PactConditionId.EndlessLitany, "Endless Litany", "The den's prayers have no amen.", BossId.ShadeKnight,
                R(2, "Combos up to 1 attack longer"), R(2, "Combos up to 2 attacks longer")),
            new PactCondition(PactConditionId.WardensWrath, "Wardens' Wrath", "The wardens remember every heir who passed.", BossId.ShadeKnight,
                R(2, "Bosses end every combo with a new move"), R(2, "...and rise once more: a last phase, healed by a fifth")),
            new PactCondition(PactConditionId.SealedGate, "Sealed Gate", "Past a warden, the way home is barred for a floor.", BossId.ShadeKnight,
                R(1, "No escape at the gate after a boss")),
            new PactCondition(PactConditionId.TaintedBlood, "Tainted Blood", "Something old wakes in the child's veins.", BossId.ShadeKnight,
                R(2, "The heir carries one more burden, with no gold for it")),

            // The First Keeper.
            new PactCondition(PactConditionId.Hourglass, "Sands of the Floor", "The Keeper's hourglass turns when you enter.", BossId.FirstKeeper,
                R(1, "After 90 s on a floor, every exchange costs 3% health"), R(1, "After 70 s on a floor, every exchange costs 3% health")),
            new PactCondition(PactConditionId.ColdHearth, "Cold Hearth", "The manor's fires are banked while you are below.", BossId.FirstKeeper,
                R(2, "The Apothecary sleeps"), R(2, "The Apothecary, Forge, Infirmary and Training Yard sleep")),
        };

        public static IReadOnlyList<PactCondition> All => Conditions;

        public static int Count => Conditions.Length;

        public static PactCondition Get(PactConditionId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Conditions.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Conditions[index];
        }

        /// <summary>The most Blight the whole pact can reach: every condition at its last rank.</summary>
        public static int MaxBlight
        {
            get
            {
                int total = 0;
                foreach (var condition in Conditions) total += condition.MaxPoints;
                return total;
            }
        }

        /// <summary>The conditions a boss's first fall unlocks, in catalog order.</summary>
        public static IReadOnlyList<PactCondition> UnlockedBy(BossId boss)
        {
            var list = new List<PactCondition>();
            foreach (var condition in Conditions)
            {
                if (condition.UnlockedBy == boss) list.Add(condition);
            }

            return list;
        }

        private static PactRank R(int points, string rule) => new PactRank(points, rule);
    }

    /// <summary>
    /// A sworn pact: a rank (0 is not sworn) for each condition. Blight is the
    /// sum of the sworn ranks' points. A pact is a value: <see cref="With"/>
    /// returns a changed copy.
    /// </summary>
    public sealed class Pact
    {
        private readonly int[] _ranks;

        public Pact()
        {
            _ranks = new int[PactCatalog.Count];
        }

        private Pact(int[] ranks)
        {
            _ranks = ranks;
        }

        /// <summary>No condition sworn: Blight 0.</summary>
        public static Pact None => new Pact();

        public int Rank(PactConditionId id) => _ranks[(int)PactCatalog.Get(id).Id];

        public bool IsSworn(PactConditionId id) => Rank(id) > 0;

        public bool IsEmpty => Blight == 0;

        /// <summary>The run's Blight level: every sworn rank's points added up.</summary>
        public int Blight
        {
            get
            {
                int total = 0;
                foreach (var condition in PactCatalog.All) total += condition.PointsAt(_ranks[(int)condition.Id]);
                return total;
            }
        }

        /// <summary>The sworn conditions in catalog order.</summary>
        public IReadOnlyList<PactConditionId> Sworn
        {
            get
            {
                var list = new List<PactConditionId>();
                foreach (var condition in PactCatalog.All)
                {
                    if (_ranks[(int)condition.Id] > 0) list.Add(condition.Id);
                }

                return list;
            }
        }

        /// <summary>A copy with <paramref name="id"/> at <paramref name="rank"/>, clamped to 0..max rank.</summary>
        public Pact With(PactConditionId id, int rank)
        {
            var condition = PactCatalog.Get(id);
            var ranks = (int[])_ranks.Clone();
            ranks[(int)id] = Math.Max(0, Math.Min(condition.MaxRank, rank));
            return new Pact(ranks);
        }

        /// <summary>A copy that keeps only the conditions <paramref name="allowed"/> says yes to.</summary>
        public Pact Where(Func<PactConditionId, bool> allowed)
        {
            if (allowed == null) throw new ArgumentNullException(nameof(allowed));
            var ranks = (int[])_ranks.Clone();
            for (int i = 0; i < ranks.Length; i++)
            {
                if (!allowed((PactConditionId)i)) ranks[i] = 0;
            }

            return new Pact(ranks);
        }

        /// <summary>"Id:rank" for each sworn condition, the save's and the URL's form.</summary>
        public List<string> Entries()
        {
            var list = new List<string>();
            foreach (var id in Sworn) list.Add(id + ":" + Rank(id).ToString(CultureInfo.InvariantCulture));
            return list;
        }

        /// <summary>The pact as "Id:rank,Id:rank" (empty for none).</summary>
        public string ToCode() => string.Join(",", Entries());

        /// <summary>
        /// Reads "Id:rank" entries, forgivingly: unknown names and bad ranks
        /// are skipped, ranks are clamped, a name without a rank means rank 1.
        /// </summary>
        public static Pact FromEntries(IEnumerable<string> entries)
        {
            var pact = new Pact();
            if (entries == null) return pact;
            foreach (var raw in entries)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var parts = raw.Trim().Split(':');
                if (!Enum.TryParse(parts[0].Trim(), true, out PactConditionId id) || !Enum.IsDefined(typeof(PactConditionId), id)) continue;
                int rank = 1;
                if (parts.Length > 1 && !int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out rank)) continue;
                pact = pact.With(id, rank);
            }

            return pact;
        }

        public static Pact Parse(string code) => string.IsNullOrWhiteSpace(code) ? new Pact() : FromEntries(code.Split(','));

        public override string ToString()
        {
            var text = new StringBuilder("Blight ").Append(Blight);
            foreach (var id in Sworn) text.Append(' ').Append(id).Append(':').Append(Rank(id));
            return text.ToString();
        }
    }
}
