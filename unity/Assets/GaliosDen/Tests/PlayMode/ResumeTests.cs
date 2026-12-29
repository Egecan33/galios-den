using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Continuing a descent (unity/DESIGN.md, "Continuing a descent") in the
    /// real scene: a game closed mid-fight and opened again continues to the
    /// same end as a run that never stopped; the Hall's card, its ABANDON and
    /// its confirmation; a broken or older snapshot is dropped; every mode is
    /// saved and continued; the card fits a phone. "Closing" the game is
    /// loading the scene again: nothing of the old session survives but what
    /// the save store holds.
    /// </summary>
    public sealed class ResumeTests
    {
        private const string Slot = "resume-test";

        [SetUp]
        public void SetUp() => new SaveService(Slot).Clear();

        [TearDown]
        public void TearDown()
        {
            new SaveService(Slot).Clear();
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static LaunchOptions Saved(string autopilot, ulong seed) =>
            LaunchOptions.Create(autopilot, speed: 4f, seed: seed, fresh: false, nameHouse: false, saveSlot: Slot);

        private static GameDirector Director => GameDirector.Current;

        /// <summary>Opens the game (again) with these options and waits for the Hall.</summary>
        private static IEnumerator Open(LaunchOptions options, System.Action<Progression> prepare = null)
        {
            LaunchOptions.Override = options;
            GameBootstrap.PrepareFamily = family =>
            {
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
                prepare?.Invoke(family);
            };
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (Director == null || Director.ScreenName != "Hall")) yield return null;
            Assert.That(Director, Is.Not.Null, "the game did not start");
            Assert.That(Director.ScreenName, Is.EqualTo("Hall"));
            yield return null;
        }

        /// <summary>Stops the session in play, so nothing more reaches the store before the next one opens.</summary>
        private static void Quiet()
        {
            if (Director == null) return;
            Director.StopAllCoroutines();
            Director.gameObject.SetActive(false);
        }

        /// <summary>Waits (game running) until <paramref name="done"/>, failing after <paramref name="seconds"/>.</summary>
        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
            Assert.That(done(), Is.True, "timed out waiting for " + what + "; last state " + WebBridge.LastState);
        }

        /// <summary>Everything a finished run comes to, but its clock.</summary>
        private static string Print(RunReport report)
        {
            var s = report.Stats;
            var text = new StringBuilder();
            text.Append(report.Mode).Append('|').Append(report.Outcome).Append('|').Append(report.Floor).Append('|').Append(report.GoldCarried).Append('|').Append(report.KillerName)
                .Append('|').Append(report.GateToll).Append("|kills ").Append(s.Kills).Append("|bosses ").Append(string.Join(",", s.BossesDefeated))
                .Append("|met ").Append(string.Join(",", s.EnemiesMet)).Append("|beat ").Append(string.Join(",", s.EnemiesDefeated))
                .Append("|perfects ").Append(s.Perfects).Append("|parries ").Append(s.Parries).Append('/').Append(s.PerfectParries).Append("|dodges ").Append(s.Dodges)
                .Append("|hits ").Append(s.HitsTaken).Append("|floors ").Append(s.FloorsCleared).Append("|rooms ").Append(s.RoomsWon)
                .Append("|patterns ").Append(string.Join(",", s.PatternsMet)).Append("|games ").Append(string.Join(",", s.MinigamesPlayed))
                .Append("|gear ").Append(string.Join(",", s.GearFound.Select(g => g.Key)));
            return text.ToString();
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator A_game_closed_mid_fight_continues_to_the_same_end_as_one_never_closed()
        {
            const ulong seed = 5;

            // The run that is never closed.
            yield return Open(Saved("human", seed));
            yield return Until(() => Director.ScreenName == "Result", 300f, "the uninterrupted run's end");
            string expected = Print(Director.LastReport);
            Assert.That(Director.LastReport.Resumes, Is.EqualTo(0));
            Assert.That(new SaveService(Slot).LoadRun(), Is.Null, "a finished run left its snapshot behind");

            // The same family and seed again, closed in the middle of a fight after a few rooms.
            Quiet();
            new SaveService(Slot).Clear();
            yield return Open(Saved("human", seed));
            yield return Until(() =>
            {
                var run = Director.CurrentRun;
                var saved = Director.LastSnapshot;
                return run != null && run.Phase == RunPhase.Fighting && saved != null && saved.PendingAction() == RunPending.None && (saved.floor > 1 || saved.slot >= 2);
            }, 240f, "a fight after a saved room");
            var onDisk = new SaveService(Slot).LoadRun();
            Assert.That(onDisk, Is.Not.Null, "nothing was written to the store");
            Assert.That(onDisk.version, Is.EqualTo(RunSnapshot.CurrentVersion));
            string where = DescendPage.WhereOf(onDisk);

            // Opened again: the Hall offers the descent, nothing else starts, and the autopilot continues it.
            yield return Open(Saved("human", seed));
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            Assert.That(Director.WaitingRun, Is.Not.Null, "the Hall does not offer the descent");
            Assert.That(page.ResumeCard.gameObject.activeInHierarchy, Is.True);
            Assert.That(page.WhereLine, Is.EqualTo(where));
            Assert.That(page.DescendButton.Locked, Is.True, "DESCEND starts another run while one waits");
            Assert.That(c.Progression.InTheDen, Is.True, "the waiting heir's gear can be changed");
            c.Hall.PressDescend();
            yield return new WaitForSeconds(0.5f);
            // The autopilot presses CONTINUE about four seconds into the Hall, which may fall inside this half second:
            // then the run below is the waiting one, continued. Any other run is the failure.
            Assert.That(Director.ScreenName == "Hall" || (Director.CurrentRun != null && Director.CurrentRun.Resumes == 1), Is.True,
                "another run started while one waits");

            yield return Until(() => Director.CurrentRun != null, 30f, "CONTINUE");
            Assert.That(Director.CurrentRun.Resumes, Is.EqualTo(1));
            yield return Until(() => Director.ScreenName == "Result", 300f, "the continued run's end");
            Assert.That(Director.LastReport.Resumes, Is.EqualTo(1));
            Assert.That(Print(Director.LastReport), Is.EqualTo(expected), "the continued run ended elsewhere");
            Assert.That(c.Summary.Lines.Any(l => l.Contains("Resumed once")), Is.True, "the summary does not say it was resumed: " + string.Join(" / ", c.Summary.Lines));
            Assert.That(new SaveService(Slot).LoadRun(), Is.Null, "the recorded run left its snapshot behind");
            Assert.That(c.Progression.InTheDen, Is.False);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Abandon_asks_first_then_drops_the_descent_as_the_pause_menu_does()
        {
            yield return Open(Saved("human", 3));
            yield return Until(() => Director.LastSnapshot != null && Director.LastSnapshot.PendingAction() == RunPending.None, 120f, "a saved room");
            int runs = UiHarness.Context.Progression.Runs;

            // Opened again by a player (no autopilot): the card waits for a choice.
            yield return Open(Saved(null, 3));
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            Assert.That(Director.WaitingRun, Is.Not.Null);
            Assert.That(UiHarness.Find("Hall/Content/Descend/Modes").activeSelf, Is.False, "the mode strip shows beside the waiting descent");
            Assert.That(page.PactShown, Is.False);

            page.AbandonButton.Press();
            Assert.That(page.AbandonAsking, Is.True, "ABANDON did not ask first");
            Assert.That(Director.WaitingRun, Is.Not.Null, "the question alone dropped the descent");
            page.CancelAbandon();
            Assert.That(page.AbandonAsking, Is.False);
            Assert.That(Director.WaitingRun, Is.Not.Null, "KEEP IT dropped the descent");
            Assert.That(new SaveService(Slot).RunText, Is.Not.Empty);

            page.AbandonButton.Press();
            page.ConfirmAbandon();
            yield return null;
            Assert.That(Director.WaitingRun, Is.Null);
            Assert.That(new SaveService(Slot).RunText, Is.Empty, "the snapshot stayed in the store");
            Assert.That(c.Progression.Runs, Is.EqualTo(runs), "an abandoned descent was recorded");
            Assert.That(c.Progression.InTheDen, Is.False);
            Assert.That(page.ResumeCard.gameObject.activeSelf, Is.False);
            Assert.That(page.DescendButton.Locked, Is.False);
            Assert.That(UiHarness.Find("Hall/Content/Descend/Modes").activeSelf, Is.True);

            yield return Open(Saved(null, 3));
            Assert.That(Director.WaitingRun, Is.Null, "the abandoned descent came back");

            // The pause menu's ABANDON RUN drops the snapshot too.
            yield return Open(Saved("human", 3));
            yield return Until(() => Director.LastSnapshot != null && Director.CurrentRun != null && !Director.CurrentRun.IsOver, 120f, "a run under way");
            Assert.That(new SaveService(Slot).RunText, Is.Not.Empty);
            UiHarness.Find("Pause/Panel/Abandon").GetComponent<CarvedButton>().Press();
            UiHarness.Find("Pause/Abandon descent/Card/Yes").GetComponent<CarvedButton>().Press();
            yield return Until(() => Director.ScreenName == "Hall" && Director.CurrentRun == null, 20f, "the Hall after ABANDON RUN");
            Assert.That(new SaveService(Slot).RunText, Is.Empty, "the pause menu's abandon left the snapshot");
        }

        /// <summary>In a fight the two stand a step apart, and step back when it ends. Leaving in the middle of one must not pull the heir away from the fire.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator An_heir_who_leaves_in_the_middle_of_a_fight_stands_by_the_fire()
        {
            yield return Open(Saved("human", 3));
            var c = UiHarness.Context;
            var hero = c.Hero.Mover;
            yield return Until(() => Director.CurrentRun != null && !Director.CurrentRun.IsOver && Mathf.Abs(hero.position.x) > 0.3f && Mathf.Abs(hero.position.x) < 3f, 120f, "a fight with the two a step apart");
            UiHarness.Find("Pause/Panel/Abandon").GetComponent<CarvedButton>().Press();
            UiHarness.Find("Pause/Abandon descent/Card/Yes").GetComponent<CarvedButton>().Press();
            yield return Until(() => Director.ScreenName == "Hall" && Director.CurrentRun == null, 20f, "the Hall after ABANDON RUN");
            Director.Autopilot = null;
            yield return UiHarness.Wait(1.5f);
            Assert.That(Director.ScreenName, Is.EqualTo("Hall"));
            Assert.That(hero.gameObject.activeInHierarchy, Is.True);
            Assert.That(Vector3.Distance(hero.position, c.Dungeon.Hall.HeirSpot.position), Is.LessThan(0.01f), "the heir stands at " + hero.position + ", the fire is at " + c.Dungeon.Hall.HeirSpot.position);
            Assert.That(Quaternion.Angle(hero.rotation, c.Dungeon.Hall.HeirSpot.rotation), Is.LessThan(1f), "the heir looks another way");
        }

        [UnityTest]
        public IEnumerator A_broken_older_or_stale_snapshot_is_dropped_and_the_family_still_loads()
        {
            yield return Open(Saved(null, 4));
            var family = UiHarness.Context.Progression;
            string house = family.Bloodline.FamilyName;
            var stale = JsonUtility.ToJson(new RunSnapshot { mode = nameof(GameModeId.Bloodline), familyRuns = family.Runs + 3, familyYear = family.Bloodline.Year });

            foreach (var text in new[] { "{not json", "{\"version\":0,\"mode\":\"Bloodline\"}", "{\"version\":99}", stale })
            {
                new SaveService(Slot).WriteRunText(text);
                LogAssert.ignoreFailingMessages = true;
                yield return Open(Saved(null, 4));
                LogAssert.ignoreFailingMessages = false;
                Assert.That(Director.WaitingRun, Is.Null, "a bad snapshot was offered: " + text);
                Assert.That(UiHarness.Context.Hall.DescendPage.ResumeCard.gameObject.activeSelf, Is.False);
                Assert.That(new SaveService(Slot).RunText, Is.Empty, "a bad snapshot stayed in the store: " + text);
                Assert.That(UiHarness.Context.Progression.Bloodline.FamilyName, Is.EqualTo(house), "the family did not load beside a bad snapshot");
                Assert.That(UiHarness.Context.Progression.InTheDen, Is.False);
            }
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Every_mode_is_saved_and_continued_in_that_mode()
        {
            var modes = new[] { GameModeId.Bloodline, GameModeId.DailyDen, GameModeId.BossRush, GameModeId.Gauntlet, GameModeId.Classic };
            foreach (var mode in modes)
            {
                // The last mode's continued run is still playing: stop it before the store is emptied, or it writes again.
                Quiet();
                new SaveService(Slot).Clear();
                yield return Open(Saved("perfect", 21), family => UiHarness.SeedHistory(family, 5, false));
                var c = UiHarness.Context;
                Assert.That(c.Progression.IsModeUnlocked(mode), Is.True, mode + " is locked for the seeded family");
                c.Hall.DescendPage.Choose(mode);
                yield return Until(() => Director.CurrentRun != null && Director.CurrentRun.Mode == mode && Director.LastSnapshot != null
                    && Director.LastSnapshot.PendingAction() != RunPending.Start, 180f, mode + ": a saved room");
                var saved = new SaveService(Slot).LoadRun();
                Assert.That(saved, Is.Not.Null, mode + ": nothing in the store");
                Assert.That(saved.mode, Is.EqualTo(mode.ToString()));
                int floor = saved.floor;

                yield return Open(Saved("perfect", 21));
                Assert.That(Director.WaitingRun, Is.Not.Null, mode + ": the Hall does not offer the descent");
                Assert.That(UiHarness.Context.Hall.DescendPage.WhereLine, Does.StartWith(ModeCatalog.Get(mode).Name), mode + ": the card names another mode");
                yield return Until(() => Director.CurrentRun != null, 30f, mode + ": CONTINUE");
                var run = Director.CurrentRun;
                Assert.That(run.Mode, Is.EqualTo(mode));
                Assert.That(run.Resumes, Is.EqualTo(1));
                Assert.That(run.Floor, Is.GreaterThanOrEqualTo(floor));
                int kills = run.Kills;
                yield return Until(() => run.IsOver || run.Kills > kills || run.Floor > floor, 120f, mode + ": play after continuing");
            }
        }

        // ---------- The card on a phone ----------

        [UnityTest]
        public IEnumerator The_waiting_card_fits_at_390x844() => CardAt(390, 844);

        [UnityTest]
        public IEnumerator The_waiting_card_fits_at_1080x1920() => CardAt(1080, 1920);

        [UnityTest]
        public IEnumerator The_waiting_card_fits_at_390x664() => CardAt(390, 664);

        [UnityTest]
        public IEnumerator The_waiting_card_fits_at_360x640() => CardAt(360, 640);

        private static IEnumerator CardAt(int width, int height)
        {
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 4, false));
            yield return UiHarness.Resolution(width, height);
            var c = UiHarness.Context;
            var family = c.Progression;
            var snapshot = new Run(RunSetup.ForFamily(family, GameModeId.Bloodline, 7)).Snapshot(RunPending.Start);
            snapshot.resumes = 2;
            c.Hall.DescendPage.SetWaiting(snapshot, family.Bloodline.Current);
            yield return UiHarness.Wait(0.6f);

            var problems = UiHarness.Problems("Hall", new[]
            {
                "Header/Crest", "Header/Settings", "Header/Title", "Header/Wallet", "Header/Generation",
                "Content/Descend/HeirCard", "Content/Descend/Resume", "Content/Descend/TodayBanner", "TabBar",
            });
            problems.AddRange(UiHarness.Problems("Hall", new[]
            {
                "Content/Descend/Resume/Icon", "Content/Descend/Resume/Kicker", "Content/Descend/Resume/Name", "Content/Descend/Resume/Where",
                "Content/Descend/Resume/Continue", "Content/Descend/Resume/Abandon",
            }));
            problems.AddRange(UiHarness.Problems("Hall", new[] { "Content/Descend/HeirCard/Descend", "Content/Descend/HeirCard/Portrait", "Content/Descend/HeirCard/Chips" }));
            var tabs = Enumerable.Range(0, 7).Select(i => "TabBar/Tabs/" + UiHarness.Find("Hall/TabBar/Tabs").transform.GetChild(i).name).ToList();
            problems.AddRange(UiHarness.Problems("Hall", tabs));

            foreach (var name in new[] { "Kicker", "Name", "Where" })
            {
                var text = UiHarness.Find("Hall/Content/Descend/Resume/" + name).GetComponent<TMPro.TextMeshProUGUI>();
                text.ForceMeshUpdate();
                if (text.isTextOverflowing || text.textBounds.size.x > text.rectTransform.rect.width + 1f)
                    problems.Add($"\"{text.text}\" is {text.textBounds.size.x:0} wide in a {text.rectTransform.rect.width:0} box");
            }

            // CONTINUE is the big one; ABANDON smaller beside it; both a thumb's height.
            var go = c.Hall.DescendPage.ContinueButton.Rect.rect;
            var drop = c.Hall.DescendPage.AbandonButton.Rect.rect;
            Assert.That(drop.width * drop.height, Is.LessThan(go.width * go.height * 0.6f), "ABANDON is not the smaller button");
            Assert.That(drop.height, Is.GreaterThanOrEqualTo(88f));
            Assert.That(UiHarness.Find("Hall/Content/Descend/Modes").activeSelf, Is.False);
            Assert.That(c.Hall.DescendPage.PactShown, Is.False, "the pact bar shows while a descent waits");
            Assert.That(c.Hall.DescendPage.DescendButton.Locked, Is.True);

            // The confirmation sits over everything, inside the screen.
            c.Hall.DescendPage.AbandonButton.Press();
            yield return UiHarness.Wait(0.3f);
            Assert.That(c.Hall.DescendPage.AbandonAsking, Is.True);
            var card = UiHarness.Find("Abandon descent/Card").GetComponent<RectTransform>();
            var space = UiHarness.Find("Hall").GetComponent<RectTransform>();
            var rect = UiHarness.LocalRect(space, card);
            if (rect.xMin < space.rect.xMin - 1 || rect.xMax > space.rect.xMax + 1) problems.Add("the confirmation leaves the screen " + rect);
            yield return UiHarness.Capture($"resume-card-{width}x{height}");
            c.Hall.DescendPage.CancelAbandon();
            Assert.That(problems, Is.Empty);
        }

        [UnityTest]
        public IEnumerator The_first_waiting_card_teaches_continuing_and_the_codex_keeps_it()
        {
            UiHarness.Lessons = true;
            var lesson = LessonCatalog.For(BasicLesson.Continue);
            yield return UiHarness.Load(family =>
            {
                foreach (var other in LessonCatalog.All)
                {
                    if (other != lesson) family.MarkLearned(other);
                }
            });
            var c = UiHarness.Context;
            var family = c.Progression;
            Assert.That(family.HasLearned(lesson), Is.False);
            var snapshot = new Run(RunSetup.ForFamily(family, GameModeId.Bloodline, 7)).Snapshot(RunPending.Start);
            c.Hall.DescendPage.SetWaiting(snapshot, family.Bloodline.Current);
            // Good to know: the CONTINUE button says what it does; the lesson comes as a tip, tapped open here.
            GaliosDen.Game.UI.LessonCard card = null;
            yield return UiHarness.ReadTip(lesson, x => card = x);
            Assert.That(card, Is.Not.Null, "no lesson card");
            Assert.That(card.Showing, Is.True, "the lesson did not show with the first card");
            Assert.That(card.LastTitle, Is.EqualTo("Continuing a Descent"));
            Assert.That(family.HasLearned(lesson), Is.True);
            Assert.That(card.GetComponentInChildren<FamilyDemo>(), Is.Not.Null, "the lesson has no picture");

            var picture = CodexBook.LessonPicture(lesson);
            Assert.That(picture.Kind, Is.EqualTo(CodexPictureKind.Demo), "the Codex entry has no picture of its own");
            Assert.That(LessonCatalog.All.Contains(lesson), Is.True);
        }
    }
}
