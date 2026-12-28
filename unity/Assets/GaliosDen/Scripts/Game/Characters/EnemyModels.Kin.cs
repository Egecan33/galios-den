using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Enemies built from heirs: the Fallen Kin (a dead ancestor's shade) and
    /// the Mirror Shade (the current heir, reflected in glass). Both come from
    /// the hero factory's public <c>BuildShade</c>, so they keep the class
    /// silhouette, the genes and the looks and every combat clip, and are then
    /// washed and dressed here.
    /// </summary>
    public sealed partial class EnemyModels
    {
        /// <summary>The Fallen Kin's wash: cold and pale, the class colours still showing through.</summary>
        public static readonly Color KinTint = new Color(0.66f, 0.68f, 1f, 1f);

        /// <summary>The Mirror Shade's glass: silvered and cool, lit from within.</summary>
        public static readonly Color GlassTint = new Color(0.82f, 0.88f, 1.08f, 1f);

        // A resting flash washes both toward a pale colour: it lifts the darks
        // and greys the hues, which a multiplying tint alone cannot do. The
        // glass veil is heavier, so the echo reads see-through pale next to the
        // hero it copies.
        private const float KinVeil = 0.3f;
        private static readonly Color KinVeilColor = new Color(0.62f, 0.72f, 1f, 1f);
        private const float GlassVeil = 0.36f;
        private static readonly Color GlassVeilColor = new Color(0.84f, 0.88f, 1f, 1f);

        /// <summary>
        /// A fallen heir as an enemy: same class model and genes, ghost-tinted,
        /// with a cold glow behind and wisps rising off it. Recognisable first,
        /// ghostly second: the tint keeps hue and the class outline is untouched.
        /// </summary>
        public CharacterRig FallenKin(Transform parent, HeroSpec spec)
        {
            var model = _cast.Heroes.BuildShade(parent, spec);
            var rig = model.Rig;
            Wash(rig.transform, KinTint, 0.32f, 0.95f);
            rig.restFlash = KinVeil;
            rig.restFlashColor = KinVeilColor;

            GraveMarks(rig);

            var life = rig.gameObject.AddComponent<EnemyLife>();
            float hip = rig.focus != null ? rig.focus.localPosition.y : 1.1f;
            var aura = Glow(rig.transform, new Vector3(0, hip + 0.05f, -0.3f), 2.4f, new Color(0.55f, 0.6f, 1f, 0.3f), "Halo", false);
            life.Halo(aura.transform, aura, new Color(0.55f, 0.6f, 1f, 0.3f), 0.25f, 0.4f);
            var mist = Glow(rig.transform, new Vector3(0, 0.05f, 0), 1.6f, new Color(0.6f, 0.65f, 1f, 0.35f), "Halo");
            mist.transform.localEulerAngles = new Vector3(90, 0, 0);
            for (int i = 0; i < 3; i++)
            {
                var wisp = Glow(rig.transform, new Vector3(-0.25f + i * 0.25f, 0.15f + i * 0.1f, 0.05f * i), 0.22f, new Color(0.7f, 0.75f, 1f, 0.65f), "Halo");
                life.Rise(wisp.transform, 1.3f, 0.45f, i * 0.33f);
                life.Halo(wisp.transform, wisp, new Color(0.7f, 0.75f, 1f, 0.65f), 0f, 0f);
            }

            life.Seal();
            rig.RefreshRenderers();
            return rig;
        }

        /// <summary>
        /// What tells a dead heir from a pale one: blank eyes burning cold in
        /// dark sockets and a crack of the same light across the chest. The eyes
        /// sit on the face's own eye pivot, so they still blink.
        /// </summary>
        private void GraveMarks(CharacterRig rig)
        {
            var kit = new EnemyKit();
            var groups = new HashSet<Transform>();
            var cold = Hex(0x62BEF2);
            var dark = Hex(0x1A1836);
            if (rig.eyes.Count > 0 && rig.eyes[0] != null)
            {
                var eyes = rig.eyes[0];
                groups.Add(eyes);
                for (int s = -1; s <= 1; s += 2)
                {
                    var turn = Quaternion.Euler(0, 17f * s, 0);
                    Vector3 Eye(float z) => new Vector3(0.099f * s, 0, 0.226f) + turn * new Vector3(0, 0, z);
                    kit.Custom(eyes, HeroFaceMeshes.Dab, Eye(0.03f), new Vector3(0.142f, 0.136f, 0.03f), dark, turn.eulerAngles);
                    kit.Custom(eyes, HeroFaceMeshes.Dab, Eye(0.04f), new Vector3(0.074f, 0.084f, 0.026f), cold, turn.eulerAngles, 0.75f);
                }
            }

            var body = rig.body != null ? rig.body : rig.transform;
            groups.Add(body);
            float chest = rig.focus != null ? rig.transform.InverseTransformPoint(rig.focus.position).y : 1.1f;

            // The crack: a jagged line laid on whatever the class wears, found by looking at the body from the front.
            var skin = BodyTriangles(rig, body);
            var line = new[]
            {
                new Vector2(-0.17f, 0.2f), new Vector2(-0.08f, 0.13f), new Vector2(-0.11f, 0.05f), new Vector2(0.02f, 0f), new Vector2(-0.02f, -0.1f),
                new Vector2(-0.08f, 0.13f), new Vector2(0.05f, 0.18f), new Vector2(0.02f, 0f), new Vector2(0.12f, -0.03f),
            };
            for (int i = 0; i + 1 < line.Length; i++)
            {
                // The line has three strokes: down the chest, and two short branches.
                if (i == 4 || i == 6) continue;
                for (int half = 0; half < 2; half++)
                {
                    var a = Vector2.Lerp(line[i], line[i + 1], half * 0.5f);
                    var b = Vector2.Lerp(line[i], line[i + 1], half * 0.5f + 0.5f);
                    if (!Front(skin, a.x, chest + a.y, out var p) || !Front(skin, b.x, chest + b.y, out var q) || Mathf.Abs(p.z - q.z) > 0.12f) continue;
                    var from = body.InverseTransformPoint(rig.transform.TransformPoint(p));
                    var to = body.InverseTransformPoint(rig.transform.TransformPoint(q));
                    var along = to - from;
                    var euler = Quaternion.FromToRotation(Vector3.up, along).eulerAngles;
                    kit.Box(body, (from + to) * 0.5f, new Vector3(0.05f, along.magnitude + 0.02f, 0.012f), dark, euler);
                    kit.Box(body, (from + to) * 0.5f, new Vector3(0.022f, along.magnitude + 0.01f, 0.03f), cold, euler, 0.75f);
                }
            }

            kit.Bake(rig.transform, groups, _kit.Art.toonBaked);
        }

        /// <summary>The body's own triangles (not the head, arms or legs) in the rig's space, three points each.</summary>
        private static List<Vector3> BodyTriangles(CharacterRig rig, Transform body)
        {
            var points = new List<Vector3>();
            var toRig = rig.transform.worldToLocalMatrix;
            foreach (var filter in body.GetComponentsInChildren<MeshFilter>())
            {
                var t = filter.transform;
                if (filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                if (Under(t, rig.head) || Under(t, rig.weaponArm) || Under(t, rig.offArm) || Under(t, rig.leftLeg) || Under(t, rig.rightLeg)) continue;
                var matrix = toRig * t.localToWorldMatrix;
                var vertices = filter.sharedMesh.vertices;
                foreach (int index in filter.sharedMesh.triangles) points.Add(matrix.MultiplyPoint3x4(vertices[index]));
            }

            return points;
        }

        private static bool Under(Transform t, Transform limb) => limb != null && t.IsChildOf(limb);

        /// <summary>The frontmost point of the triangles at (x, y), seen from the front.</summary>
        private static bool Front(List<Vector3> triangles, float x, float y, out Vector3 at)
        {
            float best = float.NegativeInfinity;
            for (int i = 0; i + 2 < triangles.Count; i += 3)
            {
                Vector3 a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                if (Mathf.Abs(area) < 1e-8f) continue;
                float u = ((x - a.x) * (c.y - a.y) - (c.x - a.x) * (y - a.y)) / area;
                float v = ((b.x - a.x) * (y - a.y) - (x - a.x) * (b.y - a.y)) / area;
                if (u < 0f || v < 0f || u + v > 1f) continue;
                best = Mathf.Max(best, a.z + u * (b.z - a.z) + v * (c.z - a.z));
            }

            at = new Vector3(x, y, best);
            return best > float.NegativeInfinity;
        }

        /// <summary>
        /// The current heir, reflected: the same class, looks and genes with the
        /// hands swapped (a mirror image holds the weapon in the other hand),
        /// silvered glass with a bright rim, mirror shards turning round it.
        /// </summary>
        private CharacterRig MirrorShade(Transform parent, HeroSpec subject)
        {
            var genes = new List<GeneId>();
            if (subject.Genes != null) genes.AddRange(subject.Genes);
            if (!genes.Remove(GeneId.MirrorHanded)) genes.Add(GeneId.MirrorHanded);
            var reflected = new HeroSpec(subject.HeroClass, genes, subject.Look, subject.ParentLook, subject.Age);

            var model = _cast.Heroes.BuildShade(parent, reflected);
            var rig = model.Rig;
            rig.name = "MirrorShade";
            Wash(rig.transform, GlassTint, 0.5f, 1f);
            rig.restFlash = GlassVeil;
            rig.restFlashColor = GlassVeilColor;

            // Shards of the mirror it stepped out of, turning slowly round it.
            var f = new Frame { Rig = rig, Kit = new EnemyKit(), Life = rig.gameObject.AddComponent<EnemyLife>() };
            var orbit = Part(f, rig.transform, "Shards", new Vector3(0, 1.05f, 0));
            var glass = Hex(0xCFE0FF);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                var at = new Vector3(Mathf.Cos(a) * 0.72f, Mathf.Sin(i * 2.1f) * 0.35f, Mathf.Sin(a) * 0.5f);
                f.Kit.Custom(orbit, ShapeMeshes.Shard, at, new Vector3(0.12f, 0.26f, 0.03f), i % 2 == 0 ? glass : Hex(0x9FB4FF),
                    new Vector3(i * 37f, i * 71f, i * 23f), 0.9f);
            }

            f.Kit.Bake(rig.transform, f.Groups, _kit.Art.toonBaked);
            f.Life.Spin(orbit, new Vector3(0, 24f, 0));
            var halo = Glow(rig.transform, new Vector3(0, 1.1f, -0.3f), 2.3f, new Color(0.65f, 0.78f, 1f, 0.32f), "Halo");
            f.Life.Halo(halo.transform, halo, new Color(0.65f, 0.78f, 1f, 0.32f), 0.2f, 0.6f);
            // A pale glass sheen over the front of the body, breathing: the echo looks lit through.
            var sheen = Glow(rig.transform, new Vector3(0, 1.0f, -0.42f), 1.5f, new Color(0.75f, 0.82f, 1f, 0.22f), "Halo");
            f.Life.Halo(sheen.transform, sheen, new Color(0.75f, 0.82f, 1f, 0.22f), 0.3f, 0.9f);
            f.Life.Seal();
            rig.RefreshRenderers();
            return rig;
        }
    }
}
