using System;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// The three upgrades of the first Unity edition. They live on as the
    /// Forge, Infirmary and Apothecary; screens not yet rebuilt still ask for them.
    /// </summary>
    public enum UpgradeType
    {
        Sword,
        Heart,
        Flask,
    }

    /// <summary>
    /// Save v1, from before the Bloodline update. Read once by
    /// <see cref="SaveMigration.FromV1"/>; <see cref="Progression.Snapshot"/>
    /// still writes one for the old save service until it moves to <see cref="SaveData"/>.
    /// </summary>
    [Serializable]
    public sealed class ProgressionSnapshot
    {
        public int version = 1;
        public int wallet;
        public int bestScore;
        public int deepestFloor;
        public int runs;
        public int swordLevel;
        public int heartLevel;
        public int flaskLevel;
        public bool tutorialDone;
        public bool reducedMotion;
        public bool muted;
    }
}
