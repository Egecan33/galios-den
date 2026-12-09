using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A looping sketch of the input a lesson asks for, drawn beside its Codex
    /// entry: a ring closing on a tap, a fingertip sliding for a swipe, a ring
    /// filling for a hold, dots lighting for a trace. Read once in the fight,
    /// watched again here. Runs on unscaled time and needs no art beyond the kit.
    /// </summary>
    public sealed class GestureDemo : MonoBehaviour
    {
        public enum Kind
        {
            Pulse,
            Tap,
            DoubleTap,
            Swipe,
            Hold,
            Trace,
            Mash,
            Wiggle,
            Repeat,
        }

        private const float Size = 110f;
        private static readonly Vector2[] TracePath = { new Vector2(-34, -22), new Vector2(-12, 24), new Vector2(12, -22), new Vector2(34, 24) };

        private Kind _kind;
        private Image _ring, _fill, _finger, _trail;
        private readonly Image[] _dots = new Image[4];
        private Color _ink;
        private float _phase;

        public Kind Showing => _kind;

        /// <summary>The gesture a lesson's verb names ("TAP", "SWIPE", "HOLD"...).</summary>
        public static Kind For(string verb)
        {
            string v = (verb ?? string.Empty).ToUpperInvariant();
            if (v.Contains("TAP TAP")) return Kind.DoubleTap;
            if (v.Contains("HOLD") || v.Contains("HAUL")) return Kind.Hold;
            if (v.Contains("TRACE")) return Kind.Trace;
            if (v.Contains("MASH") || v.Contains("HAMMER")) return Kind.Mash;
            if (v.Contains("WIGGLE")) return Kind.Wiggle;
            if (v.Contains("REPEAT")) return Kind.Repeat;
            if (v.Contains("SWIPE") || v.Contains("SLASH") || v.Contains("DODGE") || v.Contains("FLICK") || v.Contains("DRAG") || v.Contains("STAGGER") || v.Contains("DEFLECT")) return Kind.Swipe;
            if (v.Contains("TAP") || v.Contains("SPOT") || v.Contains("CATCH") || v.Contains("DRINK") || v.Contains("FOCUS") || v.Contains("FOLLOW")) return Kind.Tap;
            return Kind.Pulse;
        }

        public static GestureDemo Create(UiContext ui, RectTransform parent, Vector2 anchor, Vector2 position, Kind kind, Color ink)
        {
            var rt = UiKit.Rect(parent, "Gesture", anchor, position, new Vector2(Size, Size));
            var demo = rt.gameObject.AddComponent<GestureDemo>();
            demo._kind = kind;
            demo._ink = ink;
            demo._phase = Random.value * 3f;
            var plate = ui.Chrome.Sprite(rt, "Plate", UiArt.Disc, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Size, Size), new Color(0.08f, 0.06f, 0.11f, 0.9f));
            plate.raycastTarget = false;
            demo._trail = demo.Piece(ui, rt, UiArt.Pill, new Vector2(70, 14), ink.WithAlpha(0f));
            for (int i = 0; i < demo._dots.Length; i++)
            {
                demo._dots[i] = demo.Piece(ui, rt, UiArt.Disc, new Vector2(14, 14), ink.WithAlpha(0f));
            }

            demo._ring = demo.Piece(ui, rt, UiArt.RingThick, new Vector2(70, 70), ink);
            demo._fill = demo.Piece(ui, rt, UiArt.RingThick, new Vector2(70, 70), ink);
            demo._fill.type = Image.Type.Filled;
            demo._fill.fillMethod = Image.FillMethod.Radial360;
            demo._fill.fillOrigin = (int)Image.Origin360.Top;
            demo._fill.fillAmount = 0f;
            demo._finger = demo.Piece(ui, rt, UiArt.Disc, new Vector2(26, 26), UiColors.Ivory);
            demo.Draw(0f);
            return demo;
        }

        private Image Piece(UiContext ui, RectTransform parent, Sprite sprite, Vector2 size, Color color)
        {
            var image = ui.Chrome.Sprite(parent, "Piece", sprite, new Vector2(0.5f, 0.5f), Vector2.zero, size, color);
            image.raycastTarget = false;
            return image;
        }

        private void Update() => Draw(Time.unscaledTime + _phase);

        /// <summary>
        /// Draws one telling frame of the gesture (the ring closing, the swipe halfway,
        /// the hold two thirds full) and stops: a still picture for a Codex tile that
        /// costs nothing per frame. <see cref="Play"/> starts it again.
        /// </summary>
        public void Freeze()
        {
            float time;
            switch (_kind)
            {
                case Kind.Tap: time = 0.77f; break;
                case Kind.DoubleTap: time = 0.75f; break;
                case Kind.Swipe: time = 0.65f; break;
                case Kind.Hold: time = 1.0f; break;
                case Kind.Trace: time = 1.08f; break;
                case Kind.Repeat: time = 1.44f; break;
                case Kind.Mash: time = 0.02f; break;
                case Kind.Wiggle: time = 0.08f; break;
                default: time = 0.65f; break;
            }

            Draw(time);
            enabled = false;
        }

        public void Play() => enabled = true;

        private void Draw(float time)
        {
            Reset();
            switch (_kind)
            {
                case Kind.Tap: Tap(time % 1.4f / 1.4f, 1); break;
                case Kind.DoubleTap: Tap(time % 1.6f / 1.6f, 2); break;
                case Kind.Swipe: Swipe(time % 1.3f / 1.3f); break;
                case Kind.Hold: Hold(time % 2.0f / 2.0f); break;
                case Kind.Trace: Trace(time % 1.8f / 1.8f, true); break;
                case Kind.Repeat: Trace(time % 2.4f / 2.4f, false); break;
                case Kind.Mash: Mash(time); break;
                case Kind.Wiggle: Wiggle(time); break;
                default: Pulse(time); break;
            }
        }

        private void Reset()
        {
            _ring.color = _ink.WithAlpha(0f);
            _fill.color = _ink.WithAlpha(0f);
            _trail.color = _ink.WithAlpha(0f);
            foreach (var dot in _dots) dot.color = _ink.WithAlpha(0f);
            _finger.color = UiColors.Ivory;
            _finger.rectTransform.anchoredPosition = Vector2.zero;
            _finger.rectTransform.localScale = Vector3.one;
            _ring.rectTransform.localScale = Vector3.one;
        }

        /// <summary>A gold ring closes on the fingertip; the tap lands as it meets.</summary>
        private void Tap(float t, int taps)
        {
            float close = taps == 1 ? 0.6f : 0.45f;
            float ring = Mathf.Clamp01(t / close);
            _ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 0.42f, ring);
            _ring.color = _ink.WithAlpha(ring < 1f ? 0.25f + ring * 0.75f : Mathf.Clamp01(1f - (t - close) * 4f));
            float press = 0f;
            for (int i = 0; i < taps; i++)
            {
                float at = close + i * 0.16f;
                if (t >= at && t < at + 0.1f) press = 1f;
            }

            _finger.rectTransform.localScale = Vector3.one * (press > 0f ? 0.75f : 1f);
            _finger.color = press > 0f ? UiColors.Gold : UiColors.Ivory;
        }

        /// <summary>The fingertip slides along a fading trail, left to right.</summary>
        private void Swipe(float t)
        {
            float move = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.15f) / 0.45f));
            _finger.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-34f, 34f, move), 0f);
            _finger.color = UiColors.Ivory.WithAlpha(t < 0.8f ? 1f : Mathf.Clamp01((1f - t) * 5f));
            _trail.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-34f, 34f, move) * 0.5f - 17f * (1f - move), 0f);
            _trail.rectTransform.sizeDelta = new Vector2(Mathf.Max(14f, 68f * move), 12f);
            _trail.color = _ink.WithAlpha(0.7f * (t < 0.8f ? move : Mathf.Clamp01((1f - t) * 5f)));
        }

        /// <summary>The fingertip stays down while a ring fills around it.</summary>
        private void Hold(float t)
        {
            float fill = Mathf.Clamp01((t - 0.1f) / 0.65f);
            _ring.color = _ink.WithAlpha(0.2f);
            _fill.color = fill >= 1f ? UiColors.Gold : _ink;
            _fill.fillAmount = t < 0.9f ? fill : 0f;
            _finger.rectTransform.localScale = Vector3.one * (t > 0.1f && t < 0.9f ? 0.8f : 1f);
        }

        /// <summary>The fingertip runs through the dots in order and each lights as it passes.</summary>
        private void Trace(float t, bool joined)
        {
            float along = Mathf.Clamp01((t - 0.1f) / 0.65f) * (TracePath.Length - 1);
            int reached = Mathf.FloorToInt(along);
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i].rectTransform.anchoredPosition = TracePath[i];
                bool lit = i <= reached && t < 0.9f;
                _dots[i].color = lit ? UiColors.Gold : _ink.WithAlpha(0.35f);
            }

            int a = Mathf.Min(reached, TracePath.Length - 2);
            Vector2 at = joined
                ? Vector2.Lerp(TracePath[a], TracePath[a + 1], Mathf.SmoothStep(0f, 1f, along - a))
                : TracePath[Mathf.Min(reached, TracePath.Length - 1)];
            _finger.rectTransform.anchoredPosition = at;
            _finger.rectTransform.localScale = Vector3.one * 0.8f;
            _finger.color = UiColors.Ivory.WithAlpha(t < 0.85f ? 1f : 0f);
        }

        /// <summary>Quick hard taps, six a second.</summary>
        private void Mash(float time)
        {
            float beat = time * 6f % 1f;
            bool down = beat < 0.35f;
            _finger.rectTransform.localScale = Vector3.one * (down ? 0.72f : 1f);
            _finger.color = down ? UiColors.Gold : UiColors.Ivory;
            _ring.rectTransform.localScale = Vector3.one * (0.5f + beat * 0.6f);
            _ring.color = _ink.WithAlpha(0.6f * (1f - beat));
        }

        /// <summary>The fingertip shakes side to side.</summary>
        private void Wiggle(float time)
        {
            _finger.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(time * 18f) * 22f, 0f);
            _trail.rectTransform.anchoredPosition = Vector2.zero;
            _trail.rectTransform.sizeDelta = new Vector2(60f, 12f);
            _trail.color = _ink.WithAlpha(0.3f);
        }

        /// <summary>A slow breath: a rule to read rather than a gesture to make.</summary>
        private void Pulse(float time)
        {
            float breath = 0.5f + 0.5f * Mathf.Sin(time * 2.4f);
            _ring.rectTransform.localScale = Vector3.one * (0.6f + breath * 0.2f);
            _ring.color = _ink.WithAlpha(0.35f + breath * 0.4f);
            _finger.color = _ink.WithAlpha(0.9f);
            _finger.rectTransform.localScale = Vector3.one * 0.7f;
        }
    }
}
