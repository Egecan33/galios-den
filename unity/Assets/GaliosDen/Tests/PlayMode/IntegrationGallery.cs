using System;
using System.Collections;
using System.IO;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Stills of the integrated turn loop for review, written to
    /// unity/Gallery/integration (gitignored): an enemy turn with its ring,
    /// the slash chain, the stagger's finisher, the HUD with Focus and the
    /// ability lit, an event room, and a boss's phase banner. The autopilot
    /// plays; each shot freezes the clock for its frame. Only runs when
    /// GALIOS_GALLERY is set.
    /// </summary>
    public sealed class IntegrationGallery
    {
        private const string Folder = "integration/";

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Capture_the_turn_loop()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the gallery.");

            ulong roomSeed = 0;
            GameBootstrap.PrepareFamily = family =>
            {
                var past = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 3, GoldCarried = 600 };
                past.Stats.Kills = 10;
                past.Stats.BossesDefeated.Add(BossId.Galio);
                family.Record(past);
                family.OfferChildren(new SeededRandom(5));
                family.ChooseHeir(0);
                family.TutorialDone = true;
                roomSeed = RoomSeed(family);
            };
            LaunchOptions.Override = LaunchOptions.Create("perfect", speed: 2f, seed: 3);
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            while (GameDirector.Current == null) yield return null;
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "integration")));

            var director = GameDirector.Current;
            var c = UiHarness.Context;
            director.Autopilot.Policy.TargetFloor = 1;
            director.Autopilot.Policy.UsesAbility = false; // keep the ability lit for its shot
            director.Autopilot.Policy.GatekeyOnElites = false;
            director.NextRunSeed = roomSeed;
            yield return UiHarness.Resolution(1080, 1920);
            director.Challenges.Stage.UseCamera(UiHarness.UiCamera);

            bool ring = false, chain = false, stagger = false, hud = false, room = false, banner = false;
            int phases = 0;
            Duel watched = null;
            float until = Time.realtimeSinceStartup + 300f;
            while (Time.realtimeSinceStartup < until && !banner)
            {
                var duel = director.Duel;
                if (duel != null && duel != watched)
                {
                    watched = duel;
                    duel.EventRaised += e =>
                    {
                        if (e.Kind == DuelEventKind.PhaseChanged) phases++;
                    };
                }

                var run = director.Run;
                var current = director.Challenges.Current;
                bool playing = director.Challenges.IsPlaying;
                if (!ring && playing && current is RingStrike strike && current.Elapsed > strike.ImpactTime * 0.55)
                {
                    ring = true;
                    yield return Shot(director, c, "enemy-turn-ring");
                }
                else if (!chain && playing && current is AttackChain && current.Verdicts.Count >= 1)
                {
                    chain = true;
                    yield return Shot(director, c, "slash-chain");
                }
                else if (!stagger && playing && current is Stagger staggered && staggered.FinisherProgress >= 1)
                {
                    stagger = true;
                    yield return Shot(director, c, "stagger-finisher");
                }
                else if (!hud && c.Hud.AbilityReady && duel != null && duel.Turn == DuelTurn.Hero && !playing)
                {
                    hud = true;
                    yield return Shot(director, c, "hud-focus-ability");
                }
                else if (!room && playing && run != null && run.Phase == RunPhase.EventRoom && current.Elapsed > 0.45)
                {
                    room = true;
                    yield return Shot(director, c, "event-room");
                }
                else if (room && director.ScreenName == "Hall" && !c.Progression.NeedsHeir && (run == null || run.Mode != GameModeId.BossRush))
                {
                    c.Hall.DescendPage.Choose(GameModeId.BossRush);
                }
                else if (phases > 0 && !banner)
                {
                    // The banner waits for the judgement word to clear, then spells its name in.
                    yield return UiHarness.Wait(CombatPresenter.PhaseBannerDelay + 1.0f);
                    banner = true;
                    yield return Shot(director, c, "boss-phase-banner");
                }

                yield return null;
            }

            Debug.Log($"Integration gallery: ring {ring}, chain {chain}, stagger {stagger}, hud {hud}, room {room}, banner {banner}");
            Assert.That(ring && chain && stagger && hud && room && banner, Is.True, "Every shot should be taken.");
            Assert.Pass("Gallery written to unity/Gallery/integration");
        }

        /// <summary>Freezes the clock and the world for one frame and writes it.</summary>
        private static IEnumerator Shot(GameDirector director, GameContext c, string name)
        {
            director.Challenges.Paused = true;
            c.Time.Paused = true;
            yield return UiHarness.Wait(0.15f);
            yield return UiHarness.Capture(Folder + name);
            c.Time.Paused = false;
            director.Challenges.Paused = false;
        }

        private static ulong RoomSeed(Progression family)
        {
            for (ulong seed = 1; seed < 4000; seed++)
            {
                var run = new Run(RunSetup.ForFamily(family, GameModeId.Bloodline, seed, 1));
                run.Start();
                if (run.FloorPlan.HasEvent && run.FloorPlan.EventRoom != Core.Minigames.MinigameId.RatChase) return seed;
            }

            return 1;
        }
    }
}
