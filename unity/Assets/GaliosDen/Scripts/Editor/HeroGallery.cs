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
    /// Renders the hero models to labelled PNG contact sheets in
    /// <c>unity/Gallery/</c> so they can be judged without playing: every
    /// class, every gene on a knight and a duelist from behind and the front,
    /// the twelve combos, random heirs, a family, the combat poses on plain and
    /// gene-changed bodies, and the fight-camera framing with a stand-in enemy.
    /// Also counts renderers over every gene, combo and many random heirs,
    /// times the per-frame animation cost and checks it allocates nothing.
    /// Run: <c>Unity -batchmode -quit -projectPath unity -executeMethod GaliosDen.Editor.HeroGallery.Run</c>
    /// </summary>
    public static partial class HeroGallery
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
            Behind,
            StraightFront,
            ThreeQuarter,
            StraightBack,
            Row,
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
                Genes(HeroClassId.Knight);
                Genes(HeroClassId.Duelist);
                Combos();
                Heirs();
                Family();
                Poses();
                GenePoses();
                Motion();
                Fight();
                Renderers();
                Benchmark();
                Debug.Log("[HeroGallery] done: " + _outDir);
            }
            catch (Exception e)
            {
                Debug.LogError("[HeroGallery] failed: " + e);
                GalleryArgs.Failed(e);
            }
        }

        /// <summary>
        /// The sheets to hold against the concept art: the classes, the knight's
        /// genes from behind, the family and the fight camera, written to
        /// <c>Gallery/concept/&lt;stage&gt;/</c> where the stage comes from
        /// <c>-conceptOut before|after</c> (after by default). Rendering the
        /// after stage also writes a before-and-after sheet for each one found.
        /// Run: <c>Unity -batchmode -quit -projectPath unity -executeMethod GaliosDen.Editor.HeroGallery.Concept -conceptOut before</c>
        /// </summary>
        public static void Concept()
        {
            try
            {
                string stage = Argument("-conceptOut") ?? "after";
                Setup(Path.Combine("concept", stage));
                ConceptClasses();
                ConceptGenes();
                ConceptFamily();
                ConceptFight();
                Renderers();
                Benchmark();
                if (stage != "before") SideBySide();
                Debug.Log("[HeroGallery] concept done: " + _outDir);
            }
            catch (Exception e)
            {
                Debug.LogError("[HeroGallery] concept failed: " + e);
                GalleryArgs.Failed(e);
            }
        }

        private static string Argument(string name)
        {
            var args = GalleryArgs.All;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }

            return null;
        }

        // ---------- Scene ----------

        private static void Setup(string folder = null)
        {
            _outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery"));
            if (folder != null) _outDir = Path.Combine(_outDir, folder);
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
                case View.Behind:
                    // Behind and to the right, a little above: how the fight camera sees the hero, framed on the hero alone.
                    _camera.fieldOfView = 34f;
                    _camera.transform.position = new Vector3(0.8f, 2.35f, -4.4f) * Mathf.Max(1f, scale);
                    _camera.transform.LookAt(new Vector3(0, 1.12f * scale, 0));
                    break;
                case View.Side:
                    _camera.fieldOfView = 30f;
                    _camera.transform.position = new Vector3(4.6f, 1.5f, 2.6f) * Mathf.Max(1f, scale);
                    _camera.transform.LookAt(new Vector3(0, 1.05f * scale, 0.2f));
                    break;
                case View.StraightFront:
                    _camera.fieldOfView = 30f;
                    _camera.transform.position = new Vector3(0f, 1.4f, 5.5f);
                    _camera.transform.LookAt(new Vector3(0, 1.1f, 0));
                    break;
                case View.ThreeQuarter:
                    // In front and to the shield side, so the cape shows past the off shoulder.
                    _camera.fieldOfView = 30f;
                    _camera.transform.position = new Vector3(-3.3f, 1.45f, 4.35f);
                    _camera.transform.LookAt(new Vector3(0, 1.1f, 0));
                    break;
                case View.StraightBack:
                    _camera.fieldOfView = 30f;
                    _camera.transform.position = new Vector3(0f, 1.6f, -5.5f);
                    _camera.transform.LookAt(new Vector3(0, 1.1f, 0));
                    break;
                case View.Row:
                    // Straight behind and a little above, wide enough for a giant: every gene on one baseline.
                    _camera.fieldOfView = 34f;
                    _camera.transform.position = new Vector3(0f, 2.1f, -6.4f);
                    _camera.transform.LookAt(new Vector3(0, 1.35f, 0));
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

        private static readonly Look BaseLook = new Look(2, 2, (int)HairStyle.Short, (int)BeardStyle.None, 1, 0);
        private static readonly Look BaseParent = new Look(4, 0, (int)HairStyle.Long, (int)BeardStyle.Full, 2, 0);

        /// <summary>Every gene on the same heir, from behind (the fight camera's side) and from the front, labelled.</summary>
        private static void Genes(HeroClassId heroClass)
        {
            var genes = (GeneId[])Enum.GetValues(typeof(GeneId));
            var behind = new Sheet(10, (genes.Length + 9) / 10, 200, 270);
            var front = new Sheet(10, (genes.Length + 9) / 10, 200, 270);
            var single = new GeneId[1];
            for (int i = 0; i < genes.Length; i++)
            {
                single[0] = genes[i];
                Hero(heroClass, single, BaseLook, BaseParent);
                // One camera for every cell, a little wide, so Giant and Tiny keep their size.
                const float scale = 1.12f;
                string label = genes[i].ToString();
                Aim(View.Behind, scale);
                behind.Put(i % 10, i / 10, Label(Shoot(behind), behind, label));
                Aim(View.Front, scale);
                front.Put(i % 10, i / 10, Label(Shoot(front), front, label));
            }

            string name = heroClass.ToString().ToLowerInvariant();
            behind.Save("genes_" + name + "_behind.png");
            front.Save("genes_" + name + "_front.png");
        }

        /// <summary>Every combo, each on a different class, from behind and the front.</summary>
        private static void Combos()
        {
            var combos = GeneComboCatalog.All;
            var sheet = new Sheet(6, (combos.Count + 5) / 6 * 2, 220, 300);
            for (int i = 0; i < combos.Count; i++)
            {
                var combo = combos[i];
                var genes = new[] { combo.Genes.First, combo.Genes.Second };
                var heroClass = AllClasses[i % AllClasses.Length];
                Hero(heroClass, genes, BaseLook, BaseParent);
                int col = i % 6;
                int row = (i / 6) * 2;
                string label = combo.Id + " " + Short(heroClass);
                const float scale = 1.15f;
                Aim(View.Behind, scale);
                sheet.Put(col, row, Label(Shoot(sheet), sheet, label));
                Aim(View.Front, scale);
                sheet.Put(col, row + 1, Label(Shoot(sheet), sheet, label));
            }

            sheet.Save("combos.png");
        }

        /// <summary>24 random heirs with two or three compatible genes, as the family tree would breed them.</summary>
        private static void Heirs()
        {
            Random.InitState(7);
            var behind = new Sheet(6, 4, 240, 320);
            var front = new Sheet(6, 4, 240, 320);
            var log = new System.Text.StringBuilder();
            for (int i = 0; i < 24; i++)
            {
                var heroClass = AllClasses[Random.Range(0, AllClasses.Length)];
                var picked = RandomGenes(2 + Random.Range(0, 2));
                var look = RandomLook();
                Hero(heroClass, picked, look, RandomLook());
                string label = Short(heroClass) + " " + string.Join("+", picked);
                const float scale = 1.1f;
                Aim(View.Behind, scale);
                behind.Put(i % 6, i / 6, Label(Shoot(behind), behind, label));
                Aim(View.Front, scale);
                front.Put(i % 6, i / 6, Label(Shoot(front), front, label));
                var combos = GeneComboCatalog.CombosFor(picked);
                log.Append(i).Append(": ").Append(label);
                if (combos.Count > 0) log.Append(" (").Append(string.Join(",", combos)).Append(')');
                log.Append(" | ");
            }

            behind.Save("heirs_behind.png");
            front.Save("heirs_front.png");
            Debug.Log("[HeroGallery] heirs: " + log);
        }

        private static List<GeneId> RandomGenes(int count)
        {
            var all = (GeneId[])Enum.GetValues(typeof(GeneId));
            var picked = new List<GeneId>();
            int guard = 0;
            while (picked.Count < count && guard++ < 500)
            {
                var g = all[Random.Range(0, all.Length)];
                if (GeneCatalog.CanJoin(g, picked, true)) picked.Add(g);
            }

            return picked;
        }

        /// <summary>A parent and three children: the children take the parent's nose, ears and colouring; one is haunted by the parent.</summary>
        private static void Family()
        {
            var parent = new Look(5, 3, (int)HairStyle.Long, (int)BeardStyle.Full, 2, 4);
            var grand = new Look(1, 6, (int)HairStyle.Short, (int)BeardStyle.Long, 0, 4);
            var children = new[]
            {
                new Look(5, 3, (int)HairStyle.Ponytail, (int)BeardStyle.None, 2, 4),
                new Look(4, 3, (int)HairStyle.Curly, (int)BeardStyle.Stubble, 1, 4),
                new Look(6, 1, (int)HairStyle.Braids, (int)BeardStyle.None, 2, 4),
            };
            var classes = new[] { HeroClassId.Knight, HeroClassId.Duelist, HeroClassId.Bard, HeroClassId.Brute };
            var genes = new[]
            {
                new[] { GeneId.Stubborn },
                new[] { GeneId.Haunted, GeneId.Stubborn },
                new[] { GeneId.EagleEye, GeneId.Lucky },
                new[] { GeneId.OldSoul, GeneId.Stubborn },
            };
            string[] labels = { "Parent Stubborn", "Child Haunted", "Child EagleEye+Lucky", "Child OldSoul" };

            var sheet = new Sheet(4, 2, 300, 400);
            for (int i = 0; i < 4; i++)
            {
                var look = i == 0 ? parent : children[i - 1];
                Hero(classes[i], genes[i], look, i == 0 ? grand : parent);
                Aim(View.Front);
                sheet.Put(i, 0, Label(Shoot(sheet), sheet, labels[i]));
                Aim(View.Behind);
                sheet.Put(i, 1, Label(Shoot(sheet), sheet, labels[i]));
            }

            sheet.Save("family.png");
        }

        /// <summary>Every class through its combat clips, frozen at each clip's most telling moment.</summary>
        private static void Poses()
        {
            var specs = new IReadOnlyList<GeneId>[AllClasses.Length];
            Posed(AllClasses, specs, "poses.png");
        }

        /// <summary>The clips on the bodies genes change most: they must still swing, parry and dodge cleanly.</summary>
        private static void GenePoses()
        {
            var classes = new[] { HeroClassId.Knight, HeroClassId.Duelist, HeroClassId.Brute, HeroClassId.Alchemist, HeroClassId.Bard, HeroClassId.Knight };
            var specs = new IReadOnlyList<GeneId>[]
            {
                new[] { GeneId.Giant, GeneId.Glutton, GeneId.HeavyStep },
                new[] { GeneId.Tiny, GeneId.Lightfoot, GeneId.MirrorHanded },
                new[] { GeneId.Hoarder, GeneId.Stonehide },
                new[] { GeneId.GhostTouched, GeneId.Haunted, GeneId.Butterfingers },
                new[] { GeneId.Showboat, GeneId.OldSoul, GeneId.Clumsy },
                new[] { GeneId.MirrorHanded, GeneId.GlassCannon, GeneId.Berserker },
            };
            Posed(classes, specs, "poses_genes.png");
        }

        private static void Posed(HeroClassId[] classes, IReadOnlyList<GeneId>[] specs, string file)
        {
            const int poses = 14;
            var sheet = new Sheet(poses, classes.Length, 170, 210);
            for (int c = 0; c < classes.Length; c++)
            {
                for (int p = 0; p < poses; p++)
                {
                    var model = Hero(classes[c], specs[c], HeroLooks.Default, BaseParent, 0.6f);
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
                    Aim(View.Side, model.Rig.transform.lossyScale.y);
                    var cell = Shoot(sheet);
                    if (p == 0 && specs[c] != null) cell = Label(cell, sheet, string.Join("+", specs[c]));
                    sheet.Put(p, c, cell);
                }
            }

            sheet.Save(file);

            if (file != "poses.png") return;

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

        /// <summary>
        /// The clips in time, from behind as the player sees them: one clip a
        /// row, a picture every 33 ms. Shows the wind-up, the blade's arc, the
        /// held contact and what the cape does; the last row is a worn-out heir.
        /// </summary>
        private static void Motion()
        {
            const int frames = 12;
            var sheet = new Sheet(frames, 9, 176, 200);
            for (int row = 0; row < 9; row++)
            {
                var heroClass = row == 7 ? HeroClassId.Duelist : HeroClassId.Knight;
                var model = Hero(heroClass, null, HeroLooks.Default, null, 0.6f);
                var a = model.Actions;
                float step = 1f / 30f;
                switch (row)
                {
                    case 0: a.Slash(SwipeDirection.Left, false); break;
                    case 1: a.Slash(SwipeDirection.Right, true); break;
                    case 2: a.Slash(SwipeDirection.Down, true); break;
                    case 3: a.Counter(); break;
                    case 4: a.Parry(false); break;
                    case 5: a.Dodge(SwipeDirection.Right); break;
                    case 6: a.Hit(true); break;
                    case 7: a.Counter(); break;
                    default: a.Finisher(); step = 1f / 12f; break;
                }

                for (int i = 0; i < frames; i++)
                {
                    if (i > 0) Advance(model, step);
                    _camera.fieldOfView = 42f;
                    _camera.transform.position = new Vector3(0.9f, 2.6f, -4.6f);
                    _camera.transform.LookAt(new Vector3(0.1f, 1.15f, 0.4f));
                    sheet.Put(i, row, Shoot(sheet));
                }
            }

            sheet.Save("motion.png");

            var tired = new Sheet(6, 1, 230, 280);
            for (int c = 0; c < 6; c++)
            {
                var model = Hero(AllClasses[c % AllClasses.Length], null, HeroLooks.Default, null, 0.6f);
                if (c != 5) model.Actions.Fatigue = 1f;
                Advance(model, 1.2f);
                Aim(c == 4 ? View.Side : View.Behind);
                tired.Put(c, 0, Shoot(tired));
            }

            tired.Save("motion_tired.png");
        }

        /// <summary>
        /// What the player sees: the fight camera, portrait 9:16, with a
        /// stand-in enemy where the real one stands, and the heirs whose genes
        /// add the most: nothing may hide the enemy.
        /// </summary>
        private static void Fight()
        {
            var enemy = new GameObject("EnemyStandIn").transform;
            var kit = new ModelKit(AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath));
            kit.Can(enemy, new Vector3(0, 0.9f, 3.2f), new Vector3(0.9f, 0.9f, 0.9f), Palette.Hex(0xB0384A));
            kit.Ball(enemy, new Vector3(0, 2.05f, 3.2f), new Vector3(0.6f, 0.6f, 0.6f), Palette.Hex(0xD05A6A));

            var sheet = new Sheet(6, 2, 230, 410);
            var specs = new IReadOnlyList<GeneId>[]
            {
                new GeneId[0],
                new[] { GeneId.Showboat, GeneId.Prodigy },
                new[] { GeneId.Hoarder, GeneId.BeastFriend, GeneId.Optimist },
                new[] { GeneId.Giant, GeneId.Glutton },
                new[] { GeneId.Haunted, GeneId.GhostTouched },
                new[] { GeneId.Daydreamer, GeneId.Stonehide, GeneId.EchoBlade },
                new[] { GeneId.GlassCannon, GeneId.Stubborn },
                new[] { GeneId.Tiny, GeneId.Lightfoot },
                new[] { GeneId.Hothead, GeneId.Berserker, GeneId.EmberBlood },
                new[] { GeneId.OldSoul, GeneId.Sleepy, GeneId.NightBlind },
                new[] { GeneId.Bookworm, GeneId.SteadyHands, GeneId.PerfectPitch },
                new[] { GeneId.MirrorHanded, GeneId.LateBloomer, GeneId.Collector },
            };
            for (int i = 0; i < specs.Length; i++)
            {
                Hero(AllClasses[i % AllClasses.Length], specs[i], BaseLook, BaseParent);
                Aim(View.Fight);
                string label = Short(AllClasses[i % AllClasses.Length]) + " " + (specs[i].Count == 0 ? "plain" : string.Join("+", specs[i]));
                sheet.Put(i % 6, i / 6, Label(Shoot(sheet), sheet, label));
            }

            sheet.Save("fight.png");
            Object.DestroyImmediate(enemy.gameObject);

            // The Fallen Kin: two fallen heirs as the hero would meet them.
            Random.InitState(3);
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

        /// <summary>Renderer counts over every gene, every combo and many random three-gene heirs on every class.</summary>
        private static void Renderers()
        {
            var genes = (GeneId[])Enum.GetValues(typeof(GeneId));
            int max = 0;
            string worst = "";
            long sum = 0;
            int count = 0;
            int over = 0;
            var single = new GeneId[1];
            var heavy = new System.Text.StringBuilder();
            var watch = new Stopwatch();
            for (int c = 0; c < AllClasses.Length; c++)
            {
                for (int i = 0; i < genes.Length; i++)
                {
                    single[0] = genes[i];
                    Count(AllClasses[c], single);
                }

                foreach (var combo in GeneComboCatalog.All) Count(AllClasses[c], new[] { combo.Genes.First, combo.Genes.Second });
            }

            Random.InitState(11);
            int triples = 0;
            int tripleMax = 0;
            long tripleSum = 0;
            for (int i = 0; i < 250; i++)
            {
                var picked = RandomGenes(3);
                int n = Count(AllClasses[i % AllClasses.Length], picked);
                triples++;
                tripleSum += n;
                tripleMax = Mathf.Max(tripleMax, n);
            }

            Debug.Log("[HeroGallery] renderers: max " + max + " (" + worst + "), mean " + (sum / (float)count).ToString("F1") + " over " + count +
                      " heirs; three-gene heirs max " + tripleMax + ", mean " + (tripleSum / (float)triples).ToString("F1") + "; over 16: " + over +
                      "; build " + (watch.Elapsed.TotalMilliseconds / count).ToString("F1") + " ms each. " + heavy);

            int Count(HeroClassId heroClass, IReadOnlyList<GeneId> spec)
            {
                ClearStage();
                watch.Start();
                var model = _factory.Build(_stage, heroClass, spec, BaseLook, BaseParent);
                watch.Stop();
                int n = model.RendererCount;
                sum += n;
                count++;
                string name = heroClass + ":" + string.Join("+", spec);
                if (n > max)
                {
                    max = n;
                    worst = name;
                }

                if (n > 16)
                {
                    over++;
                    if (over <= 12) heavy.Append(name).Append('=').Append(n).Append(' ');
                }

                return n;
            }
        }

        private static string Short(HeroClassId heroClass) => heroClass.ToString().Substring(0, 3);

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

        // ---------- Concept sheets ----------

        private static readonly View[] Turnaround = { View.StraightFront, View.ThreeQuarter, View.StraightBack };

        /// <summary>The five classes in front, three-quarter and back views, one column each.</summary>
        private static void ConceptClasses()
        {
            // Each class in the family colour the concept dresses it in: mulberry, cobalt, ochre, ochre, plum.
            int[] crests = { 0, 1, 3, 3, 4 };
            var sheet = new Sheet(5, 3, 280, 380);
            for (int c = 0; c < AllClasses.Length; c++)
            {
                var look = HeroLooks.Default;
                Hero(AllClasses[c], null, new Look(look.skinTone, look.hairColor, look.hairStyle, look.beard, look.eyeColor, crests[c]));
                for (int v = 0; v < Turnaround.Length; v++)
                {
                    Aim(Turnaround[v]);
                    sheet.Put(c, v, Shoot(sheet));
                }
            }

            sheet.Save("classes.png");
        }

        /// <summary>The genes the knight concept shows, each alone, from straight behind on one baseline and one camera.</summary>
        private static void ConceptGenes()
        {
            GeneId[] genes =
            {
                GeneId.Giant, GeneId.Tiny, GeneId.GlassCannon, GeneId.Stonehide,
                GeneId.EmberBlood, GeneId.OldSoul, GeneId.Berserker, GeneId.Hothead,
                GeneId.Sleepy, GeneId.Paranoid, GeneId.Colorblind, GeneId.Hoarder,
            };
            var sheet = new Sheet(4, 3, 300, 330);
            var single = new GeneId[1];
            for (int i = 0; i < genes.Length; i++)
            {
                single[0] = genes[i];
                Hero(HeroClassId.Knight, single, HeroLooks.Default);
                Aim(View.Row);
                sheet.Put(i % 4, i / 4, Label(Shoot(sheet), sheet, genes[i].ToString()));
            }

            sheet.Save("genes_knight_behind.png");
        }

        /// <summary>A stubborn knight and three children (haunted duelist, eagle-eyed lucky bard, old brute) in three views.</summary>
        private static void ConceptFamily()
        {
            // Warm brown skin, auburn hair, amber eyes, the violet crest: the parent's colouring runs through the children.
            var grand = new Look(5, 6, (int)HairStyle.Short, (int)BeardStyle.Long, 1, 4);
            var parent = new Look(5, 3, (int)HairStyle.Short, (int)BeardStyle.Full, 1, 4);
            var looks = new[]
            {
                parent,
                new Look(5, 3, (int)HairStyle.Ponytail, (int)BeardStyle.None, 1, 4),
                new Look(5, 3, (int)HairStyle.Curly, (int)BeardStyle.None, 1, 4),
                new Look(5, 3, (int)HairStyle.Short, (int)BeardStyle.None, 1, 4),
            };
            var classes = new[] { HeroClassId.Knight, HeroClassId.Duelist, HeroClassId.Bard, HeroClassId.Brute };
            var genes = new[]
            {
                new[] { GeneId.Stubborn },
                new[] { GeneId.Haunted },
                new[] { GeneId.EagleEye, GeneId.Lucky },
                new[] { GeneId.OldSoul },
            };
            string[] labels = { "Parent Stubborn", "Haunted", "EagleEye+Lucky", "OldSoul" };

            var sheet = new Sheet(4, 3, 300, 380);
            for (int i = 0; i < classes.Length; i++)
            {
                Hero(classes[i], genes[i], looks[i], i == 0 ? grand : parent);
                for (int v = 0; v < Turnaround.Length; v++)
                {
                    Aim(Turnaround[v]);
                    var cell = Shoot(sheet);
                    if (v == 0) cell = Label(cell, sheet, labels[i]);
                    sheet.Put(i, v, cell);
                }
            }

            sheet.Save("family.png");
        }

        /// <summary>Every class from the game's fight camera with a stand-in enemy, portrait: the silhouette must read and the enemy stay clear.</summary>
        private static void ConceptFight()
        {
            var enemy = new GameObject("EnemyStandIn").transform;
            var kit = new ModelKit(AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath));
            kit.Can(enemy, new Vector3(0, 0.9f, 3.2f), new Vector3(0.9f, 0.9f, 0.9f), Palette.Hex(0xB0384A));
            kit.Ball(enemy, new Vector3(0, 2.05f, 3.2f), new Vector3(0.6f, 0.6f, 0.6f), Palette.Hex(0xD05A6A));

            var sheet = new Sheet(5, 2, 216, 384);
            var rows = new[] { new GeneId[0], new[] { GeneId.Hoarder, GeneId.Giant } };
            for (int r = 0; r < rows.Length; r++)
            {
                for (int c = 0; c < AllClasses.Length; c++)
                {
                    Hero(AllClasses[c], rows[r], HeroLooks.Default);
                    Aim(View.Fight);
                    string label = AllClasses[c] + (rows[r].Length == 0 ? "" : " " + string.Join("+", rows[r]));
                    sheet.Put(c, r, Label(Shoot(sheet), sheet, label));
                }
            }

            sheet.Save("fight.png");
            Object.DestroyImmediate(enemy.gameObject);
        }

        /// <summary>Each before sheet beside its after sheet, labelled, in <c>Gallery/concept/</c>.</summary>
        private static void SideBySide()
        {
            string root = Path.GetFullPath(Path.Combine(_outDir, ".."));
            string before = Path.Combine(root, "before");
            if (!Directory.Exists(before)) return;
            foreach (var path in Directory.GetFiles(_outDir, "*.png"))
            {
                string name = Path.GetFileName(path);
                string old = Path.Combine(before, name);
                if (!File.Exists(old)) continue;
                var a = new Texture2D(2, 2);
                var b = new Texture2D(2, 2);
                a.LoadImage(File.ReadAllBytes(old));
                b.LoadImage(File.ReadAllBytes(path));
                const int gap = 16;
                const int top = 24;
                int w = a.width + gap + b.width;
                int h = Mathf.Max(a.height, b.height) + top;
                var pixels = new Color32[w * h];
                var edge = new Color32(10, 8, 16, 255);
                for (int i = 0; i < pixels.Length; i++) pixels[i] = edge;
                Blit(pixels, w, a, 0);
                Blit(pixels, w, b, a.width + gap);
                Caption(pixels, w, h, 6, "BEFORE");
                Caption(pixels, w, h, a.width + gap + 6, "AFTER");
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(root, "side_by_side_" + name), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
                Debug.Log("[HeroGallery] wrote side_by_side_" + name);
            }
        }

        private static void Blit(Color32[] pixels, int width, Texture2D tex, int x0)
        {
            var src = tex.GetPixels32();
            for (int y = 0; y < tex.height; y++)
            {
                Array.Copy(src, y * tex.width, pixels, y * width + x0, tex.width);
            }
        }

        /// <summary>A word in the pixel font across the top band of a side-by-side sheet.</summary>
        private static void Caption(Color32[] pixels, int width, int height, int x, string text)
        {
            EnsureFont();
            const int scale = 3;
            int baseY = height - 6 - 5 * scale;
            foreach (char ch in text)
            {
                if (_font.TryGetValue(ch, out var glyph))
                {
                    for (int gy = 0; gy < 5; gy++)
                    {
                        for (int gx = 0; gx < 3; gx++)
                        {
                            if (glyph[gy * 3 + gx] != '1') continue;
                            for (int dy = 0; dy < scale; dy++)
                            {
                                for (int dx = 0; dx < scale; dx++)
                                {
                                    int px = x + gx * scale + dx;
                                    int py = baseY + (4 - gy) * scale + dy;
                                    if (px >= 0 && py >= 0 && px < width && py < height) pixels[py * width + px] = new Color32(255, 240, 200, 255);
                                }
                            }
                        }
                    }
                }

                x += 4 * scale;
            }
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

        // ---------- Labels ----------

        /// <summary>A 3x5 pixel font, rows top to bottom, for the cell labels.</summary>
        private static readonly string[] Glyphs =
        {
            "A010101111101101", "B110101110101110", "C011100100100011", "D110101101101110", "E111100110100111",
            "F111100110100100", "G011100101101011", "H101101111101101", "I111010010010111", "J001001001101010",
            "K101101110101101", "L100100100100111", "M101111111101101", "N110101101101101", "O010101101101010",
            "P110101110100100", "Q010101101110011", "R110101110101101", "S011100010001110", "T111010010010010",
            "U101101101101111", "V101101101101010", "W101101111111101", "X101101010101101", "Y101101010010010",
            "Z111001010100111", "0111101101101111", "1010110010010111", "2110001010100111", "3110001010001110",
            "4101101111001001", "5111100110001110", "6011100111101111", "7111001010010010", "8111101111101111",
            "9111101111001110", "+000010111010000", "-000000111000000", ":000010000010000", "/001001010100100",
            ".000000000000010", "(001010010010001", ")100010010010100", ",000000000010100",
        };

        private static Dictionary<char, string> _font;

        /// <summary>Writes <paramref name="text"/> along the bottom of a cell, wrapping onto a second line above when long.</summary>
        private static void EnsureFont()
        {
            if (_font != null) return;
            _font = new Dictionary<char, string>();
            foreach (var g in Glyphs) _font[g[0]] = g.Substring(1);
        }

        private static Color32[] Label(Color32[] cell, Sheet sheet, string text)
        {
            EnsureFont();

            const int scale = 2;
            const int advance = 4 * scale;
            int perLine = Mathf.Max(1, (sheet.CellWidth - 8) / advance);
            text = text.ToUpperInvariant();
            var lines = new List<string>();
            while (text.Length > perLine)
            {
                int cut = text.LastIndexOf('+', perLine - 1);
                if (cut <= 0) cut = text.LastIndexOf(' ', perLine - 1);
                if (cut <= 0) cut = perLine - 1;
                lines.Add(text.Substring(0, cut + 1).TrimEnd());
                text = text.Substring(cut + 1).TrimStart();
            }

            lines.Add(text);
            int lineHeight = 7 * scale;
            for (int l = 0; l < lines.Count; l++)
            {
                // Row 0 of the cell is its bottom; the last line sits lowest.
                int baseY = 4 + (lines.Count - 1 - l) * lineHeight;
                int x = 4;
                foreach (char ch in lines[l])
                {
                    string glyph;
                    if (_font.TryGetValue(ch, out glyph))
                    {
                        for (int gy = 0; gy < 5; gy++)
                        {
                            for (int gx = 0; gx < 3; gx++)
                            {
                                if (glyph[gy * 3 + gx] != '1') continue;
                                int px = x + gx * scale;
                                int py = baseY + (4 - gy) * scale;
                                Dot(cell, sheet, px + 1, py - 1, scale, new Color32(0, 0, 0, 255));
                                Dot(cell, sheet, px, py, scale, new Color32(255, 240, 200, 255));
                            }
                        }
                    }

                    x += advance;
                }
            }

            return cell;
        }

        private static void Dot(Color32[] cell, Sheet sheet, int x, int y, int size, Color32 color)
        {
            for (int dy = 0; dy < size; dy++)
            {
                for (int dx = 0; dx < size; dx++)
                {
                    int px = x + dx;
                    int py = y + dy;
                    if (px < 0 || py < 0 || px >= sheet.CellWidth || py >= sheet.CellHeight) continue;
                    cell[py * sheet.CellWidth + px] = color;
                }
            }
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
