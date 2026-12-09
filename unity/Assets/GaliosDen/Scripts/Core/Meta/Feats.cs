using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// The 24 feats. DESIGN's list names 25 goals; "all four bosses in one run"
    /// is left out because reaching floor 13 from floor 1 and clearing the Boss
    /// Rush already ask for it. "First kill" became "discover six combos" and
    /// "reach floor 20" became "beat the First Keeper", so every feat is a
    /// real goal. Saved by name: an old save's two retired feats are dropped.
    /// The 25th is the secret boss's; the 26th and 27th, after it, are the
    /// shiny finds (checked when a descent ends, so a shiny from the shrine or a
    /// pack is counted at the end of the next descent).
    /// </summary>
    public enum FeatId
    {
        DiscoverSixCombos,
        BeatGalio,
        BeatHexmother,
        BeatColossus,
        BeatShadeKnight,
        TenPerfectsInARow,
        TwentyFivePerfectsInARow,
        EscapeWith1000,
        EscapeWith5000,
        ReachFloor7,
        ReachFloor13,
        BeatFirstKeeper,
        Generation10,
        Generation25,
        TwoInheritedGenes,
        EveryClassRun,
        PerfectEveryPattern,
        PerfectEveryMinigame,
        Bargain,
        BeatMonk,
        DailyDenFinished,
        Gauntlet50Kills,
        BossRushCleared,
        ThreeCurses,

        /// <summary>Ultimate Galio beaten. Its text keeps his name out of the feat list.</summary>
        BeatUltimateGalio,

        /// <summary>The family holds its first shiny item.</summary>
        FirstShiny,

        /// <summary>The family holds a Shiny Legendary.</summary>
        ShinyLegendary,
    }

    public sealed class FeatInfo
    {
        internal FeatInfo(FeatId id, string name, string description, int rewardGold, int target = 1)
        {
            if (rewardGold <= 0) throw new ArgumentOutOfRangeException(nameof(rewardGold));
            Id = id;
            Name = name;
            Description = description;
            RewardGold = rewardGold;
            Target = target;
        }

        public FeatId Id { get; }

        public string Name { get; }

        public string Description { get; }

        /// <summary>Paid once, the first time the feat is met.</summary>
        public int RewardGold { get; }

        /// <summary>The number the feat asks for: a streak, a gold haul, a floor, a generation, kills.</summary>
        public int Target { get; }
    }

    public static class FeatCatalog
    {
        private static readonly FeatInfo[] Feats =
        {
            new FeatInfo(FeatId.DiscoverSixCombos, "Matchmaker", "Discover 6 gene combos", 600, 6),
            new FeatInfo(FeatId.BeatGalio, "Gate Opened", "Defeat Gatekeeper Gabalio", 200),
            new FeatInfo(FeatId.BeatHexmother, "Hex Broken", "Defeat the Hexmother", 300),
            new FeatInfo(FeatId.BeatColossus, "Bones to Dust", "Defeat the Bone Colossus", 400),
            new FeatInfo(FeatId.BeatShadeKnight, "Shade Banished", "Defeat the Shade Knight", 500),
            new FeatInfo(FeatId.TenPerfectsInARow, "Steady Hand", "10 Perfects in a row", 150, 10),
            new FeatInfo(FeatId.TwentyFivePerfectsInARow, "In the Zone", "25 Perfects in a row", 400, 25),
            new FeatInfo(FeatId.EscapeWith1000, "Nest Egg", "Escape with 1,000 gold", 200, 1000),
            new FeatInfo(FeatId.EscapeWith5000, "Dragon's Hoard", "Escape with 5,000 gold", 800, 5000),
            new FeatInfo(FeatId.ReachFloor7, "Into the Forge", "Reach floor 7", 200, 7),
            new FeatInfo(FeatId.ReachFloor13, "Into the Deep", "Reach floor 13", 500, 13),
            new FeatInfo(FeatId.BeatFirstKeeper, "Saga's End", "Defeat the First Keeper", 1500),
            new FeatInfo(FeatId.Generation10, "Ten Generations", "Descend with a generation 10 heir", 300, 10),
            new FeatInfo(FeatId.Generation25, "A Dynasty", "Descend with a generation 25 heir", 800, 25),
            new FeatInfo(FeatId.TwoInheritedGenes, "Runs in the Family", "Descend with an heir who inherited both genes", 300, 2),
            new FeatInfo(FeatId.EveryClassRun, "Full Muster", "Descend with every class", 400),
            new FeatInfo(FeatId.PerfectEveryPattern, "Pattern Master", "A Perfect on every attack pattern", 600),
            new FeatInfo(FeatId.PerfectEveryMinigame, "Room Master", "Clear every event room Perfect", 500),
            new FeatInfo(FeatId.Bargain, "Silver Words", "Strike a Bargain with a boss", 150),
            new FeatInfo(FeatId.BeatMonk, "One Punch Less", "Defeat the One-Hit Monk", 250),
            new FeatInfo(FeatId.DailyDenFinished, "Daily Bread", "Escape from a Daily Den", 150),
            new FeatInfo(FeatId.Gauntlet50Kills, "Gauntlet Runner", "50 kills in one Gauntlet", 400, 50),
            new FeatInfo(FeatId.BossRushCleared, "Boss Rusher", "Clear the Boss Rush", 800),
            new FeatInfo(FeatId.ThreeCurses, "Thrice Cursed", "Finish a run under three curses", 500, 3),
            new FeatInfo(FeatId.BeatUltimateGalio, "The Last Gate", "Defeat what wakes after the First Keeper", 3000),
            new FeatInfo(FeatId.FirstShiny, "A Glint Below", "Bring home a shiny item", 150),
            new FeatInfo(FeatId.ShinyLegendary, "Once in a Lifetime", "Bring home a Shiny Legendary", 1000),
        };

        public static IReadOnlyList<FeatInfo> All => Feats;

        public static FeatInfo Get(FeatId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Feats.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Feats[index];
        }
    }

    /// <summary>
    /// What the family has done across runs, as feats need it. Built by
    /// <see cref="Progression"/> after the run's stats are folded in.
    /// </summary>
    public sealed class FamilyState
    {
        public FamilyState(
            int generation,
            int heirInheritedGenes,
            IEnumerable<HeroClassId> classesRun,
            IEnumerable<PatternId> patternsPerfected,
            IEnumerable<MinigameId> minigamesPerfected,
            int activeCurses,
            int combosDiscovered = 0,
            int shinyFound = 0,
            int legendaryShinyFound = 0)
        {
            CombosDiscovered = combosDiscovered;
            ShinyFound = shinyFound;
            LegendaryShinyFound = legendaryShinyFound;
            Generation = generation;
            HeirInheritedGenes = heirInheritedGenes;
            ClassesRun = new HashSet<HeroClassId>(classesRun ?? Array.Empty<HeroClassId>());
            PatternsPerfected = new HashSet<PatternId>(patternsPerfected ?? Array.Empty<PatternId>());
            MinigamesPerfected = new HashSet<MinigameId>(minigamesPerfected ?? Array.Empty<MinigameId>());
            ActiveCurses = activeCurses;
        }

        /// <summary>Generation of the heir who ran.</summary>
        public int Generation { get; }

        /// <summary>Genes the heir who ran shares with the parent.</summary>
        public int HeirInheritedGenes { get; }

        /// <summary>Classes the family has descended with, this run included.</summary>
        public IReadOnlyCollection<HeroClassId> ClassesRun { get; }

        /// <summary>Patterns ever answered Perfect, this run included.</summary>
        public IReadOnlyCollection<PatternId> PatternsPerfected { get; }

        public IReadOnlyCollection<MinigameId> MinigamesPerfected { get; }

        /// <summary>Curses in force for the run; 0 when the mode turns curses off.</summary>
        public int ActiveCurses { get; }

        /// <summary>Gene combos the family has found, in the codex.</summary>
        public int CombosDiscovered { get; }

        /// <summary>Different shiny items (base and rarity) the family has held, in the codex.</summary>
        public int ShinyFound { get; }

        /// <summary>Different Shiny Legendaries the family has held.</summary>
        public int LegendaryShinyFound { get; }
    }

    /// <summary>The feats the family has earned. Each pays once.</summary>
    public sealed class FeatBook
    {
        private readonly List<FeatId> _earned = new List<FeatId>();

        /// <summary>In the order they were earned.</summary>
        public IReadOnlyList<FeatId> Earned => _earned;

        public bool Has(FeatId id) => _earned.Contains(id);

        /// <summary>Returns false when the feat was already earned.</summary>
        public bool Earn(FeatId id)
        {
            FeatCatalog.Get(id);
            if (Has(id)) return false;
            _earned.Add(id);
            return true;
        }
    }

    /// <summary>Decides which feats a finished run meets. Pure: it reads, the caller awards.</summary>
    public static class FeatTracker
    {
        private static readonly int PatternCount = Enum.GetValues(typeof(PatternId)).Length;
        private static readonly int MinigameCount = Enum.GetValues(typeof(MinigameId)).Length;
        private static readonly int ClassCount = Enum.GetValues(typeof(HeroClassId)).Length;

        /// <summary>The feats met by this run and not yet in <paramref name="earned"/>, in catalog order.</summary>
        public static IReadOnlyList<FeatId> Evaluate(RunReport report, FamilyState family, IReadOnlyCollection<FeatId> earned)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (family == null) throw new ArgumentNullException(nameof(family));
            var met = new List<FeatId>();
            foreach (var feat in FeatCatalog.All)
            {
                if (earned != null && Contains(earned, feat.Id)) continue;
                if (IsMet(feat, report, family)) met.Add(feat.Id);
            }

            return met;
        }

        public static bool IsMet(FeatInfo feat, RunReport report, FamilyState family)
        {
            var stats = report.Stats;
            var rules = ModeCatalog.RulesFor(report.Mode);
            bool escaped = report.Outcome == RunOutcome.Escaped;
            switch (feat.Id)
            {
                case FeatId.DiscoverSixCombos: return family.CombosDiscovered >= feat.Target;
                case FeatId.BeatGalio: return stats.BossesDefeated.Contains(BossId.Galio);
                case FeatId.BeatHexmother: return stats.BossesDefeated.Contains(BossId.Hexmother);
                case FeatId.BeatColossus: return stats.BossesDefeated.Contains(BossId.Colossus);
                case FeatId.BeatShadeKnight: return stats.BossesDefeated.Contains(BossId.ShadeKnight);
                case FeatId.BeatFirstKeeper: return stats.BossesDefeated.Contains(BossId.FirstKeeper);
                case FeatId.BeatUltimateGalio: return stats.BossesDefeated.Contains(BossId.UltimateGalio);
                case FeatId.TenPerfectsInARow:
                case FeatId.TwentyFivePerfectsInARow: return stats.LongestPerfectStreak >= feat.Target;
                case FeatId.EscapeWith1000:
                case FeatId.EscapeWith5000: return escaped && report.GoldCarried >= feat.Target;
                case FeatId.ReachFloor7:
                case FeatId.ReachFloor13: return rules.TracksDepth && report.Floor >= feat.Target;
                case FeatId.Generation10:
                case FeatId.Generation25: return family.Generation >= feat.Target;
                case FeatId.TwoInheritedGenes: return family.HeirInheritedGenes >= feat.Target;
                case FeatId.EveryClassRun: return family.ClassesRun.Count >= ClassCount;
                case FeatId.PerfectEveryPattern: return family.PatternsPerfected.Count >= PatternCount;
                case FeatId.PerfectEveryMinigame: return family.MinigamesPerfected.Count >= MinigameCount;
                case FeatId.Bargain: return stats.Bargains >= feat.Target;
                case FeatId.BeatMonk: return stats.EnemiesDefeated.Contains(EnemyCatalog.Monk.Id);
                case FeatId.DailyDenFinished: return report.Mode == GameModeId.DailyDen && escaped;
                case FeatId.Gauntlet50Kills: return report.Mode == GameModeId.Gauntlet && stats.Kills >= feat.Target;
                case FeatId.BossRushCleared:
                    return rules.BossRushSequence.Count > 0 && stats.DistinctBossesDefeated >= rules.BossRushSequence.Count;
                case FeatId.ThreeCurses: return family.ActiveCurses >= feat.Target;
                case FeatId.FirstShiny: return family.ShinyFound >= 1;
                case FeatId.ShinyLegendary: return family.LegendaryShinyFound >= 1;
                default: throw new ArgumentOutOfRangeException(nameof(feat), feat.Id, "A feat without a rule.");
            }
        }

        private static bool Contains(IReadOnlyCollection<FeatId> feats, FeatId id)
        {
            foreach (var feat in feats)
            {
                if (feat == id) return true;
            }

            return false;
        }
    }
}
