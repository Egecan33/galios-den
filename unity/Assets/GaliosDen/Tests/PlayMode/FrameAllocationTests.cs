using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Memory made in every frame is collected in one long frame later, and in
    /// a fight that frame is a missed parry. While a fight just runs, no script
    /// may make any. When one does, the failure names the scripts that stop
    /// it when they are switched off.
    /// </summary>
    public sealed class FrameAllocationTests
    {
        private const int Frames = 120;

        /// <summary>Pieces of memory an ordinary fight frame may ask for beyond what an empty scene does under this editor.</summary>
        private const int Allowed = 4;

        private int _rate = -1;
        private int _sync;

        [TearDown]
        public void TearDown()
        {
            GameBootstrap.PrepareFamily = null;
            UiHarness.Teardown();
            Time.timeScale = 1f;
            Application.targetFrameRate = _rate;
            QualitySettings.vSyncCount = _sync;
        }

        [UnityTest]
        public IEnumerator A_fight_that_just_runs_makes_no_garbage()
        {
            // The editor and the test runner make some of their own: count it where nothing of the game is there.
            _rate = Application.targetFrameRate;
            _sync = QualitySettings.vSyncCount;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            SceneManager.SetActiveScene(SceneManager.CreateScene("Nothing"));
            for (int i = 0; i < 30; i++) yield return null;
            var empty = new List<int>(Frames);
            yield return Measure(empty, Frames);
            int idle = Middle(empty);

            GameBootstrap.PrepareFamily = family =>
            {
                family.TutorialDone = true;
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
            };
            LaunchOptions.Override = LaunchOptions.Create("perfect", speed: 1f, seed: 3);
            yield return SceneManager.LoadSceneAsync("Main");
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.Run == null || GameDirector.Current.Run.Phase != RunPhase.Fighting)) yield return null;
            var director = GameDirector.Current;
            Assert.That(director != null && director.Run != null && director.Run.Phase == RunPhase.Fighting, Is.True, "no fight began");
            director.Autopilot = null;

            // While the game waits for its next sixtieth of a second the editor goes round about 150 times,
            // and each round makes the same few pieces as in the empty scene. Without the wait a frame is one round.
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            for (int i = 0; i < 60; i++) yield return null;

            var frames = new List<int>(Frames);
            yield return Measure(frames, Frames);
            int fight = Middle(frames);
            frames.Sort();
            string counts = $"an empty scene {idle}, a fight: least {frames[0]}, middle {fight}, 90 percent {frames[Frames * 9 / 10]}, most {frames[Frames - 1]}";
            Debug.Log("[FrameAllocation] pieces of memory a frame: " + counts);
            if (fight - idle <= Allowed) yield break;

            var makers = new StringBuilder();
            yield return Blame(fight, makers);
            Assert.Fail($"an ordinary fight frame asks for memory: {counts}. Switched off one by one: {makers}");
        }

        private static int Middle(List<int> values)
        {
            var sorted = new List<int>(values);
            sorted.Sort();
            return sorted[sorted.Count / 2];
        }

        /// <summary>Allocations of the main thread, frame by frame.</summary>
        private static IEnumerator Measure(List<int> into, int frames)
        {
            var recorder = Recorder.Get("GC.Alloc");
            Assert.That(recorder.isValid, Is.True, "this player cannot count memory");
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            yield return null;
            for (int i = 0; i < frames; i++)
            {
                yield return null;
                into.Add(recorder.sampleBlockCount);
            }

            recorder.enabled = false;
        }

        /// <summary>Switches the scripts off one kind at a time, then the canvases and the cameras, and notes the kinds without which a frame asks for less.</summary>
        private static IEnumerator Blame(int fight, StringBuilder makers)
        {
            var kinds = Object.FindObjectsByType<Behaviour>(FindObjectsSortMode.None)
                .Where(b => b.isActiveAndEnabled && (b is Canvas || b is Camera || b is AudioSource || b.GetType().Assembly == typeof(GameDirector).Assembly))
                .GroupBy(b => b.GetType()).ToList();
            var some = new List<int>(12);
            foreach (var kind in kinds)
            {
                foreach (var script in kind)
                    if (script != null) script.enabled = false;
                some.Clear();
                yield return Measure(some, 9);
                foreach (var script in kind)
                    if (script != null) script.enabled = true;
                if (fight - Middle(some) > 1) makers.Append(kind.Key.Name).Append(' ').Append(fight - Middle(some)).Append("; ");
            }

            if (makers.Length == 0) makers.Append("none of them (a coroutine or the engine)");
        }
    }
}
