using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Flurry: a shield in a round guard meter. Every tap fills the meter and
    /// knocks the shield up; full is a Perfect guard, past the 60% mark a
    /// Good one. The thin outer ring is the time left, with a spike for every
    /// jab: as the time passes one, the enemy jabs and the shield rings.
    /// </summary>
    public sealed class FlurryView : ChallengeView
    {
        /// <summary>A guard held or a hold broken is a block, not a sidestep.</summary>
        public override DefenseKind HeroAnswer(ChallengeVerdict verdict) => DefenseKind.Parry;

        private const float MeterRadius = 150f;
        private const float MeterThickness = 30f;
        private const float TimerRadius = 196f;
        private const int MaxJabs = 12;

        /// <summary>The whole guard is drawn at this size: between the enemy's face and the ability button.</summary>
        private const float Size = 0.86f;

        /// <summary>A spike swells for this long before its jab.</summary>
        private const float JabWarning = 0.22f;

        private RectTransform _backRoot;
        private RectTransform _cueRoot;
        private Image _plate;
        private ArcGraphic _meterTrack;
        private ArcGraphic _meter;
        private Image _goodMark;
        private ArcGraphic _timerTrack;
        private ArcGraphic _timer;
        private readonly Image[] _jabs = new Image[MaxJabs];
        private Image _shieldGlow;
        private Image _shield;
        private TextMeshProUGUI _count;
        private Image _tip;
        private Image _shieldEdge;
        private RingBursts _bursts;

        private FlurryAttack _flurry;
        private int _jabCount;
        private int _jabsPassed;
        private int _shownPresses = -1;
        private float _pop = -1f;
        private float _jabFlash = -1f;
        private bool _reachedGood;

        public override InputKind Input => InputKind.Mash;

        private Vector2 Center => new Vector2(Mathf.Clamp(S.EnemyStage.x, -300f, 300f), Mathf.Clamp(S.EnemyStage.y - 330f, -232f, 40f));

        public override Vector2 JudgeAnchor => Center + new Vector2(0f, TimerRadius * Size + 96f);

        protected override void OnBuild()
        {
            _backRoot = Draw.Group(Back, "Flurry");
            _cueRoot = Draw.Group(Cues, "Flurry");
            _backRoot.localScale = new Vector3(Size, Size, 1f);
            _cueRoot.localScale = new Vector3(Size, Size, 1f);
            _plate = Draw.Image(_backRoot, "Plate", ChallengeSprites.Dot, ChallengeTheme.ObsidianSoft, Vector2.zero, new Vector2(TimerRadius * 2f + 40f, TimerRadius * 2f + 40f));
            _meterTrack = Draw.Arc(_backRoot, "MeterTrack", MeterRadius, MeterThickness, Color.white);
            _timerTrack = Draw.Arc(_backRoot, "TimerTrack", TimerRadius, 8f, Color.white);
            for (int i = 0; i < MaxJabs; i++)
                _jabs[i] = Draw.Image(_backRoot, "Jab" + i, ChallengeSprites.Spike, Color.white, Vector2.zero, new Vector2(38f, 46f));

            _meter = Draw.Arc(_cueRoot, "Meter", MeterRadius, MeterThickness - 6f, Color.white);
            _timer = Draw.Arc(_cueRoot, "Timer", TimerRadius, 11f, Color.white);
            _timer.Halo = 6f;
            // Over the meter, so the 60% line is never buried under the fill.
            _goodMark = Draw.Image(_cueRoot, "GoodMark", null, Color.white, Vector2.zero, new Vector2(10f, MeterThickness + 26f));
            _tip = Draw.Image(_cueRoot, "Tip", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(96f, 96f));
            _shieldGlow = Draw.Image(_cueRoot, "ShieldGlow", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(300f, 300f));
            _shieldEdge = Draw.Image(_cueRoot, "ShieldEdge", ChallengeSprites.Shield, ChallengeTheme.Obsidian, new Vector2(0f, 12f), new Vector2(188f, 188f));
            _shield = Draw.Image(_cueRoot, "Shield", ChallengeSprites.Shield, Color.white, new Vector2(0f, 12f), new Vector2(166f, 166f));
            _count = Draw.Display(S.Ui, _cueRoot, "Count", "0", 66f, new Vector2(0f, 26f), new Vector2(140f, 80f));
            _count.characterSpacing = 0f;
            _count.alignment = TextAlignmentOptions.Center;
            _bursts = new RingBursts(_cueRoot, "Burst", 4);
        }

        protected override void OnBind()
        {
            _flurry = (FlurryAttack)Challenge;
            _jabCount = Mathf.Min(MaxJabs, _flurry.JabTimes.Count);
            _jabsPassed = 0;
            _shownPresses = -1;
            _pop = -1f;
            _jabFlash = -1f;
            _reachedGood = false;
            _bursts.Clear();

            _meterTrack.color = new Color(0.02f, 0.015f, 0.04f, 0.9f);
            _timerTrack.color = ChallengeTheme.Fade(Theme.Ivory, 0.24f);
            _timer.color = Theme.Ivory;

            // The Good line sits on the meter at its share of a full turn, clockwise from the top.
            float goodAngle = (float)_flurry.GoodMeterLevel * 360f;
            _goodMark.rectTransform.anchoredPosition = OnCircle(goodAngle, MeterRadius);
            _goodMark.rectTransform.localEulerAngles = new Vector3(0f, 0f, -goodAngle);
            _goodMark.color = Theme.GoldPale;

            for (int i = 0; i < MaxJabs; i++)
            {
                bool used = i < _jabCount;
                Draw.Show(_jabs[i], used);
                if (!used) continue;
                float angle = (float)(_flurry.JabTimes[i] / _flurry.TimeLimit) * 360f;
                _jabs[i].rectTransform.anchoredPosition = OnCircle(angle, TimerRadius + 26f);
                // Spikes point inward, at the shield.
                _jabs[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f - angle);
                _jabs[i].rectTransform.localScale = Vector3.one;
                _jabs[i].color = Theme.Danger;
            }

            Place();
        }

        /// <summary>A point on a circle, <paramref name="degrees"/> clockwise from the top.</summary>
        private static Vector2 OnCircle(float degrees, float radius)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * radius;
        }

        private void Place()
        {
            var at = Center;
            if ((_backRoot.anchoredPosition - at).sqrMagnitude > 0.25f) _backRoot.anchoredPosition = at;
            _cueRoot.anchoredPosition = at;
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_flurry == null) return;
            Place();

            float meter = (float)_flurry.Meter;
            float left = Mathf.Clamp01(1f - (float)(_flurry.Elapsed / _flurry.TimeLimit));
            _meter.Sweep = 360f * meter;
            bool good = meter >= _flurry.GoodMeterLevel;
            _meter.color = meter >= 1f ? Theme.Gold : good ? Color.Lerp(Theme.GoldPale, Theme.Gold, 0.4f) : Theme.Amber;
            // The end of the fill glows: that is what a tap moves.
            _tip.rectTransform.anchoredPosition = OnCircle(360f * meter, MeterRadius);
            Draw.Alpha(_tip, Theme.GoldPale, meter > 0f ? 0.45f + (_pop >= 0f ? 0.4f : 0f) : 0f);
            _timer.Sweep = 360f * left;
            _timer.StartAngle = 360f * (1f - left);

            if (good && !_reachedGood)
            {
                _reachedGood = true;
                _bursts.Fire(_goodMark.rectTransform.anchoredPosition, 10f, 60f, Theme.GoldPale, 0.3f, 6f);
            }

            if (_flurry.Presses != _shownPresses)
            {
                _shownPresses = _flurry.Presses;
                _count.SetText("{0}", Mathf.Max(0, _flurry.Required - _shownPresses));
            }

            // The jabs land as the time passes them.
            while (_jabsPassed < _jabCount && _flurry.Elapsed >= _flurry.JabTimes[_jabsPassed] && !_flurry.IsDone)
            {
                _jabs[_jabsPassed].color = ChallengeTheme.Fade(Theme.Danger, 0.22f);
                _jabs[_jabsPassed].rectTransform.localScale = new Vector3(0.8f, 0.8f, 1f);
                _bursts.Fire(_jabs[_jabsPassed].rectTransform.anchoredPosition, 12f, 54f, Theme.Danger, 0.22f, 8f);
                _jabsPassed++;
                _jabFlash = 0f;
                S.Feedback.EnemyStrike(0.35f);
                S.Feedback.Play(Sfx.Tink, 0.25f, 0.9f + 0.05f * _jabsPassed);
            }

            // The next spike swells and drives in as its jab comes.
            if (_jabsPassed < _jabCount && !_flurry.IsDone)
            {
                float near = Mathf.Clamp01(1f - (float)(_flurry.JabTimes[_jabsPassed] - _flurry.Elapsed) / JabWarning);
                float angle = (float)(_flurry.JabTimes[_jabsPassed] / _flurry.TimeLimit) * 360f;
                float big = 1f + 0.55f * near;
                _jabs[_jabsPassed].rectTransform.localScale = new Vector3(big, big, 1f);
                _jabs[_jabsPassed].rectTransform.anchoredPosition = OnCircle(angle, TimerRadius + 26f + 10f * near);
            }

            float scale = 1f;
            if (_pop >= 0f)
            {
                _pop += dt;
                scale += 0.16f * Mathf.Sin(Mathf.Clamp01(_pop / 0.12f) * Mathf.PI);
                if (_pop > 0.12f) _pop = -1f;
            }

            float shake = 0f;
            if (_jabFlash >= 0f)
            {
                _jabFlash += dt;
                if (!Sense.ReducedMotion) shake = Mathf.Sin(_jabFlash * 90f) * 6f * (1f - Mathf.Clamp01(_jabFlash / 0.12f));
                if (_jabFlash > 0.12f) _jabFlash = -1f;
            }

            _shield.rectTransform.localScale = new Vector3(scale, scale, 1f);
            _shield.rectTransform.anchoredPosition = new Vector2(shake, 12f);
            _shieldEdge.rectTransform.localScale = _shield.rectTransform.localScale;
            _shieldEdge.rectTransform.anchoredPosition = _shield.rectTransform.anchoredPosition;
            _shield.color = _jabFlash >= 0f ? Color.Lerp(Theme.Danger, Theme.Ivory, 0.35f) : meter >= 1f ? Theme.Gold : good ? Color.Lerp(Theme.Gold, Theme.Amber, 0.35f) : Color.Lerp(Theme.Teal, Theme.Ivory, 0.25f);
            Draw.Alpha(_shieldGlow, good ? Theme.Gold : Theme.Ivory, 0.12f + 0.3f * meter);
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_flurry == null || _flurry.IsDone || e.Action.Kind != ActionKind.Press) return;
            _pop = 0f;
            S.Feedback.Play(Sfx.Tek, 0.3f, 1f + 0.04f * Mathf.Min(10, _flurry.Presses));
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            bool perfect = verdict.Judgement == StrikeJudgement.Perfect;
            Color c = !verdict.Landed ? Theme.Danger : perfect ? Theme.Gold : Theme.Ivory;
            _bursts.Fire(Vector2.zero, MeterRadius * 0.6f, MeterRadius * (perfect ? 1.7f : 1.35f), c, perfect ? 0.45f : 0.32f, perfect ? 16f : 9f);
            if (perfect) _bursts.Rays(Vector2.zero, MeterRadius, MeterRadius * 1.9f, Theme.GoldPale, 14, 0.4f, 64f);
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            sub = null;
            if (verdict.Judgement == StrikeJudgement.Perfect)
            {
                style = JudgementStyle.Perfect;
                main = "PERFECT";
                sub = "GUARD";
            }
            else if (verdict.Landed)
            {
                style = JudgementStyle.Good;
                main = "BLOCKED";
            }
            else
            {
                style = JudgementStyle.Miss;
                main = "MISS";
                sub = "GUARD BROKEN";
            }

            return true;
        }

        protected override void OnUnbind()
        {
            _flurry = null;
            _bursts.Clear();
        }
    }
}
