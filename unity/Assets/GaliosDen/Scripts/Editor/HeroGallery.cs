using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Renders the hero models to PNG contact sheets in <c>unity/Gallery/</c>
    /// so they can be judged without playing: every class front, back and
    /// from the fight camera, every gene on a knight, random heirs and looks,
    /// a family, the combat poses, and the fight-camera framing. Also times
    /// the per-frame animation cost and checks it allocates nothing.
    /// Run: <c>Unity -batchmode -quit -projectPath unity -executeMethod GaliosDen.Editor.HeroGallery.Run</c>
    /// </summary>
    public static class HeroGallery
    {
        private const string ArtPath = "Assets/GaliosDen/Resources/GameArt.asset";
        private const int Supersample = 2;
        private const float SettleSeconds = 1.2f;
        private const float Step = 1f / 60f;

        private static readonly Color Background = Palette.Hex(0x1E1630);

        /// <summary>Camera placements around a hero standing at the origin facing +Z.</summary>
        private enum View
        {
            Front,
            Back,
            Fight,
            Side,
        }

        private static string _outDir;
        private static Camera _camera;
        private static HeroModelFactory _factory;
        private static Transform _stage;

        [MenuItem("Galio's Den/Render Hero Gallery")]
        public static void Run()
        {
            try
            {
                Setup();
                Classes();
                Portraits();
                Genes();
                Heirs();
                Looks();
                Family();
                Poses();
                Fight();
                Benchmark();
                Debug.Log("[HeroGallery] done: " + _outDir);
            }
            catch (Exception e)
            {
                Debug.LogError("[HeroGallery] failed: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // ---------- Scene ----------

        private static void Setup()
        {
            _outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery"));
            Directory.CreateDirectory(_outDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var art = AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath);
            if (art == null) throw new InvalidOperationException("GameArt not found at " + ArtPath);
            var kit = new ModelKit(art);
            _factory = new HeroModelFactory(kit);

            QualitySettings.pixelLightCount = 4;
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.78f, 0.74f, 0.95f);
            moon.intensity = 0.85f;
            moon.shadows = LightShadows.None;
            moon.renderMode = LightRenderMode.ForcePixel;
            moon.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.22f, 0.32f);
            RenderSettings.fog = false;

            var torch = new GameObject("Torch").AddComponent<Light>();
            torch.type = LightType.Point;
            torch.color = Palette.Torch;
            torch.intensity = 1.1f;
            torch.range = 7f;
            torch.renderMode = LightRenderMode.ForcePixel;
            torch.transform.position = new Vector3(-2.2f, 2.4f, 1.6f);

            var floor = kit.Can(null, new Vector3(0, -0.05f, 0), new Vector3(60f, 0.05f, 60f), Palette.StoneDark);
            floor.name = "Floor";

            _camera = new GameObject("GalleryCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Background;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 60f;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.enabled = false;

            _stage = new GameObject("Stage").transform;
        }

        private static HeroModel Hero(HeroClassId heroClass, IReadOnlyList<GeneId> genes, Look look, Look? parentLook = null, float settle = SettleSeconds)
        {
            ClearStage();
            var model = _factory.Build(_stage, heroClass, genes, look, parentLook);
            model.Viewer = _camera;
            Advance(model, settle);
            model.PrewarmEffects(1.5f);
            return model;
        }

        private static void ClearStage()
        {
            for (int i = _stage.childCount - 1; i >= 0; i--) Object.DestroyImmediate(_stage.GetChild(i).gameObject);
        }

        private static void Advance(HeroModel model, float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
            {
                model.Rig.Tick(Step);
                model.Tick(Step);
            }
        }

        private static void Aim(View view, float scale = 1f)
        {
            switch (view)
            {
                case View.Front:
                    _camera.fieldOfView = 30f;
                    _camera.transform.position = new Vector3(0.9f, 1.45f, 5.4f) * Mathf.Max(1f, scale);
                    _camera.transform.LookAt(new Vector3(0, 1.05f * scale, 0));
                    break;
                case View.Back:
                    _camera.fieldOfView = 30f;
                    _camera.transform.position = new Vector3(-0.9f, 1.6f, -5.4f) * Mathf.Max(1f, scale);
                    _camera.transform.LookAt(new Vector3(0, 1.05f * scale, 0));
                    break;
                case View.Side:
                    _camera.fieldOfView = 30f;
                    _camera.transform.position = new Vector3(4.6f, 1.5f, 2.6f) * Mathf.Max(1f, scale);
                    _camera.transform.LookAt(new Vector3(0, 1.05f * scale, 0.2f));
                    break;
                default:
                    // The game's fight camera, CameraRig defaults.
                    _camera.fieldOfView = 52f;
                    _camera.transform.position = new Vector3(0.7f, 3.1f, -4.9f);
                    _camera.transform.LookAt(new Vector3(0, 1.25f, 3.2f));
                    break;
            }
        }

        // ---------- Sheets ----------

        private static readonly HeroClassId[] AllClasses =
        {
            HeroClassId.Knight, HeroClassId.Duelist, HeroClassId.Brute, HeroClassId.Alchemist, HeroClassId.Bard,
        };

        private static void Classes()
        {
            var sheet = new Sheet(5, 3, 300, 400);
            for (int c = 0; c < AllClasses.Length; c++)
            {
                var look = HeroLooks.Default;
                look.crestColor = c;
                Hero(AllClasses[c], null, look);
                Aim(View.Front);
                sheet.Put(c, 0, Shoot(sheet));
                Aim(View.Back);
                sheet.Put(c, 1, Shoot(sheet));
                Aim(View.Side);
                sheet.Put(c, 2, Shoot(sheet));
            }

            sheet.Save("classes.png");
        }

        private static void Portraits()
        {
            for (int c = 0; c < AllClasses.Length; c++)
            {
                var sheet = new Sheet(2, 1, 600, 800);
                var look = new Look(c * 2 + 1, c + 1, c, c % 4, c, c * 3);
                Hero(AllClasses[c], null, look);
                Aim(View.Front);
                sheet.Put(0, 0, Shoot(sheet));
                Aim(View.Back);
                sheet.Put(1, 0, Shoot(sheet));
                sheet.Save("hero_" + AllClasses[c].ToString().ToLowerInvariant() + ".png");
            }
        }

        private static void Genes()
        {
            var genes = (GeneId[])Enum.GetValues(typeof(GeneId));
            var front = new Sheet(10, 5, 200, 270);
            var back = new Sheet(10, 5, 200, 270);
            var single = new GeneId[1];
            var order = new System.Text.StringBuilder();
            for (int i = 0; i < genes.Length; i++)
            {
                single[0] = genes[i];
                float scale = genes[i] == GeneId.Giant ? 1.3f : 1f;
                Hero(HeroClassId.Knight, single, HeroLooks.Default, new Look(4, 0, 1, 2, 1, 1));
                Aim(View.Front, scale);
                front.Put(i % 10, i / 10, Shoot(front));
                Aim(View.Back, scale);
                back.Put(i % 10, i / 10, Shoot(back));
                order.Append(i).Append('=').Append(genes[i]).Append(' ');
            }

            front.Save("genes_front.png");
            back.Save("genes_back.png");
            Debug.Log("[HeroGallery] gene order: " + order);
        }

        private static void Heirs()
        {
            Random.InitState(7);
            var genes = (GeneId[])Enum.GetValues(typeof(GeneId));
            var sheet = new Sheet(6, 4, 240, 320);
            var log = new System.Text.StringBuilder();
            for (int i = 0; i < 12; i++)
            {
                var heroClass = AllClasses[i % AllClasses.Length];
                int count = 2 + (i % 2);
                var picked = new List<GeneId>();
                while (picked.Count < count)
                {
                    var g = genes[Random.Range(0, genes.Length)];
                    if (!picked.Contains(g) && g != GeneId.Giant && g != GeneId.Tiny) picked.Add(g);
                }

                var look = RandomLook();
                Hero(heroClass, picked, look, RandomLook());
                int col = i % 6;
                int row = (i / 6) * 2;
                Aim(View.Front);
                sheet.Put(col, row, Shoot(sheet));
                Aim(View.Back);
                sheet.Put(col, row + 1, Shoot(sheet));
                log.Append(i).Append(": ").Append(heroClass).Append(' ').Append(string.Join("+", picked)).Append(" | ");
            }

            sheet.Save("heirs.png");
            Debug.Log("[HeroGallery] heirs: " + log);
        }

        private static void Looks()
        {
            Random.InitState(21);
            var sheet = new Sheet(6, 2, 240, 320);
            for (int i = 0; i < 12; i++)
            {
                Hero(AllClasses[i % AllClasses.Length], null, RandomLook());
                Aim(i % 2 == 0 ? View.Front : View.Side);
                sheet.Put(i % 6, i / 6, Shoot(sheet));
            }

            sheet.Save("looks.png");
        }

        /// <summary>A parent and three children: same crest, inherited colouring, one child haunted by the parent.</summary>
        private static void Family()
        {
            var parent = new Look(5, 1, (int)HairStyle.Long, (int)BeardStyle.Full, 2, 4);
            var children = new[]
            {
                new Look(5, 1, (int)HairStyle.Ponytail, (int)BeardStyle.None, 2, 4),
                new Look(4, 2, (int)HairStyle.Curly, (int)BeardStyle.Stubble, 1, 4),
                new Look(6, 1, (int)HairStyle.Braids, (int)BeardStyle.None, 2, 4),
            };
            var classes = new[] { HeroClassId.Knight, HeroClassId.Duelist, HeroClassId.Bard, HeroClassId.Brute };
            var genes = new[]
            {
                new GeneId[0],
                new[] { GeneId.Haunted },
                new[] { GeneId.EagleEye, GeneId.Lucky },
                new[] { GeneId.OldSoul },
            };

            var sheet = new Sheet(4, 2, 300, 400);
            for (int i = 0; i < 4; i++)
            {
                var look = i == 0 ? parent : children[i - 1];
                Hero(classes[i], genes[i], look, i == 0 ? (Look?)null : parent);
                Aim(View.Front);
                sheet.Put(i, 0, Shoot(sheet));
                Aim(View.Back);
                sheet.Put(i, 1, Shoot(sheet));
            }

            sheet.Save("family.png");
        }

        /// <summary>Every class through its combat clips, frozen at each clip's most telling moment.</summary>
        private static void Poses()
        {
            const int poses = 14;
            var sheet = new Sheet(poses, AllClasses.Length, 170, 210);
            for (int c = 0; c < AllClasses.Length; c++)
            {
                for (int p = 0; p < poses; p++)
                {
                    var model = Hero(AllClasses[c], null, HeroLooks.Default, null, 0.6f);
                    var rig = model.Rig;
                    var a = model.Actions;
                    float hold;
                    switch (p)
                    {
                        case 0: hold = 0f; break;
                        case 1: rig.windup = 1f; hold = 0.4f; break;
                        case 2: rig.Swing(1f); hold = 0.08f; break;
                        case 3: hold = a.Parry(true) * 0.25f; break;
                        case 4: hold = a.Slash(SwipeDirection.Left, false) * 0.2f; break;
                        case 5: a.Slash(SwipeDirection.Left, false); hold = a.Impact + 0.03f; break;
                        case 6: a.Slash(SwipeDirection.Down, true); hold = a.Impact + 0.04f; break;
                        case 7: a.Slash(SwipeDirection.Up, false); hold = a.Impact + 0.04f; break;
                        case 8: hold = a.Dodge(SwipeDirection.Left) * 0.4f; break;
                        case 9: hold = a.Dodge(SwipeDirection.Down) * 0.4f; break;
                        case 10: hold = a.Dodge(SwipeDirection.Up) * 0.45f; break;
                        case 11: a.Counter(); hold = a.Impact + 0.06f; break;
                        case 12: a.Finisher(); hold = 0.42f; break;
                        default: hold = a.Cast() * 0.45f; break;
                    }

                    Advance(model, hold);
                    Aim(View.Side);
                    sheet.Put(p, c, Shoot(sheet));
                }
            }

            sheet.Save("poses.png");

            // A slash chain at five a second, sampled every 40 ms, to check the blends.
            var strip = new Sheet(12, 2, 170, 210);
            for (int c = 0; c < 2; c++)
            {
                var model = Hero(c == 0 ? HeroClassId.Knight : HeroClassId.Duelist, null, HeroLooks.Default, null, 0.6f);
                var a = model.Actions;
                var dirs = new[] { SwipeDirection.Left, SwipeDirection.Right, SwipeDirection.Up, SwipeDirection.Down };
                float next = 0f;
                int d = 0;
                for (int i = 0; i < 12; i++)
                {
                    if (i * 0.04f >= next)
                    {
                        a.Slash(dirs[d++ % dirs.Length], false);
                        next += 0.2f;
                    }

                    Advance(model, 0.04f);
                    Aim(View.Side);
                    strip.Put(i, c, Shoot(strip));
                }
            }

            strip.Save("slash_chain.png");
        }

        /// <summary>What the player sees: the fight camera, portrait 9:16, with heirs that should read from behind.</summary>
        private static void Fight()
        {
            var sheet = new Sheet(5, 2, 270, 480);
            Random.InitState(3);
            var specs = new[]
            {
                new GeneId[0],
                new[] { GeneId.Hoarder, GeneId.BeastFriend },
                new[] { GeneId.Haunted, GeneId.GlassCannon },
                new[] { GeneId.Giant, GeneId.NightBlind },
                new[] { GeneId.MirrorHanded, GeneId.Daydreamer, GeneId.Hothead },
            };
            for (int c = 0; c < AllClasses.Length; c++)
            {
                Hero(AllClasses[c], null, RandomLook());
                Aim(View.Fight);
                sheet.Put(c, 0, Shoot(sheet));
                Hero(AllClasses[c], specs[c], RandomLook(), RandomLook());
                Aim(View.Fight);
                sheet.Put(c, 1, Shoot(sheet));
            }

            sheet.Save("fight.png");

            // The Fallen Kin: two fallen heirs as the hero would meet them.
            var shades = new Sheet(2, 1, 300, 400);
            for (int i = 0; i < 2; i++)
            {
                ClearStage();
                var spec = new HeroSpec(i == 0 ? HeroClassId.Knight : HeroClassId.Brute, i == 0 ? null : new[] { GeneId.Haunted, GeneId.EmberBlood }, RandomLook(), RandomLook());
                var model = _factory.BuildShade(_stage, spec);
                model.Viewer = _camera;
                Advance(model, SettleSeconds);
                model.PrewarmEffects(1f);
                Aim(View.Back);
                shades.Put(i, 0, Shoot(shades));
            }

            shades.Save("shades.png");
        }

        /// <summary>Times the per-frame cost of a hero and checks nothing allocates.</summary>
        private static void Benchmark()
        {
            var genes = new[] { GeneId.Haunted, GeneId.Hothead, GeneId.NightBlind };
            var log = new System.Text.StringBuilder("[HeroGallery] perf:");
            for (int c = 0; c < AllClasses.Length; c++)
            {
                var model = Hero(AllClasses[c], c == 0 ? null : genes, HeroLooks.Default, null, 0.5f);
                var rig = model.Rig;
                var a = model.Actions;
                // Warm up every clip path once so first-use costs do not count.
                a.Slash(SwipeDirection.Left, true);
                Advance(model, 0.5f);
                const int frames = 2000;
                long before = GC.GetAllocatedBytesForCurrentThread();
                var watch = Stopwatch.StartNew();
                for (int i = 0; i < frames; i++)
                {
                    if (i % 12 == 0) a.Slash(SwipeDirection.Left, false);
                    if (i % 97 == 0) a.Parry(true);
                    if (i % 151 == 0) a.Dodge(SwipeDirection.Up);
                    rig.Tick(1f / 120f);
                    model.Tick(1f / 120f);
                }

                watch.Stop();
                long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                double micro = watch.Elapsed.TotalMilliseconds * 1000.0 / frames;
                log.Append(' ').Append(AllClasses[c]).Append(": ").Append(micro.ToString("F1")).Append(" us/frame, ")
                    .Append(allocated).Append(" B alloc, ").Append(model.RendererCount).Append(" renderers, ")
                    .Append(model.ShapeCount).Append(" shapes;");
            }

            Debug.Log(log.ToString());
        }

        // ---------- Rendering ----------

        private static Look RandomLook() => new Look(
            Random.Range(0, Look.SkinTones), Random.Range(0, Look.HairColors), Random.Range(0, Look.HairStyles),
            Random.Range(0, Look.Beards), Random.Range(0, Look.EyeColors), Random.Range(0, Look.CrestColors));

        /// <summary>Renders the camera at twice the cell size and box-filters it down, for clean edges.</summary>
        private static Color32[] Shoot(Sheet sheet)
        {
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
            private readonly int _cols;
            private readonly int _rows;
            private readonly Color32[] _pixels;
            private readonly int _width;
            private readonly int _height;

            public Sheet(int cols, int rows, int cellWidth, int cellHeight)
            {
                _cols = cols;
                _rows = rows;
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
                Debug.Log("[HeroGallery] wrote " + name + " (" + _cols + "x" + _rows + ")");
            }
        }
    }
}
