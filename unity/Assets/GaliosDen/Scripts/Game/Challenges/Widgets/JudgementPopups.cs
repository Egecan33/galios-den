using GaliosDen.Game.Art;
using GaliosDen.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>The look of a judgement word.</summary>
    public enum JudgementStyle
    {
        /// <summary>Gold lettering that pulses and throws sparks.</summary>
        Perfect,

        /// <summary>Pale gold: a parry.</summary>
        Parry,

        /// <summary>Teal: a dodge.</summary>
        Dodge,

        /// <summary>Ivory: a plain hit.</summary>
        Good,

        /// <summary>Red with a shake.</summary>
        Miss,

        /// <summary>Small ivory: FEINT!, SLIP, YOUR TURN.</summary>
        Info,

        /// <summary>Huge, with a chromatic slam: STAGGER, FINISHER.</summary>
        Slam,
    }

    /// <summary>
    /// The pooled judgement words: PERFECT, PARRY, DODGE, GOOD, MISS. Each
    /// pops with an overshoot, holds, then rides up and fades, on a soft smear
    /// of shade that keeps it readable over a lantern or pale stone. Only a
    /// Perfect and a Slam get gold letters, turning rays, a ring and sparks,
    /// so the best answer is told apart by shape and motion, not just colour.
    /// Animated on unscaled time, so hit-stop never freezes a word.
    /// </summary>
    public sealed class JudgementPopups : MonoBehaviour
    {
        private const int PoolSize = 8;
        private const int SparksPer = 6;
        private const float Gap = 12f;
        /// <summary>How far the pill may drift with its enemy while a word is up, in stage pixels.</summary>
        private const float PillDrift = 16f;

        private static Rect Grow(Rect rect, float by) => Rect.MinMaxRect(rect.xMin, rect.yMin - by, rect.xMax, rect.yMax + by);
        private const float MinRise = 24f;
        private const float CutSeconds = 0.12f;
        private const float EdgeMargin = 24f;
        private const float SubSize = 42f;
        private const float PopSeconds = 0.13f;
        private const float SlamSeconds = 0.11f;

        /// <summary>The share of its life a word stands still to be read before it lifts away.</summary>
        private const float HoldShare = 0.55f;

        /// <summary>Perfect stands over Parry and Dodge, those over a plain Good and a Miss; notes are small.</summary>
        private static float SizeOf(JudgementStyle style)
        {
            switch (style)
            {
                case JudgementStyle.Slam: return 132f;
                case JudgementStyle.Perfect: return 112f;
                case JudgementStyle.Parry:
                case JudgementStyle.Dodge: return 86f;
                case JudgementStyle.Info: return 56f;
                default: return 78f;
            }
        }

        private Entry[] _entries;
        private RowMark _row;
        private Entry _rowOf;
        private Entry _note;
        private RectTransform _stage;
        private ChallengeTheme _theme = new ChallengeTheme();
        private int _next;

        public bool ReducedMotion { get; set; }

        public static JudgementPopups Create(UiKit ui, RectTransform parent)
        {
            var root = Draw.Group(parent, "Judgements");
            var popups = root.gameObject.AddComponent<JudgementPopups>();
            popups._entries = new Entry[PoolSize];
            popups._stage = parent;
            for (int i = 0; i < PoolSize; i++) popups._entries[i] = new Entry(ui, root, i);
            popups._row = new RowMark(ui, root);
            return popups;
        }

        public void SetTheme(ChallengeTheme theme) => _theme = theme ?? new ChallengeTheme();

        /// <summary>The verb pill: a word that would cover it or its rule line is moved clear of it.</summary>
        public VerbPill KeepClearOf { get; set; }

        /// <summary>The hero's figure on the stage: a word that would land on it rises over the hero's head. Null when the hero is out of view.</summary>
        public Rect? KeepClearOfHero { get; set; }

        /// <summary>The last judgement word shown (PERFECT, GOOD, DODGED...), for tests.</summary>
        public string LastWord { get; private set; }

        /// <summary>The line under the last word (PERFECT under CRIT!), or null.</summary>
        public string LastSub { get; private set; }

        /// <summary>How many judgement words have been shown.</summary>
        public int Shown { get; private set; }

        /// <summary>The count of Perfects in a row on screen now (a broken one included), 0 when none shows.</summary>
        public int RowShown => _row.Count;

        /// <summary>The count on screen is one that has just broken.</summary>
        public bool RowBroken => _row.Broken;

        /// <param name="row">Perfects in a row to show beside the word, 0 for none.</param>
        /// <param name="rowBroke">This word ended that row: its count cracks and falls.</param>
        public void Show(JudgementStyle style, string main, string sub, Vector2 at, float scale = 1f, int row = 0, bool rowBroke = false)
        {
            LastWord = main;
            LastSub = sub;
            Shown++;
            var entry = _entries[_next];
            _next = (_next + 1) % _entries.Length;
            entry.Stop();
            if (entry == _note)
            {
                _note = null;
                NoteShown = null;
            }

            // The big slams own the screen's middle; the other words stay by what they judge.
            if (style == JudgementStyle.Slam) at.x = 0f;
            entry.Begin(style, main, sub, at, scale, _theme, ReducedMotion);
            if (row > 0)
            {
                entry.Beside = RowMark.Width * scale;
                _rowOf = entry;
                _row.Show(row, rowBroke, _theme, ReducedMotion);
            }
            else if (_rowOf == entry || style != JudgementStyle.Info)
            {
                // A new verdict without a run takes the last count down; a small note leaves it.
                _rowOf = null;
                _row.Hide();
            }

            Settle(entry);
            TickRow(0f);
        }

        private void TickRow(float dt)
        {
            if (_rowOf == null) return;
            _row.Tick(dt, _rowOf.BesideAt, _rowOf.Scale, _rowOf.Alpha);
            if (_row.Count == 0) _rowOf = null;
        }

        /// <summary>Where each word on screen sits, start to end of its rise (for the overlap checks).</summary>
        public int Active(Rect[] into)
        {
            int n = 0;
            for (int i = 0; i < _entries.Length && n < into.Length; i++)
            {
                if (!_entries[i].Showing) continue;
                into[n++] = _entries[i].Path;
            }

            return n;
        }

        /// <summary>
        /// The highest a word may reach (the foot of the enemy's name, bar and trait line), in stage units; null for no such line.
        /// Only a short screen ever comes near it.
        /// </summary>
        public System.Func<float> Ceiling { get; set; }

        /// <summary>
        /// Keeps a new word from landing on text: clear of the pill (judgement
        /// words just under it with a shorter rise, the big slams just over it),
        /// replacing the last word in the same spot (Twin Strike's second ring),
        /// and stacking small notes (FEINT!, YOUR TURN) under a word already up.
        /// </summary>
        private void Settle(Entry entry)
        {
            // A word anchored to an enemy near the side of the screen is pulled in so no letter leaves the stage.
            float half = _stage != null ? _stage.rect.width * 0.5f - EdgeMargin : 0f;
            if (half > 0f) entry.KeepInside(half);
            bool lifted = false;
            if (KeepClearOfHero.HasValue && entry.Path.Overlaps(KeepClearOfHero.Value))
            {
                entry.MoveTo(KeepClearOfHero.Value.yMax + Gap + entry.Below);
                lifted = true;
            }

            // A word lifted over the hero goes over the pill too, with room for the pill following its enemy,
            // unless that would put it on the enemy's name: then it stays right under the pill.
            float ceiling = Ceiling != null ? Ceiling() : float.MaxValue;
            if (lifted && KeepClearOf != null && KeepClearOf.TryGetBounds(out var over) && entry.Path.Overlaps(Grow(over, PillDrift)))
            {
                float above = over.yMax + Gap + PillDrift + entry.Below;
                if (above + entry.Above + MinRise <= ceiling) entry.MoveTo(above);
                else
                {
                    entry.Rise = MinRise;
                    entry.MoveTo(over.yMin - Gap - entry.Above - MinRise);
                }
            }
            else if (KeepClearOf != null && KeepClearOf.TryGetBounds(out var pill) && entry.Path.Overlaps(pill))
            {
                if (entry.Style == JudgementStyle.Slam)
                {
                    entry.MoveTo(pill.yMax + Gap + entry.Below);
                }
                else
                {
                    float room = pill.yMin - Gap - (entry.Start.y + entry.Above);
                    if (room >= MinRise) entry.Rise = Mathf.Min(entry.Rise, room);
                    else
                    {
                        entry.Rise = MinRise;
                        entry.MoveTo(pill.yMin - Gap - entry.Above - MinRise);
                    }
                }
            }

            float past = entry.Path.yMax - ceiling;
            if (past > 0f)
            {
                float rise = Mathf.Max(Mathf.Min(entry.Rise, MinRise), entry.Rise - past);
                past -= entry.Rise - rise;
                entry.Rise = rise;
                if (past > 0f) entry.MoveTo(entry.Start.y - past);
            }

            for (int i = 0; i < _entries.Length; i++)
            {
                var other = _entries[i];
                if (other == entry || !other.Showing || !entry.Path.Overlaps(other.Path)) continue;
                if (entry.Style == JudgementStyle.Info) entry.MoveTo(other.Path.yMin - Gap - entry.Above - entry.Rise);
                else other.FadeOut();
            }
        }

        /// <summary>A small note about the attack that is coming (TOO SOON): it stays through the start of the challenge.</summary>
        public void Note(string main, Vector2 at, float scale)
        {
            Show(JudgementStyle.Info, main, null, at, scale);
            _note = _entries[(_next + _entries.Length - 1) % _entries.Length];
            NoteShown = main;
        }

        /// <summary>The note on screen now, or null.</summary>
        public string NoteShown { get; private set; }

        /// <summary>A new challenge is starting: words left from the last one fade out quickly instead of lingering under its pill.</summary>
        public void FadeAll()
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                if (_entries[i] != _note) _entries[i].FadeOut();
            }
        }

        /// <summary>The pill has just come up: a note still on screen makes room for it.</summary>
        public void MakeRoom()
        {
            if (_note != null && _note.Showing) Settle(_note);
        }

        public void Clear()
        {
            for (int i = 0; i < _entries.Length; i++) _entries[i].Stop();
            _rowOf = null;
            _row.Hide();
            _note = null;
            NoteShown = null;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_note != null && !_note.Showing)
            {
                _note = null;
                NoteShown = null;
            }

            for (int i = 0; i < _entries.Length; i++) _entries[i].Tick(dt);
            TickRow(dt);
        }

        private sealed class Entry
        {
            private readonly RectTransform _root;
            private readonly Image _smear;
            private readonly Image _rays;
            private readonly Image _ring;
            private readonly TextMeshProUGUI _main;
            private readonly TextMeshProUGUI _ghostA;
            private readonly TextMeshProUGUI _ghostB;
            private readonly TextMeshProUGUI _sub;
            private readonly Image[] _sparks = new Image[SparksPer];
            private readonly Vector2[] _sparkVelocity = new Vector2[SparksPer];
            private JudgementStyle _style;
            private Vector2 _start;
            private float _age = -1f;
            private float _life;
            private float _scale;
            private bool _sparkle;
            private bool _reduced;
            private float _cut = -1f;
            private float _halfWidth;
            private float _wordHalf;
            private Color _burst;
            private float _burstSize;

            public JudgementStyle Style => _style;

            public bool Showing => _age >= 0f && _cut < 0f;

            public Vector2 Start => _start;

            /// <summary>How far the word rides up over its life.</summary>
            public float Rise { get; set; }

            /// <summary>Extent of the lettering above its centre, the pop's overshoot included.</summary>
            public float Above { get; private set; }

            /// <summary>Extent below its centre, the sub line included.</summary>
            public float Below { get; private set; }

            /// <summary>Room kept to the right of the word for the count of Perfects in a row; 0 without one.</summary>
            public float Beside { get; set; }

            /// <summary>Where that count stands now: level with the word, right of its widest letters.</summary>
            public Vector2 BesideAt => _root.anchoredPosition + new Vector2(_wordHalf * _root.localScale.x + Beside * 0.55f, 0f);

            /// <summary>The word's size and how clearly it shows, this frame.</summary>
            public float Scale => _root.localScale.x;

            public float Alpha => _age >= 0f ? _main.alpha : 0f;

            /// <summary>The box the word covers from where it pops to the top of its rise.</summary>
            public Rect Path => Rect.MinMaxRect(_start.x - _halfWidth, _start.y - Below, _start.x + _halfWidth + Beside, _start.y + Above + Rise);

            public void MoveTo(float y)
            {
                _start.y = y;
                _root.anchoredPosition = _start;
            }

            /// <summary>Slides the word sideways so its widest line stays within <paramref name="half"/> of the centre.</summary>
            public void KeepInside(float half)
            {
                // A word wider than the stage (ATURDIDO, PERFEKT at slam size) shrinks until it fits.
                float most = half - Beside * 0.5f;
                if (_halfWidth > most && _halfWidth > 0f)
                {
                    float k = most / _halfWidth;
                    _main.fontSize *= k;
                    _ghostA.fontSize = _main.fontSize;
                    _ghostB.fontSize = _main.fontSize;
                    _sub.fontSize *= k;
                    _sub.rectTransform.anchoredPosition *= k;
                    _halfWidth = most;
                    _wordHalf *= k;
                    Above *= k;
                    Below *= k;
                }

                float room = Mathf.Max(0f, half - _halfWidth);
                float x = Mathf.Clamp(_start.x, -room, room - Beside);
                if (x == _start.x) return;
                _start.x = x;
                _root.anchoredPosition = _start;
            }

            /// <summary>A newer word took this spot: fade out quickly.</summary>
            public void FadeOut()
            {
                if (_age >= 0f && _cut < 0f) _cut = CutSeconds;
            }

            public Entry(UiKit ui, RectTransform parent, int index)
            {
                _root = Draw.Group(parent, "Judgement " + index);
                _smear = Draw.Image(_root, "Smear", ChallengeSprites.Smear, Color.clear, Vector2.zero, new Vector2(560, 230));
                _rays = Draw.Image(_root, "Rays", ChallengeSprites.Rays, Color.clear, Vector2.zero, new Vector2(560, 560));
                _ring = Draw.Image(_root, "Ring", SpriteFactory.ThinRing, Color.clear, Vector2.zero, new Vector2(400, 400));
                _ghostA = Draw.Display(ui, _root, "GhostA", "", 96, Vector2.zero, new Vector2(900, 140));
                _ghostB = Draw.Display(ui, _root, "GhostB", "", 96, Vector2.zero, new Vector2(900, 140));
                _main = Draw.Display(ui, _root, "Word", "", 96, Vector2.zero, new Vector2(900, 140));
                _sub = Draw.Display(ui, _root, "Sub", "", SubSize, new Vector2(0, -74), new Vector2(700, 60));
                for (int i = 0; i < SparksPer; i++)
                {
                    _sparks[i] = Draw.Image(_root, "Spark", ChallengeSprites.Sparkle, Color.clear, Vector2.zero, new Vector2(34, 34));
                }

                _root.gameObject.SetActive(false);
            }

            public void Begin(JudgementStyle style, string main, string sub, Vector2 at, float scale, ChallengeTheme theme, bool reduced)
            {
                _style = style;
                _start = at;
                _scale = scale;
                _reduced = reduced;
                _age = 0f;
                _life = style == JudgementStyle.Slam ? 1.25f : style == JudgementStyle.Info ? 0.8f : 0.9f;
                _root.gameObject.SetActive(true);
                _root.SetAsLastSibling();
                _main.text = main;
                _sub.text = sub ?? string.Empty;
                _ghostA.text = style == JudgementStyle.Slam ? main : string.Empty;
                _ghostB.text = _ghostA.text;

                float size = SizeOf(style);
                _main.fontSize = size;
                _ghostA.fontSize = size;
                _ghostB.fontSize = size;
                _sub.fontSize = SubSize;
                _sub.rectTransform.anchoredPosition = new Vector2(0, -size * 0.72f);
                _cut = -1f;
                Rise = style == JudgementStyle.Slam ? 20f : 70f;
                float overshoot = 1.08f * scale;
                // Measured as shown: the translated word, not the English key.
                float width = TextPipe.Preferred(_main, main).x;
                if (!string.IsNullOrEmpty(sub)) width = Mathf.Max(width, TextPipe.Preferred(_sub, sub).x);
                _halfWidth = width * 0.5f * overshoot;
                _wordHalf = TextPipe.Preferred(_main, main).x * 0.5f;
                Beside = 0f;
                Above = size * 0.42f * overshoot;
                Below = (string.IsNullOrEmpty(sub) ? size * 0.42f : size * 0.72f + 24f) * overshoot;

                switch (style)
                {
                    case JudgementStyle.Perfect:
                    case JudgementStyle.Slam:
                        Draw.GoldFill(_main, theme);
                        break;
                    case JudgementStyle.Parry:
                        Draw.Fill(_main, Color.white, theme.Gold);
                        break;
                    case JudgementStyle.Dodge:
                        Draw.Fill(_main, Color.white, theme.Teal);
                        break;
                    case JudgementStyle.Miss:
                        Draw.Fill(_main, Color.Lerp(theme.Miss, Color.white, 0.35f), theme.Danger);
                        break;
                    default:
                        Draw.Fill(_main, Color.white, theme.Ivory);
                        break;
                }

                Draw.Plain(_sub, style == JudgementStyle.Perfect ? theme.GoldPale : theme.Ivory);
                Draw.Plain(_ghostA, theme.Pick(new Color(1f, 0.25f, 0.3f, 0.7f)));
                Draw.Plain(_ghostB, theme.Pick(new Color(0.3f, 0.9f, 1f, 0.7f)));
                bool big = style == JudgementStyle.Perfect || style == JudgementStyle.Slam;
                float lower = string.IsNullOrEmpty(sub) ? 0f : size * 0.36f;
                _smear.rectTransform.sizeDelta = new Vector2(width * 1.3f + 150f, (size + lower) * 2.1f);
                _smear.rectTransform.anchoredPosition = new Vector2(0f, -lower * 0.5f);
                _burst = theme.GoldPale;
                _burstSize = Mathf.Min(width * 0.9f + 220f, 900f);
                Draw.Show(_rays, big);
                Draw.Show(_ring, style == JudgementStyle.Perfect);
                _rays.rectTransform.sizeDelta = new Vector2(_burstSize, _burstSize);
                _ring.rectTransform.sizeDelta = new Vector2(_burstSize, _burstSize);

                _sparkle = !reduced && big;
                for (int i = 0; i < SparksPer; i++)
                {
                    float angle = (i / (float)SparksPer) * Mathf.PI * 2f + 0.4f;
                    float speed = 260f + 90f * ((i * 37) % 5);
                    _sparkVelocity[i] = new Vector2(Mathf.Cos(angle) * 1.4f, Mathf.Sin(angle)) * speed;
                    _sparks[i].color = _sparkle ? theme.GoldPale : Color.clear;
                    _sparks[i].rectTransform.anchoredPosition = Vector2.zero;
                }

                Tick(0f);
            }

            public void Stop()
            {
                _age = -1f;
                _cut = -1f;
                _root.gameObject.SetActive(false);
            }

            public void Tick(float dt)
            {
                if (_age < 0f) return;
                _age += dt;
                float k = _age / _life;
                float cut = 1f;
                if (_cut >= 0f)
                {
                    _cut -= dt;
                    if (_cut <= 0f) k = 1f;
                    cut = Mathf.Clamp01(_cut / CutSeconds);
                }

                if (k >= 1f)
                {
                    Stop();
                    return;
                }

                // The word lands at once: a quick pop past its size and back; a slam drops onto the screen instead.
                float scale;
                if (_style == JudgementStyle.Slam && !_reduced) scale = Mathf.Lerp(1.45f, 1f, Draw.EaseOutCubic(_age / SlamSeconds));
                else scale = Mathf.LerpUnclamped(_reduced ? 0.8f : 0.45f, 1f, Draw.EaseOutBack(_age / PopSeconds));
                if (!_reduced && (_style == JudgementStyle.Perfect || _style == JudgementStyle.Slam) && _age > PopSeconds)
                {
                    scale *= 1f + 0.05f * Mathf.Sin((_age - PopSeconds) * 18f) * Mathf.Exp(-(_age - PopSeconds) * 5f);
                }

                scale *= _scale;

                // It holds still to be read, then lifts away as it fades.
                float lift = k < HoldShare ? 0.22f * Draw.EaseOutCubic(k / HoldShare) : Mathf.Lerp(0.22f, 1f, Mathf.Pow((k - HoldShare) / (1f - HoldShare), 1.6f));
                var position = _start + Vector2.up * Rise * lift;
                if (!_reduced && _style == JudgementStyle.Miss && _age < 0.3f) position.x += Mathf.Sin(_age * 70f) * 12f * (1f - _age / 0.3f);
                _root.anchoredPosition = position;
                _root.localScale = new Vector3(scale, scale, 1f);

                float alpha = (k < 0.72f ? 1f : 1f - (k - 0.72f) / 0.28f) * cut;
                float arrive = _style == JudgementStyle.Slam ? Mathf.Clamp01(_age / 0.05f) : 1f;
                _main.alpha = alpha * arrive;
                _sub.alpha = alpha * Mathf.Clamp01((_age - 0.05f) / 0.08f);
                _smear.color = new Color(0.05f, 0.02f, 0.08f, (_style == JudgementStyle.Info ? 0.55f : 0.72f) * alpha * Mathf.Clamp01(_age / 0.08f));
                Burst(alpha);

                if (_style == JudgementStyle.Slam)
                {
                    // A brief chromatic split as the word lands.
                    float split = _reduced ? 0f : Mathf.Max(0f, 1f - _age / 0.3f) * 16f;
                    _ghostA.rectTransform.anchoredPosition = new Vector2(-split, 0);
                    _ghostB.rectTransform.anchoredPosition = new Vector2(split, 0);
                    _ghostA.alpha = alpha * Mathf.Clamp01(split / 6f);
                    _ghostB.alpha = alpha * Mathf.Clamp01(split / 6f);
                }

                if (_sparkle) Sparks();
            }

            /// <summary>The rays open behind the word and turn slowly; a Perfect also sends one ring out.</summary>
            private void Burst(float alpha)
            {
                if (_style != JudgementStyle.Perfect && _style != JudgementStyle.Slam) return;
                float open = Draw.EaseOutCubic(_age / 0.22f);
                float dim = 1f - Mathf.Clamp01((_age - 0.16f) / 0.5f);
                var ray = _burst;
                ray.a = (_style == JudgementStyle.Perfect ? 0.6f : 0.42f) * dim * alpha;
                _rays.color = ray;
                float s = Mathf.Lerp(0.5f, 1f, open);
                _rays.rectTransform.localScale = new Vector3(s, s * 0.62f, 1f);
                if (!_reduced) _rays.rectTransform.localEulerAngles = new Vector3(0f, 0f, _age * 26f);
                if (_style != JudgementStyle.Perfect) return;
                float go = Mathf.Clamp01(_age / 0.3f);
                ray.a = 0.7f * (1f - go) * (1f - go) * alpha;
                _ring.color = ray;
                s = Mathf.Lerp(0.3f, 1.05f, Draw.EaseOutCubic(go));
                _ring.rectTransform.localScale = new Vector3(s, s, 1f);
            }

            private void Sparks()
            {
                for (int i = 0; i < SparksPer; i++)
                {
                    var spark = _sparks[i];
                    float life = Mathf.Clamp01(_age / 0.55f);
                    spark.rectTransform.anchoredPosition = _sparkVelocity[i] * Draw.EaseOutCubic(life) * 0.45f;
                    float s = (1f - life) * (0.6f + 0.4f * Mathf.Sin(_age * 30f + i));
                    spark.rectTransform.localScale = new Vector3(s, s, 1f);
                    var c = spark.color;
                    c.a = 1f - life;
                    spark.color = c;
                }
            }
        }
    }
}
