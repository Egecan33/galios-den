using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Gear
{
    /// <summary>One line of an item card: a stat, its value at the item's level, and where it comes from.</summary>
    public readonly struct GearStatLine
    {
        public GearStatLine(GearStat stat, double value, bool isPrimary)
        {
            Stat = stat;
            Value = value;
            IsPrimary = isPrimary;
        }

        public GearStat Stat { get; }

        public double Value { get; }

        /// <summary>The base's own stat; the others are affixes.</summary>
        public bool IsPrimary { get; }

        /// <summary>For example "+4 attack" or "6.5% less damage taken".</summary>
        public string Text => GearTuning.Format(Stat, Value);

        /// <summary>PP this line is worth.</summary>
        public double Power => Value * GearTuning.Weight(Stat);
    }

    /// <summary>
    /// One piece of gear: a base, a rarity and a level from +0 to +5. A
    /// (base, rarity) pair is one fixed item, so <see cref="Key"/> names it
    /// and a stash never holds two. The level is the only thing that changes.
    /// </summary>
    public sealed class GearItem
    {
        private GearStatLine[] _lines;

        public GearItem(GearBaseInfo info, GearRarity rarity, int level = 0, bool shiny = false)
        {
            IsShiny = shiny;
            Base = info ?? throw new ArgumentNullException(nameof(info));
            if (rarity < GearRarity.Common || rarity > GearRarity.Legendary) throw new ArgumentOutOfRangeException(nameof(rarity), rarity, null);
            if (level < 0 || level > GearTuning.MaxLevel) throw new ArgumentOutOfRangeException(nameof(level), level, null);
            Rarity = rarity;
            Level = level;
            Durability = MaxDurability;
        }

        /// <summary>An item by base id, for tests and saves.</summary>
        public static GearItem Create(string baseId, GearRarity rarity, int level = 0, bool shiny = false) => new GearItem(GearCatalog.Get(baseId), rarity, level, shiny);

        /// <summary>
        /// A shiny item: a rare gleam any item from any source can carry, on
        /// top of its rarity (not a sixth rarity). Its lines are 15% stronger,
        /// it wears 25% slower and it is worth five times as much; a shiny and a
        /// plain copy of the same base and rarity are different items.
        /// Numbers in <see cref="GearTuning"/> (Shiny...).
        /// </summary>
        public bool IsShiny { get; }

        public GearBaseInfo Base { get; }

        public GearRarity Rarity { get; }

        /// <summary>0 to 5. Raised with shards (see <see cref="GearLocker"/>).</summary>
        public int Level { get; internal set; }

        /// <summary>Points of durability left. At 0 the item is broken: it stays worn and gives nothing until it is repaired.</summary>
        public int Durability { get; internal set; }

        /// <summary>The most durability the item has: its slot, rarity and level decide it.</summary>
        public int MaxDurability => GearTuning.MaxDurability(Base.Slot, Rarity, Level);

        public bool IsBroken => Durability <= 0;

        public int MissingDurability => MaxDurability - Durability;

        /// <summary>Durability as a share of the maximum, 0 to 1.</summary>
        public double DurabilityShare => MaxDurability <= 0 ? 0 : Math.Max(0, Math.Min(1, Durability / (double)MaxDurability));

        /// <summary>Gold to repair the item fully; 0 when it is whole.</summary>
        public int RepairCost => GearTuning.RepairCost(Rarity, Level, MissingDurability);

        /// <summary>Gold a shop pays for the item (five times as much for a shiny).</summary>
        public int SellValue => GearTuning.SellValue(Rarity, Level, DurabilityShare) * (IsShiny ? GearTuning.ShinyValueScale : 1);

        public string Name => Base.Name;

        /// <summary>"Shiny Rare Hexwire Whip" or "Rare Hexwire Whip": the item as a sentence names it.</summary>
        public string FullName => (IsShiny ? "Shiny " : string.Empty) + GearRarities.NameOf(Rarity) + " " + Name;

        public GearSlot Slot => Base.Slot;

        /// <summary>"base-id:Rarity", and ":Shiny" for a shiny: unique among items.</summary>
        public string Key => KeyOf(Base.Id, Rarity, IsShiny);

        public static string KeyOf(string baseId, GearRarity rarity, bool shiny = false) => baseId + ":" + rarity + (shiny ? ":Shiny" : string.Empty);

        public bool IsMaxLevel => Level >= GearTuning.MaxLevel;

        /// <summary>The stat lines at the item's level: the primary, then one affix at Uncommon and Rare, two at Epic and Legendary.</summary>
        public IReadOnlyList<GearStatLine> Lines => BuildLines();

        /// <summary>Only the affixes (no primary).</summary>
        public IReadOnlyList<GearStatLine> Affixes
        {
            get
            {
                var list = new List<GearStatLine>();
                foreach (var line in BuildLines())
                {
                    if (!line.IsPrimary) list.Add(line);
                }

                return list;
            }
        }

        public GearStatLine Primary => BuildLines()[0];

        /// <summary>True for a Legendary: it carries <see cref="PerkName"/>.</summary>
        public bool HasPerk => Rarity == GearRarity.Legendary;

        public string PerkName => HasPerk ? Base.PerkName : null;

        public string PerkText => HasPerk ? Base.PerkText : null;

        public GearPerkEffect? Perk => HasPerk ? Base.Perk : (GearPerkEffect?)null;

        /// <summary>Total PP of the lines and the perk.</summary>
        public double Power
        {
            get
            {
                double total = HasPerk ? GearTuning.PerkPower(Base.Perk) : 0;
                foreach (var line in BuildLines()) total += line.Power;
                return total;
            }
        }

        /// <summary>Shards salvaging the item gives: its rarity's worth and a share of the shards its levels cost.</summary>
        public int SalvageValue =>
            GearTuning.SalvageShards(Rarity) * (IsShiny ? GearTuning.ShinyValueScale : 1) + (int)Math.Floor(GearTuning.ShardsSpent(Rarity, Level) * GearTuning.SalvageRefund);

        /// <summary>Shards a second copy of this item turns into (five times as many for a shiny).</summary>
        public int DuplicateShards => GearTuning.DuplicateShards(Rarity) * (IsShiny ? GearTuning.ShinyValueScale : 1);

        /// <summary>Shards the next level costs; null at +5.</summary>
        public int? NextLevelCost => GearTuning.LevelCost(Rarity, Level);

        /// <summary>The same item at <paramref name="level"/>, as a new object (for previews).</summary>
        public GearItem AtLevel(int level) => new GearItem(Base, Rarity, level, IsShiny);

        /// <summary>Sets the durability, kept between 0 and the maximum (a save loading, a test).</summary>
        internal void SetDurability(int value) => Durability = Math.Max(0, Math.Min(MaxDurability, value));

        public override string ToString()
        {
            string rarity = (IsShiny ? "Shiny " : string.Empty) + Rarity;
            return Level > 0 ? $"{Name} ({rarity} +{Level})" : $"{Name} ({rarity})";
        }

        private GearStatLine[] BuildLines()
        {
            if (_lines != null && _lines.Length > 0 && _linesLevel == Level) return _lines;
            int r = (int)Rarity;
            double scale = GearTuning.LevelScale(Level) * GearTuning.SlotScale(Base.Slot) * (IsShiny ? GearTuning.ShinyStatScale : 1);
            var lines = new List<GearStatLine> { Make(Base.Primary, GearTuning.PrimaryPower[r], scale, true) };
            int affixes = GearRarities.AffixCount(Rarity);
            if (affixes >= 1) lines.Add(Make(Base.Affix1, GearTuning.Affix1Power[r], scale, false));
            if (affixes >= 2) lines.Add(Make(Base.Affix2, GearTuning.Affix2Power[r], scale, false));
            _lines = lines.ToArray();
            _linesLevel = Level;
            return _lines;
        }

        private int _linesLevel;

        private static GearStatLine Make(GearStat stat, double power, double scale, bool primary)
        {
            return new GearStatLine(stat, GearTuning.Round(stat, power * scale / GearTuning.Weight(stat)), primary);
        }
    }
}
