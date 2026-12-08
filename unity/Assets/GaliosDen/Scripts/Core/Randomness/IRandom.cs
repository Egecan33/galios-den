namespace GaliosDen.Core.Randomness
{
    /// <summary>
    /// The only source of chance in the rules. Every roll goes through it,
    /// so a seed plus an input sequence replays the same run on any platform.
    /// </summary>
    public interface IRandom
    {
        /// <summary>Uniform integer in [minInclusive, maxInclusive].</summary>
        int Range(int minInclusive, int maxInclusive);

        /// <summary>Uniform double in [0, 1).</summary>
        double NextDouble();

        /// <summary>True with the given chance, in whole percent (0 to 100).</summary>
        bool Percent(int percent);
    }
}
