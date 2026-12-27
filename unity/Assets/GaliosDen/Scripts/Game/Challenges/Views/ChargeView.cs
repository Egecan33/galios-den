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
    /// Charge: a gold, striped bar fills under the enemy. Time runs left to
    /// right along the track, so the release windows are zones on it: the
    /// line where the bar is full, a gold Perfect zone on it and an ivory
    /// Good zone around it. The track ends where the Good window closes. The
    /// bar glows and its stripes run while the finger holds. There is no teal
    /// anywhere: a charge cannot be dodged. Stripes are the Colorblind cue.
    /// </summary>
    public sealed class ChargeView : ChallengeView
    {
        private const float TrackWidth = 800f;
        private const float TrackHeight = 64f;
        private const float LabelY = -TrackHeight * 0.5f - 62f;

        private RectTransform _backRoot;
        private RectTransform _cueRoot;
        private Image _frame;
        private Image _track;
        private Image _goodZone;
        private Image _perfectZone;
        private Image _line;
        private Image _linePlate;
        private TextMeshProUGUI _lineLabel;
        private Image _glow;
        private Image _fill;
        private RawImage _stripes;
        private Image _head;
        private Image _hand;
        private RingBursts _bursts;

        private ChargeAttack _charge;
        private float _stripeOffset;
        private bool _everHeld;
        private bool _wasHolding;
        private float _releasePop = -1f;

        public override InputKind Input => InputKind.Hold;

        public override bool HoldRing => true;

        public override Vector2 JudgeAnchor => BarCenter + new Vector2(0f, 150f);

        /// <summary>Under the enemy, and low enough to leave the hero's head and chest clear.</summary>
        private Vector2 BarCenter => new Vector2(0f, Mathf.Clamp(Mathf.Min(S.EnemyStage.y - 300f, S.HeroStage.y - 240f), -540f, 160f));

        protected override void OnBuild()
        {
            _backRoot = Draw.Group(Back, "Charge");
            _cueRoot = Draw.Group(Cues, "Charge");
            _frame = Draw.Sliced(_backRoot, "Frame", ChallengeTheme.Obsidian, Vector2.zero, new Vector2(TrackWidth + 44f, TrackHeight + 40f));
            _track = Draw.Sliced(_backRoot, "Track", new Color(0.02f, 0.015f, 0.04f, 0.85f), Vector2.zero, new Vector2(TrackWidth, TrackHeight));
            _goodZone = Draw.Image(_backRoot, "Good", null, Color.white, Vector2.zero, new Vector2(10f, TrackHeight));
            _perfectZone = Draw.Image(_backRoot, "Perfect", null, Color.white, Vector2.zero, new Vector2(10f, TrackHeight));
            _line = Draw.Image(_backRoot, "Line", null, Color.white, Vector2.zero, new Vector2(8f, TrackHeight + 56f));
            _linePlate = Draw.Sliced(_backRoot, "LinePlate", ChallengeTheme.Plate, Vector2.zero, new Vector2(170f, 54f));
            _lineLabel = Draw.Text(S.Ui, _backRoot, "LineLabel", "LET GO", 34f, Color.white, new Vector2(0f, LabelY), new Vector2(260f, 44f));
            _lineLabel.fontStyle = FontStyles.Bold;

            _glow = Draw.Image(_cueRoot, "Glow", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(TrackWidth + 180f, TrackHeight + 200f));
            _fill = Draw.Image(_cueRoot, "Fill", null, Color.white, Vector2.zero, new Vector2(0f, TrackHeight - 12f));
            Pivot(_fill.rectTransform);
            var stripesRect = UiKit.Rect(_cueRoot, "Stripes", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, TrackHeight - 12f), new Vector2(0f, 0.5f));
            _stripes = stripesRect.gameObject.AddComponent<RawImage>();
            _stripes.texture = ChallengeSprites.Stripes.texture;
            _stripes.raycastTarget = false;
            _head = Draw.Image(_cueRoot, "Head", ChallengeSprites.Diamond, Color.white, Vector2.zero, new Vector2(52f, 92f));
            _hand = Draw.Image(_cueRoot, "Hand", ChallengeSprites.Icon(InputKind.Hold), Color.white, Vector2.zero, new Vector2(76f, 76f));
            _bursts = new RingBursts(_cueRoot, "Burst", 4);
        }

        private static void Pivot(RectTransform rt)
        {
            rt.pivot = new Vector2(0f, 0.5f);
        }

        private float X(double time) => -TrackWidth * 0.5f + TrackWidth * Mathf.Clamp01((float)(time / _charge.Duration));

        protected override void OnBind()
        {
            _charge = (ChargeAttack)Challenge;
            _everHeld = false;
            _wasHolding = false;
            _releasePop = -1f;
            _stripeOffset = 0f;
            _bursts.Clear();

            var w = _charge.Windows;
            double impact = _charge.ImpactTime;
            Zone(_goodZone, X(impact - w.GoodEarly), X(impact + w.GoodLate));
            Zone(_perfectZone, X(impact - w.PerfectEarly), X(impact + w.PerfectLate));
            _goodZone.color = ChallengeTheme.Fade(Theme.Ivory, 0.22f);
            _perfectZone.color = ChallengeTheme.Fade(Theme.Gold, Sense.EagleEye ? 1f : 0.8f);
            float lineX = X(impact);
            _line.rectTransform.anchoredPosition = new Vector2(lineX, 0f);
            _line.color = Theme.GoldPale;
            float labelWidth = _lineLabel.GetPreferredValues().x + 44f;
            _linePlate.rectTransform.sizeDelta = new Vector2(labelWidth, 54f);
            // The word stays inside the frame's right edge, also in the longer languages.
            var labelAt = new Vector2(Mathf.Min(lineX, TrackWidth * 0.5f + 22f - labelWidth * 0.5f), LabelY);
            _linePlate.rectTransform.anchoredPosition = labelAt;
            _lineLabel.rectTransform.anchoredPosition = labelAt;
            _lineLabel.color = Theme.GoldPale;
            _fill.rectTransform.anchoredPosition = new Vector2(-TrackWidth * 0.5f, 0f);
            _stripes.rectTransform.anchoredPosition = new Vector2(-TrackWidth * 0.5f, 0f);
            _hand.rectTransform.anchoredPosition = new Vector2(-TrackWidth * 0.5f + 40f, TrackHeight * 0.5f + 72f);
            Place();
        }

        private static void Zone(Image zone, float from, float to)
        {
            zone.rectTransform.anchoredPosition = new Vector2((from + to) * 0.5f, 0f);
            zone.rectTransform.sizeDelta = new Vector2(Mathf.Max(4f, to - from), TrackHeight);
        }

        private void Place()
        {
            var at = BarCenter;
            if ((_backRoot.anchoredPosition - at).sqrMagnitude > 0.25f) _backRoot.anchoredPosition = at;
            _cueRoot.anchoredPosition = at;
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_charge == null) return;
            Place();

            double now = _charge.Elapsed;
            float fill = (float)_charge.FillProgress;
            bool holding = _charge.IsHolding && !_charge.IsDone;
            if (holding) _everHeld = true;
            if (_wasHolding && !holding) _releasePop = 0f;
            _wasHolding = holding;

            float reveal = Sense.CueAlpha(fill);
            float width = X(now) + TrackWidth * 0.5f;
            _fill.rectTransform.sizeDelta = new Vector2(width, TrackHeight - 12f);
            _stripes.rectTransform.sizeDelta = new Vector2(width, TrackHeight - 12f);
            if (holding) _stripeOffset -= dt * 1.6f;
            _stripes.uvRect = new Rect(_stripeOffset, 0f, Mathf.Max(0.01f, width / 52f), (TrackHeight - 12f) / 52f);

            double delta = now - _charge.ImpactTime;
            var w = _charge.Windows;
            bool inPerfect = delta >= -w.PerfectEarly && delta <= w.PerfectLate;
            bool inGood = delta >= -w.GoodEarly && delta <= w.GoodLate;
            Color body = inPerfect ? Theme.Gold : Color.Lerp(Theme.Amber, Theme.Gold, fill);
            Draw.Alpha(_fill, body, reveal);
            Draw.Alpha(_stripes, Theme.GoldPale, reveal * (holding ? 0.75f : 0.45f));
            _head.rectTransform.anchoredPosition = new Vector2(X(now), 0f);
            float headScale = inPerfect ? 1.25f : 1f;
            _head.rectTransform.localScale = new Vector3(headScale, headScale, 1f);
            Draw.Alpha(_head, inGood ? Theme.GoldPale : Theme.Ivory, reveal * (fill > 0.01f ? 1f : 0f));

            float pulse = 0.5f + 0.5f * Mathf.Sin(Age * 10f);
            Draw.Alpha(_glow, Theme.Gold, holding ? (0.18f + 0.12f * pulse) * reveal : 0f);
            _line.color = inPerfect ? Theme.Gold : inGood ? Theme.GoldPale : ChallengeTheme.Fade(Theme.GoldPale, 0.75f);
            _line.rectTransform.localScale = new Vector3(inPerfect ? 1.8f : 1f, inPerfect ? 1.12f : 1f, 1f);
            _lineLabel.color = inPerfect ? Theme.Gold : Theme.GoldPale;
            float call = inPerfect ? 1.16f : 1f;
            _lineLabel.rectTransform.localScale = new Vector3(call, call, 1f);
            _linePlate.rectTransform.localScale = new Vector3(call, call, 1f);

            // The hold icon asks for the finger until it is down, then sits lit.
            Draw.Alpha(_hand, holding ? Theme.Gold : Theme.Ivory, holding ? 1f : 0.45f + 0.45f * pulse);
            float handScale = holding ? 1.1f : 1f;
            if (_releasePop >= 0f)
            {
                _releasePop += dt;
                handScale += 0.3f * Mathf.Sin(Mathf.Clamp01(_releasePop / 0.2f) * Mathf.PI);
                if (_releasePop > 0.2f) _releasePop = -1f;
            }

            _hand.rectTransform.localScale = new Vector3(handScale, handScale, 1f);

            if (!_charge.IsDone)
            {
                S.Feedback.EnemyWindup(fill);
                if (holding && Context.HeroReactions && Context.Hero != null) Context.Hero.Brace(fill);
            }
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_charge == null || _charge.IsDone) return;
            if (e.Action.Kind == ActionKind.Press && !_charge.IsHolding) S.Feedback.Play(Sfx.Click, 0.35f, 0.8f);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            var at = new Vector2(_line.rectTransform.anchoredPosition.x, 0f);
            if (!verdict.Landed)
            {
                _bursts.Fire(new Vector2(X(_charge.Elapsed), 0f), 30f, 130f, Theme.Danger, 0.35f, 10f);
                return;
            }

            bool perfect = verdict.Judgement == StrikeJudgement.Perfect;
            _bursts.Fire(at, 40f, perfect ? 230f : 160f, perfect ? Theme.Gold : Theme.Ivory, perfect ? 0.45f : 0.32f, perfect ? 16f : 9f);
            if (!perfect) return;
            _bursts.Rays(at, 90f, 250f, Theme.GoldPale, 12, 0.4f, 60f, 15f);
            _bursts.Fire(at, 20f, 120f, Theme.GoldPale, 0.3f, 7f);
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            ChallengeWords.Default(Turn, verdict, out style, out main, out sub);
            if (verdict.Landed) return true;
            if (LastSwipe != SwipeDirection.None) sub = "CAN'T DODGE";
            else if (verdict.Judgement == StrikeJudgement.Late && !_everHeld) sub = "HOLD IT";
            return true;
        }

        protected override void OnUnbind()
        {
            _charge = null;
            _bursts.Clear();
        }
    }
}
