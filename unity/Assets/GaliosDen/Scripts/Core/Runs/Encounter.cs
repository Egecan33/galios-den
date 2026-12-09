using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Runs
{
    /// <summary>
    /// One fight: which enemy, where in the run, and how it fights there.
    /// The move table is cut to the floor's tier, the combo range comes from
    /// the biome rules, and a boss walks through its phases as its HP falls.
    /// </summary>
    public sealed class Encounter
    {
        private static readonly PatternId[] StrikeOnly = { PatternId.Strike };
        private static readonly PatternId[] StrikeAndHeavy = { PatternId.Strike, PatternId.Heavy };

        private IReadOnlyList<PatternId> _moves;
        private int _weakSpotPercent;

        /// <summary>A fight with the first edition's rules: Strike, and Heavy for enemies that slam, one attack per turn.</summary>
        public Encounter(int floor, int slot, int depth, Enemy enemy)
            : this(floor, slot, depth, enemy, Balance.FloorSize)
        {
        }

        internal Encounter(int floor, int slot, int depth, Enemy enemy, int lastSlot)
        {
            Floor = floor;
            Slot = slot;
            Depth = depth;
            Enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            LastSlot = lastSlot;
            _moves = enemy.Traits.HeavyPercent > 0 ? StrikeAndHeavy : StrikeOnly;
            ClassicHeavyPercent = enemy.Traits.HeavyPercent;
            _weakSpotPercent = enemy.Kind == EnemyKind.Monk ? 100 : 0;
            Combo = new ComboRange(1, 1);
            Phase = 1;
            PhaseCount = 1;
            PhaseThresholds = Array.Empty<double>();
        }

        public int Floor { get; }

        /// <summary>1-based position on the floor, up to <see cref="Balance.FloorSize"/>.</summary>
        public int Slot { get; }

        public int Depth { get; }

        public Enemy Enemy { get; }

        public bool IsBoss => Enemy.IsBoss;

        /// <summary>The slot that clears the floor: 5, 1 in the Boss Rush, never in the Gauntlet.</summary>
        public int LastSlot { get; }

        public bool IsLastOnFloor => Slot == LastSlot;

        /// <summary>The boss of the boss table, or null.</summary>
        public BossId? Boss { get; private set; }

        /// <summary>The boss's phase, from 1; 1 for everyone else.</summary>
        public int Phase { get; private set; }

        public int PhaseCount { get; private set; }

        /// <summary>HP shares at which the next phases start, highest first (0.66 and 0.33 for three phases).</summary>
        public IReadOnlyList<double> PhaseThresholds { get; private set; }

        /// <summary>A common of the biome with a gold outline and an extra trait.</summary>
        public bool IsElite { get; private set; }

        public EliteTrait? EliteTrait { get; private set; }

        /// <summary>Gilded Host at rank 2: the elite's second extra trait; null otherwise.</summary>
        public EliteTrait? SecondEliteTrait { get; private set; }

        /// <summary>Blood Fury: the foe fell under half health and rages (one more attack, harder blows).</summary>
        public bool Enraged { get; private set; }

        /// <summary>Wardens' Wrath: the move this boss learned for the pact, thrown at the end of every combo; null otherwise.</summary>
        public PatternId? WardenMove { get; private set; }

        /// <summary>Wardens' Wrath at rank 2: the boss's last phase is the pact's extra one; it heals as it starts.</summary>
        public bool HasPactPhase { get; private set; }

        /// <summary>The fallen heir whose shade this is; null for everyone else.</summary>
        public Heir Shade { get; private set; }

        public bool IsFallenKin => Shade != null;

        /// <summary>Attacks per enemy turn, after elites, Cursed Blood and Beast Friend.</summary>
        public ComboRange Combo { get; private set; }

        /// <summary>The attacks the enemy may put in a combo now (Weak Spot is never one).</summary>
        public IReadOnlyList<PatternId> Moves => _moves;

        /// <summary>Chance a hero turn shows the weak spot instead of the slash chain: 0, 50, or 100 for the Monk.</summary>
        public int WeakSpotPercent => _weakSpotPercent;

        /// <summary>Classic only: chance an attack is a Heavy Slam, as the first edition rolled it; -1 when moves are picked evenly.</summary>
        public int ClassicHeavyPercent { get; private set; }

        /// <summary>The Silver Tongue bargain was struck here, or tried.</summary>
        public bool Bargained { get; internal set; }

        /// <summary>Exchanges begun in this fight, counted by the duel.</summary>
        public int Exchanges { get; internal set; }

        /// <summary>HP the hero lost to this enemy, counted by the duel.</summary>
        public int DamageToHero { get; internal set; }

        /// <summary>Gold this kill pays before the run's gold scales: 3x for an elite.</summary>
        public int GoldMultiplier => IsElite ? EliteRules.GoldScale : 1;

        /// <summary>Rolls how many attacks this enemy turn holds.</summary>
        public int RollComboLength(IRandom random) => Combo.Roll(random);

        /// <summary>Picks one attack of a combo: evenly from the moves, or Strike/Heavy the first edition's way.</summary>
        public PatternId PickAttack(IRandom random)
        {
            if (ClassicHeavyPercent >= 0)
            {
                return ClassicHeavyPercent > 0 && random.Percent(ClassicHeavyPercent) ? PatternId.Heavy : PatternId.Strike;
            }

            return _moves[random.Range(0, _moves.Count - 1)];
        }

        /// <summary>The phase the boss's HP share calls for; never below the current one.</summary>
        public int PhaseForHp(double hpShare)
        {
            int phase = 1;
            foreach (double threshold in PhaseThresholds)
            {
                if (hpShare <= threshold) phase++;
            }

            return Math.Max(Phase, Math.Min(PhaseCount, phase));
        }

        /// <summary>Moves the boss on to <paramref name="phase"/> and loads that phase's moves. Returns false when nothing changed.</summary>
        internal bool EnterPhase(int phase)
        {
            if (!Boss.HasValue || phase <= Phase) return false;
            Phase = Math.Min(PhaseCount, phase);
            LoadBossPhase();
            return true;
        }

        // Set-up, called by the run as it builds the fight.

        internal void UseBiomeMoves(string enemyId, int tierFloor)
        {
            _moves = BiomeCatalog.AttackMovesFor(enemyId, tierFloor);
            _weakSpotPercent = BiomeCatalog.WeakSpotPercent(enemyId, tierFloor);
            ClassicHeavyPercent = -1;
            Combo = Enemy.Kind == EnemyKind.Monk ? new ComboRange(1, 1) : BiomeCatalog.ComboRangeFor(tierFloor, false);
        }

        internal void UseTierMoves(string enemyId, int tier, ComboRange combo)
        {
            _moves = WithoutWeakSpot(BiomeCatalog.MovesForTier(enemyId, tier), out bool weakSpot);
            _weakSpotPercent = weakSpot ? BiomeCatalog.WeakSpotTurnPercent : 0;
            ClassicHeavyPercent = -1;
            Combo = combo;
        }

        internal void UseShadeMoves(Heir fallen, int floor)
        {
            Shade = fallen;
            _moves = FallenKinRules.MovesFor(fallen.Class, floor);
            _weakSpotPercent = 0;
            ClassicHeavyPercent = -1;
            Combo = BiomeCatalog.ComboRangeFor(floor, false);
        }

        internal void UseBossMoves(BossId boss, int floor, int startPhase, bool classic, int wardensRank = 0)
        {
            Boss = boss;
            if (classic)
            {
                PhaseCount = 1;
                Phase = 1;
                PhaseThresholds = Array.Empty<double>();
                return;
            }

            PhaseCount = BossCatalog.PhaseCount(floor);
            _normalPhases = PhaseCount;
            if (wardensRank >= 1) WardenMove = Meta.PactRules.WardenMove(boss);
            if (wardensRank >= 2)
            {
                HasPactPhase = true;
                PhaseCount++;
            }

            PhaseThresholds = BossCatalog.PhaseThresholds(PhaseCount);
            Phase = Math.Max(1, Math.Min(PhaseCount, startPhase));
            ClassicHeavyPercent = -1;
            Combo = BiomeCatalog.ComboRangeFor(floor, true);
            LoadBossPhase();
        }

        internal void MakeElite(EliteTrait trait, EliteTrait? second = null)
        {
            IsElite = true;
            EliteTrait = trait;
            SecondEliteTrait = second;
            Combo = EliteRules.Combo(Combo);
        }

        /// <summary>Blood Fury: rage once, one attack longer at both ends of the combo. Returns false if already raging.</summary>
        internal bool Enrage(int comboBonus)
        {
            if (Enraged) return false;
            Enraged = true;
            Combo = new ComboRange(Combo.Min + comboBonus, Combo.Max + comboBonus);
            return true;
        }

        /// <summary>Cursed Blood: every combo can run <paramref name="extra"/> attacks longer.</summary>
        internal void LengthenCombos(int extra)
        {
            if (extra > 0) Combo = new ComboRange(Combo.Min, Combo.Max + extra);
        }

        /// <summary>Beast Friend: Rats and Birds throw one attack per combo.</summary>
        internal void OneAttackPerCombo() => Combo = new ComboRange(1, 1);

        private int _normalPhases;

        /// <summary>
        /// A boss phase's moves. The pact's extra last phase (Wardens' Wrath 2)
        /// throws everything the boss knows.
        /// </summary>
        private void LoadBossPhase()
        {
            var boss = Boss.Value;
            bool pactPhase = HasPactPhase && Phase > _normalPhases;
            var moves = new List<PatternId>();
            int weakSpot = 0;
            if (pactPhase)
            {
                for (int p = 1; p <= Math.Min(_normalPhases, BossCatalog.FullPhases); p++)
                {
                    foreach (var move in BossCatalog.AttackMoves(boss, p))
                    {
                        if (!moves.Contains(move)) moves.Add(move);
                    }

                    weakSpot = Math.Max(weakSpot, BossCatalog.WeakSpotPercent(boss, p));
                }
            }
            else
            {
                moves.AddRange(BossCatalog.AttackMoves(boss, Phase));
                weakSpot = BossCatalog.WeakSpotPercent(boss, Phase);
            }

            _moves = moves;
            _weakSpotPercent = weakSpot;
        }

        private static IReadOnlyList<PatternId> WithoutWeakSpot(IReadOnlyList<PatternId> moves, out bool weakSpot)
        {
            var attacks = new List<PatternId>(moves.Count);
            weakSpot = false;
            foreach (var move in moves)
            {
                if (move == PatternId.WeakSpot) weakSpot = true;
                else attacks.Add(move);
            }

            return attacks;
        }
    }

    /// <summary>Picks who fills a slot under the first edition's rules. The Bloodline den lives in <see cref="Run"/>.</summary>
    public static class EncounterFactory
    {
        public static Enemy CreateEnemy(int floor, int slot, int depth, int servantsMet, IRandom random)
        {
            if (Balance.IsBossSlot(floor, slot))
            {
                return Boss.Create(Balance.BossFor(floor), floor, depth, servantsMet);
            }

            if (floor >= 2)
            {
                int roll = random.Range(1, 100);
                if (roll <= Balance.MonkEncounterPercent)
                {
                    return new OneHitMonk(floor, depth);
                }

                if (roll <= Balance.MonkEncounterPercent + Balance.ServantEncounterPercent)
                {
                    return new StandardEnemy(EnemyCatalog.Servant, floor, depth, random);
                }
            }

            var commons = EnemyCatalog.Commons;
            var definition = commons[random.Range(0, commons.Count - 1)];
            return new StandardEnemy(definition, floor, depth, random);
        }
    }
}
