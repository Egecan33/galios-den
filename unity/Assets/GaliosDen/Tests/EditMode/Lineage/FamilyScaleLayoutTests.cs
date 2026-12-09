using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The tree's views on old, crowded houses (<see cref="BigHouse"/>, 4 to 16
    /// generations): nothing overlaps, every living person is drawn, the stubs
    /// and folded rows hold exactly the people they claim, and a cousin of a
    /// cadet branch sits on the row their age fits.
    /// </summary>
    public sealed class FamilyScaleLayoutTests
    {
        private static readonly int[] Houses = { 4, 8, 12, 16 };
        private static readonly Dictionary<int, Progression> Grown = new Dictionary<int, Progression>();

        internal static Progression House(int generations)
        {
            if (Grown.TryGetValue(generations, out var family)) return family;
            family = new Progression();
            BigHouse.Grow(family, generations, generations);
            Grown[generations] = family;
            return family;
        }

        private static IEnumerable<TestCaseData> Cases()
        {
            foreach (int g in Houses)
            foreach (var view in new[] { TreeView.Living, TreeView.Line, TreeView.All })
                yield return new TestCaseData(g, view).SetName($"House of {g} generations, {view}");
        }

        [TestCaseSource(nameof(Houses))]
        public void A_big_house_has_its_generations_and_a_crowd(int generations)
        {
            var bloodline = House(generations).Bloodline;
            TestContext.WriteLine($"{generations}: people {bloodline.All.Count}, living blood {bloodline.LivingBlood}, living {bloodline.Living.Count}, married in {bloodline.All.Count(p => !p.IsBlood)}, can go {bloodline.Candidates().Count}, cadets {bloodline.All.Count(p => p.Kin == Kin.Cadet)}");
            Assert.That(BigHouse.Rows(bloodline), Is.GreaterThanOrEqualTo(generations));
            Assert.That(bloodline.All.Any(p => p.Kin == Kin.Cadet && p.IsAlive), Is.True, "a cousin came home");
            if (generations >= 8) Assert.That(bloodline.LivingBlood, Is.GreaterThanOrEqualTo(8), "a crowded house");
        }

        [TestCaseSource(nameof(Cases))]
        public void Nothing_overlaps_and_everyone_is_accounted_for(int generations, TreeView view)
        {
            var bloodline = House(generations).Bloodline;
            var layout = FamilyTreeLayout.Of(bloodline, view, null, false);
            foreach (var row in layout.Nodes.GroupBy(n => n.Row))
            {
                var xs = row.Select(n => n.X).OrderBy(x => x).ToList();
                for (int i = 1; i < xs.Count; i++) Assert.That(xs[i] - xs[i - 1], Is.GreaterThanOrEqualTo(0.999), $"row {row.Key}");
            }

            foreach (var node in layout.Nodes)
            {
                Assert.That(node.Row, Is.InRange(0, layout.Rows - 1));
                Assert.That(node.X, Is.InRange(0.0, layout.Width));
            }

            Assert.That(layout.PeopleShown + layout.PeopleInStubs + layout.PeopleInFoldedRows, Is.EqualTo(bloodline.All.Count));
            Assert.That(layout.FoldedRows.Sum(r => r.People), Is.EqualTo(layout.PeopleInFoldedRows), "the strip counts everyone it folds");
            Assert.That(layout.Nodes.Count(n => !n.IsStub), Is.EqualTo(layout.PeopleShown));
            if (view == TreeView.All)
            {
                Assert.That(layout.PeopleShown, Is.EqualTo(bloodline.All.Count));
                Assert.That(layout.FoldedRows, Is.Empty);
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Every_stub_holds_exactly_the_people_it_claims(int generations, TreeView view)
        {
            var bloodline = House(generations).Bloodline;
            var layout = FamilyTreeLayout.Of(bloodline, view, null, true);
            foreach (var stub in layout.Stubs)
            {
                int expected;
                if (stub.Person.Id == stub.FoldedBy) expected = Count(bloodline, stub.Person);
                else
                {
                    var parent = bloodline.Get(stub.FoldedBy);
                    expected = bloodline.ChildrenOf(parent).Where(c => layout.NodeOf(c.Id) == null).Sum(c => Count(bloodline, c));
                }

                Assert.That(stub.Folded, Is.EqualTo(expected), "stub under " + stub.FoldedBy);
                if (view == TreeView.Living) Assert.That(Below(bloodline, layout, stub).Any(p => p.IsAlive), Is.False, "the living view never folds someone alive");
            }

            // Opening every stub, again and again, brings the whole house back.
            var opened = new HashSet<int>();
            for (int i = 0; i < 64 && layout.Stubs.Any(); i++)
            {
                foreach (var stub in layout.Stubs) opened.Add(stub.FoldedBy);
                layout = FamilyTreeLayout.Of(bloodline, view, opened, true);
            }

            Assert.That(layout.PeopleShown, Is.EqualTo(bloodline.All.Count));
        }

        [TestCaseSource(nameof(Houses))]
        public void The_living_view_draws_every_living_person_and_the_heir(int generations)
        {
            var bloodline = House(generations).Bloodline;
            var layout = FamilyTreeLayout.Of(bloodline, TreeView.Living, null, false);
            foreach (var person in bloodline.Living) Assert.That(layout.NodeOf(person.Id), Is.Not.Null, person.Name + " is alive but not drawn");
            Assert.That(layout.NodeOf(bloodline.Current.Id), Is.Not.Null);
            var all = FamilyTreeLayout.Of(bloodline);
            TestContext.WriteLine($"{generations}: living view {layout.Nodes.Count} nodes, {layout.Rows} rows, {layout.Width} slots wide, {layout.FoldedRows.Count} rows folded; all {all.Nodes.Count} nodes, {all.Rows} rows, {all.Width} slots");
            Assert.That(layout.Width, Is.LessThanOrEqualTo(all.Width));
            Assert.That(layout.Rows, Is.LessThanOrEqualTo(all.Rows));
        }

        [TestCaseSource(nameof(Houses))]
        public void The_line_view_draws_the_heir_and_their_forebears(int generations)
        {
            var bloodline = House(generations).Bloodline;
            var layout = FamilyTreeLayout.Of(bloodline, TreeView.Line, null, true);
            for (var person = bloodline.Current; person != null; person = bloodline.ParentOf(person))
            {
                Assert.That(layout.NodeOf(person.Id), Is.Not.Null, person.Name);
            }
        }

        [TestCaseSource(nameof(Houses))]
        public void A_cousin_of_a_cadet_branch_sits_on_the_row_of_their_age(int generations)
        {
            var bloodline = House(generations).Bloodline;
            var cousin = bloodline.All.Last(p => p.Kin == Kin.Cadet && !p.HasParent);
            var all = FamilyTreeLayout.Of(bloodline);
            // The rows' mean birth years of the blood born into the house: the cousin's row is the nearest.
            var means = all.Nodes.Where(n => n.Person.IsBlood && n.Person.Kin != Kin.Cadet)
                .GroupBy(n => n.Row).ToDictionary(r => r.Key, r => r.Average(n => n.Person.BirthYear));
            double nearest = means.Values.Min(m => System.Math.Abs(m - cousin.BirthYear));
            var node = all.NodeOf(cousin.Id);
            Assert.That(System.Math.Abs(means[node.Row] - cousin.BirthYear), Is.EqualTo(nearest).Within(1e-9), $"{cousin.Name} (born {cousin.BirthYear}) on row {node.Row}");
            var living = FamilyTreeLayout.Of(bloodline, TreeView.Living, null, false);
            Assert.That(living.NodeOf(cousin.Id).Row + living.FirstRow, Is.EqualTo(node.Row), "the same row in the living view");
        }

        private static int Count(Bloodline bloodline, Heir person) =>
            (bloodline.SpouseOf(person) != null ? 2 : 1) + bloodline.ChildrenOf(person).Sum(c => Count(bloodline, c));

        private static IEnumerable<Heir> Below(Bloodline bloodline, FamilyTreeLayout layout, TreeNode stub)
        {
            var tops = stub.Person.Id == stub.FoldedBy
                ? new[] { stub.Person }
                : bloodline.ChildrenOf(bloodline.Get(stub.FoldedBy)).Where(c => layout.NodeOf(c.Id) == null).ToArray();
            var stack = new Stack<Heir>(tops);
            while (stack.Count > 0)
            {
                var p = stack.Pop();
                yield return p;
                var spouse = bloodline.SpouseOf(p);
                if (spouse != null) yield return spouse;
                foreach (var c in bloodline.ChildrenOf(p)) stack.Push(c);
            }
        }
    }
}
