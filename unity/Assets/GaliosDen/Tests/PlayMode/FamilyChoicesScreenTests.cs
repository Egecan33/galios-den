using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Family choices on screen (unity/DESIGN.md, "Family choices") on a phone 390 points wide,
    /// 844 and 664 tall, in every language: the Family tab nudges once about an unwed adult, the
    /// match sheet offers a cousin of the house beside the outsiders and says what each brings,
    /// and a person's card offers TEACH, whose tap starts the lessons and shows them on the card.
    /// </summary>
    public sealed class FamilyChoicesScreenTests
    {
        private static readonly (int W, int H)[] Sizes = { (390, 844), (390, 664) };
        private const float MinTap = 44f;

        /// <summary>GALIOS_GALLERY=1 also pictures the sheet and the card into unity/Gallery.</summary>
        private static bool Gallery => !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("GALIOS_GALLERY"));

        [TearDown]
        public void TearDown()
        {
            UiHarness.Language = null;
            UiHarness.Teardown();
        }

        /// <summary>The founder came home once, then <paramref name="years"/> passed: grown children, some unwed.</summary>
        private static void Grow(Progression family, int years)
        {
            family.TutorialDone = true;
            var house = family.Bloodline;
            house.EndRun(new HeirEnding(HeirFate.Escaped, 5, null, 100, 100));
            house.PassYears(new SeededRandom(6), null, house.Current, years);
        }

        [UnityTest]
        public IEnumerator The_family_tab_nudges_once_about_an_unwed_adult()
        {
            yield return UiHarness.Load(family => Grow(family, 18));
            yield return UiHarness.Resolution(780, 1688);
            var c = UiHarness.Context;
            var house = c.Progression.Bloodline;
            Assume.That(house.Unwed().Count, Is.GreaterThan(0), "the grown house has an unwed adult");
            c.Hall.Show(HallTab.Descend);
            yield return UiHarness.Wait(0.5f);
            Assert.That(c.Hall.UnwedWaits(), Is.True, "the Family tab wears a dot");
            c.Hall.Select(HallTab.Family);
            yield return UiHarness.Wait(0.3f);
            Assert.That(c.Hall.UnwedWaits(), Is.False, "opening the family clears it");
            c.Hall.Select(HallTab.Descend);
            c.Hall.Refresh();
            yield return null;
            Assert.That(c.Hall.UnwedWaits(), Is.False, "the same people do not light it again");
        }

        [UnityTest]
        public IEnumerator The_match_sheet_and_the_card_show_the_choices_and_fit_in_every_language()
        {
            foreach (var language in new[] { "en", "tr", "de", "es", "it", "pt", "fr" })
            foreach (var (w, h) in Sizes)
            {
                UiHarness.Language = language;
                yield return UiHarness.Load(family => Grow(family, 18));
                yield return UiHarness.Resolution(w * 2, h * 2);
                var c = UiHarness.Context;
                var family = c.Progression;
                var house = family.Bloodline;
                string where = $"{language} at {w}x{h}";
                var problems = new List<string>();

                // The match sheet: the outsiders, then a cousin of the house; each says its kind and what it brings.
                var adult = house.Unwed().First();
                c.Hall.Hide();
                var sheet = c.Picker.Match ?? MatchSheet.Create(c.Ui);
                sheet.Show(family, adult);
                yield return UiHarness.Wait(0.8f);
                Assert.That(sheet.Open, Is.True, where);
                Assert.That(sheet.Suitors.Count, Is.EqualTo(FamilyTuning.Suitors + FamilyTuning.HouseSuitors), where);
                Assert.That(sheet.Suitors.Last().Match, Is.EqualTo(MatchKind.House), where);
                var card = UiHarness.Find("MatchSheet/Card").transform;
                var kinds = card.GetComponentsInChildren<TextMeshProUGUI>(true).Where(t => t.name == "Kind").ToList();
                var brings = card.GetComponentsInChildren<TextMeshProUGUI>(true).Where(t => t.name == "Brings").ToList();
                Assert.That(kinds.Count, Is.EqualTo(sheet.Suitors.Count), where + ": every suitor says its kind");
                Assert.That(brings.All(b => !string.IsNullOrWhiteSpace(b.text)), Is.True, where + ": and what it brings");
                Assert.That(kinds.Select(k => k.text).Distinct().Count(), Is.EqualTo(2), where + ": two kinds");
                foreach (var t in kinds.Concat(brings)) problems.AddRange(UiHarness.TextProblems(t.transform));
                if (Gallery) yield return UiHarness.Capture($"choices-match-{language}-{h}");
                problems.AddRange(UiHarness.Problems("MatchSheet/Card", new[] { "NewSuitors", "Close" }));
                sheet.Close();
                yield return UiHarness.Wait(0.4f);

                // The card: TEACH for a teacher, a tap starts the lessons, the card then tells them.
                c.Hall.Show(HallTab.Family);
                yield return UiHarness.Wait(0.6f);
                var teacher = house.Founder;
                var pupil = house.Living.Where(p => family.CheckTeach(teacher, p) == TeachCheck.Ok).OrderBy(p => p.BirthYear).FirstOrDefault();
                Assert.That(pupil, Is.Not.Null, where + ": the founder has someone to teach");
                var page = c.Hall.FamilyPage;
                page.OpenCard(teacher);
                yield return UiHarness.Wait(0.6f);
                var teach = Object.FindObjectsByType<CarvedButton>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(b => b.name.StartsWith("Teach")).ToList();
                Assert.That(teach.Count, Is.InRange(1, 3), where + ": TEACH buttons on the card");
                var teachPupil = teach.FirstOrDefault(b => b.name == "Teach" + pupil.Id) ?? teach[0];
                problems.AddRange(Tap((RectTransform)teachPupil.transform, where + " TEACH"));
                problems.AddRange(UiHarness.TextProblems(teachPupil.transform));
                if (Gallery) yield return UiHarness.Capture($"choices-card-{language}-{h}");
                teachPupil.Press();
                yield return UiHarness.Wait(0.6f);
                if (Gallery) { yield return UiHarness.Wait(1.5f); yield return UiHarness.Capture($"choices-taught-{language}-{h}"); }
                var taught = house.PupilOf(teacher);
                Assert.That(taught, Is.Not.Null, where + ": the tap starts the lessons");
                Assert.That(house.TeacherOf(taught), Is.SameAs(teacher), where);
                var texts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Select(t => t.text).ToList();
                string teaching = Loc.Format("Teaching {pupil}.", ("pupil", taught.Name));
                Assert.That(texts.Any(t => t.Contains(teaching)), Is.True, where + ": the card tells it: " + teaching);
                page.CloseCard();
                Assert.That(problems.Distinct(), Is.Empty, where + ": " + string.Join("; ", problems.Distinct().Take(12)));
                UiHarness.Teardown();
            }
        }

        private static IEnumerable<string> Tap(RectTransform rt, string who)
        {
            float pt = FamilyScaleMeasure.PointsPerUnit(rt, 2f);
            var world = FamilyScaleMeasure.WorldRect(rt);
            float unit = rt.GetComponentInParent<Canvas>().rootCanvas.transform.lossyScale.y;
            float wPt = world.width / unit * pt, hPt = world.height / unit * pt;
            if (Mathf.Min(wPt, hPt) < MinTap - 0.5f) yield return $"{who}: tap {wPt:0}x{hPt:0} pt";
        }
    }
}
