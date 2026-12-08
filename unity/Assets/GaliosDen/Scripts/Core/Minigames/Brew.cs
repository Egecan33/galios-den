using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>
    /// Alchemist's Table: four flasks flash in a sequence of four to six,
    /// then the player taps them back in the same order. Tapping a wrong
    /// flask fizzles the brew at once; so does taking longer than 10 s. The
    /// whole sequence back within 0.7 s a flask is Perfect, otherwise Good.
    /// The score is the share of the sequence tapped back.
    /// <para>
    /// A flask never flashes twice in a row, so every flash reads as a new
    /// one. Taps during the flashes are ignored, as are taps between flasks.
    /// </para>
    /// </summary>
    public sealed class Brew : Challenge
    {
        public const int FlaskCount = 4;

        /// <summary>Flasks stand in a row this far apart, centred on the table.</summary>
        private const double FlaskSpacing = 0.4;

        private const double FlaskY = 0;

        /// <summary>A tap this close to a flask's centre taps it. Neighbours never overlap.</summary>
        private const double FlaskRadius = 0.18;

        /// <summary>DESIGN: four flashes, one more every four floors, at most six.</summary>
        private const int BaseLength = 4;

        private const int FloorsPerExtraFlash = 4;
        private const int MaxLength = 6;

        /// <summary>At tempo 1: a beat before the first flash, each flash's glow, and the dark gap after it.</summary>
        private const double LeadInSeconds = 0.6;

        private const double FlashSeconds = 0.45;
        private const double GapSeconds = 0.15;

        /// <summary>DESIGN: 10 s to tap the sequence back.</summary>
        private const double InputSeconds = 10;

        /// <summary>Tapping the sequence back within this long per flask is Perfect.</summary>
        private const double PerfectSecondsPerFlask = 0.7;

        private readonly int[] _sequence;
        private readonly double[] _flashTimes;

        public Brew(MinigameContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            int length = Math.Min(MaxLength, BaseLength + context.Floor / FloorsPerExtraFlash);
            _sequence = new int[length];
            _flashTimes = new double[length];
            FlashLength = PatternTuning.AtTempo(FlashSeconds, context.Speed);
            double gap = PatternTuning.AtTempo(GapSeconds, context.Speed);
            for (int i = 0; i < length; i++)
            {
                // Any flask but the one that just flashed.
                _sequence[i] = i == 0 ? random.Range(0, FlaskCount - 1) : (_sequence[i - 1] + random.Range(1, FlaskCount - 1)) % FlaskCount;
                _flashTimes[i] = LeadInSeconds + i * (FlashLength + gap);
            }

            InputOpensAt = _flashTimes[length - 1] + FlashLength;
            InputClosesAt = InputOpensAt + InputSeconds;
            PerfectBy = InputOpensAt + length * PerfectSecondsPerFlask;
        }

        public override string Verb => MinigameCatalog.Info(MinigameId.Brew).Verb;

        public override double Duration => InputClosesAt;

        /// <summary>The flasks to tap back, by index from the left.</summary>
        public IReadOnlyList<int> Sequence => _sequence;

        /// <summary>When each flash of the sequence starts glowing.</summary>
        public IReadOnlyList<double> FlashTimes => _flashTimes;

        /// <summary>How long each flash glows at this tempo.</summary>
        public double FlashLength { get; }

        public double InputOpensAt { get; }

        public double InputClosesAt { get; }

        /// <summary>Finishing the sequence by this time is Perfect.</summary>
        public double PerfectBy { get; }

        /// <summary>Flasks tapped back so far.</summary>
        public int Progress { get; private set; }

        public bool IsShowing => Elapsed < InputOpensAt;

        /// <summary>The flask glowing at <paramref name="time"/>, or null between flashes.</summary>
        public int? FlashingAt(double time)
        {
            for (int i = 0; i < _flashTimes.Length; i++)
            {
                if (time >= _flashTimes[i] && time < _flashTimes[i] + FlashLength) return _sequence[i];
            }

            return null;
        }

        /// <summary>Where a flask stands, in action space.</summary>
        public static ActionPoint FlaskPosition(int flask) =>
            new ActionPoint((flask - (FlaskCount - 1) / 2.0) * FlaskSpacing, FlaskY);

        /// <summary>The flask under a tap, or null when it lands between flasks.</summary>
        public static int? FlaskAt(double x, double y)
        {
            for (int flask = 0; flask < FlaskCount; flask++)
            {
                if (FlaskPosition(flask).DistanceTo(x, y) <= FlaskRadius) return flask;
            }

            return null;
        }

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            int wrongAt = plan.Mistake ? plan.Pick(_sequence.Length) : -1;
            // Each flask takes a moment to recall, then a tap.
            double perTap = PatternTuning.ReactionSeconds + 1 / skill.TapsPerSecond;
            double previous = double.NegativeInfinity;
            double at = InputOpensAt + PatternTuning.ReactionSeconds;
            for (int i = 0; i < _sequence.Length; i++)
            {
                // The memory slip: a neighbouring flask instead of the right one.
                int flask = i == wrongAt ? (_sequence[i] + 1) % FlaskCount : _sequence[i];
                var spot = FlaskPosition(flask);
                double tap = PlanBuilder.After(previous, at + plan.Jitter());
                plan.Tap(tap, spot.X + plan.Scatter(), spot.Y + plan.Scatter());
                previous = tap + PatternTuning.TapHoldSeconds;
                if (i == wrongAt) break;
                at = tap + perTap;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed < InputClosesAt) return;
            Judge(MinigameResults.Failed(StrikeJudgement.Late, Score));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Press || IsShowing) return;
            int? flask = FlaskAt(action.X, action.Y);
            if (!flask.HasValue) return;
            if (flask.Value != _sequence[Progress])
            {
                Judge(MinigameResults.Failed(StrikeJudgement.Whiff, Score));
                Finish();
                return;
            }

            Progress++;
            if (Progress < _sequence.Length) return;
            Judge(MinigameResults.Cleared(Elapsed <= PerfectBy ? StrikeJudgement.Perfect : StrikeJudgement.Good, Score));
            Finish();
        }

        private double Score => Progress / (double)_sequence.Length;
    }
}
