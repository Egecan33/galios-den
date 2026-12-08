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
        public void Gene_counts_are_15_55_30_percent()
        {
            var children = ManyChildren(LineageTestKit.Parent(GeneId.Lucky, GeneId.Stonehide));
            double Share(int count) => children.Count(c => c.Genes.Count == count) / (double)children.Count;

            Assert.That(Share(0), Is.EqualTo(0.15).Within(0.01));
            Assert.That(Share(1), Is.EqualTo(0.55).Within(0.015));
            Assert.That(Share(2), Is.EqualTo(0.30).Within(0.015));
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
        public void Giant_and_Tiny_never_meet()
        {
            var children = ManyChildren(LineageTestKit.Parent(GeneId.Giant))
                .Concat(ManyChildren(LineageTestKit.Parent(GeneId.Tiny), samples: 5000));
            Assert.That(children.Any(c => c.Genes.Contains(GeneId.Giant) && c.Genes.Contains(GeneId.Tiny)), Is.False);

            var strangers = Enumerable.Range(1, 3000).Select(s => HeirGenerator.Stranger(0, 2, new SeededRandom((ulong)s)));
            Assert.That(strangers.Any(h => h.Genes.Contains(GeneId.Giant) && h.Genes.Contains(GeneId.Tiny)), Is.False);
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
