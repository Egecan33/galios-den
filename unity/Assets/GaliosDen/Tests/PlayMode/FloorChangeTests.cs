using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// From one region to the next in the real scene: the first warden falls,
    /// the heir walks to the stairs through the place where the warden stood,
    /// and the next region is there when the black lifts.
    /// </summary>
    public sealed class FloorChangeTests
    {
        [TearDown]
        public void TearDown()
        {
            LaunchOptions.Override = null;
            GameBootstrap.PrepareFamily = null;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator A_fallen_warden_leaves_the_way_and_the_next_region_stands_when_the_black_lifts()
        {
            LaunchOptions.Override = LaunchOptions.Create("perfect", speed: 6f, seed: 71);
            GameBootstrap.PrepareFamily = family =>
            {
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
                family.TutorialDone = true;
            };
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            while (GameDirector.Current == null) yield return null;
            var director = GameDirector.Current;
            var c = GameBootstrap.Current;
            director.Autopilot.Policy.TargetFloor = 5;

            var problems = new HashSet<string>();
            bool gateAfterWarden = false, below = false;
            float until = Time.realtimeSinceStartup + 170f;
            float seenBelow = 0f;
            while (Time.realtimeSinceStartup < until && seenBelow < 1.5f)
            {
                yield return null;
                var run = director.Run;
                if (run == null) continue;
                Assert.That(run.Phase, Is.Not.EqualTo(RunPhase.Fallen), "the perfect player fell");
                if (run.Floor == 3 && director.ScreenName == "Gate")
                {
                    gateAfterWarden = true;
                    var warden = director.Presenter.Enemy;
                    if (warden != null && warden.Alive) problems.Add("the warden's body still stands at the gate, where the heir and the camera are");
                }

                if (run.Floor == 4 && !c.Fader.Dark)
                {
                    below = true;
                    seenBelow += Time.unscaledDeltaTime;
                    if (c.Dungeon.Transitioning) problems.Add("the old region fogs out after the black of the stairs has lifted");
                    if (c.Dungeon.Theme.Biome != BiomeCatalog.BiomeFor(4)) problems.Add($"floor 4 shows {c.Dungeon.Theme.Biome}");
                }
            }

            Assert.That(gateAfterWarden, Is.True, "the gate of floor 3 was not reached");
            Assert.That(below, Is.True, "floor 4 was not reached");
            Assert.That(problems, Is.Empty);
        }
    }
}
