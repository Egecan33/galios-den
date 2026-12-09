using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class HeirGeneratorTests
    {
        private const int Samples = 20000;

        private static List<Heir> ManyChildren(Heir parent, IReadOnlyList<HeroClassId> classes = null, int samples = Samples)
        {
            classes = classes ?? TestNursery.AllClasses;
            var children = new List<Heir>(samples);
            for (int seed = 1; children.Count < samples; seed++)
            {
                children.AddRange(HeirGenerator.Children(parent, 5, 100, classes, new SeededRandom((ulong)seed)));
            }

            return children;
        }

        [Test]
        public void Children_are_the_next_generation_with_consecutive_ids()
        {
            var parent = LineageTestKit.Parent(GeneId.Lucky);
            var children = HeirGenerator.Children(parent, 4, 20, TestNursery.AllClasses, new SeededRandom(5));

            Assert.That(children.Select(c => c.Id), Is.EqualTo(new[] { 20, 21, 22, 23 }));
            Assert.That(children.All(c => c.ParentId == parent.Id && c.Generation == parent.Generation + 1), Is.True);
            Assert.That(children.All(c => c.Fate == HeirFate.Alive), Is.True);
        }

        [Test]
        public void A_child_follows_the_parents_class_40_percent_plus_its_share_of_the_random_pick()
        {
            var children = ManyChildren(LineageTestKit.Parent());
            double sameClass = children.Count(c => c.Class == HeroClassId.Duelist) / (double)children.Count;
            double other = children.Count(c => c.Class == HeroClassId.Bard) / (double)children.Count;

            Assert.That(sameClass, Is.EqualTo(0.40 + 0.60 / 5).Within(0.015));
            Assert.That(other, Is.EqualTo(0.60 / 5).Within(0.012));
        }

        [Test]
        public void A_child_is_only_born_into_unlocked_classes()
        {
            var unlocked = new[] { HeroClassId.Knight, HeroClassId.Bard };
            var children = ManyChildren(LineageTestKit.Parent(), unlocked, 4000);

            Assert.That(children.All(c => unlocked.Contains(c.Class)), Is.True);
            Assert.That(children.Count(c => c.Class == HeroClassId.Knight) / 4000.0, Is.EqualTo(0.5).Within(0.03));
        }

        [Test]
        public void Gene_counts_are_10_45_35_10_percent()
        {
            var children = ManyChildren(LineageTestKit.Parent(GeneId.Lucky, GeneId.Stonehide));
            double Share(int count) => children.Count(c => c.Genes.Count == count) / (double)children.Count;

            Assert.That(Share(0), Is.EqualTo(0.10).Within(0.01));
            Assert.That(Share(1), Is.EqualTo(0.45).Within(0.015));
            Assert.That(Share(2), Is.EqualTo(0.35).Within(0.015));
            Assert.That(Share(3), Is.EqualTo(0.10).Within(0.01));
            Assert.That(children.Max(c => c.Genes.Count), Is.EqualTo(LineageTuning.MaxGenes));
        }

        [Test]
        public void Fresh_genes_follow_the_kind_weights()
        {
            // Tickets: 17 gifts x 2, 16 burdens x 4 and 3 rare ones x 1, 26 quirks x 5 = 231.
            var first = ManyChildren(LineageTestKit.Parent()).Where(c => c.Genes.Count > 0).Select(c => GeneCatalog.Get(c.Genes[0]).Kind).ToList();
            double Share(GeneKind kind) => first.Count(k => k == kind) / (double)first.Count;

            Assert.That(GeneCatalog.All.Sum(g => g.Tickets), Is.EqualTo(231));
            Assert.That(Share(GeneKind.Gift), Is.EqualTo(34 / 231.0).Within(0.012));
            Assert.That(Share(GeneKind.Burden), Is.EqualTo(67 / 231.0).Within(0.015));
            Assert.That(Share(GeneKind.Quirk), Is.EqualTo(130 / 231.0).Within(0.015));
        }

        [Test]
        public void Every_gene_is_born_sooner_or_later()
        {
            var seen = ManyChildren(LineageTestKit.Parent()).SelectMany(c => c.Genes).Distinct().Count();
            Assert.That(seen, Is.EqualTo(62));
        }

        [Test]
        public void A_child_with_a_gene_slot_inherits_about_half_the_time()
        {
            // Haunted is rare, so a fresh roll seldom matches it by chance and
            // the share stays close to the 50% inheritance roll.
            var children = ManyChildren(LineageTestKit.Parent(GeneId.Haunted)).Where(c => c.Genes.Count > 0).ToList();
            double inherited = children.Count(c => c.IsInherited(GeneId.Haunted)) / (double)children.Count;

            Assert.That(inherited, Is.InRange(0.49, 0.57));
        }

        [Test]
        public void Inherited_genes_are_always_the_parents()
        {
            var parent = LineageTestKit.Parent(GeneId.EagleEye, GeneId.Lucky);
            var children = ManyChildren(parent, samples: 5000);

            foreach (var child in children)
            {
                foreach (var gene in child.Genes)
                {
                    Assert.That(child.IsInherited(gene), Is.EqualTo(parent.Genes.Contains(gene)));
                }
            }

            Assert.That(children.Any(c => c.InheritedGenes.Count == 2), Is.True, "two inherited genes are rare but possible");
        }

        [Test]
        public void A_parent_without_genes_passes_none_on()
        {
            var children = ManyChildren(LineageTestKit.Parent(), samples: 3000);
            Assert.That(children.All(c => c.InheritedGenes.Count == 0), Is.True);
        }

        [Test]
        public void Excluded_pairs_never_meet()
        {
            var parents = GeneCatalog.ExclusionPairs.Select(p => LineageTestKit.Parent(p.First)).ToList();
            var children = parents.SelectMany(p => ManyChildren(p, samples: 4000)).ToList();
            var strangers = Enumerable.Range(1, 4000).Select(s => HeirGenerator.Stranger(0, 3, new SeededRandom((ulong)s))).ToList();

            foreach (var pair in GeneCatalog.ExclusionPairs)
            {
                Assert.That(children.Concat(strangers).Any(h => h.Genes.Contains(pair.First) && h.Genes.Contains(pair.Second)), Is.False, pair.ToString());
            }

            Assert.That(children.Any(c => c.Genes.Count == 3), Is.True);
            Assert.Throws<ArgumentException>(() =>
                new Heir(7, 3, 4, "Kaan", HeroClassId.Knight, new[] { GeneId.Sleepy, GeneId.Restless }, Array.Empty<GeneId>(), default));
        }

        [Test]
        public void An_heir_carries_at_most_three_genes()
        {
            Assert.That(HeirGenerator.Stranger(0, 3, new SeededRandom(4)).Genes.Count, Is.EqualTo(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => HeirGenerator.Stranger(0, 4, new SeededRandom(4)));
            Assert.Throws<ArgumentException>(() => new Heir(7, 3, 4, "Kaan", HeroClassId.Knight,
                new[] { GeneId.EagleEye, GeneId.Lucky, GeneId.Stonehide, GeneId.IronGut }, Array.Empty<GeneId>(), default));
        }

        [Test]
        public void A_child_carries_the_combos_its_genes_form()
        {
            var child = new Heir(8, 7, 5, "Ece", HeroClassId.Bard, new[] { GeneId.Haunted, GeneId.GhostTouched, GeneId.NightBlind },
                new[] { GeneId.Haunted }, default);
            Assert.That(child.Combos, Is.EqualTo(new[] { GeneComboId.SecondSight, GeneComboId.Medium }));
        }

        [Test]
        public void Haunted_comes_only_with_a_parent()
        {
            var strangers = Enumerable.Range(1, 3000).Select(s => HeirGenerator.Stranger(0, 2, new SeededRandom((ulong)s))).ToList();
            Assert.That(strangers.Any(h => h.Genes.Contains(GeneId.Haunted)), Is.False);
            Assert.That(strangers.All(h => h.Genes.Count == 2 && !h.HasParent), Is.True);

            Assert.That(ManyChildren(LineageTestKit.Parent()).Any(c => c.Genes.Contains(GeneId.Haunted)), Is.True);
            Assert.Throws<ArgumentException>(() =>
                new Heir(1, Heir.NoParent, 1, "Ada", HeroClassId.Knight, new[] { GeneId.Haunted }, Array.Empty<GeneId>(), default));
        }

        [Test]
        public void Siblings_never_share_a_name_or_the_parents()
        {
            var parent = LineageTestKit.Parent();
            for (int seed = 1; seed <= 2000; seed++)
            {
                var names = HeirGenerator.Children(parent, 5, 10, TestNursery.AllClasses, new SeededRandom((ulong)seed))
                    .Select(c => c.Name).ToList();
                Assert.That(names.Distinct().Count(), Is.EqualTo(5));
                Assert.That(names, Does.Not.Contain(parent.Name));
            }
        }

        [Test]
        public void A_child_looks_like_the_parent()
        {
            var parent = LineageTestKit.Parent();
            var children = ManyChildren(parent);

            Assert.That(children.All(c => c.Look.crestColor == parent.Look.crestColor), Is.True);
            Assert.That(children.All(c => Math.Abs(c.Look.skinTone - parent.Look.skinTone) <= 1), Is.True);
            double sameHair = children.Count(c => c.Look.hairColor == parent.Look.hairColor) / (double)children.Count;
            Assert.That(sameHair, Is.EqualTo(0.60 + 0.40 / Look.HairColors).Within(0.015));
            Assert.That(children.Select(c => c.Look.hairStyle).Distinct().Count(), Is.EqualTo(Look.HairStyles));
        }

        [Test]
        public void Skin_tone_stays_inside_the_palette_at_its_edges()
        {
            var pale = new Heir(7, 3, 4, "Kaan", HeroClassId.Knight, Array.Empty<GeneId>(), Array.Empty<GeneId>(), new Look(0, 0, 0, 0, 0, 0));
            var children = ManyChildren(pale, samples: 3000);
            Assert.That(children.All(c => c.Look.skinTone == 0 || c.Look.skinTone == 1), Is.True);
        }

        [Test]
        public void The_same_seed_breeds_the_same_children()
        {
            var parent = LineageTestKit.Parent(GeneId.Hothead);
            string Describe(IEnumerable<Heir> heirs) =>
                string.Join("|", heirs.Select(h => $"{h.Name} {h.Class} {string.Join("+", h.Genes)} {h.Look.skinTone}{h.Look.hairColor}{h.Look.eyeColor}"));

            var first = HeirGenerator.Children(parent, 5, 1, TestNursery.AllClasses, new SeededRandom(99));
            var second = HeirGenerator.Children(parent, 5, 1, TestNursery.AllClasses, new SeededRandom(99));
            var other = HeirGenerator.Children(parent, 5, 1, TestNursery.AllClasses, new SeededRandom(100));

            Assert.That(Describe(second), Is.EqualTo(Describe(first)));
            Assert.That(Describe(other), Is.Not.EqualTo(Describe(first)));
        }

        [Test]
        public void The_founder_is_a_plain_knight()
        {
            var founder = HeirGenerator.Founder(1, new SeededRandom(3));
            Assert.That(founder.Class, Is.EqualTo(HeroClassId.Knight));
            Assert.That(founder.Genes, Is.Empty);
            Assert.That(founder.Generation, Is.EqualTo(1));
            Assert.That(founder.ParentId, Is.EqualTo(Heir.NoParent));
        }
    }
}
