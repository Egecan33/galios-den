using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>Signed distance helpers for icons drawn in code: negative inside, in [-1, 1] icon space with y up.</summary>
    public static class Sdf
    {
        public static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        public static float Circle(Vector2 p, float r) => p.magnitude - r;

        public static float Ring(Vector2 p, Vector2 c, float r, float width) => Mathf.Abs((p - c).magnitude - r) - width;

        public static float Box(Vector2 p, Vector2 c, Vector2 half)
        {
            var q = p - c;
            float dx = Mathf.Abs(q.x) - half.x;
            float dy = Mathf.Abs(q.y) - half.y;
            float ox = Mathf.Max(dx, 0f);
            float oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        public static float RoundBox(Vector2 p, Vector2 c, Vector2 half, float r) => Box(p, c, half - new Vector2(r, r)) - r;

        /// <summary>A capsule from a to b with radius r: strokes, handles, blades.</summary>
        public static float Segment(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - r;
        }

        public static float Diamond(Vector2 p, Vector2 c, float r)
        {
            var q = p - c;
            return (Mathf.Abs(q.x) + Mathf.Abs(q.y) - r) * 0.7071f;
        }

        /// <summary>A triangle by its corners (any winding).</summary>
        public static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            float dx = Mathf.Min(Mathf.Min(pq0.sqrMagnitude, pq1.sqrMagnitude), pq2.sqrMagnitude);
            float dy = Mathf.Min(Mathf.Min(s * (v0.x * e0.y - v0.y * e0.x), s * (v1.x * e1.y - v1.y * e1.x)), s * (v2.x * e2.y - v2.y * e2.x));
            return -Mathf.Sqrt(dx) * Mathf.Sign(dy);
        }

        /// <summary>An n-pointed star: outer radius r, inner radius r * inner.</summary>
        public static float Star(Vector2 p, Vector2 c, float r, int points, float inner, float rotation = 90f)
        {
            var q = p - c;
            float angle = Mathf.Atan2(q.y, q.x) - rotation * Mathf.Deg2Rad;
            float sector = Mathf.PI * 2f / points;
            float a = Mathf.Repeat(angle + sector * 0.5f, sector) - sector * 0.5f;
            float len = q.magnitude;
            var local = new Vector2(Mathf.Cos(a), Mathf.Abs(Mathf.Sin(a))) * len;
            var tip = new Vector2(r, 0f);
            var valley = new Vector2(Mathf.Cos(sector * 0.5f), Mathf.Sin(sector * 0.5f)) * (r * inner);
            var edge = valley - tip;
            var rel = local - tip;
            float h = Mathf.Clamp01(Vector2.Dot(rel, edge) / Vector2.Dot(edge, edge));
            float d = (rel - edge * h).magnitude;
            float side = edge.x * rel.y - edge.y * rel.x;
            return side > 0f ? -d : d;
        }

        public static Vector2 Rotate(Vector2 p, Vector2 c, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            float cs = Mathf.Cos(a);
            float sn = Mathf.Sin(a);
            var q = p - c;
            return new Vector2(cs * q.x - sn * q.y, sn * q.x + cs * q.y) + c;
        }

        public static float Union(float a, float b) => Mathf.Min(a, b);

        public static float Union(float a, float b, float c) => Mathf.Min(a, Mathf.Min(b, c));

        public static float Subtract(float shape, float cut) => Mathf.Max(shape, -cut);

        public static float Intersect(float a, float b) => Mathf.Max(a, b);

        /// <summary>Outline of a shape: a band of half-width w around its edge.</summary>
        public static float Stroke(float d, float w) => Mathf.Abs(d) - w;

        public static float SmoothUnion(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }
    }
}
