using System;
using GaliosDen.Core.Model;

namespace GaliosDen.Core.Rules
{
    /// <summary>
    /// The Bloodline den's tuning on top of <see cref="Balance"/>. Balance
    /// keeps the first edition's table (shared with the Java edition and the
    /// first-edition run); the den's turn loop deals far more damage per
    /// exchange (slash chains, staggers) and answers far more attacks (combos),
    /// so its enemies, potions and rewards are scaled here. docs/BALANCE.md
    /// records how each number was found.
    /// </summary>
    public static class DenBalance
    {
        // ---------- Enemies: a scale on Balance's HP and attack lines, growing per floor ----------

        /// <summary>Common enemies' HP (the Servant and the Gold Rat too), on floor 1.</summary>
        public static double CommonHpScale = 3.7;

        /// <summary>Common HP grows by this share of the floor-1 scale per floor below the first.</summary>
        public static double CommonHpPerFloor = 0.016;

        public static double CommonAttackScale = 1.21;

        public static double CommonAttackPerFloor = 0;

        public static double BossHpScale = 2.18;

        public static double BossHpPerFloor = 0.045;

        public static double BossAttackScale = 2.3;

        public static double BossAttackPerFloor = 0.033;

        /// <summary>Gatekeeper Galio hits harder than the line: he is the first wall.</summary>
        public static double GalioAttack = 1.55;

        /// <summary>The Hexmother's spells hit softer: her patterns are the hard part.</summary>
        public static double HexAttack = 0.78;

        public static double ShadeAttack = 1.32;

        /// <summary>On top of the First Keeper's own 1.6 HP and 1.2 attack.</summary>
        public static double KeeperHp = 0.92;

        public static double KeeperAttack = 0.73;

        /// <summary>
        /// How much of Balance's attack range an enemy rolls in: the middle
        /// half (0.5) instead of the whole range, so one roll never decides a fight.
        /// </summary>
        public static double AttackSpread = 0.5;

        /// <summary>The Monk's crushing strike is capped at <c>MonkBase + MonkPerFloor * floor</c>.</summary>
        public static double MonkBase = 20;

        public static double MonkPerFloor = 10;

        // ---------- Potions and gold ----------

        /// <summary>Scales Balance's health and rage potion drop chances.</summary>
        public static double PotionDropScale = 0.3;

        /// <summary>Scales Balance's potion heal (<c>40 + 19 * (depth / 3)</c>).</summary>
        public static double PotionHealScale = 0.6;

        public static double KillGoldScale = 0.12;

        public static double RoomGoldScale = 0.12;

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
            if (!IsBoss(kind)) return CommonHpScale * (1 + CommonHpPerFloor * steps);
            double own = kind == EnemyKind.FirstKeeper ? KeeperHp : 1;
            return own * BossHpScale * (1 + BossHpPerFloor * steps);
        }

        /// <summary>Den attack scale for an enemy of <paramref name="kind"/> on <paramref name="floor"/>.</summary>
        public static double AttackScale(EnemyKind kind, int floor)
        {
            int steps = Math.Max(0, floor - 1);
            if (!IsBoss(kind)) return CommonAttackScale * (1 + CommonAttackPerFloor * steps);
            return BossOwnAttack(kind) * BossAttackScale * (1 + BossAttackPerFloor * steps);
        }

        private static double BossOwnAttack(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Galio: return GalioAttack;
                case EnemyKind.Hexmother: return HexAttack;
                case EnemyKind.ShadeKnight: return ShadeAttack;
                case EnemyKind.FirstKeeper: return KeeperAttack;
                default: return 1;
            }
        }
    }
}
