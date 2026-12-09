using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Dresses heirs of every class in every base of the gear catalog and
    /// checks what the game relies on: each model shows as its own part,
    /// taking gear off gives the class look back with nothing left behind,
    /// the weapon anchors follow a worn weapon, every combat clip still
    /// plays, rarity and damage show, and neither the renderer budget nor
    /// the no-allocation rule gives way.
    /// </summary>
    public sealed class HeroGearTests
    {
        private const int RendererBudget = 16;

        private static readonly HeroClassId[] Classes =
        {
            HeroClassId.Knight, HeroClassId.Duelist, HeroClassId.Brute, HeroClassId.Alchemist, HeroClassId.Bard,
        };

        private static readonly GearRarity[] Rarities =
        {
            GearRarity.Common, GearRarity.Uncommon, GearRarity.Rare, GearRarity.Epic, GearRarity.Legendary,
        };

        private static readonly Look Child = new Look(2, 2, 0, 0, 1, 0);
        private static readonly Look Parent = new Look(4, 0, 2, 2, 2, 0);

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();

        private GameArt _art;
        private HeroModelFactory _factory;
        private Transform _stage;

        [SetUp]
        public void SetUp()
        {
            _art = Resources.Load<GameArt>("GameArt");
            Assert.That(_art, Is.Not.Null, "GameArt should load from Resources.");
            _factory = new HeroModelFactory(new ModelKit(_art));
            _stage = new GameObject("GearTestStage").transform;
        }

        [TearDown]
        public void TearDown()
        {
            if (_stage != null) Object.DestroyImmediate(_stage.gameObject);
        }

        [Test]
        public void Every_catalog_base_shows_in_its_slot_on_every_class()
        {
            var failures = new List<string>();
            foreach (var heroClass in Classes)
            {
                var model = Build(heroClass);
                int bare = Vertices(model);
                foreach (var info in GearCatalog.All)
                {
                    string name = heroClass + ":" + info.Id;
                    model.Wear(new[] { GearItem.Create(info.Id, GearRarity.Rare) });
                    foreach (var slot in GearSlots.All)
                    {
                        var part = model.GearPart(slot);
                        string key = model.GearKey(slot);
                        if (slot != info.Slot)
                        {
                            if (part != null || key != null) failures.Add(name + " also fills " + slot);
                            continue;
                        }

                        if (key != info.ModelKey) failures.Add(name + " shows '" + key + "', not '" + info.ModelKey + "'");
                        var mark = part != null ? part.GetComponent<HeroGearPart>() : null;
                        if (mark == null)
                        {
                            failures.Add(name + " has no part");
                            continue;
                        }

                        if (!part.IsChildOf(model.transform)) failures.Add(name + " is not on the hero");
                        if (mark.Key != info.ModelKey || mark.Slot != info.Slot || mark.Rarity != GearRarity.Rare) failures.Add(name + " is marked wrong");
                        if (mark.Shapes <= 0) failures.Add(name + " drew nothing");
                    }

                    if (Vertices(model) <= bare) failures.Add(name + " added no geometry");
                }

                Object.DestroyImmediate(model.gameObject);
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void Each_model_of_a_slot_is_its_own_shape_on_every_class()
        {
            var failures = new List<string>();
            foreach (var heroClass in Classes)
            {
                var model = Build(heroClass);
                foreach (var slot in GearSlots.All)
                {
                    var seen = new Dictionary<int, string>();
                    foreach (string key in Keys(slot))
                    {
                        model.WearLooks(new[] { new GearLook(slot, key, GearRarity.Rare) });
                        var mark = model.GearPart(slot).GetComponent<HeroGearPart>();
                        if (seen.TryGetValue(mark.Signature, out string twin)) failures.Add(heroClass + ": " + key + " is drawn the same as " + twin);
                        seen[mark.Signature] = key;
                    }
                }

                Object.DestroyImmediate(model.gameObject);
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        /// <summary>
        /// Meshes are freed at the end of the frame, so this one runs over
        /// frames. Every heir is dressed and stripped once before the count
        /// is taken: the first dressing makes the outline meshes all gear
        /// shares, and those stay.
        /// </summary>
        [UnityTest]
        public IEnumerator Taking_gear_off_restores_the_class_look_and_leaks_nothing()
        {
            var sets = new List<GeneId[]>
            {
                new GeneId[0], new[] { GeneId.MirrorHanded }, new[] { GeneId.EchoBlade }, new[] { GeneId.Giant, GeneId.Haunted }, new[] { GeneId.GhostTouched },
            };
            var models = new List<HeroModel>();
            for (int i = 0; i < Classes.Length * sets.Count; i++)
            {
                var model = Build(Classes[i % Classes.Length], sets[i / Classes.Length]);
                model.WearLooks(Full(i, GearRarity.Legendary));
                model.Wear(null);
                models.Add(model);
            }

            yield return null;
            int meshes = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            var before = new List<string>();
            var beforeMeshes = new List<Mesh[]>();
            foreach (var model in models)
            {
                before.Add(Snapshot(model));
                beforeMeshes.Add(Meshes(model));
            }

            for (int i = 0; i < models.Count; i++)
            {
                models[i].WearLooks(Full(i, GearRarity.Legendary));
                for (int t = 0; t < 30; t++) Tick(models[i]);
                Assert.That(Snapshot(models[i]), Is.Not.EqualTo(before[i]), "A full loadout should change the hero.");
                models[i].WearLooks(Full(i + 3, GearRarity.Epic));
                models[i].Wear(null);
            }

            yield return null;
            for (int i = 0; i < models.Count; i++)
            {
                string name = models[i].name + " #" + i;
                Assert.That(Snapshot(models[i]), Is.EqualTo(before[i]), name + " should be back to its class look.");
                Assert.That(Meshes(models[i]), Is.EqualTo(beforeMeshes[i]), name + " should draw its own class meshes again.");
                foreach (var slot in GearSlots.All)
                {
                    Assert.That(models[i].GearPart(slot), Is.Null, name + " still has a " + slot);
                    Assert.That(models[i].GearKey(slot), Is.Null, name + " still names a " + slot);
                }

                for (int t = 0; t < 30; t++) Tick(models[i]);
            }

            Assert.That(Resources.FindObjectsOfTypeAll<Mesh>().Length, Is.EqualTo(meshes), "Dressing and stripping should leave no mesh behind.");
        }

        [Test]
        public void Wearing_the_same_loadout_again_does_not_stack()
        {
            foreach (var heroClass in Classes)
            {
                var model = Build(heroClass, new[] { GeneId.EchoBlade });
                var first = Full(1, GearRarity.Legendary);
                var other = Full(2, GearRarity.Uncommon);
                model.WearLooks(first);
                string once = Snapshot(model);
                string marks = Marks(model);
                model.WearLooks(first);
                Assert.That(Snapshot(model), Is.EqualTo(once), heroClass + " stacked a second copy.");
                model.WearLooks(other);
                Assert.That(Marks(model), Is.Not.EqualTo(marks));
                model.WearLooks(first);
                Assert.That(Snapshot(model), Is.EqualTo(once), heroClass + " kept something of the other loadout.");
                Assert.That(Marks(model), Is.EqualTo(marks));

                // The last item named for a slot wins: two weapons are one weapon.
                model.WearLooks(new[] { new GearLook(GearSlot.Weapon, "axe", GearRarity.Rare), new GearLook(GearSlot.Weapon, "spear", GearRarity.Rare) });
                Assert.That(model.GearKey(GearSlot.Weapon), Is.EqualTo("spear"));
                string spear = Snapshot(model);
                model.WearLooks(new[] { new GearLook(GearSlot.Weapon, "spear", GearRarity.Rare) });
                Assert.That(Snapshot(model), Is.EqualTo(spear));
                Object.DestroyImmediate(model.gameObject);
            }
        }

        [Test]
        public void The_weapon_anchors_follow_the_worn_weapon_and_return()
        {
            foreach (var heroClass in Classes)
            {
                // An Echo Blade heir bakes its weapon on its own, so the weapon's far end can be measured.
                var model = Build(heroClass, new[] { GeneId.EchoBlade });
                var tip = model.Tip.localPosition;
                var spark = model.Spark.localPosition;

                model.WearLooks(new[] { new GearLook(GearSlot.Weapon, "dagger", GearRarity.Rare) });
                Assert.That(model.Tip.localPosition.magnitude, Is.LessThan(tip.magnitude - 0.1f), heroClass + ": a dagger's point is nearer the hand.");
                Assert.That(model.Spark.localPosition.magnitude, Is.LessThan(model.Tip.localPosition.magnitude), heroClass + ": sparks fly from the blade, short of its point.");

                // A spear's point may rest where the class weapon's did (the alchemist's staff), so it is checked against the spearhead itself.
                model.WearLooks(new[] { new GearLook(GearSlot.Weapon, "spear", GearRarity.Rare) });
                Assert.That(Vector3.Distance(WeaponEnd(model), model.Tip.position), Is.LessThan(0.12f), heroClass + ": the point should sit on the spearhead.");
                Assert.That(model.Spark.localPosition.magnitude, Is.LessThan(model.Tip.localPosition.magnitude));

                model.Wear(null);
                Assert.That(model.Tip.localPosition, Is.EqualTo(tip), heroClass + ": the point should be back on the class weapon.");
                Assert.That(model.Spark.localPosition, Is.EqualTo(spark));
                Object.DestroyImmediate(model.gameObject);
            }
        }

        [Test]
        public void A_mirror_handed_heir_wears_its_weapon_and_ring_on_the_left()
        {
            foreach (var heroClass in Classes)
            {
                var looks = new[] { new GearLook(GearSlot.Weapon, "spear", GearRarity.Rare), new GearLook(GearSlot.Ring, "ring", GearRarity.Rare) };
                var right = Build(heroClass, new[] { GeneId.EchoBlade });
                var left = Build(heroClass, new[] { GeneId.EchoBlade, GeneId.MirrorHanded });
                Assert.That(left.Mirrored, Is.True);
                right.WearLooks(looks);
                left.WearLooks(looks);
                Tick(right);
                Tick(left);

                Assert.That(Side(right, right.GearPart(GearSlot.Weapon).position), Is.GreaterThan(0.05f), heroClass + ": weapon part");
                Assert.That(Side(left, left.GearPart(GearSlot.Weapon).position), Is.LessThan(-0.05f), heroClass + ": mirrored weapon part");
                Assert.That(Side(right, right.GearPart(GearSlot.Ring).position), Is.GreaterThan(0.05f), heroClass + ": ring");
                Assert.That(Side(left, left.GearPart(GearSlot.Ring).position), Is.LessThan(-0.05f), heroClass + ": mirrored ring");
                Assert.That(Side(right, right.Tip.position), Is.GreaterThan(0.05f), heroClass + ": point");
                Assert.That(Side(left, left.Tip.position), Is.LessThan(-0.05f), heroClass + ": mirrored point");

                // Not only the marks: the spearhead itself is drawn on that side.
                Assert.That(Side(right, WeaponEnd(right)), Is.GreaterThan(0.05f), heroClass + ": spearhead");
                Assert.That(Side(left, WeaponEnd(left)), Is.LessThan(-0.05f), heroClass + ": mirrored spearhead");
                Object.DestroyImmediate(right.gameObject);
                Object.DestroyImmediate(left.gameObject);
            }
        }

        [Test]
        public void Every_combat_clip_plays_in_full_gear_with_every_weapon()
        {
            var failures = new List<string>();
            var weapons = Keys(GearSlot.Weapon);
            foreach (var heroClass in Classes)
            {
                for (int w = 0; w < weapons.Count; w++)
                {
                    string name = heroClass + ":" + weapons[w];
                    var model = Build(heroClass, w % 2 == 0 ? new GeneId[0] : new[] { GeneId.MirrorHanded });
                    var looks = Full(w + (int)heroClass, w % 2 == 0 ? GearRarity.Legendary : GearRarity.Epic);
                    looks[(int)GearSlot.Weapon] = new GearLook(GearSlot.Weapon, weapons[w], GearRarity.Legendary, w == 3);
                    try
                    {
                        model.WearLooks(looks);
                        if (model.Spark == null || model.Tip == null || model.ParrySpark == null) failures.Add(name + " is missing a weapon anchor");
                        if (model.RendererCount > RendererBudget) failures.Add(name + " uses " + model.RendererCount + " renderers");
                        var a = model.Actions;
                        float[] clips =
                        {
                            a.Slash(SwipeDirection.Left, false), a.Slash(SwipeDirection.Down, true), a.Parry(true), a.Dodge(SwipeDirection.Up),
                            a.Counter(), a.Finisher(), a.Cast(),
                        };
                        for (int c = 0; c < clips.Length; c++)
                        {
                            if (float.IsNaN(clips[c]) || clips[c] < 0f) failures.Add(name + " clip " + c + " has a bad length");
                        }

                        for (int i = 0; i < 90; i++) Tick(model);
                        var p = model.Rig.body.position;
                        var tip = model.Tip.position;
                        if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z)) failures.Add(name + " body went NaN");
                        if (float.IsNaN(tip.x) || float.IsNaN(tip.y) || float.IsNaN(tip.z)) failures.Add(name + " weapon point went NaN");
                        if (model.CastOrigin.y < 0f) failures.Add(name + " casts from below the floor");
                    }
                    catch (Exception e)
                    {
                        failures.Add(name + " threw " + e.GetType().Name + ": " + e.Message);
                    }

                    Object.DestroyImmediate(model.gameObject);
                }
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void Rarity_changes_the_trim_colour_and_nothing_else()
        {
            foreach (var slot in GearSlots.All)
            {
                string key = Keys(slot)[Keys(slot).Count > 2 ? 2 : 0];
                var model = Build(HeroClassId.Knight);
                foreach (var rarity in Rarities)
                {
                    Assert.That(Painted(model, new GearLook(slot, key, rarity).Trim), Is.EqualTo(0), "A bare knight should have no " + rarity + " trim.");
                }

                var signatures = new HashSet<int>();
                string outline = null;
                foreach (var rarity in Rarities)
                {
                    var look = new GearLook(slot, key, rarity);
                    model.WearLooks(new[] { look });
                    var mark = model.GearPart(slot).GetComponent<HeroGearPart>();
                    Assert.That(mark.Rarity, Is.EqualTo(rarity));
                    Assert.That(signatures.Add(mark.Signature), Is.True, key + " looks the same at " + rarity + " as at a lower rarity.");
                    Assert.That(Painted(model, look.Trim), Is.GreaterThan(0), "A " + rarity + " " + key + " should carry trim in its rarity's colour.");
                    foreach (var other in Rarities)
                    {
                        if (other != rarity) Assert.That(Painted(model, new GearLook(slot, key, other).Trim), Is.EqualTo(0), "A " + rarity + " " + key + " has " + other + " trim.");
                    }

                    string shape = mark.Shapes + " " + Vertices(model) + " " + Drawn(model).size.ToString("F4");
                    if (outline == null) outline = shape;
                    Assert.That(shape, Is.EqualTo(outline), key + " should keep its shape at " + rarity + ".");
                }

                Object.DestroyImmediate(model.gameObject);
            }
        }

        [Test]
        public void The_trim_follows_the_rarity_colours_of_the_item_cards()
        {
            foreach (var rarity in Rarities)
            {
                Assert.That(ColorUtility.TryParseHtmlString(GearRarities.ColorOf(rarity), out var card), Is.True);
                var trim = new GearLook(GearSlot.Helm, "helm", rarity).Trim;
                Color.RGBToHSV(card, out float cardHue, out _, out _);
                Color.RGBToHSV(trim, out float trimHue, out _, out _);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(cardHue * 360f, trimHue * 360f)), Is.LessThan(2f), rarity + " trim should keep the card colour's hue.");
            }

            float glow = -1f;
            foreach (var rarity in Rarities)
            {
                var look = new GearLook(GearSlot.Helm, "helm", rarity);
                Assert.That(look.Glow, Is.GreaterThan(glow), "Each rarity should glow more than the one below.");
                Assert.That(look.Shimmers, Is.EqualTo(rarity == GearRarity.Legendary));
                glow = look.Glow;
            }

            Assert.That(new GearLook(GearSlot.Helm, "helm", GearRarity.Legendary, true).Shimmers, Is.False, "A broken Legendary does not glint.");
            Assert.That(new GearLook(GearSlot.Helm, "helm", GearRarity.Common, false, 0, shiny: true).Shimmers, Is.True, "A shiny glints at any rarity.");
            Assert.That(new GearLook(GearSlot.Helm, "helm", GearRarity.Rare, true, 0, shiny: true).Shimmers, Is.False, "A broken shiny does not glint.");
        }

        [Test]
        public void A_broken_item_looks_dull_and_different()
        {
            foreach (var slot in GearSlots.All)
            {
                foreach (string key in Keys(slot))
                {
                    var whole = new GearLook(slot, key, GearRarity.Legendary);
                    var broken = new GearLook(slot, key, GearRarity.Legendary, true);
                    var model = Build(HeroClassId.Duelist);
                    int bare = Painted(model, whole.Trim);
                    model.WearLooks(new[] { whole });
                    int signature = model.GearPart(slot).GetComponent<HeroGearPart>().Signature;
                    Assert.That(Painted(model, whole.Trim), Is.GreaterThan(bare), "A whole " + key + " should carry its rarity's trim.");
                    model.WearLooks(new[] { broken });
                    var mark = model.GearPart(slot).GetComponent<HeroGearPart>();
                    Assert.That(mark.Broken, Is.True);
                    Assert.That(mark.Signature, Is.Not.EqualTo(signature), "A broken " + key + " should not look whole.");
                    Assert.That(Painted(model, whole.Trim), Is.EqualTo(bare), "A broken " + key + " should have lost the shine of its trim.");
                    Object.DestroyImmediate(model.gameObject);

                    var wholeProp = _factory.BuildGearProp(_stage, whole);
                    var brokenProp = _factory.BuildGearProp(_stage, broken);
                    Assert.That(Brightness(brokenProp), Is.LessThan(Brightness(wholeProp) * 0.85f), "A broken " + key + " should be duller.");
                    Object.DestroyImmediate(wholeProp);
                    Object.DestroyImmediate(brokenProp);
                }
            }
        }

        [Test]
        public void A_legendary_glints_and_an_animated_geared_heir_allocates_nothing()
        {
            // A plain knight has no glowing particles of its own, so the gear brings a small system; an Echo Blade bard lends its own.
            var plain = Build(HeroClassId.Knight);
            var crowded = Build(HeroClassId.Bard, new[] { GeneId.EchoBlade, GeneId.Haunted, GeneId.Hothead });
            int plainBefore = plain.RendererCount;
            int crowdedBefore = crowded.RendererCount;

            plain.WearLooks(Full(0, GearRarity.Epic));
            Assert.That(Glints(plain), Is.Null, "Only a Legendary glints.");
            Assert.That(plain.RendererCount, Is.EqualTo(plainBefore), "Gear below Legendary should cost no renderer.");

            plain.WearLooks(new[] { new GearLook(GearSlot.Weapon, "sword", GearRarity.Epic, false, 0, shiny: true) });
            Assert.That(Glints(plain), Is.Not.Null, "A shiny glints on the heir like a Legendary.");
            plain.WearLooks(Full(0, GearRarity.Epic));
            Assert.That(Glints(plain), Is.Null, "The shiny's glints go when it comes off.");
            Assert.That(plain.RendererCount, Is.EqualTo(plainBefore));

            plain.WearLooks(Full(0, GearRarity.Legendary));
            crowded.WearLooks(Full(3, GearRarity.Legendary));
            Assert.That(Glints(plain), Is.Not.Null, "A plain heir in Legendary gear should get its glints.");
            Assert.That(plain.RendererCount, Is.EqualTo(plainBefore + 1), "The glints are the only renderer gear adds.");
            Assert.That(Glints(crowded), Is.Null, "An heir with glowing particles of its own should lend them to the glints.");
            Assert.That(crowded.RendererCount, Is.EqualTo(crowdedBefore));

            foreach (var model in new[] { plain, crowded })
            {
                var a = model.Actions;
                a.Slash(SwipeDirection.Left, true);
                for (int i = 0; i < 360; i++) Tick(model);
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 600; i++)
                {
                    if (i % 12 == 0) a.Slash(SwipeDirection.Right, false);
                    if (i % 97 == 0) a.Parry(true);
                    Tick(model);
                }

                Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0), model.name + " allocated while animating in Legendary gear.");
            }

            Assert.That(Glints(plain).particleCount, Is.GreaterThan(0), "Eight seconds in Legendary gear should have thrown a glint.");
            plain.Wear(null);
            Assert.That(Glints(plain), Is.Null, "The glints go with the gear.");
            Assert.That(plain.RendererCount, Is.EqualTo(plainBefore));
        }

        [Test]
        public void Full_legendary_loadouts_stay_within_the_renderer_budget()
        {
            var all = (GeneId[])Enum.GetValues(typeof(GeneId));
            var random = new System.Random(11);
            var failures = new List<string>();
            for (int i = 0; i < 150; i++)
            {
                var picked = new List<GeneId>();
                int guard = 0;
                while (picked.Count < 3 && guard++ < 400)
                {
                    var g = all[random.Next(all.Length)];
                    if (GeneCatalog.CanJoin(g, picked, true)) picked.Add(g);
                }

                var heroClass = Classes[i % Classes.Length];
                string name = heroClass + ":" + string.Join("+", picked);
                var model = _factory.Build(_stage, heroClass, picked, Child, Parent);
                int before = model.RendererCount;
                model.WearLooks(Full(i, GearRarity.Legendary));
                int real = model.GetComponentsInChildren<Renderer>(true).Length;
                if (model.RendererCount > RendererBudget) failures.Add(name + " uses " + model.RendererCount + " renderers in gear");
                if (model.RendererCount - before > 1) failures.Add(name + " gained " + (model.RendererCount - before) + " renderers from gear");
                if (real != model.RendererCount) failures.Add(name + " counts " + model.RendererCount + " renderers but has " + real);
                for (int t = 0; t < 20; t++) Tick(model);
                model.Wear(null);
                if (model.RendererCount != before) failures.Add(name + " did not give its renderer back");
                Object.DestroyImmediate(model.gameObject);
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        /// <summary>
        /// The same sight line as the gene test: from the fight camera the
        /// enemy's head must stay in view past an heir in any weapon, helm
        /// and armor, at three moments of its idle.
        /// </summary>
        [Test]
        public void No_gear_hides_the_enemy_head_from_the_fight_camera()
        {
            var camera = new Vector3(0.7f, 3.1f, -4.9f);
            Vector3[] enemyHead = { new Vector3(0f, 2.05f, 3.2f), new Vector3(0f, 2.3f, 3.2f) };
            var failures = new List<string>();
            var weapons = Keys(GearSlot.Weapon);
            var helms = Keys(GearSlot.Helm);
            foreach (var heroClass in Classes)
            {
                for (int i = 0; i < weapons.Count * helms.Count; i++)
                {
                    var looks = Full(i, GearRarity.Legendary);
                    var weapon = new GearLook(GearSlot.Weapon, weapons[i % weapons.Count], GearRarity.Legendary);
                    var helm = new GearLook(GearSlot.Helm, helms[i / weapons.Count], GearRarity.Legendary);
                    looks[(int)GearSlot.Weapon] = weapon;
                    looks[(int)GearSlot.Helm] = helm;
                    var model = Build(heroClass, i % 2 == 0 ? new GeneId[0] : new[] { GeneId.MirrorHanded });
                    model.WearLooks(looks);
                    for (int moment = 0; moment < 3; moment++)
                    {
                        string part = Hides(model, camera, enemyHead);
                        if (part != null)
                        {
                            failures.Add(heroClass + (model.Mirrored ? " (mirrored)" : "") + " in " + weapon.Key + " and " + helm.Key + " (" + part + ")");
                            break;
                        }

                        for (int t = 0; t < 60; t++) Tick(model);
                    }

                    Object.DestroyImmediate(model.gameObject);
                }
            }

            Assert.That(failures, Is.Empty, "These heirs hide the enemy's head: " + string.Join(", ", failures));
        }

        [Test]
        public void Every_base_builds_a_prop_centred_in_a_unit_box()
        {
            var failures = new List<string>();
            int n = 0;
            foreach (var info in GearCatalog.All)
            {
                var item = GearItem.Create(info.Id, Rarities[n++ % Rarities.Length]);
                var prop = _factory.BuildGearProp(_stage, item);
                if (prop == null)
                {
                    failures.Add(info.Id + " built nothing");
                    continue;
                }

                var renderers = prop.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length < 1 || renderers.Length > 2) failures.Add(info.Id + " uses " + renderers.Length + " renderers");
                if (prop.transform.parent != _stage) failures.Add(info.Id + " is not under the parent it was given");
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    for (int r = 1; r < renderers.Length; r++) bounds.Encapsulate(renderers[r].bounds);
                    float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                    if (Mathf.Abs(longest - 1f) > 0.02f) failures.Add(info.Id + " is " + longest.ToString("F3") + " long");
                    if (Vector3.Distance(bounds.center, prop.transform.position) > 0.02f) failures.Add(info.Id + " is off its centre by " + (bounds.center - prop.transform.position));
                }

                if (prop.GetComponentInChildren<ParticleSystem>(true) != null) failures.Add(info.Id + " has particles");
                Object.DestroyImmediate(prop);
            }

            Assert.That(n, Is.GreaterThan(0));
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void A_shade_wears_gear_too()
        {
            var spec = new HeroSpec(HeroClassId.Brute, new[] { GeneId.Haunted, GeneId.EmberBlood, GeneId.Hoarder }, Child, Parent);
            var model = _factory.BuildShade(_stage, spec);
            model.WearLooks(Full(4, GearRarity.Legendary));
            foreach (var slot in GearSlots.All) Assert.That(model.GearPart(slot), Is.Not.Null, "The shade should wear a " + slot + ".");
            Assert.That(model.RendererCount, Is.LessThanOrEqualTo(RendererBudget));
            for (int i = 0; i < 60; i++) Tick(model);
            model.Wear(null);
            Assert.That(model.GearPart(GearSlot.Weapon), Is.Null);
        }

        [Test]
        public void The_hero_view_keeps_its_loadout_through_a_rebuild()
        {
            var fxRoot = new GameObject("GearTestFx").transform;
            fxRoot.SetParent(_stage, false);
            var view = new HeroView(new CastBuilder(new ModelKit(_art)), new FxFactory(_art, fxRoot));
            try
            {
                var loadout = new List<GearItem>();
                foreach (var slot in GearSlots.All) loadout.Add(GearItem.Create(GearCatalog.For(slot)[0].Id, GearRarity.Epic));
                view.Wear(loadout);
                foreach (var item in loadout) Assert.That(view.Model.GearKey(item.Slot), Is.EqualTo(item.Base.ModelKey));

                // The list belongs to the caller: changing it afterwards must not change what the next heir wears.
                loadout.Clear();
                var first = view.Model;
                view.Rebuild(HeroClassId.Brute, new[] { GeneId.MirrorHanded }, Child, Parent);
                Assert.That(view.Model, Is.Not.SameAs(first));
                foreach (var slot in GearSlots.All)
                {
                    Assert.That(view.Model.GearKey(slot), Is.EqualTo(GearCatalog.For(slot)[0].ModelKey), "The new heir should wear the " + slot + ".");
                }

                view.Wear(null);
                Assert.That(view.Model.GearKey(GearSlot.Weapon), Is.Null);
                view.Rebuild();
                foreach (var slot in GearSlots.All) Assert.That(view.Model.GearPart(slot), Is.Null, "A stripped heir should stay stripped after a rebuild.");
            }
            finally
            {
                Object.DestroyImmediate(view.Mover.gameObject);
            }
        }

        // ---------- Helpers ----------

        private HeroModel Build(HeroClassId heroClass, IReadOnlyList<GeneId> genes = null)
        {
            var model = _factory.Build(_stage, heroClass, genes ?? new GeneId[0], Child, Parent);
            Tick(model);
            return model;
        }

        private static void Tick(HeroModel model)
        {
            model.Rig.Tick(1f / 120f);
            model.Tick(1f / 120f);
        }

        /// <summary>The models the catalog has for a slot, in catalog order.</summary>
        private static List<string> Keys(GearSlot slot)
        {
            var keys = new List<string>();
            foreach (var info in GearCatalog.For(slot))
            {
                if (!keys.Contains(info.ModelKey)) keys.Add(info.ModelKey);
            }

            return keys;
        }

        /// <summary>One item in every slot, in slot order; <paramref name="pick"/> turns through the models.</summary>
        private static GearLook[] Full(int pick, GearRarity rarity)
        {
            var looks = new GearLook[GearSlots.Count];
            for (int i = 0; i < looks.Length; i++)
            {
                var slot = (GearSlot)i;
                var keys = Keys(slot);
                looks[i] = new GearLook(slot, keys[(pick + i) % keys.Count], rarity, false, pick + i);
            }

            return looks;
        }

        /// <summary>Everything about the hero that gear may not leave changed, as one comparable line.</summary>
        private string Snapshot(HeroModel model)
        {
            int indices = 0;
            int vertices = 0;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;
                vertices += mesh.vertexCount;
                for (int sub = 0; sub < mesh.subMeshCount; sub++) indices += (int)mesh.GetIndexCount(sub);
            }

            return "renderers " + model.RendererCount + "/" + model.GetComponentsInChildren<Renderer>(true).Length +
                   " transforms " + model.GetComponentsInChildren<Transform>(true).Length +
                   " vertices " + vertices + " indices " + indices +
                   " tip " + model.Tip.localPosition.ToString("F4") + " spark " + model.Spark.localPosition.ToString("F4");
        }

        /// <summary>The baked class meshes the hero draws, in order. (The Echo Blade's afterimage is redrawn with the weapon, so it is not one of them.)</summary>
        private static Mesh[] Meshes(HeroModel model)
        {
            var meshes = new List<Mesh>();
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name == "Baked") meshes.Add(filter.sharedMesh);
            }

            return meshes.ToArray();
        }

        private static string Marks(HeroModel model)
        {
            string marks = "";
            foreach (var slot in GearSlots.All)
            {
                var part = model.GearPart(slot);
                marks += part != null ? slot + ":" + part.GetComponent<HeroGearPart>().Signature + " " : slot + ":- ";
            }

            return marks;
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

        /// <summary>The box around every triangle the hero's baked meshes draw now, hidden class parts left out.</summary>
        private Bounds Drawn(HeroModel model)
        {
            bool any = false;
            var bounds = new Bounds();
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name != "Baked") continue;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null) continue;
                var toWorld = r.transform.localToWorldMatrix;
                mesh.GetVertices(_vertices);
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    mesh.GetTriangles(_triangles, sub);
                    for (int t = 0; t < _triangles.Count; t++)
                    {
                        var p = toWorld.MultiplyPoint3x4(_vertices[_triangles[t]]);
                        if (any) bounds.Encapsulate(p);
                        else bounds = new Bounds(p, Vector3.zero);
                        any = true;
                    }
                }
            }

            return bounds;
        }

        /// <summary>
        /// The far end of what the weapon hand of an Echo Blade heir holds: the
        /// drawn point of the weapon's own mesh that is farthest out along it.
        /// </summary>
        private Vector3 WeaponEnd(HeroModel model)
        {
            var baked = BakedMesh.Of(model.Tip.parent);
            Assert.That(baked, Is.Not.Null, "An Echo Blade heir's weapon should have a mesh of its own.");
            var mesh = baked.GetComponent<MeshFilter>().sharedMesh;
            mesh.GetVertices(_vertices);
            var best = Vector3.zero;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                mesh.GetTriangles(_triangles, sub);
                for (int t = 0; t < _triangles.Count; t++)
                {
                    var p = _vertices[_triangles[t]];
                    if (p.z > best.z) best = p;
                }
            }

            return baked.transform.TransformPoint(best);
        }

        /// <summary>Which side of the hero a point is on: positive is its right.</summary>
        private static float Side(HeroModel model, Vector3 point) => model.transform.InverseTransformPoint(point).x;

        /// <summary>How many drawn vertices of the hero are painted <paramref name="color"/>.</summary>
        private int Painted(HeroModel model, Color color)
        {
            int count = 0;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name != "Baked") continue;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null) continue;
                mesh.GetColors(_colors);
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    mesh.GetTriangles(_triangles, sub);
                    for (int t = 0; t < _triangles.Count; t++)
                    {
                        var c = _colors[_triangles[t]];
                        if (Mathf.Abs(c.r - color.r) < 0.006f && Mathf.Abs(c.g - color.g) < 0.006f && Mathf.Abs(c.b - color.b) < 0.006f) count++;
                    }
                }
            }

            return count;
        }

        /// <summary>The average brightness of a prop's paint.</summary>
        private float Brightness(GameObject prop)
        {
            float sum = 0f;
            int count = 0;
            foreach (var filter in prop.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                filter.sharedMesh.GetColors(_colors);
                for (int i = 0; i < _colors.Count; i++) sum += Mathf.Max(_colors[i].r, Mathf.Max(_colors[i].g, _colors[i].b));
                count += _colors.Count;
            }

            return count > 0 ? sum / count : 0f;
        }

        /// <summary>The particle system gear brings for its own glints, or null when it brought none.</summary>
        private static ParticleSystem Glints(HeroModel model)
        {
            foreach (var system in model.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (system.name == "GearGlints") return system;
            }

            return null;
        }

        /// <summary>The name of the heir's baked part a segment from the camera to one of the targets passes through, or null.</summary>
        private string Hides(HeroModel model, Vector3 camera, Vector3[] targets)
        {
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name != "Baked") continue;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null) continue;
                var toWorld = r.transform.localToWorldMatrix;
                mesh.GetVertices(_vertices);
                for (int v = 0; v < _vertices.Count; v++) _vertices[v] = toWorld.MultiplyPoint3x4(_vertices[v]);
                foreach (var target in targets)
                {
                    var along = target - camera;
                    if (!r.bounds.IntersectRay(new Ray(camera, along), out float enter) || enter > along.magnitude) continue;
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        mesh.GetTriangles(_triangles, sub);
                        for (int t = 0; t < _triangles.Count; t += 3)
                        {
                            if (Crosses(camera, along, _vertices[_triangles[t]], _vertices[_triangles[t + 1]], _vertices[_triangles[t + 2]])) return r.transform.parent.name;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>Möller–Trumbore: whether the segment from <paramref name="origin"/> to origin + along crosses the triangle.</summary>
        private static bool Crosses(Vector3 origin, Vector3 along, Vector3 a, Vector3 b, Vector3 c)
        {
            var ab = b - a;
            var ac = c - a;
            var p = Vector3.Cross(along, ac);
            float det = Vector3.Dot(ab, p);
            if (Mathf.Abs(det) < 1e-9f) return false;
            float inv = 1f / det;
            var s = origin - a;
            float u = Vector3.Dot(s, p) * inv;
            if (u < 0f || u > 1f) return false;
            var q = Vector3.Cross(s, ab);
            float w = Vector3.Dot(along, q) * inv;
            if (w < 0f || u + w > 1f) return false;
            float t = Vector3.Dot(ac, q) * inv;
            return t > 0f && t < 1f;
        }
    }
}
