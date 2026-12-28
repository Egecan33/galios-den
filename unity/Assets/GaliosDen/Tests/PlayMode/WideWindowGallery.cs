using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Fx;
using GaliosDen.Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The same places in every shape of window: the Hall and its pages, the
    /// five corridors, a boss, the gate, the nine event rooms, the picker and
    /// the credits, on two phones and in three wide windows. Written to
    /// unity/Gallery/wide (gitignored) as place-WxH. Only runs when
    /// GALIOS_GALLERY is set; GALIOS_SHAPES ("1440x900,390x844") picks shapes.
    /// </summary>
    public sealed class WideWindowGallery
    {
        private static readonly Vector2Int[] AllShapes =
        {
            new Vector2Int(780, 1688), new Vector2Int(780, 1328), new Vector2Int(1440, 900), new Vector2Int(1024, 768), new Vector2Int(2560, 1080),
        };

        private static Vector2Int[] Shapes
        {
            get
            {
                string wanted = Environment.GetEnvironmentVariable("GALIOS_SHAPES");
                if (string.IsNullOrEmpty(wanted)) return AllShapes;
                return wanted.Split(',').Select(s => s.Split('x')).Select(p => new Vector2Int(int.Parse(p[0]), int.Parse(p[1]))).ToArray();
            }
        }

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static IEnumerator Start(Action<Progression> prepare)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the gallery.");
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "wide")));
            yield return UiHarness.Load(prepare);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
        }

        private static IEnumerator Shots(string name)
        {
            foreach (var shape in Shapes)
            {
                yield return UiHarness.Resolution(shape.x, shape.y);
                var challenges = GameDirector.Current.Challenges;
                if (challenges != null && challenges.Stage != null) challenges.Stage.UseCamera(UiHarness.UiCamera);
                yield return UiHarness.Wait(0.35f);
                yield return UiHarness.Capture(Path.Combine("wide", name + "-" + shape.x + "x" + shape.y));
            }
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Capture_the_hall_and_its_screens()
        {
            yield return Start(family => UiHarness.SeedHistory(family, 6, false));
            var c = UiHarness.Context;
            yield return UiHarness.Resolution(1080, 1920);
            yield return UiHarness.Wait(1.5f);
            yield return Shots("hall");
            foreach (var tab in new[] { UI.HallTab.Family, UI.HallTab.Codex })
            {
                c.Hall.Select(tab);
                yield return UiHarness.Wait(0.8f);
                yield return Shots("hall-" + tab.ToString().ToLowerInvariant());
            }

            c.Hall.Select(UI.HallTab.Descend);
            c.Settings.Show(true, false);
            yield return UiHarness.Wait(0.6f);
            yield return Shots("settings");
            c.Settings.Close();
            yield return UiHarness.Wait(0.4f);
            c.Hall.Hide();
            yield return Shots("hall-bare");
            c.Credits.Show(c.Progression, CreditsKind.Replay);
            yield return UiHarness.Wait(9f);
            yield return Shots("credits");
            c.Credits.Close();
            yield return UiHarness.Wait(0.6f);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Capture_the_picker_and_the_summary()
        {
            yield return Start(family => UiHarness.SeedHistory(family, 5, true));
            yield return UiHarness.Resolution(1080, 1920);
            var c = UiHarness.Context;
            yield return UiHarness.Wait(1.2f);
            c.Hall.PressDescend();
            yield return UiHarness.Wait(2.4f);
            yield return Shots("picker");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Capture_the_corridors([Values("skeletons", "Galio")] string partner)
        {
            yield return Start(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            director.Challenges.Stage.UseCamera(UiHarness.UiCamera);
            director.NextSparringEnemy = partner == "Galio" ? (Enemy)Boss.Create(EnemyKind.Galio, 3, 0, 0) : new StandardEnemy(DenRoster.Find(partner), 1, 0, new SeededRandom(1));
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && !(director.Challenges.IsPlaying && director.Challenges.Current.Elapsed > 0.5)) yield return null;
            Assert.That(director.Challenges.IsPlaying, Is.True, "no fight started");
            director.Challenges.Paused = true;
            c.Time.Paused = true;
            var biomes = partner == "Galio" ? new[] { BiomeId.HexLibrary } : new[] { BiomeId.Crypt, BiomeId.HexLibrary, BiomeId.OssuaryForge, BiomeId.ShadowCourt, BiomeId.Deep };
            foreach (var biome in biomes)
            {
                c.Dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                yield return null;
                yield return Shots((partner == "Galio" ? "boss-" : "corridor-") + biome);
            }

            if (partner == "Galio") yield break;

            // The gate at the end of a floor: the heir a few strides from it, its light on.
            float z = c.Dungeon.FollowZ;
            c.Hud.gameObject.SetActive(true);
            foreach (var biome in biomes)
            {
                c.Dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                c.Dungeon.SetExit(z + 7f, true);
                c.Dungeon.OpenExit();
                c.Time.Paused = false;
                yield return UiHarness.Wait(0.9f);
                c.Time.Paused = true;
                if (biome == BiomeId.Crypt)
                {
                    c.Gate.Show(4, 1260, 64, 120, "The Bone Colossus", 2, 3);
                    yield return UiHarness.Wait(0.5f);
                    yield return Shots("gate-" + biome);
                    c.Gate.Hide();
                }
                else
                {
                    yield return Shots("exit-" + biome);
                }
            }

            c.Time.Paused = false;
            director.Challenges.Paused = false;
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Capture_the_event_rooms()
        {
            yield return Start(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            var c = UiHarness.Context;
            c.Hall.Hide();
            c.Dungeon.Hall.Hide(true);
            c.Hero.Mover.gameObject.SetActive(false);
            var biomes = new List<BiomeId> { BiomeId.Crypt, BiomeId.HexLibrary, BiomeId.OssuaryForge, BiomeId.ShadowCourt, BiomeId.Deep };
            foreach (MinigameId id in Enum.GetValues(typeof(MinigameId)))
            {
                var biome = biomes[(int)id % biomes.Count];
                c.Dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                c.Dungeon.Rooms.Show(id);
                c.Camera.SnapTo(c.Dungeon.Rooms.CameraPose);
                yield return UiHarness.Wait(0.3f);
                yield return Shots("room-" + id);
                c.Dungeon.Rooms.Hide();
            }
        }
    }
}
