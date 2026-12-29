using System;
using System.Collections.Generic;
using GaliosDen.Game.Audio;
using NUnit.Framework;

namespace GaliosDen.Game.EditTests
{
    /// <summary>
    /// Every sound that tells the player what to do must carry on a phone's
    /// speaker: phone speakers give almost nothing below 300 Hz and little
    /// below 500 Hz, so a cue's energy has to sit between 700 Hz and 5 kHz.
    /// It must also last long enough not to vanish under music, and be loud
    /// enough, at the volume the game plays it, to stand 10 dB over the music
    /// and ambience as they are while a game listens (ducked to a quarter).
    /// </summary>
    public sealed class SoundCueTests
    {
        /// <summary>
        /// The biome tracks at MusicPlayer.Volume (0.55) under the cellar ambience measured -26.5 dBFS rms
        /// between 700 Hz and 5 kHz (boss, crypt, deep, library, yard, 2026-12-09). Ducked to a quarter: -38.5.
        /// </summary>
        private const double DuckedBedPhoneDb = -26.5 + 20.0 * -0.60206; // 20 log10(0.25) = -12.04 dB

        /// <summary>A cue's loudest 50 ms in the phone band must clear the ducked bed by this much.</summary>
        private const double MarginDb = 10.0;

        private static Dictionary<Sfx, float[]> _fx;
        private static float[] _oud;

        private static float[] Clip(CueLevels.Cue cue)
        {
            if (_fx == null)
            {
                var synth = new SoundSynth();
                _fx = synth.Effects();
                _oud = synth.Oud;
            }

            // A pitch on the voice plays the clip faster: its frequencies rise and it gets shorter.
            var source = cue.IsNote ? SoundSynth.Repitch(_oud, SoundSynth.NoteRatio(cue.OudDegree)) : _fx[cue.Sfx];
            var clip = SoundSynth.Repitch(source, cue.Pitch);
            for (int i = 0; i < clip.Length; i++) clip[i] *= cue.Volume;
            return clip;
        }

        private static IEnumerable<CueLevels.Cue> Cues() => CueLevels.All;

        /// <summary>The least share of a cue's energy between 700 Hz and 5 kHz.</summary>
        private static double BandFloor(CueLevels.Cue cue) => cue.Sfx == Sfx.Dum && !cue.IsNote ? 0.4 : 0.5;

        /// <summary>The least time a cue stays within 20 dB of its peak.</summary>
        private static double LengthFloor(CueLevels.Cue cue) =>
            cue.IsNote ? 0.3 : cue.Sfx == Sfx.Dum ? 0.2 : cue.Sfx == Sfx.Swing ? 0.1 : 0.05;

        [TestCaseSource(nameof(Cues))]
        public void A_cue_has_most_of_its_energy_where_a_phone_speaker_plays(CueLevels.Cue cue)
        {
            double share = BandShare(Clip(cue), 700, 5000);
            Assert.That(share, Is.GreaterThanOrEqualTo(BandFloor(cue)), cue.Name + ": share of energy in 700 Hz - 5 kHz");
        }

        [TestCaseSource(nameof(Cues))]
        public void A_cue_lasts_long_enough_to_be_heard_over_music(CueLevels.Cue cue)
        {
            Assert.That(AudibleSeconds(Clip(cue)), Is.GreaterThanOrEqualTo(LengthFloor(cue)), cue.Name + ": seconds within 20 dB of the peak");
        }

        [TestCaseSource(nameof(Cues))]
        public void A_cue_stands_ten_dB_over_the_ducked_music_on_a_phone(CueLevels.Cue cue)
        {
            var phone = BandPass(Clip(cue), 700, 5000);
            double loudest = 20 * Math.Log10(Math.Max(1e-9, LoudestRms(phone, 0.05)));
            Assert.That(loudest, Is.GreaterThanOrEqualTo(DuckedBedPhoneDb + MarginDb), cue.Name + ": loudest 50 ms in the phone band, dBFS");
        }

        [Test]
        public void The_dum_and_the_tek_differ_in_timbre_and_length_not_only_in_pitch()
        {
            var fx = new SoundSynth().Effects();
            double dumCentroid = Centroid(fx[Sfx.Dum]), tekCentroid = Centroid(fx[Sfx.Tek]);
            Assert.That(tekCentroid / dumCentroid, Is.GreaterThan(1.8), "the tek is the brighter stroke");
            Assert.That(AudibleSeconds(fx[Sfx.Dum]) / AudibleSeconds(fx[Sfx.Tek]), Is.GreaterThan(2.5), "the dum rings on, the tek is short");
        }

        [Test]
        public void The_ratchet_is_three_ticks_not_one_click()
        {
            var ratchet = new SoundSynth().Effects()[Sfx.Ratchet];
            // Count onsets: the 5 ms envelope crossing half the peak from below.
            int n = SoundSynth.Rate / 200, onsets = 0;
            double peak = 0;
            var env = new double[ratchet.Length / n];
            for (int b = 0; b < env.Length; b++)
            {
                for (int i = b * n; i < (b + 1) * n; i++) env[b] = Math.Max(env[b], Math.Abs(ratchet[i]));
                peak = Math.Max(peak, env[b]);
            }

            for (int b = 1; b < env.Length; b++)
                if (env[b] >= peak * 0.35 && env[b - 1] < peak * 0.35) onsets++;
            Assert.That(onsets + (env[0] >= peak * 0.35 ? 1 : 0), Is.EqualTo(3));
        }

        // ---------- Measuring ----------

        private static double AudibleSeconds(float[] x)
        {
            float peak = 0;
            foreach (float v in x) peak = Math.Max(peak, Math.Abs(v));
            float floor = peak * 0.1f;
            int first = -1, last = -1;
            for (int i = 0; i < x.Length; i++)
            {
                if (Math.Abs(x[i]) < floor) continue;
                if (first < 0) first = i;
                last = i;
            }

            return first < 0 ? 0 : (last - first) / (double)SoundSynth.Rate;
        }

        private static double LoudestRms(double[] x, double seconds)
        {
            int n = (int)(seconds * SoundSynth.Rate);
            if (x.Length <= n) n = x.Length;
            double sum = 0, best = 0;
            for (int i = 0; i < x.Length; i++)
            {
                sum += x[i] * x[i];
                if (i >= n) sum -= x[i - n] * x[i - n];
                if (i >= n - 1) best = Math.Max(best, sum);
            }

            return Math.Sqrt(Math.Max(0, best) / n);
        }

        /// <summary>Two cascaded 2nd-order high-passes at lo and two low-passes at hi (Butterworth, RBJ).</summary>
        private static double[] BandPass(float[] input, double lo, double hi)
        {
            var x = new double[input.Length];
            for (int i = 0; i < x.Length; i++) x[i] = input[i];
            x = Biquad(x, lo, true);
            x = Biquad(x, lo, true);
            x = Biquad(x, hi, false);
            return Biquad(x, hi, false);
        }

        private static double[] Biquad(double[] x, double hz, bool high)
        {
            double w = 2 * Math.PI * hz / SoundSynth.Rate, cos = Math.Cos(w), alpha = Math.Sin(w) / (2 * Math.Sqrt(0.5));
            double b0 = high ? (1 + cos) / 2 : (1 - cos) / 2, b1 = high ? -(1 + cos) : 1 - cos, b2 = b0;
            double a0 = 1 + alpha, a1 = -2 * cos, a2 = 1 - alpha;
            var y = new double[x.Length];
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double v = (b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                x2 = x1;
                x1 = x[i];
                y2 = y1;
                y1 = v;
                y[i] = v;
            }

            return y;
        }

        internal static double BandShare(float[] x, double lo, double hi)
        {
            var power = Power(x, out double binHz);
            double inside = 0, total = 0;
            for (int k = 0; k < power.Length; k++)
            {
                total += power[k];
                double f = k * binHz;
                if (f >= lo && f <= hi) inside += power[k];
            }

            return total > 0 ? inside / total : 0;
        }

        private static double Centroid(float[] x)
        {
            var power = Power(x, out double binHz);
            double weighted = 0, total = 0;
            for (int k = 0; k < power.Length; k++)
            {
                weighted += power[k] * k * binHz;
                total += power[k];
            }

            return weighted / total;
        }

        /// <summary>The power spectrum (DC to Nyquist) of the clip, zero-padded to a power of two.</summary>
        private static double[] Power(float[] x, out double binHz)
        {
            int n = 1;
            while (n < x.Length) n <<= 1;
            var re = new double[n];
            var im = new double[n];
            for (int i = 0; i < x.Length; i++) re[i] = x[i];
            Fft(re, im);
            var power = new double[n / 2 + 1];
            for (int k = 0; k < power.Length; k++) power[k] = re[k] * re[k] + im[k] * im[k];
            binHz = SoundSynth.Rate / (double)n;
            return power;
        }

        private static void Fft(double[] re, double[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i >= j) continue;
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }

            for (int len = 2; len <= n; len <<= 1)
            {
                double angle = -2 * Math.PI / len;
                double wr = Math.Cos(angle), wi = Math.Sin(angle);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1, ci = 0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = a + len / 2;
                        double tr = re[b] * cr - im[b] * ci, ti = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - tr;
                        im[b] = im[a] - ti;
                        re[a] += tr;
                        im[a] += ti;
                        double next = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = next;
                    }
                }
            }
        }
    }
}
