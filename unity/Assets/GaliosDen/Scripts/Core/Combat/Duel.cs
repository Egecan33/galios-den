using System;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Combat
{
    public enum DuelState
    {
        /// <summary>No enemy to fight: between encounters, on a floor gate, or after the run.</summary>
        Idle,

        /// <summary>A new enemy walks in. Taps are ignored.</summary>
        Approaching,

        /// <summary>The ring is closing. A tap is judged now.</summary>
        WindingUp,

        /// <summary>Both fighters reset after a strike. Taps are ignored.</summary>
        Recovering,
    }

    /// <summary>
    /// The clock of a fight. Advanced with the frame's delta time, it starts
    /// enemy windups, judges taps against the impact moment and resolves a
    /// late swing when no tap comes. Pure C#, so tests drive it with a fixed step.
    /// </summary>
    public sealed class Duel
    {
        private readonly Run _run;

        public Duel(Run run)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _run.EncounterStarted += _ => Enter(DuelState.Approaching);
            if (_run.Phase == RunPhase.Fighting) Enter(DuelState.Approaching);
        }

        public event Action<SwingPlan> WindupStarted;

        public event Action<StrikeOutcome> Resolved;

        /// <summary>A feint broke off; a real windup starts right after.</summary>
        public event Action<SwingPlan> Feinted;

        public DuelState State { get; private set; } = DuelState.Idle;

        /// <summary>Seconds spent in the current state.</summary>
        public double StateTime { get; private set; }

        public SwingPlan Swing { get; private set; }

        /// <summary>Seconds until the swing lands; negative once it is overdue.</summary>
        public double TimeToImpact => State == DuelState.WindingUp ? Swing.WindupSeconds - StateTime : double.PositiveInfinity;

        /// <summary>0 when the windup starts, 1 at impact.</summary>
        public double WindupProgress => State == DuelState.WindingUp ? StateTime / Swing.WindupSeconds : 0;

        public void Advance(double deltaSeconds)
        {
            if (deltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

            if (_run.Phase != RunPhase.Fighting)
            {
                State = DuelState.Idle;
                return;
            }

            StateTime += deltaSeconds;
            switch (State)
            {
                case DuelState.Approaching when StateTime >= Balance.ApproachSeconds:
                    StartWindup(StateTime - Balance.ApproachSeconds);
                    break;
                case DuelState.Recovering when StateTime >= Balance.RecoverSeconds:
                    StartWindup(StateTime - Balance.RecoverSeconds);
                    break;
                case DuelState.WindingUp when Swing.Feint && StateTime >= Swing.FeintSeconds:
                    var feint = Swing;
                    Feinted?.Invoke(feint);
                    StartWindup(StateTime - feint.FeintSeconds);
                    break;
                case DuelState.WindingUp when StateTime - Swing.WindupSeconds > Balance.GoodLateWindow:
                    Resolve(StrikeJudgement.Late);
                    break;
            }
        }

        /// <summary>The player's one input. Returns the judgement, or null when a tap means nothing now.</summary>
        public StrikeJudgement? Tap()
        {
            if (State != DuelState.WindingUp) return null;
            var judgement = TimingJudge.Judge(StateTime - Swing.WindupSeconds);
            Resolve(judgement);
            return judgement;
        }

        private void StartWindup(double carriedTime)
        {
            Swing = _run.BeginSwing();
            State = DuelState.WindingUp;
            StateTime = carriedTime;
            WindupStarted?.Invoke(Swing);
        }

        private void Resolve(StrikeJudgement judgement)
        {
            var outcome = _run.ResolveStrike(judgement);
            Enter(_run.Phase == RunPhase.Fighting ? DuelState.Recovering : DuelState.Idle);
            Resolved?.Invoke(outcome);
        }

        private void Enter(DuelState state)
        {
            State = state;
            StateTime = 0;
        }
    }
}
