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
    /// depths, the nine event rooms from their own poses, and the Hall and the
    /// heir picker. It builds the scene in edit mode, the same code the game
    /// runs, and needs a graphics device (batch mode without -nographics).
    /// <c>-executeMethod GaliosDen.Editor.WorldGallery.Run</c>, optionally with
    /// <c>-galleryOnly crypt,hall</c> to render a subset while iterating,
    /// <c>-galleryOut concept/after</c> to write under a subfolder of Gallery,
    /// <c>-galleryOldGfx</c> to build without <see cref="GaliosDen.Game.Art.FaceSeparation"/>,
    /// and <c>-galleryConcept &lt;folder&gt;</c> (plus <c>-galleryBefore concept/before</c>)
    /// to add a before | after | concept strip per biome. Every biome shot
    /// also logs its renderer, light and draw-call counts to stats.txt.
    /// The boss shots use the wide boss framing and check that nothing
    /// overhead hides a tall boss's head.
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

        /// <summary>The owner's concept sheet for each biome, by gallery file.</summary>
        private static readonly Dictionary<string, string> Concepts = new Dictionary<string, string>
        {
            { "biome-1-crypt", "07-crypt-fight-view.png" },
            { "biome-2-hex-library", "07-hex-library-fight-view.png" },
            { "biome-3-ossuary-forge", "07-ossuary-forge-fight-view.png" },
            { "biome-4-shadow-court", "07-shadow-court-fight-view.png" },
            { "biome-5-deep-13", "07-the-deep-fight-view.png" },
        };

        private static readonly (BiomeId biome, int floor, string file, Func<EnemyDefinition> boss)[] BossShots =
        {
            (BiomeId.Crypt, 3, "boss-1-crypt-galio", () => EnemyCatalog.Galio),
            (BiomeId.HexLibrary, 6, "boss-2-library-hexmother", () => EnemyCatalog.Hexmother),
            (BiomeId.OssuaryForge, 9, "boss-3-forge-colossus", () => EnemyCatalog.Colossus),
            (BiomeId.ShadowCourt, 12, "boss-4-court-shade-knight", () => EnemyCatalog.ShadeKnight),
            (BiomeId.Deep, 15, "boss-5-deep-first-keeper", () => EnemyCatalog.FirstKeeper),
        };

        [MenuItem("Galio's Den/Render World Gallery")]
        public static void Run()
        {
            var only = ReadFilter();
            // -galleryOldGfx: the picture as it was before faces were kept apart (for before/after sheets).
            GaliosDen.Game.Art.FaceSeparation.Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-galleryOldGfx") < 0;
            string gallery = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Gallery");
            string sub = ReadArg("-galleryOut");
            string folder = string.IsNullOrEmpty(sub) ? gallery : Path.Combine(gallery, sub);
            Directory.CreateDirectory(folder);
            string conceptFolder = ReadArg("-galleryConcept");
            string before = ReadArg("-galleryBefore");
            string beforeFolder = string.IsNullOrEmpty(before) ? null : Path.Combine(gallery, before);
            var stats = new List<string>();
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
                string path = Path.Combine(folder, shot.file + ".png");
                var texture = Capture(camera, pose, world, path);
                stats.Add(Stats(shot.file, camera, dungeon.transform));
                if (conceptFolder != null && Concepts.TryGetValue(shot.file, out var concept))
                {
                    Compare(texture, beforeFolder != null ? Path.Combine(beforeFolder, shot.file + ".png") : null,
                        Path.Combine(conceptFolder, concept), Path.Combine(folder, shot.file + "-side-by-side.png"));
                }

                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(actors);
                written++;
            }

            foreach (var shot in BossShots)
            {
                if (!Wanted(only, shot.file, "boss")) continue;
                dungeon.Hall.Hide();
                dungeon.Rooms.Hide();
                dungeon.SetBiome(shot.biome, shot.floor, true);
                dungeon.Follow(HeroZ);
                var actors = PlaceBoss(world, cast, shot.boss());
                var hero = new Vector3(0, 0, HeroZ);
                var pose = new CameraPose(hero + rig.offset + new Vector3(0.2f, 1.3f, -1.8f), hero + rig.lookAhead + new Vector3(0, 0.9f, 1.0f), rig.baseFov + 4f);
                Object.DestroyImmediate(Capture(camera, pose, world, Path.Combine(folder, shot.file + ".png")));
                Object.DestroyImmediate(actors);
                written++;
            }

            if (stats.Count > 0) File.WriteAllLines(Path.Combine(folder, "stats.txt"), stats);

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
                Object.DestroyImmediate(Capture(camera, dungeon.Rooms.CameraPose, world, Path.Combine(folder, file + ".png")));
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
                    Object.DestroyImmediate(Capture(camera, dungeon.Hall.HallPose, world, Path.Combine(folder, "hall.png")));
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
                    Object.DestroyImmediate(Capture(camera, dungeon.Hall.PickerPose, world, Path.Combine(folder, "hall-picker.png")));
                    foreach (var child in children) Object.DestroyImmediate(child);
                    written++;
                }

                Object.DestroyImmediate(heir.gameObject);
                dungeon.Hall.Hide();
            }

            Debug.Log($"World gallery: {written} images in {folder}");
        }

        internal static Camera CreateCamera()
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

        internal static void CreateKeyLight()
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

        /// <summary>A hero and a boss at the distance the boss fight uses (bigger bosses stand further back).</summary>
        private static GameObject PlaceBoss(Transform world, CastBuilder cast, EnemyDefinition boss)
        {
            var root = new GameObject("Fighters").transform;
            root.SetParent(world, false);
            var hero = new GameObject("Hero").transform;
            hero.SetParent(root, false);
            hero.position = new Vector3(0, 0, HeroZ);
            cast.Knight(hero, CastBuilder.KnightColors.Hero, 1f);
            var enemy = new GameObject("Boss").transform;
            enemy.SetParent(root, false);
            var rig = cast.Enemy(enemy, boss);
            float scale = rig != null ? rig.transform.lossyScale.x : 1f;
            enemy.position = new Vector3(0, 0, HeroZ + 2.25f + Mathf.Max(0f, scale - 1f) * 1.1f);
            var bounds = new Bounds(enemy.position, Vector3.zero);
            foreach (var renderer in enemy.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
            Debug.Log($"World gallery: {boss.Name} stands {bounds.max.y:0.00} tall, {bounds.size.x:0.00} wide, at z {enemy.position.z - HeroZ:0.00} past the hero");
            return root.gameObject;
        }

        private static Texture2D Capture(Camera camera, CameraPose pose, Transform world, string path)
        {
            WorldAtmosphere.Current.Snap();
            foreach (var motion in Object.FindObjectsByType<WorldMotion>(FindObjectsSortMode.InstanceID)) motion.Sample(SampleTime);
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.InstanceID)) ps.Simulate(SampleTime, false, true, true);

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
            msaa.Release();
            resolved.Release();
            Object.DestroyImmediate(msaa);
            Object.DestroyImmediate(resolved);
            Debug.Log("World gallery: wrote " + path);
            return texture;
        }

        /// <summary>
        /// The frame cost of the corridor from this camera: live renderers under
        /// the dungeon, the ones in view, point lights, and an estimate of draw
        /// calls (one per visible renderer, plus one forward-add pass per pixel
        /// light reaching a toon renderer, at most pixelLightCount - 1 of them;
        /// instanced renderers sharing mesh and material count once). Unity's
        /// own frame counters stay at zero in batch mode, hence the estimate.
        /// </summary>
        private static string Stats(string file, Camera camera, Transform dungeon)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            var renderers = dungeon.GetComponentsInChildren<Renderer>(false);
            var lights = new List<Light>();
            foreach (var light in dungeon.GetComponentsInChildren<Light>(false))
            {
                if (light.enabled && light.type == LightType.Point) lights.Add(light);
            }

            int total = 0, visible = 0, estimate = 0, particles = 0;
            int extraPasses = Mathf.Max(0, QualitySettings.pixelLightCount - 1);
            // Instanced renderers sharing a mesh and material draw as one call per pass.
            var groups = new Dictionary<(Mesh, Material), int>();
            foreach (var renderer in renderers)
            {
                if (!renderer.enabled) continue;
                total++;
                if (renderer is ParticleSystemRenderer) particles++;
                if (!GeometryUtility.TestPlanesAABB(planes, renderer.bounds)) continue;
                visible++;
                var material = renderer.sharedMaterial;
                int touching = 0;
                if (material != null && material.shader != null && material.shader.name.Contains("Toon"))
                {
                    foreach (var light in lights)
                    {
                        if (renderer.bounds.SqrDistance(light.transform.position) < light.range * light.range) touching++;
                    }
                }

                int passes = 1 + Mathf.Min(extraPasses, touching);
                var filter = renderer.GetComponent<MeshFilter>();
                if (material != null && material.enableInstancing && filter != null && filter.sharedMesh != null)
                {
                    var key = (filter.sharedMesh, material);
                    groups[key] = groups.TryGetValue(key, out int seen) ? Mathf.Max(seen, passes) : passes;
                    continue;
                }

                estimate += passes;
            }

            foreach (var passes in groups.Values) estimate += passes;

            int lightsInView = 0;
            foreach (var light in lights)
            {
                if (GeometryUtility.TestPlanesAABB(planes, new Bounds(light.transform.position, Vector3.one * light.range))) lightsInView++;
            }

            string line = $"{file}: renderers {total} (particles {particles}), in view {visible}, point lights {lights.Count} ({lightsInView} reaching the view), " +
                          $"draw calls ~{estimate} (instanced groups counted once per pass)";
            Debug.Log("World gallery stats: " + line);
            return line;
        }

        /// <summary>Writes before | after | concept side by side, each scaled to the render size.</summary>
        private static void Compare(Texture2D after, string beforePath, string conceptPath, string path)
        {
            var panels = new List<Texture2D>();
            var loaded = new List<Texture2D>();
            var before = beforePath != null ? Load(beforePath) : null;
            if (before != null)
            {
                panels.Add(before);
                loaded.Add(before);
            }

            panels.Add(after);
            var concept = Load(conceptPath);
            if (concept != null)
            {
                panels.Add(concept);
                loaded.Add(concept);
            }

            const int gap = 12;
            var sheet = new Texture2D(Width * panels.Count + gap * (panels.Count - 1), Height, TextureFormat.RGB24, false);
            var fill = new Color32[sheet.width * sheet.height];
            for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(16, 12, 22, 255);
            sheet.SetPixels32(fill);
            for (int i = 0; i < panels.Count; i++)
            {
                var scaled = Scale(panels[i]);
                sheet.SetPixels(i * (Width + gap), 0, Width, Height, scaled.GetPixels());
                if (scaled != panels[i]) Object.DestroyImmediate(scaled);
            }

            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            foreach (var texture in loaded) Object.DestroyImmediate(texture);
            Debug.Log("World gallery: wrote " + path);
        }

        private static Texture2D Load(string path)
        {
            if (path == null || !File.Exists(path)) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            return texture.LoadImage(File.ReadAllBytes(path)) ? texture : null;
        }

        private static Texture2D Scale(Texture2D source)
        {
            if (source.width == Width && source.height == Height) return source;
            var target = RenderTexture.GetTemporary(Width, Height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, target);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var scaled = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            scaled.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            scaled.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            return scaled;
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
                case MinigameId.SkullCups: return BiomeId.Crypt;
                case MinigameId.DartHall: return BiomeId.ShadowCourt;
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

        private static string ReadArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }

            return null;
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
