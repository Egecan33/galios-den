using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// HOLD: press and hold while the enemy's bar fills, let go on the line.
    /// The bar runs on its own clock, so pressing early costs nothing; only
    /// the release is judged, against the moment the bar is full. A good
    /// release is a parry. A charge cannot be dodged: a swipe is a hit at 1.3x.
    /// </summary>
    public sealed class ChargeAttack : Challenge
    {
        /// <summary>A charge winds up longer than a plain swing, so there is time to settle the hold.</summary>
        private const double FillScale = 1.5;

        /// <summary>DESIGN: the release windows are 1.2x the ring windows, because letting go is less precise than tapping.</summary>
        private const double WindowLeniency = 1.2;

        /// <summary>DESIGN: never pressing, holding past the line, or trying to dodge takes 1.3x.</summary>
        private const double LateScale = 1.3;

        /// <summary>Pilot mistakes: a nervous release this far before the Good window opens.</summary>
        private const double EarlyReleaseMarginSeconds = 0.15;

        private readonly double _fillSeconds;

        public ChargeAttack(PatternContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            _fillSeconds = Math.Max(PatternTuning.MinReactionSeconds, context.WindupSeconds * FillScale);
            Windows = TimingWindows.ForRing(context.Timing, WindowLeniency);
        }

        public override string Verb => PatternCatalog.Info(PatternId.Charge).Verb;

        public override double Duration => _fillSeconds + Windows.GoodLate;

        /// <summary>When the bar is full and the release is due: the line.</summary>
        public double ImpactTime => _fillSeconds;

        /// <summary>The release windows around <see cref="ImpactTime"/>, after the hero's profile.</summary>
        public TimingWindows Windows { get; }

        /// <summary>0 to 1: how full the bar is.</summary>
        public double FillProgress => Math.Min(1, Elapsed / _fillSeconds);

        public bool IsHolding { get; private set; }

        /// <summary>When the current hold began; null while no finger is down.</summary>
        public double? HoldStartedAt { get; private set; }

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double press = Math.Max(0, PatternTuning.ReactionSeconds + plan.Jitter());
            double release = plan.Mistake
                ? ImpactTime - Windows.GoodEarly - EarlyReleaseMarginSeconds
                : ImpactTime + plan.Jitter(PatternTuning.ParryNoiseScale);
            plan.Add(press, PlayerAction.Press());
            plan.Add(PlanBuilder.After(press, release), PlayerAction.Release());
            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed - ImpactTime <= Windows.GoodLate) return;
            Judge(ChallengeVerdict.Failed(StrikeJudgement.Late, LateScale));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind == ActionKind.Swipe)
            {
                // A charge cannot be dodged: stepping aside meets it unbraced.
                Judge(ChallengeVerdict.Failed(StrikeJudgement.Whiff, LateScale));
                Finish();
                return;
            }

            if (action.Kind == ActionKind.Press && !IsHolding)
            {
                IsHolding = true;
                HoldStartedAt = Elapsed;
                return;
            }

            if (action.Kind != ActionKind.Release || !IsHolding) return;
            IsHolding = false;
            HoldStartedAt = null;
            var judgement = Windows.Judge(Elapsed - ImpactTime);
            Judge(judgement.Lands()
                ? ChallengeVerdict.Parried(judgement)
                : ChallengeVerdict.Failed(judgement, judgement == StrikeJudgement.Late ? LateScale : 1));
            Finish();
        }
    }
}
