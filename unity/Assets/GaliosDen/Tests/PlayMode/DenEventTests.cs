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
            Assert.That(run.EventGateShut, Is.True, "letting it shut did not seal the gate");
            Assert.That(director.Presenter.Standing != null && director.Presenter.Standing.GateShown, Is.True, "the HUD does not say the gate is shut");
            c.Events.PressContinue();
            yield return Until(() => !c.Events.Visible, 5f);
            director.Autopilot = pilot;

            yield return Until(() => director.ScreenName == "Gate" || run.IsOver, 240f);
            Assert.That(director.ScreenName, Is.EqualTo("Gate"), "the floor's gate never came");
            director.Autopilot = null;
            Assert.That(run.EventGateShut, Is.True);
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
            Assert.That(run.EventGateShut, Is.False, "the next floor's gate is shut too");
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

            // Good to know: a tip beside the event card, tapped open here.
            GaliosDen.Game.UI.LessonCard card = null;
            yield return Until(() => c.Events.Visible, 120f);
            yield return UiHarness.ReadTip(DenLessons.Events, x => card = x);
            Assert.That(card != null && card.Showing, Is.True, "the first event card taught nothing");
            Assert.That(card.LastTitle, Is.EqualTo(DenLessons.Events.Title));
            Assert.That(card.EventPicture != null, Is.True, "the den events lesson has no picture");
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

            GaliosDen.Game.UI.LessonCard card = null;
            yield return Until(() => director.Run != null, 30f);
            yield return UiHarness.ReadTip(DenLessons.For(GeneId.Gambler), x => card = x, 30f);
            Assert.That(card != null && card.Showing, Is.True, "the gene taught nothing");
            Assert.That(director.RunHeir.Genes.Contains(GeneId.Gambler), Is.True);
            Assert.That(card.LastTitle, Is.EqualTo(DenLessons.For(GeneId.Gambler).Title));
            Assert.That(card.EventPicture != null, Is.True, "the gene's lesson has no picture");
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
                var picture = DenPicture.ForLesson(c.Ui, holder, lesson, Vector2.zero, LessonCard.EventPictureSize);
                Assert.That(picture != null, Is.True, lesson.Title + " builds no picture");
                Assert.That(picture.rect.width, Is.EqualTo(LessonCard.EventPictureSize.x).Within(1f), lesson.Title);
                Assert.That(picture.rect.height, Is.EqualTo(LessonCard.EventPictureSize.y).Within(1f), lesson.Title);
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
                Assert.That(card.EventPicture != null, Is.True, lesson.Title + " shows no picture on its card");
                var frame = (RectTransform)card.EventPicture.parent;
                var corners = new Vector3[4];
                card.EventPicture.GetWorldCorners(corners);
                var low = frame.InverseTransformPoint(corners[0]);
                var high = frame.InverseTransformPoint(corners[2]);
                Assert.That(low.x >= frame.rect.xMin - 1f && high.x <= frame.rect.xMax + 1f && low.y >= frame.rect.yMin - 1f && high.y <= frame.rect.yMax + 1f, Is.True,
                    lesson.Title + ": the picture leaves its card");
                yield return Tap(card);
            }

            GameDirector.Current.StartCoroutine(card.Show(LessonCatalog.For(EliteTrait.Armor), null));
            yield return Frames(3);
            Assert.That(card.EventPicture == null, Is.True, "an older lesson grew a picture");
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
            var page = c.Hall.CodexPage;
            Assert.That(page != null, Is.True, "no Codex page");

            // The Den Events section: its lesson, then the ten events, the met one first and the rest sealed.
            var entries = page.Entries(CodexBook.Events);
            Assert.That(entries[0].Key, Is.EqualTo(CodexBook.LessonKey(DenLessons.Events)), "the den events lesson does not open the section");
            var events = entries.Where(e => e.Key.StartsWith("event:", StringComparison.Ordinal)).ToList();
            Assert.That(events.Count, Is.EqualTo(DenEventCatalog.All.Count));
            Assert.That(events[0].Name, Is.EqualTo(met.Title), "the event that was met is not listed first");
            Assert.That(events.Count(e => e.Name == "Sealed event" && !e.Known), Is.EqualTo(DenEventCatalog.All.Count - 1), "events never met are not sealed");
            var facts = events[0].Facts;
            Assert.That(facts.Any(f => f.Label == met.Choices[1].Label && f.Text.Contains(met.Choices[1].WonText) && !f.Sealed), Is.True, "the choice that was taken is not written in");
            Assert.That(facts.Any(f => f.Label == met.Choices[0].Label), Is.False, "a choice nobody took is written in");
            Assert.That(facts.Any(f => f.Sealed && f.Text.Contains("Nobody has tried it")), Is.True, "an untried choice is not left sealed");
            Assert.That(events.All(e => e.Picture.Kind == CodexPictureKind.Demo), Is.True, "a den event has no picture");
            Assert.That(events[0].Picture.DemoKey, Is.EqualTo(DenEventCatalog.Key(DenEventId.TitheBowl)));

            // The harness family has read every lesson: each new one shows the picture its card shows.
            Assert.That(page.EntryFor(CodexBook.LessonKey(DenLessons.Events)).Picture.DemoKey, Is.EqualTo(DenLessons.Events.Id), "the den events lesson has no picture");
            foreach (var gene in new[] { GeneId.ThickSkull, GeneId.Seasick, GeneId.Gambler, GeneId.NightBlind, GeneId.WordBlind, GeneId.TopsyTurvy })
            {
                var lesson = page.EntryFor(CodexBook.LessonKey(DenLessons.For(gene)));
                Assert.That(lesson, Is.Not.Null, gene + "'s lesson is not in the Codex");
                Assert.That(page.Entries(CodexBook.Genes).Contains(lesson), Is.True, gene + "'s lesson is not with the genes");
                Assert.That(lesson.Picture.DemoKey, Is.EqualTo(DenLessons.GeneLessonId(gene)), gene + "'s lesson has no picture");
            }

            foreach (var trait in new[] { EliteTrait.Warded, EliteTrait.Frenzied, EliteTrait.Thieving, EliteTrait.Deathless })
            {
                var lesson = page.EntryFor(CodexBook.LessonKey(LessonCatalog.For(trait)));
                Assert.That(page.Entries(CodexBook.Traits).Contains(lesson), Is.True, trait + " is not with the elite traits");
                Assert.That(lesson.Picture.DemoKey, Is.EqualTo(LessonCatalog.TraitId(trait)), trait + " has no mark");
            }

            // A later gene and a later combo are the heir wearing them, like every other gene.
            Assert.That(page.EntryFor(CodexBook.GeneKey(GeneId.Gambler)).Picture.Kind, Is.EqualTo(CodexPictureKind.Heir));
            Assert.That(page.EntryFor(CodexBook.ComboKey(GeneComboId.Saint)).Known, Is.True);
            Assert.That(page.EntryFor(CodexBook.ComboKey(GeneComboId.Saint)).Picture.Kind, Is.EqualTo(CodexPictureKind.Heir));

            // The section opens with a still picture on each tile; the met event's sheet plays its picture.
            page.SetOpen(CodexBook.Events, true);
            for (int i = 0; i < 120 && !page.Settled; i++) yield return null;
            var tiles = page.Tiles(CodexBook.Events);
            Assert.That(tiles.Count, Is.EqualTo(entries.Count));
            Assert.That(tiles[1].Demo, Is.Not.Null, "the met event's tile has no picture");
            Assert.That(tiles[1].Demo.enabled, Is.False, "the tile's picture moves");
            Assert.That(page.OpenEntry(CodexBook.EventKey(DenEventId.TitheBowl)), Is.True);
            yield return null;
            Assert.That(page.Sheet.Demo != null && page.Sheet.Demo.enabled, Is.True, "the event's picture does not move on its sheet");
            page.CloseSheet();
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
