using System;

namespace GaliosDen.Core.Model
{
    /// <summary>
    /// What makes one character fight differently from the next: its rhythm,
    /// its tricks, how it takes a hit, and a line of its own. Immutable; the
    /// <c>With</c> methods return changed copies, so the catalogue reads as a table.
    /// </summary>
    public sealed class EnemyTraits
    {
        public static readonly EnemyTraits None = new EnemyTraits(string.Empty, string.Empty, string.Empty);

        public EnemyTraits(string trait, string tell, string quote)
        {
            Trait = trait ?? throw new ArgumentNullException(nameof(trait));
            Tell = tell ?? throw new ArgumentNullException(nameof(tell));
            Quote = quote ?? throw new ArgumentNullException(nameof(quote));
        }

        /// <summary>One-word tag, e.g. "TRICKSTER".</summary>
        public string Trait { get; }

        /// <summary>The rule in plain words, shown under the enemy's name.</summary>
        public string Tell { get; }

        /// <summary>What the character says when it walks in.</summary>
        public string Quote { get; }

        /// <summary>Multiplies the floor's windup; below 1 is faster.</summary>
        public double WindupScale { get; private set; } = 1;

        /// <summary>Each windup varies by up to this fraction either way.</summary>
        public double WindupJitter { get; private set; }

        /// <summary>Chance a windup is a feint that breaks off before the Good window.</summary>
        public int FeintPercent { get; private set; }

        /// <summary>Chance the timing ring vanishes halfway through the windup.</summary>
        public int HiddenPercent { get; private set; }

        /// <summary>Chance of a heavy slam (red ring, 1.5x damage).</summary>
        public int HeavyPercent { get; private set; }

        /// <summary>Share of a Good hit's damage that gets through; Perfect hits always land in full.</summary>
        public int GoodDamagePercent { get; private set; } = 100;

        /// <summary>A Good hit pricks the hero back.</summary>
        public bool Thorns { get; private set; }

        /// <summary>Chance a Good strike is dodged (100 means only a Perfect lands).</summary>
        public int DodgePercent { get; private set; }

        /// <summary>Every second swing follows fast.</summary>
        public bool Combo { get; private set; }

        /// <summary>Heals this share of max HP at the start of each windup.</summary>
        public int RegenPercent { get; private set; }

        /// <summary>Heals whatever damage it deals.</summary>
        public bool Vampiric { get; private set; }

        /// <summary>A ward eats the first slash of each of the hero's turns.</summary>
        public bool Warded { get; private set; }

        /// <summary>Hits this much harder, in percent, while under half HP.</summary>
        public int FrenzyPercent { get; private set; }

        /// <summary>Each blow it lands takes this share of the hero's carried gold, in percent; its death gives it back.</summary>
        public int StealPercent { get; private set; }

        /// <summary>The first time it falls it gets up with this share of its max HP, in percent.</summary>
        public int RisesAtPercent { get; private set; }

        public double HpScale { get; private set; } = 1;

        public double AttackScale { get; private set; } = 1;

        public EnemyTraits WithWindup(double scale, double jitter = 0) => Copy(t => { t.WindupScale = scale; t.WindupJitter = jitter; });

        public EnemyTraits WithFeints(int percent) => Copy(t => t.FeintPercent = percent);

        public EnemyTraits WithHiddenRing(int percent) => Copy(t => t.HiddenPercent = percent);

        public EnemyTraits WithHeavySlams(int percent) => Copy(t => t.HeavyPercent = percent);

        public EnemyTraits WithArmor(int goodDamagePercent) => Copy(t => t.GoodDamagePercent = goodDamagePercent);

        public EnemyTraits WithThorns() => Copy(t => t.Thorns = true);

        public EnemyTraits WithDodge(int percent) => Copy(t => t.DodgePercent = percent);

        public EnemyTraits WithCombo() => Copy(t => t.Combo = true);

        public EnemyTraits WithRegen(int percent) => Copy(t => t.RegenPercent = percent);

        public EnemyTraits WithVampirism() => Copy(t => t.Vampiric = true);

        public EnemyTraits WithWard() => Copy(t => t.Warded = true);

        public EnemyTraits WithFrenzy(int percent) => Copy(t => t.FrenzyPercent = percent);

        public EnemyTraits WithTheft(int percent) => Copy(t => t.StealPercent = percent);

        public EnemyTraits WithSecondLife(int percent) => Copy(t => t.RisesAtPercent = percent);

        public EnemyTraits WithStats(double hpScale, double attackScale = 1) => Copy(t => { t.HpScale = hpScale; t.AttackScale = attackScale; });

        /// <summary>A compact description of the mechanics only, for tests and tooling.</summary>
        public string Signature =>
            FormattableString.Invariant(
                $"w{WindupScale:0.00}j{WindupJitter:0.00}f{FeintPercent}h{HiddenPercent}s{HeavyPercent}a{GoodDamagePercent}t{Thorns}d{DodgePercent}c{Combo}r{RegenPercent}v{Vampiric}hp{HpScale:0.00}at{AttackScale:0.00}")
            + (Warded ? "+ward" : string.Empty)
            + (FrenzyPercent > 0 ? "+frenzy" + FrenzyPercent : string.Empty)
            + (StealPercent > 0 ? "+steal" + StealPercent : string.Empty)
            + (RisesAtPercent > 0 ? "+rise" + RisesAtPercent : string.Empty);

        private EnemyTraits Copy(Action<EnemyTraits> change)
        {
            var copy = (EnemyTraits)MemberwiseClone();
            change(copy);
            return copy;
        }
    }
}
