using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Shapes the world needs beyond the cast's primitives: faceted rocks,
    /// prisms for columns, coffins, flames, rune circles, light shafts and
    /// cobwebs. Each is generated once and shared, so instancing and baking
    /// both see the same mesh.
    /// </summary>
    public static class WorldMeshes
    {
        public const int RockVariants = 6;

        private static readonly Dictionary<int, Mesh> Rocks = new Dictionary<int, Mesh>();
        private static readonly Dictionary<int, Mesh> Boulders = new Dictionary<int, Mesh>();
        private static readonly Dictionary<int, Mesh> Prisms = new Dictionary<int, Mesh>();
        private static readonly Dictionary<int, Mesh> Annuli = new Dictionary<int, Mesh>();
        private static Mesh _flame;
        private static Mesh _coffin;
        private static Mesh _runeCircle;
        private static Mesh _shaft;
        private static Mesh _web;
        private static Mesh _wedge;
        private static Mesh _pennant;
        private static Mesh _glyph;

        /// <summary>A faceted boulder about one unit across: a jittered icosahedron with flat faces.</summary>
        public static Mesh Rock(int variant)
        {
            variant = ((variant % RockVariants) + RockVariants) % RockVariants;
            if (Rocks.TryGetValue(variant, out var mesh) && mesh != null) return mesh;

            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var points = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            var random = new System.Random(variant * 131 + 7);
            for (int i = 0; i < points.Length; i++)
            {
                float r = 0.5f * (0.78f + (float)random.NextDouble() * 0.34f);
                points[i] = points[i].normalized * r;
            }

            var b = new WorldMeshBuilder();
            for (int i = 0; i < faces.Length; i += 3)
            {
                b.TriangleOut(points[faces[i]], points[faces[i + 1]], points[faces[i + 2]], Vector3.zero, Color.white);
            }

            mesh = b.ToMesh("GD_Rock" + variant);
            Rocks[variant] = mesh;
            return mesh;
        }

        /// <summary>
        /// A broken rock about one unit across: a rough ball with a few flat pieces split off it, as
        /// stone breaks along its grain. Broad faces and short sharp edges, 80 triangles.
        /// </summary>
        public static Mesh Boulder(int variant)
        {
            variant = ((variant % RockVariants) + RockVariants) % RockVariants;
            if (Boulders.TryGetValue(variant, out var mesh) && mesh != null) return mesh;

            var random = new System.Random(variant * 173 + 29);
            float Next(float from, float to) => from + (to - from) * (float)random.NextDouble();
            const int Splits = 8;
            var normals = new Vector3[Splits];
            var depths = new float[Splits];
            for (int i = 0; i < Splits; i++)
            {
                // Spread round the ball, so no side stays a ball.
                float up = 1f - 2f * (i + 0.5f) / Splits + Next(-0.1f, 0.1f);
                float turn = i * 2.4f + Next(-0.5f, 0.5f);
                float flat = Mathf.Sqrt(Mathf.Max(0f, 1f - up * up));
                normals[i] = new Vector3(Mathf.Cos(turn) * flat, up, Mathf.Sin(turn) * flat).normalized;
                depths[i] = Next(0.29f, 0.42f);
            }

            Vector3 Split(Vector3 direction)
            {
                var p = direction.normalized * 0.53f;
                for (int i = 0; i < Splits; i++)
                {
                    float over = Vector3.Dot(p, normals[i]) - depths[i];
                    if (over > 0f) p -= normals[i] * over;
                }

                return p;
            }

            var ball = Rock(variant).vertices;
            var b = new WorldMeshBuilder();
            for (int i = 0; i < ball.Length; i += 3)
            {
                Vector3 p = ball[i].normalized, q = ball[i + 1].normalized, r = ball[i + 2].normalized;
                Vector3 pq = p + q, qr = q + r, rp = r + p;
                b.TriangleOut(Split(p), Split(pq), Split(rp), Vector3.zero, Color.white);
                b.TriangleOut(Split(q), Split(qr), Split(pq), Vector3.zero, Color.white);
                b.TriangleOut(Split(r), Split(rp), Split(qr), Vector3.zero, Color.white);
                b.TriangleOut(Split(pq), Split(qr), Split(rp), Vector3.zero, Color.white);
            }

            mesh = b.ToMesh("GD_Boulder" + variant);
            Boulders[variant] = mesh;
            return mesh;
        }

        /// <summary>An upright n-sided prism, radius 0.5, one unit tall, centred: faceted columns and plinths.</summary>
        public static Mesh Prism(int sides)
        {
            sides = Mathf.Clamp(sides, 3, 24);
            if (Prisms.TryGetValue(sides, out var mesh) && mesh != null) return mesh;
            var outline = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / sides;
                outline[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f;
            }

            mesh = Extrude("GD_Prism" + sides, outline, 1f, true);
            Prisms[sides] = mesh;
            return mesh;
        }

        /// <summary>A low-poly flame: a six-sided double cone, base tip at the origin, one unit tall.</summary>
        public static Mesh Flame
        {
            get
            {
                if (_flame != null) return _flame;
                const int sides = 6;
                var b = new WorldMeshBuilder();
                var bottom = Vector3.zero;
                var top = new Vector3(0, 1f, 0);
                var inside = new Vector3(0, 0.35f, 0);
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides;
                    float a1 = (i + 1) * Mathf.PI * 2f / sides;
                    var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0.32f, Mathf.Sin(a0) * 0.5f);
                    var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0.32f, Mathf.Sin(a1) * 0.5f);
                    b.TriangleOut(p0, p1, top, inside, Color.white);
                    b.TriangleOut(p0, p1, bottom, inside, Color.white);
                }

                _flame = b.ToMesh("GD_Flame");
                return _flame;
            }
        }

        /// <summary>A coffin one unit long (head towards +z), one unit tall and wide at the shoulders: scale to taste.</summary>
        public static Mesh Coffin
        {
            get
            {
                if (_coffin != null) return _coffin;
                var outline = new[]
                {
                    new Vector2(-0.28f, -0.5f), new Vector2(0.28f, -0.5f), new Vector2(0.5f, 0.22f),
                    new Vector2(0.37f, 0.5f), new Vector2(-0.37f, 0.5f), new Vector2(-0.5f, 0.22f),
                };
                _coffin = Extrude("GD_Coffin", outline, 1f, true);
                return _coffin;
            }
        }

        /// <summary>A triangular prism, base one unit wide at y = 0, ridge at y = 1, one unit deep: tents and roofs.</summary>
        public static Mesh Wedge
        {
            get
            {
                if (_wedge != null) return _wedge;
                var outline = new[] { new Vector2(-0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1f) };
                _wedge = Extrude("GD_Wedge", outline, 1f, false);
                return _wedge;
            }
        }

        /// <summary>A hanging banner with a swallowtail, top edge at y = 0, 1 wide, 1.6 long, thin along z.</summary>
        public static Mesh Pennant
        {
            get
            {
                if (_pennant != null) return _pennant;
                var outline = new[]
                {
                    new Vector2(-0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, -1.6f),
                    new Vector2(0f, -1.25f), new Vector2(-0.5f, -1.6f),
                };
                _pennant = Extrude("GD_Pennant", outline, 0.06f, false);
                return _pennant;
            }
        }

        /// <summary>A flat ring on the ground plane, outer radius 0.5, for halos of light and plates.</summary>
        public static Mesh Annulus(float innerRatio)
        {
            int key = Mathf.RoundToInt(Mathf.Clamp01(innerRatio) * 100f);
            if (Annuli.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            var b = new WorldMeshBuilder();
            Ring(b, 0.5f * key / 100f, 0.5f, 48, Color.white);
            mesh = b.ToMesh("GD_Annulus" + key);
            Annuli[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// A glowing magic circle on the ground plane, radius 0.5: two rings, a
        /// six-point star and twelve glyph ticks. Drawn additive, so it reads as light.
        /// </summary>
        public static Mesh RuneCircle
        {
            get
            {
                if (_runeCircle != null) return _runeCircle;
                var b = new WorldMeshBuilder();
                var bright = Color.white;
                var soft = new Color(1, 1, 1, 0.55f);
                Ring(b, 0.47f, 0.5f, 64, bright);
                Ring(b, 0.355f, 0.37f, 56, soft);
                for (int tri = 0; tri < 2; tri++)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float a0 = (tri * 60f + i * 120f + 90f) * Mathf.Deg2Rad;
                        float a1 = (tri * 60f + (i + 1) * 120f + 90f) * Mathf.Deg2Rad;
                        var p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.355f;
                        var p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.355f;
                        b.Stroke(p0, p1, 0.014f, soft);
                    }
                }

                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var side = new Vector3(-dir.z, 0, dir.x);
                    // Each glyph: a bar across the band and a mark beside it, varied by index.
                    b.Stroke(dir * 0.385f, dir * 0.455f, 0.016f, bright);
                    float lean = (i % 3 - 1) * 0.02f;
                    b.Stroke(dir * 0.40f + side * 0.025f, dir * 0.44f + side * (0.035f + lean), 0.012f, soft);
                    if (i % 2 == 0) b.Stroke(dir * 0.42f - side * 0.03f, dir * 0.42f - side * 0.05f, 0.012f, soft);
                }

                _runeCircle = b.ToMesh("GD_RuneCircle");
                return _runeCircle;
            }
        }

        /// <summary>One glowing glyph on the ground plane, radius 0.5: a hooked rune for floating sigils.</summary>
        public static Mesh Glyph
        {
            get
            {
                if (_glyph != null) return _glyph;
                var b = new WorldMeshBuilder();
                var c = Color.white;
                b.Stroke(new Vector3(0, 0, -0.45f), new Vector3(0, 0, 0.45f), 0.08f, c);
                b.Stroke(new Vector3(0, 0, 0.45f), new Vector3(0.3f, 0, 0.2f), 0.07f, c);
                b.Stroke(new Vector3(0, 0, 0.05f), new Vector3(-0.32f, 0, -0.2f), 0.07f, c);
                b.Stroke(new Vector3(0, 0, -0.1f), new Vector3(0.28f, 0, -0.32f), 0.06f, c);
                _glyph = b.ToMesh("GD_Glyph");
                return _glyph;
            }
        }

        /// <summary>
        /// A soft ribbon of light in the XY plane, one unit wide and tall (bottom at
        /// y = 0). Bright along the middle and at the top, fading to nothing at the
        /// edges and towards the floor: a moonbeam or a shaft from a window.
        /// </summary>
        public static Mesh Shaft
        {
            get
            {
                if (_shaft != null) return _shaft;
                var b = new WorldMeshBuilder();
                const int rows = 6;
                for (int r = 0; r < rows; r++)
                {
                    float y0 = r / (float)rows;
                    float y1 = (r + 1) / (float)rows;
                    float a0 = ShaftAlpha(y0);
                    float a1 = ShaftAlpha(y1);
                    var edge0 = new Color(1, 1, 1, 0);
                    var mid0 = new Color(1, 1, 1, a0);
                    var mid1 = new Color(1, 1, 1, a1);
                    b.Quad(new Vector3(-0.5f, y0, 0), new Vector3(-0.5f, y1, 0), new Vector3(0, y1, 0), new Vector3(0, y0, 0), edge0, edge0, mid1, mid0);
                    b.Quad(new Vector3(0, y0, 0), new Vector3(0, y1, 0), new Vector3(0.5f, y1, 0), new Vector3(0.5f, y0, 0), mid0, mid1, edge0, edge0);
                }

                _shaft = b.ToMesh("GD_Shaft");
                return _shaft;
            }
        }

        /// <summary>
        /// A corner cobweb in the XY plane: anchored at the origin, spanning one
        /// unit right (+x) and one unit down (-y). Radial threads and sagging rings.
        /// </summary>
        public static Mesh Web
        {
            get
            {
                if (_web != null) return _web;
                var b = new WorldMeshBuilder();
                var thread = new Color(1, 1, 1, 0.8f);
                var faint = new Color(1, 1, 1, 0.5f);
                const int spokes = 6;
                var normal = Vector3.back;
                for (int s = 0; s < spokes; s++)
                {
                    float a = Mathf.Lerp(0f, -90f, s / (float)(spokes - 1)) * Mathf.Deg2Rad;
                    var end = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    Thread(b, Vector3.zero, end, 0.012f, normal, thread);
                }

                for (int ring = 1; ring <= 4; ring++)
                {
                    float r = ring * 0.22f;
                    for (int s = 0; s < spokes - 1; s++)
                    {
                        float a0 = Mathf.Lerp(0f, -90f, s / (float)(spokes - 1)) * Mathf.Deg2Rad;
                        float a1 = Mathf.Lerp(0f, -90f, (s + 1) / (float)(spokes - 1)) * Mathf.Deg2Rad;
                        var p0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * r;
                        var p1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * r;
                        // Threads sag towards the corner between spokes.
                        var mid = (p0 + p1) * 0.5f * 0.9f;
                        Thread(b, p0, mid, 0.009f, normal, faint);
                        Thread(b, mid, p1, 0.009f, normal, faint);
                    }
                }

                _web = b.ToMesh("GD_Web");
                return _web;
            }
        }

        /// <summary>
        /// Extrudes a star-shaped outline. Vertical: the outline lies on the ground
        /// (x, z) and rises from y = -h/2 to h/2. Otherwise it stands in (x, y) and
        /// is pushed along z.
        /// </summary>
        public static Mesh Extrude(string name, Vector2[] outline, float height, bool vertical)
        {
            var b = new WorldMeshBuilder();
            float area = 0;
            var centre = Vector2.zero;
            for (int i = 0; i < outline.Length; i++)
            {
                var p = outline[i];
                var q = outline[(i + 1) % outline.Length];
                area += p.x * q.y - q.x * p.y;
                centre += p;
            }

            centre /= outline.Length;
            float orientation = area >= 0 ? 1f : -1f;
            float h = height * 0.5f;
            var inside = Map(centre, 0, vertical);

            for (int i = 0; i < outline.Length; i++)
            {
                var p = outline[i];
                var q = outline[(i + 1) % outline.Length];
                // Caps: a fan from the centre.
                b.TriangleOut(Map(centre, h, vertical), Map(p, h, vertical), Map(q, h, vertical), inside, Color.white);
                b.TriangleOut(Map(centre, -h, vertical), Map(p, -h, vertical), Map(q, -h, vertical), inside, Color.white);

                // Side: outward is the edge's right-hand normal for a counter-clockwise outline.
                var edge = q - p;
                var outward2 = new Vector2(edge.y, -edge.x) * orientation;
                var mid = (p + q) * 0.5f - outward2.normalized * 0.01f;
                var sideInside = Map(mid, 0, vertical);
                var a = Map(p, -h, vertical);
                var c = Map(q, h, vertical);
                b.TriangleOut(a, Map(p, h, vertical), c, sideInside, Color.white);
                b.TriangleOut(a, c, Map(q, -h, vertical), sideInside, Color.white);
            }

            return b.ToMesh(name);
        }

        private static Vector3 Map(Vector2 p, float h, bool vertical) => vertical ? new Vector3(p.x, h, p.y) : new Vector3(p.x, p.y, h);

        private static float ShaftAlpha(float y)
        {
            float rise = Mathf.Lerp(0.18f, 1f, Mathf.SmoothStep(0f, 1f, y / 0.85f));
            float top = 1f - Mathf.SmoothStep(0.88f, 1f, y);
            return rise * top;
        }

        private static void Ring(WorldMeshBuilder b, float inner, float outer, int segments, Color color)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments;
                float a1 = (i + 1) * Mathf.PI * 2f / segments;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                b.Quad(d0 * inner, d1 * inner, d1 * outer, d0 * outer, color);
            }
        }

        private static void Thread(WorldMeshBuilder b, Vector3 from, Vector3 to, float width, Vector3 normal, Color color)
        {
            var dir = (to - from).normalized;
            var side = Vector3.Cross(normal, dir) * width * 0.5f;
            b.Quad(from - side, to - side, to + side, from + side, color);
        }
    }
}
