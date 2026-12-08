using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// Collects a pilot's planned actions for one challenge. It owns the
    /// pilot's dice, so every challenge rolls its mistake and its noise the
    /// same way, and it hands the plan back sorted by time, which is how the
    /// autopilot, the simulator and the tests replay it.
    /// </summary>
    internal sealed class PlanBuilder
    {
        private readonly List<ScheduledAction> _actions = new List<ScheduledAction>();
        private readonly IRandom _random;

        public PlanBuilder(PilotSkill skill, IRandom random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Skill = skill;
            // Rolled first and once, so a plan makes at most one mistake and a
            // flawless pilot never touches the dice at all.
            Mistake = skill.MistakeChance > 0 && random.NextDouble() < skill.MistakeChance;
        }

        public PilotSkill Skill { get; }

        /// <summary>This plan contains the pilot's one mistake.</summary>
        public bool Mistake { get; }

        /// <summary>How fast this pilot's finger draws a glyph, in units per second.</summary>
        public double TracePace => PatternTuning.TraceUnitsPerTap * Skill.TapsPerSecond;

        /// <summary>How fast this pilot drags the hero, in units per second.</summary>
        public double DragPace => PatternTuning.DragUnitsPerTap * Skill.TapsPerSecond;

        /// <summary>The pilot's timing error for one action, in seconds.</summary>
        public double Jitter(double scale = 1) => Challenge.Noise(_random, Skill.TimingNoise * scale);

        /// <summary>The pilot's aim error along one axis, in action-space units.</summary>
        public double Scatter() => Challenge.Noise(_random, Skill.TimingNoise * PatternTuning.AimScatterPerNoise);

        /// <summary>A uniform pick in [0, count): which beat, ring or glyph the mistake lands on.</summary>
        public int Pick(int count) => _random.Range(0, count - 1);

        public double Uniform(double min, double max) => min + (max - min) * _random.NextDouble();

        /// <summary>A planned time that never comes before the previous action of the same hand.</summary>
        public static double After(double previous, double planned) =>
            Math.Max(previous + PatternTuning.MinActionGapSeconds, planned);

        public void Add(double at, PlayerAction action) => _actions.Add(new ScheduledAction(Math.Max(0, at), action));

        public void Tap(double at, double x = 0, double y = 0)
        {
            Add(at, PlayerAction.Press(x, y));
            Add(Math.Max(0, at) + PatternTuning.TapHoldSeconds, PlayerAction.Release(x, y));
        }

        public void Tap(double at, ActionPoint point) => Tap(at, point.X, point.Y);

        /// <summary>A whole swipe gesture whose swipe registers at <paramref name="at"/>: the finger goes down a moment before and lifts after.</summary>
        public void Swipe(double at, SwipeDirection direction, double x = 0, double y = PatternTuning.ThumbY)
        {
            Add(at - PatternTuning.SwipeLeadSeconds, PlayerAction.Press(x, y));
            Add(at, PlayerAction.Swipe(direction, x, y));
            Add(Math.Max(0, at) + PatternTuning.TapHoldSeconds, PlayerAction.Release(x, y));
        }

        /// <summary>
        /// A fresh roll of the pilot's mistake chance, for challenges where every
        /// swipe can go the wrong way (slash chains and staggers), unlike the
        /// once-per-plan <see cref="Mistake"/>.
        /// </summary>
        public bool Slips() => Skill.MistakeChance > 0 && _random.NextDouble() < Skill.MistakeChance;

        /// <summary>Swipes this pilot can make per second.</summary>
        public double SwipesPerSecond => Skill.TapsPerSecond / PatternTuning.TapsPerSwipe;

        /// <summary>
        /// Slides a finger that is already down from one point to another at
        /// <paramref name="pace"/> units per second, sampled like a touch screen.
        /// The last sample is exactly <paramref name="to"/>. Returns the arrival time.
        /// </summary>
        public double Slide(double at, ActionPoint from, ActionPoint to, double pace)
        {
            if (pace <= 0) throw new ArgumentOutOfRangeException(nameof(pace));
            double distance = from.DistanceTo(to);
            if (distance <= 0) return at;
            double seconds = distance / pace;
            int samples = Math.Max(1, (int)Math.Ceiling(seconds / PatternTuning.MoveSampleSeconds));
            for (int i = 1; i <= samples; i++)
            {
                var point = ActionPoint.Lerp(from, to, i / (double)samples);
                Add(at + seconds * i / samples, PlayerAction.Move(point.X, point.Y));
            }

            return at + seconds;
        }

        /// <summary>
        /// Presses on the first point of <paramref name="path"/> and slides through
        /// the rest, stopping after <paramref name="fraction"/> of its length. The
        /// finger stays down; the caller decides when it lifts. Returns when it stops.
        /// </summary>
        public double Trace(double at, IReadOnlyList<ActionPoint> path, double pace, double fraction = 1) =>
            TraceSpan(at, path, pace, 0, fraction);

        /// <summary>
        /// Like <see cref="Trace"/>, but for the stretch of <paramref name="path"/>
        /// between two fractions of its length: the finger presses where the stretch
        /// starts, which is how a pilot puts its finger back down mid-stroke.
        /// </summary>
        public double TraceSpan(double at, IReadOnlyList<ActionPoint> path, double pace, double from, double to)
        {
            if (path == null || path.Count == 0) throw new ArgumentException("A trace needs at least one point.", nameof(path));
            double length = PathLength(path);
            double start = length * Clamp01(from);
            double end = length * Clamp01(to);
            var first = PointAlong(path, start);
            Add(at, PlayerAction.Press(first.X, first.Y));
            double time = Math.Max(0, at);
            double walked = 0;
            for (int i = 1; i < path.Count; i++)
            {
                double segment = path[i - 1].DistanceTo(path[i]);
                double segmentStart = walked;
                walked += segment;
                if (segment <= 0 || walked <= start || segmentStart >= end) continue;
                var a = ActionPoint.Lerp(path[i - 1], path[i], (Math.Max(start, segmentStart) - segmentStart) / segment);
                var b = ActionPoint.Lerp(path[i - 1], path[i], (Math.Min(end, walked) - segmentStart) / segment);
                time = Slide(time, a, b, pace);
            }

            return time;
        }

        public static double PathLength(IReadOnlyList<ActionPoint> path)
        {
            double length = 0;
            for (int i = 1; i < path.Count; i++) length += path[i - 1].DistanceTo(path[i]);
            return length;
        }

        /// <summary>The point <paramref name="distance"/> units along <paramref name="path"/>, held at its ends.</summary>
        private static ActionPoint PointAlong(IReadOnlyList<ActionPoint> path, double distance)
        {
            for (int i = 1; i < path.Count; i++)
            {
                double segment = path[i - 1].DistanceTo(path[i]);
                if (segment > 0 && distance <= segment) return ActionPoint.Lerp(path[i - 1], path[i], Math.Max(0, distance) / segment);
                distance -= segment;
            }

            return path[path.Count - 1];
        }

        private static double Clamp01(double value) => Math.Max(0, Math.Min(1, value));

        /// <summary>The plan in time order; actions planned for the same moment keep the order they were added in.</summary>
        public IReadOnlyList<ScheduledAction> Build() => _actions.OrderBy(a => a.At).ToList();
    }
}
