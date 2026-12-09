using System;
using System.Collections.Generic;
using System.IO;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace GaliosDen.Editor
{
    /// <summary>
    /// The gear sheets: every weapon, armor, helm, pair of boots, charm and
    /// the ring on a hero, the five rarities and the broken look of one item
    /// in each slot, a full Legendary loadout on every class, gene-changed
    /// heirs in gear, and every item as a loose prop. Written to
    /// <c>unity/Gallery/gear/</c>, or to the folder given with <c>-gearOut</c>.
    /// Run: <c>Unity -batchmode -quit -projectPath unity -executeMethod GaliosDen.Editor.HeroGallery.Gear -gearOut &lt;folder&gt;</c>
    /// </summary>
    public static partial class HeroGallery
    {
        private static readonly string[] WeaponKeys = { "sword", "axe", "spear", "dagger", "hammer", "whip" };
        private static readonly string[] ArmorKeys = { "leather", "mail", "plate", "robe", "scale" };
        private static readonly string[] HelmKeys = { "cap", "helm", "hood", "crown" };
        private static readonly string[] BootKeys = { "boots", "sandals", "slippers", "greaves", "wraps" };
        private static readonly string[] CharmKeys = { "tooth", "coin", "vial", "herb", "flame", "bead", "hourglass", "metronome" };

        /// <summary>Closer camera placements than <see cref="View"/> has, for one part of the hero.</summary>
        private enum Close
        {
            HeadBack,
            HeadFront,
            LegsBack,
            LegsFront,
            Hip,
            Hand,
            WeaponBack,
        }

        [MenuItem("Galio's Den/Render Gear Gallery")]
        public static void Gear()
        {
            try
            {
                Setup("gear");
                string folder = Argument("-gearOut");
                if (!string.IsNullOrEmpty(folder))
                {
                    _outDir = Path.GetFullPath(folder);
                    Directory.CreateDirectory(_outDir);
                }

                GearWeapons();
                GearArmors();
                GearHelms();
                GearBoots();
                GearCharms();
                GearTrims();
                GearBroken();
                GearLoadouts();
                GearHeirs();
                GearProps();
                GearCounts();
                Debug.Log("[HeroGallery] gear done: " + _outDir);
            }
            catch (Exception e)
            {
                Debug.LogError("[HeroGallery] gear failed: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // ---------- Helpers ----------

        private static void AimClose(Close view, float hip = 0.7f)
        {
            Vector3 from;
            Vector3 at;
            float fov = 30f;
            switch (view)
            {
                case Close.HeadBack: from = new Vector3(0.75f, hip + 1.75f, -2.5f); at = new Vector3(0, hip + 0.98f, 0); fov = 28f; break;
                case Close.HeadFront: from = new Vector3(0.6f, hip + 1.25f, 2.7f); at = new Vector3(0, hip + 0.98f, 0); fov = 28f; break;
                case Close.LegsBack: from = new Vector3(0.8f, 1.25f, -2.3f); at = new Vector3(0, 0.3f, 0); fov = 28f; break;
                case Close.LegsFront: from = new Vector3(0.9f, 0.95f, 2.3f); at = new Vector3(0, 0.3f, 0); fov = 28f; break;
                case Close.Hip: from = new Vector3(1.5f, hip + 0.75f, -1.9f); at = new Vector3(0.32f, hip + 0.02f, -0.05f); fov = 24f; break;
                case Close.Hand: from = new Vector3(1.7f, hip + 0.5f, -1.2f); at = new Vector3(0.5f, hip + 0.08f, 0.12f); fov = 20f; break;
                default: from = new Vector3(2.7f, 1.9f, -2.2f); at = new Vector3(0.4f, 1.05f, 0.45f); break;
            }

            _camera.fieldOfView = fov;
            _camera.transform.position = from;
            _camera.transform.LookAt(at);
        }

        private static GearLook L(GearSlot slot, string key, GearRarity rarity = GearRarity.Rare, bool broken = false, int tone = 0) =>
            new GearLook(slot, key, rarity, broken, tone);

        /// <summary>Dresses the model and lets it settle again, so the sheet shows the dressed hero at rest.</summary>
        private static void Dress(HeroModel model, params GearLook[] looks)
        {
            model.WearLooks(looks);
            Advance(model, 0.2f);
            model.PrewarmEffects(1.5f);
        }

        /// <summary>The first base in the catalog with this model, as an item of the given rarity.</summary>
        private static GearItem Item(GearSlot slot, string key, GearRarity rarity)
        {
            foreach (var info in GearCatalog.For(slot))
            {
                if (info.ModelKey == key) return new GearItem(info, rarity);
            }

            throw new InvalidOperationException("No base with model " + key + " in " + slot);
        }

        // ---------- Sheets ----------

        /// <summary>The class weapon and the six worn ones: at the fight camera's size, closer from behind, on a brute, from the front and from the weapon side.</summary>
        private static void GearWeapons()
        {
            var sheet = new Sheet(7, 5, 230, 330);
            var rows = new[] { HeroClassId.Knight, HeroClassId.Knight, HeroClassId.Brute, HeroClassId.Duelist, HeroClassId.Bard };
            for (int row = 0; row < rows.Length; row++)
            {
                var model = Hero(rows[row], null, BaseLook, BaseParent);
                for (int i = 0; i <= WeaponKeys.Length; i++)
                {
                    if (i == 0) Dress(model);
                    else Dress(model, L(GearSlot.Weapon, WeaponKeys[i - 1], (GearRarity)((i - 1) % GearRarities.Count), false, i % GearLook.Tones));
                    if (row == 0) Aim(View.Fight);
                    else if (row == 3) Aim(View.Front);
                    else if (row == 4) AimClose(Close.WeaponBack);
                    else Aim(View.Behind);
                    sheet.Put(i, row, Label(Shoot(sheet), sheet, Short(rows[row]) + " " + (i == 0 ? "class" : WeaponKeys[i - 1])));
                }
            }

            sheet.Save("gear-weapons.png");
        }

        /// <summary>No armor and the five armors, from behind and from the front; then every class at the fight camera's size.</summary>
        private static void GearArmors()
        {
            var sheet = new Sheet(6, 4, 260, 360);
            var rows = new[] { HeroClassId.Knight, HeroClassId.Knight, HeroClassId.Bard, HeroClassId.Bard };
            for (int row = 0; row < rows.Length; row++)
            {
                var model = Hero(rows[row], null, BaseLook, BaseParent);
                for (int i = 0; i <= ArmorKeys.Length; i++)
                {
                    if (i == 0) Dress(model);
                    else Dress(model, L(GearSlot.Armor, ArmorKeys[i - 1], (GearRarity)(i - 1), false, (i - 1) % GearLook.Tones));
                    Aim(row % 2 == 0 ? View.Behind : View.Front);
                    sheet.Put(i, row, Label(Shoot(sheet), sheet, Short(rows[row]) + " " + (i == 0 ? "none" : ArmorKeys[i - 1])));
                }
            }

            sheet.Save("gear-armor.png");

            var fight = new Sheet(6, 5, 210, 330);
            for (int c = 0; c < AllClasses.Length; c++)
            {
                var model = Hero(AllClasses[c], null, BaseLook, BaseParent);
                for (int i = 0; i <= ArmorKeys.Length; i++)
                {
                    if (i == 0) Dress(model);
                    else Dress(model, L(GearSlot.Armor, ArmorKeys[i - 1], GearRarity.Rare, false, c % GearLook.Tones));
                    Aim(View.Fight);
                    fight.Put(i, c, Label(Shoot(fight), fight, Short(AllClasses[c]) + " " + (i == 0 ? "none" : ArmorKeys[i - 1])));
                }
            }

            fight.Save("gear-armor-fight.png");
        }

        /// <summary>Bare-headed (as the class comes) and the four helms on every class, from behind and from the front.</summary>
        private static void GearHelms()
        {
            for (int side = 0; side < 2; side++)
            {
                var sheet = new Sheet(5, 5, 220, 240);
                for (int c = 0; c < AllClasses.Length; c++)
                {
                    var look = BaseLook;
                    look.hairStyle = c % 4;
                    var model = Hero(AllClasses[c], null, look, BaseParent);
                    float hip = model.Rig.body.localPosition.y;
                    for (int i = 0; i <= HelmKeys.Length; i++)
                    {
                        if (i == 0) Dress(model);
                        else Dress(model, L(GearSlot.Helm, HelmKeys[i - 1], (GearRarity)i, false, (c + i) % GearLook.Tones));
                        AimClose(side == 0 ? Close.HeadBack : Close.HeadFront, hip);
                        sheet.Put(i, c, Label(Shoot(sheet), sheet, Short(AllClasses[c]) + " " + (i == 0 ? "class" : HelmKeys[i - 1])));
                    }
                }

                sheet.Save(side == 0 ? "gear-helms-back.png" : "gear-helms-front.png");
            }
        }

        /// <summary>The class boots and the five worn pairs: from behind, from the front, and on an heir who walks on tiptoe.</summary>
        private static void GearBoots()
        {
            var sheet = new Sheet(6, 3, 230, 230);
            for (int row = 0; row < 3; row++)
            {
                var model = Hero(row == 2 ? HeroClassId.Duelist : HeroClassId.Knight, row == 2 ? new[] { GeneId.Lightfoot } : null, BaseLook, BaseParent);
                for (int i = 0; i <= BootKeys.Length; i++)
                {
                    if (i == 0) Dress(model);
                    else Dress(model, L(GearSlot.Boots, BootKeys[i - 1], (GearRarity)(i - 1), false, (i - 1) % GearLook.Tones));
                    AimClose(row == 0 ? Close.LegsBack : Close.LegsFront);
                    sheet.Put(i, row, Label(Shoot(sheet), sheet, (row == 2 ? "tiptoe " : "") + (i == 0 ? "class" : BootKeys[i - 1])));
                }
            }

            sheet.Save("gear-boots.png");
        }

        /// <summary>The eight charms and the ring: close, and where they sit at the fight camera's size.</summary>
        private static void GearCharms()
        {
            var sheet = new Sheet(9, 2, 200, 300);
            var model = Hero(HeroClassId.Bard, null, BaseLook, BaseParent);
            float hip = model.Rig.body.localPosition.y;
            for (int i = 0; i <= CharmKeys.Length; i++)
            {
                bool ring = i == CharmKeys.Length;
                if (ring) Dress(model, L(GearSlot.Ring, "ring", GearRarity.Epic));
                else Dress(model, L(GearSlot.Charm, CharmKeys[i], (GearRarity)(i % GearRarities.Count)));
                AimClose(ring ? Close.Hand : Close.Hip, hip);
                sheet.Put(i, 0, Label(Shoot(sheet), sheet, ring ? "ring" : CharmKeys[i]));
                Aim(View.Fight);
                sheet.Put(i, 1, Label(Shoot(sheet), sheet, ring ? "ring" : CharmKeys[i]));
            }

            sheet.Save("gear-charms.png");
        }

        /// <summary>One item in each slot through the five rarities: only the trim and its glow change.</summary>
        private static void GearTrims()
        {
            var sheet = new Sheet(5, 6, 220, 240);
            var model = Hero(HeroClassId.Knight, null, BaseLook, BaseParent);
            float hip = model.Rig.body.localPosition.y;
            for (int r = 0; r < GearRarities.Count; r++)
            {
                var rarity = (GearRarity)r;
                string name = GearRarities.NameOf(rarity);
                Dress(model, L(GearSlot.Weapon, "sword", rarity));
                AimClose(Close.WeaponBack);
                sheet.Put(r, 0, Label(Shoot(sheet), sheet, "sword " + name));
                Dress(model, L(GearSlot.Armor, "plate", rarity));
                Aim(View.Behind);
                sheet.Put(r, 1, Label(Shoot(sheet), sheet, "plate " + name));
                Dress(model, L(GearSlot.Helm, "helm", rarity));
                AimClose(Close.HeadBack, hip);
                sheet.Put(r, 2, Label(Shoot(sheet), sheet, "helm " + name));
                Dress(model, L(GearSlot.Boots, "greaves", rarity));
                AimClose(Close.LegsFront);
                sheet.Put(r, 3, Label(Shoot(sheet), sheet, "greaves " + name));
                Dress(model, L(GearSlot.Charm, "hourglass", rarity));
                AimClose(Close.Hip, hip);
                sheet.Put(r, 4, Label(Shoot(sheet), sheet, "hourglass " + name));
                Dress(model, L(GearSlot.Ring, "ring", rarity));
                AimClose(Close.Hand, hip);
                sheet.Put(r, 5, Label(Shoot(sheet), sheet, "ring " + name));
            }

            sheet.Save("gear-rarity.png");
        }

        /// <summary>Whole against broken: one item in each slot, then every weapon, armor and helm broken.</summary>
        private static void GearBroken()
        {
            var sheet = new Sheet(6, 2, 220, 240);
            var model = Hero(HeroClassId.Knight, null, BaseLook, BaseParent);
            float hip = model.Rig.body.localPosition.y;
            for (int row = 0; row < 2; row++)
            {
                bool broken = row == 1;
                string tag = broken ? " broken" : " whole";
                Dress(model, L(GearSlot.Weapon, "sword", GearRarity.Epic, broken));
                AimClose(Close.WeaponBack);
                sheet.Put(0, row, Label(Shoot(sheet), sheet, "sword" + tag));
                Dress(model, L(GearSlot.Armor, "plate", GearRarity.Epic, broken));
                Aim(View.Behind);
                sheet.Put(1, row, Label(Shoot(sheet), sheet, "plate" + tag));
                Dress(model, L(GearSlot.Helm, "helm", GearRarity.Epic, broken));
                AimClose(Close.HeadBack, hip);
                sheet.Put(2, row, Label(Shoot(sheet), sheet, "helm" + tag));
                Dress(model, L(GearSlot.Boots, "boots", GearRarity.Epic, broken));
                AimClose(Close.LegsFront);
                sheet.Put(3, row, Label(Shoot(sheet), sheet, "boots" + tag));
                Dress(model, L(GearSlot.Charm, "vial", GearRarity.Epic, broken));
                AimClose(Close.Hip, hip);
                sheet.Put(4, row, Label(Shoot(sheet), sheet, "vial" + tag));
                Dress(model, L(GearSlot.Ring, "ring", GearRarity.Epic, broken));
                AimClose(Close.Hand, hip);
                sheet.Put(5, row, Label(Shoot(sheet), sheet, "ring" + tag));
            }

            sheet.Save("gear-broken.png");

            var all = new Sheet(6, 3, 220, 300);
            for (int i = 0; i < WeaponKeys.Length; i++)
            {
                Dress(model, L(GearSlot.Weapon, WeaponKeys[i], GearRarity.Legendary, true, i % GearLook.Tones));
                AimClose(Close.WeaponBack);
                all.Put(i, 0, Label(Shoot(all), all, WeaponKeys[i] + " broken"));
            }

            for (int i = 0; i < ArmorKeys.Length; i++)
            {
                Dress(model, L(GearSlot.Armor, ArmorKeys[i], GearRarity.Legendary, true, i % GearLook.Tones));
                Aim(View.Behind);
                all.Put(i, 1, Label(Shoot(all), all, ArmorKeys[i] + " broken"));
            }

            for (int i = 0; i < HelmKeys.Length; i++)
            {
                Dress(model, L(GearSlot.Helm, HelmKeys[i], GearRarity.Legendary, true, i % GearLook.Tones));
                AimClose(Close.HeadBack, hip);
                all.Put(i, 2, Label(Shoot(all), all, HelmKeys[i] + " broken"));
            }

            all.Save("gear-broken-all.png");
        }

        /// <summary>A full Legendary loadout on each class, worn as items: front, behind and at the fight camera's size.</summary>
        private static void GearLoadouts()
        {
            var sheet = new Sheet(5, 3, 280, 380);
            for (int c = 0; c < AllClasses.Length; c++)
            {
                var look = HeroLooks.Default;
                look.crestColor = c;
                var model = Hero(AllClasses[c], null, look);
                var loadout = new List<GearItem>
                {
                    Item(GearSlot.Weapon, WeaponKeys[c], GearRarity.Legendary),
                    Item(GearSlot.Armor, ArmorKeys[c], GearRarity.Legendary),
                    Item(GearSlot.Helm, HelmKeys[c % HelmKeys.Length], GearRarity.Legendary),
                    Item(GearSlot.Boots, BootKeys[c], GearRarity.Legendary),
                    Item(GearSlot.Charm, CharmKeys[c], GearRarity.Legendary),
                    Item(GearSlot.Ring, "ring", GearRarity.Legendary),
                };
                model.Wear(loadout);
                Advance(model, 0.2f);
                model.PrewarmEffects(1.5f);
                string label = Short(AllClasses[c]) + " " + WeaponKeys[c] + " " + ArmorKeys[c] + " " + HelmKeys[c % HelmKeys.Length] + " " + BootKeys[c];
                Aim(View.Front);
                sheet.Put(c, 0, Label(Shoot(sheet), sheet, label));
                Aim(View.Behind);
                sheet.Put(c, 1, Label(Shoot(sheet), sheet, label));
                Aim(View.Fight);
                sheet.Put(c, 2, Label(Shoot(sheet), sheet, label));
            }

            sheet.Save("gear-legendary.png");
        }

        /// <summary>Gene-changed heirs in mixed gear: mirrored, giant, tiny, adrift, with an Echo Blade, with a crowded belt.</summary>
        private static void GearHeirs()
        {
            var specs = new IReadOnlyList<GeneId>[]
            {
                new[] { GeneId.MirrorHanded },
                new[] { GeneId.Giant, GeneId.Glutton },
                new[] { GeneId.Tiny, GeneId.Lightfoot },
                new[] { GeneId.GhostTouched, GeneId.Haunted },
                new[] { GeneId.EchoBlade, GeneId.Stonehide },
                new[] { GeneId.Hoarder, GeneId.Collector, GeneId.Showboat },
            };
            var sheet = new Sheet(6, 3, 250, 360);
            for (int i = 0; i < specs.Length; i++)
            {
                var heroClass = AllClasses[i % AllClasses.Length];
                var look = BaseLook;
                look.hairStyle = (i + 1) % 4;
                var model = Hero(heroClass, specs[i], look, BaseParent);
                Dress(model,
                    L(GearSlot.Weapon, WeaponKeys[(i + 1) % WeaponKeys.Length], GearRarity.Epic, false, i),
                    L(GearSlot.Armor, ArmorKeys[(i + 2) % ArmorKeys.Length], GearRarity.Rare, false, i),
                    L(GearSlot.Helm, HelmKeys[(i + 1) % HelmKeys.Length], GearRarity.Uncommon, false, i),
                    L(GearSlot.Boots, BootKeys[(i + 3) % BootKeys.Length], GearRarity.Legendary, false, i),
                    L(GearSlot.Charm, CharmKeys[(i * 3 + 2) % CharmKeys.Length], GearRarity.Epic),
                    L(GearSlot.Ring, "ring", GearRarity.Legendary));
                string label = Short(heroClass) + " " + string.Join("+", specs[i]);
                float scale = model.Rig.transform.localScale.y;
                Aim(View.Front, scale);
                sheet.Put(i, 0, Label(Shoot(sheet), sheet, label));
                Aim(View.Behind, scale);
                sheet.Put(i, 1, Label(Shoot(sheet), sheet, label));
                Aim(View.Fight);
                sheet.Put(i, 2, Label(Shoot(sheet), sheet, label));
            }

            sheet.Save("gear-heirs.png");
        }

        /// <summary>Every model as a loose prop, each in its own unit box, and three broken ones.</summary>
        private static void GearProps()
        {
            var looks = new List<GearLook>();
            var names = new List<string>();
            void Add(GearSlot slot, string[] keys)
            {
                for (int i = 0; i < keys.Length; i++)
                {
                    looks.Add(L(slot, keys[i], (GearRarity)(looks.Count % GearRarities.Count), false, looks.Count % GearLook.Tones));
                    names.Add(keys[i]);
                }
            }

            Add(GearSlot.Weapon, WeaponKeys);
            Add(GearSlot.Armor, ArmorKeys);
            Add(GearSlot.Helm, HelmKeys);
            Add(GearSlot.Boots, BootKeys);
            Add(GearSlot.Charm, CharmKeys);
            Add(GearSlot.Ring, new[] { "ring" });
            looks.Add(L(GearSlot.Weapon, "sword", GearRarity.Legendary, true));
            names.Add("sword broken");
            looks.Add(L(GearSlot.Armor, "plate", GearRarity.Legendary, true));
            names.Add("plate broken");
            looks.Add(L(GearSlot.Helm, "crown", GearRarity.Legendary, true));
            names.Add("crown broken");

            ClearStage();
            var sheet = new Sheet(8, 4, 190, 190);
            _camera.fieldOfView = 24f;
            _camera.transform.position = new Vector3(0.9f, 0.7f, 2.8f);
            _camera.transform.LookAt(Vector3.zero);
            var floor = GameObject.Find("Floor");
            if (floor != null) floor.SetActive(false);
            for (int i = 0; i < looks.Count; i++)
            {
                var prop = _factory.BuildGearProp(_stage, looks[i]);
                sheet.Put(i % 8, i / 8, Label(Shoot(sheet), sheet, names[i] + " " + GearRarities.NameOf(looks[i].Rarity)));
                Object.DestroyImmediate(prop);
            }

            if (floor != null) floor.SetActive(true);
            sheet.Save("gear-props.png");
        }

        /// <summary>What a full loadout costs: renderers before and after, the shapes and the vertices it adds, on every class.</summary>
        private static void GearCounts()
        {
            foreach (var heroClass in AllClasses)
            {
                var model = Hero(heroClass, null, BaseLook, BaseParent);
                int renderers = model.RendererCount;
                int vertices = Vertices(model);
                model.WearLooks(new[]
                {
                    L(GearSlot.Weapon, "spear", GearRarity.Legendary), L(GearSlot.Armor, "scale", GearRarity.Legendary), L(GearSlot.Helm, "crown", GearRarity.Legendary),
                    L(GearSlot.Boots, "greaves", GearRarity.Legendary), L(GearSlot.Charm, "flame", GearRarity.Legendary), L(GearSlot.Ring, "ring", GearRarity.Legendary),
                });
                int shapes = 0;
                foreach (var slot in GearSlots.All)
                {
                    var part = model.GearPart(slot);
                    if (part != null) shapes += part.GetComponent<HeroGearPart>().Shapes;
                }

                Debug.Log("[HeroGallery] gear cost " + heroClass + ": renderers " + renderers + " -> " + model.RendererCount + ", vertices " + vertices + " -> " +
                          Vertices(model) + ", gear shapes " + shapes);
                model.Wear(null);
                if (model.RendererCount != renderers || Vertices(model) != vertices)
                {
                    Debug.LogError("[HeroGallery] gear left something behind on " + heroClass + ": renderers " + model.RendererCount + ", vertices " + Vertices(model));
                }
            }
        }

        private static int Vertices(HeroModel model)
        {
            int total = 0;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh != null) total += filter.sharedMesh.vertexCount;
            }

            return total;
        }
    }
}
