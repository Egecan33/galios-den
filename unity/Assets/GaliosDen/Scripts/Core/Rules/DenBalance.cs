using System;
using GaliosDen.Core.Model;

namespace GaliosDen.Core.Rules
{
    /// <summary>
    /// The Bloodline den's tuning on top of <see cref="Balance"/>. Balance
    /// keeps the first edition's table (shared with the Java edition and the
    /// first-edition run); the den's turn loop deals far more damage per
    /// exchange (slash chains, staggers) and answers far more attacks (combos),
    /// so its enemies are scaled here. docs/BALANCE.md records how each number
    /// was found.
    /// </summary>
    public static class DenBalance
    {
        // TUNING: mutable while the balance pass runs.
        public static double CommonHpScale = 1;
        public static double CommonHpPerFloor = 0;
        public static double CommonAttackScale = 1;
        public static double CommonAttackPerFloor = 0;
        public static double BossHpScale = 1;
        public static double BossHpPerFloor = 0;
        public static double BossAttackScale = 1;
        public static double BossAttackPerFloor = 0;
        public static double PotionDropScale = 1;
        public static double PotionHealScale = 1;
        public static double KillGoldScale = 1;
        public static double RoomGoldScale = 1;
        public static double AttackSpread = 1;
        public static double MonkBase = 1000;
        public static double MonkPerFloor = 0;

        /// <summary>The Monk's crushing strike in the den: the first edition's <c>5 (floor + 1)^2</c>, capped.</summary>
        public static int MonkAttack(int floor) =>
            Math.Min(Balance.MonkAttack(floor), (int)Math.Round(MonkBase + MonkPerFloor * floor));

        public static bool IsBoss(EnemyKind kind) =>
            kind == EnemyKind.Galio || kind == EnemyKind.Hexmother || kind == EnemyKind.Colossus
            || kind == EnemyKind.ShadeKnight || kind == EnemyKind.FirstKeeper;

        /// <summary>Den HP scale for an enemy of <paramref name="kind"/> on <paramref name="floor"/>.</summary>
        public static double HpScale(EnemyKind kind, int floor)
        {
            int steps = Math.Max(0, floor - 1);
            double own = kind == EnemyKind.FirstKeeper ? KeeperHp : 1;
            return IsBoss(kind) ? own * BossHpScale * (1 + BossHpPerFloor * steps) : CommonHpScale * (1 + CommonHpPerFloor * steps);
        }

        /// <summary>Den attack scale for an enemy of <paramref name="kind"/> on <paramref name="floor"/>.</summary>
        public static double AttackScale(EnemyKind kind, int floor)
        {
            int steps = Math.Max(0, floor - 1);
            double own = kind == EnemyKind.Galio ? GalioAttack : kind == EnemyKind.FirstKeeper ? KeeperAttack
                : kind == EnemyKind.Hexmother ? HexAttack : kind == EnemyKind.ShadeKnight ? ShadeAttack : 1;
            return IsBoss(kind) ? own * BossAttackScale * (1 + BossAttackPerFloor * steps) : CommonAttackScale * (1 + CommonAttackPerFloor * steps);
        }

        public static double GalioAttack = 1;
        public static double KeeperHp = 1;
        public static double KeeperAttack = 1;
        public static double HexAttack = 1;
        public static double ShadeAttack = 1;
    }
}
