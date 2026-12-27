using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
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
    /// Boss Rush played through by the autopilot, boss after boss: no
    /// exception or error may be logged on the way (the video capture found a
    /// walk-in still moving a boss that had already been taken away).
    /// The developer house is used because it has every mode open.
    /// </summary>
    public sealed class BossRushFlowTests
    {
        private sealed class MemoryStore : ISaveStore
        {
            private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();
            public string Read(string key) => _texts.TryGetValue(key, out var text) ? text : string.Empty;
            public void Write(string key, string text) => _texts[key] = text;
            public void Delete(string key) => _texts.Remove(key);
        }

        private readonly List<string> _logged = new List<string>();

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                _logged.Add(type + ": " + message + "\n" + (stack.Length > 600 ? stack.Substring(0, 600) : stack));
        }

        [SetUp]
        public void SetUp()
        {
            SaveService.StoreOverride = new MemoryStore();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            SaveService.StoreOverride = null;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Boss_after_boss_logs_no_exception()
        {
            LaunchOptions.Override = LaunchOptions.From(WebBridge.ParseQuery("dev=1&fresh&naming=0&autopilot=perfect&mode=BossRush&speed=4&seed=5"));
            yield return SceneManager.LoadSceneAsync("Main");
            float until = Time.realtimeSinceStartup + 600f;
            while (Time.realtimeSinceStartup < until && GameDirector.Current == null) yield return null;
            var director = GameDirector.Current;
            Assert.That(director, Is.Not.Null);

            Run watched = null;
            int bosses = 0;
            while (Time.realtimeSinceStartup < until && bosses < 4)
            {
                var run = director.CurrentRun;
                if (run != null && run != watched)
                {
                    watched = run;
                    Assert.That(run.Mode, Is.EqualTo(GameModeId.BossRush), "the autopilot went down in another mode");
                    run.EncounterStarted += encounter =>
                    {
                        if (encounter.Enemy.IsBoss) bosses++;
                    };
                }

                yield return null;
            }

            // A little longer, so a walk-in or a death that the last change started plays out.
            yield return new WaitForSecondsRealtime(3f);
            Assert.That(bosses, Is.GreaterThanOrEqualTo(3), "Boss Rush did not reach a third boss");
            Assert.That(_logged, Is.Empty, string.Join("\n\n", _logged));
        }

        /// <summary>
        /// The run abandoned from the pause menu while a foe still walks in (what the video's rooms take did once per
        /// room): the foe is taken away with the run and nothing may still try to move it.
        /// </summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Abandoning_while_a_foe_walks_in_logs_no_exception()
        {
            LaunchOptions.Override = LaunchOptions.From(WebBridge.ParseQuery("fresh&naming=0&autopilot=perfect&speed=1&seed=5"));
            yield return SceneManager.LoadSceneAsync("Main");
            float until = Time.realtimeSinceStartup + 300f;
            while (Time.realtimeSinceStartup < until && GameDirector.Current == null) yield return null;
            var director = GameDirector.Current;
            Assert.That(director, Is.Not.Null);

            Run watched = null;
            bool walking = false;
            while (Time.realtimeSinceStartup < until && !walking)
            {
                var run = director.CurrentRun;
                if (run != null && run != watched)
                {
                    watched = run;
                    run.EncounterStarted += _ => walking = true;
                }

                yield return null;
            }

            Assert.That(walking, Is.True, "no fight started");
            var abandon = UiHarness.Context.Pause.GetComponentsInChildren<CarvedButton>(true).First(b => b.name == "Abandon");
            director.Autopilot = null;
            abandon.Press();
            UiHarness.Context.Pause.Question.YesButton.Press();
            while (Time.realtimeSinceStartup < until && director.ScreenName != "Hall") yield return null;
            Assert.That(director.ScreenName, Is.EqualTo("Hall"));
            yield return new WaitForSecondsRealtime(2f);
            Assert.That(_logged, Is.Empty, string.Join("\n\n", _logged));
        }
    }
}
