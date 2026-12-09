using System;
using System.Collections;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Ultimate Galio in the game layer: the gate does not name him before he
    /// is met, his catalogue entry builds the red-eyed Galio, and the Codex
    /// keeps him off its shelves until he is met and then shows his picture.
    /// </summary>
    public sealed class SecretBossTests
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static Run NewRun(GameModeId mode = GameModeId.Bloodline) =>
            new Run(new RunSetup(SimFamilies.Profile(HeroClassId.Knight), 1, mode));

        [Test]
        public void The_gate_names_the_rotation_boss_but_not_the_one_the_Keepers_fall_wakes()
        {
            var run = NewRun();
            Assert.That(GameDirector.BossNameFor(run, 18), Is.EqualTo("Gatekeeper Galio"));
            Assert.That(GameDirector.BossNameFor(run, 17), Is.Null);

            run.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            string name = GameDirector.BossNameFor(run, 18);
            Assert.That(name, Is.EqualTo(GameDirector.SecretBossName));
            Assert.That(name.Contains("Galio"), Is.False, name);
            Assert.That(name.Contains("Gabalio"), Is.False, name);
            Assert.That(name.Contains("Ultimate"), Is.False, name);
            Assert.That(GameDirector.BossNameFor(run, 3), Is.EqualTo("Gatekeeper Galio"));
            Assert.That(GameDirector.BossNameFor(run, 21), Is.EqualTo("The Hexmother"));

            run.Stats.BossesDefeated.Add(BossId.UltimateGalio);
            Assert.That(GameDirector.BossNameFor(run, 33), Is.EqualTo("Gatekeeper Galio"), "he wakes once per run");
        }

        [Test]
        public void Modes_without_a_gate_boss_still_name_none()
        {
            Assert.That(GameDirector.BossNameFor(null, 18), Is.Null);
            foreach (var mode in new[] { GameModeId.BossRush, GameModeId.Gauntlet })
            {
                var run = NewRun(mode);
                run.Stats.BossesDefeated.Add(BossId.FirstKeeper);
                Assert.That(GameDirector.BossNameFor(run, 18), Is.Null, mode.ToString());
            }

            var classic = NewRun(GameModeId.Classic);
            classic.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            Assert.That(GameDirector.BossNameFor(classic, 18), Is.EqualTo("Gatekeeper Galio"), "Classic never wakes him");
        }

        [Test]
        public void His_catalogue_entry_builds_Galio_in_wrath_and_taller()
        {
            var art = Resources.Load<GameArt>("GameArt");
            Assert.That(art, Is.Not.Null, "GameArt should load from Resources.");
            var cast = new CastBuilder(new ModelKit(art));
            var holder = new GameObject("SecretBossTests").transform;
            try
            {
                var gatekeeper = cast.Enemy(holder, EnemyCatalog.Galio);
                var ultimate = cast.Enemy(holder, EnemyCatalog.UltimateGalio);
                var model = GalioModel.Of(ultimate);
                Assert.That(model, Is.Not.Null, "Ultimate Galio is built as a GalioModel.");
                Assert.That(model.Wrath, Is.True);
                Assert.That(GalioModel.Of(gatekeeper).Wrath, Is.False);
                Assert.That(ultimate.transform.localScale.y, Is.GreaterThan(gatekeeper.transform.localScale.y * 1.05f));
            }
            finally
            {
                Object.DestroyImmediate(holder.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator The_Codex_has_no_row_for_him_until_he_is_met_and_then_shows_his_picture()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            yield return WaitForHall();
            var c = UiHarness.Context;
            var lesson = LessonCatalog.For(BossId.UltimateGalio);
            bool gallery = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"));

            c.Hall.Select(HallTab.Codex);
            yield return UiHarness.Wait(0.4f);
            var page = Object.FindObjectOfType<CodexPage>();
            Assert.That(page, Is.Not.Null, "no Codex page");
            foreach (string shelf in new[] { "Guide", "Bestiary" })
            {
                yield return Open(page, shelf);
                Assert.That(Rows(page).Length, Is.GreaterThan(10), shelf + " is empty");
                Assert.That(Rows(page).Any(row => Label(row.transform, "Title").Contains("Ultimate")), Is.False, shelf + " names him before he is met");
                Assert.That(page.GetComponentsInChildren<WrathPortrait>(true).Length, Is.EqualTo(0), shelf + " shows him before he is met");
            }

            yield return Open(page, "Guide");
            Assert.That(Label(page.Root, "Count").Contains(" of " + LessonCatalog.All.Count + " lessons"), Is.True, Label(page.Root, "Count"));

            // He is met and his lesson is read.
            c.Progression.Codex.Meet(EnemyCatalog.UltimateGalio.Id);
            c.Progression.MarkLearned(lesson);
            foreach (string shelf in new[] { "Bestiary", "Guide" })
            {
                yield return Open(page, shelf);
                page.Refresh();
                yield return null;
                yield return null;
                var pictures = page.GetComponentsInChildren<WrathPortrait>(true);
                Assert.That(pictures.Length, Is.EqualTo(1), shelf + " should show his picture once");
                var row = pictures[0].GetComponentInParent<EntryRow>();
                Assert.That(row, Is.Not.Null, "his picture is not in a row");
                Assert.That(Label(row.transform, "Title"), Is.EqualTo("Ultimate Gabalio"));
                Assert.That(pictures[0].Medallion.Icon.sprite, Is.SameAs(UiArt.Icon(IconId.Gatekeeper)));
                Assert.That(pictures[0].Medallion.Icon.sprite, Is.Not.Null);
                if (shelf == "Bestiary") Assert.That(row.Medallion.gameObject.activeSelf, Is.False, "the skull still shows beside his face");

                if (!gallery) continue;
                var scroll = page.GetComponentInChildren<ScrollRect>(true);
                scroll.content.anchoredPosition = new Vector2(0, Mathf.Max(0f, row.Y - 500f));
                yield return UiHarness.Wait(0.6f);
                yield return UiHarness.Capture("codex-secret-boss-" + shelf.ToLowerInvariant());
            }

            Assert.That(Label(page.Root, "Count").Contains(" of " + (LessonCatalog.All.Count + 1) + " lessons"), Is.True, Label(page.Root, "Count"));
        }

        [UnityTest]
        public IEnumerator His_lesson_card_names_him_as_a_new_boss()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            yield return WaitForHall();
            var c = UiHarness.Context;
            var card = LessonCard.Create(c.Ui);
            c.Hall.StartCoroutine(card.Show(LessonCatalog.For(BossId.UltimateGalio), null));
            yield return null;
            yield return null;
            Assert.That(card.Showing, Is.True, "no card for his lesson");
            Assert.That(card.LastTitle, Is.EqualTo("Ultimate Gabalio"));
            Assert.That(Label(card.transform, "Card/Kicker"), Is.EqualTo("NEW BOSS"));
            Assert.That(Label(card.transform, "Card/Body").Contains("red eyes"), Is.True);
            Assert.That(card.GetComponentsInChildren<WrathPortrait>(false).Length, Is.EqualTo(1), "his lesson card has no picture of him");
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY")))
            {
                yield return UiHarness.Wait(0.5f);
                yield return UiHarness.Capture("lesson-secret-boss");
            }

            yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.3f);
            card.GetComponentsInChildren<Button>(true).First(b => b.name == "Tap").onClick.Invoke();
            float close = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < close && card.Showing) yield return null;
            Assert.That(card.Showing, Is.False, "the tap did not close the card");
        }

        private static IEnumerator WaitForHall()
        {
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
        }

        /// <summary>Opens a Codex shelf and waits for the old rows to go.</summary>
        private static IEnumerator Open(CodexPage page, string shelf)
        {
            page.GetComponentsInChildren<CarvedButton>(true).First(b => b.name == shelf).Press();
            yield return null;
            yield return null;
        }

        private static EntryRow[] Rows(CodexPage page) => page.GetComponentsInChildren<EntryRow>(true);

        /// <summary>The text of the label at <paramref name="path"/> under <paramref name="root"/>, read without a TextMeshPro reference.</summary>
        private static string Label(Transform root, string path)
        {
            var label = root.Find(path);
            Assert.That(label, Is.Not.Null, "nothing at " + path);
            var graphic = label.GetComponent<Graphic>();
            return (string)graphic.GetType().GetProperty("text").GetValue(graphic);
        }
    }
}
