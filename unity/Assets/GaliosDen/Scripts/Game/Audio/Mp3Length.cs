namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// The playing length of an mp3 file, counted from its MPEG audio frames
    /// (each frame holds a fixed number of samples). The editor writes it into
    /// <c>tracks.txt</c> so the game knows how long a track is before the
    /// browser does: a downloaded clip reports no length until it is decoded
    /// (Chrome) or its audio element has read the file's header (Safari, iOS).
    /// </summary>
    public static class Mp3Length
    {
        private static readonly int[] BitratesV1L1 = { 0, 32, 64, 96, 128, 160, 192, 224, 256, 288, 320, 352, 384, 416, 448, 0 };
        private static readonly int[] BitratesV1L2 = { 0, 32, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 384, 0 };
        private static readonly int[] BitratesV1L3 = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0 };
        private static readonly int[] BitratesV2L1 = { 0, 32, 48, 56, 64, 80, 96, 112, 128, 144, 160, 176, 192, 224, 256, 0 };
        private static readonly int[] BitratesV2L23 = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160, 0 };
        private static readonly int[] RatesV1 = { 44100, 48000, 32000, 0 };

        /// <summary>Seconds of audio in <paramref name="data"/>; 0 when no MPEG frame is found.</summary>
        public static float Seconds(byte[] data)
        {
            if (data == null) return 0f;
            int i = 0;
            // An ID3v2 tag at the front: its size is four 7-bit bytes after the 10-byte header.
            if (data.Length > 10 && data[0] == 'I' && data[1] == 'D' && data[2] == '3')
            {
                i = 10 + ((data[6] & 0x7F) << 21 | (data[7] & 0x7F) << 14 | (data[8] & 0x7F) << 7 | (data[9] & 0x7F));
            }

            double seconds = 0;
            while (i + 4 <= data.Length)
            {
                int length = FrameLength(data, i, out int samples, out int rate);
                if (length <= 0)
                {
                    i++;
                    continue;
                }

                seconds += (double)samples / rate;
                i += length;
            }

            return (float)seconds;
        }

        /// <summary>The byte length of the frame whose header starts at <paramref name="i"/>, or 0 if none starts there.</summary>
        private static int FrameLength(byte[] d, int i, out int samples, out int rate)
        {
            samples = 0;
            rate = 0;
            if (d[i] != 0xFF || (d[i + 1] & 0xE0) != 0xE0) return 0;
            int version = (d[i + 1] >> 3) & 3; // 0: MPEG 2.5, 2: MPEG 2, 3: MPEG 1
            int layer = (d[i + 1] >> 1) & 3; // 1: III, 2: II, 3: I
            int bitrateIndex = (d[i + 2] >> 4) & 15;
            int rateIndex = (d[i + 2] >> 2) & 3;
            int padding = (d[i + 2] >> 1) & 1;
            if (version == 1 || layer == 0 || bitrateIndex == 0 || bitrateIndex == 15 || rateIndex == 3) return 0;

            bool v1 = version == 3;
            rate = RatesV1[rateIndex] / (v1 ? 1 : version == 2 ? 2 : 4);
            int kbps;
            if (v1) kbps = layer == 3 ? BitratesV1L1[bitrateIndex] : layer == 2 ? BitratesV1L2[bitrateIndex] : BitratesV1L3[bitrateIndex];
            else kbps = layer == 3 ? BitratesV2L1[bitrateIndex] : BitratesV2L23[bitrateIndex];
            int bps = kbps * 1000;
            if (layer == 3)
            {
                samples = 384;
                return (12 * bps / rate + padding) * 4;
            }

            samples = layer == 1 && !v1 ? 576 : 1152;
            return samples / 8 * bps / rate + padding;
        }
    }
}
