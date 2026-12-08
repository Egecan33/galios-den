using System.Collections;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>The first meeting with a mechanic stops the game, dims it and explains it, once.</summary>
    public sealed class LessonCardTests
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator The_first_fight_stops_on_a_lesson_card_and_a_tap_goes_on()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family => family.TutorialDone = true);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            Assert.That(director, Is.Not.Null, "the game did not start");
            Assert.That(c.Progression.Codex.Lessons.Count, Is.EqualTo(0), "a new family has read no lessons");

            c.Hall.PressDescend();
            while (Time.realtimeSinceStartup < until && !(director.Presenter.LessonCard != null && director.Presenter.LessonCard.Showing)) yield return null;
            var card = director.Presenter.LessonCard;
            Assert.That(card != null && card.Showing, Is.True, "no lesson card in the first fight");
            Assert.That(Time.timeScale, Is.EqualTo(0f), "the game keeps running under the card");
            Assert.That(director.Challenges.IsPlaying, Is.False, "a challenge started under the card");
            string title = card.LastTitle;
            Assert.That(LessonCatalog.All.Any(l => l.Title == title && c.Progression.HasLearned(l)), Is.True, title + " is not marked read");

            yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.3f);
            card.GetComponentsInChildren<Button>(true).First(b => b.name == "Tap").onClick.Invoke();
            float close = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < close && card.Showing) yield return null;
            Assert.That(card.Showing, Is.False, "the tap did not close the card");
            Assert.That(Time.timeScale, Is.GreaterThan(0f), "the game stayed paused");
        }
    }
}
