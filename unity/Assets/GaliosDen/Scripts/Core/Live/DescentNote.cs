using GaliosDen.Core.Lineage;
using GaliosDen.Core.Modes;

namespace GaliosDen.Core.Live
{
    /// <summary>
    /// What the browser page is told when a descent ends, for the day's totals
    /// (docs/count.js, backend/players): the class, the floor, how it ended
    /// and the mode. Nothing about the house, the heir or the player.
    /// </summary>
    public static class DescentNote
    {
        public const string Fell = "fell";
        public const string Escaped = "escaped";
        public const string Left = "left";

        /// <summary>The note as JSON, or null for the Training Yard, which is no descent.</summary>
        public static string Of(GameModeId mode, HeroClassId heroClass, int floor, string ending) =>
            mode == GameModeId.TrainingYard ? null : $"{{\"c\":\"{heroClass}\",\"f\":{floor},\"o\":\"{ending}\",\"m\":\"{mode}\"}}";
    }
}
