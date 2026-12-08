using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// The family's records across every run. Unlocks (modes, curses, Map
    /// Room levels) read them, so they only ever grow.
    /// </summary>
    public sealed class LifetimeStats
    {
        private readonly HashSet<BossId> _bossesBeaten = new HashSet<BossId>();
        private readonly HashSet<HeroClassId> _classesRun = new HashSet<HeroClassId>();

        public int Runs { get; internal set; }

        public int Escapes { get; internal set; }

        public int Falls { get; internal set; }

        public int Kills { get; internal set; }

        public int Perfects { get; internal set; }

        public int Parries { get; internal set; }

        public int Dodges { get; internal set; }

        public int Counters { get; internal set; }

        public int LongestPerfectStreak { get; internal set; }

        /// <summary>Most gold banked by one run: the old edition's best score.</summary>
        public int BestScore { get; internal set; }

        public int DeepestFloor { get; internal set; }

        /// <summary>Gold that reached the wallet from runs (feats not included).</summary>
        public int GoldBanked { get; internal set; }

        public int BossKills { get; internal set; }

        public int GauntletBestKills { get; internal set; }

        public int BossRushBestScore { get; internal set; }

        /// <summary>Bosses beaten at least once, in any mode but practice.</summary>
        public IReadOnlyCollection<BossId> BossesBeaten => _bossesBeaten;

        /// <summary>Classes the family has descended with.</summary>
        public IReadOnlyCollection<HeroClassId> ClassesRun => _classesRun;

        public bool HasBeaten(BossId boss) => _bossesBeaten.Contains(boss);

        internal void MarkBeaten(BossId boss) => _bossesBeaten.Add(boss);

        internal void MarkClassRun(HeroClassId heroClass) => _classesRun.Add(heroClass);

        internal void Add(RunStats stats)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            Kills += stats.Kills;
            Perfects += stats.Perfects;
            Parries += stats.Parries;
            Dodges += stats.Dodges;
            Counters += stats.Counters;
            BossKills += stats.BossesDefeated.Count;
            LongestPerfectStreak = Math.Max(LongestPerfectStreak, stats.LongestPerfectStreak);
            foreach (var boss in stats.BossesDefeated) _bossesBeaten.Add(boss);
        }
    }
}
