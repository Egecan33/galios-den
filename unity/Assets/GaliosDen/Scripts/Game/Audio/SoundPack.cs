using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// The recorded effects: steel, stone, coins, paper and the den's own air,
    /// in one file (<c>Resources/GaliosDenSounds.bytes</c>, made by layering
    /// ElevenLabs recordings). Kept as samples rather than as audio files, so a
    /// blow starts on the sample it should: a decoded MP3 or AAC begins some
    /// 50 ms late. What a sound has no recording for, <see cref="SoundSynth"/> plays.
    /// </summary>
    public sealed class SoundPack
    {
        public const string Resource = "GaliosDenSounds";
        public const string AmbienceName = "Ambience";

        private static readonly int[] Steps =
        {
            7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190,
            209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499,
            2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385,
            24623, 27086, 29794, 32767,
        };

        private static readonly int[] Moves = { -1, -1, -1, -1, 2, 4, 6, 8 };

        /// <summary>One recording, mono.</summary>
        public readonly struct Take
        {
            public Take(int rate, float[] samples)
            {
                Rate = rate;
                Samples = samples;
            }

            public int Rate { get; }

            public float[] Samples { get; }

            public float Seconds => Samples.Length / (float)Rate;
        }

        private readonly Dictionary<Sfx, List<Take>> _effects = new Dictionary<Sfx, List<Take>>();

        /// <summary>The recorded effects, each with its takes.</summary>
        public IReadOnlyDictionary<Sfx, List<Take>> Effects => _effects;

        /// <summary>The den's air: a torch near by and drops far off, a seamless loop; null when there is none.</summary>
        public Take? Ambience { get; private set; }

        /// <summary>The game's own pack; empty when the file is missing or cannot be read (the game then sounds as it did without it).</summary>
        public static SoundPack Load()
        {
            var file = Resources.Load<TextAsset>(Resource);
            if (file == null) return new SoundPack();
            try
            {
                return Read(file.bytes);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Gabalio's Den: the recorded effects could not be read. " + exception.Message);
                return new SoundPack();
            }
            finally
            {
                Resources.UnloadAsset(file);
            }
        }

        public static SoundPack Read(byte[] bytes)
        {
            var pack = new SoundPack();
            using (var reader = new BinaryReader(new MemoryStream(bytes)))
            {
                if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "GDS1") throw new InvalidDataException("not a sound pack");
                for (int left = reader.ReadInt32(); left > 0; left--)
                {
                    string name = Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
                    int rate = reader.ReadInt32(), count = reader.ReadInt32(), bits = reader.ReadInt32();
                    byte[] data = reader.ReadBytes(reader.ReadInt32());
                    var take = new Take(rate, bits == 16 ? Whole(data, count) : Unpack(data, count));
                    string kind = name.Substring(0, name.IndexOf('.'));
                    if (kind == AmbienceName) pack.Ambience = take;
                    else if (Enum.TryParse(kind, out Sfx sfx))
                    {
                        if (!pack._effects.TryGetValue(sfx, out var takes)) pack._effects[sfx] = takes = new List<Take>();
                        takes.Add(take);
                    }
                }
            }

            return pack;
        }

        private static float[] Whole(byte[] data, int count)
        {
            var samples = new float[count];
            for (int i = 0; i < count; i++) samples[i] = (short)(data[2 * i] | data[2 * i + 1] << 8) / 32768f;
            return samples;
        }

        /// <summary>IMA ADPCM, four bits a sample, the low half of a byte first.</summary>
        private static float[] Unpack(byte[] data, int count)
        {
            var samples = new float[count];
            int value = 0, index = 0;
            for (int i = 0; i < count; i++)
            {
                int code = (i & 1) == 0 ? data[i >> 1] & 15 : data[i >> 1] >> 4;
                int step = Steps[index], move = step >> 3;
                if ((code & 4) != 0) move += step;
                if ((code & 2) != 0) move += step >> 1;
                if ((code & 1) != 0) move += step >> 2;
                value = Mathf.Clamp((code & 8) != 0 ? value - move : value + move, short.MinValue, short.MaxValue);
                index = Mathf.Clamp(index + Moves[code & 7], 0, Steps.Length - 1);
                samples[i] = value / 32768f;
            }

            return samples;
        }

        /// <summary>
        /// How loud a sound is to a small speaker: its loudest 50 ms, with what lies
        /// under some 400 Hz taken down. The recordings are set to the loudness of the
        /// sound they stand in for, so every volume in the game stays as it was mixed.
        /// </summary>
        public static float Loudness(float[] samples, int rate)
        {
            float keep = Mathf.Exp(-2f * Mathf.PI * 400f / rate), low = 0f;
            int window = Mathf.Min(samples.Length, rate / 20);
            if (window == 0) return 0f;
            var squares = new float[samples.Length];
            double sum = 0, best = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                low = samples[i] + (low - samples[i]) * keep;
                float high = samples[i] - low;
                squares[i] = high * high;
                sum += squares[i];
                if (i >= window) sum -= squares[i - window];
                best = Math.Max(best, sum);
            }

            return Mathf.Sqrt((float)(best / window));
        }

        /// <summary>The recording at the loudness of <paramref name="like"/>, never clipping.</summary>
        public static float[] Levelled(Take take, float like)
        {
            float own = Loudness(take.Samples, take.Rate), peak = 0f;
            foreach (float s in take.Samples) peak = Mathf.Max(peak, Mathf.Abs(s));
            float gain = own <= 0f || peak <= 0f ? 1f : Mathf.Min(like / own, 0.95f / peak);
            return SoundSynth.Scale(take.Samples, gain);
        }
    }
}
