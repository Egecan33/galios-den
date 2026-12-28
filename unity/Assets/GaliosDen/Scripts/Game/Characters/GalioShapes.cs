using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The cut-stone shapes Galio is built from, shared with the Hall's carved
    /// likeness of him: chamfered blocks (every plate and brick catches a
    /// highlight on its bevel), the pointed gate arch of his chest, wedge
    /// voussoirs, fluted column shafts and the outline of his key's bow. Each
    /// mesh is made once, cached and CPU-readable so the kits can bake it.
    /// Sizes follow the primitives: about one unit across, centred.
    /// </summary>
    public static class GalioShapes
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>A cube with its edges and corners chamfered by 0.14: a dressed stone block.</summary>
        public static Mesh Block => BevelBox("GD_GalioBlock", 0.14f);

        /// <summary>A block with a deep chamfer, almost a cut gem: knuckles, rubble, worn corners.</summary>
        public static Mesh Worn => BevelBox("GD_GalioWorn", 0.26f);

        /// <summary>A gothic pointed arch, flat on the bottom, one unit wide and one tall, extruded one unit along Z.</summary>
        public static Mesh Arch
        {
            get
            {
                if (Cache.TryGetValue("GD_GalioArch", out var cached) && cached != null) return cached;
                var outline = new List<Vector2> { new Vector2(0.5f, -0.5f) };
                // Two arcs of radius 0.8 springing at y = -0.05, each centred on the opposite
                // side, meet in a point at the top (cos a = 0.3 / 0.8 there).
                const int steps = 6;
                const float apex = 67.98f;
                const float squash = 0.742f;
                for (int i = 0; i <= steps; i++)
                {
                    float a = Mathf.Lerp(0f, apex, i / (float)steps) * Mathf.Deg2Rad;
                    outline.Add(new Vector2(-0.3f + Mathf.Cos(a) * 0.8f, -0.05f + Mathf.Sin(a) * 0.8f * squash));
                }

                for (int i = steps - 1; i >= 0; i--)
                {
                    float a = Mathf.Lerp(0f, apex, i / (float)steps) * Mathf.Deg2Rad;
                    outline.Add(new Vector2(0.3f - Mathf.Cos(a) * 0.8f, -0.05f + Mathf.Sin(a) * 0.8f * squash));
                }

                outline.Add(new Vector2(-0.5f, -0.5f));
                var mesh = ShapeMeshes.Slab("GD_GalioArch", outline.ToArray());
                Cache["GD_GalioArch"] = mesh;
                return mesh;
            }
        }

        /// <summary>A wedge stone of an arch, wide end up (+Y), one unit each way.</summary>
        public static Mesh Voussoir => ShapeMeshes.Slab("GD_GalioVoussoir", new[]
        {
            new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.34f, -0.5f), new Vector2(-0.34f, -0.5f),
        });

        /// <summary>A keystone: a wedge that widens upward more sharply, with a flat crown.</summary>
        public static Mesh Keystone => ShapeMeshes.Slab("GD_GalioKeystone", new[]
        {
            new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.28f, -0.5f), new Vector2(-0.28f, -0.5f),
        });

        /// <summary>A tooth or a claw: a squared bar ending in a point (-Y).</summary>
        public static Mesh Fang => ShapeMeshes.Slab("GD_GalioFang", new[]
        {
            new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, -0.1f), new Vector2(0f, -0.5f), new Vector2(-0.5f, -0.1f),
        });

        /// <summary>A tapering lathe for horns and tusks: wide at the bottom, a blunt tip at the top, eight facets.</summary>
        public static Mesh Horn => ShapeMeshes.Lathe("GD_GalioHorn", new[]
        {
            new Vector2(0.5f, -0.5f), new Vector2(0.44f, -0.15f), new Vector2(0.3f, 0.2f), new Vector2(0.12f, 0.46f), new Vector2(0f, 0.5f),
        }, 8, true);

        /// <summary>A fluted column drum: twelve facets, one unit tall and wide.</summary>
        public static Mesh Column => ShapeMeshes.Lathe("GD_GalioColumn", new[]
        {
            new Vector2(0.5f, -0.5f), new Vector2(0.46f, 0f), new Vector2(0.43f, 0.5f),
        }, 12, true);

        /// <summary>A torus-like band of a column (base or capital moulding): a short faceted lathe.</summary>
        public static Mesh Torus => ShapeMeshes.Lathe("GD_GalioTorus", new[]
        {
            new Vector2(0.38f, -0.5f), new Vector2(0.5f, -0.2f), new Vector2(0.5f, 0.2f), new Vector2(0.38f, 0.5f),
        }, 12, true);

        /// <summary>A barrel-shaped chunk of rough stone, wider in the middle: biceps, forearms, thighs.</summary>
        public static Mesh Barrel => ShapeMeshes.Lathe("GD_GalioBarrel", new[]
        {
            new Vector2(0.34f, -0.5f), new Vector2(0.48f, -0.25f), new Vector2(0.5f, 0.05f), new Vector2(0.44f, 0.32f), new Vector2(0.3f, 0.5f),
        }, 9, true);

        /// <summary>A forearm that swells toward the wrist (the bottom, -Y), nine facets.</summary>
        public static Mesh Forearm => ShapeMeshes.Lathe("GD_GalioForearm", new[]
        {
            new Vector2(0.4f, -0.5f), new Vector2(0.5f, -0.32f), new Vector2(0.47f, 0f), new Vector2(0.36f, 0.32f), new Vector2(0.3f, 0.5f),
        }, 9, true);

        /// <summary>A drip of wax: a rounded bead longer than wide, the drop at the bottom.</summary>
        public static Mesh Drip => ShapeMeshes.Lathe("GD_GalioDrip", new[]
        {
            new Vector2(0.3f, 0.5f), new Vector2(0.32f, 0.1f), new Vector2(0.4f, -0.25f), new Vector2(0.34f, -0.42f), new Vector2(0f, -0.5f),
        }, 8, false);

        /// <summary>A six-sided lantern: a pointed foot, a straight glass body and a stepped cap, one unit tall.</summary>
        public static Mesh Lantern => ShapeMeshes.Lathe("GD_GalioLantern", new[]
        {
            new Vector2(0f, -0.5f), new Vector2(0.3f, -0.34f), new Vector2(0.42f, -0.18f), new Vector2(0.42f, 0.2f), new Vector2(0.3f, 0.32f), new Vector2(0.14f, 0.42f), new Vector2(0.1f, 0.5f),
        }, 6, true);

        /// <summary>A low eight-sided drum, capped both ends: wrist cuffs, collars, lantern caps.</summary>
        public static Mesh Cuff => ShapeMeshes.Lathe("GD_GalioCuff", new[]
        {
            new Vector2(0.46f, -0.5f), new Vector2(0.5f, -0.36f), new Vector2(0.5f, 0.36f), new Vector2(0.46f, 0.5f),
        }, 8, true);

        /// <summary>A square pyramid, its base one unit across: crown finials, mountain wedges.</summary>
        public static Mesh Finial => ShapeMeshes.Lathe("GD_GalioFinial", new[]
        {
            new Vector2(0.7f, -0.5f), new Vector2(0f, 0.5f),
        }, 4, true);

        /// <summary>A flat ring of eight straight sides (outer radius 0.5, inner 0.3), one unit deep along Z: the key's bow.</summary>
        public static Mesh Octagon => PolyRing("GD_GalioOctagon", 8, 0.3f);

        /// <summary>A flat ring of ten sides (outer 0.5, inner 0.36), one unit deep along Z: the dark collar round his core.</summary>
        public static Mesh CoreRing => PolyRing("GD_GalioCoreRing", 10, 0.36f);

        /// <summary>
        /// A ring of <paramref name="sides"/> straight segments in the XY plane:
        /// outer radius 0.5, inner <paramref name="inner"/>, z from -0.5 to 0.5.
        /// Flat-shaded, so every face and side catches the toon light; the first
        /// corner sits at 22.5 degrees for eight sides (a flat top and bottom).
        /// </summary>
        public static Mesh PolyRing(string name, int sides, float inner)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            float offset = Mathf.PI / sides;
            for (int i = 0; i < sides; i++)
            {
                float a0 = offset + i * Mathf.PI * 2f / sides;
                float a1 = offset + (i + 1) * Mathf.PI * 2f / sides;
                var o0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * 0.5f;
                var o1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * 0.5f;
                var i0 = o0 * (inner / 0.5f);
                var i1 = o1 * (inner / 0.5f);
                var front = new Vector3(0, 0, -0.5f);
                var back = new Vector3(0, 0, 0.5f);
                var mid = (o0 + o1) * 0.5f;
                Quad(vertices, normals, triangles, o0 + front, o1 + front, i1 + front, i0 + front, Vector3.back);
                Quad(vertices, normals, triangles, o0 + back, i0 + back, i1 + back, o1 + back, Vector3.forward);
                Quad(vertices, normals, triangles, o0 + front, o0 + back, o1 + back, o1 + front, mid.normalized);
                Quad(vertices, normals, triangles, i0 + front, i1 + front, i1 + back, i0 + back, -mid.normalized);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            Cache[name] = mesh;
            return mesh;
        }

        /// <summary>
        /// Several shapes merged into one mesh (a broken arch section made of
        /// its bars): each (mesh, pose) pair is copied in with its pose baked in.
        /// Made once per name and cached. With <paramref name="colors"/> every
        /// shape keeps its own colour (alpha: how much it glows).
        /// </summary>
        public static Mesh Combine(string name, Mesh[] meshes, Matrix4x4[] poses, Color[] colors = null)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var paint = new List<Color>();
            for (int m = 0; m < meshes.Length; m++)
            {
                var pose = poses[m];
                var normalMatrix = pose.inverse.transpose;
                bool flip = pose.determinant < 0f;
                int start = vertices.Count;
                var v = meshes[m].vertices;
                var n = meshes[m].normals;
                for (int i = 0; i < v.Length; i++)
                {
                    vertices.Add(pose.MultiplyPoint3x4(v[i]));
                    normals.Add(normalMatrix.MultiplyVector(n[i]).normalized);
                    if (colors != null) paint.Add(colors[m]);
                }

                var t = meshes[m].triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    triangles.Add(start + t[i]);
                    triangles.Add(start + t[flip ? i + 2 : i + 1]);
                    triangles.Add(start + t[flip ? i + 1 : i + 2]);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            if (colors != null) mesh.SetColors(paint);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            Cache[name] = mesh;
            return mesh;
        }

        /// <summary>One flat-shaded quad, wound to face <paramref name="normal"/>.</summary>
        private static void Quad(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            for (int i = 0; i < 4; i++) normals.Add(normal);
            bool facing = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f;
            if (facing)
            {
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
            else
            {
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 1);
                triangles.Add(start);
                triangles.Add(start + 3);
                triangles.Add(start + 2);
            }
        }

        /// <summary>A low ball, eight sides by five rings, smooth: moss cushions, wax pools, rivets.</summary>
        public static Mesh Lump => ShapeMeshes.Lathe("GD_GalioLump", new[]
        {
            new Vector2(0f, -0.5f), new Vector2(0.3f, -0.4f), new Vector2(0.48f, -0.14f), new Vector2(0.48f, 0.14f), new Vector2(0.3f, 0.4f), new Vector2(0f, 0.5f),
        }, 8, false);

        /// <summary>A low torus in the XZ plane (major radius 0.5, tube 0.12, like the primitive ring): cuffs, chain links, the key's collars.</summary>
        public static Mesh Ring
        {
            get
            {
                const string name = "GD_GalioRing";
                if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
                const int major = 12;
                const int minor = 5;
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var triangles = new List<int>();
                for (int i = 0; i <= major; i++)
                {
                    float u = i * Mathf.PI * 2f / major;
                    var ring = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u));
                    for (int j = 0; j <= minor; j++)
                    {
                        float v = j * Mathf.PI * 2f / minor;
                        var normal = ring * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                        vertices.Add(ring * 0.5f + normal * 0.12f);
                        normals.Add(normal);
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

                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                Cache[name] = mesh;
                return mesh;
            }
        }

        /// <summary>
        /// Galio's gate rune as one finished mesh for the baked toon material
        /// (vertex colour, emission in alpha): two lit posts under a pointed
        /// arch with a keyhole between them, on a dark patch. One unit tall,
        /// facing -Z; his servants wear it on their chests.
        /// </summary>
        public static Mesh GateMark
        {
            get
            {
                const string name = "GD_GalioGateMark";
                if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
                var glow = Palette.GalioGlow;
                var hot = Palette.GalioGlowHot;
                glow.a = 0.15f;
                hot.a = 0.3f;
                var deep = Palette.GalioStoneDeep;
                deep.a = 0f;
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var colors = new List<Color>();
                var triangles = new List<int>();
                var cube = MeshFactory.Primitive(PrimitiveType.Cube);
                void Bar(Vector3 at, Vector3 size, float roll, Color color)
                {
                    var m = Matrix4x4.TRS(at, Quaternion.Euler(0, 0, roll), size);
                    int start = vertices.Count;
                    var v = cube.vertices;
                    var n = cube.normals;
                    for (int i = 0; i < v.Length; i++)
                    {
                        vertices.Add(m.MultiplyPoint3x4(v[i]));
                        normals.Add(m.inverse.transpose.MultiplyVector(n[i]).normalized);
                        colors.Add(color);
                    }

                    foreach (int t in cube.triangles) triangles.Add(start + t);
                }

                Bar(new Vector3(0, 0, 0.02f), new Vector3(0.8f, 1f, 0.04f), 0f, deep);
                Bar(new Vector3(-0.27f, -0.12f, -0.01f), new Vector3(0.12f, 0.56f, 0.04f), 0f, glow);
                Bar(new Vector3(0.27f, -0.12f, -0.01f), new Vector3(0.12f, 0.56f, 0.04f), 0f, glow);
                Bar(new Vector3(-0.14f, 0.27f, -0.01f), new Vector3(0.12f, 0.42f, 0.04f), -42f, glow);
                Bar(new Vector3(0.14f, 0.27f, -0.01f), new Vector3(0.12f, 0.42f, 0.04f), 42f, glow);
                Bar(new Vector3(0, -0.04f, -0.02f), new Vector3(0.15f, 0.15f, 0.04f), 45f, hot);
                Bar(new Vector3(0, -0.24f, -0.02f), new Vector3(0.08f, 0.22f, 0.04f), 0f, hot);

                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                Cache[name] = mesh;
                return mesh;
            }
        }

        /// <summary>
        /// A chamfered unit cube. Each corner splits into three points, one per
        /// face it touches; the faces, the twelve edge bevels and the eight
        /// corner triangles are flat-shaded, so the toon light picks out every
        /// cut edge.
        /// </summary>
        public static Mesh BevelBox(string name, float bevel)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            float i = 0.5f - bevel;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            // Point of corner (sx, sy, sz) lying on the face of the given axis.
            Vector3 P(int axis, float sx, float sy, float sz)
            {
                switch (axis)
                {
                    case 0: return new Vector3(sx * 0.5f, sy * i, sz * i);
                    case 1: return new Vector3(sx * i, sy * 0.5f, sz * i);
                    default: return new Vector3(sx * i, sy * i, sz * 0.5f);
                }
            }

            float[] s = { -1f, 1f };
            // The six faces.
            foreach (float f in s)
            {
                Flat(vertices, normals, triangles, P(0, f, -1, -1), P(0, f, 1, -1), P(0, f, 1, 1), P(0, f, -1, 1));
                Flat(vertices, normals, triangles, P(1, -1, f, -1), P(1, 1, f, -1), P(1, 1, f, 1), P(1, -1, f, 1));
                Flat(vertices, normals, triangles, P(2, -1, -1, f), P(2, 1, -1, f), P(2, 1, 1, f), P(2, -1, 1, f));
            }

            // The twelve edge bevels: between the X and Y faces, Y and Z, X and Z.
            foreach (float a in s)
            {
                foreach (float b in s)
                {
                    Flat(vertices, normals, triangles, P(0, a, b, -1), P(0, a, b, 1), P(1, a, b, 1), P(1, a, b, -1));
                    Flat(vertices, normals, triangles, P(1, -1, a, b), P(1, 1, a, b), P(2, 1, a, b), P(2, -1, a, b));
                    Flat(vertices, normals, triangles, P(0, a, -1, b), P(0, a, 1, b), P(2, a, 1, b), P(2, a, -1, b));
                }
            }

            // The eight corners.
            foreach (float x in s)
            {
                foreach (float y in s)
                {
                    foreach (float z in s) Flat(vertices, normals, triangles, P(0, x, y, z), P(1, x, y, z), P(2, x, y, z));
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            Cache[name] = mesh;
            return mesh;
        }

        /// <summary>A convex polygon around the origin, fanned, its normal pointing away from the centre of the shape.</summary>
        private static void Flat(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, params Vector3[] points)
        {
            var centre = Vector3.zero;
            foreach (var p in points) centre += p;
            centre /= points.Length;
            var normal = Vector3.Cross(points[1] - points[0], points[2] - points[0]).normalized;
            if (Vector3.Dot(normal, centre) < 0f) normal = -normal;

            int start = vertices.Count;
            foreach (var p in points)
            {
                vertices.Add(p);
                normals.Add(normal);
            }

            for (int t = 1; t < points.Length - 1; t++)
            {
                int a = start;
                int b = start + t;
                int c = start + t + 1;
                // Unity draws the side that Cross(b - a, c - a) points to.
                var face = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (Vector3.Dot(face, normal) < 0f)
                {
                    int swap = b;
                    b = c;
                    c = swap;
                }

                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }
        }
    }
}
