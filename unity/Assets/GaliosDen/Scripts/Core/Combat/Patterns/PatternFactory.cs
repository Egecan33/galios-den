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

    /// <summary>
    /// Builds the runtime challenges of a fight. All of a challenge's chance
    /// is drawn from <c>random</c> here, at creation, so its timeline is fixed
    /// before the first frame and its <see cref="Challenge.PlanSolution"/> can be computed up front.
    /// </summary>
    public static class PatternFactory
    {
        /// <summary>An enemy attack, or the Weak Spot the hero's turn may show instead of the slash chain.</summary>
        public static Challenge Create(PatternId id, PatternContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));
            switch (id)
            {
                case PatternId.Strike:
                case PatternId.Heavy:
                case PatternId.Feint:
                case PatternId.Shadow:
                case PatternId.Twin:
                    return new RingStrike(id, context, random);
                case PatternId.Charge: return new ChargeAttack(context);
                case PatternId.Sweep: return new SweepAttack(context, random);
                case PatternId.Flurry: return new FlurryAttack(context);
                case PatternId.Grapple: return new GrappleAttack(context);
                case PatternId.Sigil: return new SigilAttack(context, random);
                case PatternId.Chant: return new ChantAttack(context, random);
                case PatternId.Volley: return new VolleyAttack(context, random);
                case PatternId.Bomb: return new BombAttack(context, random);
                case PatternId.WeakSpot: return new WeakSpotAttack(context, random);
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        /// <summary>The hero's turn: a slash chain in the hero's style (<see cref="AttackChainStyle.Standard"/>, Light or Heavy).</summary>
        public static AttackChain CreateAttackChain(AttackChainStyle style, PatternContext context, IRandom random) =>
            new AttackChain(style, context, random);

        /// <summary>The stagger after a fully parried combo; <paramref name="allPerfect"/> when every parry was Perfect.</summary>
        public static Stagger CreateStagger(bool allPerfect, PatternContext context, IRandom random) =>
            new Stagger(allPerfect, context, random);
    }
}
