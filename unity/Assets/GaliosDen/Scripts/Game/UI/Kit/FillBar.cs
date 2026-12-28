using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A carved bar: dark track, a pale "ghost" that lags behind on damage so
    /// the loss reads, and a gradient fill that springs to its value. No
    /// allocations per update.
    /// </summary>
    public sealed class FillBar : MonoBehaviour
    {
        private RectTransform _fill;
        private RectTransform _ghost;
        private Image _fillImage;
        private Image _ghostImage;
        private Image _tip;
        private float _width;
        private Spring _value = new Spring(1f);
        private Spring _trail = new Spring(1f);
        private float _trailHold;
        private Color _color;

        public float Value => _value.Target;

        public Color FillColor
        {
            get => _color;
            set
            {
                _color = value;
                _fillImage.color = value;
            }
        }

        public static FillBar Create(Chrome chrome, Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, size);
            var bar = rt.gameObject.AddComponent<FillBar>();
            bar._width = size.x;
            float ppu = 64f / size.y;

            // A tight black edge, a little heavier under the bar, cuts it out of whatever is behind.
            var shadow = chrome.Sprite(rt, "Shadow", UiArt.Pill, new Vector2(0.5f, 0.5f), new Vector2(0, -2), size + new Vector2(8, 10), new Color(0, 0, 0, 0.62f), true);
            shadow.pixelsPerUnitMultiplier = ppu;
            var track = chrome.Sprite(rt, "Track", UiArt.Pill, new Vector2(0.5f, 0.5f), Vector2.zero, size, new Color(0.06f, 0.04f, 0.09f, 0.92f), true);
            track.pixelsPerUnitMultiplier = ppu;

            bar._ghostImage = chrome.Sprite(rt, "Ghost", UiArt.Pill, new Vector2(0, 0.5f), new Vector2(0, 0), size, new Color(1f, 0.93f, 0.8f, 0.75f), true);
            bar._ghostImage.pixelsPerUnitMultiplier = ppu;
            bar._ghost = bar._ghostImage.rectTransform;
            bar._ghost.pivot = new Vector2(0, 0.5f);

            bar._fillImage = chrome.Sprite(rt, "Fill", UiArt.Pill, new Vector2(0, 0.5f), new Vector2(0, 0), size, color, true);
            bar._fillImage.pixelsPerUnitMultiplier = ppu;
            bar._fill = bar._fillImage.rectTransform;
            bar._fill.pivot = new Vector2(0, 0.5f);
            bar._fillImage.gameObject.AddComponent<VerticalGradient>().Set(Color.white, new Color(0.6f, 0.6f, 0.6f, 1f));
            bar._color = color;

            // Glass over the upper half of the colour, and a bright end that says exactly where it stops.
            var gloss = chrome.Sprite(bar._fill, "Gloss", UiArt.Pill, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.2f), true);
            gloss.pixelsPerUnitMultiplier = ppu * 2.6f;
            gloss.rectTransform.anchorMin = new Vector2(0f, 0.54f);
            gloss.rectTransform.anchorMax = new Vector2(1f, 0.88f);
            gloss.rectTransform.offsetMin = new Vector2(size.y * 0.26f, 0f);
            gloss.rectTransform.offsetMax = new Vector2(-size.y * 0.26f, 0f);
            bar._tip = chrome.Sprite(bar._fill, "Tip", UiArt.Pill, new Vector2(1f, 0.5f), new Vector2(-size.y * 0.24f, 0f), new Vector2(size.y * 0.16f, size.y * 0.56f), new Color(1f, 1f, 1f, 0.6f), true);
            bar._tip.pixelsPerUnitMultiplier = 64f / (size.y * 0.16f);

            // Quarter marks along the foot of a wide bar.
            for (int i = 1; i < 4 && size.x > 300f; i++)
            {
                chrome.Sprite(rt, "Mark", UiArt.FillSmall, new Vector2(0f, 0f), new Vector2(size.x * i * 0.25f, size.y * 0.24f), new Vector2(3f, size.y * 0.34f), new Color(0f, 0f, 0f, 0.4f));
            }

            var shine = chrome.Sprite(rt, "Shine", UiArt.Highlight, new Vector2(0.5f, 1f), new Vector2(0, -3), new Vector2(size.x - 24, 3), new Color(1, 1, 1, 0.22f));
            _ = shine;
            var trim = chrome.Sprite(rt, "Trim", UiArt.TrimPill, new Vector2(0.5f, 0.5f), Vector2.zero, size, UiColors.Gold.WithAlpha(0.78f), true);
            trim.pixelsPerUnitMultiplier = ppu;
            Chrome.LitFromAbove(trim);
            bar.Apply();
            return bar;
        }

        public void Set(float fraction, bool instant = false)
        {
            fraction = Mathf.Clamp01(fraction);
            if (instant)
            {
                _value.Snap(fraction);
                _trail.Snap(fraction);
                Apply();
                return;
            }

            if (fraction < _value.Target) _trailHold = 0.35f;
            else _trail.Snap(Mathf.Max(_trail.Value, fraction));
            _value.Target = fraction;
            _trail.Target = fraction;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool moving = false;
            if (!_value.Settled)
            {
                _value.Step(dt, 380f, 30f);
                moving = true;
            }

            if (_trailHold > 0f) _trailHold -= dt;
            else if (!_trail.Settled)
            {
                _trail.Step(dt, 120f, 22f);
                moving = true;
            }

            if (moving) Apply();
        }

        private void Apply()
        {
            float h = _fill.sizeDelta.y;
            float v = Mathf.Clamp01(_value.Value);
            float g = Mathf.Clamp01(Mathf.Max(_trail.Value, v));
            _fill.sizeDelta = new Vector2(Mathf.Max(v > 0.001f ? h : 0f, _width * v), h);
            _fillImage.enabled = v > 0.001f;
            // No tip on a full bar (the rim is there) or on one too short to hold it.
            _tip.enabled = v < 0.995f && _width * v > h * 1.4f;
            _ghost.sizeDelta = new Vector2(Mathf.Max(g > 0.001f ? h : 0f, _width * g), h);
            _ghostImage.enabled = g - v > 0.002f;
        }
    }
}
