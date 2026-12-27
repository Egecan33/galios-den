using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Sweep: a big arrow over the enemy says which way to get out, and a
    /// ring closes around it onto the moment the blow lands. As with the
    /// rings, time maps to radius, so the Perfect window is a gold band and
    /// the long Good window a teal one (a sweep is answered with a dodge).
    /// Up reads JUMP and down DUCK. The arrow is drawn the way the enemy
    /// shows it; a Mirror-Handed heir's pill carries the mirror badge.
    /// </summary>
    public sealed class SweepView : ChallengeView
    {
        private const float BaseRadius = 128f;
        private const float StartScale = 3f;

        private RectTransform _backRoot;
        private RectTransform _cueRoot;
        private Image _shade;
        private ArcGraphic _goodBand;
        private ArcGraphic _perfectBand;
        private ArcGraphic _target;
        private ArcGraphic _closing;
        private Image _arrowGlow;
        private Image _arrowEdge;
        private Image _arrow;
        private readonly Image[] _trail = new Image[2];
        private Image _wordPlate;
        private TextMeshProUGUI _word;
        private RingBursts _bursts;

        private SweepAttack _sweep;
        private float _r0;
        private float _rs;
        private bool _pinged;
        private Vector2 _heading;

        public override InputKind Input => InputKind.Swipe;

        public override Vector2 JudgeAnchor => S.EnemyStage + new Vector2(0f, _r0 + 120f);

        public override Vector2? PillAnchor => S.EnemyStage + new Vector2(0f, _r0 * StartScale * 0.55f + 150f);

        protected override void OnBuild()
        {
            _backRoot = Draw.Group(Back, "Sweep");
            _cueRoot = Draw.Group(Cues, "Sweep");
            _shade = Draw.Image(_backRoot, "Shade", ChallengeSprites.SoftDot, new Color(0.03f, 0.01f, 0.05f, 0.5f), Vector2.zero, new Vector2(320f, 320f));
            _goodBand = Draw.Arc(_backRoot, "GoodBand", BaseRadius, 40f, Color.white);
            _perfectBand = Draw.Arc(_backRoot, "PerfectBand", BaseRadius, 16f, Color.white);
            _target = Draw.Arc(_backRoot, "Target", BaseRadius, 5f, Color.white);
            _perfectBand.Halo = 6f;
            _target.Halo = 5f;

            _closing = Draw.Arc(_cueRoot, "Closing", BaseRadius, 12f, Color.white);
            _closing.Halo = 8f;
            _arrowGlow = Draw.Image(_cueRoot, "ArrowGlow", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(300f, 300f));
            for (int i = 0; i < _trail.Length; i++) _trail[i] = Draw.Image(_cueRoot, "Trail" + i, ChallengeSprites.Chevron, Color.white, Vector2.zero, new Vector2(128f, 128f));
            _arrowEdge = Draw.Image(_cueRoot, "ArrowEdge", ChallengeSprites.Arrow, Color.white, Vector2.zero, new Vector2(226f, 226f));
            _arrow = Draw.Image(_cueRoot, "Arrow", ChallengeSprites.Arrow, Color.white, Vector2.zero, new Vector2(192f, 192f));
            // On a plate of its own over the rings, so the closing ring passes behind the word and not through it.
            _wordPlate = Draw.Sliced(_cueRoot, "WordPlate", ChallengeTheme.Plate, Vector2.zero, new Vector2(210f, 62f));
            _word = Draw.Display(S.Ui, _wordPlate.rectTransform, "Word", "JUMP", 44f, Vector2.zero, new Vector2(300f, 60f));
            _bursts = new RingBursts(_cueRoot, "Burst", 4);
        }

        protected override void OnBind()
        {
            _sweep = (SweepAttack)Challenge;
            float scale = Context.Enemy != null ? Mathf.Clamp(Context.Enemy.RingScale, 0.7f, 1.4f) : 1f;
            _r0 = BaseRadius * scale;
            _rs = _r0 * StartScale;
            _pinged = false;
            _bursts.Clear();

            _shade.rectTransform.sizeDelta = Vector2.one * (_r0 * 3.2f);
            _target.Radius = _r0;
            var w = _sweep.Windows;
            Band(_goodBand, w.GoodEarly, w.GoodLate);
            Band(_perfectBand, w.PerfectEarly, w.PerfectLate);
            _goodBand.color = ChallengeTheme.Fade(Theme.Teal, 0.24f);
            _goodBand.InnerAlpha = 0.6f;
            _perfectBand.color = ChallengeTheme.Fade(Theme.Gold, Sense.EagleEye ? 1f : 0.72f);

            float angle = Draw.ArrowAngle(_sweep.Shown);
            _arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
            _arrowEdge.rectTransform.localEulerAngles = _arrow.rectTransform.localEulerAngles;
            for (int i = 0; i < _trail.Length; i++) _trail[i].rectTransform.localEulerAngles = _arrow.rectTransform.localEulerAngles;
            _heading = GestureInput.Heading(_sweep.Shown);

            string word = _sweep.Shown == SwipeDirection.Up ? "JUMP" : _sweep.Shown == SwipeDirection.Down ? "DUCK" : null;
            Draw.Show(_wordPlate, word != null);
            if (word != null)
            {
                _word.text = word;
                Draw.GoldFill(_word, Theme);
                _wordPlate.rectTransform.sizeDelta = new Vector2(TextPipe.Preferred(_word, word).x + 56f, 62f);
                _wordPlate.rectTransform.anchoredPosition = new Vector2(0f, -_r0 - 74f);
            }

            Place();
            S.Feedback.Play(Sfx.Swing, 0.3f, 0.7f);
        }

        private void Band(ArcGraphic band, double early, double late)
        {
            float outer = RadiusAt(-early);
            float inner = Mathf.Max(_r0 * 0.25f, RadiusAt(late));
            band.SetBand(inner, outer);
        }

        private float RadiusAt(double delta) => _r0 - (_rs - _r0) * (float)(delta / _sweep.ImpactTime);

        private void Place()
        {
            var at = S.EnemyStage;
            if ((_backRoot.anchoredPosition - at).sqrMagnitude > 0.25f) _backRoot.anchoredPosition = at;
            _cueRoot.anchoredPosition = at;
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_sweep == null) return;
            Place();

            double now = _sweep.Elapsed;
            float p = (float)_sweep.Progress;
            double delta = now - _sweep.ImpactTime;
            var w = _sweep.Windows;
            bool done = _sweep.IsDone;
            bool inPerfect = !done && delta >= -w.PerfectEarly && delta <= w.PerfectLate;
            bool inGood = !done && delta >= -w.GoodEarly && delta <= w.GoodLate;

            float reveal = Sense.CueAlpha(p);
            float radius = Mathf.Max(_r0 * 0.3f, _r0 + (_rs - _r0) * (1f - p));
            _closing.Radius = radius;
            float alpha = done ? 0f : Mathf.Clamp01(p * 8f) * reveal;
            if (delta > 0) alpha *= Mathf.Clamp01(1f - (float)(delta / w.GoodLate) * 0.6f);
            Draw.Alpha(_closing, Theme.Ivory, alpha);

            _target.color = inPerfect ? Theme.Gold : inGood ? Theme.Ivory : ChallengeTheme.Fade(Theme.Ivory, 0.55f);
            _target.Thickness = inPerfect ? 9f : 5f;

            // The arrow leans the way to go, harder as the blow comes.
            float lean = Sense.ReducedMotion ? 6f : 10f + 16f * Mathf.Clamp01(p);
            float bob = Mathf.Abs(Mathf.Sin(Age * 7f));
            _arrow.rectTransform.anchoredPosition = _heading * (lean * bob);
            _arrowEdge.rectTransform.anchoredPosition = _arrow.rectTransform.anchoredPosition;
            float arrowScale = inPerfect ? 1.18f : 1f;
            _arrow.rectTransform.localScale = new Vector3(arrowScale, arrowScale, 1f);
            _arrowEdge.rectTransform.localScale = _arrow.rectTransform.localScale;
            Color arrowColor = inPerfect ? Theme.Gold : inGood ? Theme.GoldPale : Theme.Ivory;
            Draw.Alpha(_arrow, arrowColor, done ? 0f : reveal);
            Draw.Alpha(_arrowEdge, ChallengeTheme.Obsidian, done ? 0f : reveal);
            // Chevrons run out past the arrow's head, one after the other: this way, now.
            for (int i = 0; i < _trail.Length; i++)
            {
                float run = Sense.ReducedMotion ? 0.35f + 0.4f * i : Mathf.Repeat(Age * 1.7f + 0.5f * i, 1f);
                _trail[i].rectTransform.anchoredPosition = _heading * Mathf.Lerp(96f, 236f, run);
                Draw.Alpha(_trail[i], Theme.Teal, done ? 0f : reveal * Mathf.Sin(run * Mathf.PI) * 0.95f);
            }

            Draw.Alpha(_arrowGlow, inPerfect ? Theme.Gold : Theme.Teal, done ? 0f : reveal * (inGood ? 0.3f : 0.14f));
            if (_wordPlate.gameObject.activeSelf)
            {
                _word.alpha = done ? 0f : reveal;
                Draw.Alpha(_wordPlate, ChallengeTheme.Plate, done ? 0f : reveal);
            }

            if (Sense.EagleEye && !_pinged && !done && delta >= -0.14)
            {
                _pinged = true;
                _bursts.Fire(Vector2.zero, _r0 * 0.7f, _r0 * 1.15f, ChallengeTheme.Fade(Theme.Gold, 0.8f), 0.2f, 5f);
            }

            if (!done) S.Feedback.EnemyWindup(Mathf.Clamp01(p));
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            if (!verdict.Landed)
            {
                _bursts.Fire(Vector2.zero, _r0, _r0 * 0.75f, Theme.Danger, 0.32f, 9f);
                return;
            }

            bool perfect = verdict.Judgement == StrikeJudgement.Perfect;
            _bursts.Fire(Vector2.zero, _r0, _r0 * (perfect ? 1.8f : 1.45f), perfect ? Theme.Gold : Theme.Teal, perfect ? 0.45f : 0.32f, perfect ? 16f : 9f);
            if (!perfect) return;
            _bursts.Fire(Vector2.zero, _r0 * 0.6f, _r0 * 1.3f, Theme.GoldPale, 0.3f, 6f);
            _bursts.Rays(Vector2.zero, _r0 * 1.2f, _r0 * 2.1f, Theme.GoldPale, 14, 0.4f, 64f);
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            ChallengeWords.Default(Turn, verdict, out style, out main, out sub);
            if (!verdict.Landed && verdict.Judgement == StrikeJudgement.Whiff && _sweep != null && LastSwipe != _sweep.Expected)
                sub = "WRONG WAY";
            return true;
        }

        protected override void OnUnbind()
        {
            _sweep = null;
            _bursts.Clear();
        }
    }
}
