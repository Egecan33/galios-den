using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// SWIPE: an arrow shows which way the blow comes; swipe that way as it
    /// lands (up is a jump). It can only be dodged, so only swipes count. The arrow shows <see cref="Shown"/>; the hero's
    /// profile decides the swipe it wants (<see cref="Expected"/>), which is how
    /// Mirror-Handed works without the view knowing about genes.
    /// </summary>
    public sealed class SweepAttack : Challenge
    {
        /// <summary>A sweep is a wide swing, a little slower than a plain strike.</summary>
        private const double ImpactScale = 1.1;

        /// <summary>DESIGN: right direction within ±0.10 s is Perfect.</summary>
        private const double PerfectSeconds = 0.10;

        /// <summary>DESIGN: right direction from 0.40 s before to 0.15 s after is Good. Swipes start early, so the early side is wide.</summary>
        private const double GoodEarlySeconds = 0.40;

        private const double GoodLateSeconds = 0.15;

        /// <summary>Pilots: how long the finger is down before it travels far enough to count as a swipe.</summary>
        private const double SwipeLeadSeconds = 0.06;

        /// <summary>Pilots swipe from the lower middle of the screen, where a thumb rests.</summary>
        private const double ThumbY = -0.3;

        private static readonly SwipeDirection[] Directions =
            { SwipeDirection.Left, SwipeDirection.Right, SwipeDirection.Up, SwipeDirection.Down };

        public SweepAttack(PatternContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));
            Shown = Directions[random.Range(0, Directions.Length - 1)];
            Expected = context.Timing.Expected(Shown);
            ImpactTime = Math.Max(PatternTuning.MinReactionSeconds, context.WindupSeconds * ImpactScale);
            Windows = TimingWindows.Scaled(context.Timing, PerfectSeconds, GoodEarlySeconds, GoodLateSeconds);
        }

        public override string Verb => PatternCatalog.Info(PatternId.Sweep).Verb + " " + Arrow(Shown);

        public override double Duration => ImpactTime + Windows.GoodLate;

        /// <summary>The arrow on screen.</summary>
        public SwipeDirection Shown { get; }

        /// <summary>The swipe that counts: <see cref="Shown"/>, or its mirror for a Mirror-Handed hero.</summary>
        public SwipeDirection Expected { get; }

        /// <summary>When the blow lands.</summary>
        public double ImpactTime { get; }

        public TimingWindows Windows { get; }

        /// <summary>0 as the arrow appears, 1 at the impact.</summary>
        public double Progress => Elapsed / ImpactTime;

        public static string Arrow(SwipeDirection direction)
        {
            switch (direction)
            {
                case SwipeDirection.Left: return "←";
                case SwipeDirection.Right: return "→";
                case SwipeDirection.Up: return "↑";
                case SwipeDirection.Down: return "↓";
                default: return string.Empty;
            }
        }

        public static SwipeDirection Opposite(SwipeDirection direction)
        {
            switch (direction)
            {
                case SwipeDirection.Left: return SwipeDirection.Right;
                case SwipeDirection.Right: return SwipeDirection.Left;
                case SwipeDirection.Up: return SwipeDirection.Down;
                case SwipeDirection.Down: return SwipeDirection.Up;
                default: return direction;
            }
        }

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double swipeAt = ImpactTime + plan.Jitter();
            // The classic slip: swiping the other way (for a mirrored hero, the way the arrow points).
            var direction = plan.Mistake ? Opposite(Expected) : Expected;
            plan.Add(swipeAt - SwipeLeadSeconds, PlayerAction.Press(0, ThumbY));
            plan.Add(swipeAt, PlayerAction.Swipe(direction, 0, ThumbY));
            plan.Add(swipeAt + PatternTuning.TapHoldSeconds, PlayerAction.Release(0, ThumbY));
            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed - ImpactTime <= Windows.GoodLate) return;
            Judge(ChallengeVerdict.Failed(StrikeJudgement.Late));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Swipe) return;
            var judgement = action.Direction == Expected ? Windows.Judge(Elapsed - ImpactTime) : StrikeJudgement.Whiff;
            Judge(judgement.Lands() ? ChallengeVerdict.Dodged(judgement) : ChallengeVerdict.Failed(judgement));
            Finish();
        }
    }
}
