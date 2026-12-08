using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// FLICK: the enemy lobs a bomb at the hero; press on it and swipe up to
    /// send it back. Sending it back is a parry, and the bomb also hits the
    /// enemy (<see cref="ChallengeVerdict.OutgoingScale"/>). From the red zone
    /// (the last 35% of the flight) it is a Perfect parry, at the risk of the
    /// bomb blowing up first. It cannot be dodged: other swipes do nothing.
    /// </summary>
    public sealed class BombAttack : Challenge
    {
        /// <summary>The bomb leaves the enemy's hands here and falls to the hero's feet there.</summary>
        private const double StartY = 0.45;

        private const double EndY = -0.55;

        /// <summary>Where along x the throw starts and ends: anywhere in this band, so the player has to look.</summary>
        private const double MaxX = 0.3;

        /// <summary>DESIGN: the flight takes 1.6 s at tempo 1.</summary>
        private const double FlightSeconds = 1.6;

        /// <summary>How high the lob rises above the straight line, at mid-flight.</summary>
        private const double ArcHeight = 0.35;

        /// <summary>A press this close to the bomb grabs it.</summary>
        private const double GrabRadius = 0.22;

        /// <summary>DESIGN: the red zone is the last 35% of the flight.</summary>
        private const double RedZoneProgress = 0.65;

        /// <summary>DESIGN: a bomb sent back hits the enemy for 0.5x an attack roll.</summary>
        private const double ReturnDamageScale = 0.5;

        /// <summary>DESIGN: a bomb that lands takes 1.4x.</summary>
        private const double LateScale = 1.4;

        /// <summary>Pilots aim the flick at this point of the flight: the middle of the red zone.</summary>
        private const double AimProgress = 0.825;

        /// <summary>Pilots press on the bomb this long before they flick it.</summary>
        private const double GrabLeadSeconds = 0.12;

        private readonly ActionPoint _start;
        private readonly ActionPoint _end;

        public BombAttack(PatternContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));
            _start = new ActionPoint((random.NextDouble() * 2 - 1) * MaxX, StartY);
            _end = new ActionPoint((random.NextDouble() * 2 - 1) * MaxX, EndY);
            FlightTime = PatternTuning.ReactionAtTempo(FlightSeconds, context.Speed);
        }

        public override string Verb => PatternCatalog.Info(PatternId.Bomb).Verb;

        public override double Duration => FlightTime;

        /// <summary>When the bomb lands if nobody sends it back.</summary>
        public double FlightTime { get; }

        /// <summary>When the red zone starts: a flick from then on is Perfect.</summary>
        public double RedZoneStartsAt => FlightTime * RedZoneProgress;

        /// <summary>0 as the bomb leaves the enemy, 1 as it lands.</summary>
        public double Progress => Math.Min(1, Elapsed / FlightTime);

        public bool InRedZone => Progress >= RedZoneProgress;

        /// <summary>A finger is down on the bomb, ready to flick.</summary>
        public bool IsGrabbed { get; private set; }

        /// <summary>How close a press must be to grab the bomb.</summary>
        public double GrabDistance => GrabRadius;

        /// <summary>Where the bomb is at <paramref name="time"/> seconds into the flight: a straight fall with a lob on top.</summary>
        public ActionPoint BombPosition(double time)
        {
            double p = Math.Max(0, Math.Min(1, time / FlightTime));
            var line = ActionPoint.Lerp(_start, _end, p);
            return new ActionPoint(line.X, line.Y + ArcHeight * 4 * p * (1 - p));
        }

        public ActionPoint CurrentPosition => BombPosition(Elapsed);

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double flickAt = FlightTime * AimProgress + plan.Jitter();
            double grabAt = flickAt - GrabLeadSeconds;
            var grab = BombPosition(grabAt);
            // The flick mistake: the finger snaps the wrong way and the bomb flies on.
            var direction = plan.Mistake ? SwipeDirection.Down : SwipeDirection.Up;
            plan.Add(grabAt, PlayerAction.Press(grab.X, grab.Y));
            plan.Add(flickAt, PlayerAction.Swipe(direction, grab.X, grab.Y));
            plan.Add(flickAt + PatternTuning.TapHoldSeconds, PlayerAction.Release(grab.X, grab.Y));
            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed < FlightTime) return;
            Judge(ChallengeVerdict.Failed(StrikeJudgement.Late, LateScale));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            switch (action.Kind)
            {
                case ActionKind.Press:
                    IsGrabbed = IsOnBomb(action.X, action.Y);
                    return;
                case ActionKind.Release:
                    IsGrabbed = false;
                    return;
                case ActionKind.Swipe:
                    if (action.Direction != SwipeDirection.Up || !(IsGrabbed || IsOnBomb(action.X, action.Y))) return;
                    Judge(ChallengeVerdict.Parried(InRedZone ? StrikeJudgement.Perfect : StrikeJudgement.Good, ReturnDamageScale));
                    Finish();
                    return;
            }
        }

        private bool IsOnBomb(double x, double y) => CurrentPosition.DistanceTo(x, y) <= GrabRadius;
    }
}
