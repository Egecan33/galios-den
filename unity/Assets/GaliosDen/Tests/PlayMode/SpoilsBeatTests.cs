using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Boss spoils get a beat of their own: the developer house's autopilot fells Gabalio, and the
    /// "BOSS SPOILS" line must show after the finisher's words have gone (never on screen with them),
    /// before the gate, with the heal reaching the health bar only then.
    /// </summary>
    public sealed class SpoilsBeatTests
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
            SaveService.StoreOverride = null;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static bool Visible(TMP_Text text) =>
            text.isActiveAndEnabled && text.color.a > 0.05f && text.alpha > 0.05f && !string.IsNullOrEmpty(text.text);

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator The_spoils_come_after_the_finisher_and_before_the_gate()
        {
            LaunchOptions.Override = LaunchOptions.From(WebBridge.ParseQuery("dev=1&fresh&naming=0&autopilot=perfect&speed=2&seed=5"));
            yield return SceneManager.LoadSceneAsync("Main");
            float until = Time.realtimeSinceStartup + 400f;
            while (Time.realtimeSinceStartup < until && GameDirector.Current == null) yield return null;
            var director = GameDirector.Current;
            Assert.That(director, Is.Not.Null);

            Run watched = null;
            BossSpoils? taken = null;
            int hpWhenTaken = -1;
            bool shown = false, together = false, beforeGate = false, finisherSeen = false;
            int barWhenShown = -1, hpWhenShown = -1, barBeforeShown = int.MaxValue;
            var texts = new List<TMP_Text>();
            while (Time.realtimeSinceStartup < until && !shown)
            {
                var run = director.CurrentRun;
                if (run != null && run != watched)
                {
                    watched = run;
                    run.SpoilsTaken += s =>
                    {
                        taken = s;
                        hpWhenTaken = run.Hero.Hp;
                    };
                    // The perfect pilot takes no blows: the heir walks up to the boss at half health with an empty
                    // satchel (the bot would drink the wound away), so the spoils' heal has something to fill.
                    run.EncounterStarted += e =>
                    {
                        if (!e.IsBoss) return;
                        var hero = run.Hero;
                        for (int i = 0; i < 20 && hero.HealthPotions > 0; i++)
                        {
                            if (hero.Hp >= hero.MaxHp) hero.TakeDamage(1);
                            hero.DrinkHealthPotion(1);
                        }

                        for (int i = 0; i < 20 && hero.Hp > hero.MaxHp / 2; i++) hero.TakeDamage(hero.Hp - hero.MaxHp / 2);
                    };
                }

                bool spoilsUp = false, finisherUp = false;
                texts.Clear();
                foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
                {
                    if (!Visible(t)) continue;
                    string s = t.text;
                    if (s.Contains("BOSS SPOILS")) spoilsUp = true;
                    if (s.Contains("FINISHER")) finisherUp = true;
                }

                if (spoilsUp && (finisherUp || director.Challenges.WordsShowing)) together = true;
                if (finisherUp) finisherSeen = true;
                if (taken.HasValue && !spoilsUp) barBeforeShown = Mathf.Min(barBeforeShown, UiHarness.Context.Hud.ShownHp);
                if (spoilsUp && taken.HasValue)
                {
                    shown = true;
                    barWhenShown = UiHarness.Context.Hud.ShownHp;
                    hpWhenShown = watched.Hero.Hp;
                    beforeGate = watched.Phase == RunPhase.FloorCleared || watched.Phase == RunPhase.EnemyDefeated;
                }

                yield return null;
            }

            Assert.That(taken.HasValue, Is.True, "the autopilot felled a boss and took its spoils");
            Assert.That(shown, Is.True, "the spoils line was shown");
            Assert.That(finisherSeen, Is.True, "the boss fell to a FINISHER (the beat the spoils must wait for)");
            Assert.That(together, Is.False, "BOSS SPOILS and FINISHER (or another judgement word) were on screen together");
            Assert.That(taken.Value.Healed, Is.GreaterThan(0), "the wounded heir was healed");
            Assert.That(beforeGate, Is.True, "the spoils showed after the fight, before the gate");
            Assert.That(barWhenShown, Is.EqualTo(hpWhenShown), "the bar shows the healed health with the spoils");
            Assert.That(barBeforeShown, Is.LessThan(hpWhenTaken), "the heal waits for the spoils' beat");
        }
    }
}
