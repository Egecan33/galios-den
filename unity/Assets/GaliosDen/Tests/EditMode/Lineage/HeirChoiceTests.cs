using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The picker's display of a crowded house: suggestions and the sorted list never change who may go.</summary>
    public sealed class HeirChoiceTests
    {
        [TestCase(4)]
        [TestCase(8)]
        [TestCase(12)]
        [TestCase(16)]
        public void Suggestions_are_up_to_three_different_people_who_may_go_the_strongest_first(int generations)
        {
            var family = FamilyScaleLayoutTests.House(generations);
            var suggestions = HeirChoice.Suggest(family);
            Assert.That(suggestions.Count, Is.InRange(1, HeirChoice.MostSuggestions));
            Assert.That(suggestions.Select(s => s.Person).Distinct().Count(), Is.EqualTo(suggestions.Count));
            Assert.That(suggestions.All(s => family.CheckSend(s.Person) == SendCheck.Ok), Is.True, "only people who may go are suggested");
            Assert.That(suggestions[0].Person, Is.EqualTo(HeirChoice.Strongest(family)));
            var first = suggestions[0].Person;
            Assert.That(family.Candidates.All(c => family.Might(c) <= family.Might(first)), Is.True, "nobody stronger");
            Assert.That(family.Candidates.Where(c => family.Might(c) == family.Might(first)).All(c => HeirChoice.Flaws(c) >= HeirChoice.Flaws(first)), Is.True, "nobody as strong with fewer burdens or quirks");
            Assert.That(suggestions[0].Reason, Is.EqualTo(SuggestReason.Strongest));
            // Each suggestion's word is true of them; a third is shown only when one is (the youngest, or a veteran).
            if (family.Candidates.Count >= 3) Assert.That(suggestions.Count, Is.GreaterThanOrEqualTo(2));
            foreach (var s in suggestions)
            {
                if (s.Reason == SuggestReason.Youngest) Assert.That(family.Candidates.All(c => c.BirthYear <= s.Person.BirthYear), Is.True);
                if (s.Reason == SuggestReason.Eldest) Assert.That(family.Candidates.All(c => c.BirthYear >= s.Person.BirthYear), Is.True);
                if (s.Reason == SuggestReason.Veteran) Assert.That(s.Person.Seasons, Is.GreaterThan(0));
                if (s.Reason == SuggestReason.NewClass) Assert.That(family.Bloodline.All.Any(p => p.IsBlood && p.Class == s.Person.Class && (p.Descents > 0 || p.Fate == HeirFate.Fell)), Is.False);
            }
            foreach (var s in suggestions) Assert.That(HeirChoice.Word(s.Reason), Is.Not.Empty);
            TestContext.WriteLine(string.Join(", ", suggestions.Select(s => s.Person.Name + " (" + HeirChoice.Word(s.Reason) + ")")));
        }

        [TestCase(8)]
        [TestCase(16)]
        public void The_list_holds_everyone_those_who_may_go_first_in_every_sort(int generations)
        {
            var family = FamilyScaleLayoutTests.House(generations);
            var people = FamilyWords.Roster(family.Bloodline);
            Assert.That(HeirChoice.Crowded(family), Is.True, "a big house is crowded");
            foreach (CandidateSort sort in System.Enum.GetValues(typeof(CandidateSort)))
            {
                var list = HeirChoice.Sorted(family, people, sort, false);
                Assert.That(list, Is.EquivalentTo(people), sort.ToString());
                int ready = family.Candidates.Count;
                Assert.That(list.Take(ready).All(p => family.CheckSend(p) == SendCheck.Ok), Is.True, sort + ": who may go comes first");
                Assert.That(HeirChoice.Sorted(family, people, sort, true), Is.EquivalentTo(family.Candidates), sort + ": the filter is the rule");
            }

            var byMight = HeirChoice.Sorted(family, people, CandidateSort.Might, true);
            for (int i = 1; i < byMight.Count; i++) Assert.That(family.Might(byMight[i - 1]), Is.GreaterThanOrEqualTo(family.Might(byMight[i])));
            var byAge = HeirChoice.Sorted(family, people, CandidateSort.Age, true);
            for (int i = 1; i < byAge.Count; i++) Assert.That(family.Bloodline.AgeOf(byAge[i - 1]), Is.GreaterThanOrEqualTo(family.Bloodline.AgeOf(byAge[i])));
        }

        [Test]
        public void A_small_house_keeps_the_plain_row()
        {
            var family = new Progression();
            Assert.That(family.Candidates.Count, Is.LessThanOrEqualTo(HeirChoice.FewCandidates));
            Assert.That(HeirChoice.Crowded(family), Is.False);
        }
    }
}
