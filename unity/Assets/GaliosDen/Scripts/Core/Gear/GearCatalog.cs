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
        internal GearBaseInfo(string id, string name, GearSlot slot, string modelKey, GearStat primary, GearStat affix1, GearStat affix2, string perkName, GearPerkEffect perk)
        {
            Id = id;
            Name = name;
            Slot = slot;
            ModelKey = modelKey;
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

        /// <summary>
        /// What the game layer switches on to draw the item on the hero: the
        /// type of the model ("sword", "axe", "spear", "dagger", "hammer",
        /// "whip", "mail", "plate", "robe", "leather", "scale", "cap", "hood",
        /// "boots", "ring" ...). Stable; several bases share a key.
        /// </summary>
        public string ModelKey { get; }

        /// <summary>How the item wears down: weapons per fight, armor and helms per hit taken, the rest per floor.</summary>
        public GearWear Wear => GearTuning.WearOf(Slot);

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

    /// <summary>The base items: each in five rarities.</summary>
    public static class GearCatalog
    {
        private const GearSlot W = GearSlot.Weapon;
        private const GearSlot A = GearSlot.Armor;
        private const GearSlot C = GearSlot.Charm;
        private const GearSlot H = GearSlot.Helm;
        private const GearSlot B = GearSlot.Boots;
        private const GearSlot R = GearSlot.Ring;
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
            new GearBaseInfo("rust-pitted-cleaver", "Rust-Pitted Cleaver", W, "axe", Atk, Hp, Gold, "Gravedigger's Due", GearPerkEffect.KillGold),
            new GearBaseInfo("tallow-dagger", "Tallow Dagger", W, "dagger", Atk, Perfect, Focus, "Wick of the Last Candle", GearPerkEffect.LastStand),
            new GearBaseInfo("bone-handled-axe", "Bone-Handled Axe", W, "axe", Atk, Dr, Hp, "Marrow Cleave", GearPerkEffect.ChainCrit),
            new GearBaseInfo("hexwire-whip", "Hexwire Whip", W, "whip", Atk, Perfect, Heal, "Sigil Lash", GearPerkEffect.TellLead),
            new GearBaseInfo("lantern-pike", "Lantern Pike", W, "spear", Atk, Gold, Perfect, "Keeper's Reach", GearPerkEffect.EarlyBird),
            new GearBaseInfo("crypt-iron-sabre", "Crypt-Iron Sabre", W, "sword", Atk, Hp, Dr, "Oath of the Crypt", GearPerkEffect.Hardened),
            new GearBaseInfo("rat-kings-fang", "Rat-King's Fang", W, "dagger", Atk, Gold, Heal, "Gnaw and Hoard", GearPerkEffect.GoldRat),
            new GearBaseInfo("gatebar-maul", "Gatebar Maul", W, "hammer", Atk, Dr, Perfect, "Wrath of the Latch", GearPerkEffect.StartingRage),

            // Armor: max HP or damage reduction.
            new GearBaseInfo("mildewed-gambeson", "Mildewed Gambeson", A, "leather", Hp, Heal, Gold, "Damp Resolve", GearPerkEffect.Hardened),
            new GearBaseInfo("gravemoss-mail", "Gravemoss Mail", A, "mail", Hp, Atk, Dr, "Mossy Pockets", GearPerkEffect.PotionDrop),
            new GearBaseInfo("candlewax-vest", "Candlewax Vest", A, "leather", Hp, Dr, Focus, "Wax Over Wounds", GearPerkEffect.EarlyBird),
            new GearBaseInfo("tombplate-cuirass", "Tombplate Cuirass", A, "plate", Dr, Hp, Atk, "Lid of the Tomb", GearPerkEffect.EventRooms),
            new GearBaseInfo("shroud-of-shades", "Shroud of Shades", A, "robe", Dr, Perfect, Hp, "Step Between Shadows", GearPerkEffect.TellLead),
            new GearBaseInfo("hexweave-robe", "Hexweave Robe", A, "robe", Hp, Perfect, Heal, "Threadbare Fortune", GearPerkEffect.EventRooms),
            new GearBaseInfo("colossus-hide-jerkin", "Colossus-Hide Jerkin", A, "leather", Hp, Atk, Dr, "Bone Deep", GearPerkEffect.StartingRage),
            new GearBaseInfo("keepers-plate", "Keeper's Plate", A, "plate", Dr, Gold, Hp, "The Long Watch", GearPerkEffect.KillGold),

            // Charms: gold find, potion healing, starting Focus or a wider Perfect window.
            new GearBaseInfo("gilded-tooth", "Gilded Tooth", C, "tooth", Gold, Hp, Heal, "Pay the Ferryman", GearPerkEffect.KillGold),
            new GearBaseInfo("magpies-token", "Magpie's Token", C, "coin", Gold, Perfect, Atk, "Shiny Things", GearPerkEffect.GoldRat),
            new GearBaseInfo("apothecarys-locket", "Apothecary's Locket", C, "vial", Heal, Hp, Dr, "Second Draught", GearPerkEffect.PotionDrop),
            new GearBaseInfo("thyme-sachet", "Thyme Sachet", C, "herb", Heal, Gold, Perfect, "Bitter Comfort", GearPerkEffect.Hardened),
            new GearBaseInfo("ember-ward", "Ember Ward", C, "flame", Focus, Atk, Hp, "Cinder Heart", GearPerkEffect.LastStand),
            new GearBaseInfo("wick-bead", "Wick Bead", C, "bead", Focus, Dr, Heal, "Slow Burn", GearPerkEffect.StartingRage),
            new GearBaseInfo("cracked-hourglass", "Cracked Hourglass", C, "hourglass", Perfect, Heal, Gold, "Borrowed Seconds", GearPerkEffect.TellLead),
            new GearBaseInfo("hollow-metronome", "Hollow Metronome", C, "metronome", Perfect, Hp, Atk, "On the Beat", GearPerkEffect.ChainCrit),
            // More weapons: swords lean to timing, axes to health and gold, spears to reach, daggers to speed and luck, hammers to weight.
            new GearBaseInfo("gravewarden-blade", "Gravewarden Blade", W, "sword", Atk, Perfect, Dr, "Duty Unbroken", GearPerkEffect.ChainCrit),
            new GearBaseInfo("barrow-spear", "Barrow Spear", W, "spear", Atk, Perfect, Hp, "Long Before the Door", GearPerkEffect.TellLead),
            new GearBaseInfo("mourners-needle", "Mourner's Needle", W, "dagger", Atk, Gold, Focus, "Stitch the Hour", GearPerkEffect.EarlyBird),
            new GearBaseInfo("coffin-nail-hammer", "Coffin-Nail Hammer", W, "hammer", Atk, Hp, Dr, "Last Nail", GearPerkEffect.Hardened),

            // More armor.
            new GearBaseInfo("pallbearers-coat", "Pallbearer's Coat", A, "leather", Hp, Dr, Heal, "Carry the Weight", GearPerkEffect.StartingRage),
            new GearBaseInfo("ossuary-scale", "Ossuary Scale", A, "scale", Dr, Hp, Perfect, "Bones Hold", GearPerkEffect.PotionDrop),

            // Helms: health or damage reduction, a little of something else.
            new GearBaseInfo("sextons-cap", "Sexton's Cap", H, "cap", Hp, Heal, Gold, "Bell Rope Luck", GearPerkEffect.EventRooms),
            new GearBaseInfo("rusted-barbute", "Rusted Barbute", H, "helm", Dr, Hp, Perfect, "Dented, Not Beaten", GearPerkEffect.Hardened),
            new GearBaseInfo("hex-cowl", "Hex Cowl", H, "hood", Hp, Perfect, Focus, "Whispered Warning", GearPerkEffect.TellLead),
            new GearBaseInfo("bone-circlet", "Bone Circlet", H, "crown", Hp, Dr, Atk, "Crown of Ribs", GearPerkEffect.LastStand),
            new GearBaseInfo("lantern-hood", "Lantern Hood", H, "hood", Dr, Gold, Heal, "Lit Path", GearPerkEffect.EventRooms),
            new GearBaseInfo("gravediggers-hat", "Gravedigger's Hat", H, "cap", Hp, Gold, Dr, "Shovel Pay", GearPerkEffect.GoldRat),
            new GearBaseInfo("tin-pot-helm", "Tin Pot Helm", H, "helm", Dr, Heal, Hp, "Better Than Nothing", GearPerkEffect.PotionDrop),
            new GearBaseInfo("keepers-visor", "Keeper's Visor", H, "helm", Dr, Perfect, Hp, "Eyes on the Door", GearPerkEffect.LastStand),

            // Boots: footwork (Perfect window), luck, or staying power.
            new GearBaseInfo("mud-caked-boots", "Mud-Caked Boots", B, "boots", Hp, Perfect, Gold, "Heavy Step", GearPerkEffect.Hardened),
            new GearBaseInfo("crypt-sandals", "Crypt Sandals", B, "sandals", Perfect, Hp, Heal, "Quiet Feet", GearPerkEffect.TellLead),
            new GearBaseInfo("ratskin-boots", "Ratskin Boots", B, "boots", Gold, Hp, Perfect, "Scurry", GearPerkEffect.GoldRat),
            new GearBaseInfo("silent-slippers", "Silent Slippers", B, "slippers", Perfect, Dr, Focus, "Dust Does Not Stir", GearPerkEffect.TellLead),
            new GearBaseInfo("ironshod-greaves", "Ironshod Greaves", B, "greaves", Dr, Hp, Perfect, "Stand Fast", GearPerkEffect.LastStand),
            new GearBaseInfo("wanderers-wraps", "Wanderer's Wraps", B, "wraps", Heal, Hp, Gold, "Long Road", GearPerkEffect.PotionDrop),
            new GearBaseInfo("lamplighters-boots", "Lamplighter's Boots", B, "boots", Hp, Focus, Perfect, "First to the Flame", GearPerkEffect.EventRooms),
            new GearBaseInfo("bonewalkers", "Bonewalkers", B, "boots", Hp, Atk, Dr, "March of the Dead", GearPerkEffect.LastStand),

            // Rings: small and sharp.
            new GearBaseInfo("signet-of-dust", "Signet of Dust", R, "ring", Gold, Hp, Heal, "Old Money", GearPerkEffect.GoldRat),
            new GearBaseInfo("bone-band", "Bone Band", R, "ring", Atk, Hp, Perfect, "Knuckle Luck", GearPerkEffect.LastStand),
            new GearBaseInfo("wardens-seal", "Warden's Seal", R, "ring", Hp, Dr, Gold, "Sealed Oath", GearPerkEffect.Hardened),
            new GearBaseInfo("vial-ring", "Vial Ring", R, "ring", Heal, Hp, Dr, "Drop by Drop", GearPerkEffect.PotionDrop),
            new GearBaseInfo("hex-loop", "Hex Loop", R, "ring", Perfect, Gold, Hp, "Tied Tongue", GearPerkEffect.TellLead),
            new GearBaseInfo("tallow-ring", "Tallow Ring", R, "ring", Hp, Focus, Dr, "Waxed Promise", GearPerkEffect.EventRooms),
            new GearBaseInfo("mourning-band", "Mourning Band", R, "ring", Dr, Heal, Hp, "Grief Armor", GearPerkEffect.Hardened),
            new GearBaseInfo("coin-ring", "Coin Ring", R, "ring", Gold, Atk, Perfect, "Heads I Win", GearPerkEffect.GoldRat),
        };

        public static IReadOnlyList<GearBaseInfo> All => Bases;

        /// <summary>The bases of one slot.</summary>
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

        /// <summary>Every (base, rarity) item at +0.</summary>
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
