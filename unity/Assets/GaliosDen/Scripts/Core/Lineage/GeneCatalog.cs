using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Lineage
{
    /// <summary>One row of the gene table in unity/DESIGN.md, plus how often it is rolled.</summary>
    public sealed class GeneInfo
    {
        private readonly GeneId[] _excludes;

        internal GeneInfo(
            GeneId id,
            string name,
            string epithet,
            string effectText,
            string lookText,
            HeroModifier effects,
            int rarityWeight,
            double modelScale = 1,
            bool needsParent = false,
            params GeneId[] excludes)
        {
            if (rarityWeight <= 0) throw new ArgumentOutOfRangeException(nameof(rarityWeight));
            if (modelScale <= 0) throw new ArgumentOutOfRangeException(nameof(modelScale));
            Id = id;
            Name = name;
            Epithet = epithet;
            EffectText = effectText;
            LookText = lookText;
            Effects = effects ?? HeroModifier.None;
            RarityWeight = rarityWeight;
            ModelScale = modelScale;
            NeedsParent = needsParent;
            _excludes = excludes ?? Array.Empty<GeneId>();
        }

        public GeneId Id { get; }

        public string Name { get; }

        /// <summary>What the heir is called by: "the Eagle-Eyed". The first gene names the heir.</summary>
        public string Epithet { get; }

        public string EffectText { get; }

        /// <summary>How the gene shows on the model, for the heir card and the codex.</summary>
        public string LookText { get; }

        /// <summary>The effect as numbers, folded into the hero profile.</summary>
        public HeroModifier Effects { get; }

        public int GoldBonusPercent => Effects.RunGoldPercent;

        /// <summary>Relative chance to be rolled; rare genes have a small weight.</summary>
        public int RarityWeight { get; }

        /// <summary>Uniform scale of the hero model: Giant 1.3, Tiny 0.72.</summary>
        public double ModelScale { get; }

        /// <summary>Haunted: the gene is the parent's ghost, so an heir without a parent cannot carry it.</summary>
        public bool NeedsParent { get; }

        /// <summary>Genes that never share a body with this one.</summary>
        public IReadOnlyList<GeneId> Excludes => _excludes;
    }

    /// <summary>The fifteen genes. Rarity weights are this catalog's call; DESIGN only names the genes.</summary>
    public static class GeneCatalog
    {
        private static readonly GeneInfo[] Genes =
        {
            new GeneInfo(GeneId.EagleEye, "Eagle Eye", "the Eagle-Eyed",
                "Perfect window +40%", "Golden eyes, feather in the helmet",
                HeroModifier.None.WithWindows(1.4), 10),
            new GeneInfo(GeneId.IronGut, "Iron Gut", "the Iron-Gutted",
                "Health potions heal +50%", "Wide belt, rounder body",
                HeroModifier.None.WithPotionHeal(1.5), 10),
            new GeneInfo(GeneId.Lucky, "Lucky", "the Lucky",
                "Potion drops x1.5, Gold Rats twice as common", "A four-leaf charm",
                HeroModifier.None.WithPotionDrops(1.5).WithGoldRats(2), 8),
            new GeneInfo(GeneId.Stonehide, "Stonehide", "the Stonehide",
                "Takes 20% less damage", "Grey stony skin patches",
                HeroModifier.None.WithIncoming(0.8), 8),
            new GeneInfo(GeneId.Giant, "Giant", "the Giant",
                "Max HP +40%, Good window -20%", "Scale 1.3, heavier build",
                HeroModifier.None.WithMaxHp(40).WithWindows(1, 0.8), 8,
                modelScale: 1.3, excludes: new[] { GeneId.Tiny }),
            new GeneInfo(GeneId.Tiny, "Tiny", "the Tiny",
                "Max HP -30%, 25% of failed challenges whiff past you", "Scale 0.72, big head",
                HeroModifier.None.WithMaxHp(-30).WithDodge(GeneTuning.TinyDodgePercent), 8,
                modelScale: 0.72, excludes: new[] { GeneId.Giant }),
            new GeneInfo(GeneId.GlassCannon, "Glass Cannon", "the Glass Cannon",
                "Max HP -50%, counters deal 2x", "Crystal shoulders, pale skin",
                HeroModifier.None.WithMaxHp(-50).WithOutgoing(2), 6),
            new GeneInfo(GeneId.OldSoul, "Old Soul", "the Old Soul",
                "Max HP -15%, Perfect window +25%, Good window +15%", "Grey hair, long beard, slight hunch",
                HeroModifier.None.WithMaxHp(-15).WithWindows(1.25, 1.15), 8),
            new GeneInfo(GeneId.Hothead, "Hothead", "the Hothead",
                "Starts with 1 rage potion, rage gives +2 charges, takes 15% more damage", "Red skin, steam puffs",
                HeroModifier.None.WithRage(1, 2).WithIncoming(1.15), 8),
            new GeneInfo(GeneId.ToneDeaf, "Tone-Deaf", "the Tone-Deaf",
                "No beat or chant sounds, run gold +25%", "Earmuffs",
                HeroModifier.None.WithSilence().WithRunGold(25), 8),
            new GeneInfo(GeneId.NightBlind, "Night-Blind", "the Night-Blind",
                "Every ring fades halfway, run gold +35%", "Squinting eyes, lantern on the belt",
                HeroModifier.None.WithFadingRings().WithRunGold(35), 6),
            new GeneInfo(GeneId.Butterfingers, "Butterfingers", "the Butterfingered",
                "Potions slip 25% of the time, potion drops x1.6", "Bandaged hands",
                HeroModifier.None.WithPotionSlip(GeneTuning.ButterfingersSlipPercent).WithPotionDrops(1.6), 8),
            new GeneInfo(GeneId.MirrorHanded, "Mirror-Handed", "the Mirror-Handed",
                "Swipes are mirrored (the arrow left means swipe right), run gold +20%", "Armor worn on the other side",
                HeroModifier.None.WithMirroredSwipes().WithRunGold(20), 6),
            new GeneInfo(GeneId.SilverTongue, "Silver Tongue", "the Silver-Tongued",
                "Once per boss, under 50% HP: Bargain, pay 40% of carried gold and the boss lets you pass", "Fancy collar, earring",
                HeroModifier.None.WithBargain(), 5),
            new GeneInfo(GeneId.Haunted, "Haunted", "the Haunted",
                "The parent's ghost strikes for 15% of the enemy's max HP as each encounter starts", "A small ghost of the parent floats beside",
                HeroModifier.None.WithHaunt(GeneTuning.HauntStrikeFraction), 5,
                needsParent: true),
        };

        public static IReadOnlyList<GeneInfo> All => Genes;

        public static GeneInfo Get(GeneId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Genes.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Genes[index];
        }

        /// <summary>True when two different genes may share a body. Exclusions work both ways.</summary>
        public static bool Compatible(GeneId a, GeneId b)
        {
            if (a == b) return false;
            return !Contains(Get(a).Excludes, b) && !Contains(Get(b).Excludes, a);
        }

        /// <summary>True when <paramref name="gene"/> may join <paramref name="genes"/> on an heir.</summary>
        public static bool CanJoin(GeneId gene, IReadOnlyList<GeneId> genes, bool hasParent)
        {
            if (Get(gene).NeedsParent && !hasParent) return false;
            for (int i = 0; i < genes.Count; i++)
            {
                if (!Compatible(gene, genes[i])) return false;
            }

            return true;
        }

        private static bool Contains(IReadOnlyList<GeneId> list, GeneId gene)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == gene) return true;
            }

            return false;
        }
    }
}
