using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class BloodlineTests
    {
        private static HeirEnding Fall(int floor = 2, string killer = "Zombie", int gold = 50) =>
            new HeirEnding(HeirFate.Fell, floor, killer, gold, 0);

        [Test]
        public void A_new_family_starts_with_a_plain_knight()
        {
            var bloodline = Bloodline.Found(new TestNursery(), new SeededRandom(1));

            Assert.That(bloodline.Founder, Is.SameAs(bloodline.Current));
            Assert.That(bloodline.Generation, Is.EqualTo(1));
            Assert.That(bloodline.Current.Class, Is.EqualTo(HeroClassId.Knight));
            Assert.That(bloodline.Current.Genes, Is.Empty);
            Assert.That(bloodline.FamilyName, Is.Not.Empty);
            Assert.That(bloodline.AwaitingChoice, Is.False);
        }

        [Test]
        public void The_founders_look_comes_from_the_seed()
        {
            var a = Bloodline.Found(new TestNursery(), new SeededRandom(8)).Founder;
            var b = Bloodline.Found(new TestNursery(), new SeededRandom(8)).Founder;
            Assert.That(b.Look, Is.EqualTo(a.Look));
            Assert.That(b.Name, Is.EqualTo(a.Name));
        }

        [Test]
        public void Nothing_is_offered_while_the_heir_lives()
        {
            var bloodline = Bloodline.Found(new TestNursery(), new SeededRandom(1));
            Assert.Throws<InvalidOperationException>(() => bloodline.Offer(new SeededRandom(2)));
            Assert.Throws<InvalidOperationException>(() => bloodline.Choose(0));
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void The_nursery_decides_how_many_children_are_offered(int count)
        {
            var bloodline = Bloodline.Found(new TestNursery(count), new SeededRandom(1));
            bloodline.EndRun(Fall());
            Assert.That(bloodline.Offer(new SeededRandom(2)).Count, Is.EqualTo(count));
        }

        [Test]
        public void The_offer_stays_the_same_until_a_child_is_chosen()
        {
            var bloodline = Bloodline.Found(new TestNursery(), new SeededRandom(1));
            bloodline.EndRun(Fall());
            int household = bloodline.All.Count;

            var first = bloodline.Offer(new SeededRandom(2));
            var again = bloodline.Offer(new SeededRandom(777));

            Assert.That(again, Is.EqualTo(first));
            Assert.That(bloodline.PendingOffer, Is.EqualTo(first));
            Assert.That(bloodline.All.Count, Is.EqualTo(household), "children join the tree only when chosen");
        }

        [Test]
        public void Choosing_a_child_makes_it_current_and_the_siblings_stay_home()
        {
            var bloodline = Bloodline.Found(new TestNursery(4), new SeededRandom(1));
            var founder = bloodline.Current;
            bloodline.EndRun(Fall());
            var offer = bloodline.Offer(new SeededRandom(2));

            var chosen = bloodline.Choose(2);

            Assert.That(chosen, Is.SameAs(offer[2]));
            Assert.That(bloodline.Current, Is.SameAs(chosen));
            Assert.That(bloodline.Generation, Is.EqualTo(2));
            Assert.That(chosen.Fate, Is.EqualTo(HeirFate.Alive));
            Assert.That(offer.Where(c => c != chosen).All(c => c.Fate == HeirFate.StayedHome), Is.True);
            Assert.That(bloodline.Children(founder.Id).Where(c => offer.Contains(c)), Is.EquivalentTo(offer));
            Assert.That(bloodline.Children(founder.Id).Count, Is.EqualTo(offer.Count + FamilyTuning.FoundingChildrenAges.Count), "the founding children are there too");
            Assert.That(bloodline.PendingOffer, Is.Empty);
            Assert.That(founder.Fate, Is.EqualTo(HeirFate.Fell));
        }

        [Test]
        public void Rerolling_needs_nursery_two_and_happens_once_per_generation()
        {
            var plain = Bloodline.Found(new TestNursery(3, 0), new SeededRandom(1));
            plain.EndRun(Fall());
            plain.Offer(new SeededRandom(2));
            Assert.That(plain.CanReroll, Is.False);
            Assert.Throws<InvalidOperationException>(() => plain.Reroll(new SeededRandom(3)));

            var bloodline = Bloodline.Found(new TestNursery(4, 1), new SeededRandom(1));
            bloodline.EndRun(Fall());
            var first = bloodline.Offer(new SeededRandom(2));
            Assert.That(bloodline.CanReroll, Is.True);
            var second = bloodline.Reroll(new SeededRandom(3));
            Assert.That(second.Select(h => h.Name), Is.Not.EqualTo(first.Select(h => h.Name)));
            Assert.That(second.Select(h => h.Id), Is.EqualTo(first.Select(h => h.Id)), "a reroll reuses the offer's ids");
            Assert.That(bloodline.CanReroll, Is.False);

            bloodline.Choose(0);
            bloodline.EndRun(Fall());
            bloodline.Offer(new SeededRandom(4));
            Assert.That(bloodline.CanReroll, Is.True, "the reroll comes back with the next generation");
        }

        [Test]
        public void Retiring_lets_the_next_heir_be_chosen_while_the_current_one_lives()
        {
            var bloodline = Bloodline.Found(new TestNursery(), new SeededRandom(1));
            bloodline.Retire();
            Assert.That(bloodline.Current.Fate, Is.EqualTo(HeirFate.Retired));
            Assert.That(bloodline.Offer(new SeededRandom(2)).Count, Is.EqualTo(3));
            Assert.Throws<InvalidOperationException>(() => bloodline.EndRun(Fall()));
        }

        [Test]
        public void The_tree_stays_whole_across_thirty_generations()
        {
            var nursery = new TestNursery(3, 1);
            var bloodline = Bloodline.Found(nursery, new SeededRandom(42));
            var random = new SeededRandom(43);
            int offered = 0;

            for (int generation = 1; generation < 30; generation++)
            {
                nursery.ChildrenPerGeneration = 3 + generation % 3;
                if (generation % 2 == 0) bloodline.EndRun(new HeirEnding(HeirFate.Escaped, generation, null, 100, 100));
                else bloodline.EndRun(Fall(generation));
                var offer = bloodline.Offer(random);
                if (generation % 5 == 0) offer = bloodline.Reroll(random);
                offered += offer.Count;
                bloodline.Choose(random.Range(0, offer.Count - 1));
            }

            var line = bloodline.MainLine();
            Assert.That(bloodline.Generation, Is.EqualTo(30));
            Assert.That(line.Select(h => h.Generation), Is.EqualTo(Enumerable.Range(1, 30)));
            Assert.That(line[0], Is.SameAs(bloodline.Founder));
            Assert.That(line[29], Is.SameAs(bloodline.Current));
            Assert.That(bloodline.All.Count, Is.EqualTo(2 + FamilyTuning.FoundingChildrenAges.Count + offered), "the founding household and every child offered");
            Assert.That(bloodline.All.Select(h => h.Id).Distinct().Count(), Is.EqualTo(bloodline.All.Count));

            foreach (var heir in bloodline.All.Where(h => h.HasParent))
            {
                var parent = bloodline.ParentOf(heir);
                Assert.That(parent, Is.Not.Null);
                Assert.That(heir.Generation, Is.EqualTo(parent.Generation + 1));
                Assert.That(bloodline.Children(parent.Id), Does.Contain(heir));
            }

            for (int i = 0; i < line.Count - 1; i++)
            {
                var children = bloodline.Children(line[i].Id);
                Assert.That(children, Does.Contain(line[i + 1]));
                Assert.That(children.Count(c => c.Fate != HeirFate.StayedHome && (c.Generation > 2 || c.Descents > 0 || c == bloodline.Current || c.Fate != HeirFate.Alive)), Is.EqualTo(1), "exactly one child per generation was chosen (the founding children grow up at home)");
                Assert.That(line[i].Fate, Is.EqualTo(HeirFate.Fell).Or.EqualTo(HeirFate.Escaped));
            }

            var rebuilt = Bloodline.Restore(nursery, bloodline.FamilyName, bloodline.All, bloodline.Current.Id);
            Assert.That(rebuilt.MainLine().Select(h => h.Id), Is.EqualTo(line.Select(h => h.Id)));
        }

        [Test]
        public void A_broken_tree_is_refused()
        {
            var none = Array.Empty<GeneId>();
            var founder = new Heir(1, Heir.NoParent, 1, "Aras", HeroClassId.Knight, none, none, default);
            var orphan = new Heir(2, 9, 2, "Ece", HeroClassId.Knight, none, none, default);
            var skipped = new Heir(3, 1, 3, "Cem", HeroClassId.Knight, none, none, default);

            Assert.Throws<ArgumentException>(() => Bloodline.Restore(new TestNursery(), "Kaya", new[] { founder, orphan }, 1));
            Assert.Throws<ArgumentException>(() => Bloodline.Restore(new TestNursery(), "Kaya", new[] { founder, skipped }, 1));
            Assert.Throws<ArgumentException>(() => Bloodline.Restore(new TestNursery(), "Kaya", new[] { founder }, 5));
        }

        [Test]
        public void A_title_uses_the_first_gene_or_else_the_class()
        {
            var giant = new Heir(5, 1, 2, "Kaan", HeroClassId.Brute, new[] { GeneId.Giant, GeneId.Lucky }, Array.Empty<GeneId>(), default);
            var bard = new Heir(6, 1, 2, "Ece", HeroClassId.Bard, Array.Empty<GeneId>(), Array.Empty<GeneId>(), default);

            Assert.That(giant.Title, Is.EqualTo("Kaan the Giant"));
            Assert.That(bard.Title, Is.EqualTo("Ece the Bard"));
        }

        [Test]
        public void A_fall_reads_like_the_design_example()
        {
            var bloodline = LineageTestKit.FourGenerations();
            bloodline.EndRun(new HeirEnding(HeirFate.Fell, 6, "The Hexmother", 410, 0, new[] { BossId.Galio }));

            Assert.That(bloodline.Current.Story(), Is.EqualTo(
                "Defne the Eagle-Eyed, Duelist, generation 4. Beat Gatekeeper Gabalio. Fell to the Hexmother on floor 6 with 410 gold."));
        }

        [Test]
        public void An_escape_story_names_the_bosses_and_heirlooms()
        {
            var bloodline = LineageTestKit.FourGenerations();
            bloodline.EndRun(new HeirEnding(HeirFate.Escaped, 9, null, 1200, 1200,
                new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus }, new[] { HeirloomId.ColossusMarrow }));

            Assert.That(bloodline.Current.Story(), Is.EqualTo(
                "Defne the Eagle-Eyed, Duelist, generation 4. Beat Gatekeeper Gabalio, the Hexmother and Bone Colossus. " +
                "Brought home the Colossus Marrow. Escaped from floor 9 with 1200 gold."));
        }

        [Test]
        public void A_sibling_who_stayed_home_has_a_short_story()
        {
            var bloodline = Bloodline.Found(new TestNursery(3), new SeededRandom(1));
            bloodline.EndRun(Fall());
            var offer = bloodline.Offer(new SeededRandom(2));
            bloodline.Choose(0);

            Assert.That(offer[1].Story(), Does.EndWith("generation 2. Stayed home."));
        }

        /// <summary>Defne falls on floor 6 with 410 gold, keeps 41 through the vault, and her daughter Ece the Bard takes over.</summary>
        private static Bloodline AfterDefneFell()
        {
            var bloodline = LineageTestKit.FourGenerations();
            bloodline.EndRun(new HeirEnding(HeirFate.Fell, 6, "The Hexmother", 410, 41));
            bloodline.Offer(new SeededRandom(3));
            bloodline.Choose(0);
            return bloodline;
        }

        [Test]
        public void A_fallen_heir_walks_the_floor_where_they_fell()
        {
            var bloodline = AfterDefneFell();
            Assert.That(bloodline.ShadesOn(6).Select(h => h.Name), Is.EqualTo(new[] { "Defne" }));
            Assert.That(bloodline.ShadesOn(5), Is.Empty);
            Assert.That(bloodline.Get(4).GoldLost, Is.EqualTo(369));
        }

        [Test]
        public void A_shade_is_laid_to_rest_once_by_the_heir_who_beat_it()
        {
            var bloodline = AfterDefneFell();
            var defne = bloodline.LayToRest(4);

            Assert.That(defne.IsLaidToRest, Is.True);
            Assert.That(defne.LaidToRestBy, Is.EqualTo(bloodline.Current.Title));
            Assert.That(defne.Story(), Does.EndWith("Laid to rest by " + bloodline.Current.Title + "."));
            Assert.That(bloodline.ShadesOn(6), Is.Empty);
            Assert.Throws<InvalidOperationException>(() => bloodline.LayToRest(4));
            Assert.Throws<InvalidOperationException>(() => bloodline.LayToRest(1), "the founder never fell");
        }

        [Test]
        public void The_heir_who_beats_the_First_Keeper_ends_the_saga_once()
        {
            var bloodline = LineageTestKit.FourGenerations();
            Assert.That(bloodline.SagaEnded, Is.False);
            bloodline.EndSaga();
            Assert.That(bloodline.SagaEndedById, Is.EqualTo(4));

            bloodline.EndRun(new HeirEnding(HeirFate.Escaped, 15, null, 900, 900, new[] { BossId.FirstKeeper }));
            bloodline.Offer(new SeededRandom(1));
            bloodline.Choose(0);
            bloodline.EndSaga();
            Assert.That(bloodline.SagaEndedById, Is.EqualTo(4));
            Assert.That(bloodline.Get(4).Story(), Does.Contain("Beat the First Keeper."));
        }
    }
}
