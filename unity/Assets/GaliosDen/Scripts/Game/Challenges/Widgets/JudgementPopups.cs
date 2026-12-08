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
    /// pops with an overshoot, rides up and fades; the big moments get gold
    /// lettering, a warm glow plate behind the letters and a few sparks.
    /// Animated on unscaled time, so hit-stop never freezes a word.
    /// </summary>
    public sealed class JudgementPopups : MonoBehaviour
    {
        private const int PoolSize = 8;
        private const int SparksPer = 6;

        private Entry[] _entries;
        private ChallengeTheme _theme = new ChallengeTheme();
        private int _next;

        public bool ReducedMotion { get; set; }

        public static JudgementPopups Create(UiKit ui, RectTransform parent)
        {
            var root = Draw.Group(parent, "Judgements");
            var popups = root.gameObject.AddComponent<JudgementPopups>();
            popups._entries = new Entry[PoolSize];
            for (int i = 0; i < PoolSize; i++) popups._entries[i] = new Entry(ui, root, i);
            return popups;
        }

        public void SetTheme(ChallengeTheme theme) => _theme = theme ?? new ChallengeTheme();

        public void Show(JudgementStyle style, string main, string sub, Vector2 at, float scale = 1f)
        {
            var entry = _entries[_next];
            _next = (_next + 1) % _entries.Length;
            entry.Begin(style, main, sub, at, scale, _theme, ReducedMotion);
        }

        public void Clear()
        {
            for (int i = 0; i < _entries.Length; i++) _entries[i].Stop();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _entries.Length; i++) _entries[i].Tick(dt);
        }

        private sealed class Entry
        {
            private readonly RectTransform _root;
            private readonly Image _glow;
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

            public Entry(UiKit ui, RectTransform parent, int index)
            {
                _root = Draw.Group(parent, "Judgement " + index);
                _glow = Draw.Image(_root, "Glow", ChallengeSprites.SoftDot, Color.clear, new Vector2(0, -4), new Vector2(560, 230));
                _ghostA = Draw.Display(ui, _root, "GhostA", "", 96, Vector2.zero, new Vector2(900, 140));
                _ghostB = Draw.Display(ui, _root, "GhostB", "", 96, Vector2.zero, new Vector2(900, 140));
                _main = Draw.Display(ui, _root, "Word", "", 96, Vector2.zero, new Vector2(900, 140));
                _sub = Draw.Display(ui, _root, "Sub", "", 40, new Vector2(0, -74), new Vector2(700, 60));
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

                float size = style == JudgementStyle.Slam ? 132f : style == JudgementStyle.Info ? 58f : style == JudgementStyle.Perfect ? 100f : 84f;
                _main.fontSize = size;
                _ghostA.fontSize = size;
                _ghostB.fontSize = size;
                _sub.rectTransform.anchoredPosition = new Vector2(0, -size * 0.72f);

                Color glow;
                switch (style)
                {
                    case JudgementStyle.Perfect:
                    case JudgementStyle.Slam:
                        Draw.GoldFill(_main, theme);
                        glow = theme.Amber;
                        break;
                    case JudgementStyle.Parry:
                        Draw.Fill(_main, Color.white, theme.Gold);
                        glow = theme.Gold;
                        break;
                    case JudgementStyle.Dodge:
                        Draw.Fill(_main, Color.white, theme.Teal);
                        glow = theme.Teal;
                        break;
                    case JudgementStyle.Miss:
                        Draw.Fill(_main, theme.Miss, theme.Danger);
                        glow = theme.Danger;
                        break;
                    default:
                        Draw.Fill(_main, Color.white, theme.Ivory);
                        glow = theme.Ivory;
                        break;
                }

                Draw.Plain(_sub, theme.Ivory);
                Draw.Plain(_ghostA, theme.Pick(new Color(1f, 0.25f, 0.3f, 0.7f)));
                Draw.Plain(_ghostB, theme.Pick(new Color(0.3f, 0.9f, 1f, 0.7f)));
                glow.a = style == JudgementStyle.Info ? 0.18f : 0.38f;
                _glow.color = glow;
                _glow.rectTransform.sizeDelta = new Vector2(Mathf.Max(360f, main.Length * size * 0.62f + 160f), size * 2.3f);

                _sparkle = !reduced && (style == JudgementStyle.Perfect || style == JudgementStyle.Slam);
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
                _root.gameObject.SetActive(false);
            }

            public void Tick(float dt)
            {
                if (_age < 0f) return;
                _age += dt;
                float k = _age / _life;
                if (k >= 1f)
                {
                    Stop();
                    return;
                }

                float pop = _age < 0.18f ? Draw.EaseOutBack(_age / 0.18f) : 1f;
                float scale = Mathf.LerpUnclamped(0.35f, 1f, pop) * _scale;
                if (!_reduced && (_style == JudgementStyle.Perfect || _style == JudgementStyle.Slam) && _age > 0.18f)
                {
                    scale *= 1f + 0.05f * Mathf.Sin((_age - 0.18f) * 18f) * Mathf.Exp(-(_age - 0.18f) * 4f);
                }

                float rise = _style == JudgementStyle.Slam ? 20f : 70f;
                var position = _start + Vector2.up * rise * Draw.EaseOutCubic(k);
                if (!_reduced && _style == JudgementStyle.Miss && _age < 0.3f) position.x += Mathf.Sin(_age * 70f) * 12f * (1f - _age / 0.3f);
                _root.anchoredPosition = position;
                _root.localScale = new Vector3(scale, scale, 1f);

                float alpha = k < 0.72f ? 1f : 1f - (k - 0.72f) / 0.28f;
                _main.alpha = alpha;
                _sub.alpha = alpha;
                var glow = _glow.color;
                glow.a = Mathf.Min(glow.a, 0.38f * alpha);
                _glow.color = glow;

                if (_style == JudgementStyle.Slam)
                {
                    // A brief chromatic split as the word lands.
                    float split = _reduced ? 0f : Mathf.Max(0f, 1f - _age / 0.35f) * 14f;
                    _ghostA.rectTransform.anchoredPosition = new Vector2(-split, 0);
                    _ghostB.rectTransform.anchoredPosition = new Vector2(split, 0);
                    _ghostA.alpha = alpha * Mathf.Clamp01(split / 6f);
                    _ghostB.alpha = alpha * Mathf.Clamp01(split / 6f);
                }

                if (!_sparkle) return;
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
