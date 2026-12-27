using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// A lane running away from the player: narrow at the far end, wide at the
    /// near one, with a bright line on a dark edge along both sides. A danger
    /// lane adds diagonal stripes and a fill that comes down the lane to the
    /// moment of impact (<see cref="Front"/>), so the time left is read from
    /// the picture. One mesh with the stripes' texture, so lanes batch.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LaneGraphic : MaskableGraphic
    {
        private const float Feather = 2.4f;

        /// <summary>How wide one repeat of the stripes is, in stage units.</summary>
        private const float Tile = 92f;

        /// <summary>A spot of the stripes' texture that is fully opaque: the plain parts of the mesh sit on it.</summary>
        private static readonly Vector2 Solid = new Vector2(8.5f / 64f, 8.5f / 64f);
        private static readonly Color Dark = new Color(0.05f, 0.02f, 0.08f, 0.6f);

        private Vector2 _near = new Vector2(0f, -400f);
        private Vector2 _far = new Vector2(0f, 400f);
        private float _nearHalf = 160f;
        private float _farHalf = 60f;
        private Color _edge = Color.white;
        private float _edgeWidth = 7f;
        private float _stripes;
        private float _scroll;
        private float _front = 1f;
        private Color _frontColor = Color.clear;

        public override Texture mainTexture => ChallengeSprites.Stripes.texture;

        /// <summary>The two ends, each the middle of its edge, and their half widths.</summary>
        public void Shape(Vector2 near, float nearHalf, Vector2 far, float farHalf)
        {
            _near = near;
            _nearHalf = nearHalf;
            _far = far;
            _farHalf = farHalf;
            SetVerticesDirty();
        }

        /// <summary>The line along both sides and the near end.</summary>
        public void Edge(Color line, float width)
        {
            if (_edge == line && Mathf.Approximately(_edgeWidth, width)) return;
            _edge = line;
            _edgeWidth = width;
            SetVerticesDirty();
        }

        /// <summary>The danger's moving parts: the stripes' strength and their way down the lane, how far the fill still is from the near end (1 at the far end, 0 there) and its colour.</summary>
        public void Danger(float stripes, float scroll, float front, Color frontColor)
        {
            _stripes = stripes;
            _scroll = scroll;
            _front = Mathf.Clamp01(front);
            _frontColor = frontColor;
            SetVerticesDirty();
        }

        /// <summary>The middle of the lane at a height of the stage.</summary>
        public float XAt(float y) => Mathf.Lerp(_near.x, _far.x, Along(y));

        /// <summary>How big a thing on the lane looks at a height of the stage: 1 at the near end.</summary>
        public float ScaleAt(float y) => Mathf.Lerp(1f, _farHalf / _nearHalf, Along(y));

        /// <summary>0 at the near end, 1 at the far one.</summary>
        public float Along(float y) => Mathf.InverseLerp(_near.y, _far.y, y);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Fill(vh, 0f, 1f, color, color.a * 0.45f, false);
            if (_stripes > 0f)
            {
                var stripe = _edge;
                stripe.a *= _stripes;
                Fill(vh, 0f, 1f, stripe, stripe.a * 0.55f, true);
            }

            if (_frontColor.a > 0f && _front < 1f)
            {
                Fill(vh, _front, 1f, _frontColor, _frontColor.a * 0.25f, false);
                var lead = _edge;
                lead.a = Mathf.Clamp01(_frontColor.a * 2.2f);
                Bar(vh, _front, 11f, lead);
            }

            Side(vh, -1f);
            Side(vh, 1f);
            Bar(vh, 0f, _edgeWidth, _edge);
        }

        private Vector2 At(float along, float side)
        {
            var middle = Vector2.Lerp(_near, _far, along);
            middle.x += side * Mathf.Lerp(_nearHalf, _farHalf, along);
            return middle;
        }

        private void Fill(VertexHelper vh, float from, float to, Color near, float farAlpha, bool striped)
        {
            var far = near;
            far.a = farAlpha;
            int i = vh.currentVertCount;
            Vertex(vh, At(from, -1f), near, striped);
            Vertex(vh, At(to, -1f), far, striped);
            Vertex(vh, At(to, 1f), far, striped);
            Vertex(vh, At(from, 1f), near, striped);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        private void Vertex(VertexHelper vh, Vector2 at, Color32 c, bool striped) =>
            vh.AddVert(at, c, striped ? new Vector4(at.x / Tile, (at.y + _scroll) / Tile, 0f, 0f) : (Vector4)Solid);

        /// <summary>One long side: a dark edge under a bright line, both thinner in the distance.</summary>
        private void Side(VertexHelper vh, float side)
        {
            float half = _edgeWidth * 0.5f;
            var dark = Dark;
            dark.a *= _edge.a;
            Along(vh, side, half + 1f, half + 9f, dark);
            Along(vh, side, half, half + Feather, _edge);
        }

        private void Along(VertexHelper vh, float side, float half, float soft, Color c)
        {
            var clear = c;
            clear.a = 0f;
            int i = vh.currentVertCount;
            for (int end = 0; end < 2; end++)
            {
                var at = At(end, side);
                float thin = end == 0 ? 1f : 0.5f;
                var full = c;
                if (end == 1) full.a *= 0.35f;
                vh.AddVert(at + new Vector2(-soft * thin, 0f), (Color32)clear, Solid);
                vh.AddVert(at + new Vector2(-half * thin, 0f), (Color32)full, Solid);
                vh.AddVert(at + new Vector2(half * thin, 0f), (Color32)full, Solid);
                vh.AddVert(at + new Vector2(soft * thin, 0f), (Color32)clear, Solid);
            }

            Stitch(vh, i);
        }

        /// <summary>A bar across the lane, on a dark edge.</summary>
        private void Bar(VertexHelper vh, float along, float width, Color c)
        {
            float thin = Mathf.Lerp(1f, 0.5f, along);
            var dark = Dark;
            dark.a *= c.a;
            Across(vh, along, width * 0.5f * thin + 1f, width * 0.5f * thin + 9f * thin, dark);
            Across(vh, along, width * 0.5f * thin, width * 0.5f * thin + Feather, c);
        }

        private void Across(VertexHelper vh, float along, float half, float soft, Color c)
        {
            var clear = c;
            clear.a = 0f;
            int i = vh.currentVertCount;
            for (int side = -1; side <= 1; side += 2)
            {
                var at = At(along, side);
                vh.AddVert(at + new Vector2(0f, -soft), (Color32)clear, Solid);
                vh.AddVert(at + new Vector2(0f, -half), (Color32)c, Solid);
                vh.AddVert(at + new Vector2(0f, half), (Color32)c, Solid);
                vh.AddVert(at + new Vector2(0f, soft), (Color32)clear, Solid);
            }

            Stitch(vh, i);
        }

        private static void Stitch(VertexHelper vh, int i)
        {
            for (int k = 0; k < 3; k++)
            {
                vh.AddTriangle(i + k, i + 4 + k, i + 5 + k);
                vh.AddTriangle(i + k, i + 5 + k, i + k + 1);
            }
        }
    }
}
