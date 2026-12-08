using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Builds heirs with every gene, every combo and many random gene sets on
    /// every class, and checks what the fight relies on: the anchors exist,
    /// every combat clip plays on the changed bodies, the renderer budget
    /// holds, and an animated frame allocates nothing.
    /// </summary>
    public sealed class HeroModelTests
    {
        private const int RendererBudget = 16;

        private static readonly HeroClassId[] Classes =
        {
            HeroClassId.Knight, HeroClassId.Duelist, HeroClassId.Brute, HeroClassId.Alchemist, HeroClassId.Bard,
        };

        private static readonly Look Child = new Look(2, 2, 0, 0, 1, 0);
        private static readonly Look Parent = new Look(4, 0, 2, 2, 2, 0);

        private HeroModelFactory _factory;
        private Transform _stage;

        [SetUp]
        public void SetUp()
        {
            var art = Resources.Load<GameArt>("GameArt");
            Assert.That(art, Is.Not.Null, "GameArt should load from Resources.");
            _factory = new HeroModelFactory(new ModelKit(art));
            _stage = new GameObject("HeroTestStage").transform;
        }

        [TearDown]
        public void TearDown()
        {
            if (_stage != null) Object.DestroyImmediate(_stage.gameObject);
        }

        [Test]
        public void Every_gene_builds_on_every_class_with_anchors_clips_and_budget()
        {
            var genes = (GeneId[])Enum.GetValues(typeof(GeneId));
            var failures = new List<string>();
            foreach (var heroClass in Classes)
            {
                foreach (var gene in genes) Check(heroClass, new[] { gene }, failures);
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void Every_combo_builds_on_every_class()
        {
            var failures = new List<string>();
            foreach (var heroClass in Classes)
            {
                foreach (var combo in GeneComboCatalog.All) Check(heroClass, new[] { combo.Genes.First, combo.Genes.Second }, failures);
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void Random_three_gene_heirs_stay_within_the_renderer_budget()
        {
            var all = (GeneId[])Enum.GetValues(typeof(GeneId));
            var random = new System.Random(5);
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

                Check(Classes[i % Classes.Length], picked, failures);
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void Body_genes_change_the_body_and_mirror_handed_swaps_sides()
        {
            float plain = Height(Build(HeroClassId.Knight, new GeneId[0]));
            Assert.That(Height(Build(HeroClassId.Knight, new[] { GeneId.Giant })), Is.GreaterThan(plain * 1.15f), "Giant should stand much taller.");
            Assert.That(Height(Build(HeroClassId.Knight, new[] { GeneId.Tiny })), Is.LessThan(plain * 0.85f), "Tiny should stand much shorter.");
            Assert.That(Build(HeroClassId.Knight, new[] { GeneId.MirrorHanded }).Mirrored, Is.True);

            var ghostly = Build(HeroClassId.Duelist, new[] { GeneId.GhostTouched });
            // The float gait bobs the body, so compare the average over two seconds, not one sampled frame.
            Assert.That(AverageBodyHeight(ghostly), Is.GreaterThan(AverageBodyHeight(Build(HeroClassId.Duelist, new GeneId[0])) + 0.08f),
                "Ghost-Touched should hover.");

            var haunted = Build(HeroClassId.Knight, new[] { GeneId.Haunted });
            Assert.That(haunted.transform.Find("Ghost"), Is.Not.Null, "Haunted should bring the parent's ghost.");
        }

        [Test]
        public void An_animated_crowded_heir_allocates_nothing_per_frame()
        {
            var model = Build(HeroClassId.Bard, new[] { GeneId.Haunted, GeneId.Hothead, GeneId.NightBlind });
            var a = model.Actions;
            a.Slash(SwipeDirection.Left, true);
            for (int i = 0; i < 120; i++) Tick(model);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 600; i++)
            {
                if (i % 12 == 0) a.Slash(SwipeDirection.Right, false);
                if (i % 97 == 0) a.Parry(true);
                Tick(model);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
        }

        /// <summary>
        /// From the fight camera, the enemy's head must stay in view past every
        /// heir with any one gene: props, hats and plumes keep to the side of the
        /// heir away from the enemy. Floating props bob and turn from a random
        /// start, so each heir is checked at three moments of its idle. Giant is
        /// left out: there the heir's own head, not a prop, rises into the frame.
        /// </summary>
        [Test]
        public void No_gene_hides_the_enemy_head_from_the_fight_camera()
        {
            var camera = new Vector3(0.7f, 3.1f, -4.9f);
            Vector3[] enemyHead = { new Vector3(0f, 2.05f, 3.2f), new Vector3(0f, 2.3f, 3.2f) };
            var genes = new List<GeneId[]> { new GeneId[0] };
            foreach (GeneId gene in Enum.GetValues(typeof(GeneId)))
            {
                if (gene != GeneId.Giant) genes.Add(new[] { gene });
            }

            var failures = new List<string>();
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var heroClass in Classes)
            {
                foreach (var set in genes)
                {
                    var model = Build(heroClass, set);
                    for (int moment = 0; moment < 3; moment++)
                    {
                        string part = Hides(model, camera, enemyHead, vertices, triangles);
                        if (part != null)
                        {
                            failures.Add(heroClass + ":" + (set.Length == 0 ? "plain" : set[0].ToString()) + " (" + part + ")");
                            break;
                        }

                        for (int i = 0; i < 60; i++) Tick(model);
                    }

                    Object.DestroyImmediate(model.gameObject);
                }
            }

            Assert.That(failures, Is.Empty, "These heirs hide the enemy's head: " + string.Join(", ", failures));
        }

        [Test]
        public void A_fallen_heir_builds_as_a_shade_with_its_genes()
        {
            var spec = new HeroSpec(HeroClassId.Brute, new[] { GeneId.Haunted, GeneId.EmberBlood, GeneId.Hoarder }, Child, Parent);
            var model = _factory.BuildShade(_stage, spec);
            Assert.That(model, Is.Not.Null);
            Assert.That(model.Spark, Is.Not.Null);
            for (int i = 0; i < 60; i++) Tick(model);
        }

        private HeroModel Build(HeroClassId heroClass, IReadOnlyList<GeneId> genes)
        {
            var model = _factory.Build(_stage, heroClass, genes, Child, Parent);
            Tick(model);
            return model;
        }

        private static float Height(HeroModel model)
        {
            var bounds = new Bounds(model.transform.position, Vector3.zero);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name == "Baked") bounds.Encapsulate(r.bounds);
            }

            return bounds.max.y - model.transform.position.y;
        }

        /// <summary>The name of the heir's baked part a segment from the camera to one of the targets passes through, or null.</summary>
        private static string Hides(HeroModel model, Vector3 camera, Vector3[] targets, List<Vector3> vertices, List<int> triangles)
        {
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name != "Baked") continue;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null) continue;
                var toWorld = r.transform.localToWorldMatrix;
                mesh.GetVertices(vertices);
                for (int v = 0; v < vertices.Count; v++) vertices[v] = toWorld.MultiplyPoint3x4(vertices[v]);
                foreach (var target in targets)
                {
                    var along = target - camera;
                    if (!r.bounds.IntersectRay(new Ray(camera, along), out float enter) || enter > along.magnitude) continue;
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        mesh.GetTriangles(triangles, sub);
                        for (int t = 0; t < triangles.Count; t += 3)
                        {
                            if (Crosses(camera, along, vertices[triangles[t]], vertices[triangles[t + 1]], vertices[triangles[t + 2]])) return r.transform.parent.name;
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

        private static float AverageBodyHeight(HeroModel model)
        {
            float sum = 0f;
            const int frames = 240;
            for (int i = 0; i < frames; i++)
            {
                Tick(model);
                sum += model.Rig.body.localPosition.y;
            }

            return sum / frames;
        }

        private static void Tick(HeroModel model)
        {
            model.Rig.Tick(1f / 120f);
            model.Tick(1f / 120f);
        }

        /// <summary>Builds one heir and runs every clip on it, noting what goes wrong instead of stopping.</summary>
        private void Check(HeroClassId heroClass, IReadOnlyList<GeneId> genes, List<string> failures)
        {
            string name = heroClass + ":" + string.Join("+", genes);
            HeroModel model;
            try
            {
                model = _factory.Build(_stage, heroClass, genes, Child, Parent);
            }
            catch (Exception e)
            {
                failures.Add(name + " threw " + e.GetType().Name + ": " + e.Message);
                return;
            }

            if (model.Spark == null || model.Tip == null || model.ParrySpark == null) failures.Add(name + " is missing a weapon anchor");
            if (heroClass == HeroClassId.Knight && model.Shield == null) failures.Add(name + " is missing the shield anchor");
            if (heroClass == HeroClassId.Alchemist && model.Throw == null) failures.Add(name + " is missing the throw anchor");
            if (heroClass == HeroClassId.Bard && model.CastPoint == null) failures.Add(name + " is missing the oud anchor");
            if (model.RendererCount > RendererBudget) failures.Add(name + " uses " + model.RendererCount + " renderers");

            try
            {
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
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z)) failures.Add(name + " body went NaN");
                if (model.CastOrigin.y < 0f) failures.Add(name + " casts from below the floor");
            }
            catch (Exception e)
            {
                failures.Add(name + " clip threw " + e.GetType().Name + ": " + e.Message);
            }

            Object.DestroyImmediate(model.gameObject);
        }
    }
}
