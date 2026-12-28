using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Pacing the lessons in the real game: a new family's first descent never stacks cards, and the tip chip of a
    /// good-to-know lesson keeps clear of the Hall's tabs and header on short and tall phones.
    /// </summary>
    public sealed class LessonPacingTests
    {
        /// <summary>Cards a first descent may show in all (the Hall before it included).</summary>
        public const int FirstDescentCards = 6;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            LessonCard.AutoRead = 0f;
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator A_first_descent_never_stacks_cards_and_stays_within_its_budget()
        {
            var log = new List<LessonTimelineTests.Entry>();
            yield return LessonTimelineTests.Play(1, log, 900f);
            foreach (var line in LessonTimelineTests.Summary(log)) TestContext.WriteLine(line);
            foreach (var e in log) TestContext.WriteLine($"{e.Play,7:0.0} {(e.Chip ? "tip " : "card")} {e.Id} ({e.Screen})");

            var cards = log.Where(e => !e.Chip && e.Descent == 1).ToList();
            Assert.That(cards, Is.Not.Empty, "the lessons never showed: is the autopilot reading them?");
            for (int i = 1; i < cards.Count; i++)
            {
                Assert.That(cards[i].Play - cards[i - 1].Play, Is.GreaterThanOrEqualTo((float)LessonPacer.BackToBack - 0.5f),
                    $"{cards[i - 1].Id} then {cards[i].Id}: two cards back to back");
            }

            Assert.That(cards.Count, Is.LessThanOrEqualTo(FirstDescentCards), string.Join(", ", cards.Select(c => c.Id)));
            foreach (var card in cards)
            {
                Assert.That(LessonNeeds.Of(LessonCatalog.Get(card.Id) ?? DenLessons.Events), Is.EqualTo(LessonNeed.Now),
                    card.Id + " is good to know: it should have been a tip");
            }

            Assert.That(log.Count(e => e.Chip), Is.GreaterThan(0), "the good-to-know lessons should have shown as tips");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator The_tip_chip_keeps_clear_of_the_Halls_tabs_and_header(
            [Values(Languages.English, Languages.Turkish, Languages.German, Languages.Spanish, Languages.Italian, Languages.Portuguese, Languages.French)] string language, [Values(664, 844)] int height)
        {
            var lesson = LessonCatalog.For(DiscoveryLesson.Feats);
            // Every other lesson read, so no page's first-meeting card covers the pages; a few generations, so the pages are full.
            UiHarness.Lessons = true;
            UiHarness.Language = language;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                foreach (var other in LessonCatalog.All)
                {
                    if (other != lesson) family.MarkLearned(other);
                }

                UiHarness.SeedHistory(family, 3, false);
            });
            yield return UiHarness.Resolution(390, height);
            yield return UiHarness.Wait(0.5f);
            var director = Object.FindFirstObjectByType<GameDirector>();
            var chip = director.Tips;
            var family = UiHarness.Context.Progression;
            var hall = UiHarness.Context.Hall;
            Assert.That(family.Codex.HasLearned(lesson.Id), Is.False);
            chip.Offer(lesson, null);
            Assert.That(chip.Visible, Is.True);
            Assert.That(family.Codex.TipsShown(lesson.Id), Is.EqualTo(1), "a tip shown is noted for the Codex");

            // On every tab the chip covers no card and no control: not the header, not the tabs, not the open page's body.
            var space = (RectTransform)UiHarness.Find("Hall").transform;
            var problems = new List<string>();
            foreach (HallTab tab in System.Enum.GetValues(typeof(HallTab)))
            {
                hall.Select(tab, true);
                if (!chip.Visible) chip.Offer(lesson, null);
                yield return UiHarness.Wait(0.45f);
                yield return UiHarness.Capture($"tip-chip-{tab}-{language}-390x{height}");
                problems.AddRange(ChipProblems(space, chip.Rect, tab).Select(p => $"{tab} ({language}, 390x{height}): {p}"));
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
            Assert.That(UiHarness.TextProblems(chip.Rect, 0f), Is.Empty);

            // Tapped, the chip opens the card; the lesson is then read.
            hall.Select(HallTab.Descend, true);
            if (!chip.Visible) chip.Offer(lesson, null);
            chip.Open();
            yield return UiHarness.Wait(0.3f);
            Assert.That(chip.Card.Showing, Is.True);
            Assert.That(chip.Card.LastTitle, Is.EqualTo(lesson.Title));
            Assert.That(family.HasLearned(lesson), Is.True);
        }

        /// <summary>
        /// In the den the chip hangs under the satchel and over the gate's sheet; an event card, which fills a short
        /// phone, sends it away until the choice is made.
        /// </summary>
        [UnityTest]
        public IEnumerator The_tip_chip_keeps_clear_of_the_dens_cards(
            [Values(Languages.English, Languages.Turkish, Languages.German, Languages.Spanish, Languages.Italian, Languages.Portuguese, Languages.French)] string language, [Values(664, 844)] int height)
        {
            var lesson = LessonCatalog.For(DiscoveryLesson.Feats);
            UiHarness.Lessons = true;
            UiHarness.Language = language;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                foreach (var other in LessonCatalog.All)
                {
                    if (other != lesson) family.MarkLearned(other);
                }
            });
            yield return UiHarness.Resolution(390, height);
            yield return UiHarness.Wait(0.5f);
            var c = UiHarness.Context;
            var chip = Object.FindFirstObjectByType<GameDirector>().Tips;
            Assert.That(chip.InDen, Is.Not.Null, "nobody tells the chip when the den is on screen");
            chip.InDen = () => true;
            chip.Lane = null;
            c.Hall.Hide();
            c.Hud.gameObject.SetActive(true);
            c.Hud.ShowSatchel();
            var space = (RectTransform)chip.Rect.parent;
            var problems = new List<string>();

            void Check(string what, RectTransform card)
            {
                var tip = UiHarness.LocalRect(space, chip.Rect);
                if (!(space.rect.Contains(tip.min) && space.rect.Contains(tip.max))) problems.Add(what + ": the chip leaves the screen");
                if (tip.Overlaps(UiHarness.LocalRect(space, card))) problems.Add(what + ": the chip covers the card, " + tip + " on " + UiHarness.LocalRect(space, card));
                var bag = UiHarness.LocalRect(space, (RectTransform)c.Hud.transform.Find("Satchel"));
                if (tip.Overlaps(bag)) problems.Add(what + ": the chip covers the satchel, " + tip + " on " + bag);
            }

            chip.Offer(lesson, null);
            Assert.That(chip.Visible, Is.True);
            var run = new Run(new RunSetup(SimFamilies.Profile(HeroClassId.Knight), 11) { StartFloor = 14 });
            c.Events.Show(run.Preview(DenEventCatalog.All[0].Id));
            yield return UiHarness.Wait(0.7f);
            Assert.That(chip.Visible, Is.False, "the tip stays over an event card");
            Assert.That(LessonCard.MomentNow, Is.EqualTo(LessonMoment.Fight), "a tip may come up over an event card");
            c.Events.Close();
            yield return UiHarness.Wait(0.5f);
            Assert.That(LessonCard.MomentNow, Is.Not.EqualTo(LessonMoment.Fight), "tips never come back after an event card");

            c.Gate.Show(4, 1260, 64, 120, "The Bone Colossus", 2, 3);
            if (!chip.Visible) chip.Offer(lesson, null);
            yield return UiHarness.Wait(0.5f);
            Check("The gate", (RectTransform)c.Gate.transform.Find("Panel"));
            Assert.That(problems, Is.Empty, language + " 390x" + height + "\n" + string.Join("\n", problems));
        }

        /// <summary>What the chip covers on the open tab: the header, the tab bar, a page's body (its cards) and any control shown.</summary>
        private static IEnumerable<string> ChipProblems(RectTransform space, RectTransform chip, HallTab tab)
        {
            var tip = UiHarness.LocalRect(space, chip);
            if (!(space.rect.Contains(tip.min) && space.rect.Contains(tip.max))) yield return "the chip leaves the screen";
            var named = new List<string> { "Hall/TabBar", "Hall/Header" };
            if (tab == HallTab.Descend) named.AddRange(new[] { "Hall/Content/Descend/HeirCard", "Hall/Content/Descend/Modes", "Hall/Content/Descend/TodayBanner" });
            else named.Add($"Hall/Content/{tab}/Sheet/Body");
            foreach (var name in named)
            {
                var other = UiHarness.Find(name);
                if (!other.activeInHierarchy) continue;
                if (tip.Overlaps(UiHarness.LocalRect(space, (RectTransform)other.transform))) yield return "covers " + name;
            }

            // Every control on screen, where it shows (a row scrolled out of its list's window does not count).
            foreach (var control in space.GetComponentsInChildren<MonoBehaviour>(false))
            {
                if (!control.isActiveAndEnabled) continue;
                if (!(control is Selectable || control is IPointerClickHandler || control is IPointerDownHandler)) continue;
                if (control is Selectable selectable && !selectable.interactable) continue;
                if (control is ScrollRect) continue;
                var rect = Shown(space, (RectTransform)control.transform);
                if (rect.width > 0f && rect.height > 0f && tip.Overlaps(rect)) yield return "covers the control " + Path(control.transform, space);
            }
        }

        /// <summary>The part of a rect left after every masking window above it.</summary>
        private static Rect Shown(RectTransform space, RectTransform target)
        {
            var rect = UiHarness.LocalRect(space, target);
            for (var t = target.parent; t != null && t != space; t = t.parent)
            {
                if (t.GetComponent<RectMask2D>() == null && t.GetComponent<Mask>() == null) continue;
                var window = UiHarness.LocalRect(space, (RectTransform)t);
                rect = Rect.MinMaxRect(Mathf.Max(rect.xMin, window.xMin), Mathf.Max(rect.yMin, window.yMin),
                    Mathf.Min(rect.xMax, window.xMax), Mathf.Min(rect.yMax, window.yMax));
                if (rect.width <= 0f || rect.height <= 0f) return Rect.zero;
            }

            return rect;
        }

        private static string Path(Transform t, Transform root)
        {
            string path = t.name;
            for (var p = t.parent; p != null && p != root; p = p.parent) path = p.name + "/" + path;
            return path;
        }
    }
}
