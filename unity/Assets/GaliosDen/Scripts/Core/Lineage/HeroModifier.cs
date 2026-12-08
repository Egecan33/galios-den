using System;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// What a class passive, a gene or a curse does to the hero, written as
    /// data. The profile builder folds these in a fixed order, so a catalog
    /// row is the whole truth about an effect and no rule ever switches on a
    /// gene id. Scales multiply; percents and counts add, except max HP
    /// percents, which apply one after the other.
    /// <para>Immutable: every <c>With…</c> returns a changed copy.</para>
    /// </summary>
    public sealed class HeroModifier
    {
        public static readonly HeroModifier None = new HeroModifier();

        private HeroModifier()
        {
        }

        /// <summary>Change to max HP in percent, applied after all flat HP (Giant +40, Tiny -30).</summary>
        public int MaxHpPercent { get; private set; }

        /// <summary>Multiplies the Perfect window of every timed challenge.</summary>
        public double PerfectScale { get; private set; } = 1;

        /// <summary>Multiplies the Good window of every timed challenge.</summary>
        public double GoodScale { get; private set; } = 1;

        /// <summary>Multiplies the damage of the hero's counters.</summary>
        public double OutgoingScale { get; private set; } = 1;

        /// <summary>Multiplies the damage the hero takes.</summary>
        public double IncomingScale { get; private set; } = 1;

        /// <summary>Multiplies what a health potion heals.</summary>
        public double PotionHealScale { get; private set; } = 1;

        /// <summary>Multiplies the chance an enemy drops a potion.</summary>
        public double PotionDropScale { get; private set; } = 1;

        /// <summary>Multiplies how often a Gold Rat fills a slot.</summary>
        public double GoldRatScale { get; private set; } = 1;

        /// <summary>Extra gold from every kill and room in a run, in percent. Bonuses add up.</summary>
        public int RunGoldPercent { get; private set; }

        /// <summary>Extra health potions at the start of a run.</summary>
        public int BonusHealthPotions { get; private set; }

        /// <summary>Rage potions at the start of a run.</summary>
        public int StartingRagePotions { get; private set; }

        /// <summary>Extra rage charges from every rage potion.</summary>
        public int RageChargeBonus { get; private set; }

        /// <summary>Share of failed challenges that miss the hero entirely.</summary>
        public int DodgePercent { get; private set; }

        /// <summary>Share of potions that slip and are wasted.</summary>
        public int PotionSlipPercent { get; private set; }

        /// <summary>Share of an enemy's max HP the parent's ghost takes as each encounter starts.</summary>
        public double HauntStrikeFraction { get; private set; }

        /// <summary>No beat or chant sounds.</summary>
        public bool Silent { get; private set; }

        /// <summary>Every ring fades halfway.</summary>
        public bool FadeRings { get; private set; }

        /// <summary>Swipes count mirrored.</summary>
        public bool MirrorSwipes { get; private set; }

        /// <summary>May buy a way past a wounded boss.</summary>
        public bool CanBargain { get; private set; }

        /// <summary>The beat is always drawn as pips.</summary>
        public bool ShowsBeat { get; private set; }

        public HeroModifier WithMaxHp(int percent) => Copy(m => m.MaxHpPercent = percent);

        public HeroModifier WithWindows(double perfectScale, double goodScale = 1) =>
            Copy(m =>
            {
                m.PerfectScale = Positive(perfectScale);
                m.GoodScale = Positive(goodScale);
            });

        public HeroModifier WithOutgoing(double scale) => Copy(m => m.OutgoingScale = Positive(scale));

        public HeroModifier WithIncoming(double scale) => Copy(m => m.IncomingScale = Positive(scale));

        public HeroModifier WithPotionHeal(double scale) => Copy(m => m.PotionHealScale = Positive(scale));

        public HeroModifier WithPotionDrops(double scale) => Copy(m => m.PotionDropScale = Positive(scale));

        public HeroModifier WithGoldRats(double scale) => Copy(m => m.GoldRatScale = Positive(scale));

        public HeroModifier WithRunGold(int percent) => Copy(m => m.RunGoldPercent = percent);

        public HeroModifier WithHealthPotions(int extra) => Copy(m => m.BonusHealthPotions = extra);

        public HeroModifier WithRage(int startingPotions, int chargeBonus) =>
            Copy(m =>
            {
                m.StartingRagePotions = startingPotions;
                m.RageChargeBonus = chargeBonus;
            });

        public HeroModifier WithDodge(int percent) => Copy(m => m.DodgePercent = Percent(percent));

        public HeroModifier WithPotionSlip(int percent) => Copy(m => m.PotionSlipPercent = Percent(percent));

        public HeroModifier WithHaunt(double fraction) => Copy(m => m.HauntStrikeFraction = fraction);

        public HeroModifier WithSilence() => Copy(m => m.Silent = true);

        public HeroModifier WithFadingRings() => Copy(m => m.FadeRings = true);

        public HeroModifier WithMirroredSwipes() => Copy(m => m.MirrorSwipes = true);

        public HeroModifier WithBargain() => Copy(m => m.CanBargain = true);

        public HeroModifier WithBeatShown() => Copy(m => m.ShowsBeat = true);

        private HeroModifier Copy(Action<HeroModifier> change)
        {
            var copy = (HeroModifier)MemberwiseClone();
            change(copy);
            return copy;
        }

        private static double Positive(double value)
        {
            if (value <= 0) throw new ArgumentOutOfRangeException(nameof(value), value, "Scales must be positive.");
            return value;
        }

        private static int Percent(int value)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(nameof(value), value, "Percent must be 0 to 100.");
            return value;
        }
    }
}
