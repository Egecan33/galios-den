using System;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// A point in action space (x and y from -1 to 1), where challenges place
    /// glyph dots, flasks, holes and bombs. Core has no engine vector type,
    /// and views map these straight onto the screen.
    /// </summary>
    public readonly struct ActionPoint : IEquatable<ActionPoint>
    {
        public ActionPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public double X { get; }

        public double Y { get; }

        public double DistanceTo(ActionPoint other) => DistanceTo(other.X, other.Y);

        public double DistanceTo(double x, double y)
        {
            double dx = X - x;
            double dy = Y - y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>The point <paramref name="t"/> of the way from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public static ActionPoint Lerp(ActionPoint a, ActionPoint b, double t) =>
            new ActionPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        public bool Equals(ActionPoint other) => X.Equals(other.X) && Y.Equals(other.Y);

        public override bool Equals(object obj) => obj is ActionPoint other && Equals(other);

        public override int GetHashCode() => (X.GetHashCode() * 397) ^ Y.GetHashCode();

        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }
}
