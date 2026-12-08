using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    public enum GrappleSide
    {
        None,
        Left,
        Right,
    }

    /// <summary>
    /// WIGGLE: the enemy has the hero in a hold; tap the left and right halves
    /// of the screen in turn to break free. Alternating is the rule, so a
    /// one-handed masher gets nowhere.
    /// </summary>
    public sealed class GrappleAttack : Challenge
    {
        /// <summary>DESIGN: 10 alternating taps in 2.6 s, before the hero's mash scale.</summary>
        private const int BaseTaps = 10;

        private const double TimeLimitSeconds = 2.6;

        /// <summary>DESIGN: breaking free in the first half of the time is Perfect.</summary>
        private const double PerfectShare = 0.5;

        /// <summary>DESIGN: staying caught takes 1.3x.</summary>
        private const double LateScale = 1.3;

        /// <summary>Pilots keep a steadier rhythm between taps than their reaction to the start.</summary>
        private const double MashJitterScale = 0.25;

        /// <summary>Where pilots tap on each half of the screen.</summary>
        private const double ThumbX = 0.5;

        private const double ThumbY = -0.3;

        public GrappleAttack(PatternContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            Required = PatternTuning.MashTaps(BaseTaps, context.Timing.MashScale);
            TimeLimit = PatternTuning.ReactionAtTempo(TimeLimitSeconds, context.Speed);
        }

        public override string Verb => PatternCatalog.Info(PatternId.Grapple).Verb;

        public override double Duration => TimeLimit;

        public double TimeLimit { get; }

        /// <summary>Breaking free by this time is Perfect.</summary>
        public double PerfectBy => TimeLimit * PerfectShare;

        /// <summary>Alternating presses needed to break free.</summary>
        public int Required { get; }

        /// <summary>Presses that counted so far.</summary>
        public int Counted { get; private set; }

        /// <summary>0 to 1: how loose the hold is.</summary>
        public double Progress => Math.Min(1, Counted / (double)Required);

        /// <summary>The side of the last press that counted; the next one must be on the other side.</summary>
        public GrappleSide LastSide { get; private set; } = GrappleSide.None;

        public static GrappleSide SideOf(double x) => x < 0 ? GrappleSide.Left : GrappleSide.Right;

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            // The wiggle mistake: halfway through, the pilot drums one side and nothing more counts.
            int stuckFrom = plan.Mistake ? Required / 2 : int.MaxValue;
            int taps = plan.Mistake ? (int)Math.Ceiling(TimeLimit * skill.TapsPerSecond) : Required;
            double start = PatternTuning.ReactionSeconds + plan.Jitter();
            double previous = double.NegativeInfinity;
            var side = GrappleSide.Left;
            for (int i = 0; i < taps; i++)
            {
                double at = PlanBuilder.After(previous, start + i / skill.TapsPerSecond + plan.Jitter(MashJitterScale));
                if (at >= TimeLimit) break;
                plan.Tap(at, side == GrappleSide.Left ? -ThumbX : ThumbX, ThumbY);
                previous = at + PatternTuning.TapHoldSeconds;
                if (i + 1 < stuckFrom) side = side == GrappleSide.Left ? GrappleSide.Right : GrappleSide.Left;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed < TimeLimit) return;
            Judge(ChallengeVerdict.Failed(StrikeJudgement.Late, LateScale));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Press) return;
            var side = SideOf(action.X);
            if (side == LastSide) return;
            LastSide = side;
            Counted++;
            if (Counted < Required) return;
            Judge(Outcomes.GradedDefense(Elapsed <= PerfectBy ? StrikeJudgement.Perfect : StrikeJudgement.Good));
            Finish();
        }
    }
}
