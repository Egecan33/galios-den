using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Paints soft contact shade into a figure's vertex colours while it is baked:
    /// where a shoulder meets the chest, under a hat brim, between ribs, and down
    /// towards the floor. The look of an ambient occlusion pass for the price of
    /// nothing at run time, since the game has no real-time shadows. All buckets of
    /// one figure go in first (<see cref="Add"/>), in the pose it is built in, and
    /// <see cref="Apply"/> then darkens their colours in place. Shapes that glow
    /// (emission in the colour's alpha) stay as they are.
    /// </summary>
    public sealed class FigurePaint
    {
        private struct Layer
        {
            public List<Vector3> Vertices;
            public List<Vector3> Normals;
            public List<Color> Colors;
            public List<int> Triangles;
            public Matrix4x4 ToRoot;
        }

        /// <summary>The colour shade leans to: cool plum, so a shaded skin or gold keeps its warmth in the light only.</summary>
        private static readonly Color Shade = new Color(0.44f, 0.36f, 0.52f);

        /// <summary>How far a probe walks from the surface, in cells, and what a hit there is worth.</summary>
        private static readonly float[] Steps = { 1.5f, 2.4f, 3.5f, 5.0f };
        private static readonly float[] Worth = { 1f, 0.8f, 0.5f, 0.25f };

        private const int MaxSide = 72;
        private const float FinestCell = 0.028f;

        private static bool[] _grid = new bool[0];

        private readonly List<Layer> _layers = new List<Layer>();
        private Vector3 _min;
        private Vector3 _max;
        private int _nx;
        private int _ny;
        private int _nz;
        private float _cell;

        /// <summary>One bucket of the figure; <paramref name="toRoot"/> takes its vertices to the figure's own space.</summary>
        public void Add(List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<int> triangles, Matrix4x4 toRoot) =>
            _layers.Add(new Layer { Vertices = vertices, Normals = normals, Colors = colors, Triangles = triangles, ToRoot = toRoot });

        /// <summary>
        /// Darkens the colours: <paramref name="contact"/> is how deep the shade in a corner goes (0 none, 1 the full shade colour),
        /// <paramref name="floor"/> how much the figure falls off towards its feet.
        /// </summary>
        public void Apply(float contact = 0.8f, float floor = 0.22f)
        {
            if (_layers.Count == 0 || !Measure()) return;
            Fill();
            float height = Mathf.Max(0.01f, _max.y - _min.y);
            foreach (var layer in _layers)
            {
                for (int i = 0; i < layer.Vertices.Count; i++)
                {
                    var color = layer.Colors[i];
                    if (color.a > 0.02f) continue;
                    var point = layer.ToRoot.MultiplyPoint3x4(layer.Vertices[i]);
                    var normal = layer.ToRoot.MultiplyVector(layer.Normals[i]).normalized;
                    float shade = contact * Closed(point, normal);
                    float up = Mathf.Clamp01((point.y - _min.y) / height);
                    float fall = (1f - up) * (1f - up) * floor;
                    shade = 1f - (1f - shade) * (1f - fall);
                    float a = color.a;
                    color = Color.Lerp(color, color * Shade, shade);
                    color.a = a;
                    layer.Colors[i] = color;
                }
            }

            _layers.Clear();
        }

        private bool Measure()
        {
            _min = Vector3.one * float.MaxValue;
            _max = Vector3.one * float.MinValue;
            foreach (var layer in _layers)
            {
                foreach (var v in layer.Vertices)
                {
                    var p = layer.ToRoot.MultiplyPoint3x4(v);
                    _min = Vector3.Min(_min, p);
                    _max = Vector3.Max(_max, p);
                }
            }

            var size = _max - _min;
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (!(longest > 0f) || float.IsInfinity(longest)) return false;
            _cell = Mathf.Max(FinestCell, longest / (MaxSide - 2));
            _nx = Mathf.CeilToInt(size.x / _cell) + 2;
            _ny = Mathf.CeilToInt(size.y / _cell) + 2;
            _nz = Mathf.CeilToInt(size.z / _cell) + 2;
            int count = _nx * _ny * _nz;
            if (_grid.Length < count) _grid = new bool[count];
            else System.Array.Clear(_grid, 0, count);
            _min -= Vector3.one * _cell;
            return true;
        }

        /// <summary>Marks every cell a surface runs through.</summary>
        private void Fill()
        {
            foreach (var layer in _layers)
            {
                var t = layer.Triangles;
                for (int i = 0; i < t.Count; i += 3)
                {
                    var a = layer.ToRoot.MultiplyPoint3x4(layer.Vertices[t[i]]);
                    var b = layer.ToRoot.MultiplyPoint3x4(layer.Vertices[t[i + 1]]);
                    var c = layer.ToRoot.MultiplyPoint3x4(layer.Vertices[t[i + 2]]);
                    float edge = Mathf.Max((b - a).sqrMagnitude, Mathf.Max((c - a).sqrMagnitude, (c - b).sqrMagnitude));
                    int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(edge) / _cell), 1, MaxSide);
                    var ab = (b - a) / n;
                    var ac = (c - a) / n;
                    for (int u = 0; u <= n; u++)
                    {
                        for (int v = 0; v <= n - u; v++) Mark(a + ab * u + ac * v);
                    }
                }
            }
        }

        private void Mark(Vector3 p)
        {
            int index = Index(p);
            if (index >= 0) _grid[index] = true;
        }

        private int Index(Vector3 p)
        {
            int x = (int)((p.x - _min.x) / _cell);
            int y = (int)((p.y - _min.y) / _cell);
            int z = (int)((p.z - _min.z) / _cell);
            if (p.x < _min.x || p.y < _min.y || p.z < _min.z || x >= _nx || y >= _ny || z >= _nz) return -1;
            return x + _nx * (y + _ny * z);
        }

        /// <summary>How closed in a point is, 0 to 1: one probe straight out and four leaning ones.</summary>
        private float Closed(Vector3 point, Vector3 normal)
        {
            var side = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var over = Vector3.Cross(normal, side);
            float sum = 1.4f * Probe(point, normal, normal);
            sum += Probe(point, normal, (normal + side).normalized);
            sum += Probe(point, normal, (normal - side).normalized);
            sum += Probe(point, normal, (normal + over).normalized);
            sum += Probe(point, normal, (normal - over).normalized);
            // Two of five closed is a real corner already.
            return Mathf.Clamp01(sum / 3.6f);
        }

        private float Probe(Vector3 point, Vector3 normal, Vector3 along)
        {
            // Starts a little off the surface, so a round shape does not shade itself.
            var from = point + normal * (_cell * 0.6f);
            for (int i = 0; i < Steps.Length; i++)
            {
                int index = Index(from + along * (_cell * Steps[i]));
                if (index >= 0 && _grid[index]) return Worth[i];
            }

            return 0f;
        }
    }
}
