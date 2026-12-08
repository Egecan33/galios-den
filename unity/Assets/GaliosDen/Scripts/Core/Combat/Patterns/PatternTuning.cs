using System;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// Numbers shared by every challenge, patterns and minigames alike, and by
    /// the pilots that play their planned solutions. A number that belongs to
    /// one challenge sits at the top of that challenge's class instead.
    /// </summary>
    public static class PatternTuning
    {
        /// <summary>
        /// The floor under every duration the player has to react to (a ring, a
        /// bolt marker, a spot, a rat): below it a challenge stops being fair,
        /// however fast the tempo gets. It is the swing floor, so rings and the
        /// other patterns agree on what "too fast" means.
        /// </summary>
        public const double MinReactionSeconds = Balance.MinSwingSeconds;

        /// <summary>DESIGN: a dodge swipe within ±0.10 s of the impact is Perfect, before the hero's Perfect scale.</summary>
        public const double DodgePerfectSeconds = 0.10;

        /// <summary>DESIGN: a dodge swipe counts from 0.30 s before the impact to 0.15 s after, before the hero's dodge scale.</summary>
        public const double DodgeEarlySeconds = 0.30;

        public const double DodgeLateSeconds = 0.15;

        /// <summary>How long a pilot takes to start answering a cue it has just seen.</summary>
        public const double ReactionSeconds = 0.2;

        /// <summary>How long a pilot's finger rests on the glass for a plain tap.</summary>
        public const double TapHoldSeconds = 0.04;

        /// <summary>The shortest gap between two actions of one hand, so noise never reorders a plan.</summary>
        public const double MinActionGapSeconds = 0.02;

        /// <summary>Seconds between finger samples on a drag or a trace: about what a touch screen reports.</summary>
        public const double MoveSampleSeconds = 1.0 / 60;

        /// <summary>
        /// How far a pilot's finger draws per second, per tap per second it can
        /// mash. One number stands for hand speed, so a quick masher also traces
        /// quickly and a slow one runs out of time on a long glyph.
        /// </summary>
        public const double TraceUnitsPerTap = 0.2;

        /// <summary>As <see cref="TraceUnitsPerTap"/> for dragging the hero between lanes, which needs no care.</summary>
        public const double DragUnitsPerTap = 0.6;

        /// <summary>A ring the player cannot see any more is timed by feel, so a pilot's timing error grows.</summary>
        public const double HiddenRingNoiseScale = 1.3;

        /// <summary>
        /// A parry has to meet the blow at its instant, and players misjudge the
        /// instant of a one-off closing ring far more than when to leave its path
        /// or where the next beat of a steady rhythm falls. A pilot's parry taps
        /// carry this much more timing error; at 2 the Human pilot's spread
        /// (about 90 ms) matches the ±130 ms of the first edition's TimingPilot.
        /// </summary>
        public const double ParryNoiseScale = 2.0;

        /// <summary>A swipe costs the hand about as long as two taps: down, travel, up.</summary>
        public const double TapsPerSwipe = 2.0;

        /// <summary>How long a finger is down before it travels far enough to count as a swipe.</summary>
        public const double SwipeLeadSeconds = 0.06;

        /// <summary>Pilots swipe and tap from the lower middle of the screen, where a thumb rests.</summary>
        public const double ThumbY = -0.3;

        /// <summary>How close a trace must pass to each glyph dot (Sigil, Rune Door), before the hero's trace radius scale.</summary>
        public const double GlyphHitRadius = 0.17;

        /// <summary>
        /// The windows for swiping away from a ring attack: wider than a parry,
        /// so a dodge is the safe answer. DESIGN: -0.30 to +0.15 s around the
        /// impact (times the hero's dodge scale), Perfect within ±0.10 s (times the Perfect scale).
        /// </summary>
        public static TimingWindows DodgeWindows(TimingProfile timing)
        {
            if (timing == null) throw new ArgumentNullException(nameof(timing));
            return new TimingWindows(DodgePerfectSeconds * timing.PerfectScale, DodgeEarlySeconds * timing.DodgeScale, DodgeLateSeconds * timing.DodgeScale);
        }

        /// <summary>A pilot's aim scatter, in action-space units, per second of its timing noise.</summary>
        public const double AimScatterPerNoise = 1.0;

        /// <summary>A base duration at the given tempo. Above 1 is faster.</summary>
        public static double AtTempo(double baseSeconds, double speed) => baseSeconds / speed;

        /// <summary>A base duration the player must react within, at the given tempo but never under <see cref="MinReactionSeconds"/>.</summary>
        public static double ReactionAtTempo(double baseSeconds, double speed) =>
            Math.Max(MinReactionSeconds, baseSeconds / speed);

        /// <summary>How many taps a mash challenge asks for: the base count scaled by the hero's mash scale, rounded half up, never fewer than one.</summary>
        public static int MashTaps(int baseTaps, double mashScale) =>
            Math.Max(1, (int)Math.Round(baseTaps * mashScale, MidpointRounding.AwayFromZero));
    }
}
