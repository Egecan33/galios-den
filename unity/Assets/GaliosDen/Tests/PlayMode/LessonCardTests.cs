using System.Collections;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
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
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                foreach (var lesson in LessonCatalog.All.Where(l => l.Kind == LessonKind.Mode)) family.MarkLearned(lesson);
            });
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            Assert.That(director, Is.Not.Null, "the game did not start");
            int modes = LessonCatalog.All.Count(l => l.Kind == LessonKind.Mode);
            Assert.That(c.Progression.Codex.Lessons.Count, Is.EqualTo(modes), "only the mode lessons are read");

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

        [UnityTest]
        public IEnumerator The_first_descend_explains_the_mode_then_starts_the_run()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family => family.TutorialDone = true);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;

            c.Hall.PressDescend();
            yield return null;
            var card = page.LessonCard;
            Assert.That(card != null && card.Showing, Is.True, "no card explains the Bloodline mode");
            Assert.That(card.LastTitle, Is.EqualTo("Bloodline"));
            Assert.That(Time.timeScale, Is.EqualTo(0f), "the hall keeps running under the card");
            Assert.That(c.Progression.HasLearned(LessonCatalog.For(GaliosDen.Core.Modes.GameModeId.Bloodline)), Is.True);
            yield return null;
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"), "the run started before the card was read");

            yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.3f);
            card.GetComponentsInChildren<Button>(true).First(b => b.name == "Tap").onClick.Invoke();
            float close = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < close && GameDirector.Current.ScreenName == "Hall") yield return null;
            Assert.That(GameDirector.Current.ScreenName, Is.Not.EqualTo("Hall"), "the run did not start after the card");
        }

        [UnityTest]
        public IEnumerator The_new_rooms_show_a_picture_on_their_lesson_card_and_in_the_codex()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var c = UiHarness.Context;
            var rooms = new[] { MinigameId.SkullCups, MinigameId.DartHall, MinigameId.ChainHaul };

            // The Codex: the harness family has read every lesson, so every room's entry is open.
            c.Hall.Select(HallTab.Codex, true);
            yield return null;
            yield return null;
            var codex = c.Hall.CodexPage;
            codex.SetOpen(CodexBook.Rooms, true);
            until = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < until && !codex.Settled) yield return null;
            codex.BuildAll();
            yield return null;
            var shelf = codex.Tiles(CodexBook.Rooms).Select(t => t.Demo as RoomDemo).Where(p => p != null).ToArray();
            foreach (var room in rooms) Assert.That(shelf.Count(p => p.Room == room), Is.EqualTo(1), room + " has no picture in the Codex");

            // Its sheet plays the same picture.
            foreach (var room in rooms)
            {
                Assert.That(codex.OpenEntry(CodexBook.LessonKey(LessonCatalog.For(room))), Is.True, room + " has no Codex page");
                var moving = codex.Sheet.Demo as RoomDemo;
                Assert.That(moving, Is.Not.Null, room + " has no picture on its Codex sheet");
                Assert.That(moving.Room, Is.EqualTo(room));
                Assert.That(moving.enabled, Is.True, room + "'s picture stands still on its sheet");
            }

            codex.CloseSheet();

            // With GALIOS_GALLERY set, stills of the entries and the cards go to unity/Gallery.
            bool stills = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("GALIOS_GALLERY"));
            if (stills)
            {
                yield return UiHarness.Resolution(720, 1280);
                // A new size lays the Codex out again and builds fresh tiles: find the picture anew.
                yield return UiHarness.Wait(0.3f);
                codex.BuildAll();
                yield return null;
                var first = codex.Tiles(CodexBook.Rooms).Select(t => t.Demo as RoomDemo).First(p => p != null && p.Room == rooms[0]);
                var scroll = first.GetComponentInParent<ScrollRect>();
                if (scroll != null)
                {
                    float y = scroll.content.InverseTransformPoint(first.transform.position).y;
                    scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, -y - 420f);
                }

                yield return UiHarness.Wait(0.6f);
                yield return UiHarness.Capture("codex-new-rooms");
            }

            // The lesson card, one room after another on the same card.
            var card = LessonCard.Create(c.Ui);
            var corners = new Vector3[4];
            foreach (var room in rooms)
            {
                var lesson = LessonCatalog.For(room);
                Assert.That(RoomDemo.Has(lesson), Is.True, room.ToString());
                c.Hall.StartCoroutine(card.Show(lesson, null, "Perfect: something. Good: less. Fail: nothing"));
                yield return null;
                yield return null;
                Assert.That(card.Showing, Is.True, room + ": the card did not open");
                var pictures = card.GetComponentsInChildren<RoomDemo>(false);
                Assert.That(pictures.Length, Is.EqualTo(1), room + ": pictures on the card");
                Assert.That(pictures[0].Room, Is.EqualTo(room));

                // The picture sits inside the card, clear of the words under it.
                var panel = (RectTransform)pictures[0].transform.parent;
                panel.GetWorldCorners(corners);
                var cardRect = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
                ((RectTransform)pictures[0].transform).GetWorldCorners(corners);
                var pictureRect = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
                Assert.That(cardRect.Contains(pictureRect.min) && cardRect.Contains(pictureRect.max), Is.True, room + ": the picture leaves the card");
                ((RectTransform)panel.Find("Body")).GetWorldCorners(corners);
                Assert.That(corners[2].y, Is.LessThanOrEqualTo(pictureRect.yMin), room + ": the words run into the picture");
                if (stills)
                {
                    // A moment into the loop, so the still shows the game in motion.
                    yield return UiHarness.Wait(room == MinigameId.DartHall ? 0.5f : 1.1f);
                    yield return UiHarness.Capture("lesson-" + room.ToString().ToLowerInvariant());
                }

                yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.3f);
                card.GetComponentsInChildren<Button>(true).First(b => b.name == "Tap").onClick.Invoke();
                float close = Time.realtimeSinceStartup + 5f;
                while (Time.realtimeSinceStartup < close && card.Showing) yield return null;
                Assert.That(card.Showing, Is.False, room + ": the tap did not close the card");
            }
        }
    }
}
