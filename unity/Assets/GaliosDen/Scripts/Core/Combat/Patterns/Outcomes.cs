namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>Verdict shapes shared by several challenges.</summary>
    internal static class Outcomes
    {
        /// <summary>
        /// For attacks answered with one input graded twice (Flurry's meter,
        /// Grapple's escape, Sigil's trace, Chant's rhythm): a Perfect meets
        /// the attack head-on and is a parry, which feeds the stagger; a Good
        /// only gets out of its way and is a dodge (DESIGN, "How each attack is answered").
        /// </summary>
        public static ChallengeVerdict GradedDefense(StrikeJudgement judgement) =>
            judgement == StrikeJudgement.Perfect ? ChallengeVerdict.Parried(judgement) : ChallengeVerdict.Dodged(judgement);

        /// <summary>A beat of the hero's own turn: nobody hits the hero, and a miss deals nothing.</summary>
        public static ChallengeVerdict Offense(StrikeJudgement judgement, double outgoingScale) =>
            new ChallengeVerdict(judgement, 0, judgement.Lands() ? outgoingScale : 0, judgement.Lands() ? 1 : 0);
    }
}
