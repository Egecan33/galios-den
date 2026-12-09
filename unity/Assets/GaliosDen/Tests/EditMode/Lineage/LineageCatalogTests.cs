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

        [TestCase(HeroClassId.Knight, 100, AbilityId.Bulwark, 0, 3, 1.0)]
        [TestCase(HeroClassId.Duelist, 100, AbilityId.Riposte, 300, 4, 1.0)]
        [TestCase(HeroClassId.Brute, 125, AbilityId.Quake, 700, 2, 1.5)]
        [TestCase(HeroClassId.Alchemist, 125, AbilityId.Transmute, 500, 3, 1.0)]
        [TestCase(HeroClassId.Bard, 125, AbilityId.Lullaby, 1000, 3, 1.0)]
        public void Class_table_matches_the_design(HeroClassId id, int hp, AbilityId ability, int unlockCost, int chainBeats, double chainHitScale)
        {
            var info = HeroClassCatalog.Get(id);
            Assert.That(info.BaseHp, Is.EqualTo(hp));
            Assert.That(info.Ability, Is.EqualTo(ability));
            Assert.That(info.UnlockCost, Is.EqualTo(unlockCost));
            Assert.That(info.StartsUnlocked, Is.EqualTo(id == HeroClassId.Knight));
            Assert.That(info.ChainBeats, Is.EqualTo(chainBeats));
            Assert.That(info.ChainHitScale, Is.EqualTo(chainHitScale));
        }

        [Test]
        public void Every_gene_has_its_own_row_with_texts()
        {
            foreach (GeneId id in Enum.GetValues(typeof(GeneId)))
            {
                var info = GeneCatalog.Get(id);
                Assert.That(info.Id, Is.EqualTo(id));
                Assert.That(info.Name, Is.Not.Empty);
                Assert.That(info.Epithet, Does.StartWith("the "));
                Assert.That(info.EffectText, Is.Not.Empty);
                Assert.That(info.LookText, Is.Not.Null);
            }

            Assert.That(GeneCatalog.All.Count, Is.EqualTo(62));
            Assert.That(GeneCatalog.All.Select(g => g.Name).Distinct().Count(), Is.EqualTo(62));
            Assert.That(GeneCatalog.All.Select(g => g.Epithet).Distinct().Count(), Is.EqualTo(62));
        }

        [Test]
        public void Genes_come_in_fifteen_gifts_fifteen_burdens_and_twenty_quirks_then_the_later_batches()
        {
            var kinds = GeneCatalog.All.Select(g => g.Kind).ToArray();
            Assert.That(kinds.Take(15), Is.All.EqualTo(GeneKind.Gift));
            Assert.That(kinds.Skip(15).Take(15), Is.All.EqualTo(GeneKind.Burden));
            Assert.That(kinds.Skip(30).Take(20), Is.All.EqualTo(GeneKind.Quirk));

            // Saved ids only grow at the end, so the later ten are a batch of every kind: 2 gifts, 2 burdens, 6 quirks.
            var later = kinds.Skip(50).Take(10).ToArray();
            Assert.That(later.Take(2), Is.All.EqualTo(GeneKind.Gift));
            Assert.That(later.Skip(2).Take(2), Is.All.EqualTo(GeneKind.Burden));
            Assert.That(later.Skip(4), Is.All.EqualTo(GeneKind.Quirk));

            // Then the two rare senses, both burdens.
            Assert.That(kinds.Skip(60), Is.All.EqualTo(GeneKind.Burden));
            Assert.That(kinds.Length, Is.EqualTo(62));
            Assert.That((int)GeneId.Gentle, Is.EqualTo(49), "the first fifty keep their saved order");
        }

        [TestCase(GeneKind.Gift, 1.0, 2)]
        [TestCase(GeneKind.Burden, 2.0, 4)]
        [TestCase(GeneKind.Quirk, 2.5, 5)]
        public void Weight_comes_from_the_kind(GeneKind kind, double weight, int tickets)
        {
            foreach (var info in GeneCatalog.All.Where(g => g.Kind == kind && !g.IsRare))
            {
                Assert.That(info.RarityWeight, Is.EqualTo(weight), info.Name);
                Assert.That(info.Tickets, Is.EqualTo(tickets), info.Name);
            }
        }

        [Test]
        public void The_heavy_senses_are_rare_rolls_with_two_tickets_each()
        {
            var rare = GeneCatalog.All.Where(g => g.IsRare).Select(g => g.Id).ToArray();
            Assert.That(rare, Is.EqualTo(new[] { GeneId.Nearsighted, GeneId.WordBlind, GeneId.TopsyTurvy }));
            foreach (var id in rare)
            {
                var info = GeneCatalog.Get(id);
                Assert.That(info.Tickets, Is.EqualTo(GeneTuning.RareTickets));
                Assert.That(info.Tickets, Is.EqualTo(2));
                Assert.That(info.IsViewOnly, Is.True, "a sense changes the picture, never the rules");
                Assert.That(info.GoldBonusPercent, Is.GreaterThanOrEqualTo(40), "a heavy sense pays well");
                Assert.That(info.EffectText, Does.StartWith("Rare. "));
            }
        }

        [Test]
        public void Exactly_the_six_design_pairs_exclude_each_other()
        {
            var pairs = new[]
            {
                (GeneId.Giant, GeneId.Tiny), (GeneId.Sleepy, GeneId.Restless), (GeneId.EarlyRiser, GeneId.LateBloomer),
                (GeneId.Lightfoot, GeneId.HeavyStep), (GeneId.SteadyHands, GeneId.ShakyHands), (GeneId.Hothead, GeneId.Teetotaler),
            };
            var genes = (GeneId[])Enum.GetValues(typeof(GeneId));
            foreach (var a in genes)
            {
                foreach (var b in genes)
                {
                    bool excluded = pairs.Any(p => (p.Item1 == a && p.Item2 == b) || (p.Item1 == b && p.Item2 == a));
                    Assert.That(GeneCatalog.Compatible(a, b), Is.EqualTo(a != b && !excluded), $"{a} + {b}");
                }
            }

            Assert.That(GeneCatalog.ExclusionPairs.Count, Is.EqualTo(6));
            Assert.That(GeneCatalog.Get(GeneId.Giant).Excludes, Is.EqualTo(new[] { GeneId.Tiny }));
            Assert.That(GeneCatalog.Get(GeneId.Teetotaler).Excludes, Is.EqualTo(new[] { GeneId.Hothead }));
            Assert.That(GeneCatalog.Get(GeneId.EagleEye).Excludes, Is.Empty);
        }

        [Test]
        public void Only_Haunted_needs_a_parent()
        {
            foreach (var info in GeneCatalog.All)
            {
                Assert.That(info.NeedsParent, Is.EqualTo(info.Id == GeneId.Haunted), info.Name);
            }

            Assert.That(GeneCatalog.CanJoin(GeneId.Haunted, Array.Empty<GeneId>(), hasParent: false), Is.False);
            Assert.That(GeneCatalog.CanJoin(GeneId.Haunted, Array.Empty<GeneId>(), hasParent: true), Is.True);
            Assert.That(GeneCatalog.CanJoin(GeneId.Tiny, new[] { GeneId.EagleEye, GeneId.Giant }, true), Is.False);
        }

        [Test]
        public void View_genes_are_burdens_that_only_pay_gold()
        {
            var view = new[] { GeneId.ToneDeaf, GeneId.Colorblind, GeneId.Nearsighted, GeneId.Optimist, GeneId.Squeamish, GeneId.Daydreamer, GeneId.Seasick, GeneId.WordBlind, GeneId.TopsyTurvy };
            foreach (var info in GeneCatalog.All)
            {
                Assert.That(info.IsViewOnly, Is.EqualTo(view.Contains(info.Id)), info.Name);
                if (!info.IsViewOnly) continue;
                Assert.That(info.Kind, Is.EqualTo(GeneKind.Burden), info.Name);
                Assert.That(info.Effects.Perception, Is.Not.EqualTo(Perception.None), info.Name);
                Assert.That(info.GoldBonusPercent, Is.Positive, info.Name);
            }
        }

        [Test]
        public void Every_burden_pays_and_no_gift_does()
        {
            foreach (var info in GeneCatalog.All)
            {
                if (info.Kind == GeneKind.Burden) Assert.That(info.GoldBonusPercent, Is.Positive, info.Name);
                if (info.Kind == GeneKind.Gift) Assert.That(info.GoldBonusPercent, Is.Zero, info.Name);
            }
        }

        [TestCase(GeneId.ToneDeaf, 25)]
        [TestCase(GeneId.NightBlind, 45)]
        [TestCase(GeneId.Butterfingers, 10)]
        [TestCase(GeneId.MirrorHanded, 20)]
        [TestCase(GeneId.Colorblind, 20)]
        [TestCase(GeneId.Nearsighted, 40)]
        [TestCase(GeneId.WordBlind, 45)]
        [TestCase(GeneId.TopsyTurvy, 50)]
        [TestCase(GeneId.Optimist, 25)]
        [TestCase(GeneId.Squeamish, 15)]
        [TestCase(GeneId.Clumsy, 15)]
        [TestCase(GeneId.Daydreamer, 20)]
        [TestCase(GeneId.Seasick, 20)]
        [TestCase(GeneId.CursedBlood, 60)]
        [TestCase(GeneId.ThinSkinned, 30)]
        [TestCase(GeneId.ShakyHands, 35)]
        [TestCase(GeneId.Restless, 80)]
        [TestCase(GeneId.Sleepy, -15)]
        [TestCase(GeneId.Hoarder, -15)]
        [TestCase(GeneId.Giant, 0)]
        [TestCase(GeneId.Lucky, 0)]
        public void Gold_bonuses_match_the_design(GeneId id, int percent)
        {
            Assert.That(GeneCatalog.Get(id).GoldBonusPercent, Is.EqualTo(percent));
        }

        [Test]
        public void Only_Giant_and_Tiny_change_the_model_scale()
        {
            foreach (var info in GeneCatalog.All)
            {
                double expected = info.Id == GeneId.Giant ? 1.3 : info.Id == GeneId.Tiny ? 0.72 : 1;
                Assert.That(info.ModelScale, Is.EqualTo(expected), info.Name);
            }
        }

        [TestCase(GeneComboId.Mountain, GeneId.Giant, GeneId.Glutton)]
        [TestCase(GeneComboId.Sparrow, GeneId.Tiny, GeneId.Lightfoot)]
        [TestCase(GeneComboId.Virtuoso, GeneId.EagleEye, GeneId.PerfectPitch)]
        [TestCase(GeneComboId.SecondSight, GeneId.NightBlind, GeneId.GhostTouched)]
        [TestCase(GeneComboId.LostInFog, GeneId.Colorblind, GeneId.Daydreamer)]
        [TestCase(GeneComboId.Wildfire, GeneId.Hothead, GeneId.Berserker)]
        [TestCase(GeneComboId.Elder, GeneId.OldSoul, GeneId.Sleepy)]
        [TestCase(GeneComboId.LastStand, GeneId.GlassCannon, GeneId.Stubborn)]
        [TestCase(GeneComboId.Medium, GeneId.Haunted, GeneId.GhostTouched)]
        [TestCase(GeneComboId.TreasureNose, GeneId.Lucky, GeneId.Magpie)]
        [TestCase(GeneComboId.Charmer, GeneId.SilverTongue, GeneId.Optimist)]
        [TestCase(GeneComboId.Scribe, GeneId.Bookworm, GeneId.SteadyHands)]
        public void A_combo_forms_from_its_two_genes_in_either_order(GeneComboId combo, GeneId a, GeneId b)
        {
            var info = GeneComboCatalog.Get(combo);
            Assert.That(info.Id, Is.EqualTo(combo));
            Assert.That(info.Name, Is.Not.Empty);
            Assert.That(info.BonusText, Is.Not.Empty);
            Assert.That(GeneCatalog.Compatible(a, b), Is.True, "a combo must be breedable");
            Assert.That(GeneComboCatalog.CombosFor(new[] { a, b }), Is.EqualTo(new[] { combo }));
            Assert.That(GeneComboCatalog.CombosFor(new[] { b, a }), Is.EqualTo(new[] { combo }));
            Assert.That(GeneComboCatalog.CombosFor(new[] { a }), Is.Empty);
            Assert.That(GeneComboCatalog.CombosFor(new[] { b }), Is.Empty);
            Assert.That(GeneComboCatalog.CombosWith(a), Does.Contain(combo));
        }

        [Test]
        public void Combos_are_sixteen_distinct_pairs()
        {
            Assert.That(GeneComboCatalog.All.Count, Is.EqualTo(16));
            var pairs = GeneComboCatalog.All.Select(c => c.Genes.First < c.Genes.Second
                ? (c.Genes.First, c.Genes.Second)
                : (c.Genes.Second, c.Genes.First)).ToArray();
            Assert.That(pairs.Distinct().Count(), Is.EqualTo(16));
            Assert.That((int)GeneComboId.Scribe, Is.EqualTo(11), "the first twelve keep their saved order");
        }

        [Test]
        public void Three_genes_can_form_two_combos_and_unrelated_genes_none()
        {
            Assert.That(GeneComboCatalog.CombosFor(new[] { GeneId.Haunted, GeneId.GhostTouched, GeneId.NightBlind }),
                Is.EqualTo(new[] { GeneComboId.SecondSight, GeneComboId.Medium }));
            Assert.That(GeneComboCatalog.CombosFor(new[] { GeneId.Giant, GeneId.Lucky, GeneId.Stonehide }), Is.Empty);
            Assert.That(GeneComboCatalog.CombosFor(Array.Empty<GeneId>()), Is.Empty);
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
