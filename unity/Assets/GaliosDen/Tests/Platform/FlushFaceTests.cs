using System.Collections.Generic;
using System.Linq;
using GaliosDen.Editor;
using GaliosDen.Game.Art;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Platform.Tests
{
    /// <summary>
    /// Two solid faces on one plane fight in the depth buffer and crawl as the camera moves
    /// (the black speckle a phone showed). Guards the fix: the kit's parts are kept apart when baked.
    /// </summary>
    public sealed class FlushFaceTests
    {
        [Test]
        public void A_smaller_part_always_moves_out_further_than_a_larger_one()
        {
            Assert.That(FaceSeparation.Push(0.1f), Is.GreaterThan(FaceSeparation.Push(1f)));
            Assert.That(FaceSeparation.Push(1f), Is.GreaterThan(FaceSeparation.Push(8f)));
            Assert.That(FaceSeparation.Push(0f), Is.LessThanOrEqualTo(FaceSeparation.Reach), "never more than a few millimetres");
        }

        [Test]
        public void A_box_set_flush_into_a_wall_ends_up_in_front_of_it()
        {
            var cube = MeshFactory.Primitive(PrimitiveType.Cube);
            // A 4 m wall and a 0.4 m stone whose front faces both lie on z = -0.5.
            var wall = FaceSeparation.Apply(cube, Matrix4x4.Scale(new Vector3(4f, 3f, 1f)));
            var stone = FaceSeparation.Apply(cube, Matrix4x4.TRS(new Vector3(0, 0, -0.3f), Quaternion.identity, new Vector3(0.4f, 0.4f, 0.4f)));
            float wallFront = wall.MultiplyPoint3x4(new Vector3(0, 0, -0.5f)).z;
            float stoneFront = stone.MultiplyPoint3x4(new Vector3(0, 0, -0.5f)).z;
            Assert.That(stoneFront, Is.LessThan(wallFront - 0.0005f), "the stone's face is at least half a millimetre in front");
            Assert.That(wallFront, Is.EqualTo(-0.5f).Within(0.001f), "the wall barely moves");
        }

        [Test]
        public void A_tube_with_a_hollow_side_faces_out_all_round()
        {
            // A feather's cross-section: the vane droops below its own underside, so "away from the middle" is wrong there.
            var mesh = SculptMeshes.Grid("GD_TestGutter", 8, 6, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float side = Mathf.Cos(a);
                return new Vector3(side * 0.1f, v, Mathf.Sin(a) * 0.02f - side * side * 0.04f);
            }, null, null);
            // Neighbours that face the same way run along their shared edge in opposite directions.
            var edges = new HashSet<(int, int)>();
            var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                for (int e = 0; e < 3; e++) Assert.That(edges.Add((triangles[i + e], triangles[i + (e + 1) % 3])), Is.True, "two neighbours face opposite ways");
            }

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Off_under_old_graphics_the_matrix_is_left_alone()
        {
            var cube = MeshFactory.Primitive(PrimitiveType.Cube);
            var m = Matrix4x4.TRS(Vector3.one, Quaternion.Euler(0, 30, 0), Vector3.one * 2f);
            try
            {
                FaceSeparation.Enabled = false;
                Assert.That(FaceSeparation.Apply(cube, m), Is.EqualTo(m));
            }
            finally
            {
                FaceSeparation.Enabled = true;
            }
        }

        [Test]
        public void The_first_crypt_corridor_has_far_less_solid_face_fighting_than_before()
        {
            float before, after;
            try
            {
                FaceSeparation.Enabled = false;
                before = SolidFightArea(FirstPlace());
                FaceSeparation.Enabled = true;
                after = SolidFightArea(FirstPlace());
            }
            finally
            {
                FaceSeparation.Enabled = true;
            }

            Debug.Log($"Crypt corridor, solid faces fighting: {before:0.0} m2 before, {after:0.0} m2 after");
            Assert.That(before, Is.GreaterThan(10f), "the audit still finds the old fault (else it measures nothing)");
            Assert.That(after, Is.LessThan(before * 0.25f));
        }

        private static List<CoplanarAudit.Finding> FirstPlace()
        {
            using (var places = CoplanarAudit.AllPlaces().GetEnumerator())
            {
                Assert.That(places.MoveNext(), Is.True);
                return places.Current.Item2;
            }
        }

        // Faces at or above the floor only: what lies under it is never seen.
        private static float SolidFightArea(List<CoplanarAudit.Finding> findings) =>
            findings.Where(f => !f.A.Contains("[transparent]") && !f.B.Contains("[transparent]") && f.At.y > -0.05f).Sum(f => f.Area);
    }
}
