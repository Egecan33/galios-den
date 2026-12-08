using System;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Meta
{
    /// <summary>Moves saves between versions.</summary>
    public static class SaveMigration
    {
        public static BuildingId BuildingFor(UpgradeType upgrade)
        {
            switch (upgrade)
            {
                case UpgradeType.Sword: return BuildingId.Forge;
                case UpgradeType.Heart: return BuildingId.Infirmary;
                case UpgradeType.Flask: return BuildingId.Apothecary;
                default: throw new ArgumentOutOfRangeException(nameof(upgrade), upgrade, null);
            }
        }

        /// <summary>
        /// A v2 save from a v1 snapshot. Sword, Heart and Flask levels become
        /// Forge, Infirmary and Apothecary; wallet, best score, runs, deepest
        /// floor and settings are kept. A best score above zero proves an
        /// escape, so it counts as one (it opens the Daily Den). The family
        /// is founded from a seed taken from the old save, so the same old
        /// save always migrates to the same founder.
        /// </summary>
        public static SaveData FromV1(ProgressionSnapshot v1)
        {
            if (v1 == null) throw new ArgumentNullException(nameof(v1));
            if (v1.version != 1) throw new ArgumentException($"Expected a v1 save, got version {v1.version}.", nameof(v1));

            var state = ProgressionState.NewGame(new SeededRandom(SeedOf(v1)));
            state.Wallet = Math.Max(0, v1.wallet);
            state.Manor.Restore(BuildingId.Forge, v1.swordLevel);
            state.Manor.Restore(BuildingId.Infirmary, v1.heartLevel);
            state.Manor.Restore(BuildingId.Apothecary, v1.flaskLevel);
            state.Stats.Runs = Math.Max(0, v1.runs);
            state.Stats.BestScore = Math.Max(0, v1.bestScore);
            state.Stats.DeepestFloor = Math.Max(0, v1.deepestFloor);
            state.Stats.Escapes = v1.bestScore > 0 ? 1 : 0;
            state.TutorialDone = v1.tutorialDone;
            state.ReducedMotion = v1.reducedMotion;
            state.Muted = v1.muted;
            return SaveMapper.Save(state);
        }

        /// <summary>The v1 view of a family, for the old save service: upgrades from the manor, records from the stats.</summary>
        internal static ProgressionSnapshot ToV1(ProgressionState state) =>
            new ProgressionSnapshot
            {
                wallet = state.Wallet,
                bestScore = state.Stats.BestScore,
                deepestFloor = state.Stats.DeepestFloor,
                runs = state.Stats.Runs,
                swordLevel = state.Manor.Level(BuildingId.Forge),
                heartLevel = state.Manor.Level(BuildingId.Infirmary),
                flaskLevel = state.Manor.Level(BuildingId.Apothecary),
                tutorialDone = state.TutorialDone,
                reducedMotion = state.ReducedMotion,
                muted = state.Muted,
            };

        private static ulong SeedOf(ProgressionSnapshot v1)
        {
            unchecked
            {
                ulong seed = 1469598103934665603UL;
                foreach (int value in new[] { v1.wallet, v1.bestScore, v1.deepestFloor, v1.runs, v1.swordLevel, v1.heartLevel, v1.flaskLevel })
                {
                    seed = (seed ^ (uint)value) * 1099511628211UL;
                }

                return seed;
            }
        }
    }
}
