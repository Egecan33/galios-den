using System.Collections.Generic;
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

        public Mesh ToMesh(string name)
        {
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
