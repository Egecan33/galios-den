using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Fx;
using GaliosDen.Game.Platform;
using GaliosDen.Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The world without the interface, always from the same places, for judging light and surface: the Hall, five
    /// corridors in the fight framing, five bosses and nine event rooms. Written to unity/Gallery/look/TAG
    /// (GALIOS_LOOK names the tag), so two runs lie side by side. GALIOS_LOOK_ONLY keeps the shots whose name holds
    /// one of its comma-separated words; GALIOS_LOOK_TUNE names a text file of
    /// "word|variant|Fog=5A4590,KeyIntensity=0.8,Shade=6B4C86:0.85" lines, each
    /// drawn as one more picture of the shots whose name holds the word, so
    /// colours are compared in one run. Only runs when GALIOS_GALLERY is set, so CI stays fast.
    /// </summary>
    public sealed class LookGallery
    {
        private const float HeroZ = 40f;
        private const float SampleTime = 3.7f;

        private static readonly (BiomeId biome, int floor, string file, string enemy)[] Corridors =
        {
            (BiomeId.Crypt, 1, "1-crypt", "Skeleton"),
            (BiomeId.HexLibrary, 4, "2-library", "Wizard"),
            (BiomeId.OssuaryForge, 7, "3-forge", "Cyclops"),
            (BiomeId.ShadowCourt, 10, "4-court", "Assassin"),
            (BiomeId.Deep, 13, "5-deep", "Phantom"),
            (BiomeId.Deep, 19, "6-deep-19", "Mutant"),
        };

        private static readonly (BiomeId biome, int floor, string file, Func<EnemyDefinition> boss)[] Bosses =
        {
            (BiomeId.Crypt, 3, "boss-1-gabalio", () => EnemyCatalog.Galio),
            (BiomeId.HexLibrary, 6, "boss-2-hexmother", () => EnemyCatalog.Hexmother),
            (BiomeId.OssuaryForge, 9, "boss-3-colossus", () => EnemyCatalog.Colossus),
            (BiomeId.ShadowCourt, 12, "boss-4-shade-knight", () => EnemyCatalog.ShadeKnight),
            (BiomeId.Deep, 15, "boss-5-first-keeper", () => EnemyCatalog.FirstKeeper),
        };

        private readonly List<Object> _made = new List<Object>();
        private Camera _camera;
        private CameraRig _rig;
        private Transform _world;
        private DungeonView _dungeon;
        private CastBuilder _cast;
        private HeroModelFactory _heroes;
        private string _folder;
        private string[] _only;

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _made)
            {
                if (made != null) Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Capture_the_world()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the gallery.");
            string tag = Environment.GetEnvironmentVariable("GALIOS_LOOK");
            _folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "look", string.IsNullOrEmpty(tag) ? "now" : tag));
            Directory.CreateDirectory(_folder);
            string only = Environment.GetEnvironmentVariable("GALIOS_LOOK_ONLY");
            _only = string.IsNullOrEmpty(only) ? null : only.Split(',');
            Build();
            yield return null;

            foreach (var shot in Corridors)
            {
                if (!Wanted(shot.file)) continue;
                Corridor(shot.biome, shot.floor);
                var fighters = Fighters(Common(shot.enemy), 3.2f);
                yield return null;
                var hero = new Vector3(0, 0, HeroZ);
                var pose = new CameraPose(hero + _rig.fightOffset, hero + _rig.fightLookAhead, _rig.fightFov);
                yield return Shoot(shot.file, pose, 780, 1688);
                if (Wide(shot.file)) yield return Shoot(shot.file + "-wide", pose, 1440, 900);
                Object.DestroyImmediate(fighters);
            }

            foreach (var shot in Bosses)
            {
                if (!Wanted(shot.file)) continue;
                Corridor(shot.biome, shot.floor);
                var fighters = Fighters(shot.boss(), 0f);
                yield return null;
                var hero = new Vector3(0, 0, HeroZ);
                yield return Shoot(shot.file, new CameraPose(hero + _rig.offset + new Vector3(0.2f, 1.3f, -1.8f), hero + _rig.lookAhead + new Vector3(0, 0.65f, 1.0f), _rig.baseFov + 4f), 780, 1688);
                Object.DestroyImmediate(fighters);
            }

            foreach (MinigameId id in Enum.GetValues(typeof(MinigameId)))
            {
                string file = "room-" + id.ToString().ToLowerInvariant();
                if (!Wanted(file)) continue;
                var biome = RoomBiome(id);
                Corridor(biome, BiomeThemes.For(biome).Floor);
                _dungeon.Rooms.Show(id, HeroZ + EventRoomView.RoomAhead);
                yield return null;
                yield return Shoot(file, _dungeon.Rooms.CameraPose, 780, 1688);
                _dungeon.Rooms.Hide();
            }

            if (Wanted("hall") || Wanted("picker"))
            {
                _dungeon.Rooms.Hide();
                _dungeon.Hall.Show(true);
                var heir = new GameObject("Heir").transform;
                heir.SetParent(_dungeon.Hall.transform, false);
                heir.SetPositionAndRotation(_dungeon.Hall.HeirSpot.position, _dungeon.Hall.HeirSpot.rotation);
                _heroes.Build(heir, HeroClassId.Knight, null, HeroLooks.Default);
                yield return null;
                if (Wanted("hall"))
                {
                    yield return Shoot("hall", _dungeon.Hall.HallPose, 780, 1688);
                    // What a player sees behind the menu: further back and looking down (GameDirector.MenuPose).
                    yield return Shoot("hall-menu", MenuPose(), 780, 1688);
                    if (Wide("hall")) yield return Shoot("hall-wide", _dungeon.Hall.HallPose, 1440, 900);
                    if (Wide("hall")) yield return Shoot("hall-menu-wide", MenuPose(), 1440, 900);
                }

                if (Wanted("picker")) yield return Shoot("picker", _dungeon.Hall.PickerPose, 780, 1688);
                Object.DestroyImmediate(heir.gameObject);
                _dungeon.Hall.Hide(true);
            }

            Assert.Pass("Written to " + _folder);
        }

        private void Build()
        {
            // A run with other classes leaves their camera and moonlight behind: two suns, and the haze on the wrong camera.
            foreach (var other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) other.gameObject.SetActive(false);
            foreach (var other in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) other.gameObject.SetActive(false);
            foreach (var other in Object.FindObjectsByType<DungeonView>(FindObjectsSortMode.None)) other.gameObject.SetActive(false);
            // Their atmosphere still holds their moonlight, and would leave this one unlit by it.
            foreach (var other in Object.FindObjectsByType<WorldAtmosphere>(FindObjectsSortMode.None)) Object.DestroyImmediate(other.gameObject);
            RenderSettings.sun = null;
            var art = Resources.Load<GameArt>("GameArt");
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.pixelLightCount = GaliosDen.Game.Platform.GfxDiagnostics.PixelLights;
            var eye = new GameObject("Main Camera") { tag = "MainCamera" };
            _made.Add(eye);
            _camera = eye.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 60f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            _rig = eye.AddComponent<CameraRig>();
            GraphicsQuality.Choose(GraphicsChoice.Light);
            eye.AddComponent<SceneLook>();
            _rig.enabled = false;

            var moon = new GameObject("Moonlight");
            _made.Add(moon);
            var light = moon.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.skybox = null;

            _world = new GameObject("World").transform;
            _made.Add(_world.gameObject);
            var fxRoot = new GameObject("Fx").transform;
            fxRoot.SetParent(_world, false);
            var kit = new ModelKit(art);
            _cast = new CastBuilder(kit);
            _heroes = new HeroModelFactory(kit);
            _dungeon = new GameObject("Dungeon").AddComponent<DungeonView>();
            _dungeon.transform.SetParent(_world, false);
            _dungeon.Initialise(kit, new FxFactory(art, fxRoot));
            _made.Add(WorldAtmosphere.Current.gameObject);
        }

        private CameraPose MenuPose()
        {
            var hall = _dungeon.Hall.transform;
            return new CameraPose(hall.TransformPoint(new Vector3(-1.0f, 5.45f, -15.75f)), hall.TransformPoint(new Vector3(-1.2f, -0.52f, 2.65f)), 45.9f, GameDirector.MenuAspect);
        }

        private void Corridor(BiomeId biome, int floor)
        {
            _dungeon.Hall.Hide(true);
            _dungeon.Rooms.Hide();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            _dungeon.SetBiome(biome, floor, true);
            _dungeon.Follow(HeroZ);
            long vertices = 0;
            foreach (var filter in _dungeon.GetComponentsInChildren<MeshFilter>()) vertices += filter.sharedMesh != null ? filter.sharedMesh.vertexCount : 0;
            Debug.Log("LOOK " + biome + " " + floor + " built in " + watch.ElapsedMilliseconds + " ms, " + vertices + " vertices");
        }

        private GameObject Fighters(EnemyDefinition definition, float gap)
        {
            var root = new GameObject("Fighters").transform;
            root.SetParent(_world, false);
            var hero = new GameObject("Hero").transform;
            hero.SetParent(root, false);
            hero.position = new Vector3(0, 0, HeroZ);
            _heroes.Build(hero, HeroClassId.Knight, null, HeroLooks.Default);
            var enemy = new GameObject("Enemy").transform;
            enemy.SetParent(root, false);
            var rig = _cast.Enemy(enemy, definition);
            float scale = rig != null ? rig.transform.lossyScale.x : 1f;
            enemy.position = new Vector3(0, 0, HeroZ + (gap > 0f ? gap : 2.25f + Mathf.Max(0f, scale - 1f) * 1.1f));
            return root.gameObject;
        }

        private IEnumerator Shoot(string file, CameraPose pose, int width, int height)
        {
            yield return Expose(file, pose, width, height);
            // Each picture twice: as a phone shows it and, as "~high", as a computer does. GALIOS_LOOK_LEVEL=standard skips the second.
            if (Environment.GetEnvironmentVariable("GALIOS_LOOK_LEVEL") != "standard")
            {
                GraphicsQuality.Choose(GraphicsChoice.High);
                yield return Expose(file + "~high", pose, width, height);
                GraphicsQuality.Choose(GraphicsChoice.Light);
            }

            string tune = Environment.GetEnvironmentVariable("GALIOS_LOOK_TUNE");
            if (string.IsNullOrEmpty(tune) || !File.Exists(tune)) yield break;
            foreach (var line in File.ReadAllLines(tune))
            {
                var parts = line.Split('|');
                if (parts.Length != 3 || file.IndexOf(parts[0].Trim(), StringComparison.OrdinalIgnoreCase) < 0) continue;
                var usual = WorldAtmosphere.Current.Shown;
                object tuned = usual;
                foreach (var pair in parts[2].Split(','))
                {
                    int eq = pair.IndexOf('=');
                    if (eq > 0) Set(tuned, pair.Substring(0, eq).Trim(), pair.Substring(eq + 1).Trim());
                }

                WorldAtmosphere.Current.SetOverride((Atmosphere)tuned, true);
                yield return Expose(file + "~" + parts[1].Trim(), pose, width, height);
                if (_dungeon.Hall.Showing) WorldAtmosphere.Current.SetOverride(usual, true);
                else WorldAtmosphere.Current.ClearOverride(true);
            }
        }

        private static void Set(object target, string name, string text)
        {
            var field = typeof(Atmosphere).GetField(name);
            if (field == null) throw new ArgumentException("No such atmosphere field: " + name);
            var numbers = Array.ConvertAll(field.FieldType == typeof(Color) ? new string[0] : text.Split(':'), n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture));
            if (field.FieldType == typeof(Color))
            {
                var parts = text.Split(':');
                var c = Palette.Hex(Convert.ToInt32(parts[0], 16));
                if (parts.Length > 1) c.a = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                field.SetValue(target, c);
            }
            else if (field.FieldType == typeof(float)) field.SetValue(target, numbers[0]);
            else if (field.FieldType == typeof(Vector2)) field.SetValue(target, new Vector2(numbers[0], numbers[1]));
            else if (field.FieldType == typeof(Vector3)) field.SetValue(target, new Vector3(numbers[0], numbers[1], numbers[2]));
            else if (field.FieldType == typeof(Vector4)) field.SetValue(target, new Vector4(numbers[0], numbers[1], numbers[2], numbers[3]));
            else field.SetValue(target, Quaternion.Euler(numbers[0], numbers[1], numbers[2]));
        }

        private IEnumerator Expose(string file, CameraPose pose, int width, int height)
        {
            // Real frames first, so what is made on a first frame (blinks, idles, chains) has settled the same way each run.
            _camera.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            for (int i = 0; i < 3; i++) yield return null;
            WorldAtmosphere.Current.Snap();
            foreach (var motion in Object.FindObjectsByType<WorldMotion>(FindObjectsSortMode.InstanceID)) motion.Sample(SampleTime);
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.InstanceID)) ps.Simulate(SampleTime, false, true, true);
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var flat = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            _camera.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            _camera.targetTexture = target;
            _camera.fieldOfView = pose.FovFor(width / (float)height);
            _camera.Render();
            _camera.targetTexture = null;
            Graphics.Blit(target, flat);
            var before = RenderTexture.active;
            RenderTexture.active = flat;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            RenderTexture.active = before;
            File.WriteAllBytes(Path.Combine(_folder, file + ".png"), picture.EncodeToPNG());
            target.Release();
            flat.Release();
            Object.Destroy(target);
            Object.Destroy(flat);
            Object.Destroy(picture);
        }

        private static EnemyDefinition Common(string name)
        {
            foreach (var candidate in EnemyCatalog.Commons)
            {
                if (candidate.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0) return candidate;
            }

            return EnemyCatalog.Commons[0];
        }

        private bool Wanted(string file)
        {
            if (_only == null) return true;
            foreach (var word in _only)
            {
                if (word.Length > 0 && file.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }

            return false;
        }

        private static bool Wide(string file) => string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_LOOK_TALL"));

        private static BiomeId RoomBiome(MinigameId id)
        {
            switch (id)
            {
                case MinigameId.SpikeRun: return BiomeId.OssuaryForge;
                case MinigameId.RuneDoor: return BiomeId.HexLibrary;
                case MinigameId.Brew: return BiomeId.HexLibrary;
                case MinigameId.DartHall: return BiomeId.ShadowCourt;
                case MinigameId.Lockpick: return BiomeId.Crypt;
                case MinigameId.RatChase: return BiomeId.Crypt;
                case MinigameId.SkullCups: return BiomeId.Crypt;
                default: return BiomeId.OssuaryForge;
            }
        }
    }
}
