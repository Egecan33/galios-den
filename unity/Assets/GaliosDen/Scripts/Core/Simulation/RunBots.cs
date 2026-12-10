using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Simulation
{
    /// <summary>
    /// How a bot runs a descent, besides its hands: when it drinks, when it
    /// uses its tricks, and when it leaves. DESIGN's sensible human drinks
    /// when hurt, leaves when HP is under 45% at a gate, or after a boss when
    /// it carries a lot of gold.
    /// </summary>
    public sealed class BotPolicy
    {
        /// <summary>Drinks a health potion in a fight below this share of max HP.</summary>
        public double DrinkBelowHp { get; set; } = 0.5;

        /// <summary>A full satchel makes a player drink earlier: the threshold rises by this per potion past two.</summary>
        public double DrinkPerSparePotion { get; set; } = 0.05;

        /// <summary>The share of max HP under which the bot drinks, given the potions it carries (at most 80%).</summary>
        public double DrinkThreshold(int potions) =>
            Math.Min(0.8, DrinkBelowHp + DrinkPerSparePotion * Math.Max(0, potions - 2));

        /// <summary>At a gate, drinks until above this share (or out of potions).</summary>
        public double TopUpBelowHp { get; set; } = 0.55;

        /// <summary>Leaves at a gate when HP is still under this share after topping up.</summary>
        public double EscapeBelowHp { get; set; } = 0.45;

        /// <summary>Leaves once this floor is cleared.</summary>
        public int TargetFloor { get; set; } = int.MaxValue;

        /// <summary>Leaves after beating a boss while carrying at least this much gold; 0 never leaves for gold.</summary>
        public int EscapeAfterBossWithGold { get; set; }

        /// <summary>Uses the class ability as soon as it lights up.</summary>
        public bool UsesAbility { get; set; } = true;

        /// <summary>Drinks rage as a boss or an elite walks in.</summary>
        public bool RagesAtBosses { get; set; } = true;

        /// <summary>Spends the Gatekey on the first elite met.</summary>
        public bool GatekeyOnElites { get; set; } = true;

        /// <summary>Strikes the Silver Tongue bargain when the boss is wounded and the hero is under this share.</summary>
        public double BargainBelowHp { get; set; } = 0.5;

        /// <summary>DESIGN's sensible human: drinks when hurt, leaves under 45% at a gate or after a boss with lots of gold.</summary>
        public static BotPolicy Sensible() => new BotPolicy { EscapeAfterBossWithGold = SensibleGoldToLeave };

        /// <summary>Pushes on to <paramref name="targetFloor"/>, leaving early only when hurt: the boss bands use it.</summary>
        public static BotPolicy Pushing(int targetFloor = int.MaxValue) => new BotPolicy { TargetFloor = targetFloor };

        /// <summary>Never leaves: shows how deep raw play goes.</summary>
        public static BotPolicy Greedy() => new BotPolicy { EscapeBelowHp = 0, TopUpBelowHp = 0.35 };

        /// <summary>Gold the sensible human thinks is "a lot" after a boss.</summary>
        public const int SensibleGoldToLeave = 200;
    }

    /// <summary>Hero profiles for the simulator: a class, genes and a manor, as a family would have them.</summary>
    public static class SimFamilies
    {
        private static readonly BuildingId[] HalfBuilt =
        {
            BuildingId.Forge, BuildingId.Forge, BuildingId.Forge,
            BuildingId.Infirmary, BuildingId.Infirmary, BuildingId.Infirmary,
            BuildingId.Apothecary, BuildingId.Apothecary,
            BuildingId.TrainingYard,
        };

        /// <summary>A new family's manor: nothing built.</summary>
        public static Manor NewManor() => new Manor();

        /// <summary>DESIGN's half-built manor: Forge 3, Infirmary 3, Apothecary 2, Training Yard 1.</summary>
        public static Manor HalfManor()
        {
            var manor = new Manor();
            foreach (var building in HalfBuilt) manor.Build(building);
            return manor;
        }

        /// <summary>
        /// The Manor as it was finished before the deep-floor pass: every building at its last level but the raised
        /// ones (Forge and Infirmary 5, Apothecary 3), every class unlocked. The Pact's bands are set on it; the raised
        /// Manor and the legacy are measured against the Pact in DepthTargetTests.
        /// </summary>
        public static Manor FiveLevelManor()
        {
            var manor = FullManor();
            manor.Restore(BuildingId.Forge, 5);
            manor.Restore(BuildingId.Infirmary, 5);
            manor.Restore(BuildingId.Apothecary, 3);
            return manor;
        }

        /// <summary>Every building at its last level and every class unlocked.</summary>
        public static Manor FullManor()
        {
            var manor = new Manor();
            foreach (var info in ManorCatalog.All)
            {
                if (info.Id == BuildingId.Barracks) continue;
                while (!manor.IsMaxed(info.Id)) manor.Build(info.Id);
            }

            foreach (var info in HeroClassCatalog.All)
            {
                if (!manor.IsUnlocked(info.Id)) manor.Unlock(info.Id);
            }

            return manor;
        }

        /// <summary>The heirlooms of the first three bosses, as DESIGN's late-game family holds them.</summary>
        public static IReadOnlyList<HeirloomId> ThreeHeirlooms => new[] { HeirloomId.Gatekey, HeirloomId.HexThread, HeirloomId.ColossusMarrow };

        /// <summary>
        /// The mid-game loadout DESIGN's half-built manor family wears: an Epic
        /// weapon, a Rare armor and a Rare charm, all at +2. About a third of
        /// the Manor's combat power (see <see cref="GearTuning.FullManorPower"/>).
        /// </summary>
        /// <summary>Three Rare items at +0: the gear a family has by the time it has half a manor. The gene bands are measured on it.</summary>
        public static IReadOnlyList<GearItem> EarlyGear() => new[]
        {
            GearItem.Create("bone-handled-axe", GearRarity.Rare),
            GearItem.Create("gravemoss-mail", GearRarity.Rare),
            GearItem.Create("apothecarys-locket", GearRarity.Rare),
        };

        public static IReadOnlyList<GearItem> MidGear() => new[]
        {
            GearItem.Create("bone-handled-axe", GearRarity.Epic, 2),
            GearItem.Create("gravemoss-mail", GearRarity.Rare, 2),
            GearItem.Create("apothecarys-locket", GearRarity.Rare, 2),
        };

        /// <summary>The late-game loadout of the full-manor family: a Legendary weapon at +3, an Epic armor and an Epic charm at +3.</summary>
        public static IReadOnlyList<GearItem> LateGear() => new[]
        {
            GearItem.Create("bone-handled-axe", GearRarity.Legendary, 3),
            GearItem.Create("gravemoss-mail", GearRarity.Epic, 3),
            GearItem.Create("apothecarys-locket", GearRarity.Epic, 3),
        };

        /// <summary>The loadout of the three slots at Legendary +5, the most gear can ever add (for the cap checks and the report).</summary>
        public static IReadOnlyList<GearItem> MaxGear() => new[]
        {
            GearItem.Create("bone-handled-axe", GearRarity.Legendary, 5),
            GearItem.Create("gravemoss-mail", GearRarity.Legendary, 5),
            GearItem.Create("apothecarys-locket", GearRarity.Legendary, 5),
        };

        public static HeroProfile Profile(
            HeroClassId heroClass,
            IEnumerable<GeneId> genes = null,
            Manor manor = null,
            IEnumerable<HeirloomId> heirlooms = null,
            IEnumerable<CurseId> curses = null,
            GameModeId mode = GameModeId.Bloodline,
            IEnumerable<GearItem> gear = null,
            Pact pact = null,
            int might = 0)
        {
            var heir = HeirGenerator.Founder(1, new SeededRandom(1));
            return HeroProfileBuilder.For(heir, "Founder")
                .WithMight(might)
                .WithClass(heroClass)
                .WithGenes(genes ?? Array.Empty<GeneId>())
                .WithManor(manor ?? new Manor())
                .WithHeirlooms(heirlooms ?? Array.Empty<HeirloomId>())
                .WithCurses(curses ?? Array.Empty<CurseId>())
                .WithGear(gear)
                .WithPact(pact)
                .ForMode(mode)
                .Build();
        }
    }
}
