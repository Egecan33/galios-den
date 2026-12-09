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
            Assert.That(GameDirector.BossNameFor(run, 18), Is.EqualTo("Gatekeeper Gabalio"));
            Assert.That(GameDirector.BossNameFor(run, 17), Is.Null);

            run.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            string name = GameDirector.BossNameFor(run, 18);
            Assert.That(name, Is.EqualTo(GameDirector.SecretBossName));
            Assert.That(name.Contains("Galio"), Is.False, name);
            Assert.That(name.Contains("Gabalio"), Is.False, name);
            Assert.That(name.Contains("Ultimate"), Is.False, name);
            Assert.That(GameDirector.BossNameFor(run, 3), Is.EqualTo("Gatekeeper Gabalio"));
            Assert.That(GameDirector.BossNameFor(run, 21), Is.EqualTo("The Hexmother"));

            run.Stats.BossesDefeated.Add(BossId.UltimateGalio);
            Assert.That(GameDirector.BossNameFor(run, 33), Is.EqualTo("Gatekeeper Gabalio"), "he wakes once per run");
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
            Assert.That(GameDirector.BossNameFor(classic, 18), Is.EqualTo("Gatekeeper Gabalio"), "Classic never wakes him");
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
            var page = c.Hall.CodexPage;
            Assert.That(page, Is.Not.Null, "no Codex page");
            int rules = LessonCatalog.All.Count(l => l.Kind == LessonKind.Basics || l.Kind == LessonKind.Boss || l.Kind == LessonKind.Discovery);
            foreach (string section in new[] { CodexBook.Bosses, CodexBook.Rules })
            {
                yield return Open(page, section);
                Assert.That(page.Tiles(section).Count, Is.GreaterThan(4), section + " is empty");
                Assert.That(page.Tiles(section).Any(tile => tile.Label.text.Contains("Ultimate")), Is.False, section + " names him before he is met");
                Assert.That(page.GetComponentsInChildren<WrathPortrait>(true).Length, Is.EqualTo(0), section + " shows him before he is met");
            }

            Assert.That(page.Entries(CodexBook.Rules).Count, Is.EqualTo(rules));

            // He is met and his lesson is read.
            c.Progression.Codex.Meet(EnemyCatalog.UltimateGalio.Id);
            // Read straight into the record: MarkLearned is the pacing gate a card passes, and would hold a good-to-know card back.
            c.Progression.Codex.Learn(lesson.Id);
            page.Refresh();
            foreach (string section in new[] { CodexBook.Bosses, CodexBook.Rules })
            {
                yield return Open(page, section);
                var his = page.Tiles(section).Where(tile => tile.Label.text == "Ultimate Gabalio").ToList();
                Assert.That(his.Count, Is.EqualTo(1), section + " should show him once");
                var pictures = his[0].GetComponentsInChildren<WrathPortrait>(false);
                Assert.That(pictures.Length, Is.EqualTo(1), section + " shows him without his picture");
                Assert.That(pictures[0].Medallion.Icon.sprite, Is.SameAs(UiArt.Icon(IconId.Gatekeeper)));
                Assert.That(pictures[0].Medallion.Icon.sprite, Is.Not.Null);

                // His page opens on his picture too.
                his[0].Press();
                Assert.That(page.Sheet.Open, Is.True);
                Assert.That(page.Sheet.Title.text, Is.EqualTo("Ultimate Gabalio"));
                Assert.That(page.Sheet.GetComponentsInChildren<WrathPortrait>(false).Length, Is.EqualTo(1), "his page has no picture of him");
                if (gallery)
                {
                    yield return UiHarness.Wait(0.6f);
                    yield return UiHarness.Capture("codex-secret-boss-" + section);
                }

                page.CloseSheet();
                yield return UiHarness.Wait(0.2f);
            }

            Assert.That(page.GetComponentsInChildren<WrathPortrait>(false).Length, Is.EqualTo(2), "one picture in each of his two sections");
            Assert.That(page.Entries(CodexBook.Rules).Count, Is.EqualTo(rules + 1));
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

        /// <summary>Opens a Codex section and waits until all its tiles are built.</summary>
        private static IEnumerator Open(CodexPage page, string section)
        {
            page.SetOpen(section, true);
            float until = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < until && !page.Settled) yield return null;
            page.BuildAll();
            yield return null;
        }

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
