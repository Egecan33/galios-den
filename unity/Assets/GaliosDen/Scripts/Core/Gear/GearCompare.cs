using System;
using System.Collections.Generic;
using System.Globalization;

namespace GaliosDen.Core.Gear
{
    /// <summary>
    /// One stat of an item set against the item worn in its slot: what the
    /// item gives, what the worn one gives, and the difference the swap makes.
    /// </summary>
    public readonly struct GearDelta
    {
        public GearDelta(GearStat stat, double value, double worn, bool isPrimary)
        {
            Stat = stat;
            Value = value;
            Worn = worn;
            IsPrimary = isPrimary;
        }

        public GearStat Stat { get; }

        /// <summary>What the item gives; 0 when only the worn item has this stat.</summary>
        public double Value { get; }

        /// <summary>What the worn item gives; 0 when it lacks the stat or nothing is worn.</summary>
        public double Worn { get; }

        /// <summary>True for the item's own primary line.</summary>
        public bool IsPrimary { get; }

        /// <summary>True when the item itself carries the stat (false for a line only the worn item has).</summary>
        public bool OnItem => Value > 0;

        /// <summary>What wearing the item instead changes, rounded as the game keeps the stat.</summary>
        public double Change => GearTuning.Round(Stat, Value - Worn);

        /// <summary>1 for a gain, -1 for a loss, 0 for no change.</summary>
        public int Sign => Math.Sign(Change);

        /// <summary>The stat as an item card writes it, at the larger of the two values when the item lacks it.</summary>
        public string Text => GearTuning.Format(Stat, OnItem ? Value : Worn);

        /// <summary>The change as a short signed number: "+2", "-1.5%", "0".</summary>
        public string ChangeText
        {
            get
            {
                double change = Change;
                string number = Math.Abs(change).ToString(Stat == GearStat.MaxHp ? "0" : "0.#", CultureInfo.InvariantCulture);
                string sign = change > 0 ? "+" : change < 0 ? "-" : string.Empty;
                return sign + number + (GearComparison.IsPercent(Stat) ? "%" : string.Empty);
            }
        }
    }

    /// <summary>
    /// An item set against the item worn in its slot, line by line, for the
    /// detail sheet: the item's own lines first, then the stats only the worn
    /// item has (they would be lost). The numbers are the items' own lines,
    /// before the loadout's caps.
    /// </summary>
    public sealed class GearComparison
    {
        private GearComparison(GearItem item, GearItem worn, List<GearDelta> lines)
        {
            Item = item;
            Worn = worn;
            Lines = lines;
        }

        public GearItem Item { get; }

        /// <summary>The item worn in the same slot; null when the slot is empty.</summary>
        public GearItem Worn { get; }

        /// <summary>
        /// True when the item is the worn one: there is nothing to compare. The same item
        /// (one key, one level) counts even when the sheet holds another copy of it.
        /// </summary>
        public bool IsWorn => Worn != null && (ReferenceEquals(Item, Worn) || (Item.Key == Worn.Key && Item.Level == Worn.Level));

        /// <summary>
        /// The line under the stats: what the item is set against. Null for the worn item itself
        /// (nothing to compare). When both share a name, it says which rarity, or which level,
        /// is worn, so it never reads as an item set against itself.
        /// </summary>
        public string WornLine
        {
            get
            {
                if (IsWorn) return null;
                if (Worn == null) return "Nothing is worn in this slot.";
                if (Worn.Name != Item.Name) return "Against " + (Worn.IsShiny ? "the Shiny " + Worn.Name : Worn.Name) + ", worn now.";
                string level = "level " + Worn.Level;
                if (Worn.Rarity != Item.Rarity || Worn.IsShiny != Item.IsShiny) return "Against the " + Worn.FullName + ", " + level + ", worn now.";
                return "Against the " + Worn.Name + " at " + level + ", worn now.";
            }
        }

        public IReadOnlyList<GearDelta> Lines { get; }

        /// <summary>The power the swap adds (negative when the worn item is stronger). 0 for the worn item itself.</summary>
        public double PowerChange => IsWorn ? 0 : Item.Power - (Worn?.Power ?? 0);

        /// <summary>True for the stats written as a percent.</summary>
        public static bool IsPercent(GearStat stat)
        {
            switch (stat)
            {
                case GearStat.DamageReduction:
                case GearStat.GoldFind:
                case GearStat.PotionHeal:
                case GearStat.PerfectWindow:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Compares <paramref name="item"/> with <paramref name="worn"/>, the
        /// item in its slot (null for an empty slot). Comparing the worn item
        /// with itself gives its lines with no change.
        /// </summary>
        public static GearComparison Of(GearItem item, GearItem worn)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (worn != null && worn.Slot != item.Slot) throw new ArgumentException("The worn item is in another slot.", nameof(worn));
            bool same = worn != null && ReferenceEquals(item, worn);
            var lines = new List<GearDelta>();
            foreach (var line in item.Lines)
            {
                double other = same ? line.Value : ValueOf(worn, line.Stat);
                lines.Add(new GearDelta(line.Stat, line.Value, other, line.IsPrimary));
            }

            if (worn != null && !same)
            {
                foreach (var line in worn.Lines)
                {
                    if (ValueOf(item, line.Stat) > 0) continue;
                    lines.Add(new GearDelta(line.Stat, 0, line.Value, false));
                }
            }

            return new GearComparison(item, worn, lines);
        }

        private static double ValueOf(GearItem item, GearStat stat)
        {
            if (item == null) return 0;
            double total = 0;
            foreach (var line in item.Lines)
            {
                if (line.Stat == stat) total += line.Value;
            }

            return total;
        }
    }
}
