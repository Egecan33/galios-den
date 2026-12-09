using System.Collections.Generic;

namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// The sounds that tell the player what to do, at the volume and pitch the
    /// games play them: a drummed rhythm to repeat, the beat under a hidden
    /// ring, the anvil's count-in, the flasks' notes, the winch's ratchet, a
    /// dart's launch and a cup's swap. The views read their volumes here and
    /// SoundCueTests holds each one to a phone speaker's band, a length and a
    /// level that clears the ducked music (DESIGN, "Sound cues").
    /// </summary>
    public static class CueLevels
    {
        public const float ChantDum = 0.75f;
        public const float ChantTek = 0.6f;
        public const float ShadowTek = 0.55f;
        public const float ShadowDum = 0.75f;
        public const float AnvilCount = 0.7f;
        public const float AnvilNote = 0.6f;
        public const int AnvilNoteDegree = 4;
        public const float FlaskNote = 0.7f;
        public const float Ratchet = 0.55f;
        public const float RatchetSlackPitch = 0.8f;
        public const float RatchetTautPitch = 1.4f;
        public const float DartLaunch = 0.45f;
        public const float DartLaunchPitch = 1.25f;
        public const float CupSwap = 0.45f;

        /// <summary>The Hicaz degree each of Brew's four flasks sings.</summary>
        public static readonly int[] FlaskDegrees = { 0, 2, 4, 6 };

        /// <summary>One information cue: an effect, or an oud note when <see cref="OudDegree"/> is set.</summary>
        public readonly struct Cue
        {
            public Cue(string name, Sfx sfx, float volume, float pitch = 1f, int oudDegree = -1)
            {
                Name = name;
                Sfx = sfx;
                Volume = volume;
                Pitch = pitch;
                OudDegree = oudDegree;
            }

            public string Name { get; }

            public Sfx Sfx { get; }

            public float Volume { get; }

            public float Pitch { get; }

            /// <summary>-1 for an effect; otherwise the oud note's Hicaz degree.</summary>
            public int OudDegree { get; }

            public bool IsNote => OudDegree >= 0;

            public override string ToString() => Name;
        }

        /// <summary>Every information cue, the slowest and fastest pitch of each where it varies.</summary>
        public static IReadOnlyList<Cue> All { get; } = new[]
        {
            new Cue("Chant dum", Sfx.Dum, ChantDum),
            new Cue("Chant tek", Sfx.Tek, ChantTek),
            new Cue("Shadow tek", Sfx.Tek, ShadowTek),
            new Cue("Shadow dum", Sfx.Dum, ShadowDum),
            new Cue("Anvil count tek", Sfx.Tek, AnvilCount),
            new Cue("Anvil count dum", Sfx.Dum, AnvilCount),
            new Cue("Anvil count note", Sfx.Click, AnvilNote, oudDegree: AnvilNoteDegree),
            new Cue("Flask 1 note", Sfx.Click, FlaskNote, oudDegree: FlaskDegrees[0]),
            new Cue("Flask 2 note", Sfx.Click, FlaskNote, oudDegree: FlaskDegrees[1]),
            new Cue("Flask 3 note", Sfx.Click, FlaskNote, oudDegree: FlaskDegrees[2]),
            new Cue("Flask 4 note", Sfx.Click, FlaskNote, oudDegree: FlaskDegrees[3]),
            new Cue("Winch ratchet slack", Sfx.Ratchet, Ratchet, RatchetSlackPitch),
            new Cue("Winch ratchet taut", Sfx.Ratchet, Ratchet, RatchetTautPitch),
            new Cue("Dart launch", Sfx.Swing, DartLaunch, DartLaunchPitch),
            new Cue("Cup swap", Sfx.Swing, CupSwap, 1.05f),
        };
    }
}
