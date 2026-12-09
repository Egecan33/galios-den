using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Model;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.World
{
    /// <summary>
    /// The five bosses of the floor rotation, then the secret sixth. The four
    /// biome bosses keep the names of their <see cref="EnemyKind"/> so saved
    /// names stay valid; the First Keeper has no <see cref="EnemyKind"/>
    /// until the fight code adds one. Saved by name: new bosses go at the end.
    /// </summary>
    public enum BossId
    {
        Galio,
        Hexmother,
        Colossus,
        ShadeKnight,
        FirstKeeper,

        /// <summary>The secret final boss: Galio again, woken by the First Keeper's fall (<see cref="BossCatalog.WakesUltimate"/>).</summary>
        UltimateGalio,
    }

    /// <summary>A boss: who it is, where it rules and its moves by phase.</summary>
    public sealed class BossInfo
    {
        private readonly PatternId[][] _phases;

        internal BossInfo(
            BossId id,
            string enemyId,
            string name,
            BiomeId home,
            bool phasesReplace,
            double hpScale,
            double attackScale,
            int goodDamagePercent,
            params PatternId[][] phases)
        {
            if (phases == null || phases.Length == 0) throw new ArgumentException("A boss has at least one phase.", nameof(phases));
            Id = id;
            EnemyId = enemyId;
            Name = name;
            Home = home;
            PhasesReplace = phasesReplace;
            HpScale = hpScale;
            AttackScale = attackScale;
            GoodDamagePercent = goodDamagePercent;
            _phases = phases;
        }

        public BossId Id { get; }

        /// <summary>The id the enemy catalog knows the boss by.</summary>
        public string EnemyId { get; }

        public string Name { get; }

        /// <summary>The biome the boss rules; the First Keeper rules the Deep.</summary>
        public BiomeId Home { get; }

        /// <summary>
        /// False for the biome bosses, whose phases each add a move. True for
        /// the First Keeper, whose phase N is the whole move set of the N-th boss.
        /// </summary>
        public bool PhasesReplace { get; }

        /// <summary>Extra HP and attack over the boss line (the First Keeper: 1.6 and 1.2). The four biome bosses keep theirs in the enemy catalog.</summary>
        public double HpScale { get; }

        public double AttackScale { get; }

        /// <summary>Share of a Good hit's damage that lands: 100 unarmored, 50 for the armored First Keeper.</summary>
        public int GoodDamagePercent { get; }

        /// <summary>Phases with moves of their own: three for a biome boss, four for the First Keeper and Ultimate Galio.</summary>
        public int DefinedPhases => _phases.Length;

        /// <summary>The moves listed for a phase; a phase past the last lists nothing.</summary>
        public IReadOnlyList<PatternId> Listed(int phase) =>
            phase >= 1 && phase <= _phases.Length ? _phases[phase - 1] : (IReadOnlyList<PatternId>)Array.Empty<PatternId>();

        /// <summary>Every move the boss ever uses, in order, without repeats.</summary>
        public IReadOnlyList<PatternId> AllMoves
        {
            get
            {
                var moves = new List<PatternId>();
                foreach (var phase in _phases)
                {
                    foreach (var move in phase)
                    {
                        if (!moves.Contains(move)) moves.Add(move);
                    }
                }

                return moves;
            }
        }
    }

    /// <summary>
    /// Which boss guards which floor and how its phases unfold, from
    /// unity/DESIGN.md:
    /// <list type="bullet">
    /// <item>Floors 3, 6, 9 and 12: Galio, the Hexmother, the Bone Colossus and
    /// the Shade Knight, three phases each (at 66% and 33% HP).</item>
    /// <item>Floor 15: the First Keeper, the final boss, four phases (75%, 50%,
    /// 25%): Galio's moves, then the Hexmother's, the Colossus's and the Shade
    /// Knight's.</item>
    /// <item>From floor 18 the five repeat in that order, every one with four
    /// phases; a biome boss's fourth phase uses all its moves.</item>
    /// <item>The secret: on Galio's floors from 18 on, a hero who beat the
    /// First Keeper in the same run meets Ultimate Galio instead, once
    /// (<see cref="WakesUltimate"/>). He is the sixth boss of the table and
    /// never part of the rotation.</item>
    /// </list>
    /// </summary>
    public static class BossCatalog
    {
        /// <summary>The First Keeper's floor; beating it ends the family's saga.</summary>
        public const int FinalBossFloor = 15;

        /// <summary>From this floor on every boss has a fourth phase.</summary>
        public const int FourthPhaseFromFloor = 18;

        /// <summary>Phases of a biome boss before the repeat.</summary>
        public const int BiomeBossPhases = 3;

        /// <summary>Phases of the First Keeper, and of every boss from <see cref="FourthPhaseFromFloor"/>.</summary>
        public const int FullPhases = 4;

        public const double KeeperHpScale = 1.6;

        public const double KeeperAttackScale = 1.2;

        /// <summary>The First Keeper is armored: a Good hit deals half.</summary>
        public const int KeeperGoodDamagePercent = 50;

        /// <summary>Bosses that take turns on the boss floors: the four biome bosses and the First Keeper. Ultimate Galio is not one of them.</summary>
        public const int RotationLength = 5;

        /// <summary>
        /// Ultimate Galio's HP and attack over Galio's own (Galio is 1 and 1).
        /// They are small on purpose: a human with a full manor beats Galio on
        /// floor 18 only about one time in four, and with these, the armor and
        /// the shorter windup beats Ultimate Galio about one time in five.
        /// </summary>
        public const double UltimateHpScale = 1.1;

        public const double UltimateAttackScale = 1.1;

        /// <summary>Ultimate Galio is armored like the First Keeper.</summary>
        public const int UltimateGoodDamagePercent = 50;

        private static readonly PatternId[] GalioMoves1 = { PatternId.Strike, PatternId.Heavy };
        private static readonly PatternId[] HexMoves1 = { PatternId.Feint, PatternId.Sigil };
        private static readonly PatternId[] ColossusMoves1 = { PatternId.Heavy, PatternId.WeakSpot };
        private static readonly PatternId[] ShadeMoves1 = { PatternId.Shadow, PatternId.Twin };

        private static readonly BossInfo[] Bosses =
        {
            new BossInfo(BossId.Galio, "galio", "Gatekeeper Gabalio", BiomeId.Crypt, false, 1, 1, 100,
                GalioMoves1, new[] { PatternId.Charge }, new[] { PatternId.Sweep }),
            new BossInfo(BossId.Hexmother, "hexmother", "The Hexmother", BiomeId.HexLibrary, false, 1, 1, 100,
                HexMoves1, new[] { PatternId.Chant }, new[] { PatternId.Shadow }),
            new BossInfo(BossId.Colossus, "colossus", "Bone Colossus", BiomeId.OssuaryForge, false, 1, 1, 100,
                ColossusMoves1, new[] { PatternId.Volley }, new[] { PatternId.Grapple }),
            new BossInfo(BossId.ShadeKnight, "shade-knight", "The Shade Knight", BiomeId.ShadowCourt, false, 1, 1, 100,
                ShadeMoves1, new[] { PatternId.Sweep }, new[] { PatternId.Chant }),
            new BossInfo(BossId.FirstKeeper, "first-keeper", "The First Keeper", BiomeId.Deep, true,
                KeeperHpScale, KeeperAttackScale, KeeperGoodDamagePercent,
                new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge, PatternId.Sweep },
                new[] { PatternId.Feint, PatternId.Sigil, PatternId.Chant, PatternId.Shadow },
                new[] { PatternId.Heavy, PatternId.WeakSpot, PatternId.Volley, PatternId.Grapple },
                new[] { PatternId.Shadow, PatternId.Twin, PatternId.Sweep, PatternId.Chant }),
            new BossInfo(BossId.UltimateGalio, "ultimate-galio", "Ultimate Gabalio", BiomeId.Deep, false,
                UltimateHpScale, UltimateAttackScale, UltimateGoodDamagePercent,
                new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge },
                new[] { PatternId.Sweep, PatternId.Feint },
                new[] { PatternId.Twin, PatternId.Flurry },
                new[] { PatternId.Shadow }),
        };

        /// <summary>The order bosses come in: the four biome bosses, the First Keeper, then the secret Ultimate Galio.</summary>
        public static IReadOnlyList<BossInfo> All => Bosses;

        public static BossInfo Get(BossId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Bosses.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Bosses[index];
        }

        /// <summary>The boss whose fight code uses <paramref name="kind"/>; null for a non-boss kind.</summary>
        public static BossId? FromKind(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Galio: return BossId.Galio;
                case EnemyKind.Hexmother: return BossId.Hexmother;
                case EnemyKind.Colossus: return BossId.Colossus;
                case EnemyKind.ShadeKnight: return BossId.ShadeKnight;
                default: return null;
            }
        }

        /// <summary>The fight code's kind for a boss; null for the First Keeper until it gets one. Ultimate Galio fights as Galio.</summary>
        public static EnemyKind? KindOf(BossId id)
        {
            switch (id)
            {
                case BossId.Galio:
                case BossId.UltimateGalio: return EnemyKind.Galio;
                case BossId.Hexmother: return EnemyKind.Hexmother;
                case BossId.Colossus: return EnemyKind.Colossus;
                case BossId.ShadeKnight: return EnemyKind.ShadeKnight;
                default: return null;
            }
        }

        /// <summary>The boss with this enemy id, or null.</summary>
        public static BossId? FromEnemyId(string enemyId)
        {
            foreach (var boss in Bosses)
            {
                if (boss.EnemyId == enemyId) return boss.Id;
            }

            return null;
        }

        public static bool IsBossFloor(int floor) => Balance.IsBossFloor(floor);

        /// <summary>The rotation's boss for <paramref name="floor"/>; throws for a floor without one. Never the secret boss.</summary>
        public static BossId BossFor(int floor)
        {
            if (!IsBossFloor(floor)) throw new ArgumentOutOfRangeException(nameof(floor), floor, "Not a boss floor.");
            int index = floor / Balance.BossFloorInterval - 1;
            return (BossId)(index % RotationLength);
        }

        /// <summary>A boss the game does not name before it has been met: Ultimate Galio.</summary>
        public static bool IsSecret(BossId id) => id == BossId.UltimateGalio;

        /// <summary>
        /// The secret. Past the First Keeper's floor, when the rotation comes
        /// back to Galio (floors 18, 33, ...), a hero who has beaten the First
        /// Keeper in this same run meets Ultimate Galio instead. He wakes once
        /// per run: after he falls, later Galio floors are the Gatekeeper's again.
        /// <paramref name="beatenThisRun"/> is the run's own list, not the family's.
        /// </summary>
        public static bool WakesUltimate(int floor, ICollection<BossId> beatenThisRun) =>
            floor > FinalBossFloor && IsBossFloor(floor) && BossFor(floor) == BossId.Galio
            && beatenThisRun != null
            && beatenThisRun.Contains(BossId.FirstKeeper) && !beatenThisRun.Contains(BossId.UltimateGalio);

        /// <summary>Phases of the boss on <paramref name="floor"/>: 3, or 4 for the First Keeper and from floor 18.</summary>
        public static int PhaseCount(int floor)
        {
            var boss = BossFor(floor);
            return boss == BossId.FirstKeeper || floor >= FourthPhaseFromFloor ? FullPhases : BiomeBossPhases;
        }

        /// <summary>
        /// HP shares at which a boss enters its later phases: evenly spaced,
        /// so 66% and 33% for three phases, 75%, 50% and 25% for four.
        /// </summary>
        public static IReadOnlyList<double> PhaseThresholds(int phases)
        {
            if (phases < 1) throw new ArgumentOutOfRangeException(nameof(phases));
            var thresholds = new double[phases - 1];
            for (int i = 1; i < phases; i++) thresholds[i - 1] = 1.0 - (double)i / phases;
            return thresholds;
        }

        /// <summary>
        /// The moves a boss uses in <paramref name="phase"/> (1 to 4). A biome
        /// boss adds its phase's moves to the last, and its fourth phase uses
        /// all of them; so does Ultimate Galio, who has four phases of his own.
        /// The First Keeper uses the N-th boss's whole set.
        /// </summary>
        public static IReadOnlyList<PatternId> Moves(BossId id, int phase)
        {
            if (phase < 1 || phase > FullPhases) throw new ArgumentOutOfRangeException(nameof(phase), phase, "Phases run from 1 to 4.");
            var boss = Get(id);
            if (boss.PhasesReplace) return boss.Listed(phase);
            if (phase >= FullPhases) return boss.AllMoves;
            var moves = new List<PatternId>();
            for (int p = 1; p <= Math.Min(phase, boss.DefinedPhases); p++) moves.AddRange(boss.Listed(p));
            return moves;
        }

        /// <summary>The attacks a boss may put in a combo in <paramref name="phase"/>: its moves without Weak Spot.</summary>
        public static IReadOnlyList<PatternId> AttackMoves(BossId id, int phase)
        {
            var attacks = new List<PatternId>();
            foreach (var move in Moves(id, phase))
            {
                if (move != PatternId.WeakSpot) attacks.Add(move);
            }

            return attacks;
        }

        public static bool ShowsWeakSpot(BossId id, int phase)
        {
            foreach (var move in Moves(id, phase))
            {
                if (move == PatternId.WeakSpot) return true;
            }

            return false;
        }

        /// <summary>Chance a hero turn against the boss is a weak spot: 0 or 50.</summary>
        public static int WeakSpotPercent(BossId id, int phase) => ShowsWeakSpot(id, phase) ? BiomeCatalog.WeakSpotTurnPercent : 0;
    }
}
