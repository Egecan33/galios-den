using System;
using GaliosDen.Core.Model;

namespace GaliosDen.Core.Rules
{
    /// <summary>
    /// Every number in the game, in one place. Mirrors docs/GAME_RULES.md;
    /// the Java edition has the same table in its own Balance class.
    /// </summary>
    public static class Balance
    {
        // Run structure
        public const int FloorSize = 5;
        public const int BossFloorInterval = 3;

        // Hero
        public const int BaseMaxHp = 100;
        public const int StartingHealthPotions = 3;
        public const int BaseAttackMin = 8;
        public const int BaseAttackMax = 42;
        public const int RageChargesPerPotion = 3;
        public const int RageMultiplier = 2;
        public const int CritMultiplier = 2;

        // Encounters
        public const int MonkEncounterPercent = 8;
        public const int ServantEncounterPercent = 10;
        public const int GalioServantBonusHp = 75;
        public const int CommonAttackMin = 6;
        public const int GalioAttackMin = 10;

        // Loot
        public const int RagePotionDropPercent = 12;
        public const int MinHealthPotionDropPercent = 10;

        // Timing (Unity edition)
        public const double PerfectWindow = 0.075;
        public const double GoodEarlyWindow = 0.20;
        public const double GoodLateWindow = 0.12;
        public const double MinWindupSeconds = 0.55;
        public const double RecoverSeconds = 0.55;
        public const double ApproachSeconds = 0.9;

        // Boss roster (Unity edition): Galio, Hexmother, Bone Colossus, Shade Knight, then around again.
        public const double FeintBreakFraction = 0.55;
        public const double HiddenRingFraction = 0.5;

        // Character traits (Unity edition)
        public const double QuickFollowUpScale = 0.65;
        public const double MinSwingSeconds = 0.45;
        private static readonly EnemyKind[] BossCycle = { EnemyKind.Galio, EnemyKind.Hexmother, EnemyKind.Colossus, EnemyKind.ShadeKnight };

        // Meta progression (Unity edition)
        public const int SwordAttackPerLevel = 3;
        public const int HeartHpPerLevel = 15;
        private static readonly int[] UpgradeCosts = { 60, 150, 300, 600, 1000 };

        public static bool IsBossFloor(int floor) => floor > 0 && floor % BossFloorInterval == 0;

        public static bool IsBossSlot(int floor, int slot) => IsBossFloor(floor) && slot == FloorSize;

        /// <summary>Which boss guards a boss floor: 3 Galio, 6 Hexmother, 9 Colossus, 12 Shade Knight, 15 Galio...</summary>
        public static EnemyKind BossFor(int floor)
        {
            if (!IsBossFloor(floor)) throw new ArgumentOutOfRangeException(nameof(floor), floor, "Not a boss floor.");
            return BossCycle[(floor / BossFloorInterval - 1) % BossCycle.Length];
        }

        /// <summary>Boss HP: Galio's line scaled by the boss's traits; every servant met feeds it 75 HP.</summary>
        public static int BossHp(int depth, int servantsMet, double hpScale) =>
            (int)Math.Round(GalioHp(depth, 0) * hpScale) + GalioServantBonusHp * servantsMet;

        /// <summary>What a thorny enemy pricks back on a Good hit.</summary>
        public static int ThornsDamage(int depth) => 3 + depth / 3;

        public static int HeroAttackMin(int swordLevel) => BaseAttackMin + SwordAttackPerLevel * swordLevel;

        public static int HeroAttackMax(int depth, int swordLevel) =>
            BaseAttackMax + depth / 3 + SwordAttackPerLevel * swordLevel;

        public static int HealAmount(int depth) => 40 + 19 * (depth / 3);

        public static int HealthPotionDropPercent(int depth) =>
            Math.Max(MinHealthPotionDropPercent, 47 - 2 * (depth / 3));

        public static int CommonHpMin(int depth) => 20 + depth;

        public static int CommonHpMax(int depth) => 82 + 2 * depth;

        public static int CommonAttackMax(int depth) => 26 + depth;

        public static int MonkAttack(int floor) => 5 * (floor + 1) * (floor + 1);

        public static int GalioHp(int depth, int servantsMet) =>
            185 + 5 * depth + GalioServantBonusHp * servantsMet;

        public static int GalioAttackMax(int depth) => 23 + 2 * depth;

        public static int GoldReward(EnemyKind kind, int floor)
        {
            switch (kind)
            {
                case EnemyKind.Common: return 10 * floor;
                case EnemyKind.GoldRat: return 30 * floor;
                case EnemyKind.Servant: return 10 * floor;
                case EnemyKind.FallenKin: return 10 * floor;
                case EnemyKind.Monk: return 50 * floor;
                case EnemyKind.Galio:
                case EnemyKind.Hexmother:
                case EnemyKind.Colossus:
                case EnemyKind.ShadeKnight:
                case EnemyKind.FirstKeeper:
                    return 150 * floor;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        public static double WindupSeconds(int depth) =>
            Math.Max(MinWindupSeconds, 1.2 - 0.035 * (depth - 1));

        public static int UpgradeMaxLevel(Meta.UpgradeType type)
        {
            switch (type)
            {
                case Meta.UpgradeType.Sword: return 5;
                case Meta.UpgradeType.Heart: return 5;
                case Meta.UpgradeType.Flask: return 3;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        /// <summary>Cost of buying the level after <paramref name="currentLevel"/>.</summary>
        public static int UpgradeCost(int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= UpgradeCosts.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(currentLevel));
            }

            return UpgradeCosts[currentLevel];
        }
    }
}
