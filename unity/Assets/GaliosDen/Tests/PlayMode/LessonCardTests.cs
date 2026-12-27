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
        public IEnumerator A_card_whose_caller_goes_away_lets_the_game_go_again()
        {
            // The heir picker closed under its own card (a choose under the card) and left the game frozen behind it.
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                family.Tips = true;
            });
            var c = UiHarness.Context;
            var host = new GameObject("CardHost").AddComponent<Host>();
            var card = LessonCard.Create(c.Ui);
            host.StartCoroutine(card.Read(LessonCatalog.For(FamilyLesson.WhoGoesDown), null));
            yield return WaitOpen(card);
            Assert.That(card.Showing && LessonCard.AnyShowing, Is.True, "the card did not open" + Covering());
            Object.Destroy(host.gameObject);
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(card.Showing, Is.False, "the card stayed up with nothing to take it down");
            Assert.That(LessonCard.AnyShowing, Is.False);
            Assert.That(card.gameObject.activeSelf, Is.False, "the card is still drawn");
            var clock = Object.FindFirstObjectByType<GaliosDen.Game.Fx.TimeFx>();
            if (clock != null) Assert.That(clock.Paused, Is.False, "the game stayed paused");
            else Assert.That(Time.timeScale, Is.GreaterThan(0f), "the game stayed frozen");
        }

        [UnityTest]
        public IEnumerator A_long_frame_does_not_take_a_card_down()
        {
            // On the Android emulator a screenshot stalled one frame and the card vanished while the fight still waited on it.
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                family.Tips = true;
            });
            var c = UiHarness.Context;
            var host = new GameObject("CardHost").AddComponent<Host>();
            var card = LessonCard.Create(c.Ui);
            host.StartCoroutine(card.Read(LessonCatalog.For(FamilyLesson.WhoGoesDown), null));
            yield return WaitOpen(card);
            Assert.That(card.Showing, Is.True, "the card did not open" + Covering());
            System.Threading.Thread.Sleep(900);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.That(card.Showing && card.gameObject.activeSelf, Is.True, "a slow frame took the card down");
            card.Continue();
            yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.5f);
            card.Continue();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(card.Showing, Is.False, "the card did not close on a tap");
            Object.Destroy(host.gameObject);
        }

        [UnityTest]
        public IEnumerator Closing_a_card_under_the_pause_sheet_leaves_the_fight_paused()
        {
            // The card wrote back the pause it had found, so a tap on it ran the fight under the PAUSED sheet, with its stage hidden.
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
            c.Hall.PressDescend();
            while (Time.realtimeSinceStartup < until && !(director.Presenter.LessonCard != null && director.Presenter.LessonCard.Showing)) yield return null;
            var card = director.Presenter.LessonCard;
            Assert.That(card != null && card.Showing, Is.True, "no lesson card in the first fight");

            // The app loses focus (or P is pressed) while the card is up: the pause sheet opens.
            c.Hud.GetComponentsInChildren<CarvedButton>(true).First(b => b.name == "Pause").Press();
            yield return null;
            Assert.That(c.Time.Paused, Is.True, "the pause button did nothing under the card");
            int shown = card.Shown;
            yield return Tap(card);
            Assert.That(card.Showing, Is.False, "the tap did not close the card");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(c.Time.Paused, Is.True, "closing the card took the pause away");
            Assert.That(Time.timeScale, Is.EqualTo(0f), "the fight runs under the pause sheet");
            Assert.That(director.Challenges.IsPlaying, Is.False, "a challenge started under the pause sheet");
            Assert.That(card.Shown, Is.EqualTo(shown), "the next card opened over the pause sheet");

            // RESUME: the fight goes on, through whatever cards the step still brings.
            c.Pause.GetComponentsInChildren<CarvedButton>(true).First(b => b.name == "Resume").Press();
            until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until && !director.Challenges.IsPlaying)
            {
                if (card.Showing) yield return Tap(card);
                else yield return null;
            }

            Assert.That(director.Challenges.IsPlaying, Is.True, "the fight did not go on after RESUME");
            Assert.That(Time.timeScale, Is.GreaterThan(0f), "the game stayed frozen after RESUME");
        }

        [UnityTest]
        public IEnumerator Two_lessons_at_once_come_one_after_the_other_and_let_the_game_go()
        {
            // A bounty and a broken blade in one summary: both cards ended on the same tap, and the second wrote "paused" back for good.
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                family.Tips = true;
            });
            var c = UiHarness.Context;
            var host = new GameObject("CardHost").AddComponent<Host>();
            var card = LessonCard.Create(c.Ui);
            var first = LessonCatalog.For(PactLesson.Bounty);
            var second = LessonCatalog.For(GearLesson.Durability);
            host.StartCoroutine(card.Read(first, null));
            yield return WaitOpen(card);
            Assert.That(card.Showing, Is.True, "the card did not open" + Covering());
            host.StartCoroutine(card.Show(second, null));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(card.LastTitle, Is.EqualTo(first.Title), "the second lesson wrote over the first");
            yield return Tap(card);
            yield return WaitOpen(card);
            Assert.That(card.Showing && card.LastTitle == second.Title, Is.True, "the second lesson never came");
            Assert.That(Time.timeScale, Is.EqualTo(0f), "the game runs under the second card");
            yield return Tap(card);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(card.Showing || LessonCard.AnyShowing, Is.False, "a card stayed up");
            Assert.That(c.Time.Stopped, Is.False, "the game stayed frozen after both cards");
            Assert.That(Time.timeScale, Is.GreaterThan(0f), "the clock did not start again");
            Object.Destroy(host.gameObject);
        }

        /// <summary>Reads the card for as long as it must be up, taps it and waits until it is gone.</summary>
        private static IEnumerator Tap(LessonCard card)
        {
            int shown = card.Shown;
            yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.3f);
            card.GetComponentsInChildren<Button>(true).First(b => b.name == "Tap").onClick.Invoke();
            float close = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < close && card.Showing && card.Shown == shown) yield return null;
        }

        /// <summary>A card waits for a sheet that must be answered first (the house naming): give it a moment.</summary>
        private static IEnumerator WaitOpen(LessonCard card)
        {
            float until = Time.realtimeSinceStartup + 5f;
            while (!card.Showing && Time.realtimeSinceStartup < until) yield return null;
        }

        private static string Covering()
        {
            var c = UiHarness.Context;
            return c != null && c.HouseName != null && c.HouseName.Open ? " (the house naming sheet is up)" : string.Empty;
        }

        private sealed class Host : MonoBehaviour
        {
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
        public IEnumerator The_first_descend_starts_the_run_and_the_mode_comes_as_a_tip()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family => family.TutorialDone = true);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            var bloodline = LessonCatalog.For(GaliosDen.Core.Modes.GameModeId.Bloodline);
            Assert.That(LessonNeeds.Of(bloodline), Is.EqualTo(LessonNeed.GoodToKnow));

            // Good to know (DESIGN, "Pacing the lessons"): no card stops the descent; the mode's tip says what it is.
            c.Hall.PressDescend();
            float close = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < close && GameDirector.Current.ScreenName == "Hall") yield return null;
            Assert.That(GameDirector.Current.ScreenName, Is.Not.EqualTo("Hall"), "the run did not start");
            Assert.That(page.LessonCard == null || page.LessonCard.Shown == 0, Is.True, "a card stopped the first descent");
            Assert.That(c.Progression.Codex.TipsShown(bloodline.Id), Is.GreaterThanOrEqualTo(1), "the mode's tip never showed");
            Assert.That(c.Progression.HasLearned(bloodline), Is.False, "an untapped tip leaves the lesson unread");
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
