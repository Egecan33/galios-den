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
    /// <see cref="Apply"/> then darkens their colours in place. Before that every
    /// shape is painted on its own, from a cool foot to a warm top, so no surface
    /// is one flat colour. Shapes that glow (emission in the colour's alpha) stay as they are.
    /// </summary>
    public sealed class FigurePaint
    {
        private struct Layer
        {
            public List<Vector3> Vertices;
            public List<Vector3> Normals;
            public List<Color> Colors;
            public List<int> Triangles;
            public List<int> Shapes;
            public Matrix4x4 ToRoot;
        }

        /// <summary>The colour shade leans to: cool plum, so a shaded skin or gold keeps its warmth in the light only.</summary>
        private static readonly Color Shade = new Color(0.44f, 0.36f, 0.52f);

        /// <summary>What a shape's colour is multiplied by at its foot and at its top, and the height (metres) from which it counts in full.</summary>
        private static readonly Color Foot = new Color(0.76f, 0.72f, 0.87f);
        private static readonly Color Top = new Color(1.1f, 1.06f, 1.0f);
        private const float Flat = 0.03f;
        private const float Tall = 0.2f;

        /// <summary>The most emission (alpha) that is still paint: skin carries a breath of its own colour, lamps and eyes far more.</summary>
        private const float Lit = 0.02f;
        private const float SkinLit = 0.09f;
        private const float SkinShare = 0.35f;

        /// <summary>How far a probe walks from the surface, in cells, and what a hit there is worth.</summary>
        private static readonly float[] Steps = { 1.5f, 2.4f, 3.5f, 5.0f };
        private static readonly float[] Worth = { 1f, 0.8f, 0.5f, 0.25f };

        private const int MaxSide = 72;
        private const float FinestCell = 0.028f;

        private static bool[] _grid = new bool[0];

        /// <summary>Every vertex of the figure in the figure's own space, layer after layer; kept between builds.</summary>
        private static Vector3[] _points = new Vector3[0];

        private readonly List<Layer> _layers = new List<Layer>();
        private Vector3 _min;
        private Vector3 _max;
        private int _nx;
        private int _ny;
        private int _nz;
        private float _cell;

        private static readonly List<Color32> Packed = new List<Color32>();

        /// <summary>
        /// The paint as four bytes a vertex instead of sixteen: what a finished figure hands to its mesh. The list is
        /// reused, so it is good until the next call.
        /// </summary>
        public static List<Color32> Pack(List<Color> colors)
        {
            Packed.Clear();
            for (int i = 0; i < colors.Count; i++)
            {
                var c = colors[i];
                Packed.Add(new Color32((byte)(Mathf.Clamp01(c.r) * 255f + 0.5f), (byte)(Mathf.Clamp01(c.g) * 255f + 0.5f), (byte)(Mathf.Clamp01(c.b) * 255f + 0.5f), (byte)(Mathf.Clamp01(c.a) * 255f + 0.5f)));
            }

            return Packed;
        }

        /// <summary>One bucket of the figure; <paramref name="toRoot"/> takes its vertices to the figure's own space.</summary>
        public void Add(List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<int> triangles, List<int> shapes, Matrix4x4 toRoot) =>
            _layers.Add(new Layer { Vertices = vertices, Normals = normals, Colors = colors, Triangles = triangles, Shapes = shapes, ToRoot = toRoot });

        /// <summary>
        /// Darkens the colours: <paramref name="contact"/> is how deep the shade in a corner goes (0 none, 1 the full shade colour),
        /// <paramref name="floor"/> how much the figure falls off towards its feet.
        /// </summary>
        public void Apply(float contact = 0.8f, float floor = 0.22f)
        {
            if (_layers.Count == 0 || !Measure()) return;
            Fill();
            float height = Mathf.Max(0.01f, _max.y - _min.y);
            int first = 0;
            foreach (var layer in _layers)
            {
                Gradients(layer, first);
                int count = layer.Vertices.Count;
                for (int i = 0; i < count; i++)
                {
                    var color = layer.Colors[i];
                    if (color.a > Lit) continue;
                    var point = _points[first + i];
                    float shade = contact * Closed(point, layer.ToRoot.MultiplyVector(layer.Normals[i]).normalized);
                    float up = Mathf.Clamp01((point.y - _min.y) / height);
                    float fall = (1f - up) * (1f - up) * floor;
                    shade = 1f - (1f - shade) * (1f - fall);
                    color.r *= 1f + (Shade.r - 1f) * shade;
                    color.g *= 1f + (Shade.g - 1f) * shade;
                    color.b *= 1f + (Shade.b - 1f) * shade;
                    layer.Colors[i] = color;
                }

                first += count;
            }

            _layers.Clear();
        }

        /// <summary>Every shape's own run of colour, foot to top; low and flat ones keep theirs.</summary>
        private static void Gradients(Layer layer, int first)
        {
            for (int s = 0; s < layer.Shapes.Count; s++)
            {
                int from = layer.Shapes[s];
                int to = s + 1 < layer.Shapes.Count ? layer.Shapes[s + 1] : layer.Vertices.Count;
                if (from >= to || layer.Colors[from].a > SkinLit) continue;
                float low = float.MaxValue;
                float high = float.MinValue;
                for (int i = from; i < to; i++)
                {
                    float y = _points[first + i].y;
                    if (y < low) low = y;
                    if (y > high) high = y;
                }

                float strength = Mathf.InverseLerp(Flat, Tall, high - low);
                if (layer.Colors[from].a > Lit) strength *= SkinShare;
                if (strength <= 0f) continue;
                for (int i = from; i < to; i++)
                {
                    float t = (_points[first + i].y - low) / (high - low);
                    var color = layer.Colors[i];
                    color.r = Mathf.Min(1f, color.r * (1f + (Foot.r + (Top.r - Foot.r) * t - 1f) * strength));
                    color.g = Mathf.Min(1f, color.g * (1f + (Foot.g + (Top.g - Foot.g) * t - 1f) * strength));
                    color.b = Mathf.Min(1f, color.b * (1f + (Foot.b + (Top.b - Foot.b) * t - 1f) * strength));
                    layer.Colors[i] = color;
                }
            }
        }

        private bool Measure()
        {
            int total = 0;
            foreach (var layer in _layers) total += layer.Vertices.Count;
            if (_points.Length < total) _points = new Vector3[total + total / 2];
            _min = Vector3.one * float.MaxValue;
            _max = Vector3.one * float.MinValue;
            int at = 0;
            foreach (var layer in _layers)
            {
                var m = layer.ToRoot;
                for (int i = 0; i < layer.Vertices.Count; i++)
                {
                    var p = m.MultiplyPoint3x4(layer.Vertices[i]);
                    _points[at++] = p;
                    if (p.x < _min.x) _min.x = p.x;
                    if (p.y < _min.y) _min.y = p.y;
                    if (p.z < _min.z) _min.z = p.z;
                    if (p.x > _max.x) _max.x = p.x;
                    if (p.y > _max.y) _max.y = p.y;
                    if (p.z > _max.z) _max.z = p.z;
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
            int first = 0;
            foreach (var layer in _layers)
            {
                var t = layer.Triangles;
                for (int i = 0; i < t.Count; i += 3)
                {
                    var a = (_points[first + t[i]] - _min) / _cell;
                    var ab = (_points[first + t[i + 1]] - _min) / _cell - a;
                    var ac = (_points[first + t[i + 2]] - _min) / _cell - a;
                    float edge = Mathf.Max(ab.sqrMagnitude, Mathf.Max(ac.sqrMagnitude, (ac - ab).sqrMagnitude));
                    int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(edge)), 1, MaxSide);
                    if (n == 1)
                    {
                        Mark(a.x, a.y, a.z);
                        Mark(a.x + ab.x, a.y + ab.y, a.z + ab.z);
                        Mark(a.x + ac.x, a.y + ac.y, a.z + ac.z);
                        continue;
                    }

                    ab /= n;
                    ac /= n;
                    for (int u = 0; u <= n; u++)
                    {
                        float x = a.x + ab.x * u;
                        float y = a.y + ab.y * u;
                        float z = a.z + ab.z * u;
                        for (int v = 0; v <= n - u; v++)
                        {
                            Mark(x, y, z);
                            x += ac.x;
                            y += ac.y;
                            z += ac.z;
                        }
                    }
                }

                first += layer.Vertices.Count;
            }
        }

        /// <summary>A point in cells from the grid's corner; no figure reaches below it.</summary>
        private void Mark(float x, float y, float z)
        {
            int i = (int)x;
            int j = (int)y;
            int k = (int)z;
            if (i < _nx && j < _ny && k < _nz) _grid[i + _nx * (j + _ny * k)] = true;
        }

        /// <summary>How closed in a point is, 0 to 1: one probe straight out and four leaning ones.</summary>
        private float Closed(Vector3 point, Vector3 normal)
        {
            const float lean = 0.70710678f;
            var side = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var over = Vector3.Cross(normal, side);
            // In cells, starting a little off the surface, so a round shape does not shade itself.
            var from = (point - _min) / _cell + normal * 0.6f;
            float sum = 1.4f * Probe(from, normal);
            sum += Probe(from, (normal + side) * lean);
            sum += Probe(from, (normal - side) * lean);
            sum += Probe(from, (normal + over) * lean);
            sum += Probe(from, (normal - over) * lean);
            // Two of five closed is a real corner already.
            return Mathf.Clamp01(sum / 3.6f);
        }

        private float Probe(Vector3 from, Vector3 along)
        {
            for (int i = 0; i < Steps.Length; i++)
            {
                float step = Steps[i];
                float x = from.x + along.x * step;
                float y = from.y + along.y * step;
                float z = from.z + along.z * step;
                if (x < 0f || y < 0f || z < 0f || x >= _nx || y >= _ny || z >= _nz) continue;
                if (_grid[(int)x + _nx * ((int)y + _ny * (int)z)]) return Worth[i];
            }

            return 0f;
        }
    }
}
