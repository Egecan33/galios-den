using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Gear
{
    /// <summary>
    /// What a loadout adds to the hero, summed and cut to the caps in
    /// <see cref="GearTuning.Cap"/>. <see cref="HeroProfileBuilder"/> folds it
    /// into the profile the same way it folds heirlooms. A perk counts once
    /// however many items carry it.
    /// </summary>
    public sealed class GearBonus
    {
        public static readonly GearBonus None = new GearBonus(0, 0, 0, 0, 0, 0, 0, Array.Empty<GearPerkEffect>());

        private GearBonus(int attack, int maxHp, double damageReduction, double goldFind, double potionHeal, int startingFocus, double perfectWindow, IReadOnlyList<GearPerkEffect> perks)
        {
            Attack = attack;
            MaxHp = maxHp;
            DamageReductionPercent = damageReduction;
            GoldFindPercent = goldFind;
            PotionHealPercent = potionHeal;
            StartingFocus = startingFocus;
            PerfectWindowPercent = perfectWindow;
            Perks = perks;
        }

        /// <summary>Flat attack, added next to the Forge's.</summary>
        public int Attack { get; }

        /// <summary>Flat max HP, added next to the Infirmary's.</summary>
        public int MaxHp { get; }

        /// <summary>Percent less damage taken.</summary>
        public double DamageReductionPercent { get; }

        public double GoldFindPercent { get; }

        public double PotionHealPercent { get; }

        /// <summary>Focus pips filled at the start; only whole pips of the summed value count.</summary>
        public int StartingFocus { get; }

        /// <summary>Percent wider Perfect window.</summary>
        public double PerfectWindowPercent { get; }

        public IReadOnlyList<GearPerkEffect> Perks { get; }

        /// <summary>Multiplier on damage taken: 1 - reduction.</summary>
        public double IncomingScale => 1 - DamageReductionPercent / 100.0;

        public bool HasPerk(GearPerkEffect effect)
        {
            foreach (var perk in Perks)
            {
                if (perk == effect) return true;
            }

            return false;
        }

        /// <summary>The value of one stat.</summary>
        public double Get(GearStat stat)
        {
            switch (stat)
            {
                case GearStat.Attack: return Attack;
                case GearStat.MaxHp: return MaxHp;
                case GearStat.DamageReduction: return DamageReductionPercent;
                case GearStat.GoldFind: return GoldFindPercent;
                case GearStat.PotionHeal: return PotionHealPercent;
                case GearStat.StartingFocus: return StartingFocus;
                case GearStat.PerfectWindow: return PerfectWindowPercent;
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
            }
        }

        /// <summary>Total PP the loadout is worth after the caps, perks included.</summary>
        public double Power
        {
            get
            {
                double total = 0;
                foreach (GearStat stat in Enum.GetValues(typeof(GearStat))) total += Get(stat) * GearTuning.Weight(stat);
                foreach (var perk in Perks) total += GearTuning.PerkPower(perk);
                return total;
            }
        }

        /// <summary>The bonus of a set of items (a loadout): sums, caps, distinct perks.</summary>
        public static GearBonus Of(IEnumerable<GearItem> items)
        {
            if (items == null) return None;
            var sums = new double[Enum.GetValues(typeof(GearStat)).Length];
            var perks = new List<GearPerkEffect>();
            bool any = false;
            foreach (var item in items)
            {
                if (item == null || item.IsBroken) continue;
                any = true;
                foreach (var line in item.Lines) sums[(int)line.Stat] += line.Value;
                if (item.Perk.HasValue && !perks.Contains(item.Perk.Value)) perks.Add(item.Perk.Value);
            }

            if (!any) return None;
            perks.Sort();
            return new GearBonus(
                (int)Math.Round(Cut(GearStat.Attack, sums), MidpointRounding.AwayFromZero),
                (int)Math.Round(Cut(GearStat.MaxHp, sums), MidpointRounding.AwayFromZero),
                Cut(GearStat.DamageReduction, sums),
                Cut(GearStat.GoldFind, sums),
                Cut(GearStat.PotionHeal, sums),
                (int)Math.Floor(Cut(GearStat.StartingFocus, sums) + 1e-6),
                Cut(GearStat.PerfectWindow, sums),
                perks);
        }

        private static double Cut(GearStat stat, double[] sums) => Math.Min(GearTuning.Cap(stat), sums[(int)stat]);
    }
}
