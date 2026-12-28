using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Shapes only heroes wear, built once in code: hanging cloth that flares,
    /// folds and splits (capes, their lining and hem) and open shells turned
    /// from a profile (a neck guard, a collar). All are the same on both sides
    /// of their YZ plane, so a mirrored hero can wear them.
    /// </summary>
    internal static class HeroShapes
    {
        private const int Rows = 10;
        private const int Columns = 11;

        /// <summary>Where the split of a parted cape begins, as a share of its length, and its half width at the hem.</summary>
        private const float SplitFrom = 0.42f;
        private const float SplitHalf = 0.085f;

        /// <summary>The ridges of cloth on either side of the middle, and how far they stand out at the hem (metres).</summary>
        private const float Folds = 2.5f;
        private const float FoldDeep = 0.05f;

        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>The outside of a cape: one unit wide at the hem, one long, hanging from Y = 0; its folds are in metres along Z.</summary>
        public static Mesh Cape(bool split) => Sheet(split ? "GD_CapeSplit" : "GD_Cape", split, 0f, 1f, 0f, 0.02f, true, false);

        /// <summary>The inside of the same cape, for a darker cloth.</summary>
        public static Mesh CapeLining(bool split) => Sheet(split ? "GD_CapeSplitLining" : "GD_CapeLining", split, 0f, 1f, 0f, 0.02f, false, true);

        /// <summary>The band round its lower edge.</summary>
        public static Mesh CapeHem(bool split) => CapeBand(split, 0.93f, 1.012f);

        /// <summary>A band across the whole cape between two heights (shares of its length), standing clear of the cloth.</summary>
        public static Mesh CapeBand(bool split, float from, float to) =>
            Sheet((split ? "GD_CapeSplitBand" : "GD_CapeBand") + Mathf.RoundToInt(from * 1000f) + "_" + Mathf.RoundToInt(to * 1000f), split, from, to, 0.007f, 0.034f, true, true);

        /// <summary>The same cape with its lower edge ripped into points of uneven length: the outside, or the lining.</summary>
        public static Mesh CapeTorn(bool split, bool lining) =>
            Sheet((split ? "GD_CapeSplitTorn" : "GD_CapeTorn") + (lining ? "Lining" : ""), split, 0f, 1f, 0f, 0.02f, !lining, lining, torn: true);

        /// <summary>A piece sewn on one half of a cape (<paramref name="side"/> -1 or 1), cut from the same folds: a patch, a stripe.</summary>
        public static Mesh CapePatch(bool split, int side, float fromAlong, float toAlong, float from, float to) =>
            Sheet("GD_CapePatch" + (split ? "S" : "") + side + "_" + Mathf.RoundToInt(fromAlong * 1000f) + "_" + Mathf.RoundToInt(toAlong * 1000f) + "_" + Mathf.RoundToInt(from * 1000f) + "_" + Mathf.RoundToInt(to * 1000f),
                split, from, to, 0.008f, 0.012f, true, false, fromAlong, toAlong, side);

        /// <summary>A point on the outside of a cape, in the space of its mesh, and the way the cloth faces there.</summary>
        public static Vector3 CapePoint(int side, float along, float down, bool split, out Vector3 normal)
        {
            const float h = 0.02f;
            normal = Vector3.Cross(At(side, along + h, down, split) - At(side, along - h, down, split), At(side, along, down + h, split) - At(side, along, down - h, split)).normalized;
            if (normal.z > 0f) normal = -normal;
            return At(side, along, down, split);
        }

        /// <summary>How long each strip of a torn cape is, from the middle out, on the left and on the right.</summary>
        private static readonly float[][] Torn =
        {
            new[] { 1.02f, 1.1f, 0.9f, 1.0f, 1.17f, 0.96f, 0.85f, 1.03f, 1.12f, 0.92f, 1.04f, 0.86f },
            new[] { 0.94f, 1.05f, 1.16f, 0.93f, 0.84f, 0.98f, 1.1f, 0.95f, 1.0f, 1.13f, 0.9f, 1.02f },
        };

        /// <summary>How far out (towards -Z) a cape hangs in the middle, <paramref name="down"/> of its length from the top.</summary>
        public static float CapeDepth(float down) => Hang(0f, down, 1f);

        private static float Hang(float across, float down) => Hang(across, down, Ridge(across));

        private static float Hang(float across, float down, float ridge)
        {
            // Wrapped forward round the shoulders, resting on the back, swinging out below it; the folds open towards the hem.
            float wrap = 0.1f * across * across * across * (1f - 0.55f * down);
            float belly = 0.035f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, down * 0.95f)) + 0.035f * down + 0.035f * down * down * down;
            return wrap - belly - FoldDeep * Mathf.Lerp(0.12f, 1f, Mathf.Pow(Mathf.Clamp01(down), 1.2f)) * (ridge - 0.6f);
        }

        /// <summary>0 in the valley between two folds, 1 on the crest: round crests, narrow valleys, as heavy cloth hangs.</summary>
        private static float Ridge(float across) => Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * Folds * across)), 0.7f);

        private static Vector3 At(int side, float along, float down, bool split)
        {
            float half = HalfWidth(down);
            float gap = split ? Mathf.Max(0f, (down - SplitFrom) / (1f - SplitFrom)) * SplitHalf : 0f;
            float x = Mathf.Lerp(gap, half, along);
            return new Vector3(x * side, -down, Hang(x / half, down));
        }

        private static float HalfWidth(float down) => 0.5f * Mathf.Lerp(0.78f, 1f, Mathf.Pow(Mathf.Clamp01(down), 0.8f));

        private static Mesh Sheet(string name, bool split, float from, float to, float push, float thick, bool outside, bool inside,
            float fromAlong = 0f, float toAlong = 1f, int only = 0, bool torn = false)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var colors = new List<Color>();
            int rows = Mathf.Max(1, Mathf.FloorToInt((to - from) * Rows));
            int columns = only == 0 ? Columns : Mathf.Max(2, Mathf.CeilToInt((toAlong - fromAlong) * Columns));
            for (int side = -1; side <= 1; side += 2)
            {
                if (only != 0 && side != only) continue;
                var front = new Vector3[(rows + 1) * (columns + 1)];
                var back = new Vector3[front.Length];
                var face = new Vector3[front.Length];
                var paint = new Color[front.Length];
                for (int r = 0; r <= rows; r++)
                {
                    float t = r / (float)rows;
                    for (int c = 0; c <= columns; c++)
                    {
                        float v = Mathf.Lerp(from, to, t) + (torn ? (Torn[side < 0 ? 0 : 1][c] - 1f) * t * t * t : 0f);
                        float u = Mathf.Lerp(fromAlong, toAlong, c / (float)columns);
                        const float h = 0.02f;
                        var across = At(side, u + h, v, split) - At(side, u - h, v, split);
                        var down = At(side, u, v + h, split) - At(side, u, v - h, split);
                        var n = Vector3.Cross(across, down).normalized;
                        if (n.z > 0f) n = -n;
                        int i = r * (columns + 1) + c;
                        var p = At(side, u, v, split);
                        face[i] = n;
                        paint[i] = SculptMeshes.Fold(Ridge(Mathf.Abs(p.x) / HalfWidth(v)), 0.35f + 0.65f * v);
                        front[i] = p + n * push;
                        back[i] = p + n * (push - thick);
                    }
                }

                if (outside)
                {
                    Grid(vertices, normals, triangles, front, face, rows, columns, 1f);
                    colors.AddRange(paint);
                    // The cut edges: along the split (or the middle), the outer side and the hem.
                    for (int r = 0; r < rows; r++)
                    {
                        int a = r * (columns + 1);
                        int b = a + columns + 1;
                        if (split || fromAlong > 0f) Quad(vertices, normals, triangles, front[a], front[b], back[b], back[a], new Vector3(-side, 0f, 0f));
                        Quad(vertices, normals, triangles, front[a + columns], front[b + columns], back[b + columns], back[a + columns], new Vector3(side, 0f, 0f));
                    }

                    int last = rows * (columns + 1);
                    for (int c = 0; c < columns; c++)
                    {
                        Quad(vertices, normals, triangles, front[last + c], front[last + c + 1], back[last + c + 1], back[last + c], Vector3.down);
                        Quad(vertices, normals, triangles, front[c], front[c + 1], back[c + 1], back[c], Vector3.up);
                    }
                }

                while (colors.Count < vertices.Count) colors.Add(Color.white);
                if (inside) Grid(vertices, normals, triangles, back, face, rows, columns, -1f);
                while (colors.Count < vertices.Count) colors.Add(Color.white);
            }

            var sheet = Store(name, vertices, normals, triangles);
            sheet.SetColors(colors);
            return sheet;
        }

        private static void Grid(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3[] points, Vector3[] face, int rows, int columns, float sign)
        {
            int start = vertices.Count;
            for (int i = 0; i < points.Length; i++)
            {
                vertices.Add(points[i]);
                normals.Add(face[i] * sign);
            }

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    int a = start + r * (columns + 1) + c;
                    int b = a + columns + 1;
                    Tri(vertices, triangles, a, a + 1, b, normals[a]);
                    Tri(vertices, triangles, b, a + 1, b + 1, normals[a]);
                }
            }
        }

        /// <summary>
        /// An open shell: a profile of (radius, height) points, bottom to top,
        /// turned <paramref name="half"/> degrees to either side of -Z, with a
        /// thickness inwards and closed edges.
        /// </summary>
        public static Mesh Shell(string name, Vector2[] profile, float half, float thick, int sides = 16)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            int rings = profile.Length;
            int width = sides + 1;
            for (int skin = 0; skin < 2; skin++)
            {
                int start = vertices.Count;
                float sign = skin == 0 ? 1f : -1f;
                for (int i = 0; i < rings; i++)
                {
                    var along = profile[Mathf.Min(rings - 1, i + 1)] - profile[Mathf.Max(0, i - 1)];
                    var n2 = new Vector2(along.y, -along.x).normalized;
                    for (int s = 0; s <= sides; s++)
                    {
                        float a = Mathf.Lerp(-half, half, s / (float)sides) * Mathf.Deg2Rad;
                        var radial = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                        var n = (radial * n2.x + Vector3.up * n2.y).normalized;
                        vertices.Add(radial * profile[i].x + Vector3.up * profile[i].y - n * (skin * thick));
                        normals.Add(n * sign);
                    }
                }

                for (int i = 0; i < rings - 1; i++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        int a = start + i * width + s;
                        int b = a + width;
                        Tri(vertices, triangles, a, a + 1, b, normals[a]);
                        Tri(vertices, triangles, b, a + 1, b + 1, normals[a]);
                    }
                }
            }

            int inner = rings * width;
            for (int s = 0; s < sides; s++)
            {
                Quad(vertices, normals, triangles, vertices[s], vertices[s + 1], vertices[inner + s + 1], vertices[inner + s], Vector3.down);
                int t = (rings - 1) * width + s;
                Quad(vertices, normals, triangles, vertices[t], vertices[t + 1], vertices[inner + t + 1], vertices[inner + t], Vector3.up);
            }

            for (int i = 0; i < rings - 1; i++)
            {
                for (int end = 0; end <= sides; end += sides)
                {
                    int a = i * width + end;
                    int b = a + width;
                    float turn = (end == 0 ? -half : half) * Mathf.Deg2Rad;
                    var facing = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (end == 0 ? -1f : 1f);
                    Quad(vertices, normals, triangles, vertices[a], vertices[b], vertices[inner + b], vertices[inner + a], facing);
                }
            }

            return Store(name, vertices, normals, triangles);
        }

        /// <summary>
        /// A flat outline of (Z, Y) points cut from plate one unit thick along
        /// X, for blades: unlike a slab it may curve inwards. It is filled in
        /// strips between point i and point i from the end, so list one long
        /// side first and then the other one back.
        /// </summary>
        public static Mesh Plate(string name, Vector2[] outline)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            int n = outline.Length;
            // The outline is listed from one side to its mirror image, so point i faces point n - 1 - i.
            for (int side = -1; side <= 1; side += 2)
            {
                var facing = new Vector3(side, 0f, 0f);
                for (int i = 0; i < n / 2 - 1; i++)
                {
                    Vector3 P(int at) => new Vector3(side * 0.5f, outline[at].y, outline[at].x);
                    Quad(vertices, normals, triangles, P(i), P(i + 1), P(n - 2 - i), P(n - 1 - i), facing);
                }
            }

            float turned = 0f;
            for (int i = 0; i < n; i++) turned += outline[i].x * outline[(i + 1) % n].y - outline[(i + 1) % n].x * outline[i].y;
            for (int i = 0; i < n; i++)
            {
                var p = outline[i];
                var q = outline[(i + 1) % n];
                var along = q - p;
                var outward = new Vector2(along.y, -along.x).normalized * Mathf.Sign(turned);
                Quad(vertices, normals, triangles, new Vector3(-0.5f, p.y, p.x), new Vector3(-0.5f, q.y, q.x), new Vector3(0.5f, q.y, q.x), new Vector3(0.5f, p.y, p.x),
                    new Vector3(0f, outward.y, outward.x));
            }

            return Store(name, vertices, normals, triangles);
        }

        /// <summary>
        /// A long feather, one unit from quill to tip along its curve: it rises
        /// from the origin and curls over towards -Z, widest a third of the way
        /// up, with a raised shaft down the middle and two nicks in the vane.
        /// </summary>
        public static Mesh Feather
        {
            get
            {
                const string name = "GD_HeroFeather";
                if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
                const int steps = 20;
                var spine = new Vector3[steps + 1];
                var ups = new Vector3[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    float lean = Mathf.Lerp(-8f, 158f, Mathf.Pow(i / (float)steps, 1.25f)) * Mathf.Deg2Rad;
                    ups[i] = new Vector3(0, Mathf.Sin(lean), Mathf.Cos(lean));
                    if (i < steps) spine[i + 1] = spine[i] + new Vector3(0, Mathf.Cos(lean), -Mathf.Sin(lean)) / steps;
                }

                return Cache[name] = SculptMeshes.Grid(name, 8, steps, true, (u, v) =>
                {
                    int i = Mathf.Min(steps - 1, (int)(v * steps));
                    float t = v * steps - i;
                    var up = Vector3.Lerp(ups[i], ups[i + 1], t);
                    float a = u * Mathf.PI * 2f;
                    float side = Mathf.Cos(a);
                    float half = 0.115f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.05f, 1f, v), 0.72f))), 0.75f) + 0.004f;
                    // The barbs have parted here and there, on one side and then on the other.
                    foreach (float gap in side > 0f ? new[] { 0.45f, 0.7f } : new[] { 0.35f, 0.6f, 0.85f }) half *= 1f - 0.34f * Mathf.Max(0f, 1f - Mathf.Abs(v - gap) * 18f);
                    return Vector3.Lerp(spine[i], spine[i + 1], t) + Vector3.right * (side * half) + up * (Mathf.Sin(a) * 0.022f * (1.1f - v) - half * 0.34f * side * side);
                }, null, (u, v) =>
                {
                    // A light rib, darker barbs, darkest at the tip.
                    float side = Mathf.Abs(Mathf.Cos(u * Mathf.PI * 2f));
                    float shade = Mathf.Lerp(1.12f, 0.84f, side) * Mathf.Lerp(1.04f, 0.74f, v * v);
                    return new Color(shade, shade * 0.98f, Mathf.Lerp(shade, 1f, 0.2f));
                });
            }
        }

        /// <summary>A felt brim, one unit wide and drawn at its true height: it dips a little and lifts at a rolled edge.</summary>
        public static Mesh HatBrim => ShapeMeshes.Lathe("GD_HeroHatBrim", new[]
        {
            new Vector2(0.2f, -0.016f), new Vector2(0.36f, -0.03f), new Vector2(0.455f, -0.018f), new Vector2(0.49f, 0.002f),
            new Vector2(0.5f, 0.018f), new Vector2(0.49f, 0.03f), new Vector2(0.45f, 0.012f), new Vector2(0.36f, -0.002f), new Vector2(0.2f, 0.016f),
        }, 32, false);

        /// <summary>A felt crown, one unit wide and high, rounded over with a dent in the top.</summary>
        public static Mesh HatCrown => ShapeMeshes.Lathe("GD_HeroHatCrown", new[]
        {
            new Vector2(0.5f, -0.05f), new Vector2(0.485f, 0.3f), new Vector2(0.45f, 0.62f), new Vector2(0.38f, 0.84f),
            new Vector2(0.28f, 0.95f), new Vector2(0.16f, 0.93f), new Vector2(0f, 0.86f),
        }, 22, false);

        private static void Quad(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            for (int i = 0; i < 4; i++) normals.Add(facing);
            Tri(vertices, triangles, start, start + 1, start + 2, facing);
            Tri(vertices, triangles, start, start + 2, start + 3, facing);
        }

        /// <summary>Adds a triangle wound so Unity draws the side <paramref name="facing"/> points to.</summary>
        private static void Tri(List<Vector3> vertices, List<int> triangles, int a, int b, int c, Vector3 facing)
        {
            var n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (n.sqrMagnitude < 1e-14f) return;
            bool turn = Vector3.Dot(n, facing) < 0f;
            triangles.Add(a);
            triangles.Add(turn ? c : b);
            triangles.Add(turn ? b : c);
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
