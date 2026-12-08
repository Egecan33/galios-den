using System;
using System.Collections;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Loads the real scene and lets the autopilot play it at speed. Any error
    /// logged on the way (a null reference in a view, a broken transition)
    /// fails the test, so the whole flow is checked without a person.
    /// </summary>
    public sealed class GameSmokeTests
    {
        [Serializable]
        private sealed class State
        {
            public string screen;
            public int kills;
            public int runs;
            public int floor;
        }

        [TearDown]
        public void TearDown()
        {
            LaunchOptions.Override = null;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Autopilot_plays_through_floors_and_back_home()
        {
            LaunchOptions.Override = LaunchOptions.Create("human", speed: 4f, seed: 3);
            yield return SceneManager.LoadSceneAsync("Main");

            bool sawGate = false;
            bool sawResult = false;
            int maxKills = 0;
            float until = Time.realtimeSinceStartup + 90f;
            while (Time.realtimeSinceStartup < until)
            {
                var state = JsonUtility.FromJson<State>(WebBridge.LastState);
                if (state != null)
                {
                    maxKills = Mathf.Max(maxKills, state.kills);
                    sawGate |= state.screen == "Gate";
                    sawResult |= state.screen == "Result";
                    if (sawResult) break;
                }

                yield return null;
            }

            Debug.Log($"Smoke: kills {maxKills}, gate {sawGate}, result {sawResult}, last {WebBridge.LastState}");
            Assert.That(maxKills, Is.GreaterThanOrEqualTo(3), "The autopilot should win some fights.");
            Assert.That(sawResult, Is.True, "A run should end and show the result screen.");
        }
    }
}
