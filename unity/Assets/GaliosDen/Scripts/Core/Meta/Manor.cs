using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>The eight buildings; see unity/DESIGN.md.</summary>
    public enum BuildingId
    {
        Barracks,
        Forge,
        Infirmary,
        Apothecary,
        TrainingYard,
        Nursery,
        FamilyVault,
        MapRoom,
    }

    /// <summary>Why a purchase can or cannot happen, for the button and its lock hint.</summary>
    public enum BuildCheck
    {
        Ok,
        Maxed,
        NeedsGold,

        /// <summary>The Map Room level needs the previous biome's boss beaten once.</summary>
        NeedsBoss,

        /// <summary>The Barracks is bought one class at a time: use the class overloads.</summary>
        ChooseClass,

        /// <summary>The class is already in the Barracks.</summary>
        AlreadyUnlocked,
    }

    public sealed class BuildingInfo
    {
        private readonly int[] _costs;

        internal BuildingInfo(BuildingId id, string name, string summary, params int[] costs)
        {
            Id = id;
            Name = name;
            Summary = summary;
            _costs = costs;
        }

        public BuildingId Id { get; }

        public string Name { get; }

        /// <summary>What the levels do, for the building card.</summary>
        public string Summary { get; }

        /// <summary>Price of each level in order; the Barracks lists its class prices cheapest first.</summary>
        public IReadOnlyList<int> Costs => _costs;

        public int MaxLevel => _costs.Length;
    }

    /// <summary>
    /// The manor table: costs and what each level does. 25,350 gold in all
    /// (<see cref="TotalCost"/>; unity/DESIGN.md, "Meta-progression: the Manor").
    /// </summary>
    public static class ManorCatalog
    {
        public const int ForgeAttackPerLevel = 3;
        public const int InfirmaryHpPerLevel = 15;
        public const int ApothecaryPotionsPerLevel = 1;
        public const double TrainingWindowPerLevel = 0.06;

        /// <summary>Children offered at Nursery 0 to 3.</summary>
        public static readonly IReadOnlyList<int> NurseryChildren = new[] { 3, 4, 4, 5 };

        /// <summary>Rerolls per generation at Nursery 0 to 3.</summary>
        public static readonly IReadOnlyList<int> NurseryRerolls = new[] { 0, 0, 1, 1 };

        /// <summary>
        /// Share of carried gold a fall still sends home, at Family Vault levels 0 to 3:
        /// a fifth with no Vault (the heir's purse), then 10 points a level.
        /// </summary>
        public static readonly IReadOnlyList<int> VaultKeepPercent = new[] { 20, 30, 40, 50 };

        /// <summary>Floors a Bloodline run may start on, at Map Room 0 to 3.</summary>
        public static readonly IReadOnlyList<int> MapRoomStartFloors = new[] { 1, 4, 7, 10 };

        /// <summary>The boss to beat once before buying Map Room level 1, 2 and 3.</summary>
        public static readonly IReadOnlyList<BossId> MapRoomRequiredBoss = new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus };

        private static readonly BuildingInfo[] Buildings =
        {
            new BuildingInfo(BuildingId.Barracks, "Barracks", "Unlock the Duelist, Alchemist, Brute and Bard, in any order", BarracksCosts()),
            new BuildingInfo(BuildingId.Forge, "Forge", "+3 attack per level", 50, 200, 400, 800, 1600, 1800, 2200, 2600),
            new BuildingInfo(BuildingId.Infirmary, "Infirmary", "+15 max HP per level", 50, 200, 400, 800, 1600, 1800, 2200, 2600),
            new BuildingInfo(BuildingId.Apothecary, "Apothecary", "+1 starting health potion per level", 100, 450, 1000, 2200),
            new BuildingInfo(BuildingId.TrainingYard, "Training Yard", "Timing windows +6% per level", 150, 700, 2000),
            new BuildingInfo(BuildingId.Nursery, "Nursery", "1: a fourth child. 2: one reroll of the children per generation. 3: a fifth child", 400, 900, 2600),
            new BuildingInfo(BuildingId.FamilyVault, "Family Vault", "A fall keeps 30% / 40% / 50% of carried gold (20% with no Vault)", 150, 800, 2400),
            new BuildingInfo(BuildingId.MapRoom, "Map Room", "Start Bloodline runs on floor 4, 7 or 10, once the boss before each has fallen", 500, 1600, 3000),
        };

        public static IReadOnlyList<BuildingInfo> All => Buildings;

        public static BuildingInfo Get(BuildingId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Buildings.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Buildings[index];
        }

        /// <summary>Every level of every building, the Barracks' classes included.</summary>
        public static int TotalCost()
        {
            int total = 0;
            foreach (var building in Buildings)
            {
                foreach (int cost in building.Costs) total += cost;
            }

            return total;
        }

        private static int[] BarracksCosts()
        {
            var costs = new List<int>();
            foreach (var info in HeroClassCatalog.All)
            {
                if (!info.StartsUnlocked) costs.Add(info.UnlockCost);
            }

            costs.Sort();
            return costs.ToArray();
        }
    }

    /// <summary>
    /// The family's buildings. Knows levels and what they do; the wallet and
    /// boss records live in <see cref="Progression"/>, which passes them in.
    /// </summary>
    public sealed class Manor : INursery
    {
        private readonly int[] _levels = new int[Enum.GetValues(typeof(BuildingId)).Length];
        private readonly HashSet<HeroClassId> _classes = new HashSet<HeroClassId>();

        public Manor()
        {
            foreach (var info in HeroClassCatalog.All)
            {
                if (info.StartsUnlocked) _classes.Add(info.Id);
            }
        }

        /// <summary>The Barracks' level is the number of classes bought.</summary>
        public int Level(BuildingId id) => id == BuildingId.Barracks ? _classes.Count - StartingClasses() : _levels[(int)id];

        public int MaxLevel(BuildingId id) => ManorCatalog.Get(id).MaxLevel;

        public bool IsMaxed(BuildingId id) => Level(id) >= MaxLevel(id);

        /// <summary>Price of the next level; null when maxed, and for the Barracks (see <see cref="NextCost(HeroClassId)"/>).</summary>
        public int? NextCost(BuildingId id)
        {
            if (id == BuildingId.Barracks || IsMaxed(id)) return null;
            return ManorCatalog.Get(id).Costs[Level(id)];
        }

        /// <summary>The boss the next level needs beaten once, or null when it needs none.</summary>
        public BossId? RequiredBoss(BuildingId id)
        {
            if (id != BuildingId.MapRoom || IsMaxed(id)) return null;
            return ManorCatalog.MapRoomRequiredBoss[Level(id)];
        }

        public BuildCheck Check(BuildingId id, int wallet, IEnumerable<BossId> bossesBeaten)
        {
            if (id == BuildingId.Barracks) return BuildCheck.ChooseClass;
            if (IsMaxed(id)) return BuildCheck.Maxed;
            var boss = RequiredBoss(id);
            if (boss.HasValue && !Contains(bossesBeaten, boss.Value)) return BuildCheck.NeedsBoss;
            return wallet >= NextCost(id).Value ? BuildCheck.Ok : BuildCheck.NeedsGold;
        }

        /// <summary>Raises a building one level. Gold and requirements are the caller's to check.</summary>
        public void Build(BuildingId id)
        {
            if (id == BuildingId.Barracks) throw new ArgumentException("Unlock a class instead.", nameof(id));
            if (IsMaxed(id)) throw new InvalidOperationException($"{id} is already at its last level.");
            _levels[(int)id]++;
        }

        public bool IsUnlocked(HeroClassId heroClass) => _classes.Contains(heroClass);

        public int? NextCost(HeroClassId heroClass) => IsUnlocked(heroClass) ? (int?)null : HeroClassCatalog.Get(heroClass).UnlockCost;

        public BuildCheck Check(HeroClassId heroClass, int wallet)
        {
            if (IsUnlocked(heroClass)) return BuildCheck.AlreadyUnlocked;
            return wallet >= NextCost(heroClass).Value ? BuildCheck.Ok : BuildCheck.NeedsGold;
        }

        public void Unlock(HeroClassId heroClass)
        {
            if (!_classes.Add(heroClass)) throw new InvalidOperationException($"{heroClass} is already in the Barracks.");
        }

        // What the levels do

        public IReadOnlyList<HeroClassId> UnlockedClasses
        {
            get
            {
                var classes = new List<HeroClassId>();
                foreach (var info in HeroClassCatalog.All)
                {
                    if (_classes.Contains(info.Id)) classes.Add(info.Id);
                }

                return classes;
            }
        }

        public int AttackBonus => ManorCatalog.ForgeAttackPerLevel * Level(BuildingId.Forge);

        public int BonusMaxHp => ManorCatalog.InfirmaryHpPerLevel * Level(BuildingId.Infirmary);

        public int BonusHealthPotions => ManorCatalog.ApothecaryPotionsPerLevel * Level(BuildingId.Apothecary);

        /// <summary>Multiplies every timing window: 1 + 0.06 per Training Yard level.</summary>
        public double WindowScale => 1 + ManorCatalog.TrainingWindowPerLevel * Level(BuildingId.TrainingYard);

        public int ChildrenPerGeneration => ManorCatalog.NurseryChildren[Level(BuildingId.Nursery)];

        public int RerollsPerGeneration => ManorCatalog.NurseryRerolls[Level(BuildingId.Nursery)];

        public int VaultKeepPercent => ManorCatalog.VaultKeepPercent[Level(BuildingId.FamilyVault)];

        /// <summary>Gold the vault keeps when <paramref name="carried"/> gold is lost in a fall, rounded down.</summary>
        public int VaultShare(int carried) => Math.Max(0, carried) * VaultKeepPercent / 100;

        /// <summary>Floors a Bloodline run may start on, 1 first.</summary>
        public IReadOnlyList<int> StartFloors
        {
            get
            {
                var floors = new List<int>();
                for (int level = 0; level <= Level(BuildingId.MapRoom); level++) floors.Add(ManorCatalog.MapRoomStartFloors[level]);
                return floors;
            }
        }

        /// <summary>Sets a level read from a save, clamped to the building's range.</summary>
        internal void Restore(BuildingId id, int level)
        {
            if (id == BuildingId.Barracks) return;
            _levels[(int)id] = Math.Max(0, Math.Min(MaxLevel(id), level));
        }

        internal void RestoreClass(HeroClassId heroClass) => _classes.Add(heroClass);

        private static int StartingClasses()
        {
            int count = 0;
            foreach (var info in HeroClassCatalog.All)
            {
                if (info.StartsUnlocked) count++;
            }

            return count;
        }

        private static bool Contains(IEnumerable<BossId> bosses, BossId boss)
        {
            if (bosses == null) return false;
            foreach (var beaten in bosses)
            {
                if (beaten == boss) return true;
            }

            return false;
        }
    }
}
