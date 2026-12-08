using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>
    /// Forge Anvil: after two count-in beats, hammer on each of eight beats.
    /// A Perfect strike scores 1, a Good one 0.5, and a strike off the beat
    /// or a beat let pass scores nothing. 7 points or more is Perfect, 4 or
    /// more is Good; the score is the points out of eight.
    /// <para>
    /// A strike counts for the nearest beat not yet struck, and beats it
    /// skips are lost, as in the slash chain, so hammering wildly ruins
    /// beats instead of catching them. Strikes during the count-in are the
    /// player finding the tempo and are ignored.
    /// </para>
    /// </summary>
    public sealed class Temper : Challenge
    {
        private const int Beats = 8;
        private const int CountInBeats = 2;

        /// <summary>DESIGN: a beat every 0.55 s at tempo 1, after a short breath.</summary>
        private const double BeatSeconds = 0.55;

        private const double LeadInSeconds = 0.5;

        /// <summary>±0.07 s is Perfect and ±0.15 s Good, before the hero's window scales.</summary>
        private const double PerfectSeconds = 0.07;

        private const double GoodSeconds = 0.15;

        private const double PerfectPoints = 1;
        private const double GoodPoints = 0.5;

        /// <summary>Points for a Perfect and a Good tempering.</summary>
        private const double PerfectTotal = 7;

        private const double GoodTotal = 4;

        /// <summary>Pilot mistakes: the pilot loses the count within this many beats, well short of a Good, and stops.</summary>
        private const int LostCountWithin = 3;

        private readonly double[] _beatTimes = new double[Beats];
        private readonly double[] _countInTimes = new double[CountInBeats];
        private readonly StrikeJudgement?[] _results = new StrikeJudgement?[Beats];
        private int _next;

        /// <summary>The anvil keeps a steady beat, so nothing is rolled.</summary>
        public Temper(MinigameContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            Interval = PatternTuning.AtTempo(BeatSeconds, context.Speed);
            for (int i = 0; i < CountInBeats; i++) _countInTimes[i] = LeadInSeconds + i * Interval;
            for (int i = 0; i < Beats; i++) _beatTimes[i] = LeadInSeconds + (CountInBeats + i) * Interval;
            double good = GoodSeconds * context.Timing.GoodScale;
            Windows = new TimingWindows(PerfectSeconds * context.Timing.PerfectScale, good, good);
        }

        public override string Verb => MinigameCatalog.Info(MinigameId.Temper).Verb;

        public override double Duration => _beatTimes[Beats - 1] + Windows.GoodLate;

        /// <summary>Seconds between beats at this tempo.</summary>
        public double Interval { get; }

        /// <summary>The two beats that set the tempo; nothing is scored on them.</summary>
        public IReadOnlyList<double> CountInTimes => _countInTimes;

        /// <summary>The eight beats to hammer on.</summary>
        public IReadOnlyList<double> BeatTimes => _beatTimes;

        /// <summary>How each beat went; null for beats still coming.</summary>
        public IReadOnlyList<StrikeJudgement?> Results => _results;

        public TimingWindows Windows { get; }

        /// <summary>Points so far: 1 a Perfect strike, 0.5 a Good one.</summary>
        public double Points => _results.Sum(r => r == StrikeJudgement.Perfect ? PerfectPoints : r == StrikeJudgement.Good ? GoodPoints : 0);

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            // The anvil mistake: the pilot loses the count early and stops hammering.
            int stopAt = plan.Mistake ? plan.Pick(LostCountWithin) : Beats;
            double previous = double.NegativeInfinity;
            for (int i = 0; i < stopAt; i++)
            {
                double at = PlanBuilder.After(previous, _beatTimes[i] + plan.Jitter());
                plan.Tap(at);
                previous = at + PatternTuning.TapHoldSeconds;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            while (_next < Beats && Elapsed - _beatTimes[_next] > Windows.GoodLate) Settle(_next, StrikeJudgement.Whiff);
            if (_next == Beats) End();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Press || Elapsed < _beatTimes[0] - Windows.GoodEarly) return;
            int beat = NearestPending();
            while (_next < beat) Settle(_next, StrikeJudgement.Whiff);
            var judgement = Windows.Judge(Elapsed - _beatTimes[beat]);
            Settle(beat, judgement.Lands() ? judgement : StrikeJudgement.Whiff);
            if (_next == Beats) End();
        }

        private int NearestPending()
        {
            int nearest = _next;
            for (int i = _next + 1; i < Beats; i++)
            {
                if (Math.Abs(Elapsed - _beatTimes[i]) < Math.Abs(Elapsed - _beatTimes[nearest])) nearest = i;
            }

            return nearest;
        }

        private void Settle(int beat, StrikeJudgement judgement)
        {
            _results[beat] = judgement;
            _next = beat + 1;
        }

        private void End()
        {
            double points = Points;
            double score = points / Beats;
            if (points >= PerfectTotal) Judge(MinigameResults.Cleared(StrikeJudgement.Perfect, score));
            else if (points >= GoodTotal) Judge(MinigameResults.Cleared(StrikeJudgement.Good, score));
            else Judge(MinigameResults.Failed(StrikeJudgement.Late, score));
            Finish();
        }
    }
}
