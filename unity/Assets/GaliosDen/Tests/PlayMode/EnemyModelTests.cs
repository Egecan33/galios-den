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
