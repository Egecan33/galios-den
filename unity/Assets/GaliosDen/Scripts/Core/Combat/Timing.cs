using System;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Combat
{
    public enum StrikeJudgement
    {
        /// <summary>Tapped right on the impact: critical hit, enemy parried.</summary>
        Perfect,

        /// <summary>Tapped close to the impact: normal hit, enemy parried.</summary>
        Good,

        /// <summary>Tapped far too early: the hero swings at air and gets hit.</summary>
        Whiff,

        /// <summary>Never tapped: the enemy's swing lands.</summary>
        Late,
    }

    public static class StrikeJudgementExtensions
    {
        public static bool Lands(this StrikeJudgement judgement) =>
            judgement == StrikeJudgement.Perfect || judgement == StrikeJudgement.Good;
    }

    /// <summary>
    /// One enemy windup: how long until impact, and how it can trick the player.
    /// A heavy slam hits harder, a feint breaks off before the Good window opens
    /// (so only an early tap is punished), and a hidden swing hides its ring
    /// halfway through.
    /// </summary>
    public readonly struct SwingPlan
    {
        public SwingPlan(double windupSeconds, bool heavy, bool feint = false, bool hidden = false)
        {
            if (windupSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(windupSeconds));
            WindupSeconds = windupSeconds;
            Heavy = heavy;
            Feint = feint;
            Hidden = hidden;
        }

        public double WindupSeconds { get; }

        public bool Heavy { get; }

        /// <summary>The swing stops at <see cref="FeintSeconds"/> and a new one starts.</summary>
        public bool Feint { get; }

        /// <summary>The timing ring fades out after <see cref="Balance.HiddenRingFraction"/> of the windup.</summary>
        public bool Hidden { get; }

        public double FeintSeconds => WindupSeconds * Balance.FeintBreakFraction;
    }

    /// <summary>Turns "how far from the impact did the player tap" into a judgement.</summary>
    public static class TimingJudge
    {
        /// <param name="delta">Tap time minus impact time, in seconds. Negative is early.</param>
        public static StrikeJudgement Judge(double delta)
        {
            if (Math.Abs(delta) <= Balance.PerfectWindow) return StrikeJudgement.Perfect;
            if (delta < -Balance.GoodEarlyWindow) return StrikeJudgement.Whiff;
            if (delta < 0) return StrikeJudgement.Good;
            return delta <= Balance.GoodLateWindow ? StrikeJudgement.Good : StrikeJudgement.Late;
        }
    }

    /// <summary>Everything that happened in one strike, for the presentation and for tests.</summary>
    public readonly struct StrikeOutcome
    {
        public StrikeOutcome(
            StrikeJudgement rawJudgement,
            StrikeJudgement judgement,
            int damageDealt,
            int damageTaken,
            bool critical,
            bool raged,
            bool heavy,
            bool enemyDefeated,
            bool heroFell)
        {
            RawJudgement = rawJudgement;
            Judgement = judgement;
            DamageDealt = damageDealt;
            DamageTaken = damageTaken;
            Critical = critical;
            Raged = raged;
            Heavy = heavy;
            EnemyDefeated = enemyDefeated;
            HeroFell = heroFell;
        }

        /// <summary>What the timing said, before the enemy had a say.</summary>
        public StrikeJudgement RawJudgement { get; }

        /// <summary>What counted, after <see cref="Model.Enemy.Filter"/>.</summary>
        public StrikeJudgement Judgement { get; }

        public int DamageDealt { get; }

        public int DamageTaken { get; }

        public bool Critical { get; }

        public bool Raged { get; }

        public bool Heavy { get; }

        public bool EnemyDefeated { get; }

        public bool HeroFell { get; }

        public bool Landed => Judgement.Lands();

        /// <summary>The enemy turned a hit into a miss (the One-Hit Monk's dodge).</summary>
        public bool Dodged => RawJudgement.Lands() && !Judgement.Lands();
    }
}
