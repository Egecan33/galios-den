using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Settings' "Reset all progress" asks three times, each time with its
    /// confirming control elsewhere and the last one held; a no at any step
    /// leaves the save as it was, byte for byte; a yes founds a new family in
    /// place and keeps the device's preferences. Saves go to a slot of their own.
    /// </summary>
    public sealed class ResetProgressTests
    {
        private const string Slot = "test-reset-progress";

        [SetUp]
        public void SetUp() => new SaveService(Slot).EraseAll();

        [TearDown]
        public void TearDown()
        {
            new SaveService(Slot).EraseAll();
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static IEnumerator Boot(System.Action<Progression> prepare)
        {
            LaunchOptions.Override = LaunchOptions.Create(null, speed: 1f, seed: 7, fresh: false, nameHouse: true, saveSlot: Slot);
            GameBootstrap.PrepareFamily = family =>
            {
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
                family.RenameHouse("Hartwell");
                prepare?.Invoke(family);
            };
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));
            yield return UiHarness.Wait(0.3f);
        }

        private static string Stored => new SaveService(Slot).RawSave;

        [UnityTest]
        public IEnumerator Every_step_must_be_confirmed_and_a_no_at_any_step_keeps_the_save_byte_for_byte()
        {
            yield return Boot(family =>
            {
                UiHarness.SeedHistory(family, 3, false);
                family.Muted = true;
                family.ReducedMotion = true;
                family.Tips = false;
                family.HallMusic = "crypt";
            });
            var c = UiHarness.Context;
            var family = c.Progression;
            var settings = c.Settings;
            var reset = settings.ResetAll;
            GameDirector.Current.FlushSaves();
            string founder = family.Bloodline.Founder.Name;
            int people = family.Bloodline.All.Count;
            Assert.That(people, Is.GreaterThan(3), "the seeded family has a history");
            string before = Stored;
            Assert.That(before, Is.Not.Empty);

            settings.Show(true, false);
            yield return null;

            // A no at step 1.
            settings.AskResetProgress();
            Assert.That(reset.Step, Is.EqualTo(1));
            Assert.That(reset.Title, Does.Contain("RESET"));
            string label1 = ButtonLabel(reset.ResetButton);
            var place1 = reset.ResetButton.Rect.anchoredPosition;
            reset.KeepButton.Press();
            Assert.That(reset.Open, Is.False);
            Assert.That(Stored, Is.EqualTo(before), "KEEP MY HOUSE at step 1 changed the save");

            // A no at step 2, by closing Settings.
            settings.AskResetProgress();
            reset.ResetButton.Press();
            Assert.That(reset.Step, Is.EqualTo(2), "one yes moves to the second question, no further");
            Assert.That(reset.Body, Does.Contain(founder), "the second question names the founder");
            Assert.That(ButtonLabel(reset.ResetButton), Is.Not.EqualTo(label1), "the second yes has other words");
            Assert.That(reset.ResetButton.Rect.anchoredPosition, Is.Not.EqualTo(place1), "the second yes is somewhere else");
            settings.Close();
            Assert.That(reset.Open, Is.False, "closing Settings answers no");
            Assert.That(settings.Open, Is.True, "and leaves Settings open");
            Assert.That(Stored, Is.EqualTo(before));

            // A no at step 3: a tap on the seal is not enough, a short hold is not enough, the scrim cancels.
            settings.AskResetProgress();
            reset.ResetButton.Press();
            reset.ResetButton.Press();
            Assert.That(reset.Step, Is.EqualTo(3));
            Assert.That(reset.ResetButton.gameObject.activeSelf, Is.False, "the last step has no button to tap");
            Assert.That(reset.Seal.gameObject.activeSelf, Is.True);
            var sensor = reset.Seal.GetComponentInChildren<ResetProgressSheet.HoldSensor>();
            sensor.Press();
            yield return UiHarness.Wait(ResetProgressSheet.HoldSeconds * 0.5f);
            Assert.That(reset.HoldProgress, Is.InRange(0.2f, 0.95f), "the ring fills while held");
            sensor.Release();
            Assert.That(reset.HoldProgress, Is.EqualTo(0f), "letting go empties it");
            Assert.That(reset.Step, Is.EqualTo(3));
            UiHarness.Find("Reset progress/Scrim").GetComponent<Button>().onClick.Invoke();
            Assert.That(reset.Open, Is.False, "a tap outside answers no");
            Assert.That(Stored, Is.EqualTo(before), "the save changed although the reset was refused");
            Assert.That(family.Bloodline.All.Count, Is.EqualTo(people));

            // A waiting descent is cleared with everything else.
            PlayerPrefs.SetString(SaveService.RunKey + "." + Slot, "{\"version\":1}");
            PlayerPrefs.SetString(SaveService.BackupKey + "." + Slot, before);

            // All three yeses.
            bool done = false;
            GameDirector.Current.ProgressWasReset += () => done = true;
            settings.AskResetProgress();
            reset.ResetButton.Press();
            reset.ResetButton.Press();
            sensor.Press();
            float until = Time.realtimeSinceStartup + ResetProgressSheet.HoldSeconds + 2f;
            while (Time.realtimeSinceStartup < until && !done) yield return null;
            Assert.That(done, Is.True, "holding the seal did not reset");
            yield return null;

            Assert.That(settings.Open, Is.False);
            Assert.That(family.Bloodline.All.Count, Is.LessThanOrEqualTo(4), "a fresh family is only the founding household");
            Assert.That(family.Bloodline.Year, Is.EqualTo(1));
            Assert.That(family.Wallet, Is.EqualTo(0));
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(0));
            Assert.That(family.Stats.Runs, Is.EqualTo(0));
            Assert.That(family.Codex.Lessons.Count, Is.EqualTo(0), "lessons seen are forgotten: the tips show again");
            Assert.That(family.Codex.ReadPages.Count, Is.EqualTo(0));
            Assert.That(family.Codex.Enemies.Count, Is.EqualTo(0));
            Assert.That(family.TutorialDone, Is.False);
            Assert.That(family.AwaitsHouseName, Is.True);
            Assert.That(c.HouseName.Open, Is.True, "the new house is asked for its name, as on a first launch");
            Assert.That(family.Muted, Is.True, "sound is a device preference");
            Assert.That(family.ReducedMotion, Is.True);
            Assert.That(family.Tips, Is.False, "the Tips switch is kept");
            Assert.That(family.HallMusic, Is.EqualTo("crypt"), "the Hall's music is kept");
            Assert.That(GameDirector.Current.WaitingRun, Is.Null);
            Assert.That(new SaveService(Slot).LoadRun(), Is.Null, "the waiting descent was not erased");
            Assert.That(new SaveService(Slot).HasBackup, Is.False, "the old family's backup was left behind");
            string after = Stored;
            Assert.That(after, Is.Not.Empty, "the new family was not written at once");
            // The founder's whole record, not the bare name: a new family may draw the same first name (it drew "Duru" twice once).
            var record = System.Text.RegularExpressions.Regex.Match(before,
                "\"name\":\"" + System.Text.RegularExpressions.Regex.Escape(founder) + "\",\"heroClass\":\"[^\"]*\",\"genes\":\\[[^\\]]*\\]");
            Assert.That(record.Success, Is.True, "the founder's record was not found in the old save");
            Assert.That(after, Does.Not.Contain(record.Value), "the old founder is still in the save");
            var reloaded = new SaveService(Slot).Load();
            Assert.That(reloaded.Bloodline.All.Count, Is.EqualTo(family.Bloodline.All.Count));
            Assert.That(reloaded.Muted, Is.True);
        }

        [UnityTest]
        public IEnumerator No_reset_while_a_descent_is_on_screen()
        {
            yield return Boot(null);
            var c = UiHarness.Context;
            c.Settings.ResetAllowed = () => false;
            c.Settings.Show(true, false);
            c.Settings.AskResetProgress();
            Assert.That(c.Settings.ResetAll.Open, Is.False);
            yield return null;
        }

        private static string ButtonLabel(CarvedButton button) => button.GetComponentsInChildren<TMP_Text>(true).First().text;

        // ---------- Tips ----------

        private static IEnumerable<LessonCard> Cards() => Object.FindObjectsByType<LessonCard>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        [UnityTest]
        public IEnumerator With_tips_off_a_first_descent_runs_with_no_card_and_no_stuck_pause()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family => family.Tips = false);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var director = GameDirector.Current;
            var family = UiHarness.Context.Progression;
            Assert.That(family.Codex.Lessons.Count, Is.EqualTo(0), "nothing read yet");

            UiHarness.Context.Hall.PressDescend();
            until = Time.realtimeSinceStartup + 40f;
            while (Time.realtimeSinceStartup < until && !director.Challenges.IsPlaying)
            {
                Assert.That(Cards().Any(card => card.Showing), Is.False, "a lesson card showed with the tips off");
                yield return null;
            }

            Assert.That(director.Challenges.IsPlaying, Is.True, "the first fight never began");
            Assert.That(Time.timeScale, Is.GreaterThan(0f), "the game was left paused");
            Assert.That(Cards().Any(card => card.Showing), Is.False);
            Assert.That(family.Codex.Lessons.Count, Is.EqualTo(0), "a skipped lesson must stay unread");
            Assert.That(family.SkippedLessons, Does.Contain(LessonCatalog.ModeId(GaliosDen.Core.Modes.GameModeId.Bloodline)), "the lessons passed by are noted");
            foreach (var lesson in LessonCatalog.All) Assert.That(CodexBook.Readable(family, lesson), Is.True, lesson.Id + " is sealed in the Codex with the tips off");
        }

        [UnityTest]
        public IEnumerator Turning_tips_on_shows_the_next_unseen_lesson_at_its_moment_and_nothing_at_once()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                family.Tips = false;
            });
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var c = UiHarness.Context;
            var family = c.Progression;
            var mode = LessonCatalog.For(GaliosDen.Core.Modes.GameModeId.Bloodline);
            Assert.That(CodexBook.Readable(family, mode), Is.True);

            c.Settings.Show(true, false, true, family.Tips);
            yield return null;
            Assert.That(c.Settings.TipsSwitch.On, Is.False);
            c.Settings.TipsSwitch.Toggle();
            Assert.That(family.Tips, Is.True);
            c.Settings.Close();
            yield return UiHarness.Wait(1.2f);
            Assert.That(Cards().Any(card => card.Showing), Is.False, "turning the tips on replayed a card at once");
            Assert.That(CodexBook.Readable(family, mode), Is.False, "with the tips on an unread lesson is sealed again");

            // The mode is good to know: at its moment its tip shows (DESIGN, "Pacing the lessons"), tapped open here.
            c.Hall.PressDescend();
            LessonCard card = null;
            yield return UiHarness.ReadTip(mode, x => card = x);
            Assert.That(card != null && card.Showing, Is.True, "the unseen mode lesson did not show at its moment");
            Assert.That(card.LastTitle, Is.EqualTo("Bloodline"));
            yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.3f);
            card.GetComponentsInChildren<Button>(true).First(b => b.name == "Tap").onClick.Invoke();
            yield return UiHarness.Wait(0.5f);
        }

        [UnityTest]
        public IEnumerator Reset_tips_with_the_tips_off_says_so_and_offers_to_turn_them_on()
        {
            yield return UiHarness.Load(family => family.Tips = false);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var c = UiHarness.Context;
            var family = c.Progression;
            Assert.That(family.Codex.Lessons.Count, Is.GreaterThan(0));

            c.Settings.Show(true, false, true, false);
            c.Settings.AskResetTips();
            Assert.That(c.Settings.ConfirmOffersTips, Is.True, "the question does not mention that the tips are off");
            c.Settings.ConfirmResetOnly();
            Assert.That(family.Tips, Is.False, "\"just reset them\" leaves the switch off");
            Assert.That(LessonCatalog.All.Any(l => family.Codex.HasLearned(l.Id)), Is.False, "every lesson counts as unseen again");

            c.Settings.AskResetTips();
            c.Settings.ConfirmReset();
            Assert.That(family.Tips, Is.True, "the yes turns the tips on");
            Assert.That(c.Settings.TipsSwitch.On, Is.True);
            yield return null;
        }

        // ---------- Layout ----------

        [UnityTest] public IEnumerator Settings_fits_at_390x844() => SettingsAt(780, 1688);

        [UnityTest] public IEnumerator Settings_fits_at_390x664() => SettingsAt(780, 1328);

        [UnityTest] public IEnumerator Settings_fits_at_360x640() => SettingsAt(720, 1280);

        [UnityTest] public IEnumerator Settings_fits_at_1080x1920() => SettingsAt(1080, 1920);

        private static readonly string[] Rows = { "Mute", "LanguageRow", "MusicRow", "EffectsRow", "Visual sound cues", "Reduced motion", "Tips", "Reset tips", "BackupRow", "CreditsRow", "Reset all progress", "Close" };

        private static IEnumerator SettingsAt(int width, int height)
        {
            yield return UiHarness.Load(null);
            yield return UiHarness.Resolution(width, height);
            var c = UiHarness.Context;
            c.Settings.Show(true, false);
            yield return UiHarness.Wait(0.5f);
            var card = c.Settings.Card;
            var space = (RectTransform)c.Settings.transform;
            var names = Rows.Concat(new[] { c.Settings.HasHaptics ? "Haptics" : "Keys" }).ToList();
            var problems = Overlaps(space, names.Select(n => (n, (RectTransform)card.Find(n))).ToList());
            problems.AddRange(Overflows(card));
            Assert.That(problems, Is.Empty, $"{width}x{height}: " + string.Join("; ", problems));

            // The three questions fit too.
            c.Settings.AskResetProgress();
            var reset = c.Settings.ResetAll;
            for (int step = 1; step <= ResetProgressSheet.Steps; step++)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                var panel = reset.Panel;
                var parts = new List<(string, RectTransform)> { ("Card", panel) };
                var inside = new[] { "Step", "Title", "Body", "Keep", step < 3 ? "Reset" : "Seal", step < 3 ? null : "SealLabel" }.Where(n => n != null)
                    .Select(n => (n, (RectTransform)panel.Find(n))).ToList();
                var stepProblems = Overlaps(space, parts);
                stepProblems.AddRange(Overlaps(panel, inside));
                stepProblems.AddRange(Overflows(panel));
                Assert.That(stepProblems, Is.Empty, $"{width}x{height} step {step}: " + string.Join("; ", stepProblems));
                yield return UiHarness.Wait(0.3f);
                yield return UiHarness.Capture($"settings-reset-{step}-{width}x{height}");
                if (step < 3) reset.ResetButton.Press();
            }

            reset.Cancel();
            yield return UiHarness.Capture($"settings-{width}x{height}");
        }

        /// <summary>Pairs of rects that overlap, and rects that leave <paramref name="space"/>.</summary>
        public static List<string> Overlaps(RectTransform space, IReadOnlyList<(string Name, RectTransform Rect)> parts)
        {
            var screen = space.rect;
            var rects = parts.Select(p => (p.Name, R: UiHarness.LocalRect(space, p.Rect))).ToList();
            var problems = new List<string>();
            for (int i = 0; i < rects.Count; i++)
            {
                var a = rects[i].R;
                if (a.xMin < screen.xMin - 1 || a.xMax > screen.xMax + 1 || a.yMin < screen.yMin - 1 || a.yMax > screen.yMax + 1)
                {
                    problems.Add($"{rects[i].Name} leaves its space ({a} in {screen})");
                }

                for (int j = i + 1; j < rects.Count; j++)
                {
                    if (a.Overlaps(rects[j].R)) problems.Add($"{rects[i].Name} x {rects[j].Name}");
                }
            }

            return problems;
        }

        /// <summary>Texts under <paramref name="root"/> that overflow or are cut short with an ellipsis.</summary>
        public static List<string> Overflows(Transform root)
        {
            var problems = new List<string>();
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(false))
            {
                if (string.IsNullOrEmpty(text.text)) continue;
                text.ForceMeshUpdate();
                if (text.isTextOverflowing || text.firstOverflowCharacterIndex >= 0) problems.Add($"\"{text.text}\" overflows {text.name}");
            }

            return problems;
        }
    }
}
