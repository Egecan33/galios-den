using System.Collections;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The living family's screens on a tall phone (1080x2340, a 390x844
    /// screen): the "who goes down?" picker refuses a spouse, the chronicle
    /// lists the years after a run, and a tree of sixty and more people
    /// builds only what is in view.
    /// </summary>
    public sealed class LivingFamilyScreenTests
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        private static void Fall(Progression family)
        {
            family.TutorialDone = true;
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 3, GoldCarried = 120, KillerName = "Galio" };
            report.Stats.Kills = 6;
            family.Record(report);
        }

        /// <summary>With GALIOS_GALLERY set, stills of each screen go to unity/Gallery.</summary>
        private static bool Gallery => !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("GALIOS_GALLERY"));

        [UnityTest]
        public IEnumerator The_picker_shows_a_spouse_but_never_sends_them_down()
        {
            yield return UiHarness.Load(Fall);
            yield return UiHarness.Resolution(1080, 2340);
            var c = UiHarness.Context;
            var family = c.Progression;
            Assert.That(family.NeedsHeir, Is.True);
            c.Hall.PressDescend();
            yield return UiHarness.Wait(1.4f);
            var picker = c.Picker;
            Assert.That(picker.Visible, Is.True);

            int spouse = picker.People.ToList().FindIndex(p => !p.IsBlood);
            Assert.That(spouse, Is.GreaterThanOrEqualTo(0), "the founder's spouse is shown");
            picker.Select(spouse, false);
            Assert.That(picker.LockReason, Is.EqualTo("Married in: cannot go down"));
            Assert.That(picker.ChooseButton.Locked, Is.True);
            if (Gallery) { yield return UiHarness.Wait(0.8f); yield return UiHarness.Capture("family-picker-spouse"); }
            var before = family.Bloodline.Current;
            picker.Choose();
            picker.ChooseButton.Press();
            yield return UiHarness.Wait(0.6f);
            Assert.That(picker.Visible, Is.True, "a spouse is refused");
            Assert.That(family.NeedsHeir, Is.True);
            Assert.That(family.Bloodline.Current, Is.SameAs(before));

            int ready = picker.People.ToList().FindIndex(p => family.CheckSend(p) == SendCheck.Ok);
            Assert.That(ready, Is.GreaterThanOrEqualTo(0));
            var chosen = picker.People[ready];
            picker.Select(ready, false);
            Assert.That(picker.LockReason, Is.Null);
            picker.Choose();
            yield return UiHarness.Wait(1.2f);
            Assert.That(family.NeedsHeir, Is.False);
            Assert.That(family.Bloodline.Current, Is.SameAs(chosen));
            Assert.That(picker.Visible, Is.False);
        }

        [UnityTest]
        public IEnumerator The_chronicle_lists_the_years_and_leads_to_the_picker()
        {
            RunSummary summary = null;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 4, GoldCarried = 300 };
                summary = family.Record(report);
            });
            yield return UiHarness.Resolution(1080, 2340);
            var c = UiHarness.Context;
            Assert.That(summary.Chronicle, Is.Not.Empty);
            c.Hall.ShowGrowth(summary.Chronicle);
            yield return UiHarness.Wait(1.6f);
            var sheet = c.Hall.Chronicle;
            Assert.That(sheet.Open, Is.True);
            Assert.That(sheet.Lines, Is.EqualTo(summary.Chronicle.Count));
            Assert.That(sheet.Texts[0], Does.Contain("years passed"));
            if (Gallery) { yield return UiHarness.Wait(1.0f); yield return UiHarness.Capture("family-chronicle-sheet"); }
            Assert.That(UiHarness.Problems("ChronicleSheet", new[] { "Card" }), Is.Empty);
            Assert.That(UiHarness.Problems("ChronicleSheet/Card", new[] { "Close" }), Is.Empty, "the button sits inside the card");
            var card = UiHarness.Find("ChronicleSheet/Card").GetComponent<RectTransform>();
            Assert.That(card.rect.height, Is.LessThan(summary.Chronicle.Count <= 4 ? 1100f : 1381f), "a few lines do not lie in an empty page");

            UiHarness.Find("Hall/MeetChildren").GetComponent<CarvedButton>().Press();
            yield return UiHarness.Wait(1.4f);
            Assert.That(sheet.Open, Is.False);
            Assert.That(c.Picker.Visible, Is.True);
            Assert.That(c.Picker.People.Count, Is.EqualTo(c.Progression.Bloodline.Living.Count));
        }

        [UnityTest]
        public IEnumerator A_tree_of_sixty_and_more_scrolls_and_builds_only_what_is_in_view()
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                var random = new SeededRandom(21);
                for (int i = 0; i < 60; i++) family.Bloodline.PassYears(random);
            });
            yield return UiHarness.Resolution(1080, 2340);
            var c = UiHarness.Context;
            c.Hall.Show(HallTab.Family);
            yield return UiHarness.Wait(0.8f);
            var page = c.Hall.FamilyPage;
            Assert.That(page.View, Is.EqualTo(TreeView.Living), "the tree opens on the living");
            page.SetView(TreeView.All);
            yield return UiHarness.Wait(0.3f);
            Assert.That(page.NodeCount, Is.GreaterThanOrEqualTo(60));
            Assert.That(page.BuiltNodes, Is.GreaterThan(0));
            Assert.That(page.BuiltNodes, Is.LessThan(page.NodeCount), "only the people in view are built");
            Assert.That(page.IsBuilt(c.Progression.Bloodline.Current.Id), Is.True, "the tree opens on the heir");

            page.FocusOn(c.Progression.Bloodline.Founder, false);
            yield return UiHarness.Wait(0.3f);
            Assert.That(page.IsBuilt(c.Progression.Bloodline.Founder.Id), Is.True, "the founder at the top, over the whole house");
            page.Scroll.normalizedPosition = new Vector2(1f, 0f);
            yield return UiHarness.Wait(0.3f);
            Assert.That(page.IsBuilt(c.Progression.Bloodline.Founder.Id), Is.False);
            Assert.That(page.PooledNodes, Is.LessThan(page.NodeCount), "nodes are reused, not one per person");

            int close = page.BuiltNodes;
            page.SetZoom(true);
            yield return UiHarness.Wait(0.3f);
            Assert.That(page.ZoomedOut, Is.True);
            Assert.That(page.BuiltNodes, Is.GreaterThan(close), "the whole-tree view shows more people");
            if (Gallery) { yield return UiHarness.Wait(0.4f); yield return UiHarness.Capture("family-whole-tree"); }

            var spouse = c.Progression.Bloodline.All.First(p => !p.IsBlood);
            page.OpenCard(spouse);
            yield return UiHarness.Wait(0.5f);
            Assert.That(page.CardOpen, Is.True);
            if (Gallery) { yield return UiHarness.Wait(0.3f); yield return UiHarness.Capture("family-tree-card"); }
            page.CloseCard();
            yield return UiHarness.Wait(0.3f);
            Assert.That(UiHarness.Problems("Hall/Content/Family/Sheet/Body", new[] { "Summary", "FindHeir", "Zoom", "Chronicle" }), Is.Empty);
        }

        [UnityTest]
        public IEnumerator The_match_sheet_weds_an_adult_of_the_blood_and_takes_the_dowry()
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                for (int i = 0; i < 20; i++)
                {
                    var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 2, GoldCarried = 900 };
                    family.Record(report);
                    if (family.Bloodline.Living.Any(p => family.Bloodline.CheckMatch(p) == MatchCheck.Ok)) break;
                    family.SendDown(family.Candidates[0]);
                }
            });
            yield return UiHarness.Resolution(1080, 2340);
            var c = UiHarness.Context;
            var family = c.Progression;
            Assert.That(family.NeedsHeir, Is.True);
            c.Hall.PressDescend();
            yield return UiHarness.Wait(1.4f);
            var picker = c.Picker;
            int index = picker.People.ToList().FindIndex(p => family.Bloodline.CheckMatch(p) == MatchCheck.Ok);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), "an unwed adult of the blood");
            var person = picker.People[index];
            picker.Select(index, false);
            Assert.That(picker.MatchButton.Locked, Is.False);
            picker.MatchButton.Press();
            yield return UiHarness.Wait(0.8f);
            var sheet = picker.Match;
            Assert.That(sheet.Open, Is.True);
            Assert.That(sheet.Suitors.Count, Is.EqualTo(FamilyTuning.Suitors + FamilyTuning.HouseSuitors), "the outsiders, then a cousin of the house");
            Assert.That(sheet.Suitors.Last().Match, Is.EqualTo(MatchKind.House));
            if (Gallery) { yield return UiHarness.Wait(0.6f); yield return UiHarness.Capture("family-match-sheet"); }
            Assert.That(UiHarness.Problems("MatchSheet/Card", new[] { "NewSuitors", "Close" }), Is.Empty);

            int pick = Enumerable.Range(0, sheet.Suitors.Count).First(i => family.CheckMatch(person, i) == MatchCheck.Ok);
            int dowry = sheet.Suitors[pick].Dowry;
            int wallet = family.Wallet;
            sheet.WedButtons[pick].Press();
            yield return UiHarness.Wait(0.8f);
            Assert.That(sheet.Open, Is.False);
            Assert.That(person.IsWed, Is.True);
            Assert.That(family.Wallet, Is.EqualTo(wallet - dowry));
            var spouse = family.Bloodline.SpouseOf(person);
            Assert.That(picker.People, Has.Member(spouse), "the spouse joins the picker's row");
            Assert.That(picker.SelectedPerson, Is.SameAs(person));
            Assert.That(picker.MatchButton.Locked, Is.True, "already wed");
            picker.Select(picker.People.ToList().IndexOf(spouse), false);
            Assert.That(picker.LockReason, Is.EqualTo("Married in: cannot go down"));
        }
    }
}
