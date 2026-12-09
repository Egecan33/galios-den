using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using GaliosDen.Core.Lineage;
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
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Renders Gatekeeper Galio to PNGs in <c>unity/Gallery/</c> so his look
    /// can be judged without playing: a turnaround, the three phase looks,
    /// a strip of key poses from every clip, his head close up, a servant
    /// wearing his mark, the fight camera in the Crypt with a hero, and the
    /// Hall's den, whose entrance is his face. Ends with a cost line
    /// (renderers, vertices, microseconds and bytes allocated per frame).
    /// Needs a graphics device (batch mode without -nographics):
    /// <c>Unity -batchmode -quit -projectPath unity -executeMethod GaliosDen.Editor.GalioGallery.Run</c>,
    /// optionally with <c>-galioOnly turn,clips</c> (turn, phases, clips, head, servant, perf, fight, hall, compare),
    /// <c>-galioOut concept/after</c> to write into a folder under <c>unity/Gallery/</c>, and
    /// <c>-galioCompare concept/before</c> with <c>-galioConcept /path/to/concept-art</c> to lay the shots
    /// beside the earlier ones and the concept sheets (the concept files are only read).
    /// The hall job also shoots the menu camera at 1080x1920 and 1080x2340 with the heir in place, clean and
    /// with the menu's header and bottom zone drawn over it.
    /// </summary>
    public static class GalioGallery
    {
        private const string ArtPath = "Assets/GaliosDen/Resources/GameArt.asset";
        private const int Supersample = 2;
        private const float Step = 1f / 60f;
        private const float HeroZ = 47f;

        private static readonly Color Background = Palette.Hex(0x1E1630);

        private static string _outDir;
        private static Camera _camera;
        private static Light _moon;
        private static CastBuilder _cast;
        private static GameArt _art;
        private static Transform _stage;
        private static HashSet<string> _only;

        [MenuItem("Galio's Den/Render Galio Gallery")]
        public static void Run()
        {
            try
            {
                _only = ReadFilter();
                var gallery = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery"));
                _outDir = Path.GetFullPath(Path.Combine(gallery, Arg("-galioOut") ?? "."));
                Directory.CreateDirectory(_outDir);
                _art = AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath);
                if (_art == null) throw new InvalidOperationException("GameArt not found at " + ArtPath);

                Studio();
                if (Wanted("turn")) Turnaround();
                if (Wanted("phases")) Phases();
                if (Wanted("clips")) Clips();
                if (Wanted("head")) Head();
                if (Wanted("servant")) Servant();
                if (Wanted("perf")) Perf();
                if (Wanted("fight") || Wanted("hall")) World();
                if (Wanted("compare") && Arg("-galioCompare") != null) Compare(Path.GetFullPath(Path.Combine(gallery, Arg("-galioCompare"))), Arg("-galioConcept"));
                Debug.Log("[GalioGallery] done: " + _outDir);
            }
            catch (Exception e)
            {
                Debug.LogError("[GalioGallery] failed: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // ---------- Studio ----------

        private static void Studio()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var kit = new ModelKit(_art);
            _cast = new CastBuilder(kit);
            QualitySettings.pixelLightCount = 4;
            QualitySettings.shadows = ShadowQuality.Disable;
            _moon = new GameObject("Moonlight").AddComponent<Light>();
            _moon.type = LightType.Directional;
            _moon.shadows = LightShadows.None;
            _moon.renderMode = LightRenderMode.ForcePixel;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.22f, 0.32f);
            RenderSettings.fog = false;

            var torch = new GameObject("Torch").AddComponent<Light>();
            torch.type = LightType.Point;
            torch.color = Palette.Torch;
            torch.intensity = 0.9f;
            torch.range = 12f;
            torch.renderMode = LightRenderMode.ForcePixel;
            torch.transform.position = new Vector3(-3.4f, 3.6f, -2.4f);

            var floor = kit.Can(null, new Vector3(0, -0.05f, 0), new Vector3(60f, 0.05f, 60f), Palette.StoneDark);
            floor.name = "Floor";

            _camera = new GameObject("GalleryCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Background;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 80f;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.enabled = false;

            _stage = new GameObject("Stage").transform;
            var theme = BiomeThemes.For(BiomeId.Crypt, 1);
            _moon.color = theme.Key;
            _moon.intensity = Mathf.Max(0.75f, theme.KeyIntensity);
            _moon.transform.rotation = Quaternion.Euler(theme.KeyEuler);
            Shader.SetGlobalColor("_GD_AmbientTop", theme.AmbientTop);
            Shader.SetGlobalColor("_GD_AmbientBottom", theme.AmbientBottom);
            Shader.SetGlobalColor("_GD_RimColor", theme.Rim);
        }

        private static void ClearStage()
        {
            for (int i = _stage.childCount - 1; i >= 0; i--) Object.DestroyImmediate(_stage.GetChild(i).gameObject);
        }

        /// <summary>Builds Galio through the game's door (the catalogue entry) and lets him breathe for a moment.</summary>
        private static GalioModel Spawn(int phase = 1, float settle = 1.4f, Transform parent = null)
        {
            var holder = new GameObject("Galio").transform;
            holder.SetParent(parent != null ? parent : _stage, false);
            var rig = _cast.Enemy(holder, EnemyCatalog.Galio);
            var model = GalioModel.Of(rig);
            if (model == null) throw new InvalidOperationException("The Gatekeeper was not built as a GalioModel.");
            model.Viewer = _camera;
            model.SetPhase(phase);
            Settle(holder, settle);
            return model;
        }

        /// <summary>Steps rigs, Galio and hero extras under <paramref name="root"/>, as the frame loop would.</summary>
        private static void Settle(Transform root, float seconds)
        {
            var rigs = root.GetComponentsInChildren<CharacterRig>(true);
            var galios = root.GetComponentsInChildren<GalioModel>(true);
            var heroes = root.GetComponentsInChildren<HeroModel>(true);
            var lives = root.GetComponentsInChildren<EnemyLife>(true);
            for (float t = 0; t < seconds - 1e-4f; t += Step)
            {
                foreach (var r in rigs) r.Tick(Step);
                foreach (var g in galios) g.Tick(Step);
                foreach (var h in heroes) h.Tick(Step);
                foreach (var l in lives) l.Tick(Step);
            }
        }

        // ---------- Framing ----------

        private static Bounds Measure(Transform root)
        {
            bool any = false;
            var bounds = new Bounds(root.position + Vector3.up, Vector3.one * 0.5f);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                string n = r.name;
                if (!r.enabled || n == "BlobShadow" || n == "Light" || n == "Pieces" || n == "Orbit" || n == "Chains" || r is ParticleSystemRenderer) continue;
                if (!any)
                {
                    bounds = r.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            return bounds;
        }

        /// <summary>Points the camera along <paramref name="dir"/> (from the target) so the bounds fill the cell.</summary>
        private static void Frame(Bounds b, Vector3 dir, float aspect, float margin = 1.1f)
        {
            _camera.fieldOfView = 30f;
            float half = Mathf.Max(b.extents.y, Mathf.Max(b.extents.x, b.extents.z) / aspect) * margin + 0.05f;
            float distance = half / Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) + Mathf.Max(b.extents.x, b.extents.z);
            _camera.transform.position = b.center + dir.normalized * distance;
            _camera.transform.LookAt(b.center);
        }

        // ---------- Sheets ----------

        private static readonly Vector3 Front = new Vector3(0.05f, 0.16f, -1f);
        private static readonly Vector3 ThreeQuarter = new Vector3(0.7f, 0.24f, -0.72f);

        /// <summary>Front, three-quarter, side, three-quarter back and back, phase 1.</summary>
        private static void Turnaround()
        {
            var sheet = new Sheet(5, 1, 360, 480);
            ClearStage();
            var galio = Spawn();
            var b = Measure(galio.transform);
            var dirs = new[]
            {
                Front, new Vector3(-0.72f, 0.24f, -0.7f), new Vector3(1f, 0.16f, -0.04f), new Vector3(0.7f, 0.28f, 0.72f), new Vector3(-0.08f, 0.22f, 1f),
            };
            for (int i = 0; i < dirs.Length; i++)
            {
                Frame(b, dirs[i], sheet.Aspect);
                sheet.Put(i, 0, Shoot(sheet));
            }

            sheet.Save("galio_turnaround.png");
        }

        /// <summary>The three phases, three-quarter (top) and front (bottom), at one scale.</summary>
        private static void Phases()
        {
            var sheet = new Sheet(3, 2, 420, 520);
            ClearStage();
            var reference = Spawn(2);
            var b = Measure(reference.transform);
            b.Expand(new Vector3(0.4f, 0.3f, 0f));
            for (int phase = 1; phase <= 3; phase++)
            {
                ClearStage();
                Spawn(phase, 2.2f);
                Frame(b, ThreeQuarter, sheet.Aspect, 1.02f);
                sheet.Put(phase - 1, 0, Shoot(sheet));
                Frame(b, Front, sheet.Aspect, 1.02f);
                sheet.Put(phase - 1, 1, Shoot(sheet));
            }

            sheet.Save("galio_phases.png");
        }

        private delegate float Clip(GalioModel model);

        /// <summary>
        /// Key poses, left to right, top to bottom: intro crouch, intro roar,
        /// roar, strike wind-up, strike, heavy raised, heavy slam, charge
        /// gathering, charge release, sweep wind-up, sweep, hit, stagger,
        /// phase 2 burst, phase 3 burst, death mid-fall, death on one knee.
        /// </summary>
        private static void Clips()
        {
            var poses = new List<(string name, int phase, Clip clip, float at, bool impact)>
            {
                ("intro-crouch", 1, m => m.Intro(), 0.08f, false),
                ("intro-roar", 1, m => m.Intro(), 0.0f, true),
                ("roar", 2, m => m.Roar(), 0.0f, true),
                ("strike-windup", 1, m => m.Strike(), 0.36f, false),
                ("strike", 1, m => m.Strike(), 0.03f, true),
                ("heavy-raised", 1, m => m.Heavy(), 0.4f, false),
                ("heavy-slam", 1, m => m.Heavy(), 0.04f, true),
                ("charge-gather", 2, m => m.Charge(), 0.6f, false),
                ("charge-release", 2, m => m.Charge(), 0.04f, true),
                ("sweep-windup", 2, m => m.Sweep(), 0.36f, false),
                ("sweep", 2, m => m.Sweep(), 0.04f, true),
                ("hit", 1, m => m.Hit(true), 0.1f, false),
                ("stagger", 1, m => m.Stagger(), 0.38f, false),
                ("phase2", 1, m => m.PhaseShift(2), 0.12f, true),
                ("phase3", 2, m => m.PhaseShift(3), 0.12f, true),
                ("death-fall", 2, m => m.Death(), 0.42f, false),
                ("death-kneel", 2, m => m.Death(), 1.0f, false),
            };

            ClearStage();
            var reference = Spawn(2);
            var b = Measure(reference.transform);
            b.Expand(new Vector3(0.6f, 0.4f, 0f));
            var sheet = new Sheet(6, 3, 300, 380);
            var log = new StringBuilder("[GalioGallery] clips:");
            for (int i = 0; i < poses.Count; i++)
            {
                var p = poses[i];
                ClearStage();
                var galio = Spawn(p.phase, 0.8f);
                float length = p.clip(galio);
                float t = p.impact ? galio.Impact + p.at : p.at * length;
                Settle(galio.transform.parent, Mathf.Min(t, length + 0.5f));
                Frame(b, ThreeQuarter, sheet.Aspect, 1.0f);
                sheet.Put(i % 6, i / 6, Shoot(sheet));
                log.Append(' ').Append(p.name).Append('=').Append(length.ToString("F2")).Append('/').Append(galio.Impact.ToString("F2"));
            }

            sheet.Save("galio_clips.png");
            Debug.Log(log.ToString());
        }

        /// <summary>His face close up, front and three-quarter, in phases 1 and 3.</summary>
        private static void Head()
        {
            var sheet = new Sheet(4, 1, 360, 360);
            for (int phase = 1; phase <= 3; phase += 2)
            {
                ClearStage();
                var galio = Spawn(phase);
                var head = galio.Rig.head;
                var b = new Bounds(head.TransformPoint(new Vector3(0, 0.12f, -0.05f)), Vector3.one * 1.6f);
                int col = phase == 1 ? 0 : 2;
                Frame(b, new Vector3(0.02f, 0.1f, -1f), sheet.Aspect, 0.8f);
                sheet.Put(col, 0, Shoot(sheet));
                Frame(b, new Vector3(0.75f, 0.2f, -0.66f), sheet.Aspect, 0.8f);
                sheet.Put(col + 1, 0, Shoot(sheet));
            }

            sheet.Save("galio_head.png");
        }

        /// <summary>A servant of Galio with his mark, front and three-quarter.</summary>
        private static void Servant()
        {
            var sheet = new Sheet(2, 1, 320, 420);
            ClearStage();
            var holder = new GameObject("Servant").transform;
            holder.SetParent(_stage, false);
            _cast.Enemy(holder, EnemyCatalog.Servant);
            Settle(holder, 1f);
            var b = Measure(holder);
            Frame(b, Front, sheet.Aspect);
            sheet.Put(0, 0, Shoot(sheet));
            Frame(b, ThreeQuarter, sheet.Aspect);
            sheet.Put(1, 0, Shoot(sheet));
            sheet.Save("galio_servant.png");
        }

        /// <summary>Renderer and vertex counts, and the per-frame cost of his rig, clips and light.</summary>
        private static void Perf()
        {
            ClearStage();
            var watch = Stopwatch.StartNew();
            var galio = Spawn(1, 0.5f);
            watch.Stop();
            double buildMs = watch.Elapsed.TotalMilliseconds;
            var rig = galio.Rig;
            int renderers = rig.GetComponentsInChildren<Renderer>(true).Length;
            int vertices = 0;
            int triangles = 0;
            foreach (var filter in rig.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                vertices += filter.sharedMesh.vertexCount;
                triangles += (int)filter.sharedMesh.GetIndexCount(0) / 3;
            }

            const float dt = 1f / 120f;
            const int frames = 3600;
            for (int i = 0; i < 240; i++)
            {
                rig.Tick(dt);
                galio.Tick(dt);
            }

            Clip[] cycle = { m => m.Strike(), m => m.Heavy(), m => m.Charge(), m => m.Sweep(), m => m.Hit(false), m => m.Roar(), m => m.Stagger() };
            long before = GC.GetAllocatedBytesForCurrentThread();
            watch.Restart();
            int next = 0;
            for (int i = 0; i < frames; i++)
            {
                if (i == 1200) galio.PhaseShift(2);
                if (i == 2400) galio.PhaseShift(3);
                if (!galio.Busy) cycle[next++ % cycle.Length](galio);
                if (i % 90 == 45) rig.windup = 1f;
                if (i % 90 == 80) rig.windup = 0f;
                rig.Tick(dt);
                galio.Tick(dt);
            }

            watch.Stop();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            double micro = watch.Elapsed.TotalMilliseconds * 1000.0 / frames;
            var line = new StringBuilder();
            line.Append("galio: ").Append(renderers).Append(" renderers, ").Append(vertices).Append(" verts, ")
                .Append(triangles).Append(" tris, build ").Append(buildMs.ToString("F1")).Append(" ms, ")
                .Append(micro.ToString("F1")).Append(" us/frame (rig + model, clips cycling, phases 1-3), ")
                .Append(allocated).Append(" B alloc over ").Append(frames).Append(" frames, loose pieces now ")
                .Append(galio.LoosePieces).Append(", orbiting ").Append(galio.Orbiting).Append('\n');
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
            {
                var f = r.GetComponent<MeshFilter>();
                line.Append("  ").Append(r.transform.parent == rig.transform ? r.name : r.transform.parent.name + "/" + r.name)
                    .Append(": ").Append(f != null && f.sharedMesh != null ? f.sharedMesh.vertexCount : 0).Append(" verts\n");
            }

            Debug.Log("[GalioGallery] perf: " + line);
            File.WriteAllText(Path.Combine(_outDir, "galio_perf.txt"), line.ToString());
        }

        // ---------- In the world ----------

        /// <summary>The Crypt from the boss fight camera (phases 1 and 3, and the slam), then the Hall and its den.</summary>
        private static void World()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            QualitySettings.pixelLightCount = 4;
            QualitySettings.shadows = ShadowQuality.Disable;
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            _camera = go.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 60f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            var cameraRig = go.AddComponent<CameraRig>();
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.78f, 0.74f, 0.95f);
            moon.intensity = 0.85f;
            moon.shadows = LightShadows.None;
            moon.renderMode = LightRenderMode.ForcePixel;
            moon.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.22f, 0.32f);
            RenderSettings.skybox = null;

            var world = new GameObject("World").transform;
            var fxRoot = new GameObject("Fx").transform;
            fxRoot.SetParent(world, false);
            var fx = new FxFactory(_art, fxRoot);
            var kit = new ModelKit(_art);
            _cast = new CastBuilder(kit);
            var dungeon = new GameObject("Dungeon").AddComponent<DungeonView>();
            dungeon.transform.SetParent(world, false);
            dungeon.Initialise(kit, fx);
            _stage = world;

            if (Wanted("fight"))
            {
                dungeon.Hall.Hide();
                dungeon.Rooms.Hide();
                dungeon.SetBiome(BiomeId.Crypt, 1, true);
                dungeon.Follow(HeroZ);
                var hero = new Vector3(0, 0, HeroZ);
                var pose = new CameraPose(hero + cameraRig.offset + new Vector3(0.2f, 1.3f, -1.8f), hero + cameraRig.lookAhead + new Vector3(0, 0.9f, 1.0f), cameraRig.baseFov + 4f);
                var shots = new (string file, int phase, Clip clip, float at)[]
                {
                    ("galio_fight_p1.png", 1, null, 0f),
                    ("galio_fight_p3.png", 3, null, 0f),
                    ("galio_fight_heavy.png", 2, m => m.Heavy(), -0.12f),
                };
                foreach (var shot in shots)
                {
                    var root = new GameObject("Fighters").transform;
                    root.SetParent(world, false);
                    // The rig keeps the place it was built at, so the hero is built under a holder at the hero's spot.
                    var heroAt = new GameObject("Hero").transform;
                    heroAt.SetParent(root, false);
                    heroAt.position = hero;
                    var heroModel = _cast.Heroes.Build(heroAt, HeroSpec.Default);
                    heroModel.Viewer = _camera;
                    var mover = new GameObject("EnemyMover").transform;
                    mover.SetParent(root, false);
                    var galio = Spawn(shot.phase, 0.2f, mover);
                    galio.Viewer = _camera;
                    float scale = galio.transform.lossyScale.x;
                    mover.position = hero + new Vector3(0, 0, 2.25f + Mathf.Max(0f, scale - 1f) * 1.1f);
                    Settle(root, 1.4f);
                    if (shot.clip != null)
                    {
                        shot.clip(galio);
                        Settle(root, galio.Impact + shot.at);
                    }

                    Capture(pose, Path.Combine(_outDir, shot.file));
                    Object.DestroyImmediate(root.gameObject);
                }
            }

            if (Wanted("hall"))
            {
                dungeon.Rooms.Hide();
                dungeon.Hall.Show();
                Capture(dungeon.Hall.HallPose, Path.Combine(_outDir, "galio_hall.png"));
                var hall = dungeon.Hall.transform;
                var den = dungeon.Hall.DenPose;
                Capture(den, Path.Combine(_outDir, "galio_hall_den.png"));

                // The menu camera (GameDirector.MenuPose) with the heir at his spot, as the Hall screen shows it.
                var heir = new GameObject("Heir").transform;
                heir.SetParent(hall, false);
                heir.SetPositionAndRotation(dungeon.Hall.HeirSpot.position, dungeon.Hall.HeirSpot.rotation);
                var heirModel = _cast.Heroes.Build(heir, HeroSpec.Default);
                heirModel.Viewer = _camera;
                Settle(heir, 1f);
                var menu = new CameraPose(hall.TransformPoint(new Vector3(0.7f, 0.9f, -5.9f)), hall.TransformPoint(new Vector3(0.45f, 0.36f, 0.7f)), 56f);
                foreach (int tall in new[] { 1920, 2340 })
                {
                    string name = "galio_hall_menu_" + tall;
                    Capture(menu, Path.Combine(_outDir, name + ".png"), 1080, tall, false);
                    Capture(menu, Path.Combine(_outDir, name + "_ui.png"), 1080, tall, true);
                }

                Object.DestroyImmediate(heir.gameObject);
                dungeon.Hall.Hide();
            }
        }

        /// <summary>
        /// Renders <paramref name="pose"/> to a PNG. With <paramref name="menu"/> the Hall screen's chrome is
        /// drawn over it at its real size (the canvas matches width on tall screens: a 300-unit header, a
        /// 654-unit bottom zone of tab bar and heir card), with a line at the top fifth.
        /// </summary>
        private static void Capture(CameraPose pose, string path, int width = 720, int height = 1280, bool menu = false)
        {
            const float sample = 3.7f;
            WorldAtmosphere.Current.Snap();
            foreach (var motion in Object.FindObjectsByType<WorldMotion>(FindObjectsSortMode.InstanceID)) motion.Sample(sample);
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.InstanceID)) ps.Simulate(sample, false, true, true);
            foreach (var galio in Object.FindObjectsByType<GalioModel>(FindObjectsSortMode.InstanceID))
            {
                galio.Viewer = _camera;
                galio.Tick(Step);
            }

            _camera.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            _camera.fieldOfView = pose.Fov;
            _camera.aspect = width / (float)height;
            foreach (var galio in Object.FindObjectsByType<GalioModel>(FindObjectsSortMode.InstanceID)) galio.Tick(Step);
            var msaa = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var resolved = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            _camera.targetTexture = msaa;
            _camera.Render();
            _camera.targetTexture = null;
            Graphics.Blit(msaa, resolved);
            var previous = RenderTexture.active;
            RenderTexture.active = resolved;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            if (menu) MenuChrome(texture);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            msaa.Release();
            resolved.Release();
            Object.DestroyImmediate(msaa);
            Object.DestroyImmediate(resolved);
            Debug.Log("[GalioGallery] wrote " + path);
        }

        /// <summary>Shades the header and the bottom zone and marks the top fifth, in pixels of a 1080-wide canvas.</summary>
        private static void MenuChrome(Texture2D texture)
        {
            int w = texture.width;
            int h = texture.height;
            float unit = w / 1080f;
            int header = Mathf.RoundToInt(300f * unit);
            int bottom = Mathf.RoundToInt(654f * unit);
            int fifth = Mathf.RoundToInt(h * 0.2f);
            var pixels = texture.GetPixels32();
            var shade = new Color32(8, 6, 14, 255);
            for (int y = 0; y < h; y++)
            {
                // Rows count up from the bottom of the image.
                int fromTop = h - 1 - y;
                bool chrome = fromTop < header || y < bottom;
                bool line = Mathf.Abs(fromTop - fifth) <= 1;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (line && (x / 12) % 2 == 0) pixels[i] = new Color32(116, 234, 229, 255);
                    else if (chrome) pixels[i] = Color32.Lerp(pixels[i], shade, 0.62f);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
        }

        // ---------- Before and after ----------

        /// <summary>
        /// Lays each shot beside the same shot in <paramref name="beforeDir"/>, and the main shots beside the
        /// concept sheets, at one height: compare_*.png in the output folder.
        /// </summary>
        private static void Compare(string beforeDir, string conceptDir)
        {
            var shots = new[]
            {
                "galio_turnaround.png", "galio_phases.png", "galio_clips.png", "galio_head.png", "galio_fight_p1.png",
                "galio_fight_p3.png", "galio_fight_heavy.png", "galio_hall.png", "galio_hall_den.png",
                "galio_hall_menu_1920_ui.png", "galio_hall_menu_2340_ui.png",
            };
            foreach (var shot in shots)
            {
                var before = Path.Combine(beforeDir, shot);
                var after = Path.Combine(_outDir, shot);
                if (!File.Exists(after)) continue;
                var row = File.Exists(before) ? new[] { before, after } : new[] { after };
                SideBySide(row, "compare_" + shot, 900);
            }

            if (string.IsNullOrEmpty(conceptDir) || !Directory.Exists(conceptDir)) return;
            var pairs = new[]
            {
                ("01-hall-key-art.png", "galio_hall_menu_1920.png"),
                ("02-galio-turnaround.png", "galio_turnaround.png"),
                ("02-galio-phases.png", "galio_phases.png"),
                ("02-galio-action-poses.png", "galio_clips.png"),
            };
            foreach (var pair in pairs)
            {
                var concept = Path.Combine(conceptDir, pair.Item1);
                var after = Path.Combine(_outDir, pair.Item2);
                if (!File.Exists(concept) || !File.Exists(after)) continue;
                SideBySide(new[] { concept, after }, "concept_vs_" + pair.Item2, 900);
            }
        }

        /// <summary>Loads PNGs (reading only), scales each to <paramref name="height"/> and writes them in a row.</summary>
        private static void SideBySide(string[] paths, string name, int height)
        {
            const int gap = 12;
            var images = new Texture2D[paths.Length];
            var widths = new int[paths.Length];
            int total = gap;
            for (int i = 0; i < paths.Length; i++)
            {
                images[i] = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                images[i].LoadImage(File.ReadAllBytes(paths[i]));
                widths[i] = Mathf.RoundToInt(images[i].width * (height / (float)images[i].height));
                total += widths[i] + gap;
            }

            var sheet = new Texture2D(total, height + gap * 2, TextureFormat.RGBA32, false);
            var pixels = new Color32[sheet.width * sheet.height];
            var edge = new Color32(10, 8, 16, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = edge;
            int x0 = gap;
            for (int i = 0; i < images.Length; i++)
            {
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < widths[i]; x++)
                    {
                        pixels[(y + gap) * sheet.width + x0 + x] = images[i].GetPixelBilinear((x + 0.5f) / widths[i], (y + 0.5f) / height);
                    }
                }

                x0 += widths[i] + gap;
                Object.DestroyImmediate(images[i]);
            }

            sheet.SetPixels32(pixels);
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(_outDir, name), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Debug.Log("[GalioGallery] wrote " + name);
        }

        // ---------- Rendering ----------

        private static HashSet<string> ReadFilter()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-galioOnly") return new HashSet<string>(args[i + 1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            }

            return null;
        }

        private static bool Wanted(string name) => _only == null || _only.Contains(name);

        private static string Arg(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == flag) return args[i + 1];
            }

            return null;
        }

        /// <summary>Renders the camera at twice the cell size and box-filters it down, for clean edges.</summary>
        private static Color32[] Shoot(Sheet sheet)
        {
            foreach (var galio in _stage.GetComponentsInChildren<GalioModel>()) galio.Tick(1e-4f);
            int w = sheet.CellWidth * Supersample;
            int h = sheet.CellHeight * Supersample;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            _camera.aspect = (float)w / h;
            _camera.targetTexture = rt;
            _camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            _camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);

            var src = tex.GetPixels32();
            Object.DestroyImmediate(tex);
            var dst = new Color32[sheet.CellWidth * sheet.CellHeight];
            for (int y = 0; y < sheet.CellHeight; y++)
            {
                for (int x = 0; x < sheet.CellWidth; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int sy = 0; sy < Supersample; sy++)
                    {
                        for (int sx = 0; sx < Supersample; sx++)
                        {
                            var c = src[(y * Supersample + sy) * w + x * Supersample + sx];
                            r += c.r;
                            g += c.g;
                            b += c.b;
                        }
                    }

                    const int n = Supersample * Supersample;
                    dst[y * sheet.CellWidth + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                }
            }

            return dst;
        }

        /// <summary>A grid of equal cells written to one PNG; row 0 is the top row.</summary>
        private sealed class Sheet
        {
            private const int Gap = 4;
            private readonly Color32[] _pixels;
            private readonly int _width;
            private readonly int _height;

            public Sheet(int cols, int rows, int cellWidth, int cellHeight)
            {
                CellWidth = cellWidth;
                CellHeight = cellHeight;
                _width = cols * cellWidth + (cols + 1) * Gap;
                _height = rows * cellHeight + (rows + 1) * Gap;
                _pixels = new Color32[_width * _height];
                var edge = new Color32(10, 8, 16, 255);
                for (int i = 0; i < _pixels.Length; i++) _pixels[i] = edge;
            }

            public int CellWidth { get; }

            public int CellHeight { get; }

            public float Aspect => (float)CellWidth / CellHeight;

            public void Put(int col, int row, Color32[] cell)
            {
                int x0 = Gap + col * (CellWidth + Gap);
                int y0 = _height - (Gap + (row + 1) * (CellHeight + Gap)) + Gap;
                for (int y = 0; y < CellHeight; y++)
                {
                    Array.Copy(cell, y * CellWidth, _pixels, (y0 + y) * _width + x0, CellWidth);
                }
            }

            public void Save(string name)
            {
                var tex = new Texture2D(_width, _height, TextureFormat.RGBA32, false);
                tex.SetPixels32(_pixels);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(_outDir, name), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Debug.Log("[GalioGallery] wrote " + name);
            }
        }
    }
}
