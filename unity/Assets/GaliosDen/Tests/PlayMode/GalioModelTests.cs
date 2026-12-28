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
    /// the phases widen his stance, open his wings and break his chest arches
    /// into an orbit that never hides his core from the fight camera, a slam
    /// lifts blocks out of the floor, and in defeat he kneels, goes dark and
    /// the key plants itself beside him. His servants wear his mark.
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
        public void Phase_two_widens_his_stance()
        {
            var model = Build();
            Run(model, 0.5f);
            float bound = Vector3.Distance(model.Rig.leftLeg.position, model.Rig.rightLeg.position);
            Assert.That(model.Stance, Is.EqualTo(0f).Within(1e-4f), "Bound: the closed stance.");

            Run(model, model.PhaseShift(2) + 1.5f);
            float unbound = Vector3.Distance(model.Rig.leftLeg.position, model.Rig.rightLeg.position);
            Assert.That(model.Stance, Is.EqualTo(1f).Within(1e-3f), "Unbound: the wide stance.");
            Assert.That(unbound - bound, Is.GreaterThan(0.15f), "The feet step out.");
        }

        [Test]
        public void Exposed_core_stays_in_sight_of_the_fight_camera_while_the_arches_orbit()
        {
            var model = Build();
            Run(model, model.PhaseShift(3) + 2f);
            Assert.That(model.Orbiting, Is.EqualTo(6), "All six arch sections orbit.");

            // The boss camera sits behind the hero, up and to the right; the fight framing can shift it sideways.
            var root = model.transform.position;
            var eyes = new[]
            {
                root + new Vector3(0.9f, 4.4f, -9.94f), root + new Vector3(0.15f, 4.4f, -9.94f), root + new Vector3(1.65f, 4.4f, -9.94f),
            };
            // A full turn of the slower ring.
            for (float t = 0f; t < 14.5f; t += 0.1f)
            {
                for (int i = 0; i < 6; i++)
                {
                    model.Rig.Tick(Dt);
                    model.Tick(Dt);
                }

                foreach (var eye in eyes)
                {
                    Assert.That(model.CoreInSight(eye, 0.8f), Is.True, "An orbiting block hid the core at " + t.ToString("F1") + " s from " + eye);
                }
            }
        }

        [Test]
        public void A_slam_plants_both_fists_and_lifts_blocks_out_of_the_floor()
        {
            var model = Build();
            Run(model, 0.3f);
            model.Heavy();
            Run(model, model.Impact + 0.05f);
            int lifted = model.BlocksOut;
            Assert.That(lifted, Is.InRange(6, 8), "Six to eight blocks lift.");
            var right = model.Rig.weaponTip.position.y - model.transform.position.y;
            Assert.That(right, Is.LessThan(0.6f), "The weapon fist is on the floor.");
        }

        [Test]
        public void Defeat_kneels_him_dark_and_plants_the_key_beside_him()
        {
            var model = Build();
            Run(model, 0.3f);
            var key = model.Key;
            Assert.That(key.IsChildOf(model.Rig.body), Is.True, "The key is fused down his spine.");
            Assert.That(model.StonesOn, Is.True);

            float length = model.Death();
            Run(model, length + 1f);
            Assert.That(model.Crumbled, Is.True);
            Assert.That(model.Busy, Is.False);
            Assert.That(model.StonesOn, Is.False, "His shoulder stones fell.");
            Assert.That(model.Lit, Is.LessThan(0.2f), "The lantern and his eyes have gone dark.");
            Assert.That(key.IsChildOf(model.Rig.body), Is.False, "The key slid out of him.");
            Assert.That(key.gameObject.activeInHierarchy, Is.True);
            float floor = model.transform.position.y;
            Assert.That(key.position.y - floor, Is.LessThan(1.6f), "The wards are in the floor.");
            Assert.That(Vector3.Angle(key.up, Vector3.up), Is.InRange(10f, 40f), "It leans, planted wards-first.");
            Assert.That(model.Roar(), Is.EqualTo(0f), "A beaten guardian does not roar.");
        }

        /// <summary>Every colour of his stone that gives light.</summary>
        private static System.Collections.Generic.IEnumerable<Color> Lights(GalioModel model)
        {
            var meshes = new System.Collections.Generic.HashSet<Mesh>();
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true)) meshes.Add(filter.sharedMesh);
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) meshes.Add(skin.sharedMesh);
            foreach (var mesh in meshes)
            {
                if (mesh == null || !mesh.isReadable) continue;
                foreach (var c in mesh.colors)
                {
                    if (c.a >= 0.1f) yield return c;
                }
            }
        }

        private static bool Cold(Color c) => c.b > c.r + 0.05f;

        [Test]
        public void The_secret_boss_has_no_teal_left_in_his_stone_and_the_red_leaves_him_for_gold()
        {
            var gatekeeper = Build();
            Run(gatekeeper, 0.2f);
            Assert.That(System.Linq.Enumerable.Any(Lights(gatekeeper), Cold), Is.True, "the Gatekeeper's eyes and signs are teal");

            var his = GalioModel.Of(_cast.Enemy(_holder, EnemyCatalog.UltimateGalio));
            Run(his, 0.2f);
            // The eyes and signs baked into the stone are the same mesh as the Gatekeeper's, and stayed teal under the red glow.
            Assert.That(System.Linq.Enumerable.Any(Lights(his), Cold), Is.False, "a teal eye or sign on the secret boss");

            Color Eye() => System.Linq.Enumerable.First(System.Linq.Enumerable.OrderBy(Lights(his), c => c.g / Mathf.Max(c.r, 0.01f)));
            float red = Eye().g;
            his.KneelAtOnce();
            his.Peace = 1f;
            Run(his, 0.2f);
            Assert.That(Eye().g, Is.GreaterThan(red + 0.15f), "his eyes are still red once he has given up");
            Assert.That(System.Linq.Enumerable.Any(Lights(his), Cold), Is.False);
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
