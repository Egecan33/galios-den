using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.World;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// What a fight costs: the draws of each corridor with a hero and an enemy in it, how long the first build of
    /// every enemy and every corridor takes, and what a blow, a fall and a boss's burst ask for.
    /// </summary>
    public sealed class FightCostTests
    {
        /// <summary>
        /// Draw calls a corridor may take by itself: December 2026's numbers and a tenth more (56, 73, 81, 43), and
        /// the Deep's own limit. A hero and an enemy add up to 53.
        /// </summary>
        private static readonly Dictionary<BiomeId, int> CorridorLimit = new Dictionary<BiomeId, int>
        {
            [BiomeId.Crypt] = 62,
            [BiomeId.HexLibrary] = 80,
            [BiomeId.OssuaryForge] = 89,
            [BiomeId.ShadowCourt] = 57,
            [BiomeId.Deep] = 57,
        };

        private const int FigureLimit = 58;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static IEnumerator Yard()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(780, 1688);
            var c = UiHarness.Context;
            // The same partner every time: its meshes are worn all along, so it is neither the grump nor the vampire the cache test waits for.
            GameDirector.Current.NextSparringEnemy = new StandardEnemy(EnemyCatalog.Find("skeletons"), 1, 0, new SeededRandom(1));
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until && GameDirector.Current.Presenter.Enemy == null) yield return null;
            GameDirector.Current.Challenges.Paused = true;
            yield return UiHarness.Wait(2.6f);
        }

        /// <summary>Draws of the world's picture alone, as the renderer counts them.</summary>
        private static IEnumerator Draws(Action<long, long, long> read)
        {
            var c = UiHarness.Context;
            using (var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
            using (var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
            using (var vertices = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count"))
            {
                UiHarness.UiCamera.enabled = false;
                for (int i = 0; i < 4; i++) yield return null;
                read(draws.LastValue, passes.LastValue, vertices.LastValue);
                UiHarness.UiCamera.enabled = true;
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator A_fight_in_every_corridor_stays_inside_its_draws()
        {
            yield return Yard();
            var c = UiHarness.Context;
            var report = new StringBuilder("Draws of a fight's picture:\n");
            var problems = new StringBuilder();
            foreach (var biome in new[] { BiomeId.Crypt, BiomeId.HexLibrary, BiomeId.OssuaryForge, BiomeId.ShadowCourt, BiomeId.Deep })
            {
                var clock = Stopwatch.StartNew();
                c.Dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                c.Dungeon.Follow(c.Hero.Z);
                double build = clock.Elapsed.TotalMilliseconds;
                yield return UiHarness.Wait(0.6f);
                long draws = 0, passes = 0, vertices = 0, bare = 0, hero = 0;
                yield return Draws((d, p, v) => { draws = d; passes = p; vertices = v; });
                var enemy = GameDirector.Current.Presenter.Enemy.Mover.gameObject;
                enemy.SetActive(false);
                yield return Draws((d, p, v) => hero = d);
                c.Hero.Mover.gameObject.SetActive(false);
                yield return Draws((d, p, v) => bare = d);
                if (biome == BiomeId.OssuaryForge) report.AppendLine(Drawn(c.Camera.GetComponent<Camera>()));
                c.Hero.Mover.gameObject.SetActive(true);
                enemy.SetActive(true);
                Assert.That(c.Dungeon.Baked, Is.EqualTo(DungeonView.Variants), biome + ": a variant is left to bake on a walk.");
                report.AppendLine($"{biome,-14} draws {draws,4} (corridor {bare}, hero {hero - bare}, enemy {draws - hero})  passes {passes,4}  vertices {vertices,8}  built in {build:0} ms");
                if (draws <= 0) problems.AppendLine(biome + ": nothing was counted");
                if (bare > CorridorLimit[biome]) problems.AppendLine($"{biome}: {bare} draws for the corridor, {CorridorLimit[biome]} allowed");
                if (draws - bare > FigureLimit) problems.AppendLine($"{biome}: {draws - bare} draws for the two figures, {FigureLimit} allowed");
            }

            Debug.Log("[FightCost] " + report);
            Assert.That(problems.Length, Is.EqualTo(0), problems.ToString());
        }

        /// <summary>What the camera sees, by material and name, the most first.</summary>
        private static string Drawn(Camera camera)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            var seen = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && (camera.cullingMask & (1 << r.gameObject.layer)) != 0 && GeometryUtility.TestPlanesAABB(planes, r.bounds));
            return string.Join("\n", seen.GroupBy(r => r.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', ' ') + " / " + (r.sharedMaterial != null ? r.sharedMaterial.name : "-"))
                .OrderByDescending(g => g.Count()).Take(30).Select(g => "   " + g.Count() + "  " + g.Key));
        }

        /// <summary>How long the first and the second build of each enemy take, and how much there is of it.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Builds()
        {
            yield return Yard();
            var c = UiHarness.Context;
            var report = new StringBuilder("Builds of enemies, first and second, in ms:\n");
            double worst = 0;
            foreach (var d in EnemyCatalog.All().Concat(DenRoster.NewEnemies).Concat(EnemyCatalog.Bosses).GroupBy(d => d.Id).Select(g => g.First()))
            {
                Enemy enemy = d.Kind > EnemyKind.Monk ? (Enemy)new Boss(d, 1, 0, 0) : new StandardEnemy(d, 1, 0, new SeededRandom(1));
                var times = new double[2];
                int vertices = 0, parts = 0;
                double elite = 0;
                for (int i = 0; i < 2; i++)
                {
                    var clock = Stopwatch.StartNew();
                    var view = new EnemyView(c.Cast, c.Fx, enemy);
                    times[i] = clock.Elapsed.TotalMilliseconds;
                    clock.Restart();
                    view.MakeElite();
                    elite = clock.Elapsed.TotalMilliseconds;
                    vertices = view.Rig.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null).Sum(f => f.sharedMesh.vertexCount);
                    parts = view.Rig.GetComponentsInChildren<MeshRenderer>().Length;
                    view.Destroy();
                    yield return null;
                }

                worst = Math.Max(worst, times[0]);
                report.AppendLine($"{d.Name,-24} {times[0],6:0.0} {times[1],6:0.0}   vertices {vertices,6}  parts {parts,3}  outline {elite,5:0.0}");
            }

            Debug.Log("[FightCost] " + report + "worst " + worst.ToString("0.0"));
        }

        /// <summary>The second skeleton wears the first one's meshes, also after the first has gone; more kinds than are kept push the oldest out.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator A_second_enemy_of_a_kind_wears_the_first_ones_meshes()
        {
            yield return Yard();
            var c = UiHarness.Context;
            EnemyView Make(string id) => new EnemyView(c.Cast, c.Fx, new StandardEnemy(EnemyCatalog.Find(id), 1, 0, new SeededRandom(1)));
            Mesh[] Worn(EnemyView view) => view.Rig.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "Baked").Select(f => f.sharedMesh).ToArray();

            var first = Make("grump");
            var meshes = Worn(first);
            Assert.That(meshes.Length, Is.GreaterThan(5));
            var second = Make("grump");
            Assert.That(Worn(second), Is.EqualTo(meshes), "The second is baked again.");
            first.Destroy();
            yield return null;
            Assert.That(Worn(second).All(m => m != null), "The first took the meshes with it.");
            second.Destroy();
            yield return null;
            var third = Make("grump");
            Assert.That(Worn(third), Is.EqualTo(meshes), "Nothing was kept once both had gone.");

            foreach (var d in EnemyCatalog.All().Where(d => d.Id != "grump").Take(24))
            {
                new EnemyView(c.Cast, c.Fx, new StandardEnemy(d, 1, 0, new SeededRandom(1))).Destroy();
                yield return null;
            }

            Assert.That(Worn(third).All(m => m != null), "Someone still wore them.");
            third.Destroy();
            yield return null;
            Make("vampire").Destroy();
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(meshes.All(m => m == null), "The longest unused figure stays in memory.");
        }

        /// <summary>The longest frames of a walk to the next enemy and of its fall, and the memory each asks for.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Moments()
        {
            yield return Yard();
            var c = UiHarness.Context;
            var family = c.Progression;
            var heir = family.Bloodline.Current;
            var profile = family.BuildProfile(heir, GameModeId.TrainingYard);
            var presenter = GameDirector.Current.Presenter;
            var report = new StringBuilder("Longest frame in ms and most memory in a frame in KB (the editor itself takes about 50):\n");
            yield return Worst(report, "standing still", 1f, () => { });
            foreach (var d in new[] { DenRoster.Find("skeletons"), EnemyCatalog.Hexmother, EnemyCatalog.Colossus })
            {
                Enemy Make() => d.Kind > EnemyKind.Monk ? (Enemy)new Boss(d, 1, 0, 0) : new StandardEnemy(d, 1, 0, new SeededRandom(1));
                for (int round = 0; round < 2; round++)
                {
                    yield return Worst(report, $"{d.Name} walks in, round {round + 1}", 1.6f, () => presenter.Spar(Make(), heir, profile));
                    yield return UiHarness.Wait(1f);
                    yield return Worst(report, "  a heavy blow", 0.6f, () => { c.Fx.Blow(presenter.Enemy.Focus, Palette.Gold, true); presenter.Enemy.TakeHit(true, Color.white); });
                    yield return Worst(report, "  its fall", 1.6f, () => typeof(CombatPresenter).GetMethod("Defeat", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(presenter, null));
                    yield return UiHarness.Wait(1.5f);
                }
            }

            Debug.Log("[FightCost] " + report);
        }

        private static IEnumerator Worst(StringBuilder report, string name, float seconds, Action start)
        {
            using (var memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                var clock = Stopwatch.StartNew();
                start();
                double begin = clock.Elapsed.TotalMilliseconds;
                var frames = new List<double>(400);
                long most = 0;
                float until = Time.realtimeSinceStartup + seconds;
                while (Time.realtimeSinceStartup < until)
                {
                    clock.Restart();
                    yield return null;
                    frames.Add(clock.Elapsed.TotalMilliseconds);
                    most = Math.Max(most, memory.LastValue);
                }

                var sorted = frames.OrderBy(x => x).ToList();
                report.AppendLine($"{name,-40} call {begin,6:0.0}  middle {sorted[sorted.Count / 2],5:0.0}  longest {sorted[sorted.Count - 1],6:0.0}  second {sorted[sorted.Count - 2],6:0.0}  memory {most / 1024f,7:0.0}");
            }
        }
    }
}
