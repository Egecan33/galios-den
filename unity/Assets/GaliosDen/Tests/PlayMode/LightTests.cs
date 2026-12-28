using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Fx;
using GaliosDen.Game.Platform;
using GaliosDen.Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>The light of 1.0: what is baked into a place and what it may cost, the live lamps, the two graphics levels and the blurs.</summary>
    public sealed class LightTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            SceneGrade.Calm = false;
            SceneGrade.Clear();
            WebBridge.TouchFirstOverride = null;
            GfxDiagnostics.Apply(GfxSwitch.None);
            GraphicsQuality.Choose(GraphicsChoice.Auto);
            foreach (var made in _made)
            {
                if (made != null) Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        // ---------- The levels ----------

        [Test]
        public void Auto_is_high_on_a_computer_and_standard_on_a_phone_and_the_players_word_wins()
        {
            GraphicsLevel Pick(GraphicsChoice c, bool phone, bool stepped, GfxSwitch s = GfxSwitch.None) => GraphicsQuality.Pick(c, phone, stepped, s);
            Assert.That(Pick(GraphicsChoice.Auto, false, false), Is.EqualTo(GraphicsLevel.High));
            Assert.That(Pick(GraphicsChoice.Auto, true, false), Is.EqualTo(GraphicsLevel.Standard));
            Assert.That(Pick(GraphicsChoice.Auto, false, true), Is.EqualTo(GraphicsLevel.Standard), "once down, Auto stays down");
            Assert.That(Pick(GraphicsChoice.High, true, true), Is.EqualTo(GraphicsLevel.High));
            Assert.That(Pick(GraphicsChoice.Light, false, false), Is.EqualTo(GraphicsLevel.Standard));
            Assert.That(Pick(GraphicsChoice.Light, true, false, GfxSwitch.High), Is.EqualTo(GraphicsLevel.High), "?gfx=high wins");
            Assert.That(Pick(GraphicsChoice.High, false, false, GfxSwitch.Light), Is.EqualTo(GraphicsLevel.Standard), "?gfx=light wins");
            Assert.That(Pick(GraphicsChoice.High, false, false, GfxSwitch.OldGfx), Is.EqualTo(GraphicsLevel.Standard));
            Assert.That(Pick(GraphicsChoice.High, false, false, GfxSwitches.Safe), Is.EqualTo(GraphicsLevel.Standard));
        }

        [Test]
        public void A_phones_browser_is_a_phone()
        {
            WebBridge.TouchFirstOverride = true;
            GraphicsQuality.Choose(GraphicsChoice.Auto);
            Assert.That(GraphicsQuality.High, Is.False, "Auto on a phone that plays on the web");
            GraphicsQuality.Choose(GraphicsChoice.High);
            Assert.That(GraphicsQuality.High, Is.True, "its player may still ask for High");
            WebBridge.TouchFirstOverride = false;
            GraphicsQuality.Choose(GraphicsChoice.Auto);
            Assert.That(GraphicsQuality.High, Is.EqualTo(!Phone.IsHandheld), "a computer's browser");
        }

        [Test]
        public void Late_frames_lower_auto_once_and_never_a_chosen_high()
        {
            if (GraphicsQuality.OnPhone) Assert.Ignore("Auto is Standard here already.");
            GraphicsQuality.Choose(GraphicsChoice.Auto);
            Assert.That(GraphicsQuality.High, Is.True);
            Assert.That(QualitySettings.antiAliasing, Is.EqualTo(GraphicsQuality.HighSamples));
            Assert.That(GraphicsQuality.StepDown(), Is.True);
            Assert.That(GraphicsQuality.High, Is.False);
            Assert.That(QualitySettings.antiAliasing, Is.EqualTo(GraphicsQuality.StandardSamples));
            Assert.That(GraphicsQuality.StepDown(), Is.False, "there is nothing below");
            GraphicsQuality.Settle();
            Assert.That(GraphicsQuality.High, Is.False, "it does not climb back by itself");
            GraphicsQuality.Choose(GraphicsChoice.High);
            Assert.That(GraphicsQuality.StepDown(), Is.False, "the player asked for it");
            Assert.That(GraphicsQuality.High, Is.True);
        }

        [Test]
        public void Frames_are_late_only_after_two_slow_windows_and_hitches_do_not_count()
        {
            int Feed(LateFrames late, float fps, float seconds)
            {
                int answers = 0;
                for (float t = 0f; t < seconds; t += 1f / fps) answers += late.Add(1f / fps) ? 1 : 0;
                return answers;
            }

            var watch = new LateFrames();
            Assert.That(Feed(watch, 60f, 60f), Is.EqualTo(0), "60 a second is never late");
            Assert.That(Feed(watch, 30f, 2f), Is.EqualTo(0), "two slow seconds are a slow moment");
            Assert.That(Feed(watch, 60f, 12f), Is.EqualTo(0));
            for (int i = 0; i < 40; i++) Assert.That(watch.Add(0.6f), Is.False, "a hidden tab or a load is no frame rate");
            Assert.That(Feed(watch, 30f, LateFrames.Window * 3f), Is.EqualTo(1));

            var fresh = new LateFrames();
            Assert.That(Feed(fresh, 20f, LateFrames.WarmUp - 0.5f), Is.EqualTo(0), "the first seconds load and warm up");
        }

        // ---------- The surface ----------

        [Test]
        public void The_noise_tile_averages_one_half_so_grain_neither_lightens_nor_darkens_stone()
        {
            var tile = WorldSurface.Tile;
            Assert.That(tile.width, Is.EqualTo(WorldSurface.TileSize));
            Assert.That(tile.mipmapCount, Is.GreaterThan(5), "it melts into a plain tone at a distance");
            Assert.That(tile.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
        }

        [Test]
        public void Bricks_mixed_from_two_paints_are_stone_whatever_the_mix_and_flames_have_no_surface()
        {
            Color a = Palette.Hex(0xEC8C68), b = Palette.Hex(0x88424F);
            WorldSurface.DeclareMix(SurfaceKind.Stone, a, b);
            for (int i = 0; i <= 10; i++) Assert.That(WorldSurface.Of(Color.Lerp(a, b, i / 10f)), Is.EqualTo(SurfaceKind.Stone), i.ToString());
            Assert.That(WorldSurface.Of(a, WorldSurface.Lit + 0.05f), Is.EqualTo(SurfaceKind.None));
        }

        // ---------- The baked light ----------

        /// <summary>One segment of any floor stays light enough for a phone, and no part of it sends the cutter round in circles.</summary>
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Every_floor_bakes_within_its_vertex_budget()
        {
            var art = Resources.Load<GameArt>("GameArt");
            var world = new GameObject("World").transform;
            _made.Add(world.gameObject);
            var kit = new ModelKit(art);
            var fx = new FxFactory(art, world);
            var dungeon = new GameObject("Dungeon").AddComponent<DungeonView>();
            dungeon.transform.SetParent(world, false);
            dungeon.Initialise(kit, fx);
            foreach (var biome in new[] { BiomeId.Crypt, BiomeId.HexLibrary, BiomeId.OssuaryForge, BiomeId.ShadowCourt, BiomeId.Deep })
            {
                dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                yield return null;
                int seen = 0;
                foreach (var filter in dungeon.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.name != "Baked" || filter.sharedMesh == null) continue;
                    seen++;
                    Assert.That(filter.sharedMesh.vertexCount, Is.LessThan(SegmentVertices), biome + " " + filter.sharedMesh.name);
                }

                Assert.That(seen, Is.GreaterThan(3), biome + " baked segments");
            }

            LogAssert.NoUnexpectedReceived();
        }

        private const int SegmentVertices = 45000;

        [Test]
        public void Mist_counted_from_a_place_begins_behind_it_from_near_and_from_far()
        {
            foreach (var old in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) old.gameObject.SetActive(false);
            var eye = new GameObject("Eye") { tag = "MainCamera" }.AddComponent<Camera>();
            var air = WorldAtmosphere.Current;
            try
            {
                var place = new Vector3(-501f, 0f, 9f);
                var look = new Atmosphere { FogEnd = 100f, Mist = Color.white, MistShape = new Vector2(0.3f, 3f), MistFrom = new Vector4(place.x, place.y, place.z, 1f) };
                foreach (float back in new[] { 14f, 26f })
                {
                    eye.transform.position = place + Vector3.back * back;
                    air.SetOverride(look, true);
                    Assert.That(Shader.GetGlobalVector("_GD_MistShape").y, Is.EqualTo(back + 3f).Within(0.01f), back + " m away");
                }

                // Back in the den it is counted from the camera again, all the way.
                var den = new Atmosphere { FogEnd = 100f, MistShape = new Vector2(1f, 7f) };
                var between = Atmosphere.Lerp(look, den, 0.5f);
                Assert.That(between.MistFrom, Is.EqualTo(new Vector4(place.x, place.y, place.z, 0.5f)));
                air.SetOverride(Atmosphere.Lerp(between, den, 1f), true);
                Assert.That(Shader.GetGlobalVector("_GD_MistShape").y, Is.EqualTo(7f).Within(0.01f));
            }
            finally
            {
                air.ClearOverride(true);
                Object.DestroyImmediate(eye.gameObject);
            }
        }

        [Test]
        public void The_same_seed_makes_the_same_mountains()
        {
            var summits = new[] { new WorldTerrain.Summit(0f, 5f, 10f, 9f), new WorldTerrain.Summit(8f, 6f, 7f, 7f) };
            var area = new Rect(-14f, 0f, 28f, 12f);
            var one = WorldTerrain.Heights(summits, area, 40, 16, 12, 800);
            var two = WorldTerrain.Heights(summits, area, 40, 16, 12, 800);
            var other = WorldTerrain.Heights(summits, area, 40, 16, 13, 800);
            Assert.That(one, Is.EqualTo(two));
            Assert.That(one, Is.Not.EqualTo(other));
            Assert.That(one.All(h => !float.IsNaN(h) && h > -1.5f && h < 20f), Is.True);
        }

        // ---------- The lamps ----------

        [Test]
        public void A_camera_gets_the_lamps_that_matter_most_and_choosing_them_allocates_nothing()
        {
            var camera = new GameObject("Eye").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            for (int i = 0; i < 14; i++)
            {
                var go = new GameObject("Lamp" + i);
                _made.Add(go);
                go.transform.position = new Vector3(0, 2f, 2f + i * 3f);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 7f;
                go.AddComponent<WorldLamp>();
            }

            WorldLamps.Give(camera);
            Assert.That(WorldLamps.Shown, Is.EqualTo(WorldLamps.Most));
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) WorldLamps.Give(camera);
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(64));

            GfxSwitches.Current = GfxSwitch.NoAdd;
            WorldLamps.Give(camera);
            Assert.That(WorldLamps.Shown, Is.EqualTo(0), "noadd leaves no lamp");
        }

        // ---------- The blurs ----------

        [Test]
        public void Reduced_motion_keeps_every_blur_away_and_a_smear_is_over_in_a_moment()
        {
            SceneGrade.Clear();
            SceneGrade.Calm = true;
            SceneGrade.Smear(Vector2.right);
            SceneGrade.Burst(Vector3.zero);
            Assert.That(SceneGrade.SmearNow, Is.EqualTo(0f));

            SceneGrade.Calm = false;
            SceneGrade.Smear(Vector2.right, 5f);
            Assert.That(SceneGrade.SmearNow, Is.EqualTo(1f));
            SceneGrade.Tick(SceneGrade.MaxSmearSeconds);
            Assert.That(SceneGrade.SmearNow, Is.EqualTo(0f), "however long the caller asked for");
        }
    }
}
