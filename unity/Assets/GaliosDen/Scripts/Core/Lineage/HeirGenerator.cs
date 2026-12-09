using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// Breeds heirs exactly as unity/DESIGN.md says. Pure: every roll comes
    /// from the given <see cref="IRandom"/>, in a fixed order, so a seed
    /// always yields the same children.
    /// <para>
    /// Per child: class (the parent's 40% of the time, else any unlocked
    /// class), gene count (15% none, 55% one, 30% two), the inheritance roll
    /// (50%, only when the child has a gene slot and the parent has a gene),
    /// fresh genes by rarity weight, look, then a name no sibling has.
    /// </para>
    /// <para>
    /// The name comes from a <see cref="NamePack"/>: the pack of the game's
    /// language, or <see cref="Names.Classic"/> when none is given. A name is
    /// always one roll, so the pack never changes anything but the name.
    /// </para>
    /// </summary>
    public static class HeirGenerator
    {
        /// <summary>Generation 1: a Knight with no genes, a rolled look and the family's crest.</summary>
        public static Heir Founder(int id, IRandom random, NamePack names = null)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var look = RandomLook(random, random.Range(0, Look.CrestColors - 1));
            string name = (names ?? Names.Classic).PickGiven(random);
            return new Heir(id, Heir.NoParent, LineageTuning.FirstGeneration, name, HeroClassId.Knight,
                Array.Empty<GeneId>(), Array.Empty<GeneId>(), look);
        }

        /// <summary>
        /// An heir from outside the family, as the Daily Den hands out: any
        /// class, exactly <paramref name="geneCount"/> genes, never Haunted.
        /// </summary>
        public static Heir Stranger(int id, int geneCount, IRandom random, NamePack names = null)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (geneCount < 0 || geneCount > LineageTuning.MaxGenes) throw new ArgumentOutOfRangeException(nameof(geneCount));
            var classes = HeroClassCatalog.All;
            var heroClass = classes[random.Range(0, classes.Count - 1)].Id;
            var genes = new List<GeneId>(geneCount);
            FillGenes(genes, geneCount, false, random);
            var look = RandomLook(random, random.Range(0, Look.CrestColors - 1));
            string name = (names ?? Names.Classic).PickGiven(random);
            return new Heir(id, Heir.NoParent, LineageTuning.FirstGeneration, name, heroClass, genes, Array.Empty<GeneId>(), look);
        }

        /// <summary>
        /// The children offered when <paramref name="parent"/>'s story ends,
        /// with ids from <paramref name="firstId"/> up and unique names.
        /// </summary>
        public static IReadOnlyList<Heir> Children(Heir parent, int count, int firstId, IReadOnlyList<HeroClassId> unlockedClasses, IRandom random, NamePack names = null)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            var taken = new HashSet<string> { parent.Name };
            var children = new List<Heir>(count);
            for (int i = 0; i < count; i++)
            {
                var child = Child(parent, firstId + i, unlockedClasses, taken, random, names);
                taken.Add(child.Name);
                children.Add(child);
            }

            return children;
        }

        /// <summary>One child of <paramref name="parent"/>. Its name avoids <paramref name="takenNames"/>.</summary>
        public static Heir Child(Heir parent, int id, IReadOnlyList<HeroClassId> unlockedClasses, ICollection<string> takenNames, IRandom random, NamePack names = null)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (random == null) throw new ArgumentNullException(nameof(random));

            var heroClass = RollClass(parent.Class, unlockedClasses, random);

            int geneCount = RollGeneCount(random);
            var genes = new List<GeneId>(geneCount);
            if (geneCount > 0 && parent.Genes.Count > 0 && random.Percent(LineageTuning.InheritPercent))
            {
                genes.Add(parent.Genes[random.Range(0, parent.Genes.Count - 1)]);
            }

            FillGenes(genes, geneCount, true, random);

            var inherited = new List<GeneId>();
            foreach (var gene in genes)
            {
                if (Contains(parent.Genes, gene)) inherited.Add(gene);
            }

            var look = ChildLook(parent.Look, random);
            string name = (names ?? Names.Classic).PickGiven(random, takenNames);
            return new Heir(id, parent.Id, parent.Generation + 1, name, heroClass, genes, inherited, look);
        }

        /// <summary>The parent's class 40% of the time (when it is unlocked), otherwise any unlocked class.</summary>
        public static HeroClassId RollClass(HeroClassId parentClass, IReadOnlyList<HeroClassId> unlockedClasses, IRandom random)
        {
            if (unlockedClasses == null || unlockedClasses.Count == 0)
            {
                throw new ArgumentException("At least one class must be unlocked.", nameof(unlockedClasses));
            }

            bool followParent = random.Percent(LineageTuning.ParentClassPercent);
            if (followParent && Contains(unlockedClasses, parentClass)) return parentClass;
            return unlockedClasses[random.Range(0, unlockedClasses.Count - 1)];
        }

        /// <summary>0 to 3 by <see cref="LineageTuning.GeneCountWeights"/>.</summary>
        public static int RollGeneCount(IRandom random) => WeightedIndex(LineageTuning.GeneCountWeights, random);

        /// <summary>
        /// A gene that may join <paramref name="genes"/>, by rarity weight (drawn
        /// in whole tickets), or null when none can (never in practice: fifty
        /// genes, three slots).
        /// </summary>
        public static GeneId? RollGene(IReadOnlyList<GeneId> genes, bool hasParent, IRandom random)
        {
            var catalog = GeneCatalog.All;
            int total = 0;
            foreach (var info in catalog)
            {
                if (GeneCatalog.CanJoin(info.Id, genes, hasParent)) total += info.Tickets;
            }

            if (total == 0) return null;
            int roll = random.Range(1, total);
            foreach (var info in catalog)
            {
                if (!GeneCatalog.CanJoin(info.Id, genes, hasParent)) continue;
                roll -= info.Tickets;
                if (roll <= 0) return info.Id;
            }

            throw new InvalidOperationException("Weighted roll fell off the gene table.");
        }

        /// <summary>Every feature rolled; the crest is given because it belongs to the family.</summary>
        public static Look RandomLook(IRandom random, int crestColor) =>
            new Look(
                random.Range(0, Look.SkinTones - 1),
                random.Range(0, Look.HairColors - 1),
                random.Range(0, Look.HairStyles - 1),
                random.Range(0, Look.Beards - 1),
                random.Range(0, Look.EyeColors - 1),
                crestColor);

        /// <summary>
        /// Skin from the parent nudged by at most one step (kept inside the
        /// palette, never wrapped from darkest to lightest), hair colour from
        /// the parent 60% of the time, style, beard and eyes rolled, crest kept.
        /// </summary>
        public static Look ChildLook(Look parent, IRandom random)
        {
            int nudge = random.Range(-LineageTuning.SkinToneNudge, LineageTuning.SkinToneNudge);
            int skin = Math.Max(0, Math.Min(Look.SkinTones - 1, parent.skinTone + nudge));
            int hair = random.Percent(LineageTuning.HairFromParentPercent)
                ? parent.hairColor
                : random.Range(0, Look.HairColors - 1);
            return new Look(
                skin,
                hair,
                random.Range(0, Look.HairStyles - 1),
                random.Range(0, Look.Beards - 1),
                random.Range(0, Look.EyeColors - 1),
                parent.crestColor);
        }

        private static void FillGenes(List<GeneId> genes, int count, bool hasParent, IRandom random)
        {
            while (genes.Count < count)
            {
                var gene = RollGene(genes, hasParent, random);
                if (!gene.HasValue) return;
                genes.Add(gene.Value);
            }
        }

        private static int WeightedIndex(IReadOnlyList<int> weights, IRandom random)
        {
            int total = 0;
            foreach (int weight in weights) total += weight;
            int roll = random.Range(1, total);
            for (int i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0) return i;
            }

            return weights.Count - 1;
        }

        private static bool Contains<T>(IReadOnlyList<T> list, T item)
        {
            var comparer = EqualityComparer<T>.Default;
            for (int i = 0; i < list.Count; i++)
            {
                if (comparer.Equals(list[i], item)) return true;
            }

            return false;
        }
    }
}
