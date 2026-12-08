using System;
using GaliosDen.Core.Model;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Gatekeeper Galio, the flagship boss: he builds through the catalogue
    /// door within his renderer budget with the rig's anchors, every clip
    /// reports a length and an impact inside it, his frame allocates nothing,
    /// the phases open his wings and break his plates, and his death leaves a
    /// heap with the key on it. His servants wear his mark.
    /// </summary>
    public sealed class GalioModelTests
    {
        private const int RendererBudget = 18;
        private const float Dt = 1f / 60f;

        private CastBuilder _cast;
        private Transform _holder;

        [SetUp]
        public void SetUp()
        {
            var art = Resources.Load<GameArt>("GameArt");
            Assert.That(art, Is.Not.Null, "GameArt should load from Resources.");
            _cast = new CastBuilder(new ModelKit(art));
            _holder = new GameObject("GalioModelTests").transform;
        }

        [TearDown]
        public void TearDown()
        {
            if (_holder != null) Object.DestroyImmediate(_holder.gameObject);
        }

        private GalioModel Build()
        {
            var rig = _cast.Enemy(_holder, EnemyCatalog.Galio);
            var model = GalioModel.Of(rig);
            Assert.That(model, Is.Not.Null, "The Gatekeeper is built as a GalioModel.");
            return model;
        }

        private static void Run(GalioModel model, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                model.Rig.Tick(Dt);
                model.Tick(Dt);
            }
        }

        [Test]
        public void Gatekeeper_builds_within_budget_with_the_rig_anchors()
        {
            var model = Build();
            var rig = model.Rig;
            Assert.That(rig.GetComponentsInChildren<Renderer>(true).Length, Is.LessThanOrEqualTo(RendererBudget), "renderers");
            Assert.That(rig.body, Is.Not.Null, "body");
            Assert.That(rig.head, Is.Not.Null, "head");
            Assert.That(rig.weaponArm, Is.Not.Null, "weapon arm");
            Assert.That(rig.offArm, Is.Not.Null, "off arm");
            Assert.That(rig.leftLeg, Is.Not.Null, "left leg");
            Assert.That(rig.rightLeg, Is.Not.Null, "right leg");
            Assert.That(rig.eyes.Count, Is.EqualTo(2), "eyes");
            Assert.That(rig.focus, Is.Not.Null, "focus");
            Assert.That(rig.weaponTip, Is.Not.Null, "weapon tip");
            Assert.That(rig.castOrigin, Is.Not.Null, "cast origin");
            Assert.That(rig.weakSpot, Is.Not.Null, "weak spot");
            Assert.That(rig.actions, Is.InstanceOf<GalioActions>());
            Assert.That(rig.transform.localScale.x, Is.EqualTo(GalioBuilder.Scale).Within(1e-4f));
            Assert.That(model.Core, Is.Not.Null);
            Assert.That(model.Key, Is.Not.Null);
            Assert.That(model.Mouth, Is.Not.Null);
            Assert.That(model.Phase, Is.EqualTo(1));
            Assert.That(model.PlatesOn, Is.True);
            foreach (var filter in rig.GetComponentsInChildren<MeshFilter>(true))
            {
                Assert.That(filter.sharedMesh, Is.Not.Null, filter.name);
            }
        }

        [Test]
        public void Every_clip_reports_its_length_and_an_impact_inside_it()
        {
            var clips = new (string name, Func<GalioModel, float> play)[]
            {
                ("Intro", m => m.Intro()),
                ("Roar", m => m.Roar()),
                ("PhaseShift", m => m.PhaseShift(2)),
                ("Strike", m => m.Strike()),
                ("Heavy", m => m.Heavy()),
                ("Charge", m => m.Charge()),
                ("Sweep", m => m.Sweep()),
                ("Hit", m => m.Hit(false)),
                ("HeavyHit", m => m.Hit(true)),
                ("Stagger", m => m.Stagger()),
                ("Death", m => m.Death()),
            };

            foreach (var clip in clips)
            {
                var model = Build();
                Run(model, 0.2f);
                float length = clip.play(model);
                Assert.That(length, Is.GreaterThan(0.2f), clip.name + " length");
                Assert.That(model.Impact, Is.InRange(0f, length), clip.name + " impact");
                Assert.That(model.Busy, Is.True, clip.name + " plays");
                Run(model, length + 0.2f);
                Assert.That(model.Busy, Is.False, clip.name + " ends");
                Object.DestroyImmediate(model.gameObject);
            }
        }

        [Test]
        public void His_frame_never_allocates()
        {
            var model = Build();
            var rig = model.Rig;
            Run(model, 0.5f);
            Action frame = () =>
            {
                rig.Tick(Dt);
                model.Tick(Dt);
            };

            model.Heavy();
            Run(model, 0.3f);
            Assert.That(() => frame(), NotAllocating(), "idle and a slam");
            model.PhaseShift(3);
            Run(model, 1.4f);
            Assert.That(() => frame(), NotAllocating(), "phase 3 with debris in orbit");
            rig.windup = 1f;
            model.Hit(true);
            Assert.That(() => frame(), NotAllocating(), "wind-up and a heavy hit");
            model.Death();
            Run(model, 1.8f);
            Assert.That(() => frame(), NotAllocating(), "crumbling");
        }

        [Test]
        public void Phases_open_the_wings_then_break_the_plates_into_orbit()
        {
            var model = Build();
            Run(model, 0.5f);
            Assert.That(model.WingSpread, Is.LessThan(0.2f), "Folded in phase 1.");

            Run(model, model.PhaseShift(2) + 0.6f);
            Assert.That(model.Phase, Is.EqualTo(2));
            Assert.That(model.WingSpread, Is.GreaterThan(0.5f), "Open in phase 2.");
            Assert.That(model.PlatesOn, Is.True);

            Run(model, model.PhaseShift(3) + 0.6f);
            Assert.That(model.Phase, Is.EqualTo(3));
            Assert.That(model.PlatesOn, Is.False, "The plates break off in phase 3.");
            Assert.That(model.Orbiting, Is.GreaterThan(0), "Debris lifts into orbit.");

            model.SetPhase(1);
            Run(model, 0.5f);
            Assert.That(model.PlatesOn, Is.True, "Jumping back restores the plates.");
            Assert.That(model.Orbiting, Is.EqualTo(0));
        }

        [Test]
        public void Death_crumbles_him_and_drops_the_key_onto_the_heap()
        {
            var model = Build();
            Run(model, 0.3f);
            var key = model.Key;
            Assert.That(key.IsChildOf(model.Rig.body), Is.True, "The key is turned in his back.");

            float length = model.Death();
            Run(model, length + 1f);
            Assert.That(model.Crumbled, Is.True);
            Assert.That(model.Busy, Is.False);
            Assert.That(key.IsChildOf(model.Rig.body), Is.False, "The key fell out of him.");
            Assert.That(key.gameObject.activeInHierarchy, Is.True);
            float floor = model.transform.position.y;
            Assert.That(key.position.y - floor, Is.LessThan(1.6f), "The key lies on the heap.");
            Assert.That(model.Roar(), Is.EqualTo(0f), "A heap does not roar.");
        }

        [Test]
        public void Servants_wear_his_gate_mark()
        {
            var servant = _cast.Enemy(_holder, EnemyCatalog.Servant);
            Renderer mark = null;
            foreach (var r in servant.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "GateMark") mark = r;
            }

            Assert.That(mark, Is.Not.Null);
            Assert.That(mark.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(GalioShapes.GateMark), "One shared mesh for every servant.");
        }

        private static NUnit.Framework.Constraints.IResolveConstraint NotAllocating() =>
            UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not);
    }
}
