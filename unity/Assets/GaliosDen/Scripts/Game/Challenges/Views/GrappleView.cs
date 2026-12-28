using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Grapple: the screen splits into a left and a right half, the way the
    /// rule does (x below 0 or not). The half to tap next is lit, with a
    /// hand and TAP; a tap on the same side twice shakes its hand and does
    /// not count. The break-free bar fills with every counted tap, and the
    /// time bar under it is gold until the Perfect mark (half the time).
    /// </summary>
    public sealed class GrappleView : ChallengeView
    {
        /// <summary>A guard held or a hold broken is a block, not a sidestep.</summary>
        public override DefenseKind HeroAnswer(ChallengeVerdict verdict) => DefenseKind.Parry;

        private const float ZoneWidth = 500f;
        private const float ZoneHeight = 700f;
        private const float ZoneY = -400f;
        private const float BarWidth = 700f;
        private const float LabelY = 64f;

        private RectTransform _backRoot;
        private RectTransform _cueRoot;
        private readonly Image[] _zones = new Image[2];
        private readonly Image[] _edges = new Image[2];
        private readonly Image[] _hands = new Image[2];
        private readonly Image[] _tapPlates = new Image[2];
        private readonly TextMeshProUGUI[] _taps = new TextMeshProUGUI[2];
        private readonly float[] _pop = { -1f, -1f };
        private readonly float[] _shake = { -1f, -1f };
        private Image _barFrame;
        private Image _barTrack;
        private Image _barFill;
        private Image _timeTrack;
        private Image _timePerfect;
        private Image _timeLeft;
        private Image _perfectMark;
        private TextMeshProUGUI _label;
        private RingBursts _bursts;

        private GrappleAttack _grapple;
        private int _shownCount = -1;
        private float _markX;
        private Vector2 _placedAt = new Vector2(float.NaN, float.NaN);

        public override InputKind Input => InputKind.Wiggle;

        public override KeyboardStyle Keyboard => KeyboardStyle.Sides;

        private float BarY => Mathf.Clamp(S.EnemyStage.y - 275f, -80f, 300f);

        /// <summary>The bar centres on the enemy (it fits on screen up to here), off the middle of the hero.</summary>
        private float BarX => Mathf.Clamp(S.EnemyStage.x, -140f, 140f);

        /// <summary>Where each hand rests: the left one a little further out, off the hero's shoulder.</summary>
        private static float HandX(int side) => side == 0 ? -330f : 270f;

        public override Vector2 JudgeAnchor => new Vector2(BarX, BarY + 160f);

        protected override void OnBuild()
        {
            _backRoot = Draw.Group(Back, "Grapple");
            _cueRoot = Draw.Group(Cues, "Grapple");
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -270f : 270f;
                _zones[i] = Draw.Sliced(_backRoot, "Zone" + i, Color.white, new Vector2(x, ZoneY), new Vector2(ZoneWidth, ZoneHeight));
                _edges[i] = Draw.Image(_backRoot, "Edge" + i, null, Color.white, new Vector2(i == 0 ? -20f : 20f, ZoneY), new Vector2(6f, ZoneHeight - 60f));
            }

            _barFrame = Draw.Sliced(_backRoot, "BarFrame", ChallengeTheme.Obsidian, Vector2.zero, new Vector2(BarWidth + 44f, 172f));
            _barTrack = Draw.Sliced(_backRoot, "BarTrack", new Color(0.02f, 0.015f, 0.04f, 0.85f), new Vector2(0f, 14f), new Vector2(BarWidth, 46f));
            _timeTrack = Draw.Image(_backRoot, "TimeTrack", null, Color.white, new Vector2(0f, -30f), new Vector2(BarWidth, 16f));
            _perfectMark = Draw.Image(_backRoot, "PerfectMark", null, Color.white, new Vector2(0f, -30f), new Vector2(8f, 36f));
            _label = Draw.Text(S.Ui, _backRoot, "Label", "BREAK FREE", 34f, Color.white, new Vector2(0f, LabelY), new Vector2(BarWidth, 44f));
            _label.fontStyle = FontStyles.Bold;

            for (int i = 0; i < 2; i++)
            {
                float x = HandX(i);
                _hands[i] = Draw.Image(_cueRoot, "Hand" + i, SpriteFactory.Hand, Color.white, new Vector2(x, ZoneY + 40f), new Vector2(190f, 190f));
                _tapPlates[i] = Draw.Sliced(_cueRoot, "TapPlate" + i, ChallengeTheme.Plate, new Vector2(x, ZoneY - 120f), new Vector2(180f, 72f));
                _taps[i] = Draw.Display(S.Ui, _cueRoot, "Tap" + i, "TAP", 44f, new Vector2(x, ZoneY - 120f), new Vector2(240f, 64f));
            }

            _barFill = Draw.Sliced(_cueRoot, "BarFill", Color.white, new Vector2(-BarWidth * 0.5f, 14f), new Vector2(0f, 46f));
            _barFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _timeLeft = Draw.Image(_cueRoot, "TimeLeft", null, Color.white, new Vector2(-BarWidth * 0.5f, -30f), new Vector2(0f, 16f));
            _timeLeft.rectTransform.pivot = new Vector2(0f, 0.5f);
            _timePerfect = Draw.Image(_cueRoot, "TimePerfect", null, Color.white, new Vector2(-BarWidth * 0.5f, -30f), new Vector2(0f, 16f));
            _timePerfect.rectTransform.pivot = new Vector2(0f, 0.5f);
            _bursts = new RingBursts(_cueRoot, "Burst", 4);
        }

        protected override void OnBind()
        {
            _grapple = (GrappleAttack)Challenge;
            _shownCount = -1;
            _pop[0] = _pop[1] = -1f;
            _shake[0] = _shake[1] = -1f;
            _bursts.Clear();

            // The hands face the middle: the right one is mirrored.
            _hands[1].rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            _timeTrack.color = ChallengeTheme.Fade(Theme.Ivory, 0.2f);
            // The time drains from the right, so its end crosses the mark at the Perfect moment.
            _markX = -BarWidth * 0.5f + BarWidth * (1f - (float)(_grapple.PerfectBy / _grapple.TimeLimit));
            _placedAt = new Vector2(float.NaN, float.NaN);
            _perfectMark.color = Theme.Gold;
            _label.color = Theme.Ivory;
            for (int i = 0; i < 2; i++)
            {
                Draw.GoldFill(_taps[i], Theme);
                _tapPlates[i].rectTransform.sizeDelta = new Vector2(_taps[i].GetPreferredValues().x + 56f, 72f);
            }

            Place();
        }

        private void Place()
        {
            var at = new Vector2(BarX, BarY);
            var bar = _barFrame.rectTransform;
            if ((_placedAt - at).sqrMagnitude <= 0.25f) return;
            _placedAt = at;
            bar.anchoredPosition = at + new Vector2(0f, 23f);
            _barTrack.rectTransform.anchoredPosition = at + new Vector2(0f, 14f);
            _timeTrack.rectTransform.anchoredPosition = at + new Vector2(0f, -30f);
            _perfectMark.rectTransform.anchoredPosition = new Vector2(at.x + _markX, at.y - 30f);
            _label.rectTransform.anchoredPosition = at + new Vector2(0f, LabelY);
            _barFill.rectTransform.anchoredPosition = new Vector2(at.x - BarWidth * 0.5f, at.y + 14f);
            _timePerfect.rectTransform.anchoredPosition = new Vector2(at.x + _markX, at.y - 30f);
            _timeLeft.rectTransform.anchoredPosition = new Vector2(at.x - BarWidth * 0.5f, at.y - 30f);
        }

        /// <summary>0 for the left half, 1 for the right, -1 for either.</summary>
        private int NextSide()
        {
            switch (_grapple.LastSide)
            {
                case GrappleSide.Left: return 1;
                case GrappleSide.Right: return 0;
                default: return -1;
            }
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_grapple == null) return;
            Place();

            bool done = _grapple.IsDone;
            int next = done ? -2 : NextSide();
            float pulse = 0.5f + 0.5f * Mathf.Sin(Age * 11f);
            for (int i = 0; i < 2; i++)
            {
                bool lit = next == -1 || next == i;
                Draw.Alpha(_zones[i], lit ? Theme.GoldPale : Theme.Ivory, lit ? 0.09f + 0.05f * pulse : 0.03f);
                Draw.Alpha(_edges[i], lit ? Theme.GoldPale : Theme.Ivory, lit ? 0.7f : 0.15f);
                float scale = lit ? 1.05f + 0.05f * pulse : 0.85f;
                float x = HandX(i);
                if (_pop[i] >= 0f)
                {
                    _pop[i] += dt;
                    scale += 0.3f * Mathf.Sin(Mathf.Clamp01(_pop[i] / 0.14f) * Mathf.PI);
                    if (_pop[i] > 0.14f) _pop[i] = -1f;
                }

                if (_shake[i] >= 0f)
                {
                    _shake[i] += dt;
                    if (!Sense.ReducedMotion) x += Mathf.Sin(_shake[i] * 70f) * 14f * (1f - Mathf.Clamp01(_shake[i] / 0.25f));
                    if (_shake[i] > 0.25f) _shake[i] = -1f;
                }

                var hand = _hands[i].rectTransform;
                hand.anchoredPosition = new Vector2(x, ZoneY + 40f);
                hand.localScale = new Vector3(i == 1 ? -scale : scale, scale, 1f);
                Draw.Alpha(_hands[i], lit ? Theme.GoldPale : Theme.Ivory, lit ? 1f : 0.35f);
                _taps[i].alpha = lit ? 0.8f + 0.2f * pulse : 0f;
                Draw.Alpha(_tapPlates[i], ChallengeTheme.Plate, lit ? 1f : 0f);
            }

            float progress = (float)_grapple.Progress;
            _barFill.rectTransform.sizeDelta = new Vector2(BarWidth * progress, 46f);
            bool beforePerfect = _grapple.Elapsed <= _grapple.PerfectBy;
            _barFill.color = progress >= 1f ? Theme.Gold : beforePerfect ? Color.Lerp(Theme.Amber, Theme.Gold, progress) : Theme.Ivory;

            float left = Mathf.Clamp01(1f - (float)(_grapple.Elapsed / _grapple.TimeLimit));
            float perfectShare = (float)(_grapple.PerfectBy / _grapple.TimeLimit);
            float perfectLeft = Mathf.Max(0f, left - (1f - perfectShare));
            // The time drains from the right; what is left before the Perfect mark is gold.
            _timePerfect.rectTransform.sizeDelta = new Vector2(BarWidth * perfectLeft, 16f);
            _timePerfect.color = Theme.Gold;
            _timeLeft.rectTransform.sizeDelta = new Vector2(BarWidth * left, 16f);
            _timeLeft.color = ChallengeTheme.Fade(Theme.Ivory, 0.75f);

            if (_grapple.Counted != _shownCount)
            {
                _shownCount = _grapple.Counted;
                if (_shownCount > 0) _label.SetText("{0} / {1}", _shownCount, _grapple.Required);
                else _label.SetText("BREAK FREE");
            }

            if (!done) S.Feedback.EnemyWindup(0.6f + 0.4f * progress);
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_grapple == null || _grapple.IsDone || e.Action.Kind != ActionKind.Press) return;
            // Called before the rule sees the tap: LastSide is still the previous side.
            var side = GrappleAttack.SideOf(e.Action.X);
            int i = side == GrappleSide.Left ? 0 : 1;
            if (side == _grapple.LastSide)
            {
                _shake[i] = 0f;
                S.Feedback.Play(Sfx.Click, 0.3f, 0.7f);
                return;
            }

            _pop[i] = 0f;
            _bursts.Fire(_hands[i].rectTransform.anchoredPosition, 40f, 150f, ChallengeTheme.Fade(Theme.GoldPale, 0.7f), 0.25f, 6f);
            S.Feedback.Play(Sfx.Tek, 0.35f, i == 0 ? 0.95f : 1.1f);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            bool perfect = verdict.Judgement == StrikeJudgement.Perfect;
            var at = new Vector2(BarX, BarY + 14f);
            Color c = !verdict.Landed ? Theme.Danger : perfect ? Theme.Gold : Theme.Ivory;
            _bursts.Fire(at, 60f, perfect ? 360f : 260f, c, perfect ? 0.45f : 0.32f, perfect ? 16f : 9f);
            if (perfect) _bursts.Rays(at, 140f, 420f, Theme.GoldPale, 16, 0.42f, 80f);
            if (verdict.Landed) S.Feedback.Play(Sfx.Shatter, 0.45f, 1.2f);
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            sub = null;
            if (verdict.Judgement == StrikeJudgement.Perfect)
            {
                style = JudgementStyle.Perfect;
                main = "PERFECT";
                sub = "BROKE FREE";
            }
            else if (verdict.Landed)
            {
                style = JudgementStyle.Good;
                main = "FREE";
            }
            else
            {
                style = JudgementStyle.Miss;
                main = "PINNED";
            }

            return true;
        }

        protected override void OnUnbind()
        {
            _grapple = null;
            _bursts.Clear();
        }
    }
}
