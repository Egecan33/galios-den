using GaliosDen.Core.Combat;

namespace GaliosDen.Core.Minigames
{
    /// <summary>
    /// The one verdict every minigame ends in. A cleared room is Perfect or
    /// Good and lets nothing through; a failed one lets the room's penalty
    /// through in full. Either way the verdict carries how much was won
    /// (<see cref="ChallengeVerdict.Score"/>) and how often the hero was hit.
    /// </summary>
    internal static class MinigameResults
    {
        public static ChallengeVerdict Cleared(StrikeJudgement judgement, double score, int hits = 0) =>
            new ChallengeVerdict(judgement, 0, 1, score, hits);

        public static ChallengeVerdict Failed(StrikeJudgement judgement, double score, int hits = 0) =>
            new ChallengeVerdict(judgement, 1, 1, score, hits);
    }
}
