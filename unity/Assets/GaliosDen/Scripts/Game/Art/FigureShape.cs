using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// The geometry a figure is baked from, held in plain arrays: a mesh is
    /// read once and its doubled corners (a lathe's seam, a ball's poles) are
    /// joined, so the hero and enemy kits copy it without asking Unity again.
    /// It also sweeps strokes: a rounded section carried along a curve and
    /// tapered as it goes, for brows and lashes, hair, plumes, straps, horns
    /// and hooks, which were rows of little boxes and balls before.
    /// </summary>
    public sealed class FigureShape
    {
        private static readonly Dictionary<Mesh, FigureShape> Known = new Dictionary<Mesh, FigureShape>();
        private static readonly Dictionary<int, FigureShape> Balls = new Dictionary<int, FigureShape>();
        private static FigureShape _cone;
        private static FigureShape _wideCone;

        public readonly Vector3[] Vertices;
        public readonly Vector3[] Normals;
        public readonly int[] Triangles;

        /// <summary>Where each corner lies along a sweep, 0 at its start and 1 at its end; null for every other shape.</summary>
        public readonly float[] Along;

        /// <summary>What each corner multiplies the paint by (the shade in a fold, the light on a rim); null for a plain shape.</summary>
        public readonly Color[] Tints;

        private FigureShape(Vector3[] vertices, Vector3[] normals, int[] triangles, float[] along = null, Color[] tints = null)
        {
            Vertices = vertices;
            Normals = normals;
            Triangles = triangles;
            Along = along;
            Tints = tints;
            var low = vertices.Length > 0 ? vertices[0] : Vector3.zero;
            var high = low;
            foreach (var vertex in vertices)
            {
                low = Vector3.Min(low, vertex);
                high = Vector3.Max(high, vertex);
            }

            Foot = low.y;
            Top = high.y;
            Middle = (low + high) * 0.5f;
        }

        /// <summary>The lowest and the highest point of the shape along its own Y.</summary>
        public float Foot { get; }

        public float Top { get; }

        /// <summary>The middle of the box round the shape.</summary>
        public Vector3 Middle { get; }

        /// <summary>The arrays of a shared mesh, with equal corners joined. Kept for good: only pass meshes that are built once.</summary>
        public static FigureShape Of(Mesh mesh)
        {
            if (Known.TryGetValue(mesh, out var shape)) return shape;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            var colors = mesh.colors;
            bool tinted = colors.Length == vertices.Length;
            var keptC = tinted ? new List<Color>(vertices.Length) : null;
            var place = new Dictionary<(Vector3Int, Vector3Int, Vector3Int), int>(vertices.Length);
            var map = new int[vertices.Length];
            var keptV = new List<Vector3>(vertices.Length);
            var keptN = new List<Vector3>(vertices.Length);
            for (int i = 0; i < vertices.Length; i++)
            {
                var key = (Vector3Int.RoundToInt(vertices[i] * 20000f), Vector3Int.RoundToInt(normals[i] * 200f),
                    tinted ? Vector3Int.RoundToInt(new Vector3(colors[i].r, colors[i].g, colors[i].b) * 250f) : Vector3Int.zero);
                if (!place.TryGetValue(key, out int at))
                {
                    at = keptV.Count;
                    place[key] = at;
                    keptV.Add(vertices[i]);
                    keptN.Add(normals[i]);
                    keptC?.Add(colors[i]);
                }

                map[i] = at;
            }

            var kept = new List<int>(triangles.Length);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = map[triangles[i]];
                int b = map[triangles[i + 1]];
                int c = map[triangles[i + 2]];
                if (a == b || b == c || a == c) continue;
                kept.Add(a);
                kept.Add(b);
                kept.Add(c);
            }

            return Known[mesh] = new FigureShape(keptV.ToArray(), keptN.ToArray(), kept.ToArray(), null, keptC?.ToArray());
        }

        /// <summary><paramref name="paint"/> under a tint; its alpha is emission and stays.</summary>
        public static Color Tinted(Color paint, Color tint) =>
            new Color(Mathf.Min(1f, paint.r * tint.r), Mathf.Min(1f, paint.g * tint.g), Mathf.Min(1f, paint.b * tint.b), paint.a);

        /// <summary>A ball one unit wide (or a pill one wide and two tall), as fine as its size on screen asks for.</summary>
        public static FigureShape Round(float size, bool pill = false)
        {
            // Rivets, knuckles, limbs and heads, great bellies. An odd ring count keeps a pill's middle straight.
            int segments = size < 0.07f ? 8 : size < 0.14f ? 10 : size < 0.24f ? 13 : size < 0.42f ? 18 : 26;
            int rings = size < 0.07f ? 5 : size < 0.14f ? 7 : size < 0.24f ? 9 : size < 0.42f ? 11 : 15;
            int key = segments * 2 + (pill ? 1 : 0);
            if (Balls.TryGetValue(key, out var shape)) return shape;
            var vertices = new List<Vector3> { Vector3.up * (pill ? 1f : 0.5f) };
            var normals = new List<Vector3> { Vector3.up };
            for (int r = 1; r < rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                float y = Mathf.Cos(phi);
                float lift = pill ? (y > 0f ? 0.5f : -0.5f) : 0f;
                for (int s = 0; s < segments; s++)
                {
                    float theta = 2f * Mathf.PI * s / segments;
                    var n = new Vector3(Mathf.Cos(theta) * Mathf.Sin(phi), y, Mathf.Sin(theta) * Mathf.Sin(phi));
                    vertices.Add(n * 0.5f + Vector3.up * lift);
                    normals.Add(n);
                }
            }

            int last = vertices.Count;
            vertices.Add(Vector3.down * (pill ? 1f : 0.5f));
            normals.Add(Vector3.down);
            var triangles = new List<int>();
            for (int s = 0; s < segments; s++)
            {
                int t = (s + 1) % segments;
                triangles.Add(0);
                triangles.Add(1 + t);
                triangles.Add(1 + s);
                for (int r = 0; r < rings - 2; r++)
                {
                    int a = 1 + r * segments;
                    int b = a + segments;
                    triangles.Add(a + s);
                    triangles.Add(a + t);
                    triangles.Add(b + s);
                    triangles.Add(b + s);
                    triangles.Add(a + t);
                    triangles.Add(b + t);
                }

                int low = 1 + (rings - 2) * segments;
                triangles.Add(low + s);
                triangles.Add(low + t);
                triangles.Add(last);
            }

            return Balls[key] = new FigureShape(vertices.ToArray(), normals.ToArray(), triangles.ToArray());
        }

        /// <summary>A cone one unit tall and wide like the world's, but smooth round its side and blunt by a hair at the tip.</summary>
        public static FigureShape Cone(float size) => size > 0.24f ? _wideCone ??= Turn(20) : _cone ??= Turn(12);

        private static FigureShape Turn(int sides) => Of(ShapeMeshes.Lathe("GD_FigureCone" + sides, new[]
        {
            new Vector2(0.47f, -0.5f), new Vector2(0.5f, -0.465f), new Vector2(0.27f, 0f), new Vector2(0.05f, 0.445f), new Vector2(0f, 0.5f),
        }, sides, false));

        // ---------- Sweeps ----------

        /// <summary>
        /// Carries a rounded section along a smooth curve through
        /// <paramref name="keys"/> (xyz the point, w the full width there).
        /// <paramref name="depth"/> is the thickness as a share of the width,
        /// measured along <paramref name="facing"/>; <paramref name="square"/>
        /// above 2 squares the section off, for straps and hoops of plate.
        /// </summary>
        public static FigureShape Stroke(Vector4[] keys, float depth, Vector3 facing, int steps = 3, int sides = 6, float square = 2f)
        {
            int rings = (keys.Length - 1) * steps + 1;
            var path = new Vector3[rings];
            var half = new Vector2[rings];
            for (int i = 0; i < rings; i++)
            {
                float t = i / (float)steps;
                int k = Mathf.Min(keys.Length - 2, (int)t);
                var p = Spline(keys[Mathf.Max(0, k - 1)], keys[k], keys[k + 1], keys[Mathf.Min(keys.Length - 1, k + 2)], t - k);
                path[i] = p;
                float w = Mathf.Max(0.0005f, p.w * 0.5f);
                half[i] = new Vector2(w, w * depth);
            }

            return Sweep(path, half, facing, sides, false, square);
        }

        /// <summary>
        /// A band along an ellipse in the XY plane, from one angle to another
        /// (degrees from +X towards +Y): <paramref name="thickness"/> across and
        /// along Z. A whole turn closes; a thin open one tapers like a brush stroke.
        /// </summary>
        public static FigureShape Band(Vector2 radius, float fromDeg, float toDeg, int segments, Vector2 thickness)
        {
            float turn = Mathf.Abs(toDeg - fromDeg);
            bool closed = turn > 359.5f;
            bool brush = !closed && Mathf.Max(thickness.x, thickness.y) < 0.03f;
            float reach = Mathf.Max(radius.x, radius.y);
            int count = Mathf.Max(segments, Mathf.CeilToInt(turn / (reach > 0.18f ? 13f : 20f)));
            int rings = closed ? count : count + 1;
            var path = new Vector3[rings];
            var half = new Vector2[rings];
            for (int i = 0; i < rings; i++)
            {
                float t = i / (float)count;
                float a = Mathf.Lerp(fromDeg, toDeg, t) * Mathf.Deg2Rad;
                path[i] = new Vector3(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y, 0f);
                float w = brush ? Mathf.Lerp(0.5f, 1.12f, Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)))) : 1f;
                half[i] = thickness * (0.5f * w);
            }

            return Sweep(path, half, Vector3.forward, brush ? 6 : 8, closed, brush ? 2f : 5f);
        }

        /// <summary>The section's half width lies across the path, its half depth along <paramref name="facing"/>.</summary>
        private static FigureShape Sweep(Vector3[] path, Vector2[] half, Vector3 facing, int sides, bool closed, float square)
        {
            int rings = path.Length;
            int size = rings * sides + (closed ? 0 : 2);
            var vertices = new Vector3[size];
            var normals = new Vector3[size];
            var along = new float[size];
            var triangles = new List<int>((rings * sides + (closed ? 0 : sides)) * 6);
            var unit = new Vector2[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = 2f * Mathf.PI * s / sides;
                var c = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                unit[s] = square <= 2f ? c : new Vector2(Mathf.Sign(c.x) * Mathf.Pow(Mathf.Abs(c.x), 2f / square), Mathf.Sign(c.y) * Mathf.Pow(Mathf.Abs(c.y), 2f / square));
            }

            for (int i = 0; i < rings; i++)
            {
                var before = path[closed ? (i + rings - 1) % rings : Mathf.Max(0, i - 1)];
                var after = path[closed ? (i + 1) % rings : Mathf.Min(rings - 1, i + 1)];
                var way = (after - before).normalized;
                var across = Vector3.Cross(way, facing);
                if (across.sqrMagnitude < 1e-6f) across = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right);
                across.Normalize();
                var deep = Vector3.Cross(across, way).normalized;
                for (int s = 0; s < sides; s++)
                {
                    int v = i * sides + s;
                    vertices[v] = path[i] + across * (unit[s].x * half[i].x) + deep * (unit[s].y * half[i].y);
                    float a = 2f * Mathf.PI * s / sides;
                    normals[v] = (across * (Mathf.Cos(a) / Mathf.Max(1e-4f, half[i].x)) + deep * (Mathf.Sin(a) / Mathf.Max(1e-4f, half[i].y))).normalized;
                    along[v] = i / Mathf.Max(1f, rings - 1f);
                }
            }

            for (int i = 0; i < (closed ? rings : rings - 1); i++)
            {
                int a = i * sides;
                int b = (i + 1) % rings * sides;
                for (int s = 0; s < sides; s++)
                {
                    int t = (s + 1) % sides;
                    triangles.Add(a + s);
                    triangles.Add(a + t);
                    triangles.Add(b + s);
                    triangles.Add(b + s);
                    triangles.Add(a + t);
                    triangles.Add(b + t);
                }
            }

            if (!closed)
            {
                for (int end = 0; end < 2; end++)
                {
                    int ring = end == 0 ? 0 : (rings - 1) * sides;
                    int tip = rings * sides + end;
                    int i = end == 0 ? 0 : rings - 1;
                    var way = (end == 0 ? path[0] - path[1] : path[rings - 1] - path[rings - 2]).normalized;
                    vertices[tip] = path[i] + way * (Mathf.Min(half[i].x, half[i].y) * (square > 2f ? 0.15f : 0.8f));
                    normals[tip] = way;
                    along[tip] = end;
                    for (int s = 0; s < sides; s++)
                    {
                        int t = (s + 1) % sides;
                        triangles.Add(tip);
                        triangles.Add(ring + (end == 0 ? t : s));
                        triangles.Add(ring + (end == 0 ? s : t));
                    }
                }
            }

            return new FigureShape(vertices, normals, Outward(vertices, normals, triangles), along);
        }

        /// <summary>Winds every triangle to face the way its corners' normals do.</summary>
        private static int[] Outward(Vector3[] vertices, Vector3[] normals, List<int> triangles)
        {
            var result = triangles.ToArray();
            for (int i = 0; i < result.Length; i += 3)
            {
                int a = result[i];
                int b = result[i + 1];
                int c = result[i + 2];
                if (Vector3.Dot(Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]), normals[a] + normals[b] + normals[c]) >= 0f) continue;
                result[i + 1] = c;
                result[i + 2] = b;
            }

            return result;
        }

        private static Vector4 Spline(Vector4 a, Vector4 b, Vector4 c, Vector4 d, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            var p = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
            // The width must not swing past the keys it runs between.
            p.w = Mathf.Lerp(b.w, c.w, Mathf.SmoothStep(0f, 1f, t));
            return p;
        }
    }
}
