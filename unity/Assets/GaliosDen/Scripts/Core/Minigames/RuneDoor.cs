using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>
    /// Rune Door: three different runes glow one after another; trace each
    /// through its dots, in order, before it fades (4 s each). Lifting the
    /// finger restarts the rune, as on a Sigil. Every rune done with 40% of
    /// its time left is Perfect, all three done is Good, and a rune that
    /// fades keeps the door shut. The score is the share of runes traced.
    /// </summary>
    public sealed class RuneDoor : Challenge
    {
        private const int RuneCount = 3;

        /// <summary>DESIGN: 4 s per rune at tempo 1, before Bookworm's extra time.</summary>
        private const double RuneSeconds = 4;

        /// <summary>As the Sigil: a rune done with this share of its time left is Perfect.</summary>
        private const double PerfectTimeLeftShare = 0.4;

        private readonly Glyph[] _runes;
        private readonly GlyphTracer[] _tracers;
        private readonly bool[] _perfect;

        public RuneDoor(MinigameContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            _runes = Glyphs.PickDistinct(random, context.Floor, RuneCount).ToArray();
            double radius = PatternTuning.GlyphHitRadius * context.Timing.TraceRadiusScale;
            _tracers = _runes.Select(rune => new GlyphTracer(rune, radius)).ToArray();
            _perfect = new bool[RuneCount];
            RuneTime = PatternTuning.ReactionAtTempo(RuneSeconds, context.Speed) * context.Timing.ExtraTimeScale;
        }

        public override string Verb => MinigameCatalog.Info(MinigameId.RuneDoor).Verb;

        /// <summary>The longest the door can take: every rune to the last moment.</summary>
        public override double Duration => RuneCount * RuneTime;

        /// <summary>The three runes, in the order they glow.</summary>
        public IReadOnlyList<Glyph> Runes => _runes;

        /// <summary>The rune being traced, from 0; equals the rune count once the door opens.</summary>
        public int CurrentRune { get; private set; }

        /// <summary>When the current rune started to glow.</summary>
        public double RuneStartedAt { get; private set; }

        /// <summary>How long each rune glows, after the hero's extra time.</summary>
        public double RuneTime { get; }

        public double RuneTimeLeft => Math.Max(0, RuneStartedAt + RuneTime - Elapsed);

        /// <summary>Dots of the current rune lit so far, for the view.</summary>
        public int DotsReached => CurrentRune < RuneCount ? _tracers[CurrentRune].DotsReached : 0;

        public double HitRadius => _tracers[0].HitRadius;

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            int stallRune = plan.Mistake ? plan.Pick(RuneCount) : -1;
            double runeStart = 0;
            double previous = double.NegativeInfinity;
            for (int i = 0; i < RuneCount; i++)
            {
                var dots = _runes[i].Dots;
                var last = dots[dots.Count - 1];
                double at = PlanBuilder.After(previous, runeStart + PatternTuning.ReactionSeconds + plan.Jitter());
                if (i == stallRune)
                {
                    // The door mistake: the pilot lifts a dot short, loses its place
                    // and stalls until the rune fades.
                    var shortOfLast = dots.Take(dots.Count - 1).ToList();
                    double lifted = plan.Trace(at, shortOfLast, plan.TracePace);
                    plan.Add(lifted + PatternTuning.TapHoldSeconds, PlayerAction.Release(shortOfLast.Last().X, shortOfLast.Last().Y));
                    break;
                }

                double done = plan.Trace(at, dots, plan.TracePace);
                previous = done + PatternTuning.TapHoldSeconds;
                plan.Add(previous, PlayerAction.Release(last.X, last.Y));
                // The next rune glows as this one completes, a little before the stroke ends.
                runeStart = done;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed - RuneStartedAt < RuneTime) return;
            Judge(MinigameResults.Failed(StrikeJudgement.Late, Score));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            var tracer = _tracers[CurrentRune];
            switch (action.Kind)
            {
                case ActionKind.Press:
                    tracer.Press(action.X, action.Y);
                    break;
                case ActionKind.Move:
                    tracer.Move(action.X, action.Y);
                    break;
                case ActionKind.Release:
                    tracer.Release();
                    break;
                default:
                    return;
            }

            if (!tracer.IsComplete) return;
            _perfect[CurrentRune] = Elapsed - RuneStartedAt <= RuneTime * (1 - PerfectTimeLeftShare);
            CurrentRune++;
            RuneStartedAt = Elapsed;
            if (CurrentRune < RuneCount) return;
            Judge(MinigameResults.Cleared(_perfect.All(p => p) ? StrikeJudgement.Perfect : StrikeJudgement.Good, Score));
            Finish();
        }

        private double Score => CurrentRune / (double)RuneCount;
    }
}
