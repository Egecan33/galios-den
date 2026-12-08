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
            int unlockCost,
            int chainBeats,
            double chainHitScale)
        {
            if (baseHp <= 0) throw new ArgumentOutOfRangeException(nameof(baseHp));
            if (unlockCost < 0) throw new ArgumentOutOfRangeException(nameof(unlockCost));
            if (chainBeats < 1) throw new ArgumentOutOfRangeException(nameof(chainBeats));
            if (chainHitScale <= 0) throw new ArgumentOutOfRangeException(nameof(chainHitScale));
            Id = id;
            Name = name;
            BaseHp = baseHp;
            PassiveText = passiveText;
            Passive = passive ?? HeroModifier.None;
            Ability = ability;
            AbilityName = abilityName;
            AbilityText = abilityText;
            UnlockCost = unlockCost;
            ChainBeats = chainBeats;
            ChainHitScale = chainHitScale;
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

        /// <summary>Beats in the hero's attack chain: 3, the Duelist's 4 light ones, the Brute's 2 heavy ones.</summary>
        public int ChainBeats { get; }

        /// <summary>Multiplies each chain hit: the Brute's heavy beats land for 1.5x.</summary>
        public double ChainHitScale { get; }
    }

    /// <summary>The five classes, each with a passive and an ability.</summary>
    public static class HeroClassCatalog
    {
        private static readonly HeroClassInfo[] Classes =
        {
            new HeroClassInfo(HeroClassId.Knight, "Knight", 100,
                "Good and dodge windows +25%",
                new HeroModifier { GoodScale = 1.25, DodgeWindowScale = 1.25 },
                AbilityId.Bulwark, "Bulwark", "Once per fight: the next 2 failed challenges deal half damage",
                0, 3, 1),
            new HeroClassInfo(HeroClassId.Duelist, "Duelist", 100,
                "Perfect window +35%, Good window +15%",
                new HeroModifier { PerfectScale = 1.35, GoodScale = 1.15 },
                AbilityId.Riposte, "Riposte", "Your next turn's chain, or the next counter, deals 4x",
                300, 4, 1),
            new HeroClassInfo(HeroClassId.Brute, "Brute", 125,
                "Counters deal +30%, Perfect window -20%",
                new HeroModifier { OutgoingScale = 1.3, PerfectScale = 0.8 },
                AbilityId.Quake, "Quake", "Hit the enemy for 40% of its max HP (20% on bosses)",
                700, 2, 1.5),
            new HeroClassInfo(HeroClassId.Alchemist, "Alchemist", 125,
                "Potions heal +50%, +1 starting health potion, Good window +15%",
                new HeroModifier { PotionHealScale = 1.5, BonusHealthPotions = 1, GoodScale = 1.15 },
                AbilityId.Transmute, "Transmute", "Brew one health and one rage potion",
                500, 3, 1),
            new HeroClassInfo(HeroClassId.Bard, "Bard", 125,
                "Run gold +20%. The beat is always shown as pips: Good window +15%",
                new HeroModifier { RunGoldPercent = 20, ShowsBeat = true, GoodScale = 1.15 },
                AbilityId.Lullaby, "Lullaby", "The enemy's attacks play at 70% speed for the rest of the fight",
                1000, 3, 1),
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
