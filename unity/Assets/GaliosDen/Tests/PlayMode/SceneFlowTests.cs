using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using GaliosDen.Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The scenes in the real game: which one plays and when, that it can be
    /// left at any moment without a trace, that a boss's scene plays where it
    /// fell and gives the run back, and that the key and the gold eyes stay.
    /// What is due and what is said is in <c>ScenesTests</c>.
    /// </summary>
    public sealed class SceneFlowTests
    {
        private const string Slot = "test-scenes";

        [SetUp]
        public void SetUp() => new SaveService(Slot).EraseAll();

        [TearDown]
        public void TearDown()
        {
            new SaveService(Slot).EraseAll();
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static ScenePlayer Player => GameDirector.Current.ScenePlayer;

        /// <summary>Loads the game and waits until it shows the Hall or a scene.</summary>
        private static IEnumerator Boot(LaunchOptions options, System.Action<Progression> prepare = null)
        {
            LaunchOptions.Override = options;
            GameBootstrap.PrepareFamily = family =>
            {
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
                prepare?.Invoke(family);
            };
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            yield return Until(() => GameDirector.Current != null && (GameDirector.Current.ScreenName == "Hall" || GameDirector.Current.ScreenName == "Scene"), 60f);
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
        }

        private static LaunchOptions Fresh(string pilot = null, bool naming = true, bool scenes = true) =>
            LaunchOptions.Create(pilot, speed: 1f, seed: 7, fresh: true, nameHouse: naming, scenes: scenes);

        private static LaunchOptions Saved() => LaunchOptions.Create(null, speed: 1f, seed: 7, fresh: false, nameHouse: true, saveSlot: Slot, scenes: true);

        // ---------- The opening ----------

        [UnityTest, Timeout(300000)]
        public IEnumerator A_new_family_meets_the_opening_and_then_the_naming_sheet_over_the_same_picture()
        {
            yield return Boot(Fresh());
            var c = UiHarness.Context;
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Scene"), "a new save did not open with its scene");
            Assert.That(Player.Id, Is.EqualTo(SceneId.Opening));
            Assert.That(c.HouseName.Open, Is.False, "the sheet waits for the scene");
            Assert.That(c.Progression.HasSeen(SceneId.Opening), Is.True, "seen from its first frame");
            Player.SpeedUp = 6f;
            float blackest = 0f;
            bool last = false;
            float until = Time.realtimeSinceStartup + 60f;
            while (GameDirector.Current.ScreenName == "Scene" && Time.realtimeSinceStartup < until)
            {
                if (Player.Shot == SceneShot.Title && Player.Line > 0) last = true;
                if (last) blackest = Mathf.Max(blackest, c.Scene.Veil);
                yield return null;
            }

            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));
            Assert.That(Player.HandedOver, Is.True);
            Assert.That(blackest, Is.LessThan(0.05f), "there is no black between the title and the sheet");
            Assert.That(c.HouseName.Open, Is.True, "the scene hands over to the naming sheet");
            Assert.That(c.HouseName.Founding, Is.True);
            AssertTheHallIsWhole("after the opening");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Nobody_else_meets_the_opening(
            [Values("autopilot", "no naming", "scenes off", "an old save", "seen")] string who)
        {
            var options = who == "autopilot" ? Fresh("perfect") : who == "no naming" ? Fresh(naming: false) : who == "scenes off" ? Fresh(scenes: false) : Fresh();
            yield return Boot(options, family =>
            {
                if (who == "an old save") UiHarness.SeedHistory(family, 2, false);
                if (who == "seen") family.MarkSeen(SceneId.Opening);
            });
            float until = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < until)
            {
                Assert.That(Player.Playing, Is.False, who);
                Assert.That(GameDirector.Current.ScreenName, Is.Not.EqualTo("Scene"), who);
                yield return null;
            }

            if (who == "scenes off" || who == "seen") Assert.That(UiHarness.Context.HouseName.Open, Is.True, "the sheet comes without it");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator The_developer_house_never_meets_a_scene_by_itself()
        {
            yield return Boot(LaunchOptions.From(WebBridge.ParseQuery("dev=1&fresh&seed=5")));
            float until = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < until)
            {
                Assert.That(Player.Playing, Is.False);
                yield return null;
            }
        }

        // ---------- Leaving ----------

        private static void AssertTheHallIsWhole(string when)
        {
            var c = UiHarness.Context;
            var hall = c.Dungeon.Hall;
            Assert.That(Player.Playing, Is.False, when);
            Assert.That(Player.Saying, Is.Null, when);
            Assert.That(c.Scene.Open, Is.False, when + ": the bars are still there");
            Assert.That(GameObject.Find("SceneSet"), Is.Null, when + ": the scene left its set behind");
            Assert.That(hall.Night, Is.EqualTo(0f), when + ": it is still night");
            foreach (HallLight light in System.Enum.GetValues(typeof(HallLight)))
                Assert.That(hall.Lights.Level(light), Is.EqualTo(1f).Within(0.001f), when + ": " + light + " is not lit");
            Assert.That(hall.Key != null, Is.EqualTo(c.Progression.HoldsTheKey), when + ": the key");
            Assert.That(c.Hero.Mover.gameObject.activeInHierarchy, Is.True, when + ": the heir is gone");
            var rig = c.Hero.Rig;
            Assert.That(rig.eyelids, Is.EqualTo(0f), when + ": the heir's eyes are still lowered");
            Assert.That(rig.actions is HeirActing, Is.False, when + ": the heir is still acting");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Leaving_at_any_moment_leaves_the_Hall_whole([Values] SceneId id)
        {
            yield return UiHarness.Load(family => SceneGallery.Finished(family, 3), 21);
            yield return Until(() => GameDirector.Current != null && GameDirector.Current.ScreenName == "Hall", 60f);
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            c.Hall.Show(HallTab.Codex);
            yield return UiHarness.Wait(0.3f);
            float far = c.Camera.Camera.farClipPlane;
            var place = c.Dungeon.Theme.Biome;
            int floor = c.Dungeon.Theme.Floor;
            int lines = Scenes.Build(c.Progression, id).Lines.Count;
            float soft = 0f, softest = 0f;
            Player.Focused += (_, __, amount, ___) => softest = Mathf.Max(softest, soft = amount);
            // On the very first frame, then early and late in every line.
            for (int moment = 0; moment < lines * 2; moment++)
            {
                int line = moment / 2;
                float share = moment == 0 ? 0f : moment % 2 == 0 ? 0.1f : 0.7f;
                string when = $"{id}, line {line} at {share:0.0}";
                Assert.That(director.ScreenName, Is.EqualTo("Hall"), when);
                Player.SpeedUp = 1f;
                director.WatchAgain(id);
                yield return Until(() => Player.Playing, 10f);
                Assert.That(Player.Playing, Is.True, when + ": did not start");
                Player.SpeedUp = 8f;
                float until = Time.realtimeSinceStartup + 20f;
                while (Player.Playing && Player.Line < line && Time.realtimeSinceStartup < until)
                {
                    Player.Next();
                    yield return null;
                }

                while (Player.Playing && Player.Line == line && Player.Clock < Player.Seconds * share && Time.realtimeSinceStartup < until) yield return null;
                Player.Leave();
                yield return Until(() => director.ScreenName == "Hall", 10f);
                Assert.That(director.ScreenName, Is.EqualTo("Hall"), when + ": stuck");
                // What was destroyed is gone at the end of the frame.
                yield return null;
                AssertTheHallIsWhole(when);
                Assert.That(soft, Is.EqualTo(0f), when + ": the picture is still held out of focus");
                Assert.That(c.Camera.Camera.farClipPlane, Is.EqualTo(far), when);
                Assert.That(c.Dungeon.Theme.Biome, Is.EqualTo(place), when + ": the corridor kept the scene's walls");
                Assert.That(c.Dungeon.Theme.Floor, Is.EqualTo(floor), when);
                Assert.That(c.Hall.Tab, Is.EqualTo(HallTab.Codex), when);
                c.Hall.CodexPage.CloseSheet();
                yield return UiHarness.Wait(0.5f);
            }

            if (id != SceneId.Opening) Assert.That(softest, Is.GreaterThan(0.5f), "no close-up asks for the eye");
        }

        // ---------- Where the boss fell ----------

        [UnityTest, Timeout(900000)]
        public IEnumerator The_first_fall_of_a_boss_is_heard_out_on_the_spot_and_the_run_goes_on()
        {
            // The autopilot plays down to the boss of the third floor; at the last blow a person takes the seat.
            yield return Boot(LaunchOptions.From(WebBridge.ParseQuery("fresh&naming=0&autopilot=perfect&speed=4&seed=5")));
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var pilot = director.Autopilot;
            Assert.That(pilot, Is.Not.Null);
            Run watched = null;
            bool fell = false;
            float until = Time.realtimeSinceStartup + 700f;
            while (!fell && Time.realtimeSinceStartup < until)
            {
                var run = director.CurrentRun;
                if (run != null && run != watched)
                {
                    watched = run;
                    run.SpoilsTaken += _ =>
                    {
                        fell = true;
                        director.Autopilot = null;
                    };
                }

                Assert.That(Player.Playing, Is.False, "the autopilot never sees a scene");
                yield return null;
            }

            Assert.That(fell, Is.True, "no boss fell");
            var boss = watched.Stats.BossesDefeated.Last();
            int gold = watched.Gold, floor = watched.Floor;
            Time.timeScale = 1f;
            yield return Until(() => Player.Playing, 30f);
            Assert.That(Player.Playing, Is.True, boss + " fell and nobody listened");
            Assert.That(Player.InRun, Is.True);
            Assert.That(Scenes.BossOf(Player.Id), Is.EqualTo(boss));
            Assert.That(c.Progression.HasSeen(Player.Id), Is.True);
            Vector3 stood = c.Hero.Mover.position;
            yield return Until(() => Player.Line >= 0, 10f);
            Assert.That(c.Hud.gameObject.activeSelf, Is.False, "the fight's bars are over the picture");
            Player.SpeedUp = 4f;
            yield return Until(() => !Player.Playing, 60f);
            Assert.That(Player.Playing, Is.False, "the scene did not end");
            yield return null;
            Assert.That(director.ScreenName, Is.EqualTo("Playing"));
            Assert.That(director.CurrentRun, Is.SameAs(watched), "it is another run");
            Assert.That(watched.Floor, Is.EqualTo(floor));
            Assert.That(watched.Gold, Is.EqualTo(gold), "a scene pays nothing");
            Assert.That(c.Hud.gameObject.activeSelf, Is.True, "the bars did not come back");
            Assert.That(c.Hero.Mover.position.z, Is.EqualTo(stood.z).Within(0.05f), "the heir stands somewhere else");
            Assert.That(c.Scene.Open, Is.False);
            Assert.That(GameObject.Find("SceneSet"), Is.Null);
            Assert.That(c.Hero.Rig.actions is HeirActing, Is.False);

            // And the run is not stuck: the autopilot takes it from here to the next floor.
            director.Autopilot = pilot;
            Time.timeScale = 4f;
            yield return Until(() => director.CurrentRun == null || director.CurrentRun.Floor > floor || director.ScreenName != "Playing", 120f);
            Assert.That(director.CurrentRun == null || director.CurrentRun.Floor > floor || director.ScreenName != "Playing", Is.True, "the run stands still after the scene");
        }

        // ---------- Voices ----------

        [UnityTest, Timeout(300000)]
        public IEnumerator A_line_waits_for_a_longer_recording_and_is_silent_without_one()
        {
            yield return UiHarness.Load(family => SceneGallery.Finished(family, 1), 21);
            yield return Until(() => GameDirector.Current != null && GameDirector.Current.ScreenName == "Hall", 60f);
            UiHarness.Context.Hall.Show(HallTab.Codex);
            yield return UiHarness.Wait(0.3f);
            var script = Scenes.Build(UiHarness.Context.Progression, SceneId.HexmotherFalls);
            int first = Enumerable.Range(0, script.Lines.Count).First(i => script.Lines[i].Voiced);
            string id = script.Lines[first].Id;
            var clip = AudioClip.Create("voice", 22050 * 14, 1, 22050, false);
            var asked = new List<string>();
            Player.Voices = line =>
            {
                asked.Add(line);
                return line == id ? clip : null;
            };
            GameDirector.Current.WatchAgain(SceneId.HexmotherFalls);
            yield return Until(() => Player.Playing && Player.Line >= first, 30f);
            Assert.That(Player.Seconds, Is.GreaterThan(14f), "the scene does not wait for the voice");
            yield return Until(() => Player.Saying != null, 6f);
            Assert.That(Player.Saying, Is.SameAs(clip));
            yield return UiHarness.Wait(0.3f);
            Player.Next();
            yield return null;
            yield return null;
            Assert.That(Player.Saying, Is.Null, "a tap cuts the voice with its line");
            Assert.That(Player.Seconds, Is.LessThan(14f));
            Assert.That(asked, Does.Contain(id));
            Player.Leave();
            yield return Until(() => !Player.Playing, 10f);
            Object.Destroy(clip);
        }

        // ---------- The lasting mark ----------

        private static Color Eyes => UiHarness.Context.Dungeon.Hall.Lights.Tint(HallLight.Eyes);

        [UnityTest, Timeout(300000)]
        public IEnumerator The_key_and_the_gold_eyes_stay_over_a_restart_and_go_with_a_reset()
        {
            yield return Boot(Saved(), family =>
            {
                UiHarness.SeedHistory(family, 2, false);
                family.RenameHouse("Hartwell");
            });
            yield return Until(() => GameDirector.Current.ScreenName == "Hall", 20f);
            var hall = UiHarness.Context.Dungeon.Hall;
            Assert.That(hall.Key, Is.Null, "nobody holds the key yet");
            Assert.That(Eyes, Is.Not.EqualTo(HallView.GoldEyes));

            // He falls. The game is closed on the summary, before the Hall.
            var family0 = UiHarness.Context.Progression;
            SceneGallery.BeatBoth(family0, new SeededRandom(23));
            foreach (var scene in Scenes.All) family0.MarkSeen(scene);
            family0.CreditsSeen = true;
            GameDirector.Current.FlushSaves();

            yield return Boot(Saved());
            yield return Until(() => GameDirector.Current.ScreenName == "Hall", 20f);
            hall = UiHarness.Context.Dungeon.Hall;
            Assert.That(UiHarness.Context.Progression.HoldsTheKey, Is.True);
            Assert.That(hall.Key, Is.Not.Null, "the key does not hang by the gate");
            Assert.That(Eyes, Is.EqualTo(HallView.GoldEyes));

            // Reset all progress takes it back.
            var c = UiHarness.Context;
            c.Settings.Show(true, false);
            yield return null;
            c.Settings.AskResetProgress();
            var reset = c.Settings.ResetAll;
            reset.ResetButton.Press();
            reset.ResetButton.Press();
            reset.Seal.GetComponentInChildren<ResetProgressSheet.HoldSensor>().Press();
            yield return Until(() => !UiHarness.Context.Progression.HoldsTheKey, ResetProgressSheet.HoldSeconds + 5f);
            Assert.That(UiHarness.Context.Progression.HoldsTheKey, Is.False);
            yield return Until(() => UiHarness.Context.Dungeon.Hall.Key == null, 5f);
            Assert.That(UiHarness.Context.Dungeon.Hall.Key, Is.Null, "the key still hangs there");
            Assert.That(Eyes, Is.Not.EqualTo(HallView.GoldEyes), "the eyes are still gold");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator An_old_save_that_beat_him_has_the_mark_at_once_and_no_scene_comes_uninvited()
        {
            yield return Boot(Fresh(), family =>
            {
                UiHarness.SeedHistory(family, 2, false);
                SceneGallery.BeatBoth(family, new SeededRandom(23));
                family.CreditsSeen = true;
                // As a save from before the scenes is read: what happened then is not owed now.
                foreach (var scene in Scenes.All) family.MarkSeen(scene);
            });
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));
            Assert.That(UiHarness.Context.Dungeon.Hall.Key, Is.Not.Null);
            Assert.That(Eyes, Is.EqualTo(HallView.GoldEyes));
            GameDirector.Current.WatchAgain(SceneId.UltimateFalls);
            yield return Until(() => Player.Playing, 10f);
            Assert.That(Player.Playing, Is.True, "the scene can be watched");
            Player.Leave();
            yield return Until(() => GameDirector.Current.ScreenName == "Hall", 10f);
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));
        }
    }
}
