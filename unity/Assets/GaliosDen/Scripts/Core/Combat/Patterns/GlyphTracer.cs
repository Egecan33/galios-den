using System;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// Follows one finger through a glyph's dots. Shared by Sigil and the
    /// Rune Door so both read a trace the same way:
    /// <list type="bullet">
    /// <item>a press within the hit radius of the first dot starts the trace;</item>
    /// <item>a move whose path passes within the radius of the next dot reaches it,
    /// and one fast move can reach several dots in order;</item>
    /// <item>lifting the finger before the last dot throws the progress away.</item>
    /// </list>
    /// </summary>
    public sealed class GlyphTracer
    {
        private ActionPoint _finger;

        public GlyphTracer(Glyph glyph, double hitRadius)
        {
            if (hitRadius <= 0) throw new ArgumentOutOfRangeException(nameof(hitRadius));
            Glyph = glyph ?? throw new ArgumentNullException(nameof(glyph));
            HitRadius = hitRadius;
        }

        public Glyph Glyph { get; }

        /// <summary>How close the finger must pass to a dot, in action-space units.</summary>
        public double HitRadius { get; }

        /// <summary>Dots reached so far, from 0 to the glyph's dot count.</summary>
        public int DotsReached { get; private set; }

        /// <summary>A finger is down and has started on the first dot.</summary>
        public bool IsTracing { get; private set; }

        public bool IsComplete => DotsReached == Glyph.Dots.Count;

        /// <summary>Where the tracing finger is; null while not tracing.</summary>
        public ActionPoint? Finger => IsTracing ? _finger : (ActionPoint?)null;

        /// <summary>A finger goes down. Anywhere but the first dot it starts nothing.</summary>
        public void Press(double x, double y)
        {
            if (IsComplete) return;
            DotsReached = 0;
            IsTracing = Glyph.Dots[0].DistanceTo(x, y) <= HitRadius;
            if (!IsTracing) return;
            DotsReached = 1;
            _finger = new ActionPoint(x, y);
        }

        public void Move(double x, double y)
        {
            if (!IsTracing || IsComplete) return;
            var from = _finger;
            var to = new ActionPoint(x, y);
            double from01 = 0;
            while (!IsComplete && Reaches(from, to, Glyph.Dots[DotsReached], ref from01)) DotsReached++;
            _finger = to;
        }

        public void Release()
        {
            if (!IsComplete) DotsReached = 0;
            IsTracing = false;
        }

        /// <summary>
        /// Whether the stretch of the segment from <paramref name="from01"/> on
        /// passes within the hit radius of <paramref name="dot"/>. On a hit,
        /// <paramref name="from01"/> moves to the closest point, so the next dot
        /// is only looked for further along the same move.
        /// </summary>
        private bool Reaches(ActionPoint from, ActionPoint to, ActionPoint dot, ref double from01)
        {
            double dx = to.X - from.X;
            double dy = to.Y - from.Y;
            double lengthSquared = dx * dx + dy * dy;
            double t = lengthSquared <= 0 ? 0 : ((dot.X - from.X) * dx + (dot.Y - from.Y) * dy) / lengthSquared;
            t = Math.Max(from01, Math.Min(1, t));
            var closest = new ActionPoint(from.X + dx * t, from.Y + dy * t);
            if (closest.DistanceTo(dot) > HitRadius) return false;
            from01 = t;
            return true;
        }
    }
}
