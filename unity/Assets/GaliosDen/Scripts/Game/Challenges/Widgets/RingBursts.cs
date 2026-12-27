using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// A small pool of expanding, fading rings: the Perfect burst, the Eagle
    /// Eye ping, a pin setting, a rune lighting. Plain class, owned by a view,
    /// ticked by it on unscaled time.
    /// </summary>
    public sealed class RingBursts
    {
        private readonly ArcGraphic[] _arcs;
        private readonly float[] _age;
        private readonly float[] _life;
        private readonly float[] _from;
        private readonly float[] _to;
        private readonly float[] _thickness;
        private readonly Color[] _color;
        private readonly bool[] _rays;
        private int _next;

        public RingBursts(Transform parent, string name, int count = 4)
        {
            _arcs = new ArcGraphic[count];
            _age = new float[count];
            _life = new float[count];
            _from = new float[count];
            _to = new float[count];
            _thickness = new float[count];
            _color = new Color[count];
            _rays = new bool[count];
            for (int i = 0; i < count; i++)
            {
                _arcs[i] = Draw.Arc(parent, name + i, 100f, 6f, Color.white);
                _arcs[i].Halo = 5f;
                _arcs[i].gameObject.SetActive(false);
                _age[i] = -1f;
            }
        }

        /// <summary>A ring at <paramref name="at"/> growing from one radius to another while it fades.</summary>
        public void Fire(Vector2 at, float fromRadius, float toRadius, Color color, float seconds = 0.35f, float thickness = 8f)
        {
            int i = _next;
            _next = (_next + 1) % _arcs.Length;
            _age[i] = 0f;
            _life[i] = Mathf.Max(0.05f, seconds);
            _from[i] = fromRadius;
            _to[i] = toRadius;
            _thickness[i] = thickness;
            _color[i] = color;
            _rays[i] = false;
            var arc = _arcs[i];
            arc.Dashes = 0;
            arc.InnerAlpha = 1f;
            arc.rectTransform.anchoredPosition = at;
            arc.Radius = fromRadius;
            arc.Thickness = thickness;
            arc.color = color;
            arc.gameObject.SetActive(true);
        }

        /// <summary>Short strokes flying outward from <paramref name="at"/>, evenly spread: the sparks of a Perfect.</summary>
        public void Rays(Vector2 at, float fromRadius, float toRadius, Color color, int count, float seconds = 0.4f, float length = 60f, float turn = 0f)
        {
            Fire(at, fromRadius, toRadius, color, seconds, length);
            int i = (_next + _arcs.Length - 1) % _arcs.Length;
            _rays[i] = true;
            var arc = _arcs[i];
            arc.StartAngle = turn;
            arc.Dashes = Mathf.Max(3, count);
            arc.DashFill = 0.16f;
            arc.InnerAlpha = 0.15f;
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < _arcs.Length; i++)
            {
                if (_age[i] < 0f) continue;
                _age[i] += dt;
                float k = _age[i] / _life[i];
                if (k >= 1f)
                {
                    _age[i] = -1f;
                    _arcs[i].gameObject.SetActive(false);
                    continue;
                }

                float e = Draw.EaseOutCubic(k);
                _arcs[i].Radius = Mathf.Lerp(_from[i], _to[i], e);
                _arcs[i].Thickness = Mathf.Max(1f, _thickness[i] * (1f - (_rays[i] ? 0.9f : 0.7f) * k));
                if (_rays[i]) _arcs[i].DashFill = 0.16f * (1f - 0.6f * k);
                var c = _color[i];
                c.a *= 1f - k * k;
                _arcs[i].color = c;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _arcs.Length; i++)
            {
                _age[i] = -1f;
                _arcs[i].gameObject.SetActive(false);
            }
        }
    }
}
