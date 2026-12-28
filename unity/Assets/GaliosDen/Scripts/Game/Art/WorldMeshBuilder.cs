using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Accumulates flat-shaded triangles with colours and UVs, so world shapes
    /// (rocks, coffins, rune circles, light shafts) are generated in code like
    /// the rest of the cast. Glow shapes put every UV at the disc centre, which
    /// makes the SoftGlow shader draw them solid, faded only by vertex alpha.
    /// </summary>
    public sealed class WorldMeshBuilder
    {
        /// <summary>The SoftGlow disc centre: full opacity, so vertex alpha alone shapes the glow.</summary>
        public static readonly Vector2 SolidUv = new Vector2(0.5f, 0.5f);

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        // Masonry only: what the toon shader needs to know about a surface at every pixel.
        private readonly List<Vector4> _edges = new List<Vector4>();
        private readonly List<WorldShade.Shaded> _shaded = new List<WorldShade.Shaded>();
        private readonly List<byte> _kinds = new List<byte>();
        private readonly List<byte> _seeds = new List<byte>();
        private bool _masonry;

        public int VertexCount => _vertices.Count;

        /// <summary>One flat triangle. Its front face is the side cross(b - a, c - a) points to.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            int start = _vertices.Count;
            Add(a, n, color, SolidUv);
            Add(b, n, color, SolidUv);
            Add(c, n, color, SolidUv);
            _triangles.Add(start);
            _triangles.Add(start + 1);
            _triangles.Add(start + 2);
        }

        /// <summary>A flat triangle turned so its front faces away from a point inside the solid.</summary>
        public void TriangleOut(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, Color color)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0) Triangle(a, c, b, color);
            else Triangle(a, b, c, color);
        }

        /// <summary>A quad listed clockwise as seen from its front, one colour per corner.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            int start = _vertices.Count;
            Add(a, n, ca, SolidUv);
            Add(b, n, cb, SolidUv);
            Add(c, n, cc, SolidUv);
            Add(d, n, cd, SolidUv);
            _triangles.Add(start);
            _triangles.Add(start + 1);
            _triangles.Add(start + 2);
            _triangles.Add(start);
            _triangles.Add(start + 2);
            _triangles.Add(start + 3);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) => Quad(a, b, c, d, color, color, color, color);

        /// <summary>A flat stroke on the ground plane from one point to another, for cracks, veins and glyphs.</summary>
        public void Stroke(Vector3 from, Vector3 to, float width, Color color) => Stroke(from, to, width, width, color, color);

        /// <summary>A tapering stroke on the ground plane with a colour at each end.</summary>
        public void Stroke(Vector3 from, Vector3 to, float widthFrom, float widthTo, Color colorFrom, Color colorTo)
        {
            var along = to - from;
            along.y = 0;
            if (along.sqrMagnitude < 1e-6f) return;
            var side = Vector3.Cross(Vector3.up, along.normalized);
            var a = from - side * widthFrom * 0.5f;
            var b = from + side * widthFrom * 0.5f;
            var c = to + side * widthTo * 0.5f;
            var d = to - side * widthTo * 0.5f;
            Quad(a, d, c, b, colorFrom, colorTo, colorTo, colorFrom);
        }

        /// <summary>
        /// A glow stroke with soft edges: bright along its middle, fading to
        /// nothing at both sides. Lies in the plane whose normal is given
        /// (up for floors, sideways for walls).
        /// </summary>
        public void SoftStroke(Vector3 from, Vector3 to, float width, Color color, Vector3 normal)
        {
            var along = to - from;
            if (along.sqrMagnitude < 1e-6f) return;
            var side = Vector3.Cross(normal, along.normalized) * (width * 0.5f);
            var clear = new Color(color.r, color.g, color.b, 0f);
            Quad(from - side, to - side, to, from, clear, clear, color, color);
            Quad(from, to, to + side, from + side, color, color, clear, clear);
        }

        /// <summary>Appends another mesh transformed by a matrix and tinted (multiplied into its vertex colours).</summary>
        public void Append(Mesh mesh, Matrix4x4 matrix, Color tint, bool keepUv)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var colors = mesh.colors;
            var uvs = mesh.uv;
            var triangles = mesh.triangles;
            var normalMatrix = matrix.inverse.transpose;
            bool hasColors = colors != null && colors.Length == vertices.Length;
            bool hasNormals = normals != null && normals.Length == vertices.Length;
            bool hasUv = keepUv && uvs != null && uvs.Length == vertices.Length;
            int start = _vertices.Count;
            for (int i = 0; i < vertices.Length; i++)
            {
                var n = hasNormals ? normalMatrix.MultiplyVector(normals[i]).normalized : Vector3.up;
                var color = hasColors ? colors[i] * tint : tint;
                Add(matrix.MultiplyPoint3x4(vertices[i]), n, color, hasUv ? uvs[i] : SolidUv);
            }

            // A mirrored transform flips the winding; flip it back so faces stay outward.
            bool mirrored = matrix.determinant < 0;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                _triangles.Add(start + triangles[i]);
                _triangles.Add(start + (mirrored ? triangles[i + 2] : triangles[i + 1]));
                _triangles.Add(start + (mirrored ? triangles[i + 1] : triangles[i + 2]));
            }
        }

        /// <summary>
        /// Appends what is here already once more, upside down under still water at <paramref name="level"/> and as
        /// strong as <paramref name="share"/>. What lies on the water or in it has no image.
        /// </summary>
        public void AppendImage(float level, float share)
        {
            int corners = _triangles.Count;
            var image = new Dictionary<int, int>();
            for (int i = 0; i < corners; i += 3)
            {
                int a = _triangles[i], b = _triangles[i + 1], c = _triangles[i + 2];
                if (Mathf.Min(_vertices[a].y, Mathf.Min(_vertices[b].y, _vertices[c].y)) < level + 0.05f) continue;
                a = Image(a);
                b = Image(b);
                c = Image(c);
                _triangles.Add(a);
                _triangles.Add(c);
                _triangles.Add(b);
            }

            int Image(int corner)
            {
                if (image.TryGetValue(corner, out int at)) return at;
                var p = _vertices[corner];
                var n = _normals[corner];
                var color = _colors[corner];
                image[corner] = at = _vertices.Count;
                Add(new Vector3(p.x, level * 2f - p.y, p.z), new Vector3(n.x, -n.y, n.z), new Color(color.r, color.g, color.b, color.a * share), _uvs[corner]);
                return at;
            }
        }

        /// <summary>
        /// Appends a solid as masonry: with its material, its distance to the
        /// edges of each face and, where <paramref name="shade"/> is given, its
        /// shade and lamplight. Long edges are halved until none passes
        /// <see cref="WorldShade.MaxEdge"/>, and shorter ones too where light or
        /// shade bends. The rule looks only at the edge itself, so both
        /// triangles along it cut it at the same point and no crack opens.
        /// </summary>
        public void AppendSurface(Mesh mesh, Matrix4x4 matrix, Color tint, WorldShade shade, float tone, int order)
        {
            Fill();
            _masonry = true;
            int firstVertex = _vertices.Count;
            int firstIndex = _triangles.Count;
            Append(mesh, matrix, tint, false);
            if (_vertices.Count == firstVertex) return;
            // A shape that brings its own paint (a cut stone with paler rims) is made of what its paint says, not of the tint.
            var kind = WorldSurface.Of(_colors[firstVertex], _colors[firstVertex].a);
            bool land = WorldSurface.IsLand(mesh);
            if (land && shade == null) kind = SurfaceKind.None;
            var frame = kind == SurfaceKind.None || land ? null : FaceEdges.Of(mesh, mesh.vertices, mesh.triangles);
            byte seed = (byte)((order * 97 + 13) & 255);
            shade?.Near(BoundsFrom(firstVertex));
            for (int i = firstVertex; i < _vertices.Count; i++)
            {
                _edges.Add(frame != null ? frame.Distances(i - firstVertex, _vertices, firstVertex) : new Vector4(FaceEdges.None, FaceEdges.None, FaceEdges.None, FaceEdges.None));
                _kinds.Add((byte)kind);
                _seeds.Add(seed);
                _shaded.Add(shade != null
                    ? shade.Paint(_vertices[i], _normals[i], _colors[i], tone)
                    : new WorldShade.Shaded { Paint = Toned(_colors[i], tone) });
            }

            if (shade == null) return;
            _halves.Clear();
            _open.Clear();
            for (int i = firstIndex; i < _triangles.Count; i++) _open.Add(_triangles[i]);
            _triangles.RemoveRange(firstIndex, _triangles.Count - firstIndex);
            int most = _vertices.Count + MostCuts;
            while (_open.Count > 0)
            {
                if (_vertices.Count > most)
                {
                    // Never expected: a shape this large should not be shaded at this grain. It stays whole and correct, only coarser.
                    Debug.LogWarning("Shade: " + mesh.name + " at " + matrix.GetColumn(3) + " size " + matrix.lossyScale + " was cut " + MostCuts + " times; the rest is left coarse");
                    _triangles.AddRange(_open);
                    _open.Clear();
                    break;
                }

                int c = _open[_open.Count - 1], b = _open[_open.Count - 2], a = _open[_open.Count - 3];
                _open.RemoveRange(_open.Count - 3, 3);
                // Small enough, whatever its edges say: a lamp over the middle of a long side would otherwise leave
                // ever thinner slivers along that side. Every cut halves the area, so this also ends the loop.
                bool plain = WorldShade.Unseen(_vertices[a], _normals[a])
                    || Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]).sqrMagnitude < LeastArea * LeastArea * 4f;
                int ab = plain ? -1 : Cut(a, b, shade, tone), bc = plain ? -1 : Cut(b, c, shade, tone), ca = plain ? -1 : Cut(c, a, shade, tone);
                if (ab < 0 && bc < 0 && ca < 0)
                {
                    _triangles.Add(a);
                    _triangles.Add(b);
                    _triangles.Add(c);
                    continue;
                }

                // Turn the triangle so the longest edge that needs a cut runs a to b.
                float lab = ab < 0 ? 0f : (_vertices[a] - _vertices[b]).sqrMagnitude;
                float lbc = bc < 0 ? 0f : (_vertices[b] - _vertices[c]).sqrMagnitude;
                float lca = ca < 0 ? 0f : (_vertices[c] - _vertices[a]).sqrMagnitude;
                int m = ab;
                if (lbc >= lab && lbc >= lca) { int t = a; a = b; b = c; c = t; m = bc; }
                else if (lca >= lab) { int t = a; a = c; c = b; b = t; m = ca; }
                _open.Add(a); _open.Add(m); _open.Add(c);
                _open.Add(m); _open.Add(b); _open.Add(c);
            }
        }

        private static Color Toned(Color c, float tone) =>
            new Color(Mathf.Clamp01(c.r * tone), Mathf.Clamp01(c.g * tone), Mathf.Clamp01(c.b * tone), c.a);

        private Bounds BoundsFrom(int first)
        {
            var b = new Bounds(_vertices[first], Vector3.zero);
            for (int i = first + 1; i < _vertices.Count; i++) b.Encapsulate(_vertices[i]);
            return b;
        }

        /// <summary>Gives every vertex so far a plain surface, so the lists stay in step.</summary>
        private void Fill()
        {
            while (_edges.Count < _vertices.Count)
            {
                _shaded.Add(new WorldShade.Shaded { Paint = _colors[_edges.Count] });
                _edges.Add(new Vector4(FaceEdges.None, FaceEdges.None, FaceEdges.None, FaceEdges.None));
                _kinds.Add(0);
                _seeds.Add(0);
            }
        }

        /// <summary>Triangles below this (square metres) are not cut again.</summary>
        private const float LeastArea = 0.05f;

        /// <summary>The most cuts one part may take.</summary>
        private const int MostCuts = 6000;

        private readonly Dictionary<long, int> _halves = new Dictionary<long, int>();
        private readonly List<int> _open = new List<int>();

        /// <summary>The vertex halfway along an edge when the edge has to be cut there, or -1.</summary>
        private int Cut(int a, int b, WorldShade shade, float tone)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (_halves.TryGetValue(key, out int middle)) return middle;
            float square = (_vertices[a] - _vertices[b]).sqrMagnitude;
            if (square <= WorldShade.MinEdge * WorldShade.MinEdge) return -1;
            var position = (_vertices[a] + _vertices[b]) * 0.5f;
            var normal = (_normals[a] + _normals[b]).normalized;
            var color = (_colors[a] + _colors[b]) * 0.5f;
            var painted = shade.Paint(position, normal, color, tone);
            if (square <= WorldShade.MaxEdge * WorldShade.MaxEdge && !painted.OffLine(_shaded[a], _shaded[b]))
            {
                _halves[key] = -1;
                return -1;
            }

            middle = _vertices.Count;
            Add(position, normal, color, SolidUv);
            _edges.Add((_edges[a] + _edges[b]) * 0.5f);
            _kinds.Add(_kinds[a]);
            _seeds.Add(_seeds[a]);
            _shaded.Add(painted);
            _halves[key] = middle;
            return middle;
        }

        /// <summary>
        /// One vertex of a baked place, 36 bytes: position, normal, paint with
        /// its glow, distances to the four edges of its face, lamplight, and
        /// (gloss, shade, material, seed). The heroes' meshes use the same
        /// channels for the same things; what a mesh leaves out reads as zero.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Position;
            public uint Normal;
            public Color32 Paint;
            public ushort Edge0, Edge1, Edge2, Edge3;
            public Color32 Light;
            public Color32 Surface;
        }

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.UNorm8, 4),
        };

        /// <summary>Lamplight is stored at half its value, so a vertex beside two flames does not clip.</summary>
        private const float LightScale = 0.5f;

        private Mesh ToMasonry(string name)
        {
            Fill();
            var packed = new Vertex[_vertices.Count];
            for (int i = 0; i < packed.Length; i++)
            {
                var s = _shaded[i];
                var e = _edges[i];
                packed[i] = new Vertex
                {
                    Position = _vertices[i],
                    Normal = Pack(_normals[i]),
                    Paint = s.Paint,
                    Edge0 = Mathf.FloatToHalf(e.x),
                    Edge1 = Mathf.FloatToHalf(e.y),
                    Edge2 = Mathf.FloatToHalf(e.z),
                    Edge3 = Mathf.FloatToHalf(e.w),
                    Light = new Color(s.Light.x * LightScale, s.Light.y * LightScale, s.Light.z * LightScale, 1f),
                    Surface = new Color32(0, (byte)Mathf.RoundToInt(Mathf.Clamp01(s.Shade) * 255f), (byte)(_kinds[i] * 25), _seeds[i]),
                };
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertexBufferParams(packed.Length, Layout);
            mesh.SetVertexBufferData(packed, 0, 0, packed.Length);
            mesh.indexFormat = packed.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetTriangles(_triangles, 0);
            // Triangles in the order the card likes best; the vertices stay where they are, so a part's own can still be found by their place.
            mesh.OptimizeIndexBuffers();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static uint Pack(Vector3 n) =>
            (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(n.x, -1f, 1f) * 127f)
            | (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(n.y, -1f, 1f) * 127f) << 8
            | (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(n.z, -1f, 1f) * 127f) << 16;

        public Mesh ToMesh(string name)
        {
            if (_masonry) return ToMasonry(name);
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Add(Vector3 position, Vector3 normal, Color color, Vector2 uv)
        {
            _vertices.Add(position);
            _normals.Add(normal);
            _colors.Add(color);
            _uvs.Add(uv);
        }
    }
}
