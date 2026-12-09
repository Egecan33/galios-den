using System;
using System.Collections.Generic;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Modes
{
    /// <summary>The six ways to play; see unity/DESIGN.md.</summary>
    public enum GameModeId
    {
        Bloodline,
        DailyDen,
        BossRush,
        Gauntlet,
        Classic,
        TrainingYard,
    }

    /// <summary>Who descends in a mode.</summary>
    public enum HeirSource
    {
        /// <summary>The family's current heir (Classic plays it as a plain Knight).</summary>
        CurrentHeir,

        /// <summary>The day's guest from <see cref="DailyDen.HeirFor"/>, the same for everyone.</summary>
        DailyHeir,
    }

    /// <summary>What opens a mode.</summary>
    public enum ModeUnlock
    {
        Start,
        FirstEscape,
        FirstBossBeaten,
        ReachFloor,
    }

    /// <summary>
    /// The switches a mode sets. The run, the profile builder and
    /// <see cref="Progression.Record"/> read these instead of asking which
    /// mode they are in, so a new mode is a new row, not new branches.
    /// </summary>
    public sealed class ModeRules
    {
        internal ModeRules()
        {
        }

        /// <summary>Floors belong to biomes: biome pools, tiers and move lists. Otherwise the whole roster everywhere.</summary>
        public bool UsesBiomes { get; internal set; }

        /// <summary>Slot 3 of non-boss floors may be an event room.</summary>
        public bool HasEvents { get; internal set; }

        public bool EscapeAllowed { get; internal set; }

        /// <summary>One floor that never ends; harder every <see cref="GauntletStepKills"/> kills.</summary>
        public bool Endless { get; internal set; }

        /// <summary>Bosses fought back to back, in order; empty unless this is the Boss Rush.</summary>
        public IReadOnlyList<BossId> BossRushSequence { get; internal set; } = Array.Empty<BossId>();

        /// <summary>Strike and Heavy only, Galio every third floor: the original rules.</summary>
        public bool ClassicPatterns { get; internal set; }

        /// <summary>Class passives and abilities apply. Off in Classic, where the hero is a plain Knight.</summary>
        public bool ClassesApply { get; internal set; }

        public bool GenesApply { get; internal set; }

        public bool ManorApplies { get; internal set; }

        public bool HeirloomsApply { get; internal set; }

        /// <summary>The family's equipped gear counts. Off in Classic (the original rules) and the Daily Den (everyone's den is the same).</summary>
        public bool GearApplies { get; internal set; }

        /// <summary>Enemies may drop gear; it is banked on an escape and lost on a fall. Bloodline only.</summary>
        public bool GearDrops { get; internal set; }

        public bool CursesApply { get; internal set; }

        /// <summary>House Rank perks apply: open modes only, never the Daily Den, which stays the same for everyone.</summary>
        public bool RankPerksApply { get; internal set; }

        /// <summary>A sworn Pact of Damnation applies: Bloodline, the Boss Rush and the Gauntlet. Never the Daily Den, Classic or the Training Yard.</summary>
        public bool PactApplies { get; internal set; }

        public HeirSource HeirSource { get; internal set; }

        /// <summary>The run writes the heir's fate and story, and children are offered after it.</summary>
        public bool EndsHeir { get; internal set; }

        /// <summary>Banked gold (and the vault's share of a fall) reaches the family wallet.</summary>
        public bool PaysWallet { get; internal set; }

        /// <summary>The run may start at a Map Room floor.</summary>
        public bool UsesMapRoom { get; internal set; }

        /// <summary>The floor reached counts for the deepest-floor record and floor feats.</summary>
        public bool TracksDepth { get; internal set; }

        /// <summary>Training Yard: no damage, no gold, nothing but the codex is recorded.</summary>
        public bool IsPractice { get; internal set; }

        /// <summary>Boss Rush: health potions handed out between bosses.</summary>
        public int PotionsBetweenBosses { get; internal set; }

        /// <summary>Gauntlet: kills between difficulty steps.</summary>
        public int GauntletStepKills { get; internal set; }

        /// <summary>Gauntlet: kills between free health potions.</summary>
        public int GauntletPotionKills { get; internal set; }
    }

    /// <summary>A mode as the Descend tab shows it.</summary>
    public sealed class ModeInfo
    {
        internal ModeInfo(GameModeId id, string name, string description, ModeUnlock unlock, int unlockValue, string unlockText, ModeRules rules)
        {
            Id = id;
            Name = name;
            Description = description;
            Unlock = unlock;
            UnlockValue = unlockValue;
            UnlockText = unlockText;
            Rules = rules;
        }

        public GameModeId Id { get; }

        public string Name { get; }

        public string Description { get; }

        public ModeUnlock Unlock { get; }

        /// <summary>The floor for <see cref="ModeUnlock.ReachFloor"/>; unused otherwise.</summary>
        public int UnlockValue { get; }

        /// <summary>The lock hint on the mode card.</summary>
        public string UnlockText { get; }

        public ModeRules Rules { get; }
    }

    public static class ModeCatalog
    {
        public const int GauntletUnlockFloor = 4;

        /// <summary>Boss Rush score: points per boss, plus a bonus for each second under par when all four fall.</summary>
        public const int BossRushPointsPerBoss = 1000;

        public const int BossRushParSeconds = 600;
        public const int BossRushPointsPerSecondUnderPar = 5;

        private static readonly BossId[] RushOrder = { BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight };

        private static readonly ModeInfo[] Modes =
        {
            new ModeInfo(GameModeId.Bloodline, "Bloodline",
                "The full game: heirs, biomes, events, manor, heirlooms and curses.",
                ModeUnlock.Start, 0, "",
                new ModeRules
                {
                    UsesBiomes = true, HasEvents = true, EscapeAllowed = true,
                    ClassesApply = true, GenesApply = true, ManorApplies = true, HeirloomsApply = true, CursesApply = true,
                    GearApplies = true, GearDrops = true, RankPerksApply = true, PactApplies = true,
                    HeirSource = HeirSource.CurrentHeir, EndsHeir = true, PaysWallet = true, UsesMapRoom = true, TracksDepth = true,
                }),
            new ModeInfo(GameModeId.DailyDen, "Daily Den",
                "Today's den and today's heir, the same for everyone. No manor bonuses. Best score per day is kept.",
                ModeUnlock.FirstEscape, 0, "Escape the den once",
                new ModeRules
                {
                    UsesBiomes = true, HasEvents = true, EscapeAllowed = true,
                    ClassesApply = true, GenesApply = true,
                    HeirSource = HeirSource.DailyHeir, TracksDepth = true,
                }),
            new ModeInfo(GameModeId.BossRush, "Boss Rush",
                "The four bosses back to back with your heir, one potion between bosses. No escape.",
                ModeUnlock.FirstBossBeaten, 0, "Beat a boss",
                new ModeRules
                {
                    UsesBiomes = true, BossRushSequence = RushOrder, PotionsBetweenBosses = 1,
                    ClassesApply = true, GenesApply = true, ManorApplies = true, HeirloomsApply = true, GearApplies = true, RankPerksApply = true, PactApplies = true,
                    HeirSource = HeirSource.CurrentHeir, PaysWallet = true,
                }),
            new ModeInfo(GameModeId.Gauntlet, "Gauntlet",
                "One endless floor, enemies from every biome, harder every 5 kills, a potion every 10. Score: kills.",
                ModeUnlock.ReachFloor, GauntletUnlockFloor, "Reach floor 4",
                new ModeRules
                {
                    Endless = true, GauntletStepKills = 5, GauntletPotionKills = 10,
                    ClassesApply = true, GenesApply = true, ManorApplies = true, HeirloomsApply = true, GearApplies = true, RankPerksApply = true, PactApplies = true,
                    HeirSource = HeirSource.CurrentHeir,
                }),
            new ModeInfo(GameModeId.Classic, "Classic",
                "The original rules: Strike and Heavy only, Gatekeeper Gabalio every third floor, no classes or events.",
                ModeUnlock.Start, 0, "",
                new ModeRules
                {
                    EscapeAllowed = true, ClassicPatterns = true,
                    ManorApplies = true, HeirloomsApply = true,
                    HeirSource = HeirSource.CurrentHeir, PaysWallet = true, TracksDepth = true,
                }),
            new ModeInfo(GameModeId.TrainingYard, "Training Yard",
                "Practise any pattern or minigame you have met on a dummy. No damage, feedback after each try.",
                ModeUnlock.Start, 0, "",
                new ModeRules
                {
                    ClassesApply = true, GenesApply = true, ManorApplies = true, HeirloomsApply = true, GearApplies = true,
                    HeirSource = HeirSource.CurrentHeir, IsPractice = true,
                }),
        };

        public static IReadOnlyList<ModeInfo> All => Modes;

        public static ModeInfo Get(GameModeId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Modes.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Modes[index];
        }

        public static ModeRules RulesFor(GameModeId id) => Get(id).Rules;

        /// <summary>Whether the family's records meet the mode's unlock condition.</summary>
        public static bool IsUnlocked(GameModeId id, Progression progression)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            return IsUnlocked(Get(id), progression.Stats);
        }

        public static bool IsUnlocked(ModeInfo mode, LifetimeStats stats)
        {
            switch (mode.Unlock)
            {
                case ModeUnlock.Start: return true;
                case ModeUnlock.FirstEscape: return stats.Escapes > 0;
                case ModeUnlock.FirstBossBeaten: return stats.BossesBeaten.Count > 0;
                case ModeUnlock.ReachFloor: return stats.DeepestFloor >= mode.UnlockValue;
                default: throw new ArgumentOutOfRangeException(nameof(mode), mode.Unlock, null);
            }
        }

        /// <summary>
        /// The run's score in its mode: gold banked for the den modes, kills
        /// for the Gauntlet, bosses and time for the Boss Rush.
        /// </summary>
        public static int Score(RunReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            int banked = report.Outcome == RunOutcome.Escaped ? report.GoldCarried : 0;
            switch (report.Mode)
            {
                case GameModeId.Gauntlet:
                    return report.Stats.Kills;
                case GameModeId.BossRush:
                {
                    int bosses = report.Stats.DistinctBossesDefeated;
                    int score = bosses * BossRushPointsPerBoss + report.GoldCarried;
                    if (bosses >= RushOrder.Length)
                    {
                        score += Math.Max(0, BossRushParSeconds - (int)Math.Ceiling(report.Stats.Seconds)) * BossRushPointsPerSecondUnderPar;
                    }

                    return score;
                }

                case GameModeId.TrainingYard:
                    return 0;
                default:
                    return banked;
            }
        }
    }
}
