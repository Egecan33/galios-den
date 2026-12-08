using System;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// The Perfect and Good windows around one impact, already scaled by the
    /// hero's <see cref="TimingProfile"/>. The early and late sides differ
    /// because players press early far more often than late. Views read the
    /// edges to draw the zones; challenges call <see cref="Judge"/>.
    /// </summary>
    public readonly struct TimingWindows
    {
        public TimingWindows(double perfect, double goodEarly, double goodLate)
        {
            if (perfect < 0) throw new ArgumentOutOfRangeException(nameof(perfect));
            if (goodEarly < 0) throw new ArgumentOutOfRangeException(nameof(goodEarly));
            if (goodLate < 0) throw new ArgumentOutOfRangeException(nameof(goodLate));
            GoodEarly = goodEarly;
            GoodLate = goodLate;
            // Stacked Perfect bonuses (Duelist, Eagle Eye, Old Soul) must never reach
            // past the Good window, or a press could be Perfect where Good would miss.
            PerfectEarly = Math.Min(perfect, goodEarly);
            PerfectLate = Math.Min(perfect, goodLate);
        }

        /// <summary>Seconds before the impact that still count as Perfect.</summary>
        public double PerfectEarly { get; }

        /// <summary>Seconds after the impact that still count as Perfect.</summary>
        public double PerfectLate { get; }

        /// <summary>Seconds before the impact that still count as Good; earlier is a Whiff.</summary>
        public double GoodEarly { get; }

        /// <summary>Seconds after the impact that still count as Good; later is Late.</summary>
        public double GoodLate { get; }

        /// <summary>
        /// The ring windows from <see cref="Balance"/>, scaled by the profile and
        /// by a pattern's own leniency (Charge is judged at 1.2x).
        /// </summary>
        public static TimingWindows ForRing(TimingProfile timing, double leniency = 1) =>
            Scaled(timing, Balance.PerfectWindow * leniency, Balance.GoodEarlyWindow * leniency, Balance.GoodLateWindow * leniency);

        /// <summary>Windows from a pattern's base numbers, scaled by the profile.</summary>
        public static TimingWindows Scaled(TimingProfile timing, double perfect, double goodEarly, double goodLate)
        {
            if (timing == null) throw new ArgumentNullException(nameof(timing));
            return new TimingWindows(perfect * timing.PerfectScale, goodEarly * timing.GoodScale, goodLate * timing.GoodScale);
        }

        /// <param name="delta">Input time minus impact time, in seconds. Negative is early.</param>
        public StrikeJudgement Judge(double delta)
        {
            if (delta < -GoodEarly) return StrikeJudgement.Whiff;
            if (delta > GoodLate) return StrikeJudgement.Late;
            if (delta >= -PerfectEarly && delta <= PerfectLate) return StrikeJudgement.Perfect;
            return StrikeJudgement.Good;
        }

        public override string ToString() =>
            $"perfect -{PerfectEarly:0.###}/+{PerfectLate:0.###}, good -{GoodEarly:0.###}/+{GoodLate:0.###}";
    }
}
