using System;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Tests
{
    /// <summary>A random source that rolls what the test says: always low, always high, or scripted.</summary>
    internal sealed class TestRandom : IRandom
    {
        private readonly Func<int, int, int> _range;
        private readonly bool _percent;

        private TestRandom(Func<int, int, int> range, bool percent)
        {
            _range = range;
            _percent = percent;
        }

        public static TestRandom AlwaysLow(bool percent = false) => new TestRandom((min, _) => min, percent);

        public static TestRandom AlwaysHigh(bool percent = false) => new TestRandom((_, max) => max, percent);

        public int Range(int minInclusive, int maxInclusive) => _range(minInclusive, maxInclusive);

        public double NextDouble() => 0;

        public bool Percent(int percent) => _percent;
    }
}
