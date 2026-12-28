using System;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Surfaces a primitive cannot stand in for: cloth that falls in folds,
    /// a boot with a toe, a chest with shoulders, plates bent round a body.
    /// Each is a small grid pushed onto a formula, built once and cached by
    /// name. A mesh may carry vertex colours: the figure kits multiply the
    /// paint with them (<see cref="FigureShape.Tints"/>), so a fold is darker
    /// in its valley and a plate brighter along its edge.
    /// </summary>
    public static class SculptMeshes
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>Shade at the bottom of a fold, light on its crest: cool and warm, as every other paint here.</summary>
        private static readonly Color Valley = new Color(0.58f, 0.54f, 0.68f);
        private static readonly Color Crest = new Color(1.12f, 1.09f, 1.05f);

        /// <summary>The paint of a fold: 0 in the valley, 1 on the crest; <paramref name="share"/> is how much of it shows.</summary>
        public static Color Fold(float height, float share = 1f) => Color.Lerp(Color.white, Color.Lerp(Valley, Crest, height), share);

        // ---------- Cloth ----------

        /// <summary>
        /// A skirt or a robe turned from a profile of (radius, height) points, bottom to top, its cloth gathered into
        /// <paramref name="folds"/> round pleats that are <paramref name="deep"/> of the radius at the hem and lie flat
        /// at the top; <paramref name="ragged"/> tears the hem up by that much here and there. An <paramref name="even"/> one keeps its
        /// pleats all the way up: a border sewn on the hem of another.
        /// </summary>
        public static Mesh Skirt(string name, Vector2[] profile, int folds, float deep, float ragged = 0f, int perFold = 4, bool even = false)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            float top = profile[profile.Length - 1].y;
            float foot = profile[0].y;
            float Wave(float u) => Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * folds * u)), 0.75f);
            float Fall(float v) => even ? 1f : Mathf.Pow(1f - v, 0.8f);
            return Cache[name] = Grid(name, folds * perFold, (profile.Length - 1) * 2, true, (u, v) =>
            {
                var p = Along(profile, v);
                float angle = u * Mathf.PI * 2f;
                float r = p.x * (1f + deep * Fall(v) * (Wave(u) * 1.4f - 1f));
                float tear = ragged <= 0f ? 0f : ragged * Mathf.Pow(1f - v, 6f) * Mathf.Abs(Mathf.Sin(u * 41f) * Mathf.Sin(u * 17f + 1f)) * (top - foot);
                return new Vector3(Mathf.Sin(angle) * r, p.y + tear, -Mathf.Cos(angle) * r);
            }, p => new Vector3(p.x, 0f, p.z), (u, v) => Fold(Wave(u), 0.25f + 0.75f * Fall(v)));
        }

        /// <summary>
        /// A cloth that hangs from its top edge, one unit wide at the hem and one long, its back to +Z: <paramref name="top"/> is
        /// its width at the shoulders, <paramref name="wrap"/> how far its sides come round the body, and <paramref name="ragged"/>
        /// how deep the hem is torn.
        /// </summary>
        public static Mesh Drape(string name, float folds, float deep, float top, float wrap, float ragged, int columns = 20, int rows = 9)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            float Ridge(float u) => Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * folds * (u - 0.5f) + 0.5f)), 0.75f);
            float Tear(float u)
            {
                // Seven tatters of uneven length, each running to a point.
                float at = u * 7f;
                float point = 1f - Mathf.Abs(2f * Mathf.Repeat(at, 1f) - 1f);
                return ragged * (1f - point) * (0.65f + 0.35f * Mathf.Sin(Mathf.Floor(at) * 2.4f)) + ragged * 0.5f * Mathf.Abs(Mathf.Sin(Mathf.Floor(at) * 1.7f));
            }

            return Cache[name] = Grid(name, columns, rows, false, (u, v) =>
            {
                float down = 1f - v;
                float x = (u - 0.5f) * Mathf.Lerp(top, 1f, Mathf.Pow(down, 0.8f));
                float side = 2f * u - 1f;
                float back = 0.05f * Mathf.Sin(Mathf.PI * down * 0.9f) + 0.07f * down * down + deep * Mathf.Lerp(0.15f, 1f, down) * (Ridge(u) - 0.5f) - wrap * side * side * (1f - 0.45f * down);
                return new Vector3(x, -down * (1f - (ragged > 0f ? Tear(u) * Mathf.Pow(down, 3f) : 0f)), back);
            }, _ => Vector3.forward, (u, v) => Fold(Ridge(u), 0.35f + 0.65f * (1f - v)), 0.028f);
        }

        /// <summary>
        /// A band of fur round something, turned from a profile like <see cref="Skirt"/>: <paramref name="tufts"/> pointed
        /// locks whose tips hang <paramref name="drop"/> below its lower edge and stand out from it.
        /// </summary>
        public static Mesh Fur(string name, Vector2[] profile, int tufts, float drop)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            float Tip(float u) => 1f - Mathf.Abs(2f * Mathf.Repeat(u * tufts, 1f) - 1f);
            return Cache[name] = Grid(name, tufts * 4, (profile.Length - 1) * 2, true, (u, v) =>
            {
                var p = Along(profile, v);
                float angle = u * Mathf.PI * 2f;
                float low = (1f - v) * (1f - v);
                float r = p.x * (1f + 0.1f * (Tip(u) - 0.4f) * (0.3f + low));
                return new Vector3(Mathf.Sin(angle) * r, p.y - drop * low * Mathf.Pow(Tip(u), 1.3f), -Mathf.Cos(angle) * r);
            }, p => new Vector3(p.x, 0f, p.z), (u, v) => Fold(Tip(u), 0.35f + 0.65f * (1f - v)));
        }

        /// <summary>
        /// A soft hat brim: a ring from <paramref name="inner"/> to <paramref name="outer"/> that droops by <paramref name="droop"/>
        /// at its edge and rises and falls <paramref name="waves"/> times round by <paramref name="wave"/>.
        /// </summary>
        public static Mesh Brim(string name, Vector2 inner, Vector2 outer, float droop, float wave, int waves, float thick)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            return Cache[name] = Grid(name, 28, 4, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float out1 = 1f - v;
                var r = Vector2.Lerp(inner, outer, out1);
                return new Vector3(Mathf.Sin(a) * r.x, -droop * out1 * out1 + wave * out1 * Mathf.Cos(a * waves), -Mathf.Cos(a) * r.y);
            }, _ => Vector3.up, (u, v) => Color.Lerp(Color.white, new Color(1.14f, 1.12f, 1.1f), 1f - v), thick);
        }

        // ---------- Feet ----------

        /// <summary>A boot's upper, one unit wide, high and long, its toe towards +Z: square heel, high instep, round full toe.</summary>
        public static Mesh Shoe
        {
            get
            {
                const string name = "GD_SculptShoe";
                if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
                // Height, middle, half length and half width, from the welt to the ankle.
                var keys = new[]
                {
                    new Vector4(0f, 0f, 0.49f, 0.48f), new Vector4(0.2f, 0f, 0.5f, 0.5f), new Vector4(0.42f, -0.02f, 0.465f, 0.485f),
                    new Vector4(0.58f, -0.085f, 0.385f, 0.45f), new Vector4(0.72f, -0.16f, 0.3f, 0.415f), new Vector4(1f, -0.195f, 0.255f, 0.39f),
                };
                return Cache[name] = Grid(name, 16, keys.Length - 1, true, (u, v) =>
                {
                    float at = v * (keys.Length - 1);
                    int i = Mathf.Min(keys.Length - 2, (int)at);
                    var k = Vector4.Lerp(keys[i], keys[i + 1], at - i);
                    return Footprint(u, k.y, k.z, k.w, k.x);
                }, p => new Vector3(p.x, Mathf.Max(0f, p.y - 0.3f) * 1.6f, p.z), null);
            }
        }

        /// <summary>The sole and its welt under <see cref="Shoe"/>, one unit each way, standing on Y = 0.</summary>
        public static Mesh Sole
        {
            get
            {
                const string name = "GD_SculptSole";
                if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
                var keys = new[] { new Vector2(0f, 0f), new Vector2(0.94f, 0f), new Vector2(0.98f, 0.3f), new Vector2(1f, 0.9f), new Vector2(0.95f, 1f), new Vector2(0.7f, 1f) };
                return Cache[name] = Grid(name, 16, keys.Length - 1, true, (u, v) =>
                {
                    int i = Mathf.RoundToInt(v * (keys.Length - 1));
                    return Footprint(u, 0f, 0.5f * keys[i].x, 0.5f * keys[i].x, keys[i].y);
                }, p => new Vector3(p.x, (p.y - 0.5f) * 0.9f, p.z), null);
            }
        }

        private static Vector3 Footprint(float u, float middle, float length, float width, float y)
        {
            float a = u * Mathf.PI * 2f;
            float s = Mathf.Sin(a);
            float c = Mathf.Cos(a);
            // Squarer than an ellipse, fuller over the toes than at the heel.
            float x = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.72f) * width * (1f + 0.1f * c);
            float z = middle + Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.8f) * length;
            return new Vector3(x, y, z);
        }

        // ---------- Bodies ----------

        /// <summary>
        /// A closed body from the hips to the neck, one unit each way: <paramref name="wide"/> and <paramref name="deep"/>
        /// are half sizes at even steps from the bottom to the top, and <paramref name="square"/> (2 round, 4 boxy) its section.
        /// </summary>
        public static Mesh Trunk(string name, float[] wide, float[] deep, float square = 2.5f, int sides = 22)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            float At(float[] keys, float v)
            {
                float at = v * (keys.Length - 1);
                int i = Mathf.Min(keys.Length - 2, (int)at);
                float a = keys[Mathf.Max(0, i - 1)];
                float b = keys[i];
                float c = keys[i + 1];
                float d = keys[Mathf.Min(keys.Length - 1, i + 2)];
                float t = at - i;
                return Mathf.Max(0f, 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
            }

            return Cache[name] = Grid(name, sides, (wide.Length - 1) * 2, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float s = Mathf.Sin(a);
                float c = Mathf.Cos(a);
                return new Vector3(Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2f / square) * At(wide, v), v - 0.5f, Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / square) * At(deep, v));
            }, p => new Vector3(p.x, p.y > 0.3f ? 0.3f : p.y < -0.4f ? -0.1f : 0f, p.z), null);
        }

        // ---------- Plates ----------

        /// <summary>
        /// A plate bent round the Y axis: <paramref name="profile"/> gives (radius, height) from the bottom to the top and
        /// <paramref name="reach"/> how many degrees it goes to the left and to the right of -Z at the same steps. Its rim is brighter, as worn metal is.
        /// </summary>
        public static Mesh Plate(string name, Vector2[] profile, Vector2[] reach, float thick, int columns = 10)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            int rows = profile.Length - 1;
            return Cache[name] = Grid(name, columns, rows, false, (u, v) =>
            {
                var p = Along(profile, v);
                var r = Along(reach, v);
                float a = Mathf.Lerp(-r.x, r.y, u) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * p.x, p.y, -Mathf.Cos(a) * p.x);
            }, p => new Vector3(p.x, 0f, p.z), (u, v) => v < 0.02f || v > 0.98f || u < 0.02f || u > 0.98f ? new Color(1.16f, 1.14f, 1.1f) : Color.white, thick);
        }

        /// <summary>A plate that goes all the way round: a lame of a skirt of armour, a cuff, a collar. Points of (radius, height) from the bottom up.</summary>
        public static Mesh Hoop(string name, Vector2[] profile, float thick, int sides = 24)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            return Cache[name] = Grid(name, sides, profile.Length - 1, true, (u, v) =>
            {
                var p = Along(profile, v);
                float a = u * Mathf.PI * 2f;
                return new Vector3(Mathf.Sin(a) * p.x, p.y, -Mathf.Cos(a) * p.x);
            }, p => new Vector3(p.x, 0f, p.z), (u, v) => v < 0.02f || v > 0.98f ? new Color(1.18f, 1.15f, 1.1f) : Color.white, thick);
        }

        /// <summary>A long bone standing on Y, one unit tall and about as wide: two knuckles at each end of a waisted shaft.</summary>
        public static Mesh Bone
        {
            get
            {
                const string name = "GD_SculptBone";
                if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
                return Cache[name] = Grid(name, 14, 14, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f;
                    float end = Mathf.Abs(2f * v - 1f);
                    float knob = Mathf.Pow(Mathf.Clamp01((end - 0.55f) / 0.45f), 1.4f);
                    float round = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Clamp01((end - 0.8f) / 0.2f), 2.4f)));
                    float w = (0.31f + 0.2f * knob) * round;
                    float s = Mathf.Sin(a);
                    float c = Mathf.Cos(a);
                    // Two knuckles side by side: the ends are wide, with a groove front and back.
                    float groove = 1f - 0.3f * knob * Mathf.Pow(Mathf.Abs(c), 4f);
                    return new Vector3(s * w * (1f + 0.14f * knob), v - 0.5f - Mathf.Sign(v - 0.5f) * 0.05f * knob * (1f - Mathf.Abs(s)), c * w * groove);
                }, null, (u, v) => Color.Lerp(Color.white, new Color(0.84f, 0.78f, 0.78f), 1f - Mathf.Clamp01(Mathf.Abs(2f * v - 1f) * 1.6f)));
            }
        }

        /// <summary>
        /// A skull one unit across that looks along -Z: a high round crown, a brow, sockets and a nose pressed into the bone
        /// and dark inside, hollow temples, cheekbones, and an upper jaw for the teeth to stand in.
        /// </summary>
        public static Mesh Skull
        {
            get
            {
                const string name = "GD_SculptSkull";
                if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
                float Socket(Vector3 p) => p.z > 0f ? 0f : Mathf.Clamp01(1f - Mathf.Pow((Mathf.Abs(p.x) - 0.205f - (p.y + 0.03f) * 0.12f) / 0.148f, 2f) - Mathf.Pow((p.y + 0.03f) / 0.135f, 2f));
                float Nose(Vector3 p) => p.z > 0f || p.y > -0.12f || p.y < -0.275f ? 0f : Mathf.Clamp01(1f - Mathf.Abs(p.x) / (0.018f + 0.3f * (-0.12f - p.y)));
                float Lump(Vector3 p, float x, float y, float wide) => Mathf.Exp(-((Mathf.Abs(p.x) - x) * (Mathf.Abs(p.x) - x) + (p.y - y) * (p.y - y)) / (wide * wide));
                Vector3 Raw(float u, float v)
                {
                    // The columns crowd to the front, where the face is.
                    float t = 2f * u - 1f;
                    float a = Mathf.PI * Mathf.Sign(t) * Mathf.Pow(Mathf.Abs(t), 1.55f);
                    float h = Mathf.PI * (v - 0.5f);
                    return new Vector3(Mathf.Sin(a) * Mathf.Cos(h), Mathf.Sin(h), -Mathf.Cos(a) * Mathf.Cos(h)) * 0.5f;
                }

                return Cache[name] = Grid(name, 44, 26, true, (u, v) =>
                {
                    var d = Raw(u, v);
                    var p = d;
                    float low = Mathf.Clamp01((-0.06f - d.y) / 0.44f);
                    float front = Mathf.Clamp01(-d.z * 2.4f);
                    p.x *= 1f - 0.34f * low;
                    p.z *= 1f - (d.z > 0f ? 0.35f * low : 0f);
                    // The jaw comes forward and is cut off flat for the teeth.
                    p.z -= 0.05f * low * front;
                    p.y = Mathf.Max(p.y, -0.41f);
                    float push = 0f;
                    if (d.z < 0.12f)
                    {
                        push += 0.045f * Lump(d, 0.17f, 0.14f, 0.12f) + 0.05f * Lump(d, 0.31f, -0.17f, 0.09f) - 0.05f * Lump(d, 0.44f, 0.03f, 0.1f) - 0.03f * Lump(d, 0.3f, -0.33f, 0.09f);
                        push -= 0.13f * Mathf.Sqrt(Socket(d)) + 0.075f * Mathf.Sqrt(Nose(d));
                    }

                    return p + d.normalized * push;
                }, p => p, (u, v) =>
                {
                    var d = Raw(u, v);
                    float dark = Mathf.Clamp01(Socket(d) * 5f + Nose(d) * 4f);
                    var bone = Color.Lerp(new Color(1.06f, 1.04f, 1f), new Color(0.86f, 0.78f, 0.78f), Mathf.Clamp01((0.1f - d.y) * 1.6f));
                    return Color.Lerp(bone, new Color(0.13f, 0.08f, 0.12f), dark);
                });
            }
        }

        // ---------- The grid ----------

        private static Vector2 Along(Vector2[] keys, float v)
        {
            float at = Mathf.Clamp01(v) * (keys.Length - 1);
            int i = Mathf.Min(keys.Length - 2, (int)at);
            return Vector2.Lerp(keys[i], keys[i + 1], at - i);
        }

        /// <summary>
        /// Pushes a grid of <paramref name="columns"/> by <paramref name="rows"/> cells onto <paramref name="surface"/>
        /// (u round or across, v from the bottom up). <paramref name="outward"/> says which way a point faces; without it, away from the middle of its row. With a
        /// thickness it gets a back and closed edges.
        /// </summary>
        public static Mesh Grid(string name, int columns, int rows, bool closed, Func<float, float, Vector3> surface, Func<Vector3, Vector3> outward,
            Func<float, float, Color> tint, float thick = 0f)
        {
            int width = closed ? columns : columns + 1;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            const float e = 0.004f;
            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                // A tube faces away from its own middle, the whole ring one way: a hollow side (a drooping vane) must not turn inside out.
                bool ring = closed && outward == null;
                int first = vertices.Count;
                float round = 0f;
                var middle = Vector3.zero;
                for (int c = 0; c < columns && outward == null; c++) middle += surface(c / (float)columns, v) / columns;
                for (int c = 0; c < width; c++)
                {
                    float u = c / (float)columns;
                    var p = surface(u, v);
                    float ua = closed ? u - e : Mathf.Max(0f, u - e);
                    float ub = closed ? u + e : Mathf.Min(1f, u + e);
                    var across = surface(ub, v) - surface(ua, v);
                    // A whole step up and down: a profile's corners come out rounded.
                    float step = 0.5f / rows;
                    var up = surface(u, Mathf.Min(1f, v + step)) - surface(u, Mathf.Max(0f, v - step));
                    var cross = Vector3.Cross(across, up);
                    var n = cross.normalized;
                    var facing = outward != null ? outward(p) : p - middle;
                    if (n == Vector3.zero) n = facing.normalized;
                    else if (ring) round += Vector3.Dot(cross, facing);
                    else if (Vector3.Dot(n, facing) < 0f) n = -n;
                    vertices.Add(p);
                    normals.Add(n);
                    colors.Add(tint != null ? tint(u, v) : Color.white);
                }

                for (int i = first; i < vertices.Count && round < 0f; i++) normals[i] = -normals[i];
            }

            int skin = vertices.Count;
            if (thick > 0f)
            {
                for (int i = 0; i < skin; i++)
                {
                    vertices.Add(vertices[i] - normals[i] * thick);
                    normals.Add(-normals[i]);
                    colors.Add(Fold(0f, 0.6f));
                }
            }

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    int a = r * width + c;
                    int b = r * width + (c + 1) % width;
                    Quad(vertices, normals, triangles, a, b, b + width, a + width);
                    if (thick > 0f) Quad(vertices, normals, triangles, skin + a, skin + b, skin + b + width, skin + a + width);
                }
            }

            if (thick > 0f)
            {
                for (int c = 0; c < columns; c++)
                {
                    int d = (c + 1) % width;
                    Edge(vertices, normals, colors, triangles, c, d, skin, Vector3.down);
                    Edge(vertices, normals, colors, triangles, rows * width + c, rows * width + d, skin, Vector3.up);
                }

                for (int r = 0; r < rows && !closed; r++)
                {
                    int a = r * width;
                    int b = a + width;
                    Edge(vertices, normals, colors, triangles, a, b, skin, (vertices[a] - vertices[a + 1]).normalized);
                    Edge(vertices, normals, colors, triangles, a + columns, b + columns, skin, (vertices[a + columns] - vertices[a + columns - 1]).normalized);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            if (tint != null || thick > 0f) mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Edge(List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<int> triangles, int a, int b, int skin, Vector3 facing)
        {
            int start = vertices.Count;
            foreach (int i in new[] { a, b, b + skin, a + skin })
            {
                vertices.Add(vertices[i]);
                normals.Add(facing);
                colors.Add(colors[i < skin ? i : i - skin]);
            }

            Quad(vertices, normals, triangles, start, start + 1, start + 2, start + 3);
        }

        private static void Quad(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, int a, int b, int c, int d)
        {
            Tri(vertices, normals, triangles, a, b, c);
            Tri(vertices, normals, triangles, a, c, d);
        }

        private static void Tri(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, int a, int b, int c)
        {
            var n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (n.sqrMagnitude < 1e-14f) return;
            bool turn = Vector3.Dot(n, normals[a] + normals[b] + normals[c]) < 0f;
            triangles.Add(a);
            triangles.Add(turn ? c : b);
            triangles.Add(turn ? b : c);
        }
    }
}
