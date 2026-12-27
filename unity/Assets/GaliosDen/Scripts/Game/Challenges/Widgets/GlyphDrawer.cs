using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// A glyph to trace, shared by the Sigil attack and the Rune Door: its
    /// dots where the rules judge them (action space), the reach of each dot,
    /// a dashed guide in order, numbers, the gold path through the dots
    /// already reached, and a glowing ink trail under the finger. Built once;
    /// <see cref="Show"/> lays out a new glyph without allocating.
    /// </summary>
    public sealed class GlyphDrawer
    {
        public const int MaxDots = 8;

        private readonly RectTransform _root;
        private readonly LineGraphic _guide;
        private readonly LineGraphic _path;
        private readonly LineGraphic _ink;
        private readonly LineGraphic _inkGlow;
        private readonly ArcGraphic[] _reach = new ArcGraphic[MaxDots];
        private readonly Image[] _dots = new Image[MaxDots];
        private readonly TextMeshProUGUI[] _numbers = new TextMeshProUGUI[MaxDots];
        private readonly float[] _pop = new float[MaxDots];
        private readonly Vector2[] _points = new Vector2[MaxDots];

        /// <summary>
        /// The dot that shows each dot: itself, or an earlier dot at the same place (the Triangle ends where it
        /// starts). One mark is drawn there, numbered with every dot it stands for ("1·4"), so a later dot is never
        /// drawn over an earlier one and hides its number.
        /// </summary>
        private readonly int[] _lead = new int[MaxDots];
        private readonly RingBursts _bursts;
        private ChallengeTheme _theme = new ChallengeTheme();
        private PerceptionState _sense = new PerceptionState();
        private int _count;
        private int _reached;
        private float _reachRadius;
        private float _inkFade = -1f;
        private float _age;
        private Vector2 _lastInk;

        public GlyphDrawer(UiKit ui, Transform parent, string name)
        {
            _root = Draw.Group(parent, name);
            _guide = Draw.Line(_root, "Guide", 6f, Color.white, MaxDots);
            _guide.Dash = 18f;
            _guide.Gap = 14f;
            for (int i = 0; i < MaxDots; i++)
            {
                _reach[i] = Draw.Arc(_root, "Reach" + i, 60f, 3f, Color.white);
                _reach[i].InnerAlpha = 0.2f;
                _reach[i].Halo = 4f;
            }

            _path = Draw.Line(_root, "Path", 12f, Color.white, MaxDots);
            _inkGlow = Draw.Line(_root, "InkGlow", 34f, Color.white, 128);
            _ink = Draw.Line(_root, "Ink", 13f, Color.white, 128);
            _inkGlow.TailAlpha = 0.1f;
            _ink.TailAlpha = 0.35f;
            _ink.Halo = 6f;
            _path.Halo = 5f;
            for (int i = 0; i < MaxDots; i++)
            {
                _dots[i] = Draw.Image(_root, "Dot" + i, ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(62f, 62f));
                _numbers[i] = Draw.Text(ui, _dots[i].rectTransform, "N", (i + 1).ToString(), 34f, ChallengeTheme.Obsidian, Vector2.zero, new Vector2(62f, 62f), 0f);
                _numbers[i].fontStyle = FontStyles.Bold;
                _numbers[i].alignment = TextAlignmentOptions.Center;
            }

            _bursts = new RingBursts(_root, "Burst", 4);
        }

        /// <summary>The ink the finger leaves.</summary>
        public Color InkColor => _theme.Teal;

        public RectTransform Root => _root;

        /// <summary>Two dots closer than this on the stage share one mark (a dot is 62 across).</summary>
        public const float SharedMark = 40f;

        /// <summary>The dot that draws dot <paramref name="i"/>'s mark (tests read it).</summary>
        public int LeadOf(int i) => _lead[i];

        /// <summary>The mark of dot <paramref name="i"/> and its number label (tests read them).</summary>
        public Image DotImage(int i) => _dots[i];

        public TextMeshProUGUI Number(int i) => _numbers[i];

        /// <summary>Dots of the glyph on show.</summary>
        public int Count => _count;

        /// <summary>Lays out <paramref name="glyph"/>; <paramref name="hitRadius"/> is in action units, as the rules use it.</summary>
        public void Show(Glyph glyph, double hitRadius, ChallengeTheme theme, PerceptionState sense)
        {
            _theme = theme ?? new ChallengeTheme();
            _sense = sense ?? new PerceptionState();
            _count = Mathf.Min(MaxDots, glyph.Dots.Count);
            _reached = 0;
            _age = 0f;
            _reachRadius = ActionSpace.Radius(hitRadius);
            _guide.Clear();
            _path.Clear();
            ClearInk();
            _bursts.Clear();
            _root.gameObject.SetActive(true);
            _guide.color = ChallengeTheme.Fade(_theme.Ivory, 0.42f);
            _path.color = _theme.Gold;
            _ink.color = _theme.Teal;
            _inkGlow.color = ChallengeTheme.Fade(_theme.Teal, 0.28f);
            for (int i = 0; i < MaxDots; i++)
            {
                bool used = i < _count;
                Draw.Show(_dots[i], used);
                Draw.Show(_reach[i], used);
                if (!used) continue;
                var at = ActionSpace.ToStage(glyph.Dots[i]);
                _points[i] = at;
                _guide.Add(at);
                _dots[i].rectTransform.anchoredPosition = at;
                _dots[i].rectTransform.localScale = Vector3.one;
                _dots[i].color = _theme.Ivory;
                _numbers[i].color = ChallengeTheme.Obsidian;
                _lead[i] = i;
                for (int j = 0; j < i; j++)
                {
                    if (_lead[j] == j && (_points[j] - at).sqrMagnitude < SharedMark * SharedMark)
                    {
                        _lead[i] = j;
                        break;
                    }
                }
                _reach[i].rectTransform.anchoredPosition = at;
                _reach[i].Radius = _reachRadius;
                _reach[i].Thickness = 3f;
                _reach[i].color = ChallengeTheme.Fade(_theme.Ivory, 0.3f);
                _pop[i] = -1f;
            }

            for (int i = 0; i < _count; i++)
            {
                bool lead = _lead[i] == i;
                Draw.Show(_dots[i], lead);
                Draw.Show(_reach[i], lead);
                if (!lead) continue;
                string label = (i + 1).ToString();
                for (int j = i + 1; j < _count; j++)
                {
                    if (_lead[j] == i) label += "\u00B7" + (j + 1);
                }

                _numbers[i].text = label;
                _numbers[i].fontSize = label.Length > 1 ? 24f : 34f;
            }
        }

        /// <summary>
        /// Draws the trace this frame. <paramref name="finger"/> is the tracing
        /// finger on the stage, or null when it is up; <paramref name="alpha"/>
        /// fades the whole glyph (a hidden or finished rune).
        /// </summary>
        public void Tick(float dt, int dotsReached, Vector2? finger, float alpha)
        {
            _age += dt;
            _bursts.Tick(dt);
            if (dotsReached < _reached) Restart();
            while (_reached < dotsReached && _reached < _count)
            {
                _path.Add(_points[_reached]);
                _pop[_reached] = 0f;
                _bursts.Fire(_points[_reached], 20f, _reachRadius * 0.9f, ChallengeTheme.Fade(_theme.Gold, 0.85f), 0.28f, 6f);
                _reached++;
            }

            for (int i = 0; i < _count; i++)
            {
                if (_lead[i] != i) continue;
                // A shared mark is done when every dot it stands for is, and next when any of them is.
                bool done = true;
                bool next = false;
                for (int j = i; j < _count; j++)
                {
                    if (_lead[j] != i) continue;
                    done &= j < _reached;
                    next |= j == _reached;
                    if (j != i && _pop[j] >= 0f)
                    {
                        // A hidden dot reached: its shared mark pops.
                        _pop[i] = _pop[j];
                        _pop[j] = -1f;
                    }
                }

                if (next) done = false;
                float pulse = next ? 1f + 0.12f * Mathf.Sin(_age * 9f) : 1f;
                float pop = 1f;
                if (_pop[i] >= 0f)
                {
                    _pop[i] += dt;
                    pop = 1f + 0.45f * Mathf.Sin(Mathf.Clamp01(_pop[i] / 0.22f) * Mathf.PI);
                    if (_pop[i] > 0.22f) _pop[i] = -1f;
                }

                _dots[i].rectTransform.localScale = Vector3.one * (pulse * pop * (next ? 1.15f : 1f));
                Draw.Alpha(_dots[i], done ? _theme.Gold : next ? _theme.GoldPale : _theme.Ivory, alpha * (done || next ? 1f : 0.8f));
                Draw.Alpha(_reach[i], next ? _theme.GoldPale : _theme.Ivory, alpha * (next ? 0.55f : done ? 0.12f : 0.28f));
                _reach[i].Thickness = next ? 5f : 3f;
            }

            Draw.Alpha(_guide, _theme.Ivory, alpha * 0.42f);
            Draw.Alpha(_path, _theme.Gold, alpha);

            if (finger.HasValue)
            {
                _inkFade = -1f;
                var at = finger.Value;
                if (_sense.ShakyHands) at += new Vector2(Mathf.Sin(_age * 61f), Mathf.Cos(_age * 47f)) * 5f;
                if (_ink.Count == 0 || (at - _lastInk).sqrMagnitude > 36f)
                {
                    _ink.Add(at);
                    _inkGlow.Add(at);
                    _lastInk = at;
                }

                Draw.Alpha(_ink, _theme.Teal, alpha);
                Draw.Alpha(_inkGlow, _theme.Teal, alpha * 0.28f);
            }
            else if (_ink.Count > 0)
            {
                // The finger lifted: the ink dries and fades.
                if (_inkFade < 0f) _inkFade = 0f;
                _inkFade += dt;
                float k = Mathf.Clamp01(_inkFade / 0.35f);
                Draw.Alpha(_ink, _theme.Teal, alpha * (1f - k));
                Draw.Alpha(_inkGlow, _theme.Teal, alpha * 0.28f * (1f - k));
                if (k >= 1f) ClearInk();
            }
        }

        /// <summary>The finger lifted mid-glyph: the gold path breaks and the trace starts over.</summary>
        public void Restart()
        {
            _reached = 0;
            _path.Clear();
            for (int i = 0; i < _count; i++) _pop[i] = -1f;
        }

        /// <summary>The glyph is done: every dot rings out.</summary>
        public void Complete(Color color)
        {
            for (int i = 0; i < _count; i++) _bursts.Fire(_points[i], 24f, _reachRadius * 1.3f, color, 0.4f, 8f);
        }

        public void ClearInk()
        {
            _ink.Clear();
            _inkGlow.Clear();
            _inkFade = -1f;
        }

        public void Hide()
        {
            ClearInk();
            _bursts.Clear();
            _root.gameObject.SetActive(false);
        }
    }
}
