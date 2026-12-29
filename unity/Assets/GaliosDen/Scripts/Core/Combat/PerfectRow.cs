namespace GaliosDen.Core.Combat
{
    /// <summary>
    /// Perfects in a row: the count the feats and deeds ask for, and the
    /// steps at which the fight shows it (unity/DESIGN.md, "Combat juice").
    /// Every judged answer counts: an attack, a beat of the slash chain, a
    /// weak spot and an event room. A Perfect adds one, anything else ends the
    /// row. The free slashes of a stagger are not judged and leave it alone.
    /// </summary>
    public static class PerfectRow
    {
        /// <summary>The row is shown from here on; it is also its first step.</summary>
        public const int ShownFrom = 3;

        /// <summary>The second and the third step: the blade's arc and the blows grow at each.</summary>
        public const int Second = 6;
        public const int Third = 10;

        /// <summary>The highest step.</summary>
        public const int Steps = 3;

        /// <summary>The row after one more judged answer.</summary>
        public static int After(int row, StrikeJudgement judgement) => judgement == StrikeJudgement.Perfect ? row + 1 : 0;

        /// <summary>One Perfect in this many has a note: a note on each rings like a bell.</summary>
        public const int SingsEvery = 3;

        /// <summary>Whether the Perfect that made the row this long has a note.</summary>
        public static bool Sings(int row) => row > 0 && row % SingsEvery == 0;

        /// <summary>0 while the row is too short to show, then 1, 2 and 3.</summary>
        public static int StepOf(int row) => row >= Third ? 3 : row >= Second ? 2 : row >= ShownFrom ? 1 : 0;
    }
}
