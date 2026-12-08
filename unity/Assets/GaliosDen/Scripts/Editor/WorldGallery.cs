using System;
using System.Collections.Generic;
using System.IO;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using GaliosDen.Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Renders every place in the world to a portrait PNG under unity/Gallery
    /// so the look can be reviewed without playing: each biome from the fight
    /// camera with a hero and a local enemy for scale, the Deep at three
    /// depths, the six event rooms from their own poses, and the Hall and the
    /// heir picker. It builds the scene in edit mode, the same code the game
    /// runs, and needs a graphics device (batch mode without -nographics).
    /// <c>-executeMethod GaliosDen.Editor.WorldGallery.Run</c>, optionally with
    /// <c>-galleryOnly crypt,hall</c> to render a subset while iterating.
    /// </summary>
    public static class WorldGallery
    {
        private const int Width = 720;
        private const int Height = 1280;
        private const float HeroZ = 40f;
        private const float EnemyGap = 2.6f;
        private const float SampleTime = 3.7f;
        private const string ArtPath = "Assets/GaliosDen/Resources/GameArt.asset";

        private static readonly (BiomeId biome, int floor, string file, string enemy)[] Biomes =
        {
            (BiomeId.Crypt, 1, "biome-1-crypt", "Skeleton"),
            (BiomeId.HexLibrary, 4, "biome-2-hex-library", "Wizard"),
            (BiomeId.OssuaryForge, 7, "biome-3-ossuary-forge", "Cyclops"),
            (BiomeId.ShadowCourt, 10, "biome-4-shadow-court", "Assassin"),
            (BiomeId.Deep, 13, "biome-5-deep-13", "Phantom"),
            (BiomeId.Deep, 17, "biome-5-deep-17", "Mutant"),
            (BiomeId.Deep, 22, "biome-5-deep-22", "Spider"),
        };

        [MenuItem("Galio's Den/Render World Gallery")]
        public static void Run()
        {
            var only = ReadFilter();
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Gallery");
            Directory.CreateDirectory(folder);
            var art = AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath);
            if (art == null) throw new FileNotFoundException("GameArt asset missing; run Galio's Den/Set Up Project.", ArtPath);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            QualitySettings.pixelLightCount = 4;
            QualitySettings.shadows = ShadowQuality.Disable;
            var camera = CreateCamera();
            CreateKeyLight();

            var world = new GameObject("World").transform;
            var fxRoot = new GameObject("Fx").transform;
            fxRoot.SetParent(world, false);
            var fx = new FxFactory(art, fxRoot);
            var kit = new ModelKit(art);
            var cast = new CastBuilder(kit);
            var dungeon = new GameObject("Dungeon").AddComponent<DungeonView>();
            dungeon.transform.SetParent(world, false);
            dungeon.Initialise(kit, fx);
            var rig = camera.GetComponent<CameraRig>();
            int written = 0;

            foreach (var shot in Biomes)
            {
                if (!Wanted(only, shot.file, "biome")) continue;
                dungeon.Hall.Hide();
                dungeon.Rooms.Hide();
                dungeon.SetBiome(shot.biome, shot.floor, true);
                dungeon.Follow(HeroZ);
                var actors = PlaceFighters(world, cast, shot.enemy);
                var pose = FightPose(rig, HeroZ);
                Capture(camera, pose, world, Path.Combine(folder, shot.file + ".png"));
                Object.DestroyImmediate(actors);
                written++;
            }

            foreach (MinigameId id in Enum.GetValues(typeof(MinigameId)))
            {
                string file = "room-" + Slug(id.ToString());
                if (!Wanted(only, file, "room")) continue;
                dungeon.Hall.Hide();
                var biome = RoomBiome(id);
                dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                dungeon.Follow(HeroZ);
                dungeon.Rooms.Show(id, HeroZ + EventRoomView.RoomAhead);
                var hero = new GameObject("Hero").transform;
                hero.SetParent(world, false);
                hero.position = new Vector3(0, 0, HeroZ);
                cast.Knight(hero, CastBuilder.KnightColors.Hero, 1f);
                Capture(camera, dungeon.Rooms.CameraPose, world, Path.Combine(folder, file + ".png"));
                Object.DestroyImmediate(hero.gameObject);
                dungeon.Rooms.Hide();
                written++;
            }

            if (Wanted(only, "hall", "hall") || Wanted(only, "hall-picker", "hall"))
            {
                dungeon.Rooms.Hide();
                dungeon.Hall.Show();
                var heir = new GameObject("Heir").transform;
                heir.SetParent(dungeon.Hall.transform, false);
                heir.position = dungeon.Hall.HeirSpot.position;
                heir.rotation = dungeon.Hall.HeirSpot.rotation;
                cast.Knight(heir, CastBuilder.KnightColors.Hero, 1f);
                if (Wanted(only, "hall", "hall"))
                {
                    Capture(camera, dungeon.Hall.HallPose, world, Path.Combine(folder, "hall.png"));
                    written++;
                }

                if (Wanted(only, "hall-picker", "hall"))
                {
                    heir.gameObject.SetActive(false);
                    var children = new List<GameObject>();
                    var colors = new[]
                    {
                        CastBuilder.KnightColors.Hero, CastBuilder.KnightColors.Mirror, CastBuilder.KnightColors.Hero,
                        CastBuilder.KnightColors.Mirror, CastBuilder.KnightColors.Hero,
                    };
                    for (int i = 0; i < dungeon.Hall.ChildSpots.Length; i++)
                    {
                        var spot = dungeon.Hall.ChildSpots[i];
                        var child = new GameObject("Child " + i).transform;
                        child.SetParent(dungeon.Hall.transform, false);
                        child.SetPositionAndRotation(spot.position, spot.rotation);
                        cast.Knight(child, colors[i], 1f);
                        child.localScale = Vector3.one * 0.8f;
                        children.Add(child.gameObject);
                    }

                    dungeon.Hall.LightChild(2);
                    Capture(camera, dungeon.Hall.PickerPose, world, Path.Combine(folder, "hall-picker.png"));
                    foreach (var child in children) Object.DestroyImmediate(child);
                    written++;
                }

                Object.DestroyImmediate(heir.gameObject);
                dungeon.Hall.Hide();
            }

            Debug.Log($"World gallery: {written} images in {folder}");
        }

        private static Camera CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            go.AddComponent<CameraRig>();
            return camera;
        }

        private static void CreateKeyLight()
        {
            var go = new GameObject("Moonlight");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.78f, 0.74f, 0.95f);
            light.intensity = 0.85f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            go.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.22f, 0.32f);
            RenderSettings.skybox = null;
        }

        /// <summary>The follow framing of <see cref="CameraRig"/>, read from its own defaults so the two never drift apart.</summary>
        private static CameraPose FightPose(CameraRig rig, float heroZ)
        {
            var hero = new Vector3(0, 0, heroZ);
            return new CameraPose(hero + rig.offset, hero + rig.lookAhead, rig.baseFov);
        }

        private static GameObject PlaceFighters(Transform world, CastBuilder cast, string enemyName)
        {
            var root = new GameObject("Fighters").transform;
            root.SetParent(world, false);
            var hero = new GameObject("Hero").transform;
            hero.SetParent(root, false);
            hero.position = new Vector3(0, 0, HeroZ);
            cast.Knight(hero, CastBuilder.KnightColors.Hero, 1f);

            EnemyDefinition definition = null;
            foreach (var candidate in EnemyCatalog.Commons)
            {
                if (candidate.Name.IndexOf(enemyName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    definition = candidate;
                    break;
                }
            }

            if (definition == null) definition = EnemyCatalog.Commons[0];
            var enemy = new GameObject("Enemy").transform;
            enemy.SetParent(root, false);
            enemy.position = new Vector3(0, 0, HeroZ + EnemyGap + 0.6f);
            cast.Enemy(enemy, definition);
            return root.gameObject;
        }

        private static void Capture(Camera camera, CameraPose pose, Transform world, string path)
        {
            WorldAtmosphere.Current.Snap();
            foreach (var motion in Object.FindObjectsOfType<WorldMotion>()) motion.Sample(SampleTime);
            foreach (var ps in Object.FindObjectsOfType<ParticleSystem>()) ps.Simulate(SampleTime, false, true, true);

            camera.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            camera.fieldOfView = pose.Fov;
            camera.aspect = Width / (float)Height;
            var msaa = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var resolved = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32);
            camera.targetTexture = msaa;
            camera.Render();
            camera.targetTexture = null;
            Graphics.Blit(msaa, resolved);

            var previous = RenderTexture.active;
            RenderTexture.active = resolved;
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            msaa.Release();
            resolved.Release();
            Object.DestroyImmediate(msaa);
            Object.DestroyImmediate(resolved);
            Debug.Log("World gallery: wrote " + path);
        }

        /// <summary>The biome each room is shown in, so the gallery covers rooms against several palettes.</summary>
        private static BiomeId RoomBiome(MinigameId id)
        {
            switch (id)
            {
                case MinigameId.Lockpick: return BiomeId.Crypt;
                case MinigameId.SpikeRun: return BiomeId.OssuaryForge;
                case MinigameId.RuneDoor: return BiomeId.HexLibrary;
                case MinigameId.Brew: return BiomeId.HexLibrary;
                case MinigameId.RatChase: return BiomeId.Crypt;
                default: return BiomeId.OssuaryForge;
            }
        }

        private static string Slug(string name)
        {
            var chars = new List<char>();
            for (int i = 0; i < name.Length; i++)
            {
                if (char.IsUpper(name[i]) && i > 0) chars.Add('-');
                chars.Add(char.ToLowerInvariant(name[i]));
            }

            return new string(chars.ToArray());
        }

        private static HashSet<string> ReadFilter()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-galleryOnly") return new HashSet<string>(args[i + 1].Split(','), StringComparer.OrdinalIgnoreCase);
            }

            return null;
        }

        private static bool Wanted(HashSet<string> only, string file, string group)
        {
            if (only == null) return true;
            if (only.Contains(group) || only.Contains(file)) return true;
            foreach (var key in only)
            {
                if (file.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }

            return false;
        }
    }
}
