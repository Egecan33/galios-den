using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// The shapes the low-poly cast is built from, all generated in code:
    /// box, ball, capsule, cylinder, cone, torus and a vertex-coloured quad.
    /// </summary>
    public static class MeshFactory
    {
        private static readonly Dictionary<PrimitiveType, Mesh> Primitives = new Dictionary<PrimitiveType, Mesh>();
        private static Mesh _cone;
        private static Mesh _torus;
        private static Mesh _quad;

        /// <summary>
        /// Generated stand-ins for Unity's primitives with the same dimensions
        /// (cube and sphere 1 wide; cylinder and capsule 1 wide, 2 tall). Ours
        /// stay CPU-readable in a player build, which mesh baking needs.
        /// </summary>
        public static Mesh Primitive(PrimitiveType type)
        {
            if (Primitives.TryGetValue(type, out var mesh) && mesh != null) return mesh;

            switch (type)
            {
                case PrimitiveType.Cube: mesh = BuildCube(); break;
                case PrimitiveType.Sphere: mesh = BuildLathe("GD_Sphere", 16, 12, 0f, 0.5f); break;
                case PrimitiveType.Capsule: mesh = BuildLathe("GD_Capsule", 16, 12, 0.5f, 0.5f); break;
                case PrimitiveType.Cylinder: mesh = BuildCylinder(); break;
                default: mesh = Quad; break;
            }

            Primitives[type] = mesh;
            return mesh;
        }

        private static Mesh BuildCube()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            Vector3[] faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var n in faces)
            {
                var u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                var v = Vector3.Cross(n, u);
                int start = vertices.Count;
                vertices.Add((n - u - v) * 0.5f);
                vertices.Add((n - u + v) * 0.5f);
                vertices.Add((n + u + v) * 0.5f);
                vertices.Add((n + u - v) * 0.5f);
                for (int i = 0; i < 4; i++) normals.Add(n);
                // Clockwise seen from outside: Unity's front-face winding.
                triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }

            return Finish("GD_Cube", vertices, normals, triangles);
        }

        /// <summary>A sphere (halfHeight 0) or a capsule: hemispheres pushed apart by halfHeight.</summary>
        private static Mesh BuildLathe(string name, int segments, int rings, float halfHeight, float radius)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                float y = Mathf.Cos(phi);
                float ring = Mathf.Sin(phi);
                float offset = y > 0 ? halfHeight : y < 0 ? -halfHeight : 0;
                for (int s = 0; s <= segments; s++)
                {
                    float theta = 2 * Mathf.PI * s / segments;
                    var n = new Vector3(Mathf.Cos(theta) * ring, y, Mathf.Sin(theta) * ring);
                    vertices.Add(n * radius + Vector3.up * offset);
                    normals.Add(n);
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * (segments + 1) + s;
                    int b = a + segments + 1;
                    triangles.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            }

            return Finish(name, vertices, normals, triangles);
        }

        private static Mesh BuildCylinder()
        {
            const int segments = 16;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (int s = 0; s <= segments; s++)
            {
                float theta = 2 * Mathf.PI * s / segments;
                var n = new Vector3(Mathf.Cos(theta), 0, Mathf.Sin(theta));
                vertices.Add(n * 0.5f + Vector3.down);
                vertices.Add(n * 0.5f + Vector3.up);
                normals.Add(n);
                normals.Add(n);
            }

            for (int s = 0; s < segments; s++)
            {
                int a = s * 2;
                triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
            }

            foreach (float y in new[] { 1f, -1f })
            {
                int center = vertices.Count;
                vertices.Add(new Vector3(0, y, 0));
                normals.Add(new Vector3(0, y, 0));
                for (int s = 0; s <= segments; s++)
                {
                    float theta = 2 * Mathf.PI * s / segments;
                    vertices.Add(new Vector3(Mathf.Cos(theta) * 0.5f, y, Mathf.Sin(theta) * 0.5f));
                    normals.Add(new Vector3(0, y, 0));
                }

                for (int s = 0; s < segments; s++)
                {
                    if (y > 0) triangles.AddRange(new[] { center, center + 2 + s, center + 1 + s });
                    else triangles.AddRange(new[] { center, center + 1 + s, center + 2 + s });
                }
            }

            return Finish("GD_Cylinder", vertices, normals, triangles);
        }

        private static Mesh Finish(string name, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A cone one unit tall and one unit wide, base at y = -0.5, tip at y = +0.5.</summary>
        public static Mesh Cone
        {
            get
            {
                if (_cone != null) return _cone;
                const int segments = 14;
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var triangles = new List<int>();

                // Sides: one triangle per segment with its own normals for flat-ish shading.
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segments;
                    float a1 = (i + 1) * Mathf.PI * 2f / segments;
                    var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
                    var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                    var tip = new Vector3(0, 0.5f, 0);
                    var normal = Vector3.Cross(tip - p0, p1 - p0).normalized;
                    if (normal.y < 0) normal = -normal;
                    int start = vertices.Count;
                    vertices.Add(p0);
                    vertices.Add(tip);
                    vertices.Add(p1);
                    normals.Add(normal);
                    normals.Add(normal);
                    normals.Add(normal);
                    triangles.Add(start);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                }

                // Base cap.
                int center = vertices.Count;
                vertices.Add(new Vector3(0, -0.5f, 0));
                normals.Add(Vector3.down);
                for (int i = 0; i <= segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    vertices.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f));
                    normals.Add(Vector3.down);
                }

                for (int i = 0; i < segments; i++)
                {
                    triangles.Add(center);
                    triangles.Add(center + 1 + i);
                    triangles.Add(center + 2 + i);
                }

                _cone = new Mesh { name = "GD_Cone" };
                _cone.SetVertices(vertices);
                _cone.SetNormals(normals);
                _cone.SetTriangles(triangles, 0);
                _cone.RecalculateBounds();
                return _cone;
            }
        }

        /// <summary>A torus in the XZ plane: major radius 0.5, tube radius 0.12.</summary>
        public static Mesh Torus
        {
            get
            {
                if (_torus != null) return _torus;
                const int major = 24;
                const int minor = 8;
                const float radius = 0.5f;
                const float tube = 0.12f;
                var vertices = new Vector3[(major + 1) * (minor + 1)];
                var normals = new Vector3[vertices.Length];
                var triangles = new List<int>();

                for (int i = 0; i <= major; i++)
                {
                    float u = i * Mathf.PI * 2f / major;
                    var ring = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u));
                    for (int j = 0; j <= minor; j++)
                    {
                        float v = j * Mathf.PI * 2f / minor;
                        var normal = ring * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                        int index = i * (minor + 1) + j;
                        vertices[index] = ring * radius + normal * tube;
                        normals[index] = normal;
                    }
                }

                for (int i = 0; i < major; i++)
                {
                    for (int j = 0; j < minor; j++)
                    {
                        int a = i * (minor + 1) + j;
                        int b = a + minor + 1;
                        triangles.Add(a);
                        triangles.Add(a + 1);
                        triangles.Add(b);
                        triangles.Add(b);
                        triangles.Add(a + 1);
                        triangles.Add(b + 1);
                    }
                }

                _torus = new Mesh { name = "GD_Torus", vertices = vertices, normals = normals };
                _torus.SetTriangles(triangles, 0);
                _torus.RecalculateBounds();
                return _torus;
            }
        }

        /// <summary>A unit quad facing +Z with white vertex colours, for blob shadows and glows.</summary>
        public static Mesh Quad
        {
            get
            {
                if (_quad != null) return _quad;
                _quad = new Mesh
                {
                    name = "GD_Quad",
                    vertices = new[]
                    {
                        new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0),
                        new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0),
                    },
                    uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) },
                    colors = new[] { Color.white, Color.white, Color.white, Color.white },
                    normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                    triangles = new[] { 0, 2, 1, 2, 3, 1 },
                };
                _quad.RecalculateBounds();
                return _quad;
            }
        }
    }
}
