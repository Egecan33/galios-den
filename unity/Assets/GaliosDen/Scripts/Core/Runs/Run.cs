using System;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Runs
{
    public enum RunPhase
    {
        NotStarted,

        /// <summary>An enemy is up; strikes and potions are allowed.</summary>
        Fighting,

        /// <summary>The enemy fell; waiting for <see cref="Run.NextEncounter"/>.</summary>
        EnemyDefeated,

        /// <summary>The floor is clear; waiting for <see cref="Run.Descend"/> or <see cref="Run.Escape"/>.</summary>
        FloorCleared,

        Escaped,
        Fallen,
    }

    public enum RunOutcome
    {
        Escaped,
        Fallen,
    }

    public sealed class RunResult
    {
        public RunResult(RunOutcome outcome, int goldBanked, int goldLost, int floor, int depth, int kills, int bossesDefeated)
        {
            Outcome = outcome;
            GoldBanked = goldBanked;
            GoldLost = goldLost;
            Floor = floor;
            Depth = depth;
            Kills = kills;
            BossesDefeated = bossesDefeated;
        }

        public RunOutcome Outcome { get; }

        public int GoldBanked { get; }

        public int GoldLost { get; }

        public int Floor { get; }

        public int Depth { get; }

        public int Kills { get; }

        public int BossesDefeated { get; }
    }

    /// <summary>
    /// The rules of one descent, as a state machine. It knows nothing about time:
    /// <see cref="Duel"/> turns taps into judgements and feeds them in.
    /// </summary>
    public sealed class Run
    {
        private readonly IRandom _random;
        private SwingPlan? _currentSwing;

        public Run(HeroLoadout loadout, IRandom random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Hero = new Hero(loadout);
        }

        public event Action<Encounter> EncounterStarted;

        public event Action<SwingPlan> SwingStarted;

        public event Action<StrikeOutcome> StrikeResolved;

        public event Action<LootDrop> LootDropped;

        /// <summary>The enemy healed: a mending enemy at a windup, a vampiric one after a hit.</summary>
        public event Action<int> EnemyHealed;

        public event Action<PotionResult> HealthPotionDrunk;

        public event Action<PotionResult> RagePotionDrunk;

        public event Action<int> FloorCleared;

        public event Action<RunResult> Ended;

        public Hero Hero { get; }

        public RunPhase Phase { get; private set; } = RunPhase.NotStarted;

        public int Floor { get; private set; } = 1;

        public int Slot { get; private set; }

        /// <summary>Encounters started this run, counting from 1.</summary>
        public int Depth { get; private set; }

        /// <summary>Unbanked gold: kept on escape, lost on a fall.</summary>
        public int Gold { get; private set; }

        public int Kills { get; private set; }

        public int BossesDefeated { get; private set; }

        /// <summary>Servants met since the last Galio appeared.</summary>
        public int ServantsMet { get; private set; }

        public Encounter Current { get; private set; }

        public SwingPlan? CurrentSwing => _currentSwing;

        public RunResult Result { get; private set; }

        public bool IsOver => Phase == RunPhase.Escaped || Phase == RunPhase.Fallen;

        public void Start()
        {
            Require(RunPhase.NotStarted, nameof(Start));
            StartEncounter();
        }

        public SwingPlan BeginSwing()
        {
            Require(RunPhase.Fighting, nameof(BeginSwing));
            var plan = Current.Enemy.PlanSwing(_random);
            _currentSwing = plan;
            int mended = Current.Enemy.Regenerate();
            if (mended > 0) EnemyHealed?.Invoke(mended);
            SwingStarted?.Invoke(plan);
            return plan;
        }

        public StrikeOutcome ResolveStrike(StrikeJudgement rawJudgement)
        {
            Require(RunPhase.Fighting, nameof(ResolveStrike));
            var swing = _currentSwing ?? BeginSwing();
            _currentSwing = null;

            var enemy = Current.Enemy;
            var judgement = enemy.Filter(rawJudgement, _random);
            int dealt = 0;
            int taken = 0;
            bool critical = false;
            bool raged = false;

            if (judgement.Lands())
            {
                critical = judgement == StrikeJudgement.Perfect;
                raged = Hero.IsRaging;
                int multiplier = (critical ? Balance.CritMultiplier : 1) * Hero.ConsumeRage();
                dealt = enemy.TakeDamage(enemy.AdjustIncoming(Hero.RollAttack(_random, Depth) * multiplier, judgement));
                int thorns = enemy.ThornsDamage(judgement);
                if (thorns > 0) taken = Hero.TakeDamage(thorns);
            }
            else
            {
                int roll = enemy.RollAttack(_random);
                if (swing.Heavy) roll = (int)Math.Round(roll * Balance.GalioHeavyDamageScale);
                taken = Hero.TakeDamage(roll);
                int drained = enemy.Drain(taken);
                if (drained > 0) EnemyHealed?.Invoke(drained);
            }

            var outcome = new StrikeOutcome(
                rawJudgement, judgement, dealt, taken, critical, raged, swing.Heavy, enemy.IsDead, Hero.IsDead);
            StrikeResolved?.Invoke(outcome);

            if (Hero.IsDead)
            {
                End(RunOutcome.Fallen);
            }
            else if (enemy.IsDead)
            {
                DefeatEnemy(enemy);
            }

            return outcome;
        }

        public PotionResult DrinkHealthPotion()
        {
            if (IsOver || Phase == RunPhase.NotStarted) return PotionResult.Refused(PotionRefusal.RunOver);
            var result = Hero.DrinkHealthPotion(Depth);
            if (result.Accepted) HealthPotionDrunk?.Invoke(result);
            return result;
        }

        public PotionResult DrinkRagePotion()
        {
            if (IsOver || Phase == RunPhase.NotStarted) return PotionResult.Refused(PotionRefusal.RunOver);
            var result = Hero.DrinkRagePotion();
            if (result.Accepted) RagePotionDrunk?.Invoke(result);
            return result;
        }

        public void NextEncounter()
        {
            Require(RunPhase.EnemyDefeated, nameof(NextEncounter));
            StartEncounter();
        }

        public void Descend()
        {
            Require(RunPhase.FloorCleared, nameof(Descend));
            Floor++;
            Slot = 0;
            StartEncounter();
        }

        public RunResult Escape()
        {
            Require(RunPhase.FloorCleared, nameof(Escape));
            End(RunOutcome.Escaped);
            return Result;
        }

        private void StartEncounter()
        {
            Slot++;
            Depth++;
            var enemy = EncounterFactory.CreateEnemy(Floor, Slot, Depth, ServantsMet, _random);
            if (enemy.Kind == EnemyKind.Servant) ServantsMet++;
            if (enemy.IsBoss) ServantsMet = 0;

            Current = new Encounter(Floor, Slot, Depth, enemy);
            Phase = RunPhase.Fighting;
            EncounterStarted?.Invoke(Current);
        }

        private void DefeatEnemy(Enemy enemy)
        {
            Kills++;
            if (enemy.IsBoss) BossesDefeated++;

            var loot = LootDrop.Roll(enemy, Depth, _random);
            Gold += loot.Gold;
            Hero.Collect(loot);
            LootDropped?.Invoke(loot);

            if (Current.IsLastOnFloor)
            {
                Phase = RunPhase.FloorCleared;
                FloorCleared?.Invoke(Floor);
            }
            else
            {
                Phase = RunPhase.EnemyDefeated;
            }
        }

        private void End(RunOutcome outcome)
        {
            bool escaped = outcome == RunOutcome.Escaped;
            Result = new RunResult(
                outcome,
                goldBanked: escaped ? Gold : 0,
                goldLost: escaped ? 0 : Gold,
                floor: Floor,
                depth: Depth,
                kills: Kills,
                bossesDefeated: BossesDefeated);
            Phase = escaped ? RunPhase.Escaped : RunPhase.Fallen;
            Ended?.Invoke(Result);
        }

        private void Require(RunPhase expected, string action)
        {
            if (Phase != expected)
            {
                throw new InvalidOperationException($"{action} needs phase {expected}, but the run is {Phase}.");
            }
        }
    }
}
