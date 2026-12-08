using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// TRACE: the enemy draws a spell; draw its glyph through the dots, in
    /// order, before it lands. Lifting the finger restarts the glyph, so the
    /// pattern rewards one calm stroke over a fast scribble. Short glyphs are
    /// quick spells: the time scales with the glyph's length, up to 2.8 s.
    /// </summary>
    public sealed class SigilAttack : Challenge
    {
        /// <summary>DESIGN: the spell lands after 2.8 s. That is the cap: the longest glyphs get all of it.</summary>
        private const double TimeLimitSeconds = 2.8;

        /// <summary>
        /// Shorter glyphs land sooner: this much time to read the glyph, plus
        /// <see cref="CastSecondsPerUnit"/> for every unit of its path, so a slip costs
        /// as much on a straight line as on a circle.
        /// </summary>
        private const double CastLeadSeconds = 1.0;

        private const double CastSecondsPerUnit = 0.8;

        /// <summary>How close a trace must pass to each dot, before the hero's trace radius scale.</summary>
        private const double BaseHitRadius = 0.17;

        /// <summary>DESIGN: done with 40% of the time left is Perfect.</summary>
        private const double PerfectTimeLeftShare = 0.4;

        /// <summary>DESIGN: a spell that lands takes 1.2x.</summary>
        private const double LateScale = 1.2;

        /// <summary>Pilot mistakes: the finger skips off the glass somewhere in this stretch of the glyph...</summary>
        private const double SkipFromShare = 0.35;

        private const double SkipToShare = 0.8;

        /// <summary>
        /// ...and the player only notices when the stroke ends with nothing lit:
        /// one reaction to see the glyph fizzle, one to find its first dot again.
        /// </summary>
        private const int NoticeReactions = 2;

        private readonly GlyphTracer _tracer;

        public SigilAttack(PatternContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));
            Glyph = Glyphs.Pick(random, context.Depth);
            _tracer = new GlyphTracer(Glyph, BaseHitRadius * context.Timing.TraceRadiusScale);
            double castSeconds = Math.Min(TimeLimitSeconds, CastLeadSeconds + CastSecondsPerUnit * Glyph.PathLength);
            TimeLimit = PatternTuning.ReactionAtTempo(castSeconds, context.Speed) * context.Timing.ExtraTimeScale;
        }

        public override string Verb => PatternCatalog.Info(PatternId.Sigil).Verb;

        public override double Duration => TimeLimit;

        public Glyph Glyph { get; }

        /// <summary>When the spell lands.</summary>
        public double TimeLimit { get; }

        /// <summary>Finishing the glyph by this time is Perfect.</summary>
        public double PerfectBy => TimeLimit * (1 - PerfectTimeLeftShare);

        public double TimeLeft => Math.Max(0, TimeLimit - Elapsed);

        /// <summary>How close the finger must pass to a dot, after the hero's profile.</summary>
        public double HitRadius => _tracer.HitRadius;

        /// <summary>Dots lit so far; the next one to reach is <c>Glyph.Dots[DotsReached]</c>.</summary>
        public int DotsReached => _tracer.DotsReached;

        public bool IsTracing => _tracer.IsTracing;

        /// <summary>Where the tracing finger is, for the ink trail; null while not tracing.</summary>
        public ActionPoint? Finger => _tracer.Finger;

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double at = PatternTuning.ReactionSeconds + plan.Jitter();
            var first = Glyph.Dots[0];
            var last = Glyph.Dots[Glyph.Dots.Count - 1];
            if (plan.Mistake)
            {
                // The finger skips off the glass mid-stroke, which resets the glyph. The
                // player finishes the stroke unaware, sees nothing light up, moves back
                // to the first dot and starts over.
                double skip = plan.Uniform(SkipFromShare, SkipToShare);
                double skipAt = plan.Trace(at, Glyph.Dots, plan.TracePace, skip);
                plan.Add(skipAt, PlayerAction.Release());
                double strokeEnds = plan.TraceSpan(skipAt + PatternTuning.MinActionGapSeconds, Glyph.Dots, plan.TracePace, skip, 1);
                plan.Add(strokeEnds + PatternTuning.TapHoldSeconds, PlayerAction.Release(last.X, last.Y));
                at = strokeEnds + PatternTuning.TapHoldSeconds + NoticeReactions * PatternTuning.ReactionSeconds + plan.Jitter()
                    + last.DistanceTo(first) / plan.DragPace;
            }

            double done = plan.Trace(at, Glyph.Dots, plan.TracePace);
            plan.Add(done + PatternTuning.TapHoldSeconds, PlayerAction.Release(last.X, last.Y));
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
            switch (action.Kind)
            {
                case ActionKind.Press:
                    _tracer.Press(action.X, action.Y);
                    break;
                case ActionKind.Move:
                    _tracer.Move(action.X, action.Y);
                    break;
                case ActionKind.Release:
                    _tracer.Release();
                    break;
                default:
                    return;
            }

            if (!_tracer.IsComplete) return;
            Judge(Outcomes.GradedDefense(Elapsed <= PerfectBy ? StrikeJudgement.Perfect : StrikeJudgement.Good));
            Finish();
        }
    }
}
