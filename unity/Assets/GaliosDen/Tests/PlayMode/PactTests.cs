using System.Collections;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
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
    /// The Pact of Damnation in the game: the bar above DESCEND and its sheet
    /// on a phone, the HUD's Blight sigil, the summary's pact lines, the
    /// lessons (once each, never for the autopilot) and the playtest option.
    /// </summary>
    public sealed class PactTests
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        /// <summary>Gabalio felled once, an heir chosen, the pact already open (as for a family that has felled the Bone Colossus).</summary>
        private static void Veteran(Progression family)
        {
            var past = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 3, GoldCarried = 300 };
            past.Stats.BossesDefeated.Add(BossId.Galio);
            family.Record(past);
            family.Pact.Opened = true;
            family.OfferChildren(new SeededRandom(5));
            family.ChooseHeir(0);
            family.TutorialDone = true;
        }

        private static IEnumerator Hall()
        {
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
            yield return new WaitForSecondsRealtime(0.6f);
        }

        [UnityTest]
        public IEnumerator The_pact_bar_sits_above_DESCEND_and_its_sheet_swears_clears_and_remembers()
        {
            yield return UiHarness.Load(Veteran);
            yield return UiHarness.Resolution(1080, 2337); // a 390x844 phone at the canvas's 1080 width
            yield return Hall();
            var c = UiHarness.Context;
            var family = c.Progression;
            var page = c.Hall.DescendPage;

            Assert.That(page.PactShown, Is.True, "no pact bar once Gabalio has fallen");
            var space = (RectTransform)page.transform;
            var bar = UiHarness.LocalRect(space, page.PactButton.Rect);
            var descend = UiHarness.LocalRect(space, page.DescendButton.Rect);
            Assert.That(bar.height, Is.GreaterThanOrEqualTo(96f), "the pact bar is too small to tap");
            Assert.That(bar.yMin, Is.GreaterThanOrEqualTo(descend.yMax), "the pact bar overlaps DESCEND");
            Assert.That(bar.yMin - descend.yMax, Is.LessThan(40f), "the pact bar is not directly above DESCEND");

            page.Choose(GameModeId.DailyDen);
            Assert.That(page.PactShown, Is.False, "the Daily Den is the same for everyone");
            page.Choose(GameModeId.TrainingYard);
            Assert.That(page.PactShown, Is.False, "the Training Yard takes no pact");
            page.Choose(GameModeId.BossRush);
            Assert.That(page.PactShown, Is.True, "Boss Rush may take the pact");
            page.Choose(GameModeId.Bloodline);

            page.PactButton.Press();
            yield return new WaitForSecondsRealtime(0.5f);
            var sheet = page.PactSheet;
            Assert.That(sheet != null && sheet.Open, Is.True, "the sheet did not open");
            Assert.That(sheet.Rows.Count, Is.EqualTo(PactCatalog.Count));
            foreach (var row in sheet.Rows)
            {
                Assert.That(row.PlusButton.Rect.rect.height, Is.GreaterThanOrEqualTo(96f), row.Id + " stepper too small");
                Assert.That(row.Minus.Rect.rect.width, Is.GreaterThanOrEqualTo(96f), row.Id + " stepper too small");
            }

            var whetted = sheet.Rows.First(r => r.Id == PactConditionId.WhettedFangs);
            whetted.PlusButton.Press();
            whetted.PlusButton.Press();
            Assert.That(family.SwornPact.Rank(PactConditionId.WhettedFangs), Is.EqualTo(2));
            Assert.That(sheet.Nudge(PactConditionId.GateToll, +1), Is.True);
            int blight = family.SwornPact.Blight;
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.That(sheet.TotalText, Does.Contain(blight.ToString()));
            Assert.That(sheet.Nudge(PactConditionId.Hourglass, +1), Is.False, "a locked condition was sworn");
            Assert.That(sheet.Rows.First(r => r.Id == PactConditionId.Hourglass).RuleText, Does.Contain("First Keeper"));
            Assert.That(whetted.RuleText, Does.Contain("12%"));

            sheet.ClearButton.Press();
            Assert.That(family.SwornPact.IsEmpty, Is.True, "CLEAR ALL left a condition");
            sheet.Nudge(PactConditionId.BitterDraughts, +1);
            sheet.DoneButton.Press();
            Assert.That(sheet.Open, Is.False);
            Assert.That(page.PactButton.LabelText, Does.Contain("BLIGHT 1"));

            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.SwornPact.Rank(PactConditionId.BitterDraughts), Is.EqualTo(1), "the pact is not remembered");
            page.OpenPact();
            yield return null;
            Assert.That(sheet.Rows.First(r => r.Id == PactConditionId.BitterDraughts).Minus.Locked, Is.False, "the sheet forgot the sworn rank");
            yield return new WaitForSecondsRealtime(1.4f);
            yield return UiHarness.Capture("pact-sheet");
            sheet.Close();
        }

        [UnityTest]
        public IEnumerator The_pact_lesson_shows_once_with_its_picture()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family =>
            {
                Veteran(family);
                foreach (var lesson in LessonCatalog.All.Where(l => l.Kind != LessonKind.Pact)) family.MarkLearned(lesson);
            });
            yield return Hall();
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            // Good to know: a tip in the Hall, tapped open here.
            LessonCard card = null;
            yield return UiHarness.ReadTip(LessonCatalog.For(PactLesson.Opened), x => card = x);
            Assert.That(card != null && card.Showing, Is.True, "the pact's opening is not explained");
            Assert.That(card.LastTitle, Is.EqualTo("The Pact of Damnation"));
            Assert.That(card.Visual, Is.Not.Null, "the pact's card has no picture");
            Assert.That(card.Visual.Kind, Is.EqualTo((int)PactVisual.Extra.Sigil));
            Assert.That(c.Progression.HasLearned(LessonCatalog.For(PactLesson.Opened)), Is.True);

            yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.3f);
            card.GetComponentsInChildren<Button>(true).First(b => b.name == "Tap").onClick.Invoke();
            float until = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < until && card.Showing) yield return null;
            int shown = card.Shown;
            c.Hall.Refresh();
            page.Refresh();
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.That(card.Shown, Is.EqualTo(shown), "the pact's lesson showed twice");
            Assert.That(card.Showing, Is.False);
        }

        [UnityTest]
        public IEnumerator An_autopilot_run_under_a_playtest_pact_shows_the_sigil_and_the_summary_lines()
        {
            GameBootstrap.PrepareFamily = family => family.TutorialDone = true;
            LaunchOptions.Override = LaunchOptions.Create("perfect", speed: 3f, seed: 5).WithPact(6);
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            while (GameDirector.Current == null) yield return null;
            var director = GameDirector.Current;
            var c = GameBootstrap.Current;
            director.Autopilot.Policy.TargetFloor = 1;
            Assert.That(c.Progression.PlaytestPact.Blight, Is.EqualTo(6));

            float until = Time.realtimeSinceStartup + 120f;
            bool sawBadge = false;
            while (Time.realtimeSinceStartup < until && director.LastSummary == null)
            {
                if (!sawBadge && director.ScreenName == "Playing" && c.Hud.BlightBadge.gameObject.activeInHierarchy)
                {
                    sawBadge = true;
                    Assert.That(c.Hud.BlightText, Is.EqualTo("6"));
                    c.Hud.TogglePactList();
                    Assert.That(c.Hud.PactListOpen, Is.True);
                    Assert.That(c.Hud.PactListText, Does.Contain("Gate's Toll"));
                    c.Hud.TogglePactList();
                    Assert.That(c.Hud.PactListOpen, Is.False);
                }

                yield return null;
            }

            Assert.That(sawBadge, Is.True, "no Blight sigil on the HUD");
            var summary = director.LastSummary;
            Assert.That(summary, Is.Not.Null, "the run did not end");
            Assert.That(summary.Blight, Is.EqualTo(6));
            Assert.That(director.LastReport.Pact.Blight, Is.EqualTo(6));
            until = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < until && !c.Summary.Visible) yield return null;
            Assert.That(c.Summary.Lines.Any(l => l.Contains("Sworn at Blight 6")), Is.True, string.Join(" | ", c.Summary.Lines));
            if (director.LastReport.GateToll > 0) Assert.That(c.Summary.Lines.Any(l => l.Contains("gate's toll")), Is.True);
            Assert.That(c.Progression.HasLearned(LessonCatalog.For(PactLesson.Blight)), Is.False, "the autopilot was taught");
        }

        /// <summary>Gabalio and the Hexmother felled, the Bone Colossus not yet: the pact is closed.</summary>
        private static void BeforeTheColossus(Progression family)
        {
            var past = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 6, GoldCarried = 300 };
            past.Stats.BossesDefeated.Add(BossId.Galio);
            past.Stats.BossesDefeated.Add(BossId.Hexmother);
            family.Record(past);
            family.OfferChildren(new SeededRandom(5));
            family.ChooseHeir(0);
            family.TutorialDone = true;
            foreach (var lesson in LessonCatalog.All.Where(l => l.Kind != LessonKind.Pact)) family.MarkLearned(lesson);
        }

        [UnityTest]
        public IEnumerator Before_the_third_boss_there_is_no_bar_no_lesson_and_the_codex_is_sealed()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(BeforeTheColossus);
            yield return UiHarness.Resolution(1080, 2337);
            yield return Hall();
            var c = UiHarness.Context;
            Assert.That(c.Progression.PactOpen, Is.False);
            var page = c.Hall.DescendPage;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(page.PactShown, Is.False, "the pact bar shows before the Bone Colossus falls");
            Assert.That(page.LessonCard == null || !page.LessonCard.Showing, Is.True, "a lesson showed with the pact closed");
            Assert.That(c.Progression.HasLearned(LessonCatalog.For(PactLesson.Opened)), Is.False);

            c.Hall.Select(HallTab.Codex);
            yield return null;
            var codex = c.Hall.CodexPage;
            var sigil = codex.Entries(CodexBook.PactPages).First(e => e.Key.StartsWith("pact:", System.StringComparison.Ordinal));
            Assert.That(sigil.Known, Is.False);
            Assert.That(sigil.Kicker, Is.EqualTo("BEAT THE BONE COLOSSUS TO OPEN"));
            foreach (var entry in codex.Entries(CodexBook.PactConditions)) Assert.That(entry.Known, Is.False, entry.Key + " is open with the pact closed");

            // The kill opens it for good, and the next Hall teaches it on the bar.
            var kill = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 9 };
            kill.Stats.BossesDefeated.Add(BossId.Colossus);
            Assert.That(c.Progression.Record(kill).PactOpened, Is.True);
            Assert.That(c.Progression.PactOpen, Is.True);
        }

        [UnityTest]
        public IEnumerator The_codex_lists_every_condition_sealed_until_unlocked()
        {
            yield return UiHarness.Load(Veteran);
            yield return Hall();
            var c = UiHarness.Context;
            c.Hall.Select(HallTab.Codex);
            yield return null;
            var codex = c.Hall.CodexPage;
            codex.SetOpen(CodexBook.PactPages, true);
            codex.SetOpen(CodexBook.PactConditions, true);
            float until = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < until && !codex.Settled) yield return null;
            codex.BuildAll();
            yield return null;
            int unlocked = PactCatalog.All.Count(p => c.Progression.IsPactUnlocked(p.Id));
            Assert.That(unlocked, Is.EqualTo(PactCatalog.UnlockedBy(BossId.Galio).Count()));
            // The sigil, the bounty and the trophy, plus one picture per unlocked condition.
            var pages = codex.Tiles(CodexBook.PactPages).Where(t => t.Entry.Key.StartsWith("pact:", System.StringComparison.Ordinal)).ToList();
            var conditions = codex.Tiles(CodexBook.PactConditions);
            int visuals = pages.Count(t => t.Demo is PactVisual) + conditions.Count(t => t.Demo is PactVisual);
            Assert.That(visuals, Is.EqualTo(3 + unlocked));
            Assert.That(conditions.Count, Is.EqualTo(PactCatalog.Count), "a condition is missing from the Codex");
            Assert.That(conditions.Count(t => t.Entry.Name == "Sealed condition"), Is.EqualTo(PactCatalog.Count - unlocked));
        }
    }
}
