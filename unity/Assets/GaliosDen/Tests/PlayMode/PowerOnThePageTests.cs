using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Simulation;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>"Who goes down?" says how good each person is: Power and Potential on the card, Power by each face, both in the list.</summary>
    public sealed class PowerOnThePageTests
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        private static IEnumerator Open(int generations)
        {
            UiHarness.Language = "en";
            yield return UiHarness.Load(family => BigHouse.Grow(family, generations, generations));
            yield return UiHarness.Resolution(780, 1688);
            var c = UiHarness.Context;
            c.Hall.Hide();
            c.Picker.LessonsOn = false;
            c.Picker.ShowLiving(c.Progression, FamilyWords.Roster(c.Progression.Bloodline), HeirChoice.Strongest(c.Progression));
            yield return UiHarness.Wait(1.4f);
        }

        private static string Words(Transform at, string path)
        {
            var found = at.Find(path);
            return found == null || !found.gameObject.activeInHierarchy ? null : found.GetComponent<TextMeshProUGUI>().text;
        }

        [UnityTest]
        public IEnumerator The_card_shows_the_two_numbers_of_the_one_picked_and_what_makes_them()
        {
            yield return Open(8);
            var picker = UiHarness.Context.Picker;
            var tree = UiHarness.Context.Progression.Bloodline;
            var scores = picker.transform.Find("Card/Body/Scores");
            Assert.That(scores, Is.Not.Null);
            for (int i = 0; i < picker.People.Count; i++)
            {
                picker.Select(i, false);
                yield return null;
                var person = picker.People[i];
                Assert.That(scores.gameObject.activeSelf, Is.EqualTo(person.IsBlood), person.Name + ": who never goes down has no score");
                if (!person.IsBlood) continue;
                Assert.That(Words(scores, "Power/Number"), Is.EqualTo(PersonScore.Power(tree, person).ToString()), person.Name);
                Assert.That(Words(scores, "Potential/Number"), Is.EqualTo(PersonScore.Potential(tree, person).ToString()), person.Name);
                float power = Bar(scores, "Power"), potential = Bar(scores, "Potential");
                Assert.That(power, Is.EqualTo(PersonScore.Power(tree, person) / 100f).Within(0.02f), person.Name + ": the bar is the number");
                Assert.That(potential, Is.GreaterThanOrEqualTo(power - 0.001f), person.Name);
                var said = picker.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text).ToList();
                string parts = FamilyWords.PowerParts(tree, person);
                Assert.That(said, Does.Contain(parts), person.Name + ": the card says what makes the number");
                foreach (var part in PersonScore.Parts(tree, person)) Assert.That(parts, Does.Contain(part.Name), person.Name);
            }
        }

        private static float Bar(Transform scores, string which)
        {
            var bar = (RectTransform)scores.Find(which + "/Bar");
            var fill = (RectTransform)scores.Find(which + "/Bar/Fill");
            return fill.rect.width / bar.rect.width;
        }

        [UnityTest]
        public IEnumerator Every_face_of_the_blood_wears_its_power()
        {
            foreach (int generations in new[] { 3, 12 })
            {
                yield return Open(generations);
                var picker = UiHarness.Context.Picker;
                var tree = UiHarness.Context.Progression.Bloodline;
                var people = picker.RowPeople.ToList();
                var tiles = picker.RowTiles.ToList();
                for (int i = 0; i < people.Count; i++)
                {
                    string worn = Words(tiles[i], "Head/Power/Number");
                    Assert.That(worn, Is.EqualTo(people[i] == null || !people[i].IsBlood ? null : PersonScore.Power(tree, people[i]).ToString()), people[i]?.Name ?? "ALL");
                }

                UiHarness.Teardown();
            }
        }

        [UnityTest]
        public IEnumerator In_a_small_house_those_who_may_go_stand_strongest_first()
        {
            yield return Open(3);
            var picker = UiHarness.Context.Picker;
            var family = UiHarness.Context.Progression;
            var row = picker.RowPeople.ToList();
            Assert.That(picker.Crowded, Is.False);
            Assert.That(row, Is.EquivalentTo(picker.People), "everyone is in the row");
            var ready = row.Take(family.Candidates.Count).ToList();
            Assert.That(ready, Is.EquivalentTo(family.Candidates), "who may go comes first");
            for (int i = 1; i < ready.Count; i++)
                Assert.That(PersonScore.RawPower(family.Bloodline, ready[i - 1]), Is.GreaterThanOrEqualTo(PersonScore.RawPower(family.Bloodline, ready[i])));
            Assert.That(picker.SelectedPerson, Is.EqualTo(ready[0]), "the strongest is picked for you");
        }

        [UnityTest]
        public IEnumerator The_list_has_both_numbers_and_sorts_by_each()
        {
            yield return Open(12);
            var picker = UiHarness.Context.Picker;
            var tree = UiHarness.Context.Progression.Bloodline;
            picker.OpenList();
            yield return UiHarness.Wait(0.5f);
            var list = picker.List;
            Assert.That(list.SortedBy, Is.EqualTo(CandidateSort.Power), "strongest first");
            foreach (var sort in new[] { CandidateSort.Power, CandidateSort.Potential, CandidateSort.Age, CandidateSort.Class })
            {
                list.Sort(sort);
                yield return null;
                Assert.That(list.People, Is.EqualTo(HeirChoice.Sorted(UiHarness.Context.Progression, picker.People, sort, false)), sort.ToString());
                foreach (var person in list.People)
                {
                    var row = list.RowOf(person);
                    string power = Words(row, "Power"), potential = Words(row, "Potential");
                    if (!person.IsBlood) { Assert.That(power, Is.Null.Or.Empty, person.Name); continue; }
                    Assert.That(power, Is.EqualTo(PersonScore.Power(tree, person).ToString()), person.Name);
                    Assert.That(potential, Is.EqualTo(PersonScore.Potential(tree, person).ToString()), person.Name);
                }
            }
        }
    }
}
