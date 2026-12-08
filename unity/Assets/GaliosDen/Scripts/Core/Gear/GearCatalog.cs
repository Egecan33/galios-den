using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Gear
{
    /// <summary>
    /// One base item: the shape every rarity of it shares. Rarity decides how
    /// strong the stats are and how many of them there are: the primary
    /// always, the first affix from Uncommon, the second from Epic, the named
    /// perk on the Legendary only. So every (base, rarity) pair is a fixed
    /// item, and a second copy of it is a duplicate.
    /// </summary>
    public sealed class GearBaseInfo
    {
        internal GearBaseInfo(string id, string name, GearSlot slot, GearStat primary, GearStat affix1, GearStat affix2, string perkName, GearPerkEffect perk)
        {
            Id = id;
            Name = name;
            Slot = slot;
            Primary = primary;
            Affix1 = affix1;
            Affix2 = affix2;
            PerkName = perkName;
            Perk = perk;
        }

        /// <summary>Stable id used in saves ("rust-pitted-cleaver").</summary>
        public string Id { get; }

        public string Name { get; }

        public GearSlot Slot { get; }

        public GearStat Primary { get; }

        public GearStat Affix1 { get; }

        public GearStat Affix2 { get; }

        /// <summary>Name of the Legendary's unique perk.</summary>
        public string PerkName { get; }

        public GearPerkEffect Perk { get; }

        /// <summary>What the Legendary's perk does, in words.</summary>
        public string PerkText => GearCatalog.PerkText(Perk);

        /// <summary>The stat of the affix at <paramref name="index"/> (0 or 1).</summary>
        public GearStat AffixStat(int index)
        {
            if (index == 0) return Affix1;
            if (index == 1) return Affix2;
            throw new ArgumentOutOfRangeException(nameof(index), index, null);
        }
    }

    /// <summary>The 24 base items: eight per slot, each in five rarities.</summary>
    public static class GearCatalog
    {
        private const GearSlot W = GearSlot.Weapon;
        private const GearSlot A = GearSlot.Armor;
        private const GearSlot C = GearSlot.Charm;
        private const GearStat Atk = GearStat.Attack;
        private const GearStat Hp = GearStat.MaxHp;
        private const GearStat Dr = GearStat.DamageReduction;
        private const GearStat Gold = GearStat.GoldFind;
        private const GearStat Heal = GearStat.PotionHeal;
        private const GearStat Focus = GearStat.StartingFocus;
        private const GearStat Perfect = GearStat.PerfectWindow;

        private static readonly GearBaseInfo[] Bases =
        {
            // Weapons: all give attack.
            new GearBaseInfo("rust-pitted-cleaver", "Rust-Pitted Cleaver", W, Atk, Hp, Gold, "Gravedigger's Due", GearPerkEffect.KillGold),
            new GearBaseInfo("tallow-dagger", "Tallow Dagger", W, Atk, Perfect, Focus, "Wick of the Last Candle", GearPerkEffect.LastStand),
            new GearBaseInfo("bone-handled-axe", "Bone-Handled Axe", W, Atk, Dr, Hp, "Marrow Cleave", GearPerkEffect.ChainCrit),
            new GearBaseInfo("hexwire-whip", "Hexwire Whip", W, Atk, Perfect, Heal, "Sigil Lash", GearPerkEffect.TellLead),
            new GearBaseInfo("lantern-pike", "Lantern Pike", W, Atk, Gold, Perfect, "Keeper's Reach", GearPerkEffect.EarlyBird),
            new GearBaseInfo("crypt-iron-sabre", "Crypt-Iron Sabre", W, Atk, Hp, Dr, "Oath of the Crypt", GearPerkEffect.Hardened),
            new GearBaseInfo("rat-kings-fang", "Rat-King's Fang", W, Atk, Gold, Heal, "Gnaw and Hoard", GearPerkEffect.GoldRat),
            new GearBaseInfo("gatebar-maul", "Gatebar Maul", W, Atk, Dr, Perfect, "Wrath of the Latch", GearPerkEffect.StartingRage),

            // Armor: max HP or damage reduction.
            new GearBaseInfo("mildewed-gambeson", "Mildewed Gambeson", A, Hp, Heal, Gold, "Damp Resolve", GearPerkEffect.Hardened),
            new GearBaseInfo("gravemoss-mail", "Gravemoss Mail", A, Hp, Atk, Dr, "Mossy Pockets", GearPerkEffect.PotionDrop),
            new GearBaseInfo("candlewax-vest", "Candlewax Vest", A, Hp, Dr, Focus, "Wax Over Wounds", GearPerkEffect.EarlyBird),
            new GearBaseInfo("tombplate-cuirass", "Tombplate Cuirass", A, Dr, Hp, Atk, "Lid of the Tomb", GearPerkEffect.EventRooms),
            new GearBaseInfo("shroud-of-shades", "Shroud of Shades", A, Dr, Perfect, Hp, "Step Between Shadows", GearPerkEffect.TellLead),
            new GearBaseInfo("hexweave-robe", "Hexweave Robe", A, Hp, Perfect, Heal, "Threadbare Fortune", GearPerkEffect.EventRooms),
            new GearBaseInfo("colossus-hide-jerkin", "Colossus-Hide Jerkin", A, Hp, Atk, Dr, "Bone Deep", GearPerkEffect.StartingRage),
            new GearBaseInfo("keepers-plate", "Keeper's Plate", A, Dr, Gold, Hp, "The Long Watch", GearPerkEffect.KillGold),

            // Charms: gold find, potion healing, starting Focus or a wider Perfect window.
            new GearBaseInfo("gilded-tooth", "Gilded Tooth", C, Gold, Hp, Heal, "Pay the Ferryman", GearPerkEffect.KillGold),
            new GearBaseInfo("magpies-token", "Magpie's Token", C, Gold, Perfect, Atk, "Shiny Things", GearPerkEffect.GoldRat),
            new GearBaseInfo("apothecarys-locket", "Apothecary's Locket", C, Heal, Hp, Dr, "Second Draught", GearPerkEffect.PotionDrop),
            new GearBaseInfo("thyme-sachet", "Thyme Sachet", C, Heal, Gold, Perfect, "Bitter Comfort", GearPerkEffect.Hardened),
            new GearBaseInfo("ember-ward", "Ember Ward", C, Focus, Atk, Hp, "Cinder Heart", GearPerkEffect.LastStand),
            new GearBaseInfo("wick-bead", "Wick Bead", C, Focus, Dr, Heal, "Slow Burn", GearPerkEffect.StartingRage),
            new GearBaseInfo("cracked-hourglass", "Cracked Hourglass", C, Perfect, Heal, Gold, "Borrowed Seconds", GearPerkEffect.TellLead),
            new GearBaseInfo("hollow-metronome", "Hollow Metronome", C, Perfect, Hp, Atk, "On the Beat", GearPerkEffect.ChainCrit),
        };

        public static IReadOnlyList<GearBaseInfo> All => Bases;

        /// <summary>The bases of one slot, eight of them.</summary>
        public static IReadOnlyList<GearBaseInfo> For(GearSlot slot)
        {
            var list = new List<GearBaseInfo>();
            foreach (var info in Bases)
            {
                if (info.Slot == slot) list.Add(info);
            }

            return list;
        }

        public static GearBaseInfo Get(string id)
        {
            if (TryGet(id, out var info)) return info;
            throw new ArgumentException($"There is no base item '{id}'.", nameof(id));
        }

        public static bool TryGet(string id, out GearBaseInfo info)
        {
            info = null;
            if (string.IsNullOrEmpty(id)) return false;
            foreach (var candidate in Bases)
            {
                if (candidate.Id == id)
                {
                    info = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>Every (base, rarity) item at +0: 120 of them.</summary>
        public static IEnumerable<GearItem> EveryItem()
        {
            foreach (var info in Bases)
            {
                for (int r = 0; r < GearRarities.Count; r++) yield return new GearItem(info, (GearRarity)r);
            }
        }

        /// <summary>The text of a perk effect.</summary>
        public static string PerkText(GearPerkEffect effect)
        {
            switch (effect)
            {
                case GearPerkEffect.KillGold: return "Gold from kills +6%";
                case GearPerkEffect.ChainCrit: return "Perfect slashes hit harder (x2.15)";
                case GearPerkEffect.LastStand: return "+12% damage when low on HP";
                case GearPerkEffect.EarlyBird: return "+8% damage on the early floors";
                case GearPerkEffect.Hardened: return "10% less damage while wounded";
                case GearPerkEffect.TellLead: return "Every tell shows 0.03 s earlier";
                case GearPerkEffect.GoldRat: return "Gold Rats appear 30% more often";
                case GearPerkEffect.EventRooms: return "Event rooms 12% more likely";
                case GearPerkEffect.PotionDrop: return "Potions drop 12% more often";
                case GearPerkEffect.StartingRage: return "Start every run with a rage potion";
                default: throw new ArgumentOutOfRangeException(nameof(effect), effect, null);
            }
        }
    }
}
