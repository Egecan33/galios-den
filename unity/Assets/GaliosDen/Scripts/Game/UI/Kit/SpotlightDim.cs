using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Darkens the whole screen but for one round, soft-edged hole. The dark
    /// reaches far past the screen's edges, so the glass under a notch is
    /// covered too. Without a hole it is a plain dark sheet.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SpotlightDim : MaskableGraphic
    {
        private const int Sides = 72;
        private const float Reach = 6000f;

        private Vector2 _centre;
        private float _radius;
        private float _feather;

        /// <summary>The clear circle's radius; 0 when all is dark.</summary>
        public float Radius => _radius;

        /// <summary>Opens the hole at <paramref name="centre"/> (local units); it is clear up to <paramref name="radius"/> and fully dark <paramref name="feather"/> further out.</summary>
        public void Open(Vector2 centre, float radius, float feather)
        {
            _centre = centre;
            _radius = Mathf.Max(0f, radius);
            _feather = Mathf.Max(0.5f, feather);
            SetVerticesDirty();
        }

        /// <summary>All dark.</summary>
        public void Close()
        {
            _radius = 0f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color32 dark = color;
            if (_radius <= 0f)
            {
                vh.AddVert(new Vector3(-Reach, -Reach), dark, Vector4.zero);
                vh.AddVert(new Vector3(-Reach, Reach), dark, Vector4.zero);
                vh.AddVert(new Vector3(Reach, Reach), dark, Vector4.zero);
                vh.AddVert(new Vector3(Reach, -Reach), dark, Vector4.zero);
                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(0, 2, 3);
                return;
            }

            var clear = dark;
            clear.a = 0;
            for (int i = 0; i <= Sides; i++)
            {
                float angle = i * Mathf.PI * 2f / Sides;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(_centre + way * _radius, clear, Vector4.zero);
                vh.AddVert(_centre + way * (_radius + _feather), dark, Vector4.zero);
                vh.AddVert(_centre + way * Reach, dark, Vector4.zero);
                if (i == 0) continue;
                int now = i * 3, last = now - 3;
                for (int band = 0; band < 2; band++)
                {
                    vh.AddTriangle(last + band, last + band + 1, now + band + 1);
                    vh.AddTriangle(last + band, now + band + 1, now + band);
                }
            }
        }
    }
}
