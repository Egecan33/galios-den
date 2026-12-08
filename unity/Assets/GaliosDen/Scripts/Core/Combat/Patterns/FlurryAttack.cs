using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// MASH: the enemy rains blows and every press fills the guard meter. A
    /// full meter ends the flurry at once and parries it; at the bell, a
    /// mostly full guard still dodges the worst, and a weak one lets through
    /// the share it did not cover.
    /// </summary>
    public sealed class FlurryAttack : Challenge
    {
        /// <summary>DESIGN: 10 taps in 2.0 s, before the hero's mash scale.</summary>
        private const int BaseTaps = 10;

        private const double TimeLimitSeconds = 2.0;

        /// <summary>DESIGN: a meter at least 60% full still holds at the bell.</summary>
        private const double GoodMeter = 0.6;

        /// <summary>How many enemy jabs the view animates; they are decoration, the meter is the rule.</summary>
        private const int JabCount = 8;

        /// <summary>Pilots keep a steadier rhythm between taps than their reaction to the start.</summary>
        private const double MashJitterScale = 0.25;

        /// <summary>Pilots press the middle of the screen; any press counts.</summary>
        private const double ThumbY = -0.3;

        private readonly double[] _jabTimes = new double[JabCount];

        public FlurryAttack(PatternContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            Required = PatternTuning.MashTaps(BaseTaps, context.Timing.MashScale);
            TimeLimit = PatternTuning.ReactionAtTempo(TimeLimitSeconds, context.Speed);
            for (int i = 0; i < JabCount; i++) _jabTimes[i] = TimeLimit * (i + 0.5) / JabCount;
        }

        public override string Verb => PatternCatalog.Info(PatternId.Flurry).Verb;

        public override double Duration => TimeLimit;

        /// <summary>When the flurry ends if the meter never fills.</summary>
        public double TimeLimit { get; }

        /// <summary>Presses that fill the meter.</summary>
        public int Required { get; }

        public int Presses { get; private set; }

        /// <summary>0 to 1: how full the guard meter is.</summary>
        public double Meter => Math.Min(1, Presses / (double)Required);

        /// <summary>The meter level that still holds at the bell.</summary>
        public double GoodMeterLevel => GoodMeter;

        /// <summary>When the view should animate each enemy jab: evenly spaced through the flurry.</summary>
        public IReadOnlyList<double> JabTimes => _jabTimes;

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            // The mash mistake: the hand tires halfway and the meter stalls below the Good line.
            int taps = plan.Mistake ? Required / 2 : Required;
            double start = PatternTuning.ReactionSeconds + plan.Jitter();
            double previous = double.NegativeInfinity;
            for (int i = 0; i < taps; i++)
            {
                double at = PlanBuilder.After(previous, start + i / skill.TapsPerSecond + plan.Jitter(MashJitterScale));
                plan.Tap(at, 0, ThumbY);
                previous = at + PatternTuning.TapHoldSeconds;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed < TimeLimit) return;
            double meter = Meter;
            Judge(meter >= GoodMeter
                ? Outcomes.GradedDefense(StrikeJudgement.Good)
                : ChallengeVerdict.Failed(StrikeJudgement.Late, 1 - meter));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Press) return;
            Presses++;
            if (Presses < Required) return;
            Judge(Outcomes.GradedDefense(StrikeJudgement.Perfect));
            Finish();
        }
    }
}
