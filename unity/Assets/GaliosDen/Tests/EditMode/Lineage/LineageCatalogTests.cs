using System;
using System.Linq;
using GaliosDen.Core.Lineage;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class LineageCatalogTests
    {
        [Test]
        public void Every_class_has_its_own_row()
        {
            foreach (HeroClassId id in Enum.GetValues(typeof(HeroClassId)))
            {
                var info = HeroClassCatalog.Get(id);
                Assert.That(info.Id, Is.EqualTo(id));
                Assert.That(info.FocusNeeded, Is.EqualTo(3));
                Assert.That(info.AbilityName, Is.Not.Empty);
                Assert.That(info.PassiveText, Is.Not.Empty);
            }

            Assert.That(HeroClassCatalog.All.Count, Is.EqualTo(Enum.GetValues(typeof(HeroClassId)).Length));
        }

        [TestCase(HeroClassId.Knight, 100, AbilityId.Bulwark, 0)]
        [TestCase(HeroClassId.Duelist, 80, AbilityId.Riposte, 300)]
        [TestCase(HeroClassId.Brute, 130, AbilityId.Quake, 700)]
        [TestCase(HeroClassId.Alchemist, 90, AbilityId.Transmute, 500)]
        [TestCase(HeroClassId.Bard, 90, AbilityId.Lullaby, 1000)]
        public void Class_table_matches_the_design(HeroClassId id, int hp, AbilityId ability, int unlockCost)
        {
            var info = HeroClassCatalog.Get(id);
            Assert.That(info.BaseHp, Is.EqualTo(hp));
            Assert.That(info.Ability, Is.EqualTo(ability));
            Assert.That(info.UnlockCost, Is.EqualTo(unlockCost));
            Assert.That(info.StartsUnlocked, Is.EqualTo(id == HeroClassId.Knight));
        }

        [Test]
        public void Every_gene_has_a_name_an_epithet_and_a_weight()
        {
            foreach (GeneId id in Enum.GetValues(typeof(GeneId)))
            {
                var info = GeneCatalog.Get(id);
                Assert.That(info.Id, Is.EqualTo(id));
                Assert.That(info.Epithet, Does.StartWith("the "));
                Assert.That(info.EffectText, Is.Not.Empty);
                Assert.That(info.LookText, Is.Not.Empty);
                Assert.That(info.RarityWeight, Is.Positive);
            }

            Assert.That(GeneCatalog.All.Count, Is.EqualTo(15));
        }

        [Test]
        public void Only_Giant_and_Tiny_exclude_each_other()
        {
            var genes = (GeneId[])Enum.GetValues(typeof(GeneId));
            foreach (var a in genes)
            {
                foreach (var b in genes)
                {
                    bool expected = a != b && !(a == GeneId.Giant && b == GeneId.Tiny) && !(a == GeneId.Tiny && b == GeneId.Giant);
                    Assert.That(GeneCatalog.Compatible(a, b), Is.EqualTo(expected), $"{a} + {b}");
                }
            }
        }

        [Test]
        public void Only_Haunted_needs_a_parent()
        {
            foreach (var info in GeneCatalog.All)
            {
                Assert.That(info.NeedsParent, Is.EqualTo(info.Id == GeneId.Haunted), info.Name);
            }
        }

        [TestCase(GeneId.ToneDeaf, 25)]
        [TestCase(GeneId.NightBlind, 35)]
        [TestCase(GeneId.MirrorHanded, 20)]
        [TestCase(GeneId.Giant, 0)]
        [TestCase(GeneId.Lucky, 0)]
        public void Gold_bonuses_match_the_design(GeneId id, int percent)
        {
            Assert.That(GeneCatalog.Get(id).GoldBonusPercent, Is.EqualTo(percent));
        }

        [Test]
        public void Names_are_plain_ascii_and_never_repeat()
        {
            Assert.That(Names.Given.Count, Is.GreaterThanOrEqualTo(40));
            Assert.That(Names.Given.Distinct().Count(), Is.EqualTo(Names.Given.Count));
            Assert.That(Names.Families.Distinct().Count(), Is.EqualTo(Names.Families.Count));
            foreach (var name in Names.Given.Concat(Names.Families))
            {
                Assert.That(name.All(c => c < 128 && char.IsLetter(c)), Is.True, name);
                Assert.That(char.IsUpper(name[0]), Is.True, name);
            }

            Assert.That(Names.Given, Does.Contain("Defne").And.Contain("Ruzgar").And.Contain("Ilgaz"));
        }
    }
}
