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

            // Each attack and room has a sketch of its own (Codex coverage rule); these are the ones
            // the plain gestures above could not tell apart.

            /// <summary>Heavy: a red ring the fingertip slips out from under.</summary>
            Heavy,

            /// <summary>Feint: a ring that breaks before it closes, then a quick true one.</summary>
            Feint,

            /// <summary>Shadow: a ring that fades out halfway; the tap lands on the beat.</summary>
            Shadow,

            /// <summary>Sweep: an arrow points the way and the fingertip swipes with it.</summary>
            Sweep,

            /// <summary>Volley: three lanes, two light up, the fingertip drags into the dark one.</summary>
            Volley,

            /// <summary>Bomb: the fingertip presses on the bomb and flicks it up.</summary>
            Bomb,

            /// <summary>Weak spot: a small glowing spot off-centre, tapped before it closes.</summary>
            WeakSpot,

            /// <summary>Catch: a running dot, caught by a tap where it goes.</summary>
            Catch,
        }

        /// <summary>The sketch of an enemy attack: one of its own for each of the fourteen.</summary>
        public static Kind ForPattern(GaliosDen.Core.Combat.Patterns.PatternId pattern)
        {
            switch (pattern)
            {
                case GaliosDen.Core.Combat.Patterns.PatternId.Strike: return Kind.Tap;
                case GaliosDen.Core.Combat.Patterns.PatternId.Heavy: return Kind.Heavy;
                case GaliosDen.Core.Combat.Patterns.PatternId.Feint: return Kind.Feint;
                case GaliosDen.Core.Combat.Patterns.PatternId.Shadow: return Kind.Shadow;
                case GaliosDen.Core.Combat.Patterns.PatternId.Twin: return Kind.DoubleTap;
                case GaliosDen.Core.Combat.Patterns.PatternId.Charge: return Kind.Hold;
                case GaliosDen.Core.Combat.Patterns.PatternId.Sweep: return Kind.Sweep;
                case GaliosDen.Core.Combat.Patterns.PatternId.Flurry: return Kind.Mash;
                case GaliosDen.Core.Combat.Patterns.PatternId.Grapple: return Kind.Wiggle;
                case GaliosDen.Core.Combat.Patterns.PatternId.Sigil: return Kind.Trace;
                case GaliosDen.Core.Combat.Patterns.PatternId.Chant: return Kind.Repeat;
                case GaliosDen.Core.Combat.Patterns.PatternId.Volley: return Kind.Volley;
                case GaliosDen.Core.Combat.Patterns.PatternId.Bomb: return Kind.Bomb;
                case GaliosDen.Core.Combat.Patterns.PatternId.WeakSpot: return Kind.WeakSpot;
                default: return Kind.Pulse;
            }
        }

        /// <summary>The sketch of an event room without a moving picture of its game (<see cref="RoomDemo"/> draws the others).</summary>
        public static Kind ForRoom(GaliosDen.Core.Minigames.MinigameId room)
        {
            switch (room)
            {
                case GaliosDen.Core.Minigames.MinigameId.RatChase: return Kind.Catch;
                default: return For(GaliosDen.Core.Minigames.MinigameCatalog.Info(room).Verb);
            }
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
                case Kind.Heavy: time = 0.7f; break;
                case Kind.Feint: time = 0.35f; break;
                case Kind.Shadow: time = 0.45f; break;
                case Kind.Sweep: time = 0.7f; break;
                case Kind.Volley: time = 0.75f; break;
                case Kind.Bomb: time = 0.62f; break;
                case Kind.WeakSpot: time = 0.55f; break;
                case Kind.Catch: time = 0.5f; break;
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
                case Kind.Heavy: Heavy(time % 1.4f / 1.4f); break;
                case Kind.Feint: Feint(time % 1.8f / 1.8f); break;
                case Kind.Shadow: Shadow(time % 1.6f / 1.6f); break;
                case Kind.Sweep: Sweep(time % 1.4f / 1.4f); break;
                case Kind.Volley: Volley(time % 1.6f / 1.6f); break;
                case Kind.Bomb: Bomb(time % 1.4f / 1.4f); break;
                case Kind.WeakSpot: WeakSpot(time % 1.4f / 1.4f); break;
                case Kind.Catch: Catch(time % 1.6f / 1.6f); break;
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
            _ring.rectTransform.anchoredPosition = Vector2.zero;
            _trail.rectTransform.localEulerAngles = Vector3.zero;
            foreach (var dot in _dots) dot.rectTransform.localScale = Vector3.one;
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

        /// <summary>A red ring closes; the fingertip slides out from under it instead of tapping.</summary>
        private void Heavy(float t)
        {
            float ring = Mathf.Clamp01(t / 0.6f);
            _ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 0.42f, ring);
            _ring.color = UiColors.Danger.WithAlpha(ring < 1f ? 0.35f + ring * 0.65f : Mathf.Clamp01(1f - (t - 0.6f) * 4f));
            float move = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.45f) / 0.25f));
            _finger.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(0f, 38f, move), Mathf.Lerp(0f, -10f, move));
            _trail.rectTransform.anchoredPosition = new Vector2(19f * move, -5f * move);
            _trail.rectTransform.sizeDelta = new Vector2(Mathf.Max(14f, 40f * move), 12f);
            _trail.color = _ink.WithAlpha(0.6f * move * Mathf.Clamp01((1f - t) * 4f));
        }

        /// <summary>The first ring cracks into dots before it closes; a quick second ring takes the tap.</summary>
        private void Feint(float t)
        {
            if (t < 0.4f)
            {
                float ring = t / 0.4f;
                _ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 0.8f, ring);
                _ring.color = _ink.WithAlpha(ring < 0.8f ? 0.8f : (1f - ring) * 4f);
                if (ring >= 0.8f)
                {
                    for (int i = 0; i < _dots.Length; i++)
                    {
                        float a = i * Mathf.PI * 0.5f + 0.6f;
                        _dots[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (34f + (ring - 0.8f) * 120f);
                        _dots[i].color = _ink.WithAlpha((1f - ring) * 4f);
                    }
                }

                _finger.color = UiColors.Ivory.WithAlpha(0.55f);
                return;
            }

            Tap((t - 0.4f) / 0.6f, 1);
        }

        /// <summary>The ring fades out halfway; the tap still lands where it would have closed.</summary>
        private void Shadow(float t)
        {
            float ring = Mathf.Clamp01(t / 0.6f);
            _ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 0.42f, ring);
            _ring.color = _ink.WithAlpha(ring < 0.45f ? 0.9f : Mathf.Clamp01(0.9f - (ring - 0.45f) * 5f));
            bool press = t >= 0.6f && t < 0.7f;
            _finger.rectTransform.localScale = Vector3.one * (press ? 0.75f : 1f);
            _finger.color = press ? UiColors.Gold : UiColors.Ivory;
            // The drum's beat, a small mark under the finger.
            _dots[0].rectTransform.anchoredPosition = new Vector2(0f, -38f);
            _dots[0].color = UiColors.Gold.WithAlpha(press ? 1f : 0.25f);
        }

        /// <summary>An arrow points down and left; the fingertip swipes along it.</summary>
        private void Sweep(float t)
        {
            for (int i = 0; i < 3; i++)
            {
                _dots[i].rectTransform.anchoredPosition = new Vector2(24f - i * 22f, 24f - i * 22f);
                _dots[i].color = _ink.WithAlpha(0.3f + 0.6f * Mathf.Clamp01(1f - Mathf.Abs(t * 3f - i)));
            }

            float move = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.35f) / 0.35f));
            _finger.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(28f, 28f), new Vector2(-30f, -30f), move);
            _finger.color = UiColors.Ivory.WithAlpha(t < 0.85f ? 1f : 0f);
        }

        /// <summary>Three lanes: two glow where bolts will fall, the fingertip drags into the third.</summary>
        private void Volley(float t)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 32f;
                _dots[i].rectTransform.anchoredPosition = new Vector2(x, 26f);
                _dots[i].rectTransform.localScale = new Vector3(1.4f, 1.4f, 1f);
                _dots[i].color = i == 2 ? _ink.WithAlpha(0.15f) : UiColors.Danger.WithAlpha(0.35f + 0.5f * Mathf.Abs(Mathf.Sin(t * 12f)));
            }

            float move = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.2f) / 0.35f));
            _finger.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-32f, 32f, move), -18f);
            _trail.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-32f, 32f, move) * 0.5f - 16f * (1f - move), -18f);
            _trail.rectTransform.sizeDelta = new Vector2(Mathf.Max(14f, 64f * move), 10f);
            _trail.color = _ink.WithAlpha(0.5f * move);
        }

        /// <summary>A bomb drops onto the fingertip, which flicks it back up and away.</summary>
        private void Bomb(float t)
        {
            float fall = Mathf.Clamp01(t / 0.45f);
            float back = Mathf.Clamp01((t - 0.5f) / 0.3f);
            var at = t < 0.5f ? new Vector2(0f, Mathf.Lerp(40f, 0f, fall)) : new Vector2(0f, Mathf.Lerp(0f, 48f, back));
            _dots[0].rectTransform.anchoredPosition = at;
            _dots[0].rectTransform.localScale = Vector3.one * 2f;
            _dots[0].color = UiColors.Danger.WithAlpha(t < 0.85f ? 1f : 0f);
            _finger.rectTransform.anchoredPosition = new Vector2(0f, t < 0.5f ? -6f : Mathf.Lerp(-6f, 24f, back));
            _finger.rectTransform.localScale = Vector3.one * (t >= 0.42f && t < 0.55f ? 0.75f : 1f);
            _trail.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
            _trail.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            _trail.rectTransform.sizeDelta = new Vector2(Mathf.Max(14f, 40f * back), 10f);
            _trail.color = _ink.WithAlpha(0.6f * back * (t < 0.85f ? 1f : 0f));
        }

        /// <summary>A small glowing spot off-centre, closing; the tap lands on it before it does.</summary>
        private void WeakSpot(float t)
        {
            var spot = new Vector2(18f, 16f);
            float shrink = Mathf.Clamp01(t / 0.7f);
            _ring.rectTransform.anchoredPosition = spot;
            _ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 0.3f, shrink);
            _ring.color = UiColors.Gold.WithAlpha(0.5f + 0.5f * Mathf.Sin(t * 20f));
            _dots[0].rectTransform.anchoredPosition = spot;
            _dots[0].color = UiColors.Gold;
            bool press = t >= 0.5f && t < 0.62f;
            _finger.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(-24f, -24f), spot, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.5f)));
            _finger.rectTransform.localScale = Vector3.one * (press ? 0.7f : 0.9f);
            _finger.color = press ? UiColors.Gold : UiColors.Ivory;
        }

        /// <summary>A dot runs round the plate; the fingertip waits ahead of it and taps as it arrives.</summary>
        private void Catch(float t)
        {
            float a = Mathf.Lerp(-2.4f, 0.4f, Mathf.Clamp01(t / 0.55f));
            var runner = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 32f;
            _dots[0].rectTransform.anchoredPosition = runner;
            _dots[0].rectTransform.localScale = Vector3.one * 1.3f;
            bool caught = t >= 0.55f;
            _dots[0].color = caught ? UiColors.Gold : _ink;
            var wait = new Vector2(Mathf.Cos(0.4f), Mathf.Sin(0.4f)) * 32f;
            _finger.rectTransform.anchoredPosition = wait;
            _finger.rectTransform.localScale = Vector3.one * (caught && t < 0.68f ? 0.75f : 1f);
            _finger.color = UiColors.Ivory.WithAlpha(t < 0.9f ? 1f : 0f);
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
