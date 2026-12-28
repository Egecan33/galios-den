using GaliosDen.Core.Model;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The code-built enemy roster: every id builds, stays within the renderer
    /// budget, carries the anchors combat views rely on, and its idle life,
    /// elite outline, Fallen Kin and Mirror Shade all work.
    /// </summary>
    public sealed class EnemyModelTests
    {
        private const int RendererBudget = 12;

        private CastBuilder _cast;
        private Transform _holder;

        [SetUp]
        public void SetUp()
        {
            var art = Resources.Load<GameArt>("GameArt");
            Assert.That(art, Is.Not.Null, "GameArt should load from Resources.");
            _cast = new CastBuilder(new ModelKit(art));
            _holder = new GameObject("EnemyModelTests").transform;
        }

        [TearDown]
        public void TearDown()
        {
            if (_holder != null) Object.DestroyImmediate(_holder.gameObject);
        }

        [Test]
        public void Every_id_builds_within_the_renderer_budget()
        {
            Assert.That(EnemyModels.Ids.Count, Is.EqualTo(21), "20 new enemies and the First Keeper.");
            foreach (var id in EnemyModels.Ids)
            {
                Assert.That(EnemyModels.Has(id), Is.True, id);
                var rig = _cast.Models.Build(_holder, id);
                Assert.That(rig, Is.Not.Null, id);
                Assert.That(rig.body, Is.Not.Null, id + " needs a body pivot");
                Assert.That(rig.focus, Is.Not.Null, id + " needs a focus");
                int renderers = rig.GetComponentsInChildren<Renderer>(true).Length;
                if (id == EnemyModels.MirrorShadeId)
                {
                    // The reflection is a whole hero model plus its shards and glow.
                    Assert.That(renderers, Is.LessThanOrEqualTo(30), id);
                }
                else
                {
                    Assert.That(renderers, Is.LessThanOrEqualTo(RendererBudget), id + " renderers");
                }

                foreach (var filter in rig.GetComponentsInChildren<MeshFilter>(true))
                {
                    Assert.That(filter.sharedMesh, Is.Not.Null, id + ": " + filter.name);
                }
            }
        }

        [Test]
        public void No_enemy_outgrows_its_vertices()
        {
            foreach (var id in EnemyModels.Ids)
            {
                var rig = _cast.Models.Build(_holder, id);
                int vertices = 0;
                foreach (var filter in rig.GetComponentsInChildren<MeshFilter>(true)) vertices += filter.sharedMesh.vertexCount;
                Assert.That(vertices, Is.LessThanOrEqualTo(id == EnemyModels.MirrorShadeId ? 20000 : 14000), id);
            }
        }

        [Test]
        public void Every_point_and_colour_of_the_cast_is_a_number()
        {
            var points = new System.Collections.Generic.List<Vector3>();
            var paint = new System.Collections.Generic.List<Color>();
            foreach (var definition in EnemyCatalog.All())
            {
                int figures = 0;
                foreach (var filter in _cast.Enemy(_holder, definition).GetComponentsInChildren<MeshFilter>(true))
                {
                    string where = definition.Id + ": " + filter.transform.parent.name + "/" + filter.name;
                    // Paint is what the toon shader reads; a glow or an unswung weapon's trail may well be black and clear.
                    var drawn = filter.GetComponent<MeshRenderer>();
                    bool painted = drawn != null && drawn.sharedMaterial != null && drawn.sharedMaterial.shader.name.Contains("Toon");
                    filter.sharedMesh.GetVertices(points);
                    foreach (var p in points) Assert.That(float.IsNaN(p.x + p.y + p.z), Is.False, where + " has a broken point");
                    filter.sharedMesh.GetNormals(points);
                    foreach (var n in points) Assert.That(float.IsNaN(n.x + n.y + n.z), Is.False, where + " has a broken normal");
                    filter.sharedMesh.GetColors(paint);
                    // Packed into bytes, a colour that was not a number comes out as pure black, which no paint is.
                    foreach (var c in paint) Assert.That(float.IsNaN(c.r + c.g + c.b + c.a) || (painted && c.r + c.g + c.b <= 0f), Is.False, where + " has a broken colour");
                    if (painted) figures++;
                }

                Assert.That(figures, Is.GreaterThan(0), definition.Id + " has paint to look at");
            }
        }

        [Test]
        public void Iron_on_an_enemy_carries_gloss_and_cloth_and_flesh_do_not()
        {
            Glossy("rust-sentinel", out int metal, out int all);
            Assert.That(metal, Is.GreaterThan(all / 10), "The sentinel's plates catch the light.");
            Assert.That(metal, Is.LessThan(all), "His cloak and the rot in him do not.");
            Glossy("den-leech", out metal, out _);
            Assert.That(metal, Is.Zero, "Nothing on a leech is metal.");
        }

        private void Glossy(string id, out int metal, out int all)
        {
            metal = all = 0;
            var gloss = new System.Collections.Generic.List<Vector2>();
            foreach (var filter in _cast.Models.Build(_holder, id).GetComponentsInChildren<MeshFilter>(true))
            {
                filter.sharedMesh.GetUVs(3, gloss); // TEXCOORD3, where the toon shader reads metal
                all += filter.sharedMesh.vertexCount;
                foreach (var g in gloss) metal += g.x > 0f ? 1 : 0;
            }
        }

        [Test]
        public void Unknown_ids_are_left_to_the_archetype_builders()
        {
            Assert.That(EnemyModels.Has("skeletons"), Is.False);
            Assert.That(EnemyModels.Has(""), Is.False);
            Assert.That(EnemyModels.Has(null), Is.False);
        }

        [Test]
        public void Cast_builder_routes_new_ids_to_their_models()
        {
            var rig = _cast.Enemy(_holder, new EnemyDefinition("ink-imp", "Ink Imp", Archetype.Rat, EnemyKind.Common));
            Assert.That(rig.name, Is.EqualTo("InkImp"));
            var keeper = _cast.Enemy(_holder, new EnemyDefinition(EnemyModels.FirstKeeperId, "The First Keeper", Archetype.Gatekeeper, EnemyKind.Common));
            Assert.That(keeper.name, Is.EqualTo("FirstKeeper"));
            Assert.That(keeper.transform.localScale.x, Is.GreaterThan(2f), "The First Keeper towers over the other bosses.");
        }

        [Test]
        public void Combat_anchors_are_in_place()
        {
            var golem = _cast.Models.Build(_holder, "crystal-golem");
            Assert.That(golem.weakSpot, Is.Not.Null, "crystal-golem core");
            var eye = _cast.Models.Build(_holder, "abyss-eye");
            Assert.That(eye.weakSpot, Is.Not.Null, "abyss-eye pupil");
            var guard = _cast.Models.Build(_holder, "crossbow-guard");
            Assert.That(guard.weaponTip, Is.Not.Null, "crossbow bolt");
            var keeper = _cast.Models.Build(_holder, EnemyModels.FirstKeeperId);
            Assert.That(keeper.castOrigin, Is.Not.Null, "Keeper lantern");
            Assert.That(keeper.WeaponTipPosition.y, Is.GreaterThan(0f));

            var colossus = _cast.Enemy(_holder, new EnemyDefinition("bone-colossus", "Bone Colossus", Archetype.Undead, EnemyKind.Colossus));
            Assert.That(colossus.weakSpot, Is.Not.Null, "Bone Colossus weak spot");
        }

        [Test]
        public void Idle_life_and_elite_outline_tick_without_allocating()
        {
            var rig = _cast.Models.Build(_holder, "gravedigger");
            var life = rig.GetComponent<EnemyLife>();
            Assert.That(life, Is.Not.Null);
            Assert.That(life.Count, Is.GreaterThan(0), "Every enemy has some idle life.");
            var outline = _cast.Elite(rig);
            Assert.That(outline, Is.Not.Null);
            Assert.That(outline.HullCount, Is.GreaterThan(0));

            life.Tick(0.016f);
            outline.Tick(0.016f);
            Assert.That(() => life.Tick(0.016f), NotAllocating());
            Assert.That(() => outline.Tick(0.016f), NotAllocating());

            int hulls = 0;
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == EliteOutline.HullName) hulls++;
            }

            Assert.That(hulls, Is.EqualTo(outline.HullCount));
        }

        [Test]
        public void Bosses_are_built_in_code_at_their_old_scale()
        {
            var hex = _cast.Enemy(_holder, new EnemyDefinition("hexmother", "The Hexmother", Archetype.Caster, EnemyKind.Hexmother, "hex"));
            AssertBoss(hex, "Hexmother", 1.55f, 1.3f);
            Assert.That(hex.castOrigin, Is.Not.Null, "Hexmother staff orb");
            Assert.That(hex.castOrigin.IsChildOf(hex.weaponArm), Is.True, "The orb rides the staff hand.");

            var colossus = _cast.Enemy(_holder, new EnemyDefinition("colossus", "Bone Colossus", Archetype.Undead, EnemyKind.Colossus, "colossus"));
            AssertBoss(colossus, "BoneColossus", 1.8f, 1.35f);
            Assert.That(colossus.weakSpot, Is.Not.Null, "Bone Colossus soul light");
            Assert.That(colossus.weakSpot.IsChildOf(colossus.body), Is.True, "The weak spot sits in the ribs.");

            var knight = _cast.Enemy(_holder, new EnemyDefinition("shade-knight", "The Shade Knight", Archetype.Humanoid, EnemyKind.ShadeKnight, "shade"));
            AssertBoss(knight, "ShadeKnight", 1.4f, 1.25f);
            Assert.That(knight.offArm, Is.Not.Null);
            Assert.That(knight.leftLeg, Is.Not.Null);
            Assert.That(knight.rightLeg, Is.Not.Null);
            Assert.That(knight.weaponTip.IsChildOf(knight.weaponArm), Is.True, "The sword moves with the sword arm.");
        }

        private static void AssertBoss(CharacterRig rig, string name, float scale, float ringScale)
        {
            Assert.That(rig.name, Is.EqualTo(name));
            Assert.That(rig.transform.localScale.x, Is.EqualTo(scale).Within(1e-4f), name + " scale");
            Assert.That(rig.ringScale, Is.EqualTo(ringScale).Within(1e-4f), name + " ring");
            Assert.That(rig.body, Is.Not.Null, name);
            Assert.That(rig.head, Is.Not.Null, name);
            Assert.That(rig.weaponArm, Is.Not.Null, name);
            Assert.That(rig.weaponTip, Is.Not.Null, name);
            Assert.That(rig.GetComponent<EnemyLife>(), Is.Not.Null, name);
            Assert.That(rig.GetComponentsInChildren<Renderer>(true).Length, Is.LessThanOrEqualTo(RendererBudget), name + " renderers");
        }

        [Test]
        public void Coffin_mimic_lid_is_the_hinged_weapon()
        {
            var mimic = _cast.Models.Build(_holder, "coffin-mimic");
            Assert.That(mimic.weaponArm.name, Is.EqualTo("LidHinge"));
            Assert.That(mimic.weaponRest.x, Is.GreaterThan(0f), "The lid rests a little open, showing the mouth.");
            Assert.That(mimic.weaponTip.IsChildOf(mimic.weaponArm), Is.True, "The bite lands at the lid's front edge.");
        }

        [Test]
        public void Elite_outline_is_a_continuous_gold_line()
        {
            Assert.That((Color32)EliteOutline.Gold, Is.EqualTo(new Color32(0xFF, 0xBF, 0x35, 0xFF)));
            var rig = _cast.Models.Build(_holder, "coffin-mimic");
            var outline = _cast.Elite(rig);
            Assume.That(outline.ScreenSpace, Is.True, "The outline shader is not supported on this graphics device.");
            Assert.That(outline.LineMaterial.shader, Is.EqualTo(EliteOutline.OutlineShader));
            Assert.That((Color32)outline.LineMaterial.GetColor("_Color"), Is.EqualTo((Color32)EliteOutline.Gold));

            int hulls = 0;
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name != EliteOutline.HullName) continue;
                hulls++;
                Assert.That(r.sharedMaterials.Length, Is.EqualTo(2), "a stencil mask and the line");
                Assert.That(r.sharedMaterials[1], Is.SameAs(outline.LineMaterial));
            }

            Assert.That(hulls, Is.EqualTo(outline.HullCount));
        }

        private static NUnit.Framework.Constraints.IResolveConstraint NotAllocating() =>
            UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not);

        [Test]
        public void Fallen_kin_and_mirror_shade_are_tinted_heirs()
        {
            var kin = _cast.FallenKin(_holder, HeroSpec.Default);
            Assert.That(kin, Is.Not.Null);
            Assert.That(kin.restFlash, Is.GreaterThan(0f), "The Fallen Kin rests under a pale veil.");
            Assert.That(kin.GetComponent<EnemyLife>(), Is.Not.Null);

            _cast.MirrorSubject = HeroSpec.Default;
            var shade = _cast.Models.Build(_holder, EnemyModels.MirrorShadeId);
            Assert.That(shade, Is.Not.Null);
            Assert.That(shade.name, Is.EqualTo("MirrorShade"));
            Assert.That(shade.restFlash, Is.GreaterThan(0f));
        }
    }
}
