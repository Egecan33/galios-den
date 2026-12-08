using System;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>The fourteen enemy attack patterns; see unity/DESIGN.md.</summary>
    public enum PatternId
    {
        Strike,
        Heavy,
        Feint,
        Shadow,
        Twin,
        Charge,
        Sweep,
        Flurry,
        Grapple,
        Sigil,
        Chant,
        Volley,
        Bomb,
        WeakSpot,
    }

    /// <summary>What a pattern needs to know about the moment it is used in.</summary>
    public sealed class PatternContext
    {
        public PatternContext(double windupSeconds, double speed, TimingProfile timing, int depth)
        {
            if (windupSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(windupSeconds));
            if (speed <= 0) throw new ArgumentOutOfRangeException(nameof(speed));
            WindupSeconds = windupSeconds;
            Speed = speed;
            Timing = timing ?? throw new ArgumentNullException(nameof(timing));
            Depth = Math.Max(1, depth);
        }

        /// <summary>The enemy's windup for a plain Strike: depth scaling and its traits (scale, jitter) applied.</summary>
        public double WindupSeconds { get; }

        /// <summary>
        /// Tempo multiplier for every other duration in the pattern (bars,
        /// bolts, beats, time limits): depth, curses and Lullaby. Above 1 is faster.
        /// </summary>
        public double Speed { get; }

        public TimingProfile Timing { get; }

        public int Depth { get; }

        public static PatternContext Basic(double windupSeconds = 1.0) =>
            new PatternContext(windupSeconds, 1, TimingProfile.Default, 1);
    }

    /// <summary>Builds the runtime challenge for a pattern.</summary>
    public static class PatternFactory
    {
        public static Challenge Create(PatternId id, PatternContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));
            throw new NotImplementedException($"Pattern {id} is not built yet.");
        }
    }
}
