using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>The motion language's curves: out-back for things that appear, in for things that leave.</summary>
    public enum Ease : byte
    {
        Linear,
        OutCubic,
        InCubic,
        InOutCubic,
        OutQuint,
        OutBack,
        OutBackSoft,
        InBack,
        OutElastic,
        Bump,
    }

    public static class Eases
    {
        public static float Apply(Ease ease, float x)
        {
            x = x < 0f ? 0f : x > 1f ? 1f : x;
            switch (ease)
            {
                case Ease.OutCubic:
                {
                    float u = 1f - x;
                    return 1f - u * u * u;
                }
                case Ease.InCubic:
                    return x * x * x;
                case Ease.InOutCubic:
                {
                    if (x < 0.5f) return 4f * x * x * x;
                    float u = -2f * x + 2f;
                    return 1f - u * u * u * 0.5f;
                }
                case Ease.OutQuint:
                {
                    float u = 1f - x;
                    return 1f - u * u * u * u * u;
                }
                case Ease.OutBack:
                    return Back(x, 1.70158f);
                case Ease.OutBackSoft:
                    return Back(x, 0.9f);
                case Ease.InBack:
                {
                    const float c1 = 1.70158f;
                    const float c3 = c1 + 1f;
                    return c3 * x * x * x - c1 * x * x;
                }
                case Ease.OutElastic:
                {
                    if (x <= 0f || x >= 1f) return x;
                    const float c4 = 2f * Mathf.PI / 3f;
                    return Mathf.Pow(2f, -10f * x) * Mathf.Sin((x * 10f - 0.75f) * c4) + 1f;
                }
                case Ease.Bump:
                    // 0 -> 1 -> 0: a there-and-back for punches.
                    return Mathf.Sin(x * Mathf.PI);
                default:
                    return x;
            }
        }

        private static float Back(float x, float c1)
        {
            float c3 = c1 + 1f;
            float u = x - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }

    /// <summary>
    /// A critically-tunable spring on one float, substepped so it stays stable
    /// at any frame rate. Used for anything that follows a finger or settles
    /// after a press. A value type: no allocation, no driver.
    /// </summary>
    public struct Spring
    {
        public float Value;
        public float Velocity;
        public float Target;

        public Spring(float value)
        {
            Value = value;
            Target = value;
            Velocity = 0f;
        }

        public bool Settled => Mathf.Abs(Value - Target) < 0.0005f && Mathf.Abs(Velocity) < 0.005f;

        /// <param name="stiffness">Pull towards the target, e.g. 400.</param>
        /// <param name="damping">Drag, e.g. 22 (about critical for 400 is 40; less bounces).</param>
        public void Step(float dt, float stiffness = 420f, float damping = 24f)
        {
            if (dt <= 0f) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.004f), 1, 16);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                float force = (Target - Value) * stiffness - Velocity * damping;
                Velocity += force * h;
                Value += Velocity * h;
            }
        }

        public void Snap(float value)
        {
            Value = value;
            Target = value;
            Velocity = 0f;
        }
    }

    /// <summary>
    /// The one tween driver every screen uses. Tweens live in a fixed array of
    /// structs and are applied in place: starting one allocates nothing and
    /// nothing runs per frame when the array is empty. Unscaled time, so pause
    /// and hit-stop never freeze a menu. Starting a tween on a target and
    /// channel that already has one replaces it, so taps can interrupt.
    /// </summary>
    public sealed class Motion : MonoBehaviour
    {
        private enum Channel : byte
        {
            Scale,
            ScaleXY,
            Position,
            Alpha,
            Color,
            Rotation,
            Fill,
            Width,
        }

        private struct Tween
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Graphic Graphic;
            public Channel Channel;
            public Ease Ease;
            public Vector4 From;
            public Vector4 To;
            public float Delay;
            public float Duration;
            public float Time;
            public bool Deactivate;
        }

        private const int Capacity = 768;
        private static Motion _driver;
        private readonly Tween[] _tweens = new Tween[Capacity];
        private int _count;

        /// <summary>Reduced motion: moves and big scales snap, fades and small pops stay.</summary>
        public static bool Reduced { get; set; }

        public static int Active => _driver != null ? _driver._count : 0;

        private static Motion Driver
        {
            get
            {
                if (_driver == null)
                {
                    var go = new GameObject("Motion");
                    _driver = go.AddComponent<Motion>();
                }

                return _driver;
            }
        }

        // ---------- Public verbs ----------

        public static void Scale(RectTransform rt, float from, float to, float seconds, Ease ease = Ease.OutBack, float delay = 0f)
        {
            if (rt == null) return;
            Add(new Tween { Rect = rt, Channel = Channel.Scale, Ease = ease, From = new Vector4(from, 0), To = new Vector4(to, 0), Delay = delay, Duration = seconds });
        }

        public static void ScaleTo(RectTransform rt, float to, float seconds, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            if (rt == null) return;
            Scale(rt, rt.localScale.x, to, seconds, ease, delay);
        }

        public static void ScaleXY(RectTransform rt, Vector2 from, Vector2 to, float seconds, Ease ease = Ease.OutBack, float delay = 0f)
        {
            if (rt == null) return;
            Add(new Tween { Rect = rt, Channel = Channel.ScaleXY, Ease = ease, From = from, To = to, Delay = delay, Duration = seconds });
        }

        /// <summary>A quick there-and-back scale: the last digit landing, a coin arriving.</summary>
        public static void Punch(RectTransform rt, float amount = 0.12f, float seconds = 0.22f)
        {
            if (rt == null) return;
            Add(new Tween { Rect = rt, Channel = Channel.Scale, Ease = Ease.Bump, From = new Vector4(1f, 0), To = new Vector4(1f + amount, 0), Duration = seconds });
        }

        public static void Move(RectTransform rt, Vector2 from, Vector2 to, float seconds, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            if (rt == null) return;
            if (Reduced) from = Vector2.Lerp(from, to, 0.8f);
            Add(new Tween { Rect = rt, Channel = Channel.Position, Ease = ease, From = from, To = to, Delay = delay, Duration = seconds });
        }

        public static void MoveTo(RectTransform rt, Vector2 to, float seconds, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            if (rt == null) return;
            Move(rt, rt.anchoredPosition, to, seconds, ease, delay);
        }

        /// <summary>A sideways shake for locked things: "not yet".</summary>
        public static void Shake(RectTransform rt, float pixels = 14f, float seconds = 0.36f)
        {
            if (rt == null) return;
            var at = rt.anchoredPosition;
            if (Reduced) pixels *= 0.35f;
            Add(new Tween { Rect = rt, Channel = Channel.Position, Ease = Ease.OutElastic, From = at + new Vector2(pixels, 0), To = at, Duration = seconds });
        }

        public static void Fade(CanvasGroup group, float from, float to, float seconds, Ease ease = Ease.OutCubic, float delay = 0f, bool deactivate = false)
        {
            if (group == null) return;
            Add(new Tween { Group = group, Channel = Channel.Alpha, Ease = ease, From = new Vector4(from, 0), To = new Vector4(to, 0), Delay = delay, Duration = seconds, Deactivate = deactivate });
        }

        public static void FadeTo(CanvasGroup group, float to, float seconds, Ease ease = Ease.OutCubic, float delay = 0f, bool deactivate = false)
        {
            if (group == null) return;
            Fade(group, group.alpha, to, seconds, ease, delay, deactivate);
        }

        public static void Tint(Graphic graphic, Color from, Color to, float seconds, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            if (graphic == null) return;
            Add(new Tween { Graphic = graphic, Channel = Channel.Color, Ease = ease, From = from, To = to, Delay = delay, Duration = seconds });
        }

        public static void TintTo(Graphic graphic, Color to, float seconds, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            if (graphic == null) return;
            Tint(graphic, graphic.color, to, seconds, ease, delay);
        }

        public static void Rotate(RectTransform rt, float fromDegrees, float toDegrees, float seconds, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            if (rt == null) return;
            Add(new Tween { Rect = rt, Channel = Channel.Rotation, Ease = ease, From = new Vector4(fromDegrees, 0), To = new Vector4(toDegrees, 0), Delay = delay, Duration = seconds });
        }

        public static void Fill(Image image, float from, float to, float seconds, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            if (image == null) return;
            Add(new Tween { Graphic = image, Channel = Channel.Fill, Ease = ease, From = new Vector4(from, 0), To = new Vector4(to, 0), Delay = delay, Duration = seconds });
        }

        public static void Width(RectTransform rt, float from, float to, float seconds, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            if (rt == null) return;
            Add(new Tween { Rect = rt, Channel = Channel.Width, Ease = ease, From = new Vector4(from, 0), To = new Vector4(to, 0), Delay = delay, Duration = seconds });
        }

        /// <summary>The standard entrance: fade in and pop from 92% with a slight overshoot.</summary>
        public static void PopIn(RectTransform rt, CanvasGroup group, float delay = 0f, float seconds = 0.22f, float fromScale = 0.92f)
        {
            Scale(rt, fromScale, 1f, seconds, Ease.OutBack, delay);
            Fade(group, 0f, 1f, seconds * 0.8f, Ease.OutCubic, delay);
        }

        /// <summary>Cancels everything running on these targets (any of them may be null).</summary>
        public static void Kill(Object target)
        {
            if (_driver == null || target == null) return;
            var d = _driver;
            for (int i = d._count - 1; i >= 0; i--)
            {
                ref var t = ref d._tweens[i];
                if (t.Rect == target || t.Group == target || t.Graphic == target) d.RemoveAt(i);
            }
        }

        // ---------- Engine ----------

        private static void Add(Tween tween)
        {
            var d = Driver;
            if (tween.Duration <= 0f) tween.Duration = 0.0001f;
            for (int i = 0; i < d._count; i++)
            {
                ref var t = ref d._tweens[i];
                if (t.Channel == tween.Channel && t.Rect == tween.Rect && t.Group == tween.Group && t.Graphic == tween.Graphic)
                {
                    t = tween;
                    Apply(ref t, 0f);
                    return;
                }
            }

            if (d._count >= Capacity)
            {
                // Full: finish the oldest so the newest always plays.
                ref var oldest = ref d._tweens[0];
                Apply(ref oldest, 1f);
                d.RemoveAt(0);
            }

            d._tweens[d._count] = tween;
            Apply(ref d._tweens[d._count], 0f);
            d._count++;
        }

        private void RemoveAt(int i)
        {
            _count--;
            _tweens[i] = _tweens[_count];
            _tweens[_count] = default;
        }

        private void Update()
        {
            float dt = UnityEngine.Time.unscaledDeltaTime;
            for (int i = _count - 1; i >= 0; i--)
            {
                ref var t = ref _tweens[i];
                if (t.Rect == null && t.Group == null && t.Graphic == null)
                {
                    RemoveAt(i);
                    continue;
                }

                if (t.Delay > 0f)
                {
                    t.Delay -= dt;
                    if (t.Delay > 0f) continue;
                    dt = -t.Delay; // spend the remainder
                }

                t.Time += dt;
                float k = t.Time / t.Duration;
                if (k >= 1f)
                {
                    Apply(ref t, 1f);
                    if (t.Deactivate && t.Group != null) t.Group.gameObject.SetActive(false);
                    RemoveAt(i);
                }
                else
                {
                    Apply(ref t, k);
                }

                dt = UnityEngine.Time.unscaledDeltaTime;
            }
        }

        private static void Apply(ref Tween t, float k)
        {
            float e = Eases.Apply(t.Ease, k);
            switch (t.Channel)
            {
                case Channel.Scale:
                {
                    if (t.Rect == null) return;
                    float s = Mathf.LerpUnclamped(t.From.x, t.To.x, e);
                    t.Rect.localScale = new Vector3(s, s, 1f);
                    break;
                }
                case Channel.ScaleXY:
                    if (t.Rect == null) return;
                    t.Rect.localScale = new Vector3(Mathf.LerpUnclamped(t.From.x, t.To.x, e), Mathf.LerpUnclamped(t.From.y, t.To.y, e), 1f);
                    break;
                case Channel.Position:
                    if (t.Rect == null) return;
                    t.Rect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(t.From.x, t.To.x, e), Mathf.LerpUnclamped(t.From.y, t.To.y, e));
                    break;
                case Channel.Alpha:
                    if (t.Group == null) return;
                    t.Group.alpha = Mathf.Clamp01(Mathf.LerpUnclamped(t.From.x, t.To.x, e));
                    break;
                case Channel.Color:
                    if (t.Graphic == null) return;
                    t.Graphic.color = Vector4.LerpUnclamped(t.From, t.To, e);
                    break;
                case Channel.Rotation:
                    if (t.Rect == null) return;
                    t.Rect.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpUnclamped(t.From.x, t.To.x, e));
                    break;
                case Channel.Fill:
                {
                    var image = t.Graphic as Image;
                    if (image == null) return;
                    image.fillAmount = Mathf.Clamp01(Mathf.LerpUnclamped(t.From.x, t.To.x, e));
                    break;
                }
                case Channel.Width:
                {
                    if (t.Rect == null) return;
                    var size = t.Rect.sizeDelta;
                    size.x = Mathf.LerpUnclamped(t.From.x, t.To.x, e);
                    t.Rect.sizeDelta = size;
                    break;
                }
            }
        }
    }
}
