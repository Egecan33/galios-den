using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// The class abilities, lit by three Focus pips. <see cref="None"/> is the
    /// Classic mode's plain Knight, who has no button at all.
    /// </summary>
    public enum AbilityId
    {
        None,
        Bulwark,
        Riposte,
        Quake,
        Transmute,
        Lullaby,
    }

    /// <summary>One row of the class table in unity/DESIGN.md.</summary>
    public sealed class HeroClassInfo
    {
        internal HeroClassInfo(
            HeroClassId id,
            string name,
            int baseHp,
            string passiveText,
            HeroModifier passive,
            AbilityId ability,
            string abilityName,
            string abilityText,
            int unlockCost)
        {
            if (baseHp <= 0) throw new ArgumentOutOfRangeException(nameof(baseHp));
            if (unlockCost < 0) throw new ArgumentOutOfRangeException(nameof(unlockCost));
            Id = id;
            Name = name;
            BaseHp = baseHp;
            PassiveText = passiveText;
            Passive = passive ?? HeroModifier.None;
            Ability = ability;
            AbilityName = abilityName;
            AbilityText = abilityText;
            UnlockCost = unlockCost;
        }

        public HeroClassId Id { get; }

        public string Name { get; }

        /// <summary>Max HP before the Infirmary, heirlooms and genes.</summary>
        public int BaseHp { get; }

        public string PassiveText { get; }

        /// <summary>The passive as numbers; the profile builder applies it before any gene.</summary>
        public HeroModifier Passive { get; }

        public AbilityId Ability { get; }

        public string AbilityName { get; }

        public string AbilityText { get; }

        public int FocusNeeded => AbilityTuning.FocusNeeded;

        /// <summary>Barracks price. Zero means the class is there from the start.</summary>
        public int UnlockCost { get; }

        public bool StartsUnlocked => UnlockCost == 0;
    }

    /// <summary>The five classes, each with a passive and an ability.</summary>
    public static class HeroClassCatalog
    {
        private static readonly HeroClassInfo[] Classes =
        {
            new HeroClassInfo(HeroClassId.Knight, "Knight", 100,
                "Good window +25%",
                HeroModifier.None.WithWindows(1, 1.25),
                AbilityId.Bulwark, "Bulwark", "The next 2 failed challenges deal no damage",
                0),
            new HeroClassInfo(HeroClassId.Duelist, "Duelist", 80,
                "Perfect window +35%",
                HeroModifier.None.WithWindows(1.35),
                AbilityId.Riposte, "Riposte", "The next counter that lands deals 4x",
                300),
            new HeroClassInfo(HeroClassId.Brute, "Brute", 130,
                "Counters deal +30%, Perfect window -20%",
                HeroModifier.None.WithOutgoing(1.3).WithWindows(0.8),
                AbilityId.Quake, "Quake", "Hit the enemy for 25% of its max HP (12% on bosses)",
                700),
            new HeroClassInfo(HeroClassId.Alchemist, "Alchemist", 90,
                "Potions heal +50%, +1 starting health potion",
                HeroModifier.None.WithPotionHeal(1.5).WithHealthPotions(1),
                AbilityId.Transmute, "Transmute", "Brew one health and one rage potion",
                500),
            new HeroClassInfo(HeroClassId.Bard, "Bard", 90,
                "Run gold +20%. The beat is always shown as pips",
                HeroModifier.None.WithRunGold(20).WithBeatShown(),
                AbilityId.Lullaby, "Lullaby", "The next 3 attacks play at 70% speed",
                1000),
        };

        public static IReadOnlyList<HeroClassInfo> All => Classes;

        public static HeroClassInfo Get(HeroClassId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Classes.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Classes[index];
        }
    }
}
