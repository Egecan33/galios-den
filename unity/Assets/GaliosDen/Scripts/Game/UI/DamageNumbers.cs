using TMPro;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The damage an enemy takes, in lanes beside it (unity/DESIGN.md, "Combat
    /// juice"): a new number always pops on the lowest lane and pushes the older
    /// ones up, smaller and fainter, so no two print on the same spot however
    /// fast they come. Size says weight. The slashes of a stagger wait for the
    /// finisher: its number draws them in and rolls up to what the row did.
    /// Labels are pooled; nothing is allocated while they move.
    /// </summary>
    public sealed class DamageNumbers : MonoBehaviour
    {
        private const int Pool = 10;

        /// <summary>No digit comes closer than this to the screen's edge.</summary>
        private const float EdgeMargin = 24f;
        private const float LaneGap = 4f;
        private const float Life = 0.95f;
        private const float TotalLife = 1.35f;
        private const float PopSeconds = 0.14f;

        /// <summary>The finisher's own number is read for this long before the others run into it.</summary>
        private const float GatherAfter = 0.24f;
        private const float GatherSeconds = 0.26f;

        /// <summary>Each lane up is drawn this much smaller, down to <see cref="Smallest"/>.</summary>
        private const float LaneShrink = 0.86f;
        private const float Smallest = 0.55f;

        private sealed class Number
        {
            public TextMeshProUGUI Label;
            public Vector2 At;
            public Vector2 Size;
            public float Age;
            public float Life;
            public float Lane;
            public float Y;
            public float Drift;
            public int Order;
            public bool Live;
            public bool InRow;
            public bool Gathering;
        }

        private readonly Number[] _numbers = new Number[Pool];
        private readonly Number[] _sorted = new Number[Pool];
        private TypeKit _type;
        private PopupLayer _layer;
        private RectTransform _root;
        private TextMeshProUGUI _caption;
        private float _captionHalf;
        private Number _total;
        private int _order;
        private int _row;
        private int _rowBlows;
        private int _from;
        private int _to;
        private int _rolled;

        public bool ReducedMotion { get; set; }

        /// <summary>What the last finisher summed its row to; 0 when it had nothing to add (tests read it).</summary>
        public int LastTotal { get; private set; }

        internal static DamageNumbers Create(TypeKit type, PopupLayer layer, RectTransform root)
        {
            var numbers = layer.gameObject.AddComponent<DamageNumbers>();
            numbers._type = type;
            numbers._layer = layer;
            numbers._root = root;
            return numbers;
        }

        /// <summary>
        /// How large a blow prints: a side effect small, a slash plain, a crit larger, a finisher or an opened weak
        /// spot largest, and all of them a little more for a large bite out of the enemy's health.
        /// </summary>
        public static float SizeOf(int amount, int maxHp, bool heroBlow, bool critical, bool finisher)
        {
            float size = finisher ? 104f : critical ? 86f : heroBlow ? 64f : 54f;
            float share = maxHp > 0 ? Mathf.Clamp01(amount / (maxHp * 0.25f)) : 0f;
            return size + 16f * share;
        }

        /// <summary>A stagger begins: its slashes are counted for the finisher.</summary>
        public void BeginRow()
        {
            _row = 0;
            _rowBlows = 0;
            LastTotal = 0;
        }

        /// <param name="inRow">One of a stagger's slashes: the finisher adds it up.</param>
        public void Show(string text, int amount, Vector3 world, Color color, float size, bool inRow = false)
        {
            var n = Add(text, world, color, size, Life);
            n.InRow = inRow;
            if (!inRow) return;
            _row += amount;
            _rowBlows++;
        }

        /// <summary>The finisher of a stagger: its own number first, then the row's sum.</summary>
        public void Finish(string text, int amount, Vector3 world, Color color, float size)
        {
            var n = Add(text, world, color, size, _rowBlows > 0 ? TotalLife : Life);
            if (_rowBlows == 0) return;
            _total = n;
            _from = amount;
            _to = _row + amount;
            _rolled = amount;
            LastTotal = _to;
            _row = 0;
            _rowBlows = 0;
            // The digits of the sum may be wider than the finisher's own: the lane is measured for them.
            Measure(n, _to.ToString());
        }

        public void Clear()
        {
            for (int i = 0; i < Pool; i++) if (_numbers[i] != null) Drop(_numbers[i]);
            BeginRow();
        }

        /// <summary>The boxes of the numbers on screen, newest first, from the bottom left; returns how many (the tests hold them apart).</summary>
        public int Active(Rect[] into)
        {
            int n = Sort();
            int count = Mathf.Min(n, into.Length);
            for (int i = 0; i < count; i++)
            {
                var number = _sorted[i];
                var size = number.Size * number.Lane;
                into[i] = new Rect(number.Label.rectTransform.anchoredPosition - size * 0.5f, size);
            }

            return count;
        }

        private Number Add(string text, Vector3 world, Color color, float size, float life)
        {
            var n = Free();
            n.Label.gameObject.SetActive(true);
            n.Label.fontSize = size;
            n.Label.color = color;
            n.Label.alpha = 1f;
            n.Label.text = text;
            n.At = _layer.WorldToCanvas(world);
            n.Age = 0f;
            n.Life = life;
            n.Lane = 1f;
            n.Drift = ReducedMotion ? 24f : 64f;
            n.Order = ++_order;
            n.Live = true;
            n.InRow = false;
            n.Gathering = false;
            Measure(n, text);
            n.Y = n.At.y;
            n.Label.rectTransform.localScale = new Vector3(0.4f, 0.4f, 1f);
            Place(n);
            return n;
        }

        private Number Free()
        {
            Number oldest = null;
            for (int i = 0; i < Pool; i++)
            {
                var n = _numbers[i];
                if (n == null)
                {
                    n = _numbers[i] = new Number { Label = _type.Text(_root, "Damage", "", TextStyle.Number, Vector2.zero, Vector2.zero, new Vector2(700, 160)) };
                    n.Label.transform.SetAsFirstSibling(); // under the banners, as every floating word
                    n.Label.textWrappingMode = TextWrappingModes.NoWrap;
                    _type.Outlined(n.Label);
                    return n;
                }

                if (!n.Live) return n;
                if (oldest == null || n.Order < oldest.Order) oldest = n;
            }

            Drop(oldest);
            return oldest;
        }

        private void Drop(Number n)
        {
            if (n == _total)
            {
                _total = null;
                if (_caption != null) _caption.gameObject.SetActive(false);
            }

            n.Live = false;
            n.Label.gameObject.SetActive(false);
        }

        private void Measure(Number n, string text)
        {
            float room = _root.rect.width - 2f * EdgeMargin;
            var size = TextPipe.Preferred(n.Label, text);
            if (room > 0f && size.x > room)
            {
                n.Label.fontSize *= room / size.x;
                size *= room / size.x;
            }

            // The font's line is taller than its capitals: the lanes are set by the digits.
            n.Size = new Vector2(size.x, n.Label.fontSize * 0.86f);
        }

        private void Place(Number n)
        {
            var screen = _root.rect.size;
            float half = n.Size.x * 0.5f * n.Lane + EdgeMargin;
            float x = screen.x > 2f * half ? Mathf.Clamp(n.At.x, half, screen.x - half) : screen.x * 0.5f;
            n.Label.rectTransform.anchoredPosition = new Vector2(x, n.Y);
        }

        /// <summary>The live numbers in <see cref="_sorted"/>, newest first.</summary>
        private int Sort()
        {
            int count = 0;
            for (int i = 0; i < Pool; i++)
            {
                var n = _numbers[i];
                if (n == null || !n.Live) continue;
                int at = count++;
                while (at > 0 && _sorted[at - 1].Order < n.Order)
                {
                    _sorted[at] = _sorted[at - 1];
                    at--;
                }

                _sorted[at] = n;
            }

            return count;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            int count = Sort();
            if (count == 0) return;
            float gather = _total != null ? Mathf.Clamp01((_total.Age - GatherAfter) / GatherSeconds) : 0f;
            float floor = float.MinValue;
            float lane = 1f;
            for (int i = 0; i < count; i++)
            {
                var n = _sorted[i];
                n.Age += dt;
                if (n.InRow && _total != null && gather > 0f && !n.Gathering)
                {
                    n.Gathering = true;
                    n.Life = Mathf.Max(n.Life, n.Age + GatherSeconds);
                }

                if (n.Age >= n.Life || (n.Gathering && gather >= 1f))
                {
                    Drop(n);
                    continue;
                }

                float k = n.Age / n.Life;
                float drift = n.At.y + n.Drift * Eases.Apply(Ease.OutCubic, k);
                n.Lane = Mathf.MoveTowards(n.Lane, lane, dt * 4f);
                float tall = n.Size.y * n.Lane;
                float wanted = Mathf.Max(drift, floor + tall * 0.5f);
                // Pushed up quickly but not in one jump, and never left on the lane of the number that pushed it.
                n.Y = Mathf.Max(floor + tall * 0.5f - tall * 0.35f * Mathf.Clamp01(1f - _sorted[0].Age / PopSeconds), Mathf.MoveTowards(n.Y, wanted, dt * 1400f));
                float scale = n.Lane;
                if (n.Age < PopSeconds) scale *= Mathf.LerpUnclamped(0.4f, 1f, Eases.Apply(Ease.OutBack, n.Age / PopSeconds));
                float alpha = Mathf.Clamp01((1f - k) / 0.3f) * (i == 0 || n == _total ? 1f : 0.85f);
                Place(n);
                if (n.Gathering)
                {
                    float into = Eases.Apply(Ease.InCubic, gather);
                    n.Label.rectTransform.anchoredPosition = Vector2.Lerp(n.Label.rectTransform.anchoredPosition, _total.Label.rectTransform.anchoredPosition, into);
                    scale *= 1f - 0.5f * into;
                    alpha *= 1f - into * into;
                }

                n.Label.rectTransform.localScale = new Vector3(scale, scale, 1f);
                n.Label.alpha = alpha;
                floor = n.Y + tall * 0.5f + LaneGap;
                lane = Mathf.Max(Smallest, lane * LaneShrink);
            }

            if (_total != null) RollUp(gather);
        }

        /// <summary>The finisher's number climbs to the row's sum, swelling a little as the slashes arrive.</summary>
        private void RollUp(float gather)
        {
            if (gather <= 0f) return;
            int now = Mathf.RoundToInt(Mathf.Lerp(_from, _to, gather));
            if (now != _rolled)
            {
                _rolled = now;
                _total.Label.SetText("{0}", now);
            }

            float swell = ReducedMotion ? 1f : 1f + 0.14f * Mathf.Sin(gather * Mathf.PI);
            _total.Label.rectTransform.localScale *= swell;
            if (_caption == null)
            {
                _caption = _type.Text(_root, "Total", "TOTAL", TextStyle.Number, Vector2.zero, Vector2.zero, new Vector2(400, 60));
                _caption.transform.SetAsFirstSibling();
                _caption.textWrappingMode = TextWrappingModes.NoWrap;
                _caption.fontSize = 34f;
                _type.Outlined(_caption);
                _caption.gameObject.SetActive(false);
            }

            if (!_caption.gameObject.activeSelf)
            {
                _caption.gameObject.SetActive(true);
                _captionHalf = TextPipe.Preferred(_caption, _caption.text).x * 0.5f + EdgeMargin;
            }

            _caption.color = _total.Label.color;
            _caption.alpha = _total.Label.alpha * gather;
            var at = _total.Label.rectTransform.anchoredPosition;
            _caption.rectTransform.anchoredPosition = new Vector2(Mathf.Min(at.x, _root.rect.width - _captionHalf), at.y - _total.Size.y * 0.5f - 22f);
        }

        private void OnDisable() => Clear();
    }
}
