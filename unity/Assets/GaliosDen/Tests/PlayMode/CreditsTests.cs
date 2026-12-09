using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>The credits sequence: opened from Settings and by the first end of the saga, left at will, one family's own page, and inside the screen on a phone.</summary>
    public sealed class CreditsTests
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        private static RunReport KeeperRun()
        {
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 15, GoldCarried = 800 };
            report.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            return report;
        }

        private static List<string> TextsIn(Component root) =>
            root.GetComponentsInChildren<TextMeshProUGUI>(true).Select(t => t.text).ToList();

        private static IEnumerator Until(System.Func<bool> done, float seconds = 6f)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
        }

        [UnityTest]
        public IEnumerator The_settings_row_opens_the_credits_leaving_closes_them_and_the_track_plays_on()
        {
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 3, false));
            var c = UiHarness.Context;
            yield return UiHarness.Wait(0.5f);

            c.Settings.Show(true, false);
            yield return UiHarness.Wait(0.4f);
            var row = UiHarness.Find("Settings/Card/CreditsRow").GetComponent<Button>();
            row.onClick.Invoke();
            yield return UiHarness.Wait(0.5f);

            Assert.That(c.Credits.Open, Is.True, "the Credits row did not open the credits");
            Assert.That(c.Settings.Open, Is.False, "the sheet should have closed behind it");
            Assert.That(c.Hall.Visible, Is.False, "the Hall's controls stay out of the way");
            Assert.That(c.Sound.Music.PlayingOnce, Is.True, "the credits track plays once through");

            c.Credits.Close();
            yield return Until(() => !c.Credits.Open);
            yield return UiHarness.Wait(0.3f);
            Assert.That(c.Credits.Open, Is.False);
            Assert.That(c.Hall.Visible, Is.True, "back in the Hall");
            Assert.That(c.Sound.Music.PlayingOnce, Is.True, "leaving does not cut the track off");
            Assert.That(c.Progression.CreditsSeen, Is.False, "a replay is not the ending");
        }

        [UnityTest]
        public IEnumerator Two_quick_taps_leave_and_one_does_not()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            var c = UiHarness.Context;
            c.Credits.Show(c.Progression, CreditsKind.Replay);
            yield return UiHarness.Wait(0.4f);

            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            c.Credits.OnPointerDown(data);
            c.Credits.OnPointerUp(data);
            yield return UiHarness.Wait(0.8f);
            Assert.That(c.Credits.Open, Is.True, "one tap only");
            c.Credits.OnPointerDown(data);
            c.Credits.OnPointerUp(data);
            c.Credits.OnPointerDown(data);
            c.Credits.OnPointerUp(data);
            yield return Until(() => !c.Credits.Open);
            Assert.That(c.Credits.Open, Is.False, "two taps leave");
        }

        [UnityTest]
        public IEnumerator The_first_fall_of_the_First_Keeper_rolls_the_credits_once_and_not_again()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            var family = c.Progression;
            yield return UiHarness.Wait(0.5f);

            var first = family.Record(KeeperRun());
            Assert.That(director.CreditsFor(first), Is.EqualTo(CreditsKind.Ending));
            director.ContinueAfter(first);
            yield return Until(() => c.Credits.Open);
            Assert.That(c.Credits.Open, Is.True, "the credits did not roll after the victory");
            Assert.That(c.Credits.Kind, Is.EqualTo(CreditsKind.Ending));
            Assert.That(family.CreditsSeen, Is.True, "that they were shown is saved");
            Assert.That(c.Sound.Music.PlayingOnce, Is.True);
            Assert.That(TextsIn(c.Credits), Has.Member("The den goes deeper."));

            c.Credits.Close();
            yield return Until(() => !c.Credits.Open);
            yield return UiHarness.Wait(1.2f);
            Assert.That(c.Hall.Visible, Is.True, "then the Hall (or the heir's choice) follows");

            family.OfferChildren(new Core.Randomness.SeededRandom(9));
            family.ChooseHeir(0);
            var second = family.Record(KeeperRun());
            Assert.That(second.SagaEnded, Is.False);
            Assert.That(director.CreditsFor(second), Is.Null);
            director.ContinueAfter(second);
            yield return UiHarness.Wait(2.5f);
            Assert.That(c.Credits.Open, Is.False, "once per save");
        }

        [UnityTest]
        public IEnumerator The_autopilot_skips_the_completion_credits()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            var family = c.Progression;
            yield return UiHarness.Wait(0.5f);

            director.Autopilot = Autopilot.Create("novice", 3);
            var summary = family.Record(KeeperRun());
            Assert.That(summary.SagaEnded, Is.True);
            Assert.That(director.CreditsFor(summary), Is.Null, "an automated run must never stall on the credits");
            director.ContinueAfter(summary);
            yield return UiHarness.Wait(1.5f);
            Assert.That(c.Credits.Open, Is.False);
            Assert.That(family.CreditsSeen, Is.False, "skipped, not shown");
            director.Autopilot = null;
        }

        [UnityTest]
        public IEnumerator Every_role_reads_Egecan_Aktan_and_the_family_page_lists_this_saves_heirs()
        {
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 4, false));
            var c = UiHarness.Context;
            var family = c.Progression;
            c.Credits.Show(family, CreditsKind.Replay);
            yield return UiHarness.Wait(0.3f);

            var texts = TextsIn(c.Credits);
            var roles = new[] { "Game Design", "Programming", "Art and Animation", "Music, composed by", "Sound", "Writing", "Balance", "Testing" };
            var all = c.Credits.GetComponentsInChildren<TextMeshProUGUI>(true).ToList();
            foreach (var role in roles)
            {
                var caption = all.FirstOrDefault(t => t.name == "Caption" && t.text == role);
                Assert.That(caption, Is.Not.Null, role);
                var name = caption.transform.parent.GetChild(caption.transform.GetSiblingIndex() + 1).GetComponent<TextMeshProUGUI>();
                Assert.That(name.text, Is.EqualTo("Egecan Aktan"), role + " must read Egecan Aktan");
            }

            Assert.That(texts.Count(t => t == "Egecan Aktan"), Is.GreaterThanOrEqualTo(9));
            Assert.That(texts, Has.Member("THE HOUSE OF " + family.Bloodline.FamilyName.ToUpperInvariant()));
            foreach (var heir in family.Bloodline.All.Where(h => Credits.Descended(h, family.Bloodline)))
            {
                Assert.That(texts, Has.Member(heir.Title), "the page should name " + heir.Title);
            }

            Assert.That(texts, Has.Member("Thank you for playing."));
            Assert.That(texts.Any(t => t.Contains("Made with Unity")), Is.True);
            Assert.That(texts.Any(t => t.Contains("Cinzel") && t.Contains("SIL Open Font License")), Is.True);
            foreach (var text in texts) Assert.That(text.ToLowerInvariant(), Does.Not.Contain("claude").And.Not.Contain("anthropic"));
        }

        [UnityTest]
        public IEnumerator The_roll_takes_about_a_minute_on_a_phone_and_every_line_stays_long_enough_to_read()
        {
            // A family with six generations: a long family page.
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 6, false));
            yield return UiHarness.Resolution(390, 844);
            var c = UiHarness.Context;
            c.Credits.Show(c.Progression, CreditsKind.Replay);
            yield return null;
            TestContext.WriteLine($"390x844: the roll took {c.Credits.OldSeconds:0} s before, {c.Credits.Seconds:0} s now (+{CreditsView.EndHold:0} s on the last page); a line stays {c.Credits.LineSeconds:0.0} s");
            Assert.That(c.Credits.Seconds, Is.InRange(60f, 75f), "the whole roll");
            Assert.That(c.Credits.OldSeconds / c.Credits.Seconds, Is.GreaterThanOrEqualTo(2f), "at least twice as fast as it was");
            Assert.That(c.Credits.LineSeconds, Is.GreaterThanOrEqualTo(4f), "a line crosses the screen too fast to read");
            c.Credits.Close();
        }

        [UnityTest]
        public IEnumerator Holding_hurries_the_roll_about_four_times_and_letting_go_slows_it_again()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            var c = UiHarness.Context;
            c.Credits.Show(c.Progression, CreditsKind.Replay);
            yield return UiHarness.Wait(1f);
            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);

            float p0 = c.Credits.Progress, t0 = Time.realtimeSinceStartup;
            yield return UiHarness.Wait(1.5f);
            float normal = (c.Credits.Progress - p0) / (Time.realtimeSinceStartup - t0);
            Assert.That(c.Credits.Hurrying, Is.False);

            c.Credits.OnPointerDown(data);
            yield return UiHarness.Wait(0.8f);   // past the hold threshold and the ramp
            Assert.That(c.Credits.Hurrying, Is.True, "a held touch hurries the roll");
            p0 = c.Credits.Progress;
            t0 = Time.realtimeSinceStartup;
            yield return UiHarness.Wait(1.5f);
            float held = (c.Credits.Progress - p0) / (Time.realtimeSinceStartup - t0);
            Assert.That(held / normal, Is.InRange(3.3f, 4.7f), "about four times as fast while held");

            c.Credits.OnPointerUp(data);
            yield return UiHarness.Wait(0.6f);
            Assert.That(c.Credits.Hurrying, Is.False, "letting go returns to the normal speed");
            Assert.That(c.Credits.Open, Is.True, "a long press is not a tap: it does not leave");
            c.Credits.Close();
        }

        [UnityTest]
        public IEnumerator The_roll_drifts_the_camera_runs_to_its_end_and_closes_itself()
        {
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 3, false));
            var c = UiHarness.Context;
            // About two seconds of wall time: long enough for the eased camera to follow.
            c.Credits.SpeedUp = 38f;
            var camera = c.Camera.transform;
            c.Credits.Show(c.Progression, CreditsKind.Replay);
            Assert.That(c.Credits.Seconds, Is.GreaterThanOrEqualTo(CreditsView.BaseSeconds), "never shorter than the normal roll");
            yield return null;
            var start = camera.position;
            float farthest = 0f;
            float until = Time.realtimeSinceStartup + 20f;
            while (c.Credits.Open && Time.realtimeSinceStartup < until)
            {
                farthest = Mathf.Max(farthest, Vector3.Distance(start, camera.position));
                yield return null;
            }

            Assert.That(c.Credits.Open, Is.False, "the credits should finish and close");
            Assert.That(c.Credits.Progress, Is.EqualTo(1f).Within(0.001f));
            Assert.That(farthest, Is.GreaterThan(1f), "the camera never drifted");
        }

        [UnityTest]
        public IEnumerator Reduced_motion_turns_the_roll_into_pages_that_close_by_themselves()
        {
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 3, false);
                family.ReducedMotion = true;
            });
            var c = UiHarness.Context;
            c.Credits.SpeedUp = 120f;
            c.Credits.Show(c.Progression, CreditsKind.Replay);
            Assert.That(c.Credits.Paged, Is.True);
            yield return null;
            var groups = c.Credits.GetComponentsInChildren<CanvasGroup>(true).Where(g => g.name == "Page").ToList();
            Assert.That(groups.Count, Is.GreaterThan(3), "one page a section or so");
            float until = Time.realtimeSinceStartup + 25f;
            while (c.Credits.Open && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(c.Credits.Open, Is.False);
        }

        [UnityTest]
        public IEnumerator The_roll_allocates_nothing_while_it_runs()
        {
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 3, false));
            var c = UiHarness.Context;
            c.Credits.Show(c.Progression, CreditsKind.Replay);
            yield return UiHarness.Wait(2.5f); // the opening title has written itself in
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) yield return null;
            long rolling = System.GC.GetAllocatedBytesForCurrentThread() - before;

            c.Credits.Close();
            yield return Until(() => !c.Credits.Open);
            yield return UiHarness.Wait(1.5f);
            before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) yield return null;
            long idle = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(rolling - idle, Is.LessThan(8 * 1024), $"the roll allocated {rolling - idle} bytes over 60 frames");
        }

        [UnityTest]
        public IEnumerator The_credits_fit_a_phone_both_rolling_and_in_pages()
        {
            foreach (bool reduced in new[] { false, true })
            {
                yield return UiHarness.Load(family =>
                {
                    UiHarness.SeedHistory(family, 6, false);
                    family.ReducedMotion = reduced;
                });
                yield return UiHarness.Resolution(1080, 2340);
                var c = UiHarness.Context;
                c.Credits.Show(c.Progression, CreditsKind.Ending);
                yield return UiHarness.Wait(0.4f);

                var space = c.Credits.GetComponent<RectTransform>();
                var problems = new List<string>();
                foreach (var label in c.Credits.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (label.name == "Notices" || label.name == "Hint") continue;
                    var rect = UiHarness.LocalRect(space, label.rectTransform);
                    if (rect.xMin < space.rect.xMin - 1f || rect.xMax > space.rect.xMax + 1f)
                    {
                        problems.Add($"{label.name} '{label.text}' leaves the screen sideways ({rect})");
                    }
                }

                problems.AddRange(UiHarness.Problems("Credits", new[] { "Back", "Notices", "Hint" }));
                Assert.That(problems, Is.Empty, reduced ? "pages" : "roll");
                if (reduced) yield return UiHarness.Wait(0.2f);
                c.Credits.Close();
                yield return Until(() => !c.Credits.Open);
                UiHarness.Teardown();
            }
        }
    }
}
