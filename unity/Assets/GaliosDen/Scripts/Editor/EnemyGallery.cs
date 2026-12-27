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
    /// Renders the newer enemies to PNG contact sheets in <c>unity/Gallery/</c>
    /// so they can be judged without playing: each biome's four from the front
    /// and three-quarter under that biome's light, all twenty side by side at
    /// one scale, wind-up and strike poses, every one from the fight camera
    /// beside a hero, the First Keeper against the other bosses, elites (new
    /// and old enemies), the Fallen Kin and the Mirror Shade beside the heirs
    /// they come from. Ends with a per-enemy cost table (renderers, shapes,
    /// microseconds and bytes allocated per frame).
    /// Run: <c>Unity -batchmode -quit -projectPath unity -executeMethod GaliosDen.Editor.EnemyGallery.Run</c>,
    /// optionally with <c>-enemyOnly crypt,keeper</c> to render a subset while iterating
    /// and <c>-enemyOut concept/after</c> to write into a folder under <c>unity/Gallery/</c>.
    /// <c>commoners</c> draws the first edition's enemies, family by family.
    /// The concept sheets: <c>roster</c> (each biome's four beside the Knight),
    /// <c>mimic</c> (the elite Coffin Mimic turned round) and <c>bosses</c>
    /// (the Hexmother, the Bone Colossus, the Shade Knight and the First Keeper turned round).
    /// </summary>
    public static class EnemyGallery
    {
        private const string ArtPath = "Assets/GaliosDen/Resources/GameArt.asset";
        private const int Supersample = 2;

        /// <summary>The share of the screen, from the top, that the enemy's name and health bar take.</summary>
        private const float HudTop = 0.14f;
        private const float SettleSeconds = 1.3f;
        private const float Step = 1f / 60f;

        private static readonly Color Background = Palette.Hex(0x1E1630);

        private static readonly (BiomeId biome, string name, string[] ids)[] Biomes =
        {
            (BiomeId.Crypt, "crypt", new[] { "gravedigger", "coffin-mimic", "candle-wraith", "bone-hound" }),
            (BiomeId.HexLibrary, "library", new[] { "ink-imp", "librarian-lich", "living-tome", "crystal-golem" }),
            (BiomeId.OssuaryForge, "forge", new[] { "forge-golem", "ember-bats", "chain-jailer", "slag-slime" }),
            (BiomeId.ShadowCourt, "court", new[] { "masked-courtier", "royal-executioner", "twin-shadows", "crossbow-guard" }),
            (BiomeId.Deep, "deep", new[] { "abyss-eye", "rust-sentinel", "den-leech", "mirror-shade" }),
        };

        /// <summary>The first edition's commons by family, each in the light of the biome it is met in most.</summary>
        private static readonly (BiomeId biome, string name, string[] ids)[] Commoners =
        {
            (BiomeId.Crypt, "undead", new[] { "skeletons", "zombie", "baby-zombie", "ghoul", "vampire" }),
            (BiomeId.Crypt, "beasts", new[] { "craving-giant-rat", "silver-rat", "gold-rat", "oversized-spider", "ninja-flamingo", "giant-penguin" }),
            (BiomeId.Crypt, "spirits", new[] { "wisp", "phantom", "dancing-demons" }),
            (BiomeId.ShadowCourt, "people", new[] { "raging-warrior", "faceless-assassin", "slasher", "warden", "con-man", "wanderer", "yourself-but-better" }),
            (BiomeId.HexLibrary, "robes", new[] { "shock-wizard", "earth-wizard", "fire-wizard", "windcaster-wizard", "servant", "monk" }),
            (BiomeId.OssuaryForge, "brutes", new[] { "hungry-cyclops", "grump", "mutant" }),
        };

        private enum View
        {
            Front,
            ThreeQuarter,
            Side,
            Back,
        }

        private static string _outDir;
        private static Camera _camera;
        private static Light _moon;
        private static CastBuilder _cast;
        private static GameArt _art;
        private static Transform _stage;
        private static HashSet<string> _only;

        [MenuItem("Galio's Den/Render Enemy Gallery")]
        public static void Run()
        {
            try
            {
                Setup();
                if (Wanted("biomes")) BiomeSheets();
                CommonerSheets();
                if (Wanted("overview")) Overview();
                if (Wanted("attack")) Attacks();
                if (Wanted("fight")) Fight();
                if (Wanted("keeper")) Keeper();
                if (Wanted("elite")) Elites();
                if (Wanted("kin")) Kin();
                if (Wanted("roster")) Roster();
                if (Wanted("mimic")) MimicTurnaround();
                if (Wanted("bosses")) BossTurnaround();
                if (Wanted("effects")) Effects();
                if (Wanted("perf")) Benchmark();
                Debug.Log("[EnemyGallery] done: " + _outDir);
            }
            catch (Exception e)
            {
                Debug.LogError("[EnemyGallery] failed: " + e);
                GalleryArgs.Failed(e);
            }
        }

        // ---------- Scene ----------

        private static void Setup()
        {
            _only = ReadFilter();
            _outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", ReadArg("-enemyOut") ?? ""));
            Directory.CreateDirectory(_outDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            _art = AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath);
            if (_art == null) throw new InvalidOperationException("GameArt not found at " + ArtPath);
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
            torch.range = 8f;
            torch.renderMode = LightRenderMode.ForcePixel;
            torch.transform.position = new Vector3(-2.4f, 2.6f, -1.2f);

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
            Lighting(BiomeId.Crypt);
        }

        /// <summary>The biome's moonlight, ambient and rim colours, as the dungeon sets them.</summary>
        private static void Lighting(BiomeId biome)
        {
            var theme = BiomeThemes.For(biome, 1);
            _moon.color = theme.Key;
            _moon.intensity = Mathf.Max(0.75f, theme.KeyIntensity);
            _moon.transform.rotation = Quaternion.Euler(theme.KeyEuler);
            Shader.SetGlobalColor("_GD_AmbientTop", theme.AmbientTop);
            Shader.SetGlobalColor("_GD_AmbientBottom", theme.AmbientBottom);
            Shader.SetGlobalColor("_GD_RimColor", theme.Rim);
        }

        private static BiomeId BiomeOf(string id)
        {
            foreach (var b in Biomes)
            {
                if (Array.IndexOf(b.ids, id) >= 0) return b.biome;
            }

            return BiomeId.Deep;
        }

        private static void ClearStage()
        {
            for (int i = _stage.childCount - 1; i >= 0; i--) Object.DestroyImmediate(_stage.GetChild(i).gameObject);
        }

        /// <summary>Builds an enemy through the same door the game uses: a catalogue-like definition with the id.</summary>
        private static CharacterRig Spawn(string id, Transform parent = null, float settle = SettleSeconds)
        {
            var definition = new EnemyDefinition(id, id, Archetype.Humanoid, EnemyKind.Common);
            var holder = new GameObject(id).transform;
            holder.SetParent(parent != null ? parent : _stage, false);
            var rig = _cast.Enemy(holder, definition);
            Wire(holder);
            Settle(holder, settle);
            return rig;
        }

        /// <summary>Builds a catalogue entry as the game does, e.g. a boss routed by its kind.</summary>
        private static CharacterRig SpawnDefinition(EnemyDefinition definition, float settle = SettleSeconds)
        {
            var holder = new GameObject(definition.Id).transform;
            holder.SetParent(_stage, false);
            var rig = _cast.Enemy(holder, definition);
            Wire(holder);
            Settle(holder, settle);
            return rig;
        }

        private static void Wire(Transform root)
        {
            foreach (var life in root.GetComponentsInChildren<EnemyLife>(true)) life.Viewer = _camera;
            foreach (var outline in root.GetComponentsInChildren<EliteOutline>(true)) outline.Viewer = _camera;
            foreach (var model in root.GetComponentsInChildren<HeroModel>(true)) model.Viewer = _camera;
        }

        /// <summary>Steps every rig, idle-life and hero-extra under <paramref name="root"/>, as the game's frame loop would.</summary>
        private static void Settle(Transform root, float seconds)
        {
            var rigs = root.GetComponentsInChildren<CharacterRig>(true);
            var lives = root.GetComponentsInChildren<EnemyLife>(true);
            var models = root.GetComponentsInChildren<HeroModel>(true);
            var outlines = root.GetComponentsInChildren<EliteOutline>(true);
            for (float t = 0; t < seconds; t += Step)
            {
                foreach (var r in rigs) r.Tick(Step);
                foreach (var m in models) m.Tick(Step);
                foreach (var l in lives) l.Tick(Step);
                foreach (var o in outlines) o.Tick(Step);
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
                if (n == "BlobShadow" || n == "Halo" || n == EliteOutline.AuraName || r is ParticleSystemRenderer) continue;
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

        /// <summary>Points the camera at the stage so the whole model fills the cell.</summary>
        private static void Frame(View view, float aspect, Transform root = null)
        {
            var b = Measure(root != null ? root : _stage);
            Vector3 dir;
            switch (view)
            {
                case View.ThreeQuarter: dir = new Vector3(0.72f, 0.3f, -0.72f); break;
                case View.Side: dir = new Vector3(1f, 0.18f, -0.05f); break;
                case View.Back: dir = new Vector3(-0.12f, 0.2f, 1f); break;
                default: dir = new Vector3(0.12f, 0.2f, -1f); break;
            }

            _camera.fieldOfView = 30f;
            float half = Mathf.Max(b.extents.y, Mathf.Max(b.extents.x, b.extents.z) / aspect) * 1.14f + 0.05f;
            float distance = half / Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) + Mathf.Max(b.extents.x, b.extents.z);
            _camera.transform.position = b.center + dir.normalized * distance;
            _camera.transform.LookAt(b.center);
        }

        /// <summary>A fixed camera that shows a 2.9 m tall slice, so sizes compare across cells.</summary>
        private static void FixedFrame(float aspect)
        {
            _camera.fieldOfView = 30f;
            var target = new Vector3(0, 1.25f, 0);
            float distance = 1.45f / Mathf.Tan(15f * Mathf.Deg2Rad);
            _camera.transform.position = target + new Vector3(0.55f, 0.32f, -0.78f).normalized * distance;
            _camera.transform.LookAt(target);
        }

        /// <summary>The game's fight camera (CameraRig defaults) with the hero at the origin.</summary>
        private static void FightFrame()
        {
            _camera.fieldOfView = 52f;
            _camera.transform.position = new Vector3(0.7f, 3.1f, -4.9f);
            _camera.transform.LookAt(new Vector3(0, 1.25f, 3.2f));
        }

        // ---------- Sheets ----------

        private static void BiomeSheets()
        {
            foreach (var b in Biomes)
            {
                if (!Wanted(b.name) && _only != null && !_only.Contains("biomes")) continue;
                Lighting(b.biome);
                var sheet = new Sheet(b.ids.Length, 2, 320, 420);
                for (int i = 0; i < b.ids.Length; i++)
                {
                    ClearStage();
                    Spawn(b.ids[i]);
                    Frame(View.Front, sheet.Aspect);
                    sheet.Put(i, 0, Shoot(sheet));
                    Frame(View.ThreeQuarter, sheet.Aspect);
                    sheet.Put(i, 1, Shoot(sheet));
                }

                sheet.Save("enemies_" + b.name + ".png");
            }
        }

        /// <summary>
        /// The first edition's commons, a sheet per family (ask for <c>commoners</c>, or one by its name):
        /// the front, three-quarter, the top of the wind-up, the strike, and the fight at the size a phone shows it.
        /// </summary>
        private static void CommonerSheets()
        {
            foreach (var family in Commoners)
            {
                if (!Wanted("commoners") && !Wanted(family.name)) continue;
                Lighting(family.biome);
                var sheet = new Sheet(family.ids.Length, 2, 320, 420);
                var action = new Sheet(family.ids.Length, 3, 240, 320);
                var phone = new Sheet(family.ids.Length, 1, 195, 422);
                for (int i = 0; i < family.ids.Length; i++)
                {
                    ClearStage();
                    var rig = SpawnAny(family.ids[i]);
                    Frame(View.Front, sheet.Aspect);
                    sheet.Put(i, 0, Shoot(sheet));
                    Frame(View.ThreeQuarter, sheet.Aspect);
                    sheet.Put(i, 1, Shoot(sheet));

                    rig.windup = 1f;
                    Settle(_stage, 0.5f);
                    Frame(View.Front, action.Aspect);
                    action.Put(i, 0, Shoot(action));
                    rig.windup = 0f;
                    rig.Swing(1f);
                    rig.Lunge(0.8f);
                    Settle(_stage, 0.09f);
                    action.Put(i, 1, Shoot(action));

                    ClearStage();
                    var hero = _cast.Heroes.Build(_stage, HeroSpec.Default);
                    hero.Viewer = _camera;
                    var foe = SpawnAny(family.ids[i]).transform.parent;
                    // Where the two stand in a challenge (FightFraming), seen from the game's own fight pose (CameraRig.fightOffset
                    // and fightLookAhead). The lens is narrowed to this cell's share of a picture 844 points tall: a phone's true size.
                    foe.localPosition = new Vector3(1.34f, 0, 2.25f);
                    foe.localEulerAngles = new Vector3(0, 30.8f, 0);
                    Settle(_stage, 0.1f);
                    _camera.transform.position = new Vector3(0.7f, 3.75f, -4.65f);
                    _camera.transform.LookAt(new Vector3(0.95f, 1.0f, 1.9f));
                    _camera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(29f * Mathf.Deg2Rad) * action.CellHeight / 844f) * Mathf.Rad2Deg;
                    _camera.backgroundColor = BiomeThemes.For(family.biome, 1).Fog;
                    action.Put(i, 2, Shoot(action));

                    // The whole screen at half a phone's size, a line where the enemy's name and health bar end.
                    _camera.transform.LookAt(new Vector3(0.1f, 1.1f, 3.2f));
                    _camera.fieldOfView = 58f;
                    var screen = Shoot(phone);
                    int line = Mathf.RoundToInt(phone.CellHeight * (1f - HudTop));
                    for (int x = 0; x < phone.CellWidth; x++) screen[line * phone.CellWidth + x] = new Color32(255, 80, 80, 255);
                    phone.Put(i, 0, screen);
                    _camera.backgroundColor = Background;
                }

                sheet.Save("commoners_" + family.name + ".png");
                action.Save("commoners_" + family.name + "_action.png");
                phone.Save("commoners_" + family.name + "_phone.png");
            }
        }

        /// <summary>All twenty at one scale in a row of tens: what reads at phone size, and how big each is.</summary>
        private static void Overview()
        {
            var sheet = new Sheet(10, 2, 190, 250);
            int i = 0;
            foreach (var b in Biomes)
            {
                Lighting(b.biome);
                foreach (var id in b.ids)
                {
                    ClearStage();
                    Spawn(id);
                    FixedFrame(sheet.Aspect);
                    sheet.Put(i % 10, i / 10, Shoot(sheet));
                    i++;
                }
            }

            sheet.Save("enemies_overview.png");
        }

        /// <summary>Every effect of a fight on a body, at four moments of its life.</summary>
        private static void Effects()
        {
            var names = new[] { "blow", "crit", "parry", "wound", "kill", "coins", "floor", "sparkle" };
            var moments = new[] { 0.03f, 0.08f, 0.15f, 0.32f };
            var sheet = new Sheet(names.Length, moments.Length, 240, 270);
            Lighting(BiomeId.Crypt);
            var at = new Vector3(0, 1.1f, 0);
            for (int e = 0; e < names.Length; e++)
            {
                ClearStage();
                if (names[e] != "kill" && names[e] != "coins") Spawn("gravedigger");
                var holder = new GameObject("Fx").transform;
                holder.SetParent(_stage, false);
                var fx = new FxFactory(_art, holder);
                switch (names[e])
                {
                    case "blow": fx.Blow(at, Palette.Hex(0xFFE2B8), false); break;
                    case "crit": fx.Blow(at, Palette.Perfect, true); break;
                    case "parry": fx.Parry(at + Vector3.back * 0.4f, Palette.Gold, true); break;
                    case "wound": fx.Wound(at + Vector3.back * 0.5f, Palette.Miss, true); break;
                    case "kill": fx.Poof(at, Palette.InkSoft, 1.2f); break;
                    case "coins": fx.Coins(at, 14); break;
                    case "floor": fx.Shockwave(new Vector3(0, 0.05f, 0), Palette.Heavy, 3.2f); break;
                    default: fx.Sparkle(at, Palette.Perfect); break;
                }

                _camera.fieldOfView = 36f;
                _camera.transform.position = new Vector3(0.6f, 2.3f, -5.4f);
                _camera.transform.LookAt(new Vector3(0, 0.95f, 0));
                float now = 0f;
                for (int m = 0; m < moments.Length; m++)
                {
                    foreach (var ps in holder.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(moments[m] - now, true, false);
                    now = moments[m];
                    sheet.Put(e, m, Shoot(sheet));
                }
            }

            sheet.Save("effects.png");
        }

        /// <summary>Each enemy at the top of its wind-up and a beat into its strike.</summary>
        private static void Attacks()
        {
            var sheet = new Sheet(10, 4, 190, 250);
            int i = 0;
            foreach (var b in Biomes)
            {
                Lighting(b.biome);
                foreach (var id in b.ids)
                {
                    ClearStage();
                    var rig = Spawn(id, null, 0.8f);
                    rig.windup = 1f;
                    Settle(_stage, 0.5f);
                    Frame(View.ThreeQuarter, sheet.Aspect);
                    int col = i % 10;
                    int row = (i / 10) * 2;
                    sheet.Put(col, row, Shoot(sheet));
                    rig.windup = 0f;
                    rig.Swing(1f);
                    rig.Lunge(0.8f);
                    Settle(_stage, 0.09f);
                    sheet.Put(col, row + 1, Shoot(sheet));
                    i++;
                }
            }

            sheet.Save("enemies_attack.png");
        }

        /// <summary>The player's view: portrait, the fight camera, the founder knight in front for scale.</summary>
        private static void Fight()
        {
            var sheet = new Sheet(10, 2, 216, 384);
            int i = 0;
            foreach (var b in Biomes)
            {
                Lighting(b.biome);
                _camera.backgroundColor = BiomeThemes.For(b.biome, 1).Fog;
                foreach (var id in b.ids)
                {
                    ClearStage();
                    FightPair(id);
                    FightFrame();
                    sheet.Put(i % 10, i / 10, Shoot(sheet));
                    i++;
                }
            }

            _camera.backgroundColor = Background;
            sheet.Save("enemies_fight.png");
        }

        private static CharacterRig FightPair(string id, bool elite = false)
        {
            var heroModel = _cast.Heroes.Build(_stage, HeroSpec.Default);
            _cast.MirrorSubject = HeroSpec.Default;
            var mover = new GameObject("EnemyMover").transform;
            mover.SetParent(_stage, false);
            var rig = Spawn(id, mover, 0.05f);
            if (elite) _cast.Elite(rig);
            float scale = rig.transform.lossyScale.x;
            mover.localPosition = new Vector3(0, 0, 2.25f + Mathf.Max(0f, scale - 1f) * 1.1f);
            Wire(_stage);
            Settle(_stage, SettleSeconds);
            heroModel.Viewer = _camera;
            return rig;
        }

        /// <summary>The First Keeper on its own, then beside the four bosses it is meant to outrank.</summary>
        private static void Keeper()
        {
            Lighting(BiomeId.Deep);
            var sheet = new Sheet(4, 1, 360, 480);
            ClearStage();
            var keeper = Spawn(EnemyModels.FirstKeeperId);
            Frame(View.Front, sheet.Aspect);
            sheet.Put(0, 0, Shoot(sheet));
            Frame(View.ThreeQuarter, sheet.Aspect);
            sheet.Put(1, 0, Shoot(sheet));
            Frame(View.Side, sheet.Aspect);
            sheet.Put(2, 0, Shoot(sheet));
            keeper.windup = 1f;
            Settle(_stage, 0.5f);
            Frame(View.ThreeQuarter, sheet.Aspect);
            sheet.Put(3, 0, Shoot(sheet));
            sheet.Save("first_keeper.png");

            // Lineup: Galio, the Hexmother, the Colossus, the Shade Knight and the First Keeper, at game scale.
            var lineup = new Sheet(1, 1, 1500, 640);
            ClearStage();
            var bosses = new List<EnemyDefinition>(EnemyCatalog.Bosses);
            for (int i = 0; i <= bosses.Count; i++)
            {
                var holder = new GameObject("Boss" + i).transform;
                holder.SetParent(_stage, false);
                holder.localPosition = new Vector3(-5.6f + i * 2.8f, 0, 0);
                if (i < bosses.Count) _cast.Enemy(holder, bosses[i]);
                else _cast.Models.Build(holder, EnemyModels.FirstKeeperId);
            }

            Wire(_stage);
            Settle(_stage, SettleSeconds);
            _camera.fieldOfView = 30f;
            _camera.transform.position = new Vector3(0, 3.2f, -20f);
            _camera.transform.LookAt(new Vector3(0, 2.1f, 0));
            lineup.Put(0, 0, Shoot(lineup));
            lineup.Save("bosses_lineup.png");
        }

        /// <summary>Elites: two new and two old enemies with the gold outline, close up and from the fight camera.</summary>
        private static void Elites()
        {
            var ids = new[] { "gravedigger", "crystal-golem", "skeletons", "wisp" };
            var sheet = new Sheet(ids.Length, 2, 300, 420);
            for (int i = 0; i < ids.Length; i++)
            {
                Lighting(i == 1 ? BiomeId.HexLibrary : BiomeId.Crypt);
                ClearStage();
                var rig = SpawnAny(ids[i]);
                var outline = _cast.Elite(rig);
                outline.Viewer = _camera;
                Settle(_stage, 0.4f);
                Frame(View.Front, sheet.Aspect);
                sheet.Put(i, 0, Shoot(sheet));
                ClearStage();
                FightPairAny(ids[i]);
                FightFrame();
                _camera.backgroundColor = BiomeThemes.For(i == 1 ? BiomeId.HexLibrary : BiomeId.Crypt, 1).Fog;
                sheet.Put(i, 1, Shoot(sheet));
                _camera.backgroundColor = Background;
            }

            sheet.Save("elites.png");
        }

        private static CharacterRig SpawnAny(string id)
        {
            if (EnemyModels.Has(id)) return Spawn(id);
            var holder = new GameObject(id).transform;
            holder.SetParent(_stage, false);
            var rig = _cast.Enemy(holder, FindCommon(id));
            Wire(holder);
            Settle(holder, SettleSeconds);
            return rig;
        }

        private static void FightPairAny(string id)
        {
            if (EnemyModels.Has(id))
            {
                FightPair(id, true);
                return;
            }

            var heroModel = _cast.Heroes.Build(_stage, HeroSpec.Default);
            heroModel.Viewer = _camera;
            var mover = new GameObject("EnemyMover").transform;
            mover.SetParent(_stage, false);
            mover.localPosition = new Vector3(0, 0, 2.25f);
            var rig = _cast.Enemy(mover, FindCommon(id));
            _cast.Elite(rig);
            Wire(_stage);
            Settle(_stage, SettleSeconds);
        }

        private static EnemyDefinition FindCommon(string id)
        {
            foreach (var d in EnemyCatalog.All())
            {
                if (d.Id == id) return d;
            }

            throw new ArgumentException("No catalogue enemy " + id);
        }

        /// <summary>The Fallen Kin and the Mirror Shade under the heirs they come from.</summary>
        private static void Kin()
        {
            Lighting(BiomeId.Deep);
            var heirs = new[]
            {
                new HeroSpec(HeroClassId.Knight, null, new Look(5, 1, (int)HairStyle.Long, (int)BeardStyle.Full, 2, 4)),
                new HeroSpec(HeroClassId.Brute, new[] { GeneId.Giant, GeneId.EmberBlood }, new Look(2, 3, (int)HairStyle.Braids, (int)BeardStyle.Long, 1, 1)),
                new HeroSpec(HeroClassId.Bard, new[] { GeneId.Hothead }, new Look(4, 0, (int)HairStyle.Curly, (int)BeardStyle.None, 3, 2)),
                new HeroSpec(HeroClassId.Duelist, null, new Look(1, 2, (int)HairStyle.Ponytail, (int)BeardStyle.Stubble, 0, 5)),
            };
            var sheet = new Sheet(heirs.Length, 2, 300, 420);
            for (int i = 0; i < heirs.Length; i++)
            {
                // The heir as the player knows them, seen from the front.
                ClearStage();
                var hero = _cast.Heroes.Build(_stage, heirs[i]);
                hero.Viewer = _camera;
                Settle(_stage, SettleSeconds);
                var b = Measure(_stage);
                _camera.fieldOfView = 30f;
                float half = b.extents.y * 1.14f + 0.05f;
                _camera.transform.position = b.center + new Vector3(-0.12f, 0.2f, 1f).normalized * (half / Mathf.Tan(15f * Mathf.Deg2Rad) + 0.5f);
                _camera.transform.LookAt(b.center);
                sheet.Put(i, 0, Shoot(sheet));

                // Below: as an enemy. The first two fell (Fallen Kin); the last two are reflected (Mirror Shade).
                ClearStage();
                var holder = new GameObject("Enemy").transform;
                holder.SetParent(_stage, false);
                if (i < 2)
                {
                    _cast.FallenKin(holder, heirs[i]);
                }
                else
                {
                    _cast.MirrorSubject = heirs[i];
                    _cast.Models.Build(holder, EnemyModels.MirrorShadeId);
                }

                Wire(_stage);
                Settle(_stage, SettleSeconds);
                Frame(View.Front, sheet.Aspect);
                sheet.Put(i, 1, Shoot(sheet));
            }

            _cast.MirrorSubject = HeroSpec.Default;
            sheet.Save("fallen_kin.png");
        }

        /// <summary>
        /// The roster as the concept sheet lays it out: a row per biome, the
        /// Knight first for scale, then the biome's four, all from one fixed
        /// camera so heights compare across the whole sheet.
        /// </summary>
        private static void Roster()
        {
            var sheet = new Sheet(5, Biomes.Length, 250, 300);
            for (int row = 0; row < Biomes.Length; row++)
            {
                var b = Biomes[row];
                Lighting(b.biome);
                for (int col = 0; col < 5; col++)
                {
                    ClearStage();
                    if (col == 0)
                    {
                        var turn = new GameObject("KnightTurn").transform;
                        turn.SetParent(_stage, false);
                        turn.localEulerAngles = new Vector3(0, 180, 0);
                        var hero = _cast.Heroes.Build(turn, HeroSpec.Default);
                        hero.Viewer = _camera;
                        Settle(_stage, SettleSeconds);
                    }
                    else
                    {
                        _cast.MirrorSubject = HeroSpec.Default;
                        Spawn(b.ids[col - 1]);
                    }

                    RosterFrame(sheet.Aspect);
                    sheet.Put(col, row, Shoot(sheet));
                }
            }

            sheet.Save("roster_knight_scale.png");
        }

        /// <summary>A fixed three-quarter camera showing a 3 m tall slice from the floor up.</summary>
        private static void RosterFrame(float aspect)
        {
            _camera.fieldOfView = 30f;
            var target = new Vector3(0, 1.3f, 0);
            float distance = 1.55f / Mathf.Tan(15f * Mathf.Deg2Rad);
            _camera.transform.position = target + new Vector3(0.42f, 0.22f, -1f).normalized * distance;
            _camera.transform.LookAt(target);
        }

        /// <summary>The elite Coffin Mimic from the front, three-quarter and back, then from the fight camera beside the hero.</summary>
        private static void MimicTurnaround()
        {
            Lighting(BiomeId.Crypt);
            var sheet = new Sheet(4, 1, 300, 420);
            ClearStage();
            var rig = Spawn("coffin-mimic");
            var outline = _cast.Elite(rig);
            outline.Viewer = _camera;
            Settle(_stage, 0.4f);
            var views = new[] { View.Front, View.ThreeQuarter, View.Back };
            for (int i = 0; i < views.Length; i++)
            {
                Frame(views[i], sheet.Aspect);
                sheet.Put(i, 0, Shoot(sheet));
            }

            ClearStage();
            FightPair("coffin-mimic", true);
            FightFrame();
            _camera.backgroundColor = BiomeThemes.For(BiomeId.Crypt, 1).Fog;
            sheet.Put(3, 0, Shoot(sheet));
            _camera.backgroundColor = Background;
            sheet.Save("mimic_elite_turnaround.png");
        }

        /// <summary>The Hexmother, the Bone Colossus, the Shade Knight and the First Keeper, each from the front, three-quarter and back.</summary>
        private static void BossTurnaround()
        {
            var bosses = new[] { EnemyCatalog.Hexmother, EnemyCatalog.Colossus, EnemyCatalog.ShadeKnight, EnemyCatalog.FirstKeeper };
            var lights = new[] { BiomeId.HexLibrary, BiomeId.OssuaryForge, BiomeId.ShadowCourt, BiomeId.Deep };
            var views = new[] { View.Front, View.ThreeQuarter, View.Back };
            var sheet = new Sheet(bosses.Length, views.Length, 300, 400);
            for (int i = 0; i < bosses.Length; i++)
            {
                Lighting(lights[i]);
                ClearStage();
                var holder = new GameObject(bosses[i].Id).transform;
                holder.SetParent(_stage, false);
                _cast.Enemy(holder, bosses[i]);
                Wire(_stage);
                Settle(_stage, SettleSeconds);
                for (int v = 0; v < views.Length; v++)
                {
                    Frame(views[v], sheet.Aspect);
                    sheet.Put(i, v, Shoot(sheet));
                }
            }

            sheet.Save("bosses_turnaround.png");
        }

        /// <summary>Renderers, shapes and per-frame cost of every new enemy, with a wind-up and a swing every second.</summary>
        private static void Benchmark()
        {
            var log = new StringBuilder("[EnemyGallery] perf:\n");
            foreach (var b in Biomes)
            {
                foreach (var id in b.ids) Measure(id, log);
            }

            foreach (var family in Commoners)
            {
                foreach (var id in family.ids) Measure(id, log, FindCommon(id));
            }

            Measure(EnemyModels.FirstKeeperId, log);
            Measure(EnemyCatalog.Hexmother.Id, log, EnemyCatalog.Hexmother);
            Measure(EnemyCatalog.Colossus.Id, log, EnemyCatalog.Colossus);
            Measure(EnemyCatalog.ShadeKnight.Id, log, EnemyCatalog.ShadeKnight);
            ClearStage();
            var elite = Spawn("crystal-golem");
            var outline = _cast.Elite(elite);
            log.Append("elite outline on crystal-golem: ").Append(outline.HullCount).Append(" hulls, ")
                .Append(elite.GetComponentsInChildren<Renderer>(true).Length).Append(" renderers in all\n");
            Debug.Log(log.ToString());
            File.WriteAllText(Path.Combine(_outDir, "enemy_perf.txt"), log.ToString());
        }

        private static void Measure(string id, StringBuilder log, EnemyDefinition boss = null)
        {
            ClearStage();
            // Building one bakes its meshes and shade: that is the hitch when it walks in.
            var build = Stopwatch.StartNew();
            var rig = boss == null ? Spawn(id, null, 0f) : SpawnDefinition(boss, 0f);
            build.Stop();
            Settle(_stage, 0.5f);
            var life = rig.GetComponent<EnemyLife>();
            var model = rig.GetComponent<HeroModel>();
            int renderers = rig.GetComponentsInChildren<Renderer>(true).Length;
            const int frames = 2000;
            for (int i = 0; i < 120; i++)
            {
                rig.Tick(1f / 120f);
                if (life != null) life.Tick(1f / 120f);
                if (model != null) model.Tick(1f / 120f);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < frames; i++)
            {
                if (i % 120 == 0) rig.windup = 1f;
                if (i % 120 == 60)
                {
                    rig.windup = 0f;
                    rig.Swing(1f);
                    rig.Lunge(0.8f);
                }

                rig.Tick(1f / 120f);
                if (life != null) life.Tick(1f / 120f);
                if (model != null) model.Tick(1f / 120f);
            }

            watch.Stop();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            double micro = watch.Elapsed.TotalMilliseconds * 1000.0 / frames;
            int vertices = 0;
            foreach (var filter in rig.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh != null) vertices += filter.sharedMesh.vertexCount;
            }

            log.Append(id).Append(": ").Append(renderers).Append(" renderers, ").Append(vertices).Append(" verts, ")
                .Append(life != null ? life.Count : 0).Append(" idle motions, ").Append(micro.ToString("F1")).Append(" us/frame, ")
                .Append(allocated).Append(" B alloc, built in ").Append(build.Elapsed.TotalMilliseconds.ToString("F1")).Append(" ms")
                .Append(rig.weaponTip != null ? ", tip" : "").Append(rig.castOrigin != null ? ", cast" : "")
                .Append(rig.weakSpot != null ? ", weak spot" : "").Append('\n');
        }

        // ---------- Rendering ----------

        private static HashSet<string> ReadFilter()
        {
            var only = ReadArg("-enemyOnly");
            return only == null ? null : new HashSet<string>(only.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>The value after <paramref name="flag"/> on the command line, or null.</summary>
        private static string ReadArg(string flag)
        {
            var args = GalleryArgs.All;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == flag) return args[i + 1];
            }

            return null;
        }

        private static bool Wanted(string name)
        {
            if (_only == null) return true;
            if (_only.Contains(name)) return true;
            if (name == "biomes")
            {
                foreach (var b in Biomes)
                {
                    if (_only.Contains(b.name)) return true;
                }
            }

            return false;
        }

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
                Debug.Log("[EnemyGallery] wrote " + name + " (" + _cols + "x" + _rows + ")");
            }
        }
    }
}
