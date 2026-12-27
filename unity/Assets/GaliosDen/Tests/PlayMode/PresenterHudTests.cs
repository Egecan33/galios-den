using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Art;
using GaliosDen.Game.Flow;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// What the fight writes over itself: banners take turns, the gold counter never runs backwards when coins land
    /// late, a damage number at the side stays on the screen, and the Training Yard starts with a clean HUD.
    /// </summary>
    public sealed class PresenterHudTests
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static GameDirector Director => GameDirector.Current;

        private static int GoldShown(TMP_Text label) => int.TryParse(label.GetParsedText(), out int gold) ? gold : -1;

        private static TMP_Text GoldLabel() =>
            UiHarness.Context.Hud.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == "Amount");

        [UnityTest]
        public IEnumerator Banners_take_turns_and_none_is_lost()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            var popups = UiHarness.Context.Popups;
            yield return GearDenTests.Until(() => popups.BannersWaiting == 0 && popups.GetComponentsInChildren<RectTransform>().All(t => t.name != "Banner"), 5f);

            // The kill's own banner, then what the vow and the Ledger paid for the same kill, then the floor's.
            popups.Banner("THE HEXMOTHER FALLS", "Her last curse was a word", Palette.Gold, 1.1f);
            GearDenTests.Raise(Director.Run, nameof(Run.Noted), new RunNote(RunNoteKind.VowKept, 40));
            GearDenTests.Raise(Director.Run, nameof(Run.Noted), new RunNote(RunNoteKind.TrialWon, 25));
            int last = popups.Banner("FLOOR 3 CLEARED", "Stairs lead down", Palette.Gold, 1.0f);

            var seen = new List<string>();
            int most = 0;
            bool captured = false;
            float until = Time.realtimeSinceStartup + 12f;
            while (Time.realtimeSinceStartup < until && !popups.BannerGone(last))
            {
                int up = 0;
                foreach (var t in popups.GetComponentsInChildren<RectTransform>())
                {
                    if (t.name != "Banner") continue;
                    up++;
                    string title = t.Find("Title").GetComponent<TMP_Text>().text;
                    if (!seen.Contains(title)) seen.Add(title);
                }

                most = Mathf.Max(most, up);
                if (!captured && seen.Contains("VOW KEPT"))
                {
                    captured = true;
                    yield return UiHarness.Wait(0.9f);
                    yield return UiHarness.Capture("presenter-banner");
                }

                yield return null;
            }

            Assert.That(most, Is.EqualTo(1), "two banners were printed over each other");
            Assert.That(seen, Is.EqualTo(new[] { "THE HEXMOTHER FALLS", "VOW KEPT", "THE LEDGER PAYS", "FLOOR 3 CLEARED" }));
            Assert.That(popups.BannerGone(last), Is.True, "the last banner never had its turn");
        }

        [UnityTest]
        public IEnumerator The_gold_counter_never_runs_backwards()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            var run = Director.Run;
            var label = GoldLabel();

            // As Core does it: the kill's gold and its coins first, then what the Ledger adds in the same moment.
            run.AddGold(50);
            GearDenTests.Raise(run, nameof(Run.LootDropped), new LootDrop(50, false, false));
            run.AddGold(100);
            GearDenTests.Raise(run, nameof(Run.Noted), new RunNote(RunNoteKind.TrialWon, 100));

            int shown = 0;
            float until = Time.realtimeSinceStartup + 2.5f;
            while (Time.realtimeSinceStartup < until)
            {
                int now = GoldShown(label);
                Assert.That(now, Is.GreaterThanOrEqualTo(shown), "the counter went back when the coins landed");
                shown = now;
                yield return null;
            }

            Assert.That(shown, Is.EqualTo(run.Gold));
        }

        [UnityTest]
        public IEnumerator A_number_at_the_side_stays_on_the_screen()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            var c = UiHarness.Context;
            var root = (RectTransform)c.Popups.transform;
            var corners = new Vector3[4];
            foreach (float side in new[] { 0f, 1f })
            {
                var at = c.Camera.Camera.ViewportToWorldPoint(new Vector3(side, 0.55f, 5f));
                string text = side > 0.5f ? "-1284" : "+1 HEALTH POTION, AND A LONG LINE THAT IS WIDER THAN THE SCREEN ITSELF";
                c.Popups.Float(text, at, Palette.Miss, 96f, 180f, 1.2f);
                yield return UiHarness.Wait(0.4f);
                if (side > 0.5f) yield return UiHarness.Capture("presenter-number-edge");
                var label = c.Popups.GetComponentsInChildren<TMP_Text>().First(t => t.text == text);
                label.ForceMeshUpdate();
                var bounds = label.textBounds;
                float left = root.InverseTransformPoint(label.transform.TransformPoint(bounds.min)).x;
                float right = root.InverseTransformPoint(label.transform.TransformPoint(bounds.max)).x;
                Assert.That(left, Is.GreaterThanOrEqualTo(root.rect.xMin), text + " is cut on the left");
                Assert.That(right, Is.LessThanOrEqualTo(root.rect.xMax), text + " is cut on the right");
            }
        }

        [UnityTest]
        public IEnumerator A_tall_boss_speaks_under_the_line_on_its_rule()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            var c = UiHarness.Context;
            c.Hud.EnemyNoteLabel.text = "THE FIRST KEEPER  Plated. Every boss's attacks, phase by phase, one after the other\n+75 HP from servants";
            yield return null;
            float ceiling = c.Popups.BottomOf(c.Hud.EnemyNoteLabel);
            Assert.That(ceiling, Is.GreaterThan(0f));
            const string quote = "“I kept this door before you had a name.”";
            c.Popups.Float(quote, c.Camera.Camera.ViewportToWorldPoint(new Vector3(0.5f, 0.95f, 5f)), Palette.InkSoft, 40f, 70f, 1.2f, default, true, ceiling);
            var label = c.Popups.GetComponentsInChildren<TMP_Text>().First(t => t.text == quote);
            for (float until = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < until && label.isActiveAndEnabled;)
            {
                var root = (RectTransform)c.Popups.transform;
                float top = root.InverseTransformPoint(label.transform.TransformPoint(label.textBounds.max)).y - root.rect.yMin;
                Assert.That(top, Is.LessThanOrEqualTo(ceiling), "the boss's words run into the line on its rule");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator The_training_yard_shows_nothing_of_the_last_run()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return GearDenTests.Until(() => Director != null && Director.ScreenName == "Hall", 60f);
            yield return UiHarness.Resolution(1080, 1920);
            var c = UiHarness.Context;
            // What a run leaves on the HUD when it ends.
            c.Hud.SetGold(340, false);
            c.Hud.SetPotions(3, 2, 1, true);
            c.Hud.SetSatchel(4, false);
            c.Hud.SetSand(42);

            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            yield return GearDenTests.Until(() => Director.Presenter.Enemy != null && c.Hud.isActiveAndEnabled, 20f);
            yield return UiHarness.Wait(0.8f);
            yield return UiHarness.Capture("presenter-yard");
            Assert.That(GoldShown(GoldLabel()), Is.EqualTo(0), "the last run's gold");
            Assert.That(c.Hud.SatchelShown, Is.False, "the last run's satchel");
            var texts = c.Hud.GetComponentsInChildren<TMP_Text>();
            Assert.That(texts.Any(t => t.name == "Sand"), Is.False, "the last run's sand clock");
            Assert.That(texts.Where(t => t.name == "Count").All(t => t.text == "0"), Is.True, "the last run's potions");
        }
    }
}
