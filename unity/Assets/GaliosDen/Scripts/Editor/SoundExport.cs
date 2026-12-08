using System.Collections.Generic;
using System.IO;
using GaliosDen.Game.Audio;
using UnityEditor;
using UnityEngine;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Writes every synthesised sound to <c>unity/SoundPreview</c> as 16-bit
    /// WAV, plus a short demo reel that plays a fight the way the game does,
    /// so the palette can be judged by ear outside the game. Batch mode:
    /// <c>-executeMethod GaliosDen.Editor.SoundExport.Run</c>.
    /// </summary>
    public static class SoundExport
    {
        [MenuItem("Galio's Den/Export Sounds")]
        public static void Run()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "SoundPreview"));
            Directory.CreateDirectory(folder);

            var synth = new SoundSynth();
            var fx = synth.Effects();
            foreach (var pair in fx) Wav(Path.Combine(folder, pair.Key + ".wav"), pair.Value);
            Wav(Path.Combine(folder, "Oud.wav"), synth.Oud);
            var ambience = synth.Ambience();
            Wav(Path.Combine(folder, "Ambience.wav"), ambience);
            var syllables = synth.Syllables();

            var reel = new Reel();
            reel.Add(ambience, 0f, 0.6f);
            reel.Add(ambience, 12f, 0.6f);
            reel.Add(fx[Sfx.Roar], 0.4f, 0.9f);
            reel.Babble(syllables, 2.2f, 0.75f, 5);

            // Three windups won on the beat: dum, tek, tek, strike. The streak climbs the scale.
            float at = 3.4f;
            const float windup = 0.9f;
            for (int i = 0; i < 3; i++)
            {
                bool perfect = i == 2;
                reel.Beat(fx, at, windup);
                reel.Add(fx[Sfx.Swing], at + windup, 0.5f);
                reel.Add(fx[perfect ? Sfx.Crit : Sfx.Hit], at + windup, 0.9f);
                reel.Add(SoundSynth.Repitch(synth.Oud, SoundSynth.NoteRatio(i, perfect ? 1 : 0)), at + windup, perfect ? 0.85f : 0.6f);
                at += windup + 0.7f;
            }

            // A feint: dum, tek... and it breaks off; the real swing follows fast and is missed.
            reel.Add(fx[Sfx.Dum], at, 0.75f);
            reel.Add(fx[Sfx.Tek], at + windup / 3f, 0.7f);
            reel.Add(fx[Sfx.Feint], at + windup * 0.55f, 0.8f);
            at += windup * 0.55f;
            reel.Beat(fx, at, windup * 0.65f);
            reel.Add(fx[Sfx.Whiff], at + windup * 0.4f, 0.8f);
            reel.Add(fx[Sfx.Hurt], at + windup * 0.65f, 1f);
            at += 1.6f;

            // A kill, coins, potions.
            reel.Add(fx[Sfx.Shatter], at, 1f);
            reel.Add(fx[Sfx.Coin], at + 0.6f, 0.6f);
            for (int i = 1; i < 6; i++) reel.Add(SoundSynth.Repitch(fx[Sfx.Tink], 1f + i * 0.03f), at + 0.6f + i * 0.05f, 0.3f);
            reel.Add(fx[Sfx.Potion], at + 1.8f, 0.9f);
            reel.Add(fx[Sfx.Rage], at + 2.8f, 0.9f);
            reel.Add(fx[Sfx.Heal], at + 4.0f, 0.45f);
            reel.Add(fx[Sfx.Click], at + 4.8f, 0.5f);
            reel.Add(fx[Sfx.FloorClear], at + 5.4f, 0.9f);
            reel.Add(fx[Sfx.Escape], at + 7.6f, 1f);
            reel.Add(fx[Sfx.Fall], at + 10.2f, 1f);
            Wav(Path.Combine(folder, "DemoReel.wav"), reel.Mixdown());
            Debug.Log("Galio's Den: sounds exported to " + folder);
        }

        private static void Wav(string path, float[] samples)
        {
            using var stream = new FileStream(path, FileMode.Create);
            using var writer = new BinaryWriter(stream);
            int rate = SoundSynth.Rate;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples.Length * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(samples.Length * 2);
            foreach (float s in samples) writer.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
        }

        private sealed class Reel
        {
            private readonly List<(float[] data, int start, float gain)> _parts = new List<(float[], int, float)>();

            public void Add(float[] data, float seconds, float gain) => _parts.Add((data, (int)(seconds * SoundSynth.Rate), gain));

            public void Beat(Dictionary<Sfx, float[]> fx, float at, float windup)
            {
                Add(fx[Sfx.Dum], at, 0.75f);
                Add(fx[Sfx.Tek], at + windup / 3f, 0.7f);
                Add(fx[Sfx.Tek], at + windup * 2f / 3f, 0.85f);
            }

            public void Babble(float[][] syllables, float at, float pitch, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    float contour = 1f + 0.06f * Mathf.Sin(i * 1.3f) - (i == count - 1 ? 0.08f : 0f);
                    Add(SoundSynth.Repitch(syllables[(i * 3) % syllables.Length], pitch * contour), at + i * 0.09f / Mathf.Sqrt(pitch), 0.35f);
                }
            }

            public float[] Mixdown()
            {
                int length = 0;
                foreach (var p in _parts) length = Mathf.Max(length, p.start + p.data.Length);
                var mix = new float[length];
                foreach (var p in _parts)
                {
                    for (int i = 0; i < p.data.Length; i++) mix[p.start + i] += p.data[i] * p.gain;
                }

                return SoundSynth.Normalise(mix, 0.9f);
            }
        }
    }
}
