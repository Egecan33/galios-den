using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Weak Spot, on the hero's turn: a glowing spot opens over the enemy,
    /// drawn exactly where the rule judges it. The gold core is the Perfect
    /// (2.5x), the rest of the spot a Good hit, and a ring around it closes
    /// like a clock until the spot shuts. Deeper in the spot drifts, and its
    /// path is drawn faintly. A hit plays the hero's counter.
    /// </summary>
    public sealed class WeakSpotView : ChallengeView
    {
        private LineGraphic _drift;
        private RectTransform _spotRoot;
        private Image _glow;
        private ArcGraphic _body;
        private ArcGraphic _edge;
        private ArcGraphic _core;
        private Image _coreDot;
        private Image _crossH;
        private Image _crossV;
        private ArcGraphic _timerTrack;
        private ArcGraphic _timer;
        private RingBursts _bursts;

        private WeakSpotAttack _spot;
        private float _outer;
        private float _coreRadius;
        private Vector2 _tapAt;
        private bool _closed;

        public override ChallengeTurn Turn => ChallengeTurn.Offense;

        public override InputKind Input => InputKind.Target;

        /// <summary>Finding the spot is the test: keys move a crosshair to it, from the middle of where it can open.</summary>
        public override KeyboardStyle Keyboard => KeyboardStyle.Cursor;

        public override Vector2 KeyCursorStart => new Vector2(0f, 240f);

        public override bool KeyCursorOver(Vector2 at) => _spot != null && !_closed && (at - ActionSpace.ToStage(_spot.CurrentPosition)).sqrMagnitude < _outer * _outer;

        /// <summary>The spot lives in the upper middle (y 0.05 to 0.45); the pill waits well below it, never on it nor on the hero's head.</summary>
        public override Vector2? PillAnchor => new Vector2(0f, -460f);

        public override Vector2 JudgeAnchor => _spot != null
            ? ActionSpace.ToStage(_spot.CurrentPosition) + new Vector2(0f, _outer + 110f)
            : base.JudgeAnchor;

        protected override void OnBuild()
        {
            _drift = Draw.Line(Back, "Drift", 6f, Color.white, 2);
            _drift.Dash = 12f;
            _drift.Gap = 12f;

            _spotRoot = Draw.Group(Cues, "Spot");
            _glow = Draw.Image(_spotRoot, "Glow", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(300f, 300f));
            _body = Draw.Arc(_spotRoot, "Body", 50f, 100f, Color.white);
            _body.InnerAlpha = 0.35f;
            _edge = Draw.Arc(_spotRoot, "Edge", 100f, 9f, Color.white);
            _edge.Halo = 7f;
            _core = Draw.Arc(_spotRoot, "Core", 25f, 50f, Color.white);
            _core.Halo = 5f;
            _coreDot = Draw.Image(_spotRoot, "CoreDot", ChallengeSprites.Sparkle, Color.white, Vector2.zero, new Vector2(56f, 56f));
            _crossH = Draw.Image(_spotRoot, "CrossH", null, Color.white, Vector2.zero, new Vector2(40f, 4f));
            _crossV = Draw.Image(_spotRoot, "CrossV", null, Color.white, Vector2.zero, new Vector2(4f, 40f));
            _timerTrack = Draw.Arc(_spotRoot, "TimerTrack", 130f, 14f, Color.white);
            _timer = Draw.Arc(_spotRoot, "Timer", 130f, 14f, Color.white);
            _timer.Halo = 6f;
            _bursts = new RingBursts(Cues, "Burst", 4);
        }

        protected override void OnBind()
        {
            _spot = (WeakSpotAttack)Challenge;
            _outer = ActionSpace.Radius(_spot.OuterRadius);
            _coreRadius = ActionSpace.Radius(_spot.CoreRadius);
            _closed = false;
            _bursts.Clear();

            _body.SetDisc(_outer);
            _edge.Radius = _outer;
            _core.SetDisc(_coreRadius);
            _glow.rectTransform.sizeDelta = Vector2.one * (_outer * (Sense.EagleEye ? 3.4f : 2.8f));
            _crossH.rectTransform.sizeDelta = new Vector2(_outer * 2f + 40f, 4f);
            _crossV.rectTransform.sizeDelta = new Vector2(4f, _outer * 2f + 40f);
            _timerTrack.Radius = _outer + 30f;
            _timer.Radius = _outer + 30f;
            _timerTrack.color = new Color(0.05f, 0.02f, 0.08f, 0.5f);
            _spotRoot.localScale = Vector3.one;
            Draw.Show(_spotRoot, true);

            _drift.Clear();
            Draw.Show(_drift, _spot.Drifts);
            if (_spot.Drifts)
            {
                _drift.Add(ActionSpace.ToStage(_spot.SpotPosition(0)));
                _drift.Add(ActionSpace.ToStage(_spot.SpotPosition(_spot.OpenTime)));
                _drift.color = ChallengeTheme.Fade(Theme.GoldPale, 0.3f);
            }

            _spotRoot.anchoredPosition = ActionSpace.ToStage(_spot.CurrentPosition);
            S.Feedback.Play(Sfx.Tink, 0.4f, 1.3f);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_spot == null || _closed) return;

            float p = (float)_spot.Progress;
            _spotRoot.anchoredPosition = ActionSpace.ToStage(_spot.CurrentPosition);

            // The spot opens with a pop, breathes while open and shrinks a touch as it shuts.
            float open = Draw.EaseOutBack(Mathf.Clamp01(Age / 0.18f));
            float breath = Sense.ReducedMotion ? 0f : 0.04f * Mathf.Sin(Age * 9f);
            float scale = open * (1f + breath);
            _spotRoot.localScale = new Vector3(scale, scale, 1f);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Age * 7f);
            Draw.Alpha(_glow, Theme.Ember, (Sense.EagleEye ? 0.35f : 0.24f) + 0.12f * pulse);
            Draw.Alpha(_body, Theme.Ember, 0.5f);
            Draw.Alpha(_edge, Theme.GoldPale, 0.9f);
            Draw.Alpha(_core, Theme.Gold, Sense.EagleEye ? 1f : 0.85f);
            Draw.Alpha(_coreDot, Theme.GoldPale, 0.7f + 0.3f * pulse);
            _coreDot.rectTransform.localEulerAngles = new Vector3(0f, 0f, Age * 60f);
            Draw.Alpha(_crossH, Theme.Ivory, 0.35f);
            Draw.Alpha(_crossV, Theme.Ivory, 0.35f);

            float left = Mathf.Clamp01(1f - p);
            _timer.Sweep = 360f * left;
            _timer.StartAngle = 360f * (1f - left);
            bool closing = left < 0.3f;
            _timer.color = closing ? Color.Lerp(Theme.Danger, Theme.GoldPale, pulse) : Theme.Ivory;
            _timer.Thickness = closing ? 14f + 5f * pulse : 14f;
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (e.Action.Kind == ActionKind.Press) _tapAt = ActionSpace.ToStage(e.Action.X, e.Action.Y);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            var at = _spotRoot.anchoredPosition;
            _closed = true;
            Draw.Show(_spotRoot, false);
            if (verdict.Landed)
            {
                bool perfect = verdict.Judgement == StrikeJudgement.Perfect;
                _bursts.Fire(at, _coreRadius, _outer * (perfect ? 2.4f : 1.8f), perfect ? Theme.Gold : Theme.Ivory, perfect ? 0.45f : 0.32f, perfect ? 18f : 10f);
                _bursts.Fire(at, 10f, _outer * 1.2f, Theme.GoldPale, 0.3f, 8f);
                if (perfect) _bursts.Rays(at, _outer * 0.9f, _outer * 2.3f, Theme.GoldPale, 12, 0.4f, 60f, 15f);
                S.Feedback.HeroCounter(perfect);
                return;
            }

            if (verdict.Judgement == StrikeJudgement.Whiff)
            {
                // Tapped the armour: a dull ring where the finger fell, and the spot shuts.
                _bursts.Fire(_tapAt, 20f, 90f, ChallengeTheme.Fade(Theme.Ivory, 0.7f), 0.25f, 6f);
                S.Feedback.Play(Sfx.Tink, 0.5f, 0.7f);
            }

            _bursts.Fire(at, _outer, _outer * 0.3f, ChallengeTheme.Fade(Theme.Ember, 0.7f), 0.3f, 8f);
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            ChallengeWords.Default(Turn, verdict, out style, out main, out sub);
            if (verdict.Judgement == StrikeJudgement.Late) sub = "IT CLOSED";
            return true;
        }

        protected override void OnUnbind()
        {
            _spot = null;
            _bursts.Clear();
        }
    }
}
