using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Shapes the Unity primitives cannot make, for silhouettes that must read
    /// at phone size: flat slabs cut from a convex outline (axe blades, coffin
    /// lids, fans, spades), lathes turned from a profile (robes, bells, hoods,
    /// candles) and faceted crystal shards. Each mesh is built once, cached by
    /// name and stays CPU-readable, so the hero kit can bake it like any other
    /// shape. Sizes follow the primitives: about one unit across, centred.
    /// </summary>
    public static class ShapeMeshes
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>
        /// A convex outline in the XY plane, extruded one unit along Z (z from
        /// -0.5 to 0.5), flat-shaded. Scale Z for the thickness. The outline
        /// may be listed either way round.
        /// </summary>
        public static Mesh Slab(string name, Vector2[] outline)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var centre = Vector2.zero;
            for (int i = 0; i < outline.Length; i++) centre += outline[i];
            centre /= outline.Length;

            for (int face = -1; face <= 1; face += 2)
            {
                var normal = new Vector3(0, 0, face);
                int start = vertices.Count;
                vertices.Add(new Vector3(centre.x, centre.y, face * 0.5f));
                normals.Add(normal);
                for (int i = 0; i < outline.Length; i++)
                {
                    vertices.Add(new Vector3(outline[i].x, outline[i].y, face * 0.5f));
                    normals.Add(normal);
                }

                for (int i = 0; i < outline.Length; i++)
                {
                    int a = start + 1 + i;
                    int b = start + 1 + (i + 1) % outline.Length;
                    Triangle(vertices, triangles, start, a, b, normal);
                }
            }

            for (int i = 0; i < outline.Length; i++)
            {
                var p0 = outline[i];
                var p1 = outline[(i + 1) % outline.Length];
                var edge = p1 - p0;
                var outward = new Vector3(edge.y, -edge.x, 0).normalized;
                var mid = (p0 + p1) * 0.5f - centre;
                if (Vector2.Dot(new Vector2(outward.x, outward.y), mid) < 0) outward = -outward;
                Quad(vertices, normals, triangles,
                    new Vector3(p0.x, p0.y, -0.5f), new Vector3(p1.x, p1.y, -0.5f),
                    new Vector3(p1.x, p1.y, 0.5f), new Vector3(p0.x, p0.y, 0.5f), outward);
            }

            return Store(name, vertices, normals, triangles);
        }

        /// <summary>
        /// Turns a profile of (radius, height) points, listed bottom to top,
        /// around the Y axis. A first or last point with a radius above zero is
        /// capped flat. <paramref name="faceted"/> gives every face its own
        /// normal (crystals, cut stone); otherwise the surface is smooth.
        /// </summary>
        public static Mesh Lathe(string name, Vector2[] profile, int sides, bool faceted)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            int rings = profile.Length;

            // Outward normal of each profile segment in (radial, up) space.
            var segmentNormals = new Vector2[rings - 1];
            for (int i = 0; i < rings - 1; i++)
            {
                var d = profile[i + 1] - profile[i];
                segmentNormals[i] = new Vector2(d.y, -d.x).normalized;
            }

            if (faceted)
            {
                for (int i = 0; i < rings - 1; i++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        var a0 = Ring(profile[i], s, sides);
                        var a1 = Ring(profile[i], s + 1, sides);
                        var b1 = Ring(profile[i + 1], s + 1, sides);
                        var b0 = Ring(profile[i + 1], s, sides);
                        var centre = (a0 + a1 + b0 + b1) * 0.25f;
                        var radial = new Vector3(centre.x, 0, centre.z).normalized;
                        var hint = radial * segmentNormals[i].x + Vector3.up * segmentNormals[i].y;
                        var face = Vector3.Cross(b0 - a0, a1 - a0);
                        if (face.sqrMagnitude < 1e-10f) face = Vector3.Cross(b1 - a1, a0 - a1);
                        face = face.normalized;
                        if (Vector3.Dot(face, hint) < 0) face = -face;
                        Quad(vertices, normals, triangles, a0, a1, b1, b0, face);
                    }
                }
            }
            else
            {
                int start = vertices.Count;
                for (int i = 0; i < rings; i++)
                {
                    Vector2 n2;
                    if (i == 0) n2 = segmentNormals[0];
                    else if (i == rings - 1) n2 = segmentNormals[rings - 2];
                    else n2 = (segmentNormals[i - 1] + segmentNormals[i]).normalized;
                    for (int s = 0; s <= sides; s++)
                    {
                        float angle = s * Mathf.PI * 2f / sides;
                        var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        vertices.Add(radial * profile[i].x + Vector3.up * profile[i].y);
                        normals.Add((radial * n2.x + Vector3.up * n2.y).normalized);
                    }
                }

                for (int i = 0; i < rings - 1; i++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        int a = start + i * (sides + 1) + s;
                        int b = a + sides + 1;
                        var hint = normals[a] + normals[b + 1];
                        Triangle(vertices, triangles, a, a + 1, b, hint);
                        Triangle(vertices, triangles, b, a + 1, b + 1, hint);
                    }
                }
            }

            if (profile[0].x > 0.0001f) Cap(vertices, normals, triangles, profile[0], sides, Vector3.down);
            if (profile[rings - 1].x > 0.0001f) Cap(vertices, normals, triangles, profile[rings - 1], sides, Vector3.up);
            return Store(name, vertices, normals, triangles);
        }

        /// <summary>A six-sided crystal: a short point below, a long point above, one unit tall.</summary>
        public static Mesh Shard => Lathe("GD_Shard", new[]
        {
            new Vector2(0f, -0.5f), new Vector2(0.38f, -0.28f), new Vector2(0.44f, 0.18f), new Vector2(0f, 0.5f),
        }, 6, true);

        /// <summary>A rough gem: an eight-sided double point, wider than tall.</summary>
        public static Mesh Gem => Lathe("GD_Gem", new[]
        {
            new Vector2(0f, -0.5f), new Vector2(0.5f, 0.05f), new Vector2(0.32f, 0.3f), new Vector2(0f, 0.36f),
        }, 8, true);

        /// <summary>A wedge: a triangular prism pointing up +Y, one unit on each side.</summary>
        public static Mesh Wedge => Slab("GD_Wedge", new[]
        {
            new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0f, 0.5f),
        });

        /// <summary>
        /// The points of an arc of an ellipse, for slab outlines: from
        /// <paramref name="fromDeg"/> to <paramref name="toDeg"/>, counted from +X towards +Y.
        /// </summary>
        public static void Arc(List<Vector2> into, Vector2 centre, Vector2 radius, float fromDeg, float toDeg, int segments)
        {
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, i / (float)segments) * Mathf.Deg2Rad;
                into.Add(centre + new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y));
            }
        }

        private static Vector3 Ring(Vector2 point, int side, int sides)
        {
            float angle = side * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Cos(angle) * point.x, point.y, Mathf.Sin(angle) * point.x);
        }

        private static void Cap(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector2 point, int sides, Vector3 normal)
        {
            int centre = vertices.Count;
            vertices.Add(new Vector3(0, point.y, 0));
            normals.Add(normal);
            for (int s = 0; s <= sides; s++)
            {
                vertices.Add(Ring(point, s, sides));
                normals.Add(normal);
            }

            for (int s = 0; s < sides; s++) Triangle(vertices, triangles, centre, centre + 1 + s, centre + 2 + s, normal);
        }

        private static void Quad(List<Vector3> vertices, List<Vector3> normals, List<int> triangles,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            for (int i = 0; i < 4; i++) normals.Add(normal);
            Triangle(vertices, triangles, start, start + 1, start + 2, normal);
            Triangle(vertices, triangles, start, start + 2, start + 3, normal);
        }

        /// <summary>Adds a triangle wound so Unity draws the side <paramref name="facing"/> points to.</summary>
        private static void Triangle(List<Vector3> vertices, List<int> triangles, int a, int b, int c, Vector3 facing)
        {
            var n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, facing) < 0)
            {
                int t = b;
                b = c;
                c = t;
            }

            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        private static Mesh Store(string name, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            Cache[name] = mesh;
            return mesh;
        }
    }
}
