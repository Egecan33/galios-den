using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// A soft polyline: ink trails, dotted guides, swipe streaks, the path of
    /// a glyph. Points live in a fixed buffer, so redrawing a trail every
    /// frame allocates nothing. The alpha can fade from the tail to the head.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LineGraphic : MaskableGraphic
    {
        private const float Feather = 2.4f;
        private static readonly Color DarkHalo = new Color(0.05f, 0.02f, 0.08f, 0.6f);

        private Vector2[] _points = new Vector2[8];
        private int _count;
        private float _width = 10f;
        private float _tailAlpha = 1f;
        private float _dash;
        private float _gap;
        private float _halo;

        public int Count => _count;

        public int Capacity => _points.Length;

        public float Width
        {
            get => _width;
            set { if (!Mathf.Approximately(_width, value)) { _width = Mathf.Max(0.5f, value); SetVerticesDirty(); } }
        }

        /// <summary>Alpha at the first point relative to the last: below 1 the trail fades behind the finger.</summary>
        public float TailAlpha
        {
            get => _tailAlpha;
            set { if (!Mathf.Approximately(_tailAlpha, value)) { _tailAlpha = Mathf.Clamp01(value); SetVerticesDirty(); } }
        }

        /// <summary>Draws the line as dashes of this length with <see cref="Gap"/> between; 0 for a solid line.</summary>
        public float Dash
        {
            get => _dash;
            set { if (!Mathf.Approximately(_dash, value)) { _dash = Mathf.Max(0f, value); SetVerticesDirty(); } }
        }

        public float Gap
        {
            get => _gap;
            set { if (!Mathf.Approximately(_gap, value)) { _gap = Mathf.Max(0f, value); SetVerticesDirty(); } }
        }

        /// <summary>Width of a dark edge fading out on both sides, so a bright line reads over a bright room; 0 for none. For solid, opaque lines.</summary>
        public float Halo
        {
            get => _halo;
            set { if (!Mathf.Approximately(_halo, value)) { _halo = Mathf.Max(0f, value); SetVerticesDirty(); } }
        }

        public void Reserve(int capacity)
        {
            if (capacity <= _points.Length) return;
            var grown = new Vector2[capacity];
            System.Array.Copy(_points, grown, _count);
            _points = grown;
        }

        public void Clear()
        {
            if (_count == 0) return;
            _count = 0;
            SetVerticesDirty();
        }

        /// <summary>Adds a point; when full, the oldest point drops off the tail.</summary>
        public void Add(Vector2 point)
        {
            if (_count == _points.Length)
            {
                System.Array.Copy(_points, 1, _points, 0, _count - 1);
                _count--;
            }

            _points[_count++] = point;
            SetVerticesDirty();
        }

        public void Set(int index, Vector2 point)
        {
            if (index < 0 || index >= _count) return;
            if (_points[index] == point) return;
            _points[index] = point;
            SetVerticesDirty();
        }

        public Vector2 Get(int index) => _points[index];

        /// <summary>Drops the first <paramref name="count"/> points (the tail).</summary>
        public void TrimTail(int count)
        {
            if (count <= 0) return;
            count = Mathf.Min(count, _count);
            System.Array.Copy(_points, count, _points, 0, _count - count);
            _count -= count;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_count < 2) return;
            float total = 0f;
            for (int i = 1; i < _count; i++) total += Vector2.Distance(_points[i - 1], _points[i]);
            if (total <= 0.01f) return;

            if (_dash <= 0f)
            {
                if (_halo > 0f) Ribbon(vh, total, _width * 0.5f - 0.5f, _halo, true);
                Ribbon(vh, total, _width * 0.5f, Feather, false);
                return;
            }

            float travelled = 0f;
            for (int i = 1; i < _count; i++)
            {
                var a = _points[i - 1];
                var b = _points[i];
                float length = Vector2.Distance(a, b);
                if (length < 0.01f) continue;
                float t0 = travelled / total;
                travelled += length;
                float t1 = travelled / total;
                Dashes(vh, a, b, travelled - length, t0, t1);
            }
        }

        /// <summary>
        /// The whole line as one ribbon: neighbours share their edge at every bend, so a see-through glow shows no
        /// beads where two pieces overlap and a corner shows no gap.
        /// </summary>
        private void Ribbon(VertexHelper vh, float total, float half, float soft, bool dark)
        {
            var c = color;
            if (dark)
            {
                float a = c.a;
                c = DarkHalo;
                c.a *= a;
            }

            float travelled = 0f;
            int row = 0;
            int first = vh.currentVertCount;
            var before = Vector2.zero;
            int previous = -1;
            for (int i = 0; i < _count; i++)
            {
                var p = _points[i];
                if (previous >= 0)
                {
                    float step = Vector2.Distance(_points[previous], p);
                    if (step < 0.01f) continue;
                    travelled += step;
                }

                int next = i + 1;
                while (next < _count && (_points[next] - p).sqrMagnitude < 0.0001f) next++;
                var after = next < _count ? (_points[next] - p).normalized : before;
                if (previous < 0) before = after;
                var along = before + after;
                // A hairpin has no shared edge: turn there square to the way in.
                along = along.sqrMagnitude < 0.05f ? before : along.normalized;
                var normal = new Vector2(-along.y, along.x);
                float reach = Mathf.Min(1.7f, 1f / Mathf.Max(0.2f, Vector2.Dot(along, before)));
                if (previous < 0) p -= after * half * 0.5f;
                else if (next >= _count) p += before * half * 0.5f;

                var solid = (Color32)c;
                solid.a = (byte)(255f * Mathf.Clamp01(c.a) * Mathf.Lerp(_tailAlpha, 1f, travelled / total));
                var clear = solid;
                clear.a = 0;
                vh.AddVert(p - normal * ((half + soft) * reach), clear, Vector2.zero);
                vh.AddVert(p - normal * (half * reach), solid, Vector2.zero);
                vh.AddVert(p + normal * (half * reach), solid, Vector2.zero);
                vh.AddVert(p + normal * ((half + soft) * reach), clear, Vector2.zero);
                if (row > 0)
                {
                    int a = first + (row - 1) * 4;
                    for (int k = 0; k < 3; k++)
                    {
                        vh.AddTriangle(a + k, a + 4 + k, a + 5 + k);
                        vh.AddTriangle(a + k, a + 5 + k, a + k + 1);
                    }
                }

                row++;
                before = after;
                previous = i;
            }
        }

        private void Dashes(VertexHelper vh, Vector2 a, Vector2 b, float startDistance, float t0, float t1)
        {
            float period = _dash + _gap;
            float length = Vector2.Distance(a, b);
            float offset = startDistance % period;
            float s = -offset;
            while (s < length)
            {
                float from = Mathf.Max(0f, s);
                float to = Mathf.Min(length, s + _dash);
                if (to > from)
                {
                    float k0 = from / length;
                    float k1 = to / length;
                    Segment(vh, Vector2.Lerp(a, b, k0), Vector2.Lerp(a, b, k1), Mathf.Lerp(t0, t1, k0), Mathf.Lerp(t0, t1, k1));
                }

                s += period;
            }
        }

        private void Segment(VertexHelper vh, Vector2 a, Vector2 b, float t0, float t1)
        {
            var dir = (b - a).normalized;
            var normal = new Vector2(-dir.y, dir.x);
            float half = _width * 0.5f;
            var c = (Color32)color;
            var c0 = c;
            var c1 = c;
            c0.a = (byte)(c.a * Mathf.Lerp(_tailAlpha, 1f, t0));
            c1.a = (byte)(c.a * Mathf.Lerp(_tailAlpha, 1f, t1));
            var z0 = c0;
            var z1 = c1;
            z0.a = 0;
            z1.a = 0;
            var p0 = a;
            var p1 = b;
            int i = vh.currentVertCount;
            float outer = half + Feather;
            vh.AddVert(p0 - normal * outer, z0, Vector2.zero);
            vh.AddVert(p0 - normal * half, c0, Vector2.zero);
            vh.AddVert(p0 + normal * half, c0, Vector2.zero);
            vh.AddVert(p0 + normal * outer, z0, Vector2.zero);
            vh.AddVert(p1 - normal * outer, z1, Vector2.zero);
            vh.AddVert(p1 - normal * half, c1, Vector2.zero);
            vh.AddVert(p1 + normal * half, c1, Vector2.zero);
            vh.AddVert(p1 + normal * outer, z1, Vector2.zero);
            for (int k = 0; k < 3; k++)
            {
                vh.AddTriangle(i + k, i + 4 + k, i + 5 + k);
                vh.AddTriangle(i + k, i + 5 + k, i + k + 1);
            }
        }
    }
}
