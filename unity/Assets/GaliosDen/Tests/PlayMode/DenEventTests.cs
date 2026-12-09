using System;
using System.Collections;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Den events in the real scene: the card after a floor's first fight,
    /// a choice and its result, a locked choice, the shut gate, the first
    /// card's lesson, and the Codex shelf. The events are forced with the
    /// playtest switches (<c>?event=</c>, <c>?genes=</c>) so each test meets
    /// the one it is about.
    /// </summary>
    public sealed class DenEventTests
    {
        private const float Speed = 6f;

        [Serializable]
        private sealed class BridgeState
        {
            public bool eventUp;
            public string eventId;
            public int eventChoices;
            public bool eventResult;
            public int eventsMet;
            public bool gateSealed;
        }

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        /// <summary>The real scene with a forced event; every lesson is read unless <paramref name="unread"/> names one.</summary>
        private static IEnumerator Launch(string autopilot, string eventName, string genes = null, Func<Lesson, bool> unread = null)
        {
            GameBootstrap.PrepareFamily = family =>
            {
                family.TutorialDone = true;
                foreach (var lesson in LessonCatalog.All)
                {
                    if (unread == null || !unread(lesson)) family.MarkLearned(lesson);
                }
            };
            var options = LaunchOptions.Create(autopilot, speed: Speed, seed: 3);
            options.Event = eventName;
            options.Genes = genes;
            LaunchOptions.Override = options;
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            while (GameDirector.Current == null) yield return null;
        }

        private static IEnumerator Until(Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static IEnumerator Tap(LessonCard card)
        {
            yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.3f);
            card.GetComponentsInChildren<Button>(true).First(b => b.name == "Tap").onClick.Invoke();
            yield return Until(() => !card.Showing, 5f);
        }

        [UnityTest]
        public IEnumerator A_forced_event_shows_its_card_after_the_first_fight_and_a_choice_moves_the_run_on()
        {
            yield return Launch("perfect", "TitheBowl");
            var director = GameDirector.Current;
            var c = GameBootstrap.Current;

            yield return Until(() => c.Events.Visible, 120f);
            Assert.That(c.Events.Visible, Is.True, "no event card came up");
            // The test takes the choice itself; the bot comes back for the next fight.
            var pilot = director.Autopilot;
            director.Autopilot = null;

            var run = director.Run;
            var info = DenEventCatalog.Get(DenEventId.TitheBowl);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Crossroads));
            Assert.That(run.Kills, Is.EqualTo(1), "the card did not come after the floor's first fight");
            Assert.That(c.Events.EventId, Is.EqualTo(DenEventId.TitheBowl));
            Assert.That(c.Events.Title, Is.EqualTo(info.Title));
            Assert.That(c.Events.ChoiceCount, Is.EqualTo(info.Choices.Count));
            for (int i = 0; i < info.Choices.Count; i++)
            {
                Assert.That(c.Events.ChoiceLabel(i), Is.EqualTo(info.Choices[i].Label));
                Assert.That(string.IsNullOrEmpty(c.Events.ChoiceStakes(i)), Is.False, info.Choices[i].Label + " shows no stakes");
            }

            Assert.That(c.Events.ShowingResult, Is.False);
            Assert.That(c.Events.CardSize.x, Is.LessThanOrEqualTo(1080f), "the card is wider than the screen");
            Assert.That(c.Events.CardSize.y, Is.LessThanOrEqualTo(1920f), "the card is taller than the screen");

            yield return new WaitForSecondsRealtime(0.6f);
            var state = JsonUtility.FromJson<BridgeState>(WebBridge.LastState);
            Assert.That(state.eventUp, Is.True, "the bridge does not say a card is up");
            Assert.That(state.eventId, Is.EqualTo("TitheBowl"));
            Assert.That(state.eventChoices, Is.EqualTo(info.Choices.Count));
            Assert.That(state.eventResult, Is.False);
            Assert.That(state.eventsMet, Is.EqualTo(1));

            // "Take from the bowl": gold for blood, and nothing left to chance.
            int goldBefore = run.Gold;
            int hpBefore = run.Hero.Hp;
            c.Events.Press(1);
            yield return Until(() => c.Events.ShowingResult, 5f);
            Assert.That(c.Events.ShowingResult, Is.True, "the choice showed no result");
            Assert.That(c.Events.ResultText, Is.EqualTo(info.Choices[1].WonText));
            Assert.That(c.Events.ResultChanges.Count, Is.GreaterThan(0), "the result lists no changes");
            Assert.That(run.Gold, Is.GreaterThan(goldBefore));
            Assert.That(run.Hero.Hp, Is.LessThan(hpBefore));
            Assert.That(run.EventGold, Is.EqualTo(run.Gold - goldBefore));
            Assert.That(director.EventsPlayed, Is.EqualTo(1));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.RoomCleared), "the run did not take the choice");

            // The result waits for CONTINUE.
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(c.Events.Visible, Is.True, "the result closed by itself");
            c.Events.PressContinue();
            yield return Until(() => !c.Events.Visible, 5f);
            Assert.That(c.Events.Visible, Is.False, "CONTINUE did not close the card");

            director.Autopilot = pilot;
            yield return Until(() => run.Phase == RunPhase.Fighting && run.Slot > DenEventTuning.AfterSlot, 30f);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fighting), "the run did not go on to the next fight");
            Assert.That(run.Slot, Is.GreaterThan(DenEventTuning.AfterSlot));
            Assert.That(run.IsOver, Is.False);
        }

        [UnityTest]
        public IEnumerator A_locked_choice_cannot_be_taken()
        {
            // A Magpie takes no potions, and after one fight nobody can afford the lot anyway.
            yield return Launch("perfect", "HoodedTrader", "Magpie");
            var director = GameDirector.Current;
            var c = GameBootstrap.Current;

            yield return Until(() => c.Events.Visible, 120f);
            Assert.That(c.Events.Visible, Is.True, "no event card came up");
            var pilot = director.Autopilot;
            director.Autopilot = null;

            var run = director.Run;
            Assert.That(director.RunHeir.Genes.Contains(GeneId.Magpie), Is.True, "?genes= did not reach the run's heir");
            Assert.That(run.CurrentEvent.Options[0].Available, Is.False);
            Assert.That(string.IsNullOrEmpty(c.Events.LockReason(0)), Is.False, "the locked choice gives no reason");
            Assert.That(c.Events.LockReason(2), Is.Null, "walking on is locked");

            c.Events.Press(0);
            yield return Frames(5);
            Assert.That(c.Events.ShowingResult, Is.False, "the locked choice was taken");
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Crossroads));
            Assert.That(director.EventsPlayed, Is.EqualTo(0));

            c.Events.Press(2);
            yield return Until(() => c.Events.ShowingResult, 5f);
            Assert.That(c.Events.ShowingResult, Is.True, "the open choice was not taken");
            Assert.That(director.EventsPlayed, Is.EqualTo(1));
            c.Events.PressContinue();
            yield return Until(() => !c.Events.Visible, 5f);
            director.Autopilot = pilot;
        }

        [UnityTest]
        public IEnumerator A_shut_gate_offers_no_escape()
        {
            yield return Launch("perfect", "ShutGate");
            var director = GameDirector.Current;
            var c = GameBootstrap.Current;
            // This bot would leave at the first gate if it could.
            director.Autopilot.Policy.TargetFloor = 1;

            yield return Until(() => c.Events.Visible, 120f);
            Assert.That(c.Events.Visible, Is.True, "no event card came up");
            var pilot = director.Autopilot;
            director.Autopilot = null;
            var run = director.Run;

            c.Events.Press(0);
            yield return Until(() => c.Events.ShowingResult, 5f);
            Assert.That(run.GateSealed, Is.True, "letting it shut did not seal the gate");
            Assert.That(director.Presenter.Standing != null && director.Presenter.Standing.GateShown, Is.True, "the HUD does not say the gate is shut");
            c.Events.PressContinue();
            yield return Until(() => !c.Events.Visible, 5f);
            director.Autopilot = pilot;

            yield return Until(() => director.ScreenName == "Gate" || run.IsOver, 240f);
            Assert.That(director.ScreenName, Is.EqualTo("Gate"), "the floor's gate never came");
            director.Autopilot = null;
            Assert.That(run.GateSealed, Is.True);
            Assert.That(run.CanEscape, Is.False);
            Assert.That(c.Gate.EscapeShut, Is.True, "ESCAPE is still offered");

            c.Gate.PressEscape();
            yield return Frames(10);
            Assert.That(director.ScreenName, Is.EqualTo("Gate"), "the shut gate let the heir out");
            Assert.That(run.IsOver, Is.False);

            // The bot wanted out; with the gate shut the only way on is down.
            director.Autopilot = pilot;
            yield return Until(() => run.Floor == 2 || run.IsOver, 60f);
            Assert.That(run.Floor, Is.EqualTo(2), "the run did not descend");
            Assert.That(run.IsOver, Is.False, "the run ended at a shut gate");
            Assert.That(run.GateSealed, Is.False, "the next floor's gate is shut too");
        }

        [UnityTest]
        public IEnumerator The_first_event_card_teaches_den_events_and_the_bot_takes_a_choice()
        {
            // Played by hand until the run is on, so lesson cards are live; only the events lesson is unread.
            yield return Launch(null, "TitheBowl", null, lesson => lesson.Id == DenLessons.Events.Id);
            var director = GameDirector.Current;
            var c = GameBootstrap.Current;
            yield return Until(() => director.ScreenName == "Hall", 60f);
            c.Hall.PressDescend();
            yield return Until(() => director.Run != null, 20f);
            Assert.That(director.Run, Is.Not.Null, "the run did not start");
            director.Autopilot = Autopilot.Create("perfect", 3);

            yield return Until(() => director.Presenter.LessonCard != null && director.Presenter.LessonCard.Showing, 120f);
            var card = director.Presenter.LessonCard;
            Assert.That(card != null && card.Showing, Is.True, "the first event card taught nothing");
            Assert.That(card.LastTitle, Is.EqualTo(DenLessons.Events.Title));
            Assert.That(card.Picture != null, Is.True, "the den events lesson has no picture");
            Assert.That(c.Events.Visible, Is.True, "the lesson came without its card");
            Assert.That(c.Progression.HasLearned(DenLessons.Events), Is.True);
            yield return Tap(card);
            Assert.That(card.Showing, Is.False, "the tap did not close the lesson");

            // The bot reads the card, picks, reads the result and goes on.
            yield return Until(() => c.Events.ShowingResult, GameDirector.EventReadSeconds + 6f);
            Assert.That(c.Events.ShowingResult, Is.True, "the bot took no choice");
            yield return Until(() => !c.Events.Visible, GameDirector.EventResultSeconds + 6f);
            Assert.That(c.Events.Visible, Is.False, "the bot did not go on from the result");
            Assert.That(director.EventsPlayed, Is.EqualTo(1));
            Assert.That(director.Run.EventsMet, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator An_heir_with_a_later_gene_gets_its_lesson_with_a_picture()
        {
            string id = DenLessons.GeneLessonId(GeneId.Gambler);
            yield return Launch(null, null, "Gambler", lesson => lesson.Id == id);
            var director = GameDirector.Current;
            var c = GameBootstrap.Current;
            yield return Until(() => director.ScreenName == "Hall", 60f);
            c.Hall.PressDescend();

            yield return Until(() => director.Presenter.LessonCard != null && director.Presenter.LessonCard.Showing, 30f);
            var card = director.Presenter.LessonCard;
            Assert.That(card != null && card.Showing, Is.True, "the gene taught nothing");
            Assert.That(director.RunHeir.Genes.Contains(GeneId.Gambler), Is.True);
            Assert.That(card.LastTitle, Is.EqualTo(DenLessons.For(GeneId.Gambler).Title));
            Assert.That(card.Picture != null, Is.True, "the gene's lesson has no picture");
            yield return Tap(card);
            Assert.That(card.Showing, Is.False);
        }

        [UnityTest]
        public IEnumerator Every_new_lesson_has_a_kicker_and_a_picture()
        {
            foreach (LessonKind kind in Enum.GetValues(typeof(LessonKind)))
            {
                Assert.That(string.IsNullOrEmpty(LessonCard.KickerFor(kind)), Is.False, kind + " has no kicker");
            }

            string plain = LessonCard.KickerFor(LessonKind.Basics);
            Assert.That(LessonCard.KickerFor(LessonKind.Event), Is.Not.EqualTo(plain));
            Assert.That(LessonCard.KickerFor(LessonKind.Gene), Is.Not.EqualTo(plain));

            yield return UiHarness.Load(null);
            yield return Until(() => GameDirector.Current != null && GameDirector.Current.ScreenName == "Hall", 60f);
            var c = UiHarness.Context;
            var holder = new GameObject("Pictures", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(c.Ui.Overlay, false);

            var lessons = LessonCatalog.All.Where(l => l.Kind == LessonKind.Event || l.Kind == LessonKind.Gene).ToList();
            foreach (var trait in new[] { EliteTrait.Warded, EliteTrait.Frenzied, EliteTrait.Thieving, EliteTrait.Deathless }) lessons.Add(LessonCatalog.For(trait));
            Assert.That(lessons.Count(l => l.Kind == LessonKind.Gene), Is.GreaterThanOrEqualTo(17), "the later genes and the senses each have a lesson");
            foreach (var lesson in lessons)
            {
                Assert.That(DenPicture.Has(lesson), Is.True, lesson.Title + " has no picture");
                var picture = DenPicture.ForLesson(c.Ui, holder, lesson, Vector2.zero, LessonCard.PictureSize);
                Assert.That(picture != null, Is.True, lesson.Title + " builds no picture");
                Assert.That(picture.rect.width, Is.EqualTo(LessonCard.PictureSize.x).Within(1f), lesson.Title);
                Assert.That(picture.rect.height, Is.EqualTo(LessonCard.PictureSize.y).Within(1f), lesson.Title);
            }

            // The older lessons keep their cards as they were.
            Assert.That(DenPicture.Has(LessonCatalog.For(EliteTrait.Armor)), Is.False);
            yield return null;
            UnityEngine.Object.Destroy(holder.gameObject);

            // On the card itself the picture sits inside the frame, above the words.
            var card = LessonCard.Create(c.Ui);
            foreach (var lesson in new[] { DenLessons.Events, DenLessons.For(GeneId.Fanged), DenLessons.For(GeneId.NightBlind), LessonCatalog.For(EliteTrait.Deathless) })
            {
                GameDirector.Current.StartCoroutine(card.Show(lesson, null));
                yield return Frames(3);
                Assert.That(card.Showing, Is.True);
                Assert.That(card.Picture != null, Is.True, lesson.Title + " shows no picture on its card");
                var frame = (RectTransform)card.Picture.parent;
                var corners = new Vector3[4];
                card.Picture.GetWorldCorners(corners);
                var low = frame.InverseTransformPoint(corners[0]);
                var high = frame.InverseTransformPoint(corners[2]);
                Assert.That(low.x >= frame.rect.xMin - 1f && high.x <= frame.rect.xMax + 1f && low.y >= frame.rect.yMin - 1f && high.y <= frame.rect.yMax + 1f, Is.True,
                    lesson.Title + ": the picture leaves its card");
                yield return Tap(card);
            }

            GameDirector.Current.StartCoroutine(card.Show(LessonCatalog.For(EliteTrait.Armor), null));
            yield return Frames(3);
            Assert.That(card.Picture == null, Is.True, "an older lesson grew a picture");
            yield return Tap(card);
            UnityEngine.Object.Destroy(card.gameObject);
        }

        [UnityTest]
        public IEnumerator The_Codex_lists_a_den_event_once_met_and_draws_the_new_entries()
        {
            var met = DenEventCatalog.Get(DenEventId.TitheBowl);
            yield return UiHarness.Load(family =>
            {
                family.Codex.AddMeetings(DenEventCatalog.Key(DenEventId.TitheBowl), 2);
                family.Codex.AddMeetings(DenEventCatalog.Key(DenEventId.TitheBowl, 1), 1);
                family.Codex.See(GeneId.Gambler);
                family.Codex.See(GeneId.NightBlind);
                family.Codex.See(GeneComboId.Saint);
            });
            yield return Until(() => GameDirector.Current != null && GameDirector.Current.ScreenName == "Hall", 60f);
            var c = UiHarness.Context;
            c.Hall.Select(HallTab.Codex);
            yield return null;
            var page = UnityEngine.Object.FindObjectOfType<CodexPage>(true);
            Assert.That(page != null, Is.True, "no Codex page");
            Assert.That(CodexPage.ShelfRowWidth, Is.LessThanOrEqualTo(980f), "the shelf buttons do not fit the sheet");

            Assert.That(page.Open("Events"), Is.True, "the Codex has no Events shelf");
            yield return null;
            Assert.That(page.OpenShelf, Is.EqualTo("Events"));
            Assert.That(page.Titles.Count, Is.EqualTo(DenEventCatalog.All.Count));
            Assert.That(page.Titles[0], Is.EqualTo(met.Title), "the event that was met is not listed first");
            Assert.That(page.Titles.Count(t => t == "Sealed event"), Is.EqualTo(DenEventCatalog.All.Count - 1), "events never met are not sealed");
            Assert.That(page.Bodies[0].Contains(met.Choices[1].Label), Is.True, "the choice that was taken is not written in");
            Assert.That(page.Bodies[0].Contains(met.Choices[1].WonText), Is.True, "what the choice did is not written in");
            Assert.That(page.Bodies[0].Contains(met.Choices[0].Label + "."), Is.False, "a choice nobody took is written in");
            Assert.That(page.Pictures.Count, Is.EqualTo(1));
            Assert.That(page.Pictures[0], Is.EqualTo(DenEventCatalog.Key(DenEventId.TitheBowl)));

            // The harness family has read every lesson: the guide draws each new one.
            Assert.That(page.Open("Guide"), Is.True);
            yield return null;
            Assert.That(page.Pictures.Contains(DenLessons.Events.Id), Is.True, "the den events lesson has no picture in the guide");
            Assert.That(page.Pictures.Contains(DenLessons.GeneLessonId(GeneId.ThickSkull)), Is.True);
            Assert.That(page.Pictures.Contains(DenLessons.GeneLessonId(GeneId.Seasick)), Is.True);
            foreach (var trait in new[] { EliteTrait.Warded, EliteTrait.Frenzied, EliteTrait.Thieving, EliteTrait.Deathless })
            {
                Assert.That(page.Pictures.Contains(LessonCatalog.TraitId(trait)), Is.True, trait + " has no picture in the guide");
            }

            Assert.That(page.Open("Genes"), Is.True);
            yield return null;
            Assert.That(page.Pictures.Contains(DenLessons.GeneLessonId(GeneId.Gambler)), Is.True, "a later gene has no picture");
            Assert.That(page.Pictures.Contains(DenLessons.GeneLessonId(GeneId.NightBlind)), Is.True, "a sense has no picture");

            Assert.That(page.Open("Combos"), Is.True);
            yield return null;
            Assert.That(page.Pictures.Contains("combo:" + GeneComboId.Saint), Is.True, "a later combo has no picture");
        }

        [Test]
        public void The_run_summary_counts_den_events_and_their_gold()
        {
            Assert.That(RunSummaryView.EventsText(new RunEnd { Mode = GameModeId.Bloodline }), Is.Null, "a run without events gets a line");
            Assert.That(RunSummaryView.EventsText(new RunEnd { Events = 3, EventGold = 45 }), Is.EqualTo("3 den events: +45 gold"));
            Assert.That(RunSummaryView.EventsText(new RunEnd { Events = 1, EventGold = -20 }), Is.EqualTo("1 den event: 20 gold lost"));
            Assert.That(RunSummaryView.EventsText(new RunEnd { Events = 2 }), Is.EqualTo("2 den events, no gold either way"));
        }
    }
}
