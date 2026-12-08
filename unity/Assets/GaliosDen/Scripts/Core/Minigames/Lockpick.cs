using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>
    /// Treasure Chest: a pick sweeps around the lock; tap as it crosses the
    /// pin's sweet spot to set the pin. There are three pins and the pick
    /// sweeps faster for each. A tap off the sweet spot snaps a pick; the
    /// chest holds two, so the second snap, or running out of time, and the
    /// chest bites. All three pins set inside their Perfect band is Perfect,
    /// all three set is Good.
    /// <para>
    /// Angles are degrees from 0 to 360, clockwise from the top. The pick
    /// never jumps: once a pin is set it carries on from where it is, at the
    /// next pin's speed.
    /// </para>
    /// </summary>
    public sealed class Lockpick : Challenge
    {
        /// <summary>How fast the pick sweeps for each pin at tempo 1, in degrees per second.</summary>
        private static readonly double[] PinDegreesPerSecond = { 180, 240, 300 };

        /// <summary>A tap this close to the sweet spot sets the pin, before the Good scale.</summary>
        private const double SweetDegrees = 16;

        /// <summary>A tap this close sets it cleanly, before the Perfect scale.</summary>
        private const double PerfectSweetDegrees = 7;

        /// <summary>The chest comes with two picks, so one slip is forgiven.</summary>
        private const int Picks = 2;

        /// <summary>The chest bites after this long at tempo 1, whatever the picks.</summary>
        private const double TimeLimitSeconds = 9;

        private const double FullTurn = 360;

        /// <summary>Pilot mistakes: a tap on the wrong side of the lock, half a turn from the sweet spot.</summary>
        private const double MistakeTurns = 0.5;

        private readonly double[] _sweetSpots;
        private readonly double[] _pinSpeeds;
        private readonly bool[] _setPerfect;
        private double _advancedTo;

        public Lockpick(MinigameContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            _sweetSpots = new double[PinDegreesPerSecond.Length];
            _pinSpeeds = new double[PinDegreesPerSecond.Length];
            _setPerfect = new bool[PinDegreesPerSecond.Length];
            for (int i = 0; i < _sweetSpots.Length; i++)
            {
                _sweetSpots[i] = FullTurn * random.NextDouble();
                _pinSpeeds[i] = PinDegreesPerSecond[i] * context.Speed;
            }

            GoodDegrees = SweetDegrees * context.Timing.GoodScale;
            PerfectDegrees = Math.Min(GoodDegrees, PerfectSweetDegrees * context.Timing.PerfectScale);
            TimeLimit = PatternTuning.AtTempo(TimeLimitSeconds, context.Speed);
            PicksLeft = Picks;
        }

        public override string Verb => MinigameCatalog.Info(MinigameId.Lockpick).Verb;

        public override double Duration => TimeLimit;

        public double TimeLimit { get; }

        public double TimeLeft => Math.Max(0, TimeLimit - Elapsed);

        public int PinCount => _sweetSpots.Length;

        /// <summary>Pins set so far; also the pin the pick is working on.</summary>
        public int PinsSet { get; private set; }

        public int PicksLeft { get; private set; }

        /// <summary>Where each pin's sweet spot sits, in degrees.</summary>
        public IReadOnlyList<double> SweetSpots => _sweetSpots;

        /// <summary>How fast the pick sweeps for each pin, in degrees per second, at this tempo.</summary>
        public IReadOnlyList<double> PinSpeeds => _pinSpeeds;

        /// <summary>Where the pick points now, in degrees.</summary>
        public double PickAngle { get; private set; }

        /// <summary>How far either side of a sweet spot a tap still sets the pin, after the hero's profile.</summary>
        public double GoodDegrees { get; }

        /// <summary>How far either side of a sweet spot a tap sets the pin cleanly, after the hero's profile.</summary>
        public double PerfectDegrees { get; }

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            int mistakePin = plan.Mistake ? plan.Pick(PinCount) : -1;
            double time = 0;
            double angle = 0;
            double ready = PatternTuning.ReactionSeconds;
            double previous = double.NegativeInfinity;
            int pin = 0;
            int picks = Picks;
            while (pin < PinCount)
            {
                double speed = _pinSpeeds[pin];
                double turn = FullTurn / speed;
                // The pilot watches the pick come round and taps on the first crossing it can see coming.
                double crossing = time + Wrap(_sweetSpots[pin] - angle) / speed;
                while (crossing < ready) crossing += turn;
                if (pin == mistakePin)
                {
                    crossing += MistakeTurns * turn;
                    mistakePin = -1;
                }

                double tap = PlanBuilder.After(previous, crossing + plan.Jitter());
                if (tap >= TimeLimit) break;
                plan.Tap(tap);
                previous = tap + PatternTuning.TapHoldSeconds;

                angle = Wrap(angle + speed * (tap - time));
                time = tap;
                ready = tap + PatternTuning.ReactionSeconds;
                if (Distance(angle, _sweetSpots[pin]) <= GoodDegrees) pin++;
                else if (--picks == 0) break;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (PinsSet < PinCount) PickAngle = Wrap(PickAngle + _pinSpeeds[PinsSet] * (Elapsed - _advancedTo));
            _advancedTo = Elapsed;
            if (Elapsed < TimeLimit) return;
            Judge(MinigameResults.Failed(StrikeJudgement.Late, Score));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Press) return;
            double off = Distance(PickAngle, _sweetSpots[PinsSet]);
            if (off > GoodDegrees)
            {
                if (--PicksLeft > 0) return;
                Judge(MinigameResults.Failed(StrikeJudgement.Whiff, Score));
                Finish();
                return;
            }

            _setPerfect[PinsSet] = off <= PerfectDegrees;
            PinsSet++;
            if (PinsSet < PinCount) return;
            Judge(MinigameResults.Cleared(Array.TrueForAll(_setPerfect, p => p) ? StrikeJudgement.Perfect : StrikeJudgement.Good, Score));
            Finish();
        }

        private double Score => PinsSet / (double)PinCount;

        /// <summary>An angle folded into [0, 360).</summary>
        private static double Wrap(double degrees)
        {
            double wrapped = degrees % FullTurn;
            return wrapped < 0 ? wrapped + FullTurn : wrapped;
        }

        /// <summary>How far apart two angles are, the short way round.</summary>
        private static double Distance(double a, double b)
        {
            double apart = Wrap(a - b);
            return Math.Min(apart, FullTurn - apart);
        }
    }
}
