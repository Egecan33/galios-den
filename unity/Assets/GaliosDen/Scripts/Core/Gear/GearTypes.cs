namespace GaliosDen.Core.Gear
{
    /// <summary>
    /// The places a hero wears gear. One item per slot is equipped. Saved by
    /// name, so new slots go at the end. Helm, Boots and Ring are the minor
    /// slots: their items carry a quarter of a major slot's power.
    /// </summary>
    public enum GearSlot
    {
        Weapon,
        Armor,
        Charm,
        Helm,
        Boots,
        Ring,
    }

    /// <summary>How a worn item wears down.</summary>
    public enum GearWear
    {
        /// <summary>One point for every enemy defeated.</summary>
        PerFight,

        /// <summary>One point for every hit the hero takes.</summary>
        PerHit,

        /// <summary>One point for every floor cleared.</summary>
        PerFloor,
    }

    /// <summary>The slots, in the order the game lists them.</summary>
    public static class GearSlots
    {
        public static readonly GearSlot[] All = { GearSlot.Weapon, GearSlot.Armor, GearSlot.Charm, GearSlot.Helm, GearSlot.Boots, GearSlot.Ring };

        public static int Count => All.Length;

        public static bool IsMinor(GearSlot slot) => slot == GearSlot.Helm || slot == GearSlot.Boots || slot == GearSlot.Ring;
    }

    /// <summary>
    /// How rare an item is. Saved by name, so new rarities go at the end.
    /// Suggested UI colors: Common #9A9A9A, Uncommon #5DBB63, Rare #4A90E2,
    /// Epic #A55EEA, Legendary #F5A623 (see <see cref="GearRarities"/>).
    /// </summary>
    public enum GearRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary,
    }

    /// <summary>What a line of gear changes about the hero. Every stat has a power weight in <see cref="GearTuning"/>.</summary>
    public enum GearStat
    {
        /// <summary>Flat attack, like the Forge.</summary>
        Attack,

        /// <summary>Flat max HP, like the Infirmary.</summary>
        MaxHp,

        /// <summary>Percent less damage taken.</summary>
        DamageReduction,

        /// <summary>Percent more run gold.</summary>
        GoldFind,

        /// <summary>Percent more healing from health potions.</summary>
        PotionHeal,

        /// <summary>Focus pips already filled as a run starts. Only whole pips count.</summary>
        StartingFocus,

        /// <summary>Percent wider Perfect window.</summary>
        PerfectWindow,
    }

    /// <summary>
    /// What a Legendary's named perk does. A perk effect counts once however
    /// many equipped items carry it.
    /// </summary>
    public enum GearPerkEffect
    {
        /// <summary>Kill gold +6%.</summary>
        KillGold,

        /// <summary>Perfect slashes hit +0.15 harder (x2.15).</summary>
        ChainCrit,

        /// <summary>+12% damage under the Last Stand line.</summary>
        LastStand,

        /// <summary>+8% damage on the early floors.</summary>
        EarlyBird,

        /// <summary>10% less damage while wounded.</summary>
        Hardened,

        /// <summary>Every tell shows 0.03 s earlier.</summary>
        TellLead,

        /// <summary>Gold Rats appear 30% more often.</summary>
        GoldRat,

        /// <summary>Event rooms 12% more likely.</summary>
        EventRooms,

        /// <summary>Potion drops +12%.</summary>
        PotionDrop,

        /// <summary>Starts every run with one rage potion.</summary>
        StartingRage,
    }

    /// <summary>Display helpers for rarities.</summary>
    public static class GearRarities
    {
        public const int Count = 5;

        private static readonly string[] Names = { "Common", "Uncommon", "Rare", "Epic", "Legendary" };

        private static readonly string[] Colors = { "#9A9A9A", "#5DBB63", "#4A90E2", "#A55EEA", "#F5A623" };

        public static string NameOf(GearRarity rarity) => Names[(int)rarity];

        /// <summary>Suggested UI color as #RRGGBB.</summary>
        public static string ColorOf(GearRarity rarity) => Colors[(int)rarity];

        /// <summary>Number of affixes the rarity carries: 0, 1, 1, 2, 2 (a Legendary also has its unique perk).</summary>
        public static int AffixCount(GearRarity rarity)
        {
            switch (rarity)
            {
                case GearRarity.Common: return 0;
                case GearRarity.Uncommon:
                case GearRarity.Rare: return 1;
                default: return 2;
            }
        }
    }
}
