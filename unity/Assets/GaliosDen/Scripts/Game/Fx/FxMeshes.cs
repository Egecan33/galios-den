using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>
    /// The shapes effects are made of, one unit across and built once. They are
    /// drawn as mesh particles: every UV sits in the middle of SoftGlow's disc, so
    /// the vertex colours alone decide the shape, its feathered edges and its core.
    /// </summary>
    internal static class FxMeshes
    {
        private static Mesh _crescent, _ring, _star, _puff, _coin;

        /// <summary>A blade's cut in the XY plane: a needle-thin tail that swells into a hot head, bright along the outer edge.</summary>
        internal static Mesh Crescent => _crescent != null ? _crescent : _crescent = BuildCrescent();

        /// <summary>A shock ring in the XY plane: a crisp front, and a long feathered wake inside it.</summary>
        internal static Mesh Ring => _ring != null ? _ring : _ring = BuildRing();

        /// <summary>A four-pointed glint in the XY plane, white in the middle and gone at the tips.</summary>
        internal static Mesh Star => _star != null ? _star : _star = BuildStar();

        /// <summary>A lumpy, faceted ball of smoke.</summary>
        internal static Mesh Puff => _puff != null ? _puff : _puff = BuildPuff();

        /// <summary>A thick little coin with a raised rim, lying in the XY plane.</summary>
        internal static Mesh Coin => _coin != null ? _coin : _coin = BuildCoin();

        private sealed class Builder
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            // Bytes, not floats: the particle renderer reads a mesh's colours as Color32 and garbles anything else.
            public readonly List<Color32> Colors = new List<Color32>();
            public readonly List<int> Triangles = new List<int>();

            public int Add(Vector3 at, float alpha)
            {
                Vertices.Add(at);
                Colors.Add(new Color(1f, 1f, 1f, alpha));
                return Vertices.Count - 1;
            }

            public void Quad(int a, int b, int c, int d)
            {
                Triangles.Add(a); Triangles.Add(b); Triangles.Add(c);
                Triangles.Add(a); Triangles.Add(c); Triangles.Add(d);
            }

            public void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                int first = Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c);
                for (int i = 0; i < 3; i++) Colors.Add(color);
                Triangles.Add(first); Triangles.Add(first + 1); Triangles.Add(first + 2);
            }

            public Mesh Build(string name)
            {
                var uvs = new Vector2[Vertices.Count];
                for (int i = 0; i < uvs.Length; i++) uvs[i] = new Vector2(0.5f, 0.5f);
                var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(Vertices);
                mesh.SetColors(Colors);
                mesh.uv = uvs;
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Mesh BuildCrescent()
        {
            const int steps = 22;
            var b = new Builder();
            // The coloured body, feathered on both sides.
            Blade(b, steps, 150f, 0.115f, 0.35f, 0.65f, 0f);
            // The core: thin, and laid three times over, so an additive colour burns to white there only.
            for (int i = 0; i < 3; i++) Blade(b, steps, 118f, 0.042f, 0.3f, 0.8f, 9f);
            return b.Build("FX_Crescent");
        }

        /// <summary>One tapered band along the rim. <paramref name="lead"/> turns it toward the head.</summary>
        private static void Blade(Builder b, int steps, float span, float width, float feather, float alpha, float lead)
        {
            int first = b.Vertices.Count;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                // Thin at the tail, fullest at seven tenths, and a sharp point in front.
                float swell = t < 0.7f ? Mathf.Pow(t / 0.7f, 1.4f) : Mathf.Sqrt(Mathf.Max(0f, 1f - (t - 0.7f) / 0.3f));
                float a = Mathf.Deg2Rad * ((t - 0.5f) * span + lead);
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                float w = width * swell;
                float glow = alpha * Mathf.SmoothStep(0f, 1f, t * 1.35f);
                b.Add(way * 0.5f, 0f);
                b.Add(way * (0.5f - w * feather * 0.5f), glow);
                b.Add(way * (0.5f - w * (1f - feather)), glow * 0.75f);
                b.Add(way * (0.5f - w * 1.5f), 0f);
                if (i == steps) break;
                int row = first + i * 4;
                for (int k = 0; k < 3; k++) b.Quad(row + k, row + 4 + k, row + 5 + k, row + 1 + k);
            }
        }

        private static Mesh BuildRing()
        {
            const int steps = 40;
            var radii = new[] { 0.5f, 0.475f, 0.445f, 0.36f, 0.2f };
            var alphas = new[] { 0f, 1f, 0.55f, 0.16f, 0f };
            var b = new Builder();
            for (int i = 0; i <= steps; i++)
            {
                float a = i * Mathf.PI * 2f / steps;
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int k = 0; k < radii.Length; k++) b.Add(way * radii[k], alphas[k]);
                if (i == steps) break;
                int row = i * radii.Length;
                for (int k = 0; k < radii.Length - 1; k++) b.Quad(row + k, row + radii.Length + k, row + radii.Length + k + 1, row + k + 1);
            }

            return b.Build("FX_Ring");
        }

        private static Mesh BuildStar()
        {
            var b = new Builder();
            // A large faint star, then a small one laid twice for the white heart.
            Points(b, 0.5f, 0.055f, 0.75f);
            Points(b, 0.27f, 0.06f, 0.9f);
            Points(b, 0.27f, 0.06f, 0.9f);
            return b.Build("FX_Star");
        }

        private static void Points(Builder b, float reach, float waist, float alpha)
        {
            int heart = b.Add(Vector3.zero, alpha);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                bool point = i % 2 == 0;
                float r = point ? (i % 4 == 0 ? reach * 0.72f : reach) : waist;
                b.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r, point ? 0f : alpha * 0.6f);
            }

            for (int i = 0; i < 8; i++)
            {
                b.Triangles.Add(heart);
                b.Triangles.Add(heart + 1 + i);
                b.Triangles.Add(heart + 1 + (i + 1) % 8);
            }
        }

        private static Mesh BuildPuff()
        {
            // An icosahedron split once and pushed in and out a little: round, but every face its own flat shade.
            float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var p = new[]
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1),
            };
            var f = new[]
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            var b = new Builder();
            for (int i = 0; i < f.Length; i += 3)
            {
                Vector3 u = p[f[i]], v = p[f[i + 1]], w = p[f[i + 2]];
                Vector3 uv = Lump(u + v), vw = Lump(v + w), wu = Lump(w + u);
                u = Lump(u);
                v = Lump(v);
                w = Lump(w);
                b.Face(u, uv, wu, Color.white);
                b.Face(v, vw, uv, Color.white);
                b.Face(w, wu, vw, Color.white);
                b.Face(uv, vw, wu, Color.white);
            }

            return b.Build("FX_Puff");
        }

        /// <summary>A point of the puff in a direction; it depends on the direction alone, so faces always meet.</summary>
        private static Vector3 Lump(Vector3 way)
        {
            way = way.normalized;
            return way * (0.45f + 0.05f * Mathf.Sin(way.x * 5f + 1f) * Mathf.Cos(way.y * 4f - way.z * 3f));
        }

        private static Mesh BuildCoin()
        {
            const int sides = 12;
            const float thick = 0.07f;
            var face = new Color(1f, 0.86f, 0.5f, 1f);
            var rim = new Color(1f, 1f, 0.86f, 1f);
            var edge = new Color(0.72f, 0.5f, 0.26f, 1f);
            var b = new Builder();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var u = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                var v = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var up = new Vector3(0, 0, thick * s);
                    var sunk = up * 0.6f;
                    Side(b, s, sunk, u * 0.36f + sunk, v * 0.36f + sunk, face);
                    Side(b, s, u * 0.36f + sunk, u * 0.42f + up, v * 0.42f + up, rim);
                    Side(b, s, u * 0.36f + sunk, v * 0.42f + up, v * 0.36f + sunk, rim);
                    Side(b, s, u * 0.42f + up, u * 0.5f + up, v * 0.5f + up, rim);
                    Side(b, s, u * 0.42f + up, v * 0.5f + up, v * 0.42f + up, rim);
                }

                var back = new Vector3(0, 0, -thick);
                var front = new Vector3(0, 0, thick);
                b.Face(u * 0.5f + back, v * 0.5f + back, v * 0.5f + front, edge);
                b.Face(u * 0.5f + back, v * 0.5f + front, u * 0.5f + front, edge);
            }

            return b.Build("FX_Coin");
        }

        /// <summary>A triangle wound to face +Z or -Z.</summary>
        private static void Side(Builder b, int s, Vector3 p, Vector3 q, Vector3 r, Color color)
        {
            if (s > 0) b.Face(p, q, r, color);
            else b.Face(p, r, q, color);
        }
    }
}
