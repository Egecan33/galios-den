using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;
using GaliosDen.Game.Audio;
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
    /// The story in the runs, as it is seen and heard (unity/DESIGN.md,
    /// "Wardens talk" and "The ledger"): the speech plate and its clock, the
    /// voice behind a line, the page found on the stairs and its shelf.
    /// </summary>
    public sealed class SagaTests
    {
        private sealed class MemoryStore : ISaveStore
        {
            private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();
            public string Read(string key) => _texts.TryGetValue(key, out var text) ? text : string.Empty;
            public void Write(string key, string text) => _texts[key] = text;
            public void Delete(string key) => _texts.Remove(key);
        }

        [SetUp]
        public void SetUp() => SaveService.StoreOverride = new MemoryStore();

        [TearDown]
        public void TearDown()
        {
            VoiceBank.Source = null;
            SaveService.StoreOverride = null;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static GameDirector Director => GameDirector.Current;

        private static SpeechPlate Plate => UiHarness.Context.Speech;

        /// <summary>A boss of the table, ready to walk in.</summary>
        internal static Encounter BossEncounter(BossId boss, int floor)
        {
            var encounter = new Encounter(floor, 5, 5, Boss.Create(EnemyCatalog.BossDefinition(boss).Kind, floor, 0, 0), 5);
            encounter.UseBossMoves(boss, floor, 1, false);
            return encounter;
        }

        internal static void Meet(Encounter encounter) => GearDenTests.Raise(Director.Run, nameof(Run.EncounterStarted), encounter);

        /// <summary>Calls what the presenter does at a moment the test cannot fight its way to.</summary>
        internal static void Play(string moment, params object[] arguments)
        {
            var method = typeof(CombatPresenter).GetMethod(moment, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "the presenter has no " + moment);
            method.Invoke(Director.Presenter, arguments);
        }

        [UnityTest]
        public IEnumerator A_warden_speaks_low_on_the_plate_and_a_tap_moves_on()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            Meet(BossEncounter(BossId.Galio, 3));
            var speech = Director.Presenter.Speech;
            Assert.That(speech.LastId, Does.StartWith("galio.meet."));
            Assert.That(Director.Presenter.LastQuote, Is.Not.Null.And.Not.Empty);
            Assert.That(Director.Presenter.Holding, Is.True);

            yield return GearDenTests.Until(() => Plate.Showing, 2f);
            Assert.That(Plate.Showing, Is.True, "the line never came");
            Assert.That(Plate.Speaker, Is.EqualTo(BossCatalog.Get(BossId.Galio).Name));
            Assert.That(Plate.Line, Is.EqualTo(Director.Presenter.LastQuote));

            // It stands over the buttons and under the enemy, inside the screen, and takes no tap away.
            var root = (RectTransform)Plate.transform;
            var plate = UiHarness.LocalRect(root, Plate.Plate);
            Assert.That(plate.xMin, Is.GreaterThanOrEqualTo(root.rect.xMin));
            Assert.That(plate.xMax, Is.LessThanOrEqualTo(root.rect.xMax));
            Assert.That(plate.yMax, Is.LessThan(root.rect.yMin + root.rect.height * 0.46f), "the plate climbs over the enemy");
            Assert.That(Plate.GetComponent<UnityEngine.UI.GraphicRaycaster>(), Is.Null, "the plate would swallow a tap");
            Assert.That(UiHarness.TextProblems(root), Is.Empty);

            speech.MoveOn();
            Assert.That(speech.Waits, Is.False, "the fight still waits after the tap");
            yield return UiHarness.Wait(0.3f);
            Assert.That(Plate.Busy, Is.False, "the tap did not send the line away");
        }

        [UnityTest]
        public IEnumerator An_ordinary_enemy_keeps_its_floating_line()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            Assert.That(Director.Presenter.LastQuote, Is.EqualTo(Director.Presenter.Enemy.Enemy.Traits.Quote));
            Assert.That(Plate.Count, Is.EqualTo(0), "an ordinary enemy spoke on the plate");
        }

        [UnityTest]
        public IEnumerator The_plate_stands_still_while_the_game_does()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            Meet(BossEncounter(BossId.Hexmother, 6));
            yield return GearDenTests.Until(() => Plate.Showing, 2f);
            Assert.That(Plate.Showing, Is.True);
            var time = UiHarness.Context.Time;
            time.Paused = true;
            yield return UiHarness.Wait(6f);
            Assert.That(Plate.Showing, Is.True, "the line ran out behind the pause");
            time.Paused = false;
            yield return UiHarness.Wait(6f);
            Assert.That(Plate.Busy, Is.False, "the line never left");
        }

        [UnityTest]
        public IEnumerator Reduced_motion_shows_the_whole_line_at_once()
        {
            yield return GearDenTests.Descend(family =>
            {
                family.TutorialDone = true;
                family.ReducedMotion = true;
            });
            Meet(BossEncounter(BossId.Colossus, 9));
            yield return GearDenTests.Until(() => Plate.Showing, 2f);
            yield return null;
            Assert.That(Plate.LineLabel.maxVisibleCharacters, Is.GreaterThanOrEqualTo(Plate.LineLabel.textInfo.characterCount));
            Assert.That(Plate.Plate.localScale, Is.EqualTo(Vector3.one));
        }

        [UnityTest]
        public IEnumerator A_recorded_line_is_heard_once_and_a_missing_one_is_silent()
        {
            var asked = new List<string>();
            var clip = AudioClip.Create("line", 44100, 1, 22050, false);
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            var c = UiHarness.Context;

            VoiceBank.Source = key =>
            {
                asked.Add(key);
                return null;
            };
            Meet(BossEncounter(BossId.ShadeKnight, 12));
            yield return GearDenTests.Until(() => Plate.Showing, 2f);
            Assert.That(asked, Is.EqualTo(new[] { "en/" + Director.Presenter.Speech.LastId }));
            Assert.That(c.Sound.Speaking, Is.False, "a missing recording is silent");

            VoiceBank.Source = _ => clip;
            Meet(BossEncounter(BossId.FirstKeeper, 15));
            yield return GearDenTests.Until(() => Plate.Showing, 2f);
            Assert.That(c.Sound.Speaking, Is.True, "the recording did not play");
            Director.Presenter.Speech.MoveOn();
            Assert.That(c.Sound.Speaking, Is.False, "the tap left the voice talking");
            UnityEngine.Object.Destroy(clip);
        }

        [UnityTest]
        public IEnumerator A_scene_at_the_fall_has_the_last_word()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            var speech = Director.Presenter.Speech;
            var encounter = BossEncounter(BossId.Galio, 3);
            Meet(encounter);
            speech.Clear();
            speech.SceneHasTheWord = boss => boss == BossId.Galio;
            int before = UiHarness.Context.Progression.Story.Spoken;
            speech.Beaten(Director.Run, UiHarness.Context.Progression.Bloodline.Current, encounter, Director.Presenter.Enemy);
            Assert.That(Plate.Busy, Is.False, "the warden talks into its own scene");
            Assert.That(UiHarness.Context.Progression.Story.Spoken, Is.EqualTo(before));
            speech.SceneHasTheWord = null;
            speech.Beaten(Director.Run, UiHarness.Context.Progression.Bloodline.Current, encounter, Director.Presenter.Enemy);
            Assert.That(Plate.Busy, Is.True);
            Assert.That(speech.LastId, Does.StartWith("galio.defeat."));
        }

        /// <summary>Every line of every speaker, in the language it is read in, with a long name in it: two rows at most, and never small.</summary>
        [UnityTest]
        public IEnumerator Every_line_fits_the_plate([Values("en", "tr", "de", "es")] string language)
        {
            UiHarness.Language = language;
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(780, 1688);
            var facts = new StoryFacts { KinName = "Bartholomew", HeirName = "Bartholomew", HouseName = "Karahisarli", YearsSince = 120 };
            var problems = new List<string>();
            foreach (var line in WardenLines.All)
            {
                string words = line.Words(facts);
                Plate.Say("Gatekeeper Gabalio", words, Color.white, 0f, 60f);
                yield return null;
                Plate.LineLabel.ForceMeshUpdate();
                int rows = Plate.LineLabel.textInfo.lineCount;
                if (rows > 2 || Plate.LineLabel.fontSize < 42f || Plate.Plate.rect.height > 230f)
                    problems.Add($"{line.Id}: {rows} rows at {Plate.LineLabel.fontSize:0}, plate {Plate.Plate.rect.height:0} high");
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        /// <summary>The summary's rows are one line high when the screen is short: the family's line has to fit one, whoever it is about.</summary>
        [UnityTest]
        public IEnumerator The_familys_line_fits_a_row_of_the_summary([Values("en", "tr", "de", "es")] string language)
        {
            UiHarness.Language = language;
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(780, 1328);
            var ui = UiHarness.Context.Ui;
            var label = ui.Type.Text(ui.Overlay, "Probe", "x", TextStyle.Body, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(852f, 60f));
            label.fontSize = UiSpace.MinText;
            var problems = new List<string>();
            // The two longest names this language's houses give.
            var longest = Names.For(language).Given.OrderByDescending(n => n.Length).ToList();
            var names = (longest[0], longest[1]);
            var lines = new List<string>
            {
                Loc.Format("{kin} stopped at the same door", ("kin", names.Item1)),
                Loc.Format("{floors} floors deeper than {kin} got", ("floors", 14), ("kin", names.Item1)),
                Loc.Format("One floor deeper than {kin} got", ("kin", names.Item1)),
                Loc.Format("{kin} fell on this floor too", ("kin", names.Item1)),
            };
            foreach (var boss in BossCatalog.All)
                lines.Add(Loc.Format("{kin} never got past {boss}. {heir} did.", ("kin", names.Item1), ("boss", Prose.MidSentence(boss.Name)), ("heir", names.Item2)));
            foreach (string line in lines)
            {
                float width = TextPipe.Preferred(label, line, 4000f, 60f).x;
                if (width > 852f) problems.Add($"{width:0} wide: {Loc.T(line)}");
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        // ---------- The time a line takes ----------

        /// <summary>
        /// Boss Rush by hand (nobody taps): the first challenge of the first
        /// boss comes at most 1.2 seconds later than it does under the
        /// autopilot, which waits for no line, and the plate is gone by then.
        /// </summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator A_line_is_gone_before_the_first_challenge_and_adds_little()
        {
            float quick = 0f, slow = 0f;
            yield return FirstChallenge("dev=1&fresh&naming=0&autopilot=perfect&mode=BossRush&speed=1&seed=5", false, s => quick = s);
            yield return FirstChallenge("dev=1&fresh&naming=0&speed=1&seed=5", true, s => slow = s);
            Debug.Log($"SAGA first challenge: autopilot {quick:0.00} s, by hand {slow:0.00} s");
            Assert.That(quick, Is.GreaterThan(0.5f));
            Assert.That(slow - quick, Is.LessThanOrEqualTo(WardenSpeech.MostWait + 0.2f), "the line holds the fight up");
        }

        private static IEnumerator FirstChallenge(string query, bool byHand, Action<float> seconds)
        {
            SaveService.StoreOverride = new MemoryStore();
            LaunchOptions.Override = LaunchOptions.From(WebBridge.ParseQuery(query));
            GameBootstrap.PrepareFamily = family =>
            {
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
            };
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            float until = Time.realtimeSinceStartup + 120f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || UiHarness.Context == null)) yield return null;
            yield return UiHarness.Wait(1f);
            if (byHand)
            {
                UiHarness.Context.Hall.DescendPage.Choose(GameModeId.BossRush);
                UiHarness.Context.Hall.PressDescend();
            }

            while (Time.realtimeSinceStartup < until && (Director.Presenter.Enemy == null || !Director.Presenter.Enemy.Enemy.IsBoss)) yield return null;
            Assert.That(Director.Presenter.Enemy, Is.Not.Null, "no boss walked in");
            float met = Time.realtimeSinceStartup;
            bool spoke = false;
            while (Time.realtimeSinceStartup < until && !Director.Challenges.IsPlaying)
            {
                spoke |= Plate.Showing;
                yield return null;
            }

            seconds(Time.realtimeSinceStartup - met);
            Assert.That(spoke, Is.True, "the warden said nothing");
            Assert.That(Plate.Showing, Is.False, "the plate is still up when the challenge begins");
        }

        // ---------- The ledger ----------

        [UnityTest]
        public IEnumerator The_page_on_the_stairs_is_read_from_the_summary_and_kept_in_the_Codex()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            var c = UiHarness.Context;
            var family = c.Progression;
            var heir = family.Bloodline.Current;
            var summary = family.Record(new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 3, GoldCarried = 40, KillerName = "a Bone Archer" });
            Assert.That(summary.Page, Is.SameAs(LedgerPages.Find(1)), "the first descent turns up the first page");
            c.Hall.Hide();
            c.Summary.Show(new RunEnd { Escaped = false, Floor = 3, Killer = "a Bone Archer" }, summary, heir);
            yield return UiHarness.Wait(2.5f);
            Assert.That(c.Summary.PageRow, Is.Not.Null, "the summary hides the page");
            string key = summary.Page.Key;
            Assert.That(family.Codex.HasRead(key), Is.False);

            c.Summary.PageRow.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
            yield return UiHarness.Wait(0.5f);
            var sheet = c.Summary.PageSheet;
            Assert.That(sheet.Open, Is.True);
            Assert.That(sheet.Page, Is.SameAs(summary.Page));
            Assert.That(family.Codex.HasRead(key), Is.True, "a page read here is not new in the Codex");
            Assert.That(UiHarness.TextProblems(sheet.transform), Is.Empty);
            var words = UiHarness.LocalRect(sheet.Paper.Rect, sheet.Paper.Words.rectTransform);
            Assert.That(sheet.Paper.Rect.rect.Contains(words.min) && sheet.Paper.Rect.rect.Contains(words.max), Is.True, "the words run off the paper");
            sheet.Close();
            yield return UiHarness.Wait(0.3f);
            Assert.That(sheet.Open, Is.False);
            Assert.That(c.Summary.Visible, Is.True, "putting the page down closed the summary");
        }

        [UnityTest]
        public IEnumerator The_shelf_shows_every_gap()
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                UiHarness.SeedHistory(family, 6, false);
            });
            yield return UiHarness.Resolution(1080, 1920);
            var c = UiHarness.Context;
            var family = c.Progression;
            c.Hall.Select(HallTab.Codex);
            yield return UiHarness.Wait(0.4f);
            var page = c.Hall.CodexPage;
            var entries = page.Entries(CodexLedgerShelf.Id);
            Assert.That(entries.Count, Is.EqualTo(LedgerPages.Count));
            Assert.That(entries.Count(e => e.Known), Is.EqualTo(family.Story.Pages.Count).And.GreaterThan(0));
            var gap = entries.First(e => !e.Known);
            Assert.That(gap.Name, Does.StartWith("Page "));
            Assert.That(gap.Facts.Count, Is.EqualTo(1));
            Assert.That(gap.Facts[0].Sealed, Is.True, "a gap has to say when its page turns up");
            Assert.That(entries.Select(e => e.Picture.Signature).Distinct().Count(), Is.EqualTo(LedgerPages.Count));

            var found = entries.First(e => e.Known);
            Assert.That(page.OpenEntry(found.Key), Is.True);
            yield return UiHarness.Wait(0.5f);
            Assert.That(page.Sheet.Entry, Is.SameAs(found));
            Assert.That(page.Sheet.Paper, Is.Not.Null, "the page itself is held up");
            Assert.That(page.Sheet.Paper.Title.text, Is.EqualTo(LedgerPages.WithKey(found.Key).Title));
            Assert.That(UiHarness.TextProblems(page.Sheet.Panel), Is.Empty);

            Assert.That(page.OpenEntry(gap.Key), Is.True);
            yield return UiHarness.Wait(0.4f);
            Assert.That(page.Sheet.Paper.Words.text, Is.EqualTo(LedgerPages.WithKey(gap.Key).Hint));
            Assert.That(UiHarness.TextProblems(page.Sheet.Panel), Is.Empty);

            // Another shelf's page gets its picture and its text back.
            Assert.That(page.OpenEntry(page.Entries("creatures").First().Key), Is.True);
            Assert.That(page.Sheet.Paper, Is.Null);
            Assert.That(page.Sheet.Title.gameObject.activeInHierarchy && page.Sheet.Body.gameObject.activeInHierarchy, Is.True);
        }
    }
}
