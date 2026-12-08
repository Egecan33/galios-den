using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    public enum ChantPhase
    {
        /// <summary>The enemy plays the rhythm, then a one-beat breath. Presses are ignored.</summary>
        Demo,

        /// <summary>"Your turn": the player taps the rhythm back.</summary>
        Response,
    }

    /// <summary>
    /// REPEAT: the enemy chants a short rhythm, then the player taps it back.
    /// The first tap anchors the answer, so only the rhythm is judged, not
    /// how quickly the player started; the error is the mean distance of
    /// every later tap from where the rhythm puts it.
    /// </summary>
    public sealed class ChantAttack : Challenge
    {
        private const int MinBeats = 3;
        private const int MaxBeats = 5;

        /// <summary>Every this many floors of depth, the longest chant on offer grows by a beat.</summary>
        private const int DepthPerExtraBeat = 5;

        /// <summary>The rhythm's unit at tempo 1; gaps between beats are half, one or one and a half units.</summary>
        private const double BeatUnitSeconds = 0.4;

        private static readonly double[] IntervalUnits = { 0.5, 1.0, 1.5 };

        /// <summary>A moment of silence before the first beat, so the player knows to listen.</summary>
        private const double LeadInSeconds = 0.4;

        /// <summary>DESIGN: the answer may take the rhythm's length plus this long, before the hero's extra time.</summary>
        private const double ResponseSlackSeconds = 1.5;

        /// <summary>DESIGN: a mean error up to 0.06 s is Perfect, up to 0.14 s Good, before the hero's window scales.</summary>
        private const double PerfectErrorSeconds = 0.06;

        private const double GoodErrorSeconds = 0.14;

        private readonly double[] _offsets;
        private readonly double[] _demoBeatTimes;
        private double _anchor;
        private double _errorSum;

        public ChantAttack(PatternContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            int longest = Math.Min(MaxBeats, MinBeats + context.Depth / DepthPerExtraBeat);
            int beats = random.Range(MinBeats, longest);
            BeatUnit = PatternTuning.AtTempo(BeatUnitSeconds, context.Speed);
            _offsets = new double[beats];
            _demoBeatTimes = new double[beats];
            for (int i = 0; i < beats; i++)
            {
                if (i > 0) _offsets[i] = _offsets[i - 1] + IntervalUnits[random.Range(0, IntervalUnits.Length - 1)] * BeatUnit;
                _demoBeatTimes[i] = LeadInSeconds + _offsets[i];
            }

            double length = _offsets[beats - 1];
            ResponseOpensAt = LeadInSeconds + length + BeatUnit;
            ResponseClosesAt = ResponseOpensAt + (length + ResponseSlackSeconds) * context.Timing.ExtraTimeScale;
            GoodError = GoodErrorSeconds * context.Timing.GoodScale;
            PerfectError = Math.Min(GoodError, PerfectErrorSeconds * context.Timing.PerfectScale);
        }

        public override string Verb => PatternCatalog.Info(PatternId.Chant).Verb;

        public override double Duration => ResponseClosesAt;

        public int BeatCount => _offsets.Length;

        /// <summary>Each beat's time after the first beat. The answer is judged against these, from the anchor tap.</summary>
        public IReadOnlyList<double> BeatOffsets => _offsets;

        /// <summary>When the enemy plays each beat of the demo.</summary>
        public IReadOnlyList<double> DemoBeatTimes => _demoBeatTimes;

        /// <summary>The rhythm's unit at this tempo; the breath after the demo is one unit.</summary>
        public double BeatUnit { get; }

        /// <summary>When the "your turn" cue shows and presses start to count.</summary>
        public double ResponseOpensAt { get; }

        /// <summary>When an unfinished answer fails.</summary>
        public double ResponseClosesAt { get; }

        public ChantPhase Phase => Elapsed < ResponseOpensAt ? ChantPhase.Demo : ChantPhase.Response;

        /// <summary>Presses that counted, the anchor included.</summary>
        public int Presses { get; private set; }

        /// <summary>When the anchor tap came; null before it.</summary>
        public double? AnchorAt => Presses > 0 ? _anchor : (double?)null;

        /// <summary>Mean error of the taps after the anchor so far, in seconds; 0 before there are any.</summary>
        public double MeanError => Presses > 1 ? _errorSum / (Presses - 1) : 0;

        /// <summary>The largest mean error that is still Perfect, after the hero's profile.</summary>
        public double PerfectError { get; }

        /// <summary>The largest mean error that is still Good, after the hero's profile.</summary>
        public double GoodError { get; }

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            // The rhythm mistake: one beat is dropped, so the answer runs out short.
            int dropped = plan.Mistake ? 1 + plan.Pick(BeatCount - 1) : -1;
            double anchor = ResponseOpensAt + PatternTuning.ReactionSeconds + plan.Jitter();
            plan.Tap(anchor);
            double previous = anchor + PatternTuning.TapHoldSeconds;
            for (int i = 1; i < BeatCount; i++)
            {
                if (i == dropped) continue;
                double at = PlanBuilder.After(previous, anchor + _offsets[i] + plan.Jitter());
                plan.Tap(at);
                previous = at + PatternTuning.TapHoldSeconds;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed < ResponseClosesAt) return;
            Judge(ChallengeVerdict.Failed(Presses > 0 ? StrikeJudgement.Whiff : StrikeJudgement.Late));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Press || Phase != ChantPhase.Response) return;
            if (Presses == 0) _anchor = Elapsed;
            else _errorSum += Math.Abs(Elapsed - (_anchor + _offsets[Presses]));
            Presses++;
            if (Presses < BeatCount) return;

            double error = MeanError;
            var judgement = error <= PerfectError ? StrikeJudgement.Perfect
                : error <= GoodError ? StrikeJudgement.Good
                : StrikeJudgement.Whiff;
            Judge(judgement.Lands() ? Outcomes.GradedDefense(judgement) : ChallengeVerdict.Failed(judgement));
            Finish();
        }
    }
}
