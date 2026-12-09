using System.Collections;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>Settings: "Reset tips" asks first, and only a yes makes every first-time card show again.</summary>
    public sealed class SettingsSheetTests
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Reset_tips_asks_first_and_only_a_yes_shows_every_card_again()
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
                family.MarkTaught(PatternId.Strike);
            });
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var c = UiHarness.Context;
            var family = c.Progression;
            var strike = LessonCatalog.For(PatternId.Strike);
            int read = family.Codex.Lessons.Count;

            c.Settings.Show(true, false);
            yield return null;
            Assert.That(c.Settings.ConfirmOpen, Is.False);

            c.Settings.AskResetTips();
            yield return null;
            Assert.That(c.Settings.ConfirmOpen, Is.True, "the reset must ask first");
            Assert.That(family.HasLearned(strike), Is.True, "asking changes nothing");

            c.Settings.CancelReset();
            yield return null;
            Assert.That(c.Settings.ConfirmOpen, Is.False);
            Assert.That(family.HasLearned(strike), Is.True, "a no keeps every tip read");
            Assert.That(family.TutorialDone, Is.True);

            c.Settings.AskResetTips();
            yield return null;
            c.Settings.Close();
            yield return null;
            Assert.That(c.Settings.ConfirmOpen, Is.False, "closing answers no");
            Assert.That(c.Settings.Open, Is.True, "and leaves Settings open");
            Assert.That(family.HasLearned(strike), Is.True);

            c.Settings.AskResetTips();
            yield return null;
            c.Settings.ConfirmReset();
            yield return null;
            Assert.That(c.Settings.ConfirmOpen, Is.False);
            Assert.That(LessonCatalog.All.Any(family.HasLearned), Is.False, "every card shows again");
            Assert.That(family.IsTaught(PatternId.Strike), Is.False);
            Assert.That(family.TutorialDone, Is.False);
            Assert.That(family.Codex.Lessons.Count, Is.EqualTo(read), "the Codex keeps its record");
        }
    }
}
