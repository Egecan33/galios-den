using System.Collections;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The scenes as a row of pictures: two for each line (as it settles, and
    /// near its end), on a phone and on a wide window, in English and Turkish.
    /// Written to Gallery/scenes for a person to look through. Each picture is
    /// also held to the text rule: nothing cut, nothing too small.
    /// </summary>
    public sealed class SceneGallery
    {
        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            UiHarness.Teardown();
        }

        /// <summary>A family that lost <paramref name="fallen"/> heirs, then beat the First Keeper and the secret boss.</summary>
        internal static void Finished(Progression family, int fallen)
        {
            var random = new SeededRandom(23);
            for (int i = 0; i < fallen; i++)
            {
                family.Record(new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 3 + i % 9, GoldCarried = 200, KillerName = "The Hexmother" });
                Follow(family, random, i % 2);
            }

            BeatBoth(family, random);
            foreach (var scene in Scenes.All) family.MarkSeen(scene);
            family.CreditsSeen = true;
            family.TutorialDone = true;
        }

        /// <summary>The First Keeper, then the next heir and the secret boss, then the next one.</summary>
        internal static void BeatBoth(Progression family, IRandom random)
        {
            Beat(family, BossId.FirstKeeper, 15);
            Follow(family, random, 0);
            Beat(family, BossId.UltimateGalio, 18);
            Follow(family, random, 0);
        }

        private static void Follow(Progression family, IRandom random, int child)
        {
            if (!family.NeedsHeir) return;
            family.OfferChildren(random);
            family.ChooseHeir(child);
        }

        internal static RunSummary Beat(Progression family, BossId boss, int floor)
        {
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = floor, GoldCarried = 800 };
            report.Stats.BossesDefeated.Add(boss);
            return family.Record(report);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Every_line_has_its_picture(
            [Values] SceneId id,
            [Values("390x844-en", "1440x900-tr")] string look)
        {
            yield return Shoot(id, look, 9, false);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Still_pictures_with_reduced_motion([Values(SceneId.KeeperFalls, SceneId.UltimateFalls)] SceneId id)
        {
            yield return Shoot(id, "390x664-tr", 9, true);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator A_house_that_lost_sixty() => Shoot(SceneId.UltimateFalls, "1080x1920-en", 60, false, 4);

        private static IEnumerator Shoot(SceneId id, string look, int fallen, bool still, int fromLine = 0)
        {
            string lang = look.Substring(look.IndexOf('-') + 1);
            var size = look.Substring(0, look.IndexOf('-')).Split('x');
            int w = int.Parse(size[0]), h = int.Parse(size[1]);
            UiHarness.Language = lang;
            yield return UiHarness.Load(family =>
            {
                Finished(family, fallen);
                family.ReducedMotion = still;
            }, 21);
            // Twice the phone's CSS pixels, as its screen has.
            int scale = w < 600 ? 2 : 1;
            yield return UiHarness.Resolution(w * scale, h * scale);
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            var player = director.ScenePlayer;
            yield return UiHarness.Wait(1f);
            c.Hall.Show(UI.HallTab.Codex);
            yield return null;
            director.WatchAgain(id);
            Time.timeScale = 2f;
            player.SpeedUp = 2f;
            float until = Time.realtimeSinceStartup + 20f;
            while (!player.Playing && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(player.Playing, Is.True, "the scene did not start");
            for (int line = 0; line < player.Script.Lines.Count; line++)
            {
                until = Time.realtimeSinceStartup + 30f;
                while (player.Line < line && Time.realtimeSinceStartup < until) yield return null;
                Assert.That(player.Line, Is.EqualTo(line));
                if (line < fromLine)
                {
                    yield return UiHarness.Wait(0.3f);
                    player.Next();
                    continue;
                }

                string shot = $"scenes/{id}-{look}{(still ? "-still" : string.Empty)}{(fallen > 9 ? "-many" : string.Empty)}-{line}";
                foreach (var (share, mark) in new[] { (0.5f, "a"), (0.94f, "b") })
                {
                    if (still && mark == "a") continue;
                    while (player.Line == line && player.Clock < player.Seconds * share && Time.realtimeSinceStartup < until) yield return null;
                    player.SpeedUp = 0f;
                    Time.timeScale = 0f;
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Gallery", "scenes")));
                    yield return UiHarness.Capture(shot + mark);
                    // The rule counts pixels at 1080 wide: 26 on a phone is 9 CSS px; in a 1440x900 window 12 is 16 CSS px.
                    Assert.That(UiHarness.TextProblems(c.Scene.transform, w < h ? 26f : 12f), Is.Empty, shot);
                    Time.timeScale = 2f;
                    player.SpeedUp = 2f;
                }
            }

            until = Time.realtimeSinceStartup + 20f;
            while (director.ScreenName != "Hall" && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(director.ScreenName, Is.EqualTo("Hall"));
            yield return UiHarness.Wait(1f);
            yield return UiHarness.Capture($"scenes/{id}-{look}{(still ? "-still" : string.Empty)}{(fallen > 9 ? "-many" : string.Empty)}-after");
        }
    }
}
