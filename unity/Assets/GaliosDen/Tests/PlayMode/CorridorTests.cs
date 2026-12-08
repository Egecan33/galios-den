using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Fx;
using GaliosDen.Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The five biome corridors: the fight lane stays clear of solid geometry
    /// between knee height and head room, every biome closes its far end with
    /// a vista, the corridor stays inside its renderer and light budget, and
    /// the dungeon's public calls still work.
    /// </summary>
    public sealed class CorridorTests
    {
        private const float Knee = 0.45f;
        private const int RendererBudget = 180;
        private const int LightBudget = 10;

        private static readonly BiomeId[] Biomes =
        {
            BiomeId.Crypt, BiomeId.HexLibrary, BiomeId.OssuaryForge, BiomeId.ShadowCourt, BiomeId.Deep,
        };

        private static readonly float[] Stops = { 0f, 13f, 30f, 47f };

        private GameArt _art;
        private Transform _world;
        private DungeonView _dungeon;

        [SetUp]
        public void SetUp()
        {
            _art = Resources.Load<GameArt>("GameArt");
            Assert.That(_art, Is.Not.Null, "GameArt should load from Resources.");
            _world = new GameObject("CorridorTests").transform;
            var fxRoot = new GameObject("Fx").transform;
            fxRoot.SetParent(_world, false);
            _dungeon = new GameObject("Dungeon").AddComponent<DungeonView>();
            _dungeon.transform.SetParent(_world, false);
            _dungeon.Initialise(new ModelKit(_art), new FxFactory(_art, fxRoot));
        }

        [TearDown]
        public void TearDown()
        {
            if (_world != null) Object.DestroyImmediate(_world.gameObject);
        }

        [Test]
        public void Every_biome_keeps_the_fight_lane_clear_below_head_room()
        {
            var offenders = new List<string>();
            foreach (var biome in Biomes)
            {
                _dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                foreach (float z in Stops)
                {
                    _dungeon.Follow(z);
                    Scan(biome, z, offenders);
                }
            }

            Assert.That(offenders.Count, Is.EqualTo(0), "Solid geometry over the lane below head room:\n" + string.Join("\n", offenders));
        }

        [Test]
        public void Every_biome_closes_its_far_end_with_a_vista()
        {
            foreach (var biome in Biomes)
            {
                _dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                _dungeon.Follow(10f);
                Assert.That(_dungeon.Vista, Is.Not.Null, biome + " vista");
                Assert.That(_dungeon.Vista.localPosition.z, Is.EqualTo(10f + DungeonView.VistaAhead).Within(0.01f), biome + " vista distance");
                Assert.That(_dungeon.Vista.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThan(0), biome + " vista renderers");
            }
        }

        [UnityTest]
        public IEnumerator Every_biome_stays_inside_its_renderer_and_light_budget()
        {
            foreach (var biome in Biomes)
            {
                _dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                _dungeon.Follow(30f);
                // Baked-away parts and the previous biome are destroyed at the end of the frame.
                yield return null;
                int renderers = 0;
                foreach (var renderer in _dungeon.GetComponentsInChildren<Renderer>(false))
                {
                    if (renderer.enabled) renderers++;
                }

                int lights = 0;
                foreach (var light in _dungeon.GetComponentsInChildren<Light>(false))
                {
                    if (light.enabled && light.type == LightType.Point) lights++;
                }

                Assert.That(renderers, Is.LessThanOrEqualTo(RendererBudget), biome + " renderers");
                Assert.That(lights, Is.LessThanOrEqualTo(LightBudget), biome + " point lights");
            }
        }

        [Test]
        public void The_public_calls_still_work_on_every_biome()
        {
            foreach (var biome in Biomes)
            {
                int floor = BiomeThemes.For(biome).Floor;
                _dungeon.ApplyTheme(new FloorTheme(BiomeThemes.For(biome, floor)));
                _dungeon.SetBiome(biome, floor, true);
                _dungeon.Follow(8f);
                Assert.That(_dungeon.FollowZ, Is.EqualTo(8f));
                _dungeon.ShowStairs(12.7f);
                Assert.That(_dungeon.transform.Find("Stairs"), Is.Not.Null, biome + " stairs");
                _dungeon.HideStairs();
                Assert.That(_dungeon.Rooms, Is.Not.Null);
                Assert.That(_dungeon.Hall, Is.Not.Null);
                var theme = BiomeThemes.For(biome);
                Assert.That(string.IsNullOrEmpty(theme.Name), Is.False, biome + " name");
                Assert.That(string.IsNullOrEmpty(theme.Subtitle), Is.False, biome + " subtitle");
                Assert.That(theme.UiTint.a, Is.GreaterThan(0f), biome + " tint");
            }
        }

        /// <summary>Every solid vertex near the hero, in the lane, between knee height and head room, is an offender.</summary>
        private void Scan(BiomeId biome, float followZ, List<string> offenders)
        {
            var root = _dungeon.transform;
            var vista = _dungeon.Vista;
            float zMin = followZ - 5f;
            float zMax = followZ + 10f;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer) continue;
                if (vista != null && renderer.transform.IsChildOf(vista)) continue;
                var material = renderer.sharedMaterial;
                if (material == null || material == _art.glowAdditive || material == _art.glowAlpha || material.renderQueue >= 3000) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;

                var mesh = filter.sharedMesh;
                if (!mesh.isReadable)
                {
                    var b = renderer.bounds;
                    if (Blocks(root.InverseTransformPoint(b.min), root.InverseTransformPoint(b.max), zMin, zMax))
                    {
                        offenders.Add(biome + " at " + followZ + ": " + Path(renderer.transform) + " bounds " + b);
                    }

                    continue;
                }

                var matrix = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                foreach (var vertex in mesh.vertices)
                {
                    var p = matrix.MultiplyPoint3x4(vertex);
                    if (p.z < zMin || p.z > zMax) continue;
                    if (Mathf.Abs(p.x) >= DungeonView.LaneHalfWidth || p.y <= Knee || p.y >= DungeonView.HeadRoom) continue;
                    offenders.Add(biome + " at " + followZ + ": " + Path(renderer.transform) + " vertex " + p.ToString("F2"));
                    break;
                }
            }
        }

        private static bool Blocks(Vector3 min, Vector3 max, float zMin, float zMax)
        {
            return max.z > zMin && min.z < zMax
                && max.x > -DungeonView.LaneHalfWidth && min.x < DungeonView.LaneHalfWidth
                && max.y > Knee && min.y < DungeonView.HeadRoom;
        }

        private static string Path(Transform t)
        {
            string path = t.name;
            for (int i = 0; i < 4 && t.parent != null; i++)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }

            return path;
        }
    }
}
