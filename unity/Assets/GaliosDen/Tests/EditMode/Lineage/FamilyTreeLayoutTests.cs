using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The family tree's layout and the words the screens use for the living family.</summary>
    public sealed class FamilyTreeLayoutTests
    {
        /// <summary>A house left to itself for many steps of years: weddings, births and old age, sixty people and more.</summary>
        internal static Bloodline GrownHouse(int steps = 60, int seed = 3)
        {
            var house = Bloodline.Found(new TestNursery(), new SeededRandom((ulong)seed));
            var random = new SeededRandom((ulong)seed * 31 + 7);
            for (int i = 0; i < steps; i++) house.PassYears(random);
            return house;
        }

        [Test]
        public void A_grown_house_has_sixty_people_or_more()
        {
            var house = GrownHouse();
            Assert.That(house.All.Count, Is.GreaterThanOrEqualTo(60));
            Assert.That(house.All.Count(p => !p.IsBlood), Is.GreaterThan(5), "spouses married in");
        }

        [Test]
        public void Everyone_is_placed_once_on_their_generation_row_without_overlap()
        {
            var house = GrownHouse();
            var layout = FamilyTreeLayout.Of(house);

            Assert.That(layout.Nodes.Count, Is.EqualTo(house.All.Count));
            Assert.That(layout.Nodes.Select(n => n.Person.Id).Distinct().Count(), Is.EqualTo(house.All.Count));
            foreach (var row in layout.Nodes.GroupBy(n => n.Row))
            {
                var xs = row.Select(n => n.X).OrderBy(x => x).ToList();
                for (int i = 1; i < xs.Count; i++) Assert.That(xs[i] - xs[i - 1], Is.GreaterThanOrEqualTo(0.999), $"row {row.Key}");
            }

            foreach (var node in layout.Nodes)
            {
                Assert.That(node.X, Is.GreaterThanOrEqualTo(0.0).And.LessThanOrEqualTo(layout.Width));
                Assert.That(node.Row, Is.LessThan(layout.Rows));
            }
        }

        [Test]
        public void Spouses_sit_beside_their_partner_and_children_sit_a_row_below_under_the_couple()
        {
            var house = GrownHouse();
            var layout = FamilyTreeLayout.Of(house);
            foreach (var person in house.All.Where(p => p.IsBlood))
            {
                var node = layout.NodeOf(person.Id);
                var spouse = house.SpouseOf(person);
                if (spouse != null)
                {
                    var beside = layout.NodeOf(spouse.Id);
                    Assert.That(beside.MarriedIn, Is.True);
                    Assert.That(beside.Row, Is.EqualTo(node.Row));
                    Assert.That(beside.X - node.X, Is.EqualTo(1.0).Within(1e-9));
                }

                var children = house.ChildrenOf(person);
                if (children.Count == 0) continue;
                double centre = spouse != null ? node.X + 0.5 : node.X;
                var xs = children.Select(c => layout.NodeOf(c.Id).X + (house.SpouseOf(c) != null ? 0.5 : 0.0)).ToList();
                Assert.That(children.All(c => layout.NodeOf(c.Id).Row == node.Row + 1), Is.True);
                Assert.That(centre, Is.InRange(xs.Min() - 1e-9, xs.Max() + 1e-9), person.Name + "'s children sit under the couple");
            }

            int descents = layout.Links.Count(l => l.Kind == TreeLinkKind.Descent);
            int couples = layout.Links.Count(l => l.Kind == TreeLinkKind.Couple);
            Assert.That(descents, Is.EqualTo(house.All.Count(p => p.HasParent)));
            Assert.That(couples, Is.EqualTo(house.All.Count(p => !p.IsBlood && house.SpouseOf(p) != null)));
        }

        [Test]
        public void A_spouse_can_never_go_down_and_the_words_say_why()
        {
            var house = Bloodline.Found(new TestNursery(), new SeededRandom(5));
            var spouse = house.SpouseOf(house.Founder);
            var child = house.ChildrenOf(house.Founder)[0];

            Assert.That(FamilyWords.SendLock(house, house.Founder), Is.Null);
            Assert.That(FamilyWords.SendLock(house, spouse), Is.EqualTo("Married in: cannot go down"));
            Assert.That(FamilyWords.SendReason(house, spouse), Does.Contain("married into the house").And.Contain("Gabalio's Den"));
            Assert.That(FamilyWords.SendLock(house, child), Does.StartWith("Comes of age in"));
            Assert.That(FamilyWords.KinLine(spouse), Is.EqualTo("Married in from House " + spouse.House));
            Assert.That(FamilyWords.Relations(house, child), Does.StartWith("Child of " + house.Founder.Name + " and " + house.Called(spouse)));
            Assert.That(FamilyWords.Who(house, house.Founder), Does.StartWith(FamilyTuning.FounderAge + " years old"));
        }

        [Test]
        public void The_roster_puts_those_who_may_go_first_then_spouses_then_the_young()
        {
            var house = GrownHouse(30);
            var roster = FamilyWords.Roster(house);
            Assert.That(roster.Count, Is.EqualTo(house.Living.Count));
            int ready = house.Candidates().Count;
            Assert.That(roster.Take(ready).All(p => house.CheckSend(p) == SendCheck.Ok), Is.True);
            var rest = roster.Skip(ready).ToList();
            int firstYoung = rest.FindIndex(p => p.IsBlood);
            if (firstYoung >= 0) Assert.That(rest.Skip(firstYoung).All(p => p.IsBlood), Is.True, "spouses before the young");
        }

        [Test]
        public void Every_gene_says_where_it_came_from()
        {
            var house = GrownHouse(40);
            int fromOther = 0, trueBred = 0;
            foreach (var person in house.All)
            {
                foreach (var gene in person.Genes)
                {
                    string from = FamilyWords.Provenance(house, person, gene);
                    if (person.IsTrueBred(gene))
                    {
                        Assert.That(from, Is.EqualTo("TRUE-BRED"));
                        trueBred++;
                    }
                    else if (person.IsFromOtherParent(gene))
                    {
                        Assert.That(from, Is.EqualTo("FROM " + house.OtherParentOf(person).Name.ToUpperInvariant()));
                        fromOther++;
                    }
                    else if (person.IsInherited(gene)) Assert.That(from, Is.EqualTo("FROM " + house.ParentOf(person).Name.ToUpperInvariant()));
                    else Assert.That(from, Is.Null);
                }
            }

            Assert.That(fromOther, Is.GreaterThan(0));
            Assert.That(trueBred, Is.GreaterThan(0));
        }
    }
}
