using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// A ring, band or arc drawn as a mesh, with soft (anti-aliased) edges and
    /// constant thickness at any radius. Optional spikes on the outside (the
    /// Heavy Slam's shape cue) and dashes (a fake or decoy ring). Angles are
    /// degrees clockwise from the top. The mesh is rebuilt only when a value
    /// changes, and closing rings live on a canvas of their own.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArcGraphic : MaskableGraphic
    {
        /// <summary>The soft edge in local units: about one pixel on a phone 390 wide.</summary>
        private const float Feather = 2.4f;
        private static readonly Color DarkHalo = new Color(0.05f, 0.02f, 0.08f, 0.72f);

        private float _radius = 100f;
        private float _thickness = 8f;
        private float _start;
        private float _sweep = 360f;
        private int _spikes;
        private float _spikeLength = 18f;
        private int _dashes;
        private float _dashFill = 0.6f;
        private float _innerAlpha = 1f;
        private float _halo;
        private Color _haloColor = DarkHalo;

        /// <summary>Centre radius of the band, in local units.</summary>
        public float Radius
        {
            get => _radius;
            set { if (!Mathf.Approximately(_radius, value)) { _radius = Mathf.Max(0f, value); SetVerticesDirty(); } }
        }

        public float Thickness
        {
            get => _thickness;
            set { if (!Mathf.Approximately(_thickness, value)) { _thickness = Mathf.Max(0.5f, value); SetVerticesDirty(); } }
        }

        /// <summary>Where the arc starts, degrees clockwise from the top.</summary>
        public float StartAngle
        {
            get => _start;
            set { if (!Mathf.Approximately(_start, value)) { _start = value; SetVerticesDirty(); } }
        }

        /// <summary>How far the arc runs clockwise; 360 for a full ring.</summary>
        public float Sweep
        {
            get => _sweep;
            set { value = Mathf.Clamp(value, 0f, 360f); if (!Mathf.Approximately(_sweep, value)) { _sweep = value; SetVerticesDirty(); } }
        }

        public int Spikes
        {
            get => _spikes;
            set { if (_spikes != value) { _spikes = Mathf.Max(0, value); SetVerticesDirty(); } }
        }

        public float SpikeLength
        {
            get => _spikeLength;
            set { if (!Mathf.Approximately(_spikeLength, value)) { _spikeLength = value; SetVerticesDirty(); } }
        }

        /// <summary>0 for a solid ring; otherwise the ring is broken into this many dashes.</summary>
        public int Dashes
        {
            get => _dashes;
            set { if (_dashes != value) { _dashes = Mathf.Max(0, value); SetVerticesDirty(); } }
        }

        /// <summary>The share of each dash period that is drawn.</summary>
        public float DashFill
        {
            get => _dashFill;
            set { if (!Mathf.Approximately(_dashFill, value)) { _dashFill = Mathf.Clamp01(value); SetVerticesDirty(); } }
        }

        /// <summary>Alpha at the inner edge relative to the outer: below 1 a band fades toward the centre, like a glow.</summary>
        public float InnerAlpha
        {
            get => _innerAlpha;
            set { if (!Mathf.Approximately(_innerAlpha, value)) { _innerAlpha = Mathf.Clamp01(value); SetVerticesDirty(); } }
        }

        /// <summary>
        /// Width of the edge that fades away on both sides of the line, 0 for none. Dark by default, so a bright
        /// line reads over a bright room; give it a bright <see cref="HaloColor"/> and it is a glow.
        /// </summary>
        public float Halo
        {
            get => _halo;
            set { if (!Mathf.Approximately(_halo, value)) { _halo = Mathf.Max(0f, value); SetVerticesDirty(); } }
        }

        /// <summary>The halo's colour; the line's own alpha fades it too.</summary>
        public Color HaloColor
        {
            get => _haloColor;
            set { if (_haloColor != value) { _haloColor = value; SetVerticesDirty(); } }
        }

        /// <summary>A disc: a band from the centre out to <paramref name="radius"/>.</summary>
        public void SetDisc(float radius)
        {
            Radius = radius * 0.5f;
            Thickness = radius;
        }

        /// <summary>A band between two radii.</summary>
        public void SetBand(float inner, float outer)
        {
            if (outer < inner)
            {
                float swap = inner;
                inner = outer;
                outer = swap;
            }

            Radius = (inner + outer) * 0.5f;
            Thickness = Mathf.Max(0.5f, outer - inner);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_sweep <= 0f || _radius <= 0f) return;
            float inner = Mathf.Max(0f, _radius - _thickness * 0.5f);
            float outer = _radius + _thickness * 0.5f;
            float circumference = 2f * Mathf.PI * outer * (_sweep / 360f);
            int segments = Mathf.Clamp(Mathf.CeilToInt(circumference / 10f), 12, 160);
            if (_spikes > 0 && _halo > 0f) SpikeRing(vh, outer, _halo, HaloNow(), 0f);

            if (_dashes > 0)
            {
                float period = _sweep / _dashes;
                for (int d = 0; d < _dashes; d++)
                {
                    float a0 = _start + d * period;
                    Strip(vh, inner, outer, a0, period * _dashFill, Mathf.Max(3, segments / _dashes));
                }
            }
            else
            {
                Strip(vh, inner, outer, _start, _sweep, segments);
            }

            if (_spikes > 0) SpikeRing(vh, outer, 0f, color, Feather);
        }

        private Color32 HaloNow()
        {
            var halo = _haloColor;
            halo.a *= color.a;
            return halo;
        }

        private void Strip(VertexHelper vh, float inner, float outer, float startDeg, float sweepDeg, int segments)
        {
            if (_halo > 0f)
            {
                var dark = HaloNow();
                Fade(vh, outer - 0.5f, outer + _halo, dark, startDeg, sweepDeg, segments);
                if (inner > 0f) Fade(vh, inner + 0.5f, Mathf.Max(0f, inner - _halo), dark, startDeg, sweepDeg, segments);
            }

            var c = (Color32)color;
            var clear = c;
            clear.a = 0;
            var innerColor = c;
            innerColor.a = (byte)(c.a * _innerAlpha);
            float innerFeather = Mathf.Max(0f, inner - Feather);
            float outerFeather = outer + Feather;
            int baseIndex = vh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float angle = (startDeg + sweepDeg * i / segments) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                vh.AddVert(dir * innerFeather, clear, Vector2.zero);
                vh.AddVert(dir * inner, innerColor, Vector2.zero);
                vh.AddVert(dir * outer, c, Vector2.zero);
                vh.AddVert(dir * outerFeather, clear, Vector2.zero);
                if (i == 0) continue;
                int a = baseIndex + (i - 1) * 4;
                int b = baseIndex + i * 4;
                for (int k = 0; k < 3; k++)
                {
                    vh.AddTriangle(a + k, b + k, b + k + 1);
                    vh.AddTriangle(a + k, b + k + 1, a + k + 1);
                }
            }
        }

        /// <summary>A strip that is <paramref name="full"/> at one radius and clear at the other.</summary>
        private static void Fade(VertexHelper vh, float from, float to, Color32 full, float startDeg, float sweepDeg, int segments)
        {
            var clear = full;
            clear.a = 0;
            int baseIndex = vh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float angle = (startDeg + sweepDeg * i / segments) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                vh.AddVert(dir * from, full, Vector2.zero);
                vh.AddVert(dir * to, clear, Vector2.zero);
                if (i == 0) continue;
                int a = baseIndex + (i - 1) * 2;
                vh.AddTriangle(a, a + 2, a + 3);
                vh.AddTriangle(a, a + 3, a + 1);
            }
        }

        /// <summary>The spikes, <paramref name="grow"/> units bigger on every side, with a soft edge of <paramref name="feather"/>.</summary>
        private void SpikeRing(VertexHelper vh, float outer, float grow, Color32 c, float feather)
        {
            var clear = c;
            clear.a = 0;
            float baseRadius = outer - 1f;
            float halfWidth = 180f / _spikes * 0.55f + grow / Mathf.Max(1f, baseRadius) * Mathf.Rad2Deg;
            float tip = outer + _spikeLength + grow * 1.6f;
            for (int i = 0; i < _spikes; i++)
            {
                float mid = _start + _sweep * (i + 0.5f) / _spikes;
                var left = Direction(mid - halfWidth) * baseRadius;
                var top = Direction(mid) * tip;
                var right = Direction(mid + halfWidth) * baseRadius;
                int index = vh.currentVertCount;
                vh.AddVert(left, c, Vector2.zero);
                vh.AddVert(top, c, Vector2.zero);
                vh.AddVert(right, c, Vector2.zero);
                vh.AddTriangle(index, index + 1, index + 2);
                if (feather <= 0f) continue;
                var side = Direction(mid + 90f) * feather;
                vh.AddVert(left - side, clear, Vector2.zero);
                vh.AddVert(top + Direction(mid) * feather * 1.5f, clear, Vector2.zero);
                vh.AddVert(right + side, clear, Vector2.zero);
                vh.AddTriangle(index, index + 3, index + 4);
                vh.AddTriangle(index, index + 4, index + 1);
                vh.AddTriangle(index + 1, index + 4, index + 5);
                vh.AddTriangle(index + 1, index + 5, index + 2);
            }
        }

        private static Vector2 Direction(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }
    }
}
