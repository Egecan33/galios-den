using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// The family's legacy: boons every future heir is born with, bought with
    /// legacy points the family's deeds earn. Saved by name, so new boons go at
    /// the end. unity/DESIGN.md, "The family's legacy".
    /// </summary>
    public enum LegacyBoonId
    {
        Vigor,
        Edge,
        ClearMind,
        Brew,
        SecondWind,
    }

    public enum LegacyCheck
    {
        Ok,
        Maxed,
        NeedsPoints,
    }

    public sealed class LegacyBoonInfo
    {
        internal LegacyBoonInfo(LegacyBoonId id, string name, string summary, params int[] costs)
        {
            Id = id;
            Name = name;
            Summary = summary;
            _costs = costs;
        }

        private readonly int[] _costs;

        public LegacyBoonId Id { get; }

        public string Name { get; }

        /// <summary>What one step does, in English (the Lexicon translates it).</summary>
        public string Summary { get; }

        /// <summary>Points each step costs, first step first.</summary>
        public IReadOnlyList<int> Costs => _costs;

        public int MaxSteps => _costs.Length;
    }

    /// <summary>The boons, their steps and the deeds that earn points.</summary>
    public static class LegacyCatalog
    {
        /// <summary>Vigor: max HP per step, added after gene percentages.</summary>
        public const int VigorHpPerStep = 20;

        /// <summary>Edge: attack on both ends of the roll per step.</summary>
        public const int EdgeAttackPerStep = 3;

        /// <summary>Clear Mind: added to the Focus a Perfect parry or dodge gives, as a share of it, per step.</summary>
        public const double ClearMindPerfectFocusPerStep = 0.5;

        /// <summary>Brew: health potions heal this much more per step.</summary>
        public const double BrewHealPerStep = 0.1;

        /// <summary>Second Wind: once per descent a blow that would kill leaves the heir at this share of max HP.</summary>
        public const double SecondWindHpShare = 0.5;

        // ---------- Deeds ----------

        /// <summary>Points for every floor of the family's deepest descent, up to <see cref="DeepestFloorCounted"/>.</summary>
        public const int PointsPerDeepestFloor = 2;

        /// <summary>The deepest floor that still earns points.</summary>
        public const int DeepestFloorCounted = 36;

        /// <summary>Points for the first fall of each boss.</summary>
        public const int PointsPerBoss = 8;

        /// <summary>Points for every feat earned.</summary>
        public const int PointsPerFeat = 2;

        /// <summary>Descents (any mode that is not practice) per point: every descent adds to the legacy.</summary>
        public const int DescentsPerPoint = 1;

        private static readonly LegacyBoonInfo[] Boons =
        {
            new LegacyBoonInfo(LegacyBoonId.Vigor, "Vigor", "+20 max HP per step", 6, 9, 12, 15, 18),
            new LegacyBoonInfo(LegacyBoonId.Edge, "Edge", "+3 attack per step", 6, 9, 12, 15, 18),
            new LegacyBoonInfo(LegacyBoonId.ClearMind, "Clear Mind", "Perfect answers give 50% more Focus per step", 10, 20),
            new LegacyBoonInfo(LegacyBoonId.Brew, "Brew", "Health potions heal 10% more per step", 6, 9, 12, 15),
            new LegacyBoonInfo(LegacyBoonId.SecondWind, "Second Wind", "Once per descent, a killing blow leaves you at 50% HP", 30),
        };

        public static IReadOnlyList<LegacyBoonInfo> All => Boons;

        public static LegacyBoonInfo Get(LegacyBoonId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Boons.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Boons[index];
        }

        /// <summary>Points every step of every boon costs together.</summary>
        public static int TotalCost() => Boons.Sum(b => b.Costs.Sum());

        /// <summary>
        /// Points the family's deeds have earned: its deepest floor, the bosses
        /// it has felled, its feats and its descents. Worked out from the
        /// lifetime record, so an older save starts with what it already did.
        /// </summary>
        public static int Earned(int deepestFloor, int bossesBeaten, int feats, int descents) =>
            PointsPerDeepestFloor * Math.Max(0, Math.Min(DeepestFloorCounted, deepestFloor))
            + PointsPerBoss * Math.Max(0, bossesBeaten)
            + PointsPerFeat * Math.Max(0, feats)
            + Math.Max(0, descents) / DescentsPerPoint;

        public static int Earned(LifetimeStats stats, FeatBook feats) =>
            Earned(stats.DeepestFloor, stats.BossesBeaten.Count, feats.Earned.Count, stats.Runs);
    }

    /// <summary>The boons the family has bought: steps per boon. Points come from <see cref="LegacyCatalog.Earned(LifetimeStats, FeatBook)"/>.</summary>
    public sealed class LegacyBook
    {
        private readonly int[] _steps = new int[LegacyCatalog.All.Count];

        public int Steps(LegacyBoonId id) => _steps[(int)id];

        public bool IsMaxed(LegacyBoonId id) => Steps(id) >= LegacyCatalog.Get(id).MaxSteps;

        /// <summary>Points the next step costs; null when the boon is maxed.</summary>
        public int? NextCost(LegacyBoonId id) => IsMaxed(id) ? (int?)null : LegacyCatalog.Get(id).Costs[Steps(id)];

        /// <summary>Points spent on every step bought.</summary>
        public int Spent
        {
            get
            {
                int total = 0;
                foreach (var info in LegacyCatalog.All)
                {
                    for (int i = 0; i < Steps(info.Id); i++) total += info.Costs[i];
                }

                return total;
            }
        }

        /// <summary>Steps bought of every boon together.</summary>
        public int TotalSteps => _steps.Sum();

        public bool IsComplete => LegacyCatalog.All.All(b => IsMaxed(b.Id));

        public LegacyCheck Check(LegacyBoonId id, int points)
        {
            if (IsMaxed(id)) return LegacyCheck.Maxed;
            return points >= NextCost(id).Value ? LegacyCheck.Ok : LegacyCheck.NeedsPoints;
        }

        internal void Buy(LegacyBoonId id) => _steps[(int)id]++;

        internal void Restore(LegacyBoonId id, int steps) =>
            _steps[(int)id] = Math.Max(0, Math.Min(LegacyCatalog.Get(id).MaxSteps, steps));

        /// <summary>The boons on a built heir. Flat HP and attack go on after gene percentages.</summary>
        internal void Apply(HeroProfile profile)
        {
            if (profile == null) return;
            profile.MaxHp += LegacyCatalog.VigorHpPerStep * Steps(LegacyBoonId.Vigor);
            profile.AttackBonus += LegacyCatalog.EdgeAttackPerStep * Steps(LegacyBoonId.Edge);
            profile.PerfectFocusScale *= 1 + LegacyCatalog.ClearMindPerfectFocusPerStep * Steps(LegacyBoonId.ClearMind);
            profile.PotionHealScale *= 1 + LegacyCatalog.BrewHealPerStep * Steps(LegacyBoonId.Brew);
            if (Steps(LegacyBoonId.SecondWind) > 0) profile.SecondWindShare = LegacyCatalog.SecondWindHpShare;
        }

        internal LegacyRecord Save()
        {
            var record = new LegacyRecord();
            foreach (var info in LegacyCatalog.All)
            {
                if (Steps(info.Id) > 0) record.steps.Add(info.Id + ":" + Steps(info.Id));
            }

            return record;
        }

        internal void Load(LegacyRecord record)
        {
            Array.Clear(_steps, 0, _steps.Length);
            if (record?.steps == null) return;
            foreach (var entry in record.steps)
            {
                if (string.IsNullOrEmpty(entry)) continue;
                int colon = entry.IndexOf(':');
                if (colon <= 0) continue;
                if (!Enum.TryParse(entry.Substring(0, colon), out LegacyBoonId id) || !Enum.IsDefined(typeof(LegacyBoonId), id)) continue;
                if (int.TryParse(entry.Substring(colon + 1), out int steps)) Restore(id, steps);
            }
        }
    }

    /// <summary>The legacy's save: "Boon:steps" for every boon with a step. Missing in older saves: they load with none bought.</summary>
    [Serializable]
    public sealed class LegacyRecord
    {
        public List<string> steps = new List<string>();
    }
}
