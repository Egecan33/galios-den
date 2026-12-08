using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>A shape to trace: its checkpoint dots in order, in action space.</summary>
    public sealed class Glyph
    {
        public Glyph(string name, int difficulty, params ActionPoint[] dots)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("A glyph needs a name.", nameof(name));
            if (dots == null || dots.Length < 2) throw new ArgumentException("A glyph needs at least two dots.", nameof(dots));
            Name = name;
            Difficulty = difficulty;
            Dots = dots;
            PathLength = PlanBuilder.PathLength(dots);
        }

        public string Name { get; }

        /// <summary>1 (a stroke or two) to <see cref="Glyphs.MaxDifficulty"/> (long, with sharp turns).</summary>
        public int Difficulty { get; }

        /// <summary>The checkpoints, in the order they must be passed. The first is where the finger goes down.</summary>
        public IReadOnlyList<ActionPoint> Dots { get; }

        /// <summary>Length of the straight path through every dot: what a finger has to draw.</summary>
        public double PathLength { get; }

        public override string ToString() => Name;
    }

    /// <summary>
    /// The glyph catalog shared by Sigil and the Rune Door. Dots stay inside
    /// x in [-0.6, 0.6] and y in [-0.4, 0.4], over the middle of the screen
    /// where a thumb reaches every corner, and consecutive dots sit far enough
    /// apart that the order of the trace matters.
    /// </summary>
    public static class Glyphs
    {
        public const double MaxX = 0.6;
        public const double MaxY = 0.4;
        public const int MaxDifficulty = 3;

        /// <summary>Every this many floors of depth, the hardest glyph on offer goes up a step.</summary>
        private const int DepthPerDifficulty = 4;

        /// <summary>Radius of the eight-dot circle; its chords stay wider than a dot's hit radius.</summary>
        private const double CircleRadius = 0.38;

        private const int CircleDots = 8;

        private static readonly Glyph[] Catalog =
        {
            new Glyph("Line", 1, P(-0.5, 0), P(0, 0), P(0.5, 0)),
            new Glyph("Chevron", 1, P(-0.45, -0.3), P(0, 0.3), P(0.45, -0.3)),
            new Glyph("Hook", 1, P(0.3, 0.35), P(0.3, -0.15), P(0.05, -0.35), P(-0.25, -0.2)),
            new Glyph("Zigzag", 2, P(-0.6, 0.2), P(-0.3, -0.2), P(0, 0.2), P(0.3, -0.2), P(0.6, 0.2)),
            new Glyph("Triangle", 2, P(0, 0.35), P(0.4, -0.3), P(-0.4, -0.3), P(0, 0.35)),
            new Glyph("Lightning", 3, P(0.15, 0.4), P(-0.2, 0.05), P(0.2, 0), P(-0.15, -0.4)),
            new Glyph("Circle", 3, Circle()),
        };

        public static IReadOnlyList<Glyph> All => Catalog;

        /// <summary>The hardest glyph difficulty on offer at a depth (or event floor).</summary>
        public static int DifficultyFor(int depth) => Math.Min(MaxDifficulty, 1 + (Math.Max(1, depth) - 1) / DepthPerDifficulty);

        /// <summary>A glyph for a Sigil at this depth: the top difficulty on offer or the one under it.</summary>
        public static Glyph Pick(IRandom random, int depth)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var pool = Pool(depth);
            return pool[random.Range(0, pool.Count - 1)];
        }

        /// <summary><paramref name="count"/> different glyphs, for the Rune Door's row.</summary>
        public static IReadOnlyList<Glyph> PickDistinct(IRandom random, int depth, int count)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (count < 1 || count > Catalog.Length) throw new ArgumentOutOfRangeException(nameof(count));
            var pool = Pool(depth);
            // Too few glyphs at this level: widen to easier ones, then to all.
            if (pool.Count < count) pool = Catalog.Where(g => g.Difficulty <= DifficultyFor(depth)).ToList();
            if (pool.Count < count) pool = Catalog.ToList();

            var picked = new List<Glyph>(count);
            for (int i = 0; i < count; i++)
            {
                int index = random.Range(0, pool.Count - 1);
                picked.Add(pool[index]);
                pool.RemoveAt(index);
            }

            return picked;
        }

        private static List<Glyph> Pool(int depth)
        {
            int top = DifficultyFor(depth);
            return Catalog.Where(g => g.Difficulty <= top && g.Difficulty >= top - 1).ToList();
        }

        private static ActionPoint P(double x, double y) => new ActionPoint(x, y);

        private static ActionPoint[] Circle()
        {
            // Clockwise from the top, the way most hands draw a circle.
            var dots = new ActionPoint[CircleDots];
            for (int i = 0; i < CircleDots; i++)
            {
                double angle = Math.PI / 2 - 2 * Math.PI * i / CircleDots;
                dots[i] = P(Math.Round(CircleRadius * Math.Cos(angle), 4), Math.Round(CircleRadius * Math.Sin(angle), 4));
            }

            return dots;
        }
    }
}
