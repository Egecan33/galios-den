using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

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

        [UnityTest]
        public IEnumerator The_tip_chip_keeps_clear_of_the_Halls_tabs_and_header([Values(664, 844)] int height)
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(390, height);
            yield return UiHarness.Wait(0.5f);
            var director = Object.FindFirstObjectByType<GameDirector>();
            var chip = director.Tips;
            var family = UiHarness.Context.Progression;
            var lesson = LessonCatalog.For(DiscoveryLesson.Feats);
            Assert.That(family.Codex.HasLearned(lesson.Id), Is.False);
            chip.Offer(lesson, null);
            Assert.That(chip.Visible, Is.True);
            yield return UiHarness.Wait(0.4f);
            yield return UiHarness.Capture($"tip-chip-390x{height}");

            var space = (RectTransform)UiHarness.Find("Hall").transform;
            var tip = UiHarness.LocalRect(space, chip.Rect);
            Assert.That(space.rect.Contains(tip.min) && space.rect.Contains(tip.max), Is.True, "the chip leaves the screen");
            foreach (var name in new[] { "Hall/TabBar", "Hall/Header", "Hall/Content/Descend/HeirCard", "Hall/Content/Descend/Modes", "Hall/Content/Descend/TodayBanner" })
            {
                var other = UiHarness.Find(name);
                if (other == null || !other.activeInHierarchy) continue;
                Assert.That(tip.Overlaps(UiHarness.LocalRect(space, (RectTransform)other.transform)), Is.False, "the chip covers " + name);
            }

            Assert.That(UiHarness.TextProblems(chip.Rect, 0f), Is.Empty);
            Assert.That(family.Codex.TipsShown(lesson.Id), Is.EqualTo(1), "a tip shown is noted for the Codex");

            // Tapped, the chip opens the card; the lesson is then read.
            chip.Open();
            yield return UiHarness.Wait(0.3f);
            Assert.That(chip.Card.Showing, Is.True);
            Assert.That(chip.Card.LastTitle, Is.EqualTo(lesson.Title));
            Assert.That(family.HasLearned(lesson), Is.True);
        }
    }
}
