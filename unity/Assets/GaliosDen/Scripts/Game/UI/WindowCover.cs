using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Stretches a picture that belongs to the window's edges (a vignette, a
    /// layer of embers) over the whole window, when its parent is a root kept
    /// in the interface's column by <see cref="SafeAreaFitter"/>. A plain dark
    /// sheet uses <see cref="SafeArea.BleedOut"/> instead: it may reach past
    /// the window, this may not. A compare each frame, no allocation.
    /// </summary>
    public sealed class WindowCover : MonoBehaviour
    {
        private RectTransform _rect;
        private RectTransform _parent;
        private RectTransform _window;
        private Vector2 _min = -Vector2.one;
        private Vector2 _max = -Vector2.one;
        private Vector2 _size;

        /// <summary>Lays <paramref name="layer"/>, a direct child of a fitted root, over the whole window from now on.</summary>
        public static RectTransform Over(RectTransform layer)
        {
            layer.gameObject.AddComponent<WindowCover>();
            return layer;
        }

        private void OnEnable() => Apply();

        private void LateUpdate() => Apply();

        private void Apply()
        {
            if (_rect == null)
            {
                _rect = (RectTransform)transform;
                _parent = _rect.parent as RectTransform;
            }

            if (_window == null)
            {
                var canvas = GetComponentInParent<Canvas>(true);
                if (canvas == null) return;
                _window = (RectTransform)canvas.rootCanvas.transform;
            }

            if (_parent == null || _parent.parent != _window) return;
            var size = _window.rect.size;
            var min = _parent.anchorMin;
            var max = _parent.anchorMax;
            if (size == _size && min == _min && max == _max) return;
            _size = size;
            _min = min;
            _max = max;
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.one;
            _rect.offsetMin = new Vector2(-min.x * size.x, -min.y * size.y);
            _rect.offsetMax = new Vector2((1f - max.x) * size.x, (1f - max.y) * size.y);
        }
    }

    /// <summary>
    /// Shades the sides of a window wider than 21:9, over the world and under
    /// every screen: the den is built to be seen that wide and no wider.
    /// Asleep (two compares a frame, nothing drawn) on every other shape.
    /// </summary>
    public sealed class SideShade : MonoBehaviour
    {
        /// <summary>The widest view of the world, width over height: 21:9 as monitors are sold (3440x1440 and 2560x1080 are both a little under it).</summary>
        public const float WidestWorld = 2.4f;

        /// <summary>How far, in canvas units, the dark fades in over the world's edge.</summary>
        private const float Feather = 420f;

        private static readonly Color Dark = new Color(0.035f, 0.022f, 0.055f, 1f);

        private RectTransform _window;
        private readonly RectTransform[] _solid = new RectTransform[2];
        private readonly RectTransform[] _soft = new RectTransform[2];
        private Vector2 _size;

        /// <summary>Canvas units shaded at each side now; 0 up to 21:9.</summary>
        public float Width { get; private set; }

        public static SideShade Create(Transform canvas)
        {
            var root = UiKit.Stretch(canvas, "SideShade");
            root.SetAsFirstSibling();
            var shade = root.gameObject.AddComponent<SideShade>();
            shade._window = (RectTransform)canvas;
            for (int i = 0; i < 2; i++)
            {
                var edge = new Vector2(i, 0.5f);
                shade._solid[i] = UiKit.Rect(root, "Solid", edge, Vector2.zero, Vector2.zero, edge);
                UiKit.Image(shade._solid[i], null, Dark);
                shade._soft[i] = UiKit.Rect(root, "Soft", edge, Vector2.zero, Vector2.zero);
                // The kit's fade runs up from its dark end: on its side it runs in from the window's edge.
                shade._soft[i].localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -90f : 90f);
                UiKit.Image(shade._soft[i], UiArt.Fade, Dark).preserveAspect = false;
            }

            shade.Apply();
            return shade;
        }

        private void LateUpdate() => Apply();

        private void Apply()
        {
            var size = _window.rect.size;
            if (size == _size) return;
            _size = size;
            Width = Mathf.Max(0f, (size.x - size.y * WidestWorld) * 0.5f);
            for (int i = 0; i < 2; i++)
            {
                bool on = Width > 0.5f;
                _solid[i].gameObject.SetActive(on);
                _soft[i].gameObject.SetActive(on);
                if (!on) continue;
                float inward = i == 0 ? 1f : -1f;
                _solid[i].sizeDelta = new Vector2(Width, size.y);
                _soft[i].sizeDelta = new Vector2(size.y, Feather);
                _soft[i].anchoredPosition = new Vector2(inward * (Width + Feather * 0.5f), 0f);
            }
        }
    }
}
