namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// The three lanes of Volley and Spike Run. The hero stands in the lane
    /// under the finger; the screen is cut into thirds so a thumb can find
    /// a lane without looking.
    /// </summary>
    public static class Lanes
    {
        public const int Left = -1;
        public const int Middle = 0;
        public const int Right = 1;

        /// <summary>DESIGN: the lanes split at x = ±0.33.</summary>
        public const double Threshold = 0.33;

        /// <summary>Where a pilot holds the hero in a side lane: the middle of its third.</summary>
        public const double CenterOffset = 0.66;

        /// <summary>Where the hero stands on screen; pilots drag along this line.</summary>
        public const double HeroY = -0.6;

        public static int LaneOf(double x) => x < -Threshold ? Left : x > Threshold ? Right : Middle;

        public static double CenterOf(int lane) => lane * CenterOffset;
    }
}
