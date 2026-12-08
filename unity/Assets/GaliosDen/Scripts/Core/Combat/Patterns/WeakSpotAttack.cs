using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// HIT THE SPOT: on the hero's turn, some enemies open a glowing weak spot
    /// instead of taking the slash chain; tap it before it closes. Its core is
    /// a Perfect for 2.5x, the rest of it a Good for 1x, anywhere else a Whiff
    /// and no tap at all Late, both for nothing. Nobody hits the hero on their
    /// own turn, so every verdict has an incoming scale of 0. Deeper in, the
    /// spot drifts, so the tap has to track it.
    /// </summary>
    public sealed class WeakSpotAttack : Challenge
    {
        /// <summary>The spot opens somewhere over the enemy's body.</summary>
        private const double MaxX = 0.35;

        private const double MinY = 0.05;
        private const double MaxY = 0.45;

        /// <summary>DESIGN: the spot is open for 1.3 s at tempo 1.</summary>
        private const double OpenSeconds = 1.3;

        private const double OuterRadiusUnits = 0.2;

        /// <summary>DESIGN: the core is the inner half, before the hero's Perfect scale.</summary>
        private const double CoreRadiusUnits = 0.1;

        /// <summary>DESIGN: a tap in the core deals 2.5x, in the ring 1x.</summary>
        private const double CoreOutgoing = 2.5;

        private const double RingOutgoing = 1;

        /// <summary>From this depth on the spot drifts, a little further every floor, up to a limit.</summary>
        private const int DriftFromDepth = 5;

        private const double DriftPerDepth = 0.03;
        private const double MaxDrift = 0.3;

        /// <summary>Pilots: finding the spot and reaching for it takes longer than a plain reaction.</summary>
        private const double AimReactionSeconds = 0.35;

        /// <summary>Pilot mistakes: a tap this far off the spot, on the enemy's armour.</summary>
        private const double MissDistance = 0.35;

        private readonly ActionPoint _start;
        private readonly ActionPoint _end;

        public WeakSpotAttack(PatternContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));
            _start = new ActionPoint((random.NextDouble() * 2 - 1) * MaxX, MinY + (MaxY - MinY) * random.NextDouble());
            double drift = context.Depth >= DriftFromDepth
                ? Math.Min(MaxDrift, DriftPerDepth * (context.Depth - DriftFromDepth + 1))
                : 0;
            double heading = 2 * Math.PI * random.NextDouble();
            _end = new ActionPoint(
                Clamp(_start.X + drift * Math.Cos(heading), -MaxX, MaxX),
                Clamp(_start.Y + drift * Math.Sin(heading), MinY, MaxY));
            OpenTime = PatternTuning.ReactionAtTempo(OpenSeconds, context.Speed);
            // Steady Hands and Shaky Hands scale weak spots like glyph dots.
            OuterRadius = OuterRadiusUnits * context.Timing.TraceRadiusScale;
            CoreRadius = Math.Min(OuterRadius, CoreRadiusUnits * context.Timing.TraceRadiusScale * context.Timing.PerfectScale);
        }

        public override string Verb => PatternCatalog.Info(PatternId.WeakSpot).Verb;

        public override double Duration => OpenTime;

        /// <summary>When the spot closes.</summary>
        public double OpenTime { get; }

        /// <summary>A tap this close to the spot's centre is Good.</summary>
        public double OuterRadius { get; }

        /// <summary>A tap this close to the spot's centre is Perfect.</summary>
        public double CoreRadius { get; }

        /// <summary>The spot drifts this depth; views can draw its path.</summary>
        public bool Drifts => !_start.Equals(_end);

        /// <summary>0 as the spot opens, 1 as it closes.</summary>
        public double Progress => Math.Min(1, Elapsed / OpenTime);

        /// <summary>The spot's centre <paramref name="time"/> seconds after it opened.</summary>
        public ActionPoint SpotPosition(double time) =>
            ActionPoint.Lerp(_start, _end, Math.Max(0, Math.Min(1, time / OpenTime)));

        public ActionPoint CurrentPosition => SpotPosition(Elapsed);

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double at = Math.Max(0, AimReactionSeconds + plan.Jitter());
            var spot = SpotPosition(at);
            ActionPoint aim;
            if (plan.Mistake)
            {
                double heading = 2 * Math.PI * plan.Uniform(0, 1);
                aim = new ActionPoint(spot.X + MissDistance * Math.Cos(heading), spot.Y + MissDistance * Math.Sin(heading));
            }
            else
            {
                aim = new ActionPoint(spot.X + plan.Scatter(), spot.Y + plan.Scatter());
            }

            plan.Tap(at, aim);
            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed < OpenTime) return;
            Judge(Outcomes.Offense(StrikeJudgement.Late, 0));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Press) return;
            double distance = CurrentPosition.DistanceTo(action.X, action.Y);
            var judgement = distance <= CoreRadius ? StrikeJudgement.Perfect
                : distance <= OuterRadius ? StrikeJudgement.Good
                : StrikeJudgement.Whiff;
            Judge(Outcomes.Offense(judgement, judgement == StrikeJudgement.Perfect ? CoreOutgoing : RingOutgoing));
            Finish();
        }

        private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(max, value));
    }
}
