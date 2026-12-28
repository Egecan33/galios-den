using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using GaliosDen.Core.Gear;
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
    /// The figures up close and at the distance they are fought at, in the light
    /// of the places they stand in: every hero class from the fight camera's side,
    /// the front and the back, faces at portrait size, three tiers of gear, every
    /// enemy, the bosses with their heads, and real corridors through the fight
    /// camera. It also weighs them: vertices, renderers and the time each takes to
    /// build. Run it from an EditMode test (<c>FigureSheets</c>, set
    /// <c>GALIOS_FIGURES</c>) or from the menu; a request is a list of sheets
    /// separated by semicolons, each with its own list after a colon:
    /// <c>heroes; faces; tiers; roster:people,crypt; close:grump,wisp; bosses; fight:knight/skeletons/Crypt; stats</c>.
    /// </summary>
    public static class FigureStudio
    {
        private const string ArtPath = "Assets/GaliosDen/Resources/GameArt.asset";
        private const float Step = 1f / 60f;
        private const float SettleSeconds = 1.3f;
        private const float HeroZ = 40f;

        private static readonly Color Background = Palette.Hex(0x2B2140);

        private static readonly HeroClassId[] Classes =
        {
            HeroClassId.Knight, HeroClassId.Duelist, HeroClassId.Brute, HeroClassId.Alchemist, HeroClassId.Bard,
        };

        /// <summary>The families an enemy sheet can ask for, each in the light of the place it is met in most.</summary>
        private static readonly (string name, BiomeId biome, string[] ids)[] Families =
        {
            ("undead", BiomeId.Crypt, new[] { "skeletons", "zombie", "baby-zombie", "ghoul", "vampire" }),
            ("beasts", BiomeId.Crypt, new[] { "craving-giant-rat", "silver-rat", "gold-rat", "oversized-spider", "ninja-flamingo", "giant-penguin" }),
            ("spirits", BiomeId.Crypt, new[] { "wisp", "phantom", "dancing-demons" }),
            ("people", BiomeId.ShadowCourt, new[] { "raging-warrior", "faceless-assassin", "slasher", "warden", "con-man", "wanderer", "yourself-but-better" }),
            ("robes", BiomeId.HexLibrary, new[] { "shock-wizard", "earth-wizard", "fire-wizard", "windcaster-wizard", "servant", "monk" }),
            ("brutes", BiomeId.OssuaryForge, new[] { "hungry-cyclops", "grump", "mutant" }),
            ("crypt", BiomeId.Crypt, new[] { "gravedigger", "coffin-mimic", "candle-wraith", "bone-hound" }),
            ("library", BiomeId.HexLibrary, new[] { "ink-imp", "librarian-lich", "living-tome", "crystal-golem" }),
            ("forge", BiomeId.OssuaryForge, new[] { "forge-golem", "ember-bats", "chain-jailer", "slag-slime" }),
            ("court", BiomeId.ShadowCourt, new[] { "masked-courtier", "royal-executioner", "twin-shadows", "crossbow-guard" }),
            ("deep", BiomeId.Deep, new[] { "abyss-eye", "rust-sentinel", "den-leech", "mirror-shade" }),
        };

        private static readonly (EnemyDefinition boss, BiomeId biome)[] Bosses =
        {
            (EnemyCatalog.Galio, BiomeId.Crypt), (EnemyCatalog.Hexmother, BiomeId.HexLibrary), (EnemyCatalog.Colossus, BiomeId.OssuaryForge),
            (EnemyCatalog.ShadeKnight, BiomeId.ShadowCourt), (EnemyCatalog.FirstKeeper, BiomeId.Deep),
        };

        private static string _outDir;
        private static Camera _camera;
        private static Light _key;
        private static GameArt _art;
        private static CastBuilder _cast;
        private static Transform _stage;

        [MenuItem("Galio's Den/Render Figure Studio")]
        public static void RunAll() => Run("heroes; faces; tiers; roster; bosses; fight; stats", "figures");

        /// <summary>Renders the asked sheets into <c>Gallery/&lt;folder&gt;</c>.</summary>
        public static void Run(string request, string folder)
        {
            _outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", folder));
            Directory.CreateDirectory(_outDir);
            int lights = QualitySettings.pixelLightCount;
            var shadows = QualitySettings.shadows;
            try
            {
                Render(request);
            }
            finally
            {
                QualitySettings.pixelLightCount = lights;
                QualitySettings.shadows = shadows;
            }
        }

        private static void Render(string request)
        {
            foreach (string part in request.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] words = part.Trim().Split(new[] { ':' }, 2);
                string[] list = words.Length > 1 ? words[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries) : new string[0];
                if (words[0] != "fight") Studio();
                switch (words[0])
                {
                    case "heroes": Heroes(list); break;
                    case "big": Big(list); break;
                    case "faces": Faces(list); break;
                    case "tiers": Tiers(); break;
                    case "genes": Genes(list); break;
                    case "roster": Roster(list); break;
                    case "close": Close(list); break;
                    case "bosses": BossSheet(); break;
                    case "fight": Fight(list); break;
                    case "stats": Stats(); break;
                    default: throw new ArgumentException("No such sheet: " + words[0]);
                }
            }
        }

        // ---------- Stage ----------

        private static void Studio()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _art = AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath);
            var kit = new ModelKit(_art);
            _cast = new CastBuilder(kit);
            QualitySettings.pixelLightCount = 4;
            QualitySettings.shadows = ShadowQuality.Disable;
            _key = new GameObject("Moonlight").AddComponent<Light>();
            _key.type = LightType.Directional;
            _key.shadows = LightShadows.None;
            _key.renderMode = LightRenderMode.ForcePixel;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.22f, 0.32f);
            RenderSettings.fog = false;
            var torch = new GameObject("Torch").AddComponent<Light>();
            torch.type = LightType.Point;
            torch.color = Palette.Torch;
            torch.intensity = 0.8f;
            torch.range = 8f;
            torch.renderMode = LightRenderMode.ForcePixel;
            torch.transform.position = new Vector3(-2.4f, 2.4f, -1.2f);
            kit.Can(null, new Vector3(0, -0.05f, 0), new Vector3(60f, 0.05f, 60f), Palette.StoneDark).name = "Floor";
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Background;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 80f;
            _camera.allowHDR = false;
            _camera.enabled = false;
            _stage = new GameObject("Stage").transform;
            Light(BiomeId.Crypt);
        }

        private static void Light(BiomeId biome)
        {
            var theme = BiomeThemes.For(biome, 1);
            _key.color = theme.Key;
            _key.intensity = Mathf.Max(0.75f, theme.KeyIntensity);
            _key.transform.rotation = Quaternion.Euler(theme.KeyEuler);
            Shader.SetGlobalColor("_GD_AmbientTop", theme.AmbientTop);
            Shader.SetGlobalColor("_GD_AmbientBottom", theme.AmbientBottom);
            Shader.SetGlobalColor("_GD_RimColor", theme.Rim);
        }

        private static void Clear()
        {
            for (int i = _stage.childCount - 1; i >= 0; i--) Object.DestroyImmediate(_stage.GetChild(i).gameObject);
        }

        private static void Settle(Transform root, float seconds)
        {
            foreach (var life in root.GetComponentsInChildren<EnemyLife>(true)) life.Viewer = _camera;
            foreach (var model in root.GetComponentsInChildren<HeroModel>(true)) model.Viewer = _camera;
            var rigs = root.GetComponentsInChildren<CharacterRig>(true);
            var lives = root.GetComponentsInChildren<EnemyLife>(true);
            var models = root.GetComponentsInChildren<HeroModel>(true);
            for (float t = 0; t < seconds; t += Step)
            {
                foreach (var r in rigs) r.Tick(Step);
                foreach (var m in models) m.Tick(Step);
                foreach (var l in lives) l.Tick(Step);
            }
        }

        private static HeroModel Hero(Transform parent, HeroClassId heroClass, Look look, IReadOnlyList<GeneId> genes = null, int tier = 0)
        {
            var model = _cast.Heroes.Build(parent, heroClass, genes, look);
            if (tier > 0) model.WearLooks(Loadout(heroClass, tier));
            Settle(model.transform, SettleSeconds);
            model.PrewarmEffects(1.5f);
            return model;
        }

        /// <summary>What each class would plausibly wear at a tier: 1 common and uncommon finds, 2 rare and epic, 3 a full set of legendaries.</summary>
        private static GearLook[] Loadout(HeroClassId heroClass, int tier)
        {
            int c = Array.IndexOf(Classes, heroClass);
            string weapon = new[] { "sword", "dagger", "axe", "hammer", "whip" }[c];
            string[] armor = { "mail", "leather", "scale", "robe", "leather" };
            string[] better = { "plate", "leather", "scale", "robe", "mail" };
            string[] helm = { "cap", "cap", "hood", "hood", "cap" };
            string[] betterHelm = { "helm", "hood", "helm", "hood", "crown" };
            string[] boots = { "boots", "sandals", "wraps", "slippers", "boots" };
            var rarity = tier == 1 ? GearRarity.Common : tier == 2 ? GearRarity.Rare : GearRarity.Legendary;
            var looks = new List<GearLook>
            {
                new GearLook(GearSlot.Weapon, weapon, rarity, false, tier),
                new GearLook(GearSlot.Armor, tier == 1 ? armor[c] : better[c], rarity, false, tier),
                new GearLook(GearSlot.Boots, tier == 3 ? "greaves" : boots[c], rarity, false, tier),
            };
            if (tier > 1) looks.Add(new GearLook(GearSlot.Helm, tier == 3 ? "crown" : betterHelm[c], rarity, false, tier));
            if (tier == 3) looks.Add(new GearLook(GearSlot.Charm, "flame", rarity));
            return looks.ToArray();
        }

        private static CharacterRig Enemy(Transform parent, string id)
        {
            var holder = new GameObject(id).transform;
            holder.SetParent(parent, false);
            var rig = _cast.Enemy(holder, Definition(id));
            Settle(holder, SettleSeconds);
            return rig;
        }

        private static EnemyDefinition Definition(string id)
        {
            foreach (var pair in Bosses)
            {
                if (pair.boss.Id == id) return pair.boss;
            }

            return EnemyCatalog.Find(id) ?? new EnemyDefinition(id, id, Archetype.Humanoid, EnemyKind.Common);
        }

        private static void Aim(Vector3 from, Vector3 at, float fov)
        {
            _camera.fieldOfView = fov;
            _camera.transform.position = from;
            _camera.transform.LookAt(at);
        }

        private static Bounds Measure(Transform root)
        {
            bool any = false;
            var bounds = new Bounds(root.position + Vector3.up, Vector3.one * 0.5f);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r.name == "BlobShadow" || r.name == "Halo" || r is ParticleSystemRenderer) continue;
                if (r.sharedMaterial == _art.glowAdditive || r.sharedMaterial == _art.glowAlpha) continue;
                if (!any) bounds = r.bounds;
                else bounds.Encapsulate(r.bounds);
                any = true;
            }

            return bounds;
        }

        /// <summary>Fills the cell with whatever stands under <paramref name="root"/>, seen from <paramref name="way"/>.</summary>
        private static void Fit(Transform root, Vector3 way, float aspect)
        {
            var b = Measure(root);
            _camera.fieldOfView = 30f;
            float half = Mathf.Max(b.extents.y, Mathf.Max(b.extents.x, b.extents.z) / aspect) * 1.08f + 0.04f;
            float distance = half / Mathf.Tan(15f * Mathf.Deg2Rad) + Mathf.Max(b.extents.x, b.extents.z);
            _camera.transform.position = b.center + way.normalized * distance;
            _camera.transform.LookAt(b.center);
        }

        private static readonly Vector3 Front = new Vector3(0.14f, 0.16f, -1f);
        private static readonly Vector3 Quarter = new Vector3(0.75f, 0.28f, -0.72f);
        private static readonly Vector3 Back = new Vector3(-0.2f, 0.24f, 1f);

        // ---------- Sheets ----------

        private static readonly Look[] Folk =
        {
            new Look(1, 2, (int)HairStyle.Short, (int)BeardStyle.None, 0, 0),
            new Look(3, 1, (int)HairStyle.Ponytail, (int)BeardStyle.None, 2, 1),
            new Look(5, 0, (int)HairStyle.Braids, (int)BeardStyle.Full, 0, 2),
            new Look(2, 4, (int)HairStyle.Curly, (int)BeardStyle.None, 3, 3),
            new Look(6, 0, (int)HairStyle.Long, (int)BeardStyle.None, 1, 4),
            new Look(0, 5, (int)HairStyle.Long, (int)BeardStyle.None, 3, 5),
            new Look(7, 0, (int)HairStyle.Curly, (int)BeardStyle.Stubble, 0, 6),
            new Look(4, 3, (int)HairStyle.Shaved, (int)BeardStyle.Long, 4, 7),
            new Look(1, 3, (int)HairStyle.Braids, (int)BeardStyle.None, 2, 1),
            new Look(2, 6, (int)HairStyle.Short, (int)BeardStyle.Full, 4, 4),
        };

        /// <summary>The five classes: how the fight camera sees them, from the front and from straight behind.</summary>
        private static void Heroes(string[] only)
        {
            var sheet = new Sheet(Classes.Length, 3, 380, 500);
            for (int c = 0; c < Classes.Length; c++)
            {
                Clear();
                Hero(_stage, Classes[c], Folk[c]);
                Aim(new Vector3(0.7f, 2.35f, -4.0f), new Vector3(0, 1.06f, 0), 34f);
                sheet.Put(c, 0, Shoot(sheet));
                Aim(new Vector3(1.5f, 1.5f, 4.9f), new Vector3(0, 1.06f, 0), 30f);
                sheet.Put(c, 1, Shoot(sheet));
                Aim(new Vector3(0f, 1.6f, -5.2f), new Vector3(0, 1.06f, 0), 30f);
                sheet.Put(c, 2, Shoot(sheet));
            }

            sheet.Save("heroes.png");
        }

        /// <summary>One or a few heirs, large: Knight, or Knight+2 for a tier of gear. Behind, front, side and the head from behind.</summary>
        private static void Big(string[] list)
        {
            var sheet = new Sheet(4, list.Length, 460, 600);
            for (int i = 0; i < list.Length; i++)
            {
                string[] who = list[i].Trim().Split('+');
                int c = Array.IndexOf(Classes, (HeroClassId)Enum.Parse(typeof(HeroClassId), who[0]));
                Clear();
                var model = Hero(_stage, Classes[c], Folk[who.Length > 2 ? int.Parse(who[2]) : c], null, who.Length > 1 ? int.Parse(who[1]) : 0);
                Aim(new Vector3(0.7f, 2.35f, -4.0f), new Vector3(0, 1.12f, 0), 33f);
                sheet.Put(0, i, Shoot(sheet));
                Aim(new Vector3(1.5f, 1.5f, 4.9f), new Vector3(0, 1.1f, 0), 27f);
                sheet.Put(1, i, Shoot(sheet));
                Aim(new Vector3(-4.6f, 1.5f, -1.2f), new Vector3(0, 1.1f, 0), 27f);
                sheet.Put(2, i, Shoot(sheet));
                var head = model.Rig.head.position + new Vector3(0, 0.1f, 0);
                Aim(head + new Vector3(0.5f, 0.75f, -2.4f), head, 30f);
                sheet.Put(3, i, Shoot(sheet));
            }

            sheet.Save("big.png");
        }

        /// <summary>Ten heirs at portrait size, two of each class, as the treasure job photographs them.</summary>
        private static void Faces(string[] only)
        {
            var sheet = new Sheet(5, 2, 380, 380);
            for (int i = 0; i < Folk.Length; i++)
            {
                Clear();
                var model = Hero(_stage, Classes[i % 5], Folk[i]);
                var head = model.Rig.head.position + new Vector3(0, 0.16f, 0);
                Aim(head + new Vector3(0.62f, 0.12f, 2.5f), head, 25f);
                sheet.Put(i % 5, i / 5, Shoot(sheet));
            }

            sheet.Save("faces.png");
        }

        /// <summary>Every gene on its own, worn by the named classes (the knight without a name): from behind, then from the front.</summary>
        private static void Genes(string[] classes)
        {
            var genes = (GeneId[])Enum.GetValues(typeof(GeneId));
            const int across = 10;
            int rows = (genes.Length + across - 1) / across;
            foreach (string name in classes.Length > 0 ? classes : new[] { nameof(HeroClassId.Knight) })
            {
                var heroClass = (HeroClassId)Enum.Parse(typeof(HeroClassId), name.Trim());
                var look = Folk[Array.IndexOf(Classes, heroClass)];
                var back = new Sheet(across, rows, 240, 320);
                var front = new Sheet(across, rows, 240, 320);
                for (int i = 0; i < genes.Length; i++)
                {
                    Clear();
                    Hero(_stage, heroClass, look, new[] { genes[i] });
                    Aim(new Vector3(0.7f, 2.35f, -4.0f), new Vector3(0, 1.12f, 0), 36f);
                    back.Put(i % across, i / across, Shoot(back));
                    Aim(new Vector3(1.5f, 1.5f, 4.9f), new Vector3(0, 1.12f, 0), 29f);
                    front.Put(i % across, i / across, Shoot(front));
                }

                back.Save("genes-" + name.Trim() + "-back.png");
                front.Save("genes-" + name.Trim() + "-front.png");
            }
        }

        /// <summary>Every class in three tiers of gear, from behind and from the front.</summary>
        private static void Tiers()
        {
            var sheet = new Sheet(Classes.Length * 2, 3, 250, 340);
            for (int c = 0; c < Classes.Length; c++)
            {
                for (int tier = 1; tier <= 3; tier++)
                {
                    Clear();
                    Hero(_stage, Classes[c], Folk[c], null, tier);
                    Aim(new Vector3(0.7f, 2.35f, -4.2f), new Vector3(0, 1.06f, 0), 34f);
                    sheet.Put(c * 2, tier - 1, Shoot(sheet));
                    Aim(new Vector3(1.3f, 1.5f, 5.3f), new Vector3(0, 1.06f, 0), 30f);
                    sheet.Put(c * 2 + 1, tier - 1, Shoot(sheet));
                }
            }

            sheet.Save("tiers.png");
        }

        /// <summary>Every enemy in one light and one size of cell, ten to a row; or only the named families, larger and from two sides.</summary>
        private static void Roster(string[] families)
        {
            if (families.Length > 0)
            {
                foreach (var family in Families)
                {
                    if (Array.IndexOf(families, family.name) >= 0) Views("roster-" + family.name, family.ids, id => family.biome);
                }

                return;
            }

            var all = new List<(string id, BiomeId biome)>();
            foreach (var family in Families)
            {
                foreach (string id in family.ids) all.Add((id, family.biome));
            }

            var sheet = new Sheet(10, (all.Count + 9) / 10, 190, 230);
            for (int i = 0; i < all.Count; i++)
            {
                Clear();
                Light(all[i].biome);
                Enemy(_stage, all[i].id);
                Fit(_stage, new Vector3(0.4f, 0.22f, -1f), sheet.Aspect);
                sheet.Put(i % 10, i / 10, Shoot(sheet));
            }

            sheet.Save("roster.png");
        }

        private static void Close(string[] ids) => Views("close", ids, BiomeOf);

        private static void Views(string name, string[] ids, Func<string, BiomeId> biome)
        {
            var sheet = new Sheet(ids.Length, 3, 340, 400);
            for (int i = 0; i < ids.Length; i++)
            {
                Clear();
                Light(biome(ids[i]));
                Enemy(_stage, ids[i]);
                Fit(_stage, Front, sheet.Aspect);
                sheet.Put(i, 0, Shoot(sheet));
                Fit(_stage, Quarter, sheet.Aspect);
                sheet.Put(i, 1, Shoot(sheet));
                Fit(_stage, Back, sheet.Aspect);
                sheet.Put(i, 2, Shoot(sheet));
            }

            sheet.Save(name + ".png");
        }

        private static BiomeId BiomeOf(string id)
        {
            foreach (var family in Families)
            {
                if (Array.IndexOf(family.ids, id) >= 0) return family.biome;
            }

            foreach (var pair in Bosses)
            {
                if (pair.boss.Id == id) return pair.biome;
            }

            return BiomeId.Deep;
        }

        /// <summary>The five bosses: front, three-quarter, back, and the head as a photograph would frame it.</summary>
        private static void BossSheet()
        {
            var sheet = new Sheet(Bosses.Length, 4, 340, 420);
            for (int i = 0; i < Bosses.Length; i++)
            {
                Clear();
                Light(Bosses[i].biome);
                var rig = Enemy(_stage, Bosses[i].boss.Id);
                Fit(_stage, Front, sheet.Aspect);
                sheet.Put(i, 0, Shoot(sheet));
                Fit(_stage, Quarter, sheet.Aspect);
                sheet.Put(i, 1, Shoot(sheet));
                Fit(_stage, Back, sheet.Aspect);
                sheet.Put(i, 2, Shoot(sheet));
                float scale = rig.transform.lossyScale.x;
                var head = rig.head != null ? rig.head.position + Vector3.up * 0.12f * scale : rig.focus.position;
                Aim(head + new Vector3(0.7f, 0.15f, -2.9f) * scale, head, 28f);
                sheet.Put(i, 3, Shoot(sheet));
            }

            sheet.Save("bosses.png");
        }

        // ---------- The fight, in its corridor ----------

        private static readonly string[] DefaultFights =
        {
            "Knight/skeletons/Crypt", "Duelist/librarian-lich/HexLibrary", "Brute/hungry-cyclops/OssuaryForge", "Alchemist/royal-executioner/ShadowCourt", "Bard/abyss-eye/Deep",
            "Knight/galio/Crypt", "Duelist/hexmother/HexLibrary", "Brute/colossus/OssuaryForge", "Alchemist/shade-knight/ShadowCourt", "Bard/first-keeper/Deep",
        };

        /// <summary>
        /// Class/enemy/place, with the tier of gear after a plus sign (Knight+3/grump/Forge): the fight camera
        /// at 390x844, drawn at twice that size, five to a strip.
        /// </summary>
        private static void Fight(string[] list)
        {
            if (list.Length == 0) list = DefaultFights;
            Studio();
            Object.DestroyImmediate(_camera.gameObject);
            Object.DestroyImmediate(GameObject.Find("Floor"));
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) Object.DestroyImmediate(light.gameObject);
            _camera = WorldGallery.CreateCamera();
            WorldGallery.CreateKeyLight();
            var rig = _camera.GetComponent<CameraRig>();
            var world = new GameObject("World").transform;
            var fxRoot = new GameObject("Fx").transform;
            fxRoot.SetParent(world, false);
            var kit = new ModelKit(_art);
            var dungeon = new GameObject("Dungeon").AddComponent<DungeonView>();
            dungeon.transform.SetParent(world, false);
            dungeon.Initialise(kit, new FxFactory(_art, fxRoot));
            _stage = new GameObject("Fighters").transform;
            int columns = Mathf.Min(5, list.Length);
            var sheet = new Sheet(columns, (list.Length + columns - 1) / columns, 390, 844);
            for (int i = 0; i < list.Length; i++)
            {
                string[] words = list[i].Trim().Split('/');
                string[] who = words[0].Split('+');
                var biome = (BiomeId)Enum.Parse(typeof(BiomeId), words[2]);
                dungeon.Hall.Hide();
                dungeon.Rooms.Hide();
                dungeon.SetBiome(biome, BiomeThemes.For(biome).Floor, true);
                dungeon.Follow(HeroZ);
                Clear();
                var hero = new GameObject("Hero").transform;
                hero.SetParent(_stage, false);
                hero.position = new Vector3(0, 0, HeroZ);
                var heroClass = (HeroClassId)Enum.Parse(typeof(HeroClassId), who[0]);
                Hero(hero, heroClass, Folk[Array.IndexOf(Classes, heroClass)], null, who.Length > 1 ? int.Parse(who[1]) : 0);
                var enemy = new GameObject("Enemy").transform;
                enemy.SetParent(_stage, false);
                var model = Enemy(enemy, words[1]);
                float scale = model.transform.lossyScale.x;
                enemy.position = new Vector3(0, 0, HeroZ + 2.25f + Mathf.Max(0f, scale - 1f) * 1.1f);
                Settle(enemy, 0.3f);
                bool boss = EnemyCatalog.Find(words[1]) is EnemyDefinition d && d.Kind != EnemyKind.Common && d.Archetype != Archetype.Rat;
                WorldAtmosphere.Current.Snap();
                foreach (var motion in Object.FindObjectsByType<WorldMotion>(FindObjectsSortMode.InstanceID)) motion.Sample(3.7f);
                foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.InstanceID)) ps.Simulate(3.7f, false, true, true);
                var at = new Vector3(0, 0, HeroZ);
                var wide = boss ? new Vector3(0.2f, 1.0f, -1.8f) : Vector3.zero;
                Aim(at + rig.fightOffset + wide, at + rig.fightLookAhead + (boss ? new Vector3(0, 0.65f, 1f) : Vector3.zero), rig.fightFov + (boss ? 4f : 0f));
                sheet.Put(i % columns, i / columns, Shoot(sheet));
            }

            sheet.Save("fight.png");
        }

        // ---------- Weight ----------

        /// <summary>Vertices, renderers and build time (the best of five, warm) of every figure, as a table to compare two builds with.</summary>
        private static void Stats()
        {
            var log = new StringBuilder("figure,vertices,triangles,renderers,build_ms\n");
            foreach (var heroClass in Classes)
            {
                foreach (int tier in new[] { 0, 3 })
                {
                    int t = tier;
                    var c = heroClass;
                    Weigh(heroClass + (tier > 0 ? "+3" : ""), log, () =>
                    {
                        var model = _cast.Heroes.Build(_stage, c, null, Folk[1]);
                        if (t > 0) model.WearLooks(Loadout(c, t));
                    });
                }
            }

            foreach (var family in Families)
            {
                foreach (string id in family.ids)
                {
                    string name = id;
                    Weigh(id, log, () => _cast.Enemy(_stage, Definition(name)));
                }
            }

            foreach (var pair in Bosses)
            {
                var boss = pair.boss;
                Weigh(boss.Id, log, () => _cast.Enemy(_stage, boss));
            }

            File.WriteAllText(Path.Combine(_outDir, "stats.csv"), log.ToString());
        }

        private static void Weigh(string name, StringBuilder log, Action build)
        {
            double best = double.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                Clear();
                var watch = Stopwatch.StartNew();
                build();
                watch.Stop();
                if (i > 0) best = Math.Min(best, watch.Elapsed.TotalMilliseconds);
            }

            int vertices = 0;
            long triangles = 0;
            foreach (var filter in _stage.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                vertices += filter.sharedMesh.vertexCount;
                triangles += filter.sharedMesh.GetIndexCount(0) / 3;
            }

            int renderers = _stage.GetComponentsInChildren<Renderer>(true).Length;
            log.Append(name).Append(',').Append(vertices).Append(',').Append(triangles).Append(',').Append(renderers).Append(',').Append(best.ToString("F2")).Append('\n');
            Clear();
        }

        // ---------- Pictures ----------

        /// <summary>One cell, drawn at twice its size with four samples a pixel and boxed down.</summary>
        private static Color32[] Shoot(Sheet sheet)
        {
            int w = sheet.CellWidth * 2;
            int h = sheet.CellHeight * 2;
            var msaa = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var flat = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            _camera.aspect = (float)w / h;
            _camera.targetTexture = msaa;
            _camera.Render();
            _camera.targetTexture = null;
            Graphics.Blit(msaa, flat);
            var previous = RenderTexture.active;
            RenderTexture.active = flat;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(flat);
            msaa.Release();
            Object.DestroyImmediate(msaa);
            var src = tex.GetPixels32();
            Object.DestroyImmediate(tex);
            var dst = new Color32[sheet.CellWidth * sheet.CellHeight];
            for (int y = 0; y < sheet.CellHeight; y++)
            {
                for (int x = 0; x < sheet.CellWidth; x++)
                {
                    int i = y * 2 * w + x * 2;
                    Color32 a = src[i], b = src[i + 1], c = src[i + w], d = src[i + w + 1];
                    dst[y * sheet.CellWidth + x] = new Color32((byte)((a.r + b.r + c.r + d.r) / 4), (byte)((a.g + b.g + c.g + d.g) / 4), (byte)((a.b + b.b + c.b + d.b) / 4), 255);
                }
            }

            return dst;
        }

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
                for (int i = 0; i < _pixels.Length; i++) _pixels[i] = new Color32(10, 8, 16, 255);
            }

            public int CellWidth { get; }

            public int CellHeight { get; }

            public float Aspect => (float)CellWidth / CellHeight;

            public void Put(int col, int row, Color32[] cell)
            {
                int x0 = Gap + col * (CellWidth + Gap);
                int y0 = _height - (row + 1) * (CellHeight + Gap);
                for (int y = 0; y < CellHeight; y++) Array.Copy(cell, y * CellWidth, _pixels, (y0 + y) * _width + x0, CellWidth);
            }

            public void Save(string name)
            {
                var tex = new Texture2D(_width, _height, TextureFormat.RGB24, false);
                tex.SetPixels32(_pixels);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(_outDir, name), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Debug.Log("[FigureStudio] wrote " + name);
            }
        }
    }
}
