using System;
using System.Collections.Generic;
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
        // ---------- Enemies: scales on Balance's HP and attack lines ----------

        /// <summary>Common enemies' HP (the Servant and the Gold Rat too), on floor 1.</summary>
        public const double CommonHpScale = 2.67;

        /// <summary>Common HP grows by this share of the floor-1 scale per floor below the first, on top of Balance's own depth line.</summary>
        public const double CommonHpPerFloor = 0.016;

        /// <summary>Common enemies' attack. Balance's depth line is enough growth.</summary>
        public const double CommonAttackScale = 1.27;

        /// <summary>Bosses' HP. Bosses grow only with Balance's depth line.</summary>
        public const double BossHpScale = 2.75;

        /// <summary>Bosses' attack: a boss fight is few, heavy blows.</summary>
        public const double BossAttackScale = 2.21;

        /// <summary>Gatekeeper Galio hits harder than the line: he is the first wall. Galio is fought before the family has gear.</summary>
        public const double GalioAttack = 1.55;

        // The bosses after Galio are tuned for a hero who wears gear. The mid-game
        // family (half manor, an Epic weapon and two Rares at +2) and the late
        // family (full manor, a Legendary and two Epics at +3) are the ones the
        // bands are measured on, so these bosses carry the gear's power: without
        // gear the same families win far less (docs/BALANCE.md, "Gear").

        /// <summary>The Hexmother has more HP than the line so a geared hero's fight still lasts.</summary>
        public const double HexHp = 1.65;

        /// <summary>The Hexmother's spells hit softer than the line: her patterns are the hard part. Raised for gear.</summary>
        public const double HexAttack = 1.13;

        /// <summary>The Bone Colossus is armored and shows a weak spot: less HP keeps its fight as long as the others'.</summary>
        public const double ColossusHp = 0.72;

        public const double ColossusAttack = 1.25;

        public const double ShadeHp = 1.3;

        public const double ShadeAttack = 1.84;

        /// <summary>On top of the First Keeper's own 1.6 HP and 1.2 attack.</summary>
        public const double KeeperHp = 1.08;

        public const double KeeperAttack = 0.77;

        /// <summary>
        /// How much of Balance's attack range an enemy rolls in: the middle
        /// half (0.5) instead of the whole range, so one roll never decides a fight.
        /// </summary>
        public const double AttackSpread = 0.5;

        /// <summary>The Monk's crushing strike is capped at <c>MonkBase + MonkPerFloor * floor</c>.</summary>
        public const double MonkBase = 20;

        public const double MonkPerFloor = 10;

        // ---------- Potions and gold ----------

        /// <summary>Scales Balance's health and rage potion drop chances.</summary>
        public const double PotionDropScale = 0.3;

        /// <summary>Scales Balance's potion heal (<c>40 + 19 * (depth / 3)</c>).</summary>
        public const double PotionHealScale = 0.6;

        /// <summary>Scales Balance's kill gold (the Gold Rat's too). 0.14, up from 0.1, so a family that also spends at the shrine still finishes the manor in 60 to 80 runs.</summary>
        public const double KillGoldScale = 0.14;

        /// <summary>
        /// Written gold every common kill adds to the first edition's <c>10 * floor</c>
        /// before <see cref="KillGoldScale"/>: 20, so a floor-1 kill pays 4 coins instead
        /// of 1 and the shallow floors a new heir dies on still fill a purse.
        /// Elites multiply it like the rest; bosses, rats and kin do not get it.
        /// </summary>
        public const int CommonKillGoldFlat = 20;

        /// <summary>Written kill gold before the scales: <see cref="Balance.GoldReward"/>, plus the flat part for commons and elites.</summary>
        public static int KillGold(EnemyKind kind, int written) => kind == EnemyKind.Common ? written + CommonKillGoldFlat : written;

        /// <summary>Scales the event rooms' gold (<c>40 * floor</c> and the like).</summary>
        public const double RoomGoldScale = 0.14;

        /// <summary>The Monk's crushing strike in the den: the first edition's <c>5 (floor + 1)^2</c>, capped.</summary>
        public static int MonkAttack(int floor) =>
            Math.Min(Balance.MonkAttack(floor), (int)Math.Round(MonkBase + MonkPerFloor * floor));

        public static bool IsBoss(EnemyKind kind) =>
            kind == EnemyKind.Galio || kind == EnemyKind.Hexmother || kind == EnemyKind.Colossus
            || kind == EnemyKind.ShadeKnight || kind == EnemyKind.FirstKeeper;

        // ---------- One enemy at a time ----------

        /// <summary>
        /// HP and attack of single common enemies, so every enemy of a biome
        /// takes about as many exchanges to kill, and deals about as much
        /// damage, as the biome's average (DESIGN: within 30%). Found by the
        /// balance report's enemy table; an enemy not listed is 1 and 1.
        /// </summary>
        private static readonly Dictionary<string, double[]> Enemies = new Dictionary<string, double[]>
        {
            { "baby-zombie", new[] { 2.00, 1.00 } },
            { "bone-hound", new[] { 1.12, 0.89 } },
            { "chain-jailer", new[] { 1.00, 0.50 } },
            { "coffin-mimic", new[] { 0.71, 1.00 } },
            { "con-man", new[] { 1.58, 1.12 } },
            { "craving-giant-rat", new[] { 1.00, 1.11 } },
            { "crossbow-guard", new[] { 0.87, 0.86 } },
            { "crystal-golem", new[] { 0.74, 1.54 } },
            { "dancing-demons", new[] { 1.27, 1.54 } },
            { "earth-wizard", new[] { 0.54, 0.90 } },
            { "ember-bats", new[] { 0.91, 1.76 } },
            { "faceless-assassin", new[] { 1.26, 0.75 } },
            { "fire-wizard", new[] { 1.19, 0.80 } },
            { "forge-golem", new[] { 1.00, 1.38 } },
            { "ghoul", new[] { 1.00, 0.91 } },
            { "giant-penguin", new[] { 0.87, 1.86 } },
            { "gold-rat", new[] { 1.28, 1.00 } },
            { "gravedigger", new[] { 0.65, 1.21 } },
            { "grump", new[] { 1.16, 1.64 } },
            { "hungry-cyclops", new[] { 0.79, 0.50 } },
            { "ink-imp", new[] { 1.51, 1.85 } },
            { "librarian-lich", new[] { 1.00, 0.95 } },
            { "living-tome", new[] { 0.90, 0.50 } },
            { "masked-courtier", new[] { 1.29, 1.15 } },
            { "mutant", new[] { 1.12, 0.59 } },
            { "ninja-flamingo", new[] { 0.70, 1.00 } },
            { "oversized-spider", new[] { 0.73, 0.76 } },
            { "phantom", new[] { 1.22, 1.20 } },
            { "raging-warrior", new[] { 0.91, 2.00 } },
            { "royal-executioner", new[] { 0.89, 0.74 } },
            { "shock-wizard", new[] { 1.12, 0.77 } },
            { "silver-rat", new[] { 0.91, 1.00 } },
            { "skeletons", new[] { 1.20, 0.79 } },
            { "slag-slime", new[] { 1.42, 0.64 } },
            { "slasher", new[] { 1.00, 1.33 } },
            { "vampire", new[] { 1.00, 1.11 } },
            { "wanderer", new[] { 1.22, 1.11 } },
            { "warden", new[] { 1.52, 1.39 } },
            { "windcaster-wizard", new[] { 0.86, 1.60 } },
            { "wisp", new[] { 1.85, 1.00 } },
            { "yourself-but-better", new[] { 0.91, 1.13 } },
            { "zombie", new[] { 0.76, 0.89 } },
        };

        /// <summary>The den's own HP scale of the enemy <paramref name="id"/>, 1 when it has none.</summary>
        public static double EnemyHp(string id) => id != null && Enemies.TryGetValue(id, out var tune) ? tune[0] : 1;

        /// <summary>The den's own attack scale of the enemy <paramref name="id"/>, 1 when it has none.</summary>
        public static double EnemyAttack(string id) => id != null && Enemies.TryGetValue(id, out var tune) ? tune[1] : 1;

        /// <summary>Den HP scale for the enemy <paramref name="id"/> of <paramref name="kind"/> on <paramref name="floor"/>.</summary>
        public static double HpScale(string id, EnemyKind kind, int floor)
        {
            int steps = Math.Max(0, floor - 1);
            if (!IsBoss(kind)) return EnemyHp(id) * CommonHpScale * (1 + CommonHpPerFloor * steps);
            return BossOwnHp(kind) * BossHpScale;
        }

        /// <summary>Den attack scale for the enemy <paramref name="id"/> of <paramref name="kind"/>; Balance's attack line already grows with depth.</summary>
        public static double AttackScale(string id, EnemyKind kind) =>
            IsBoss(kind) ? BossOwnAttack(kind) * BossAttackScale : EnemyAttack(id) * CommonAttackScale;

        private static double BossOwnHp(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Hexmother: return HexHp;
                case EnemyKind.Colossus: return ColossusHp;
                case EnemyKind.ShadeKnight: return ShadeHp;
                case EnemyKind.FirstKeeper: return KeeperHp;
                default: return 1;
            }
        }

        private static double BossOwnAttack(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Galio: return GalioAttack;
                case EnemyKind.Hexmother: return HexAttack;
                case EnemyKind.ShadeKnight: return ShadeAttack;
                case EnemyKind.FirstKeeper: return KeeperAttack;
                case EnemyKind.Colossus: return ColossusAttack;
                default: return 1;
            }
        }
    }
}
