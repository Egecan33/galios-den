using System;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The meshes only a hero's head needs: one smooth head (skull and jaw
    /// melted into one surface), and shells that follow it for hair, stubble
    /// and beards, so their edges are clean lines on the face instead of balls
    /// pushed through each other. The normals at the front of the head lean
    /// up and forward, which keeps one calm tone across a face; the light's
    /// edge falls at the temples and under the jaw. All of them are the same on
    /// both sides of the YZ plane (Mirror-Handed reflects them), are built once
    /// and shared by every heir.
    /// </summary>
    internal static class HeroFaceMeshes
    {
        /// <summary>Rays that shape the head start here, inside both the skull and the jaw.</summary>
        private static readonly Vector3 Core = new Vector3(0, 0.1f, 0.01f);

        /// <summary>Where a face looks, for shading: forward and a little up.</summary>
        private static readonly Vector3 Gaze = new Vector3(0, 0.36f, 0.93f).normalized;

        private static readonly Dictionary<string, Mesh> Built = new Dictionary<string, Mesh>();

        /// <summary>The head: a round skull with full cheeks, or a square jaw for the Stubborn.</summary>
        public static Mesh Head(bool square) => Shell(square ? "GD_HeadSquare" : "GD_Head", square, 32, 20, _ => 0f);

        /// <summary>The hair on the skull: a clear hairline over the brow, sideburns, clear of the ears, down to the nape.</summary>
        public static Mesh Hair
        {
            get
            {
                var mesh = Shell("GD_HairCap", false, 48, 16, p => Rise(p.y - HairLine(p), 0.75f, 0.046f + 0.01f * Mathf.Clamp01(-p.z * 4f) + 0.012f * (Combed(p) - 0.5f)));
                if (mesh.colors.Length == mesh.vertexCount) return mesh;
                var points = mesh.vertices;
                var tints = new Color[points.Length];
                for (int i = 0; i < tints.Length; i++) tints[i] = Art.SculptMeshes.Fold(Combed(points[i]), 0.62f);
                mesh.colors = tints;
                return mesh;
            }
        }

        /// <summary>Hair is combed back from the crown in broad locks: 1 on a lock's back, 0 between two.</summary>
        private static float Combed(Vector3 p) => 0.5f + 0.5f * Mathf.Cos(Mathf.Atan2(p.x, -p.z) * 12f);

        /// <summary>The shaded layer under the hair: it shows as a dark edge below the hairline at the back and the sides.</summary>
        public static Mesh HairUnder => Shell("GD_HairUnder", false, 40, 16, p => Rise(p.y - HairLine(p) + 0.05f * Mathf.Clamp01(0.4f - p.z * 4f), 0.5f, 0.016f));

        /// <summary>Hair cropped to the skin.</summary>
        public static Mesh Crop => Shell("GD_HairCrop", false, 40, 16, p => Rise(p.y - HairLine(p), 0.3f, 0.009f));

        /// <summary>A day's beard: a shade on the jaw with the mouth left clear.</summary>
        public static Mesh Stubble(bool square) => Shell(square ? "GD_StubbleSquare" : "GD_Stubble", square, 40, 20, p => Rise(BeardLine(p), 0.2f, 0.004f));

        /// <summary>A full beard: thick at the chin, thin where it meets the sideburns.</summary>
        public static Mesh Beard(bool square) => Shell(square ? "GD_BeardSquare" : "GD_Beard", square, 40, 20,
            p => Rise(BeardLine(p), 0.55f, 0.02f + 0.022f * Mathf.Clamp01((0.02f - p.y) * 7f) * Mathf.Clamp01(p.z * 6f)));

        /// <summary>War paint: a stripe across the eyes that goes over the hair as a ribbon at the back.</summary>
        public static Mesh WarBand => Shell("GD_WarBand", false, 32, 26,
            p => Rise(0.044f - Mathf.Abs(p.y - 0.138f), 0.6f, Mathf.Lerp(0.064f, 0.004f, Mathf.InverseLerp(-0.06f, 0.06f, p.z))));

        /// <summary>A point on the hair, by the degrees over the crown (0 is the brow, 90 the top, 180 the nape) at a fixed slant to one side.</summary>
        public static Vector3 OnHair(float over, float side, float lift)
        {
            float a = over * Mathf.Deg2Rad;
            var d = new Vector3(side, Mathf.Sin(a), Mathf.Cos(a)).normalized;
            return Core + d * (Reach(d, false) + 0.046f + lift);
        }

        /// <summary>A shallow dome lit as one flat tone, one unit wide, facing +Z: lids, blush, the rings of an eye.</summary>
        public static Mesh Dab => Disc("GD_FaceDab", 22, null);

        /// <summary>The same for the smallest lights.</summary>
        public static Mesh Dot => Disc("GD_FaceDot", 12, null);

        /// <summary>The white of an eye, in the shade of the lid along its top.</summary>
        public static Mesh EyeWhite => Disc("GD_FaceEyeWhite", 24, y => Color.Lerp(Color.white, new Color(0.6f, 0.55f, 0.74f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.46f, y))));

        /// <summary>An iris: dark under the lid, light at the bottom, where the lamp shines through it.</summary>
        public static Mesh Iris => Disc("GD_FaceIris", 24, y => Color.Lerp(new Color(1.35f, 1.3f, 1.2f), new Color(0.5f, 0.46f, 0.62f), Mathf.InverseLerp(-0.45f, 0.4f, y)));

        private static Mesh Disc(string name, int sides, Func<float, Color> tint)
        {
            if (Built.TryGetValue(name, out var mesh) && mesh != null) return mesh;
            var rings = new[] { new Vector2(0.27f, 0.42f), new Vector2(0.44f, 0.24f), new Vector2(0.5f, 0f), new Vector2(0.42f, -0.28f) };
            var vertices = new List<Vector3> { new Vector3(0, 0, 0.5f) };
            var triangles = new List<int>();
            foreach (var ring in rings)
            {
                int start = vertices.Count;
                for (int s = 0; s < sides; s++)
                {
                    float a = 2f * Mathf.PI * s / sides;
                    vertices.Add(new Vector3(Mathf.Sin(a) * ring.x, Mathf.Cos(a) * ring.x, ring.y));
                    int next = (s + 1) % sides;
                    if (start == 1) triangles.AddRange(new[] { 0, start + next, start + s });
                    else triangles.AddRange(new[] { start + s, start - sides + s, start - sides + next, start + s, start - sides + next, start + next });
                }
            }

            var normals = new Vector3[vertices.Count];
            var colors = new Color[vertices.Count];
            for (int i = 0; i < normals.Length; i++)
            {
                normals[i] = Gaze;
                colors[i] = tint != null ? tint(vertices[i].y) : Color.white;
            }

            mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.normals = normals;
            if (tint != null) mesh.colors = colors;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return Built[name] = mesh;
        }

        // ---------- Lines on the head ----------

        /// <summary>The hairline's height round the head: degrees from the nose, height in head space.</summary>
        private static readonly Vector2[] HairKeys =
        {
            new Vector2(0, 0.292f), new Vector2(38, 0.28f), new Vector2(56, 0.225f), new Vector2(66, 0.075f), new Vector2(76, 0.075f),
            new Vector2(84, 0.165f), new Vector2(100, 0.165f), new Vector2(114, 0.05f), new Vector2(140, 0.0f), new Vector2(180, 0.012f),
        };

        private static float HairLine(Vector3 p)
        {
            float angle = Mathf.Atan2(Mathf.Abs(p.x), p.z) * Mathf.Rad2Deg;
            for (int i = 1; i < HairKeys.Length; i++)
            {
                if (angle > HairKeys[i].x) continue;
                return Mathf.Lerp(HairKeys[i - 1].y, HairKeys[i].y, Mathf.InverseLerp(HairKeys[i - 1].x, HairKeys[i].x, angle));
            }

            return HairKeys[HairKeys.Length - 1].y;
        }

        /// <summary>How far inside the beard a point is: under the moustache, along the cheeks, up to the ears.</summary>
        private static float BeardLine(Vector3 p)
        {
            float x = Mathf.Abs(p.x);
            float edge = x < 0.09f ? Mathf.Lerp(0.05f, 0.032f, x / 0.09f) : Mathf.Lerp(0.032f, 0.13f, Mathf.SmoothStep(0f, 1f, (x - 0.09f) / 0.13f));
            return Mathf.Min(edge - p.y, (p.z + 0.03f) * 0.9f);
        }

        /// <summary>Thickness from the distance inside a line: rounded at the edge, sunk under the skin outside it.</summary>
        private static float Rise(float inside, float slope, float thick) =>
            inside <= 0f ? Mathf.Max(inside * 0.5f, -0.02f) : thick * (1f - Mathf.Exp(-inside * slope / thick * 1.6f));

        // ---------- Surfaces ----------

        private static Mesh Shell(string name, bool square, int segments, int rings, Func<Vector3, float> thickness)
        {
            if (Built.TryGetValue(name, out var mesh) && mesh != null) return mesh;
            Vector3 Surface(Vector3 d)
            {
                float r = Reach(d, square);
                return Core + d * (r + thickness(Core + d * r));
            }

            bool Shows(Vector3 d) => thickness(Core + d * Reach(d, square)) > -0.012f;
            return Built[name] = Grid(name, segments, rings, Surface, Calm, Shows);
        }

        /// <summary>The face's normals lean towards <see cref="Gaze"/>, less towards the sides.</summary>
        private static Vector3 Calm(Vector3 direction, Vector3 normal)
        {
            float front = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.8f, normal.z)) * Mathf.InverseLerp(-0.75f, -0.2f, normal.y);
            return Vector3.Slerp(normal, Gaze, front * 0.85f);
        }

        /// <summary>The distance to the head's surface along a direction: the skull's ball and the jaw, melted together.</summary>
        private static float Reach(Vector3 d, bool square)
        {
            float skull = Hit(d, new Vector3(0, 0.12f, 0), new Vector3(0.25f, 0.25f, 0.25f), 2f);
            float jaw = square
                ? Hit(d, new Vector3(0, 0.005f, 0.04f), new Vector3(0.222f, 0.125f, 0.196f), 3.6f)
                : Hit(d, new Vector3(0, 0.03f, 0.025f), new Vector3(0.23f, 0.15f, 0.212f), 2.25f);
            const float p = 14f;
            return Mathf.Pow(Mathf.Pow(skull, p) + Mathf.Pow(jaw, p), 1f / p);
        }

        /// <summary>Where a ray from the core leaves a rounded box (power 2 is an ellipsoid; higher is squarer).</summary>
        private static float Hit(Vector3 d, Vector3 centre, Vector3 half, float power)
        {
            float near = 0f;
            float far = 0.5f;
            for (int i = 0; i < 20; i++)
            {
                float mid = (near + far) * 0.5f;
                var p = Core + d * mid - centre;
                float inside = Mathf.Pow(Mathf.Abs(p.x) / half.x, power) + Mathf.Pow(Mathf.Abs(p.y) / half.y, power) + Mathf.Pow(Mathf.Abs(p.z) / half.z, power);
                if (inside < 1f) near = mid;
                else far = mid;
            }

            return near;
        }

        /// <summary>A ball-shaped grid pushed onto a surface; triangles whose corners are all out of sight are left out.</summary>
        private static Mesh Grid(string name, int segments, int rings, Func<Vector3, Vector3> surface, Func<Vector3, Vector3, Vector3> shade, Func<Vector3, bool> shows)
        {
            int columns = segments + 1;
            var points = new Vector3[(rings + 1) * columns];
            var normals = new Vector3[points.Length];
            var seen = new bool[points.Length];
            for (int r = 0; r <= rings; r++)
            {
                for (int s = 0; s <= segments; s++)
                {
                    // The seam runs down the back of the head.
                    float theta = 2f * Mathf.PI * (s % segments) / segments - Mathf.PI * 0.5f;
                    float phi = Mathf.PI * r / rings;
                    int i = r * columns + s;
                    var d = Direction(theta, phi);
                    points[i] = surface(d);
                    seen[i] = shows == null || shows(d);
                    const float e = 0.03f;
                    float safe = Mathf.Clamp(phi, 0.06f, Mathf.PI - 0.06f);
                    var across = surface(Direction(theta + e, safe)) - surface(Direction(theta - e, safe));
                    var down = surface(Direction(theta, safe + e)) - surface(Direction(theta, safe - e));
                    var n = Vector3.Cross(across, down).normalized;
                    if (Vector3.Dot(n, d) < 0f) n = -n;
                    if (r == 0) n = Vector3.up;
                    if (r == rings) n = Vector3.down;
                    normals[i] = shade(d, n).normalized;
                }
            }

            var vertices = new List<Vector3>();
            var kept = new List<Vector3>();
            var triangles = new List<int>();
            var place = new int[points.Length];
            for (int i = 0; i < place.Length; i++) place[i] = -1;

            int Keep(int i)
            {
                if (place[i] >= 0) return place[i];
                place[i] = vertices.Count;
                vertices.Add(points[i]);
                kept.Add(normals[i]);
                return place[i];
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * columns + s;
                    int b = a + columns;
                    if (!seen[a] && !seen[a + 1] && !seen[b] && !seen[b + 1]) continue;
                    if (r > 0)
                    {
                        triangles.Add(Keep(a));
                        triangles.Add(Keep(a + 1));
                        triangles.Add(Keep(b));
                    }

                    if (r < rings - 1)
                    {
                        triangles.Add(Keep(b));
                        triangles.Add(Keep(a + 1));
                        triangles.Add(Keep(b + 1));
                    }
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(kept);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 Direction(float theta, float phi) =>
            new Vector3(Mathf.Cos(theta) * Mathf.Sin(phi), Mathf.Cos(phi), Mathf.Sin(theta) * Mathf.Sin(phi));
    }
}
