using System;
using GaliosDen.Core.Meta;

namespace GaliosDen.Core.Gear
{
    /// <summary>
    /// Every number of the gear system, in one place. The power model is the
    /// backbone: each stat has a weight in power points (PP), each rarity a
    /// budget of PP, and an item's stat values are its PP divided by the
    /// stat's weight. The Manor's combat levels are worth <see cref="ManorPower"/>
    /// PP in the same unit, so the cap "a full +5 Legendary loadout adds less
    /// than the full Manor" is arithmetic, and a test keeps it true.
    /// docs/BALANCE.md records how the weights were checked against the simulator.
    /// </summary>
    public static class GearTuning
    {
        public const int MaxLevel = 8;

        /// <summary>Each item level adds this share of the item's +0 stats: +5 is x1.4, +8 x1.64.</summary>
        public const double LevelScalePerLevel = 0.08;

        // ---------- Slots ----------

        /// <summary>Helm, Boots and Ring carry this share of a major slot's stat power.</summary>
        public const double MinorSlotScale = 0.2;

        public static double SlotScale(GearSlot slot) => GearSlots.IsMinor(slot) ? MinorSlotScale : 1;

        // ---------- Durability, repair and selling ----------

        public static GearWear WearOf(GearSlot slot)
        {
            switch (slot)
            {
                case GearSlot.Weapon: return GearWear.PerFight;
                case GearSlot.Armor:
                case GearSlot.Helm: return GearWear.PerHit;
                default: return GearWear.PerFloor;
            }
        }

        /// <summary>Durability of a Common +0 item of the slot.</summary>
        public static int BaseDurability(GearSlot slot)
        {
            switch (slot)
            {
                case GearSlot.Weapon: return 40;
                case GearSlot.Armor: return 36;
                case GearSlot.Helm: return 30;
                case GearSlot.Charm: return 40;
                case GearSlot.Boots: return 36;
                case GearSlot.Ring: return 40;
                default: throw new ArgumentOutOfRangeException(nameof(slot), slot, null);
            }
        }

        /// <summary>Rarity stretches the durability.</summary>
        public static readonly double[] DurabilityByRarity = { 1.0, 1.25, 1.5, 1.8, 2.2 };

        /// <summary>Each item level adds this share of the +0 durability.</summary>
        public const double DurabilityPerLevel = 0.1;

        public static int MaxDurability(GearSlot slot, GearRarity rarity, int level)
        {
            return (int)Math.Round(BaseDurability(slot) * DurabilityByRarity[(int)rarity] * (1 + DurabilityPerLevel * level), MidpointRounding.AwayFromZero);
        }

        /// <summary>Gold to restore one point of durability, by rarity (before the level's share).</summary>
        public static readonly double[] RepairPointGold = { 0.1, 0.2, 0.6, 1.0, 1.6 };

        /// <summary>Each item level raises the repair price by this share.</summary>
        public const double RepairPerLevel = 0.25;

        /// <summary>Gold to restore <paramref name="missing"/> points: scaled by rarity, level and what is missing, at least 1 when anything is missing.</summary>
        public static int RepairCost(GearRarity rarity, int level, int missing)
        {
            if (missing <= 0) return 0;
            return Math.Max(1, (int)Math.Ceiling(missing * RepairPointGold[(int)rarity] * (1 + RepairPerLevel * level)));
        }

        /// <summary>Shiny items: the odds and what the gleam is worth. See <see cref="GearShiny"/>.</summary>
        public const double ShinyChance = 1.0 / 40;

        /// <summary>Each point of Blight leans the shiny odds up by this share of themselves.</summary>
        public const double ShinyLeanPerBlight = 0.02;

        /// <summary>The most the lean can multiply the odds by.</summary>
        public const double ShinyLeanCap = 1.5;

        /// <summary>A shiny item's stat lines are this much stronger.</summary>
        public const double ShinyStatScale = 1.15;

        /// <summary>A shiny item wears at this share of the usual rate (25% slower).</summary>
        public const double ShinyWearScale = 0.75;

        /// <summary>A shiny item sells, salvages and turns into shards as a duplicate for this many times the plain price.</summary>
        public const int ShinyValueScale = 5;

        /// <summary>Gold a shopkeeper pays for an item at +0, by rarity.</summary>
        public static readonly int[] SellGold = { 4, 10, 28, 75, 190 };

        /// <summary>Each level adds this share to the sell price.</summary>
        public const double SellPerLevel = 0.2;

        /// <summary>Gold for selling: by rarity and level, less the share of durability that is gone (a broken item sells for half).</summary>
        public static int SellValue(GearRarity rarity, int level, double durabilityShare)
        {
            double share = 0.5 + 0.5 * Math.Max(0, Math.Min(1, durabilityShare));
            return Math.Max(1, (int)Math.Floor(SellGold[(int)rarity] * (1 + SellPerLevel * level) * share));
        }

        // ---------- Power model ----------

        /// <summary>PP of the primary stat at +0, by rarity.</summary>
        public static readonly double[] PrimaryPower = { 7, 10, 15, 18, 21 };

        /// <summary>PP of the first affix at +0 (Uncommon and up).</summary>
        public static readonly double[] Affix1Power = { 0, 4, 8, 8, 8 };

        /// <summary>PP of the second affix at +0 (Epic and up).</summary>
        public static readonly double[] Affix2Power = { 0, 0, 0, 5, 6 };

        /// <summary>PP one point of the stat is worth.</summary>
        public static double Weight(GearStat stat)
        {
            switch (stat)
            {
                case GearStat.Attack: return 4;
                case GearStat.MaxHp: return 1;
                case GearStat.DamageReduction: return 3;
                case GearStat.GoldFind: return 1.5;
                case GearStat.PotionHeal: return 1;
                case GearStat.StartingFocus: return 15;
                case GearStat.PerfectWindow: return 2.5;
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
            }
        }

        /// <summary>The most all equipped gear adds of the stat; sums past it are cut.</summary>
        public static double Cap(GearStat stat)
        {
            switch (stat)
            {
                case GearStat.Attack: return 16;
                case GearStat.MaxHp: return 80;
                case GearStat.DamageReduction: return 15;
                case GearStat.GoldFind: return 25;
                case GearStat.PotionHeal: return 40;
                case GearStat.StartingFocus: return 1;
                case GearStat.PerfectWindow: return 12;
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
            }
        }

        /// <summary>PP a perk is worth. Fixed: perks do not level.</summary>
        public static double PerkPower(GearPerkEffect effect)
        {
            switch (effect)
            {
                case GearPerkEffect.KillGold: return 9;
                case GearPerkEffect.ChainCrit: return 9;
                case GearPerkEffect.LastStand: return 6;
                case GearPerkEffect.EarlyBird: return 8;
                case GearPerkEffect.Hardened: return 7;
                case GearPerkEffect.TellLead: return 7;
                case GearPerkEffect.GoldRat: return 4;
                case GearPerkEffect.EventRooms: return 4;
                case GearPerkEffect.PotionDrop: return 6;
                case GearPerkEffect.StartingRage: return 10;
                default: throw new ArgumentOutOfRangeException(nameof(effect), effect, null);
            }
        }

        /// <summary>Largest PP any perk is worth.</summary>
        public const double MaxPerkPower = 10;

        // ---------- The Manor in the same unit ----------

        /// <summary>PP of one starting health potion (the Apothecary).</summary>
        public const double PotionPower = 25;

        /// <summary>PP of one percent of every timing window (the Training Yard).</summary>
        public const double WindowPower = 3;

        /// <summary>PP the Manor's combat buildings give as built: Forge, Infirmary, Apothecary and Training Yard.</summary>
        public static double ManorPower(Manor manor)
        {
            if (manor == null) throw new ArgumentNullException(nameof(manor));
            return manor.AttackBonus * Weight(GearStat.Attack)
                + manor.BonusMaxHp * Weight(GearStat.MaxHp)
                + manor.BonusHealthPotions * PotionPower
                + (manor.WindowScale - 1) * 100 * WindowPower;
        }

        /// <summary>The finished Manor's combat PP: 15 attack, 75 HP, 3 potions, 18% windows.</summary>
        public static double FullManorPower
        {
            get
            {
                var manor = new Manor();
                foreach (BuildingId id in new[] { BuildingId.Forge, BuildingId.Infirmary, BuildingId.Apothecary, BuildingId.TrainingYard })
                {
                    while (!manor.IsMaxed(id)) manor.Build(id);
                }

                return ManorPower(manor);
            }
        }

        // ---------- Item levels and shards ----------

        public static double LevelScale(int level) => 1 + LevelScalePerLevel * Math.Max(0, Math.Min(MaxLevel, level));

        /// <summary>Shards a duplicate of this rarity turns into.</summary>
        public static int DuplicateShards(GearRarity rarity) => DuplicateTable[(int)rarity];

        /// <summary>Shards salvaging an item of this rarity returns, before the refund of its levels.</summary>
        public static int SalvageShards(GearRarity rarity) => SalvageTable[(int)rarity];

        /// <summary>Share of the shards spent on an item's levels that salvaging gives back.</summary>
        public const double SalvageRefund = 0.5;

        /// <summary>Shards the next level costs: item at <paramref name="level"/>, going to level + 1. Null at the last level.</summary>
        public static int? LevelCost(GearRarity rarity, int level)
        {
            if (level < 0 || level >= MaxLevel) return null;
            return (int)Math.Round(LevelBase[level] * LevelRarityScale[(int)rarity], MidpointRounding.AwayFromZero);
        }

        /// <summary>Shards spent getting an item from +0 to <paramref name="level"/>.</summary>
        public static int ShardsSpent(GearRarity rarity, int level)
        {
            int total = 0;
            for (int i = 0; i < Math.Min(MaxLevel, level); i++) total += LevelCost(rarity, i).Value;
            return total;
        }

        private static readonly int[] DuplicateTable = { 5, 10, 25, 60, 150 };

        private static readonly int[] SalvageTable = { 5, 8, 15, 36, 90 };

        /// <summary>Shards per level; +6 to +8 came with the deep-floor pass (unity/DESIGN.md, "The family's legacy").</summary>
        private static readonly int[] LevelBase = { 10, 20, 35, 55, 80, 110, 150, 200 };

        private static readonly double[] LevelRarityScale = { 1, 1, 1.5, 2, 3 };

        // ---------- Rounding and text ----------

        /// <summary>A stat value as the game keeps it: whole attack and HP, one decimal for the rest.</summary>
        public static double Round(GearStat stat, double value)
        {
            if (stat == GearStat.MaxHp) return Math.Round(value, MidpointRounding.AwayFromZero);
            return Math.Round(value, 1, MidpointRounding.AwayFromZero);
        }

        /// <summary>The line the item card shows for a stat value, such as "+4 attack" or "+7.5% gold found".</summary>
        public static string Format(GearStat stat, double value)
        {
            string number = value.ToString(stat == GearStat.MaxHp ? "0" : "0.#", System.Globalization.CultureInfo.InvariantCulture);
            switch (stat)
            {
                case GearStat.Attack: return "+" + number + " attack";
                case GearStat.MaxHp: return "+" + number + " max HP";
                case GearStat.DamageReduction: return number + "% less damage taken";
                case GearStat.GoldFind: return "+" + number + "% gold found";
                case GearStat.PotionHeal: return "+" + number + "% potion healing";
                case GearStat.StartingFocus: return "+" + number + " starting Focus";
                case GearStat.PerfectWindow: return "+" + number + "% Perfect window";
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
            }
        }
    }
}
