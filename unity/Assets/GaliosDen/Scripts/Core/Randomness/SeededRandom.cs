using System;

namespace GaliosDen.Core.Randomness
{
    /// <summary>
    /// SplitMix64 generator. Small, fast and identical on every runtime
    /// (Mono, IL2CPP, .NET), unlike System.Random whose sequence is not guaranteed.
    /// </summary>
    public sealed class SeededRandom : IRandom
    {
        private ulong _state;

        public SeededRandom(ulong seed)
        {
            _state = seed;
        }

        public static SeededRandom FromTime() => new SeededRandom((ulong)DateTime.UtcNow.Ticks);

        /// <summary>
        /// Where the stream stands. <c>new SeededRandom(State)</c> continues it
        /// exactly: a saved descent keeps its dice this way.
        /// </summary>
        public ulong State => _state;

        public int Range(int minInclusive, int maxInclusive)
        {
            if (maxInclusive < minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInclusive),
                    $"Range [{minInclusive}, {maxInclusive}] is empty.");
            }

            ulong span = (ulong)((long)maxInclusive - minInclusive + 1);
            return (int)(minInclusive + (long)(NextULong() % span));
        }

        public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));

        public bool Percent(int percent)
        {
            if (percent <= 0) return false;
            if (percent >= 100) return true;
            return Range(1, 100) <= percent;
        }

        private ulong NextULong()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
