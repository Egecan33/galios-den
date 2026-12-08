using GaliosDen.Core.Combat;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Treasure Chest: a dial over the chest's lock. The pick sweeps round it
    /// as a needle; the current pin's sweet spot is an arc (ivory for Good,
    /// gold for Perfect) that brightens while the needle is inside it. Set
    /// pins fill the keyhole pips, picks left sit beside them, and the time
    /// runs out round the rim. A set pin rings a rising note; a wrong tap
    /// snaps a pick with a red crack.
    /// </summary>
    public sealed class LockpickView : MinigameView
    {
        private const float DialRadius = 230f;
        private const float SweetRadius = DialRadius - 46f;
        private const int MaxPicks = 4;

        private RectTransform _backRoot;
        private RectTransform _cueRoot;
        private Image _face;
        private ArcGraphic _rim;
        private ArcGraphic _ticks;
        private Image _keyhole;
        private ArcGraphic _timer;
        private ArcGraphic _good;
        private ArcGraphic _perfect;
        private RectTransform _needle;
        private Image _needleBar;
        private Image _needleTip;
        private Image _hub;
        private PipRow _pins;
        private readonly Image[] _picks = new Image[MaxPicks];
        private RingBursts _bursts;

        private Lockpick _lock;
        private Vector2 _center;
        private int _pinsSet;
        private int _picksLeft;
        private float _sweetPop = -1f;
        private float _shake = -1f;
        private float _jab = -1f;

        protected override MinigameId Id => MinigameId.Lockpick;

        public override Vector2 JudgeAnchor => new Vector2(_center.x, Mathf.Min(_center.y + DialRadius + 120f, 620f));

        protected override string Subtitle(ChallengeVerdict verdict)
        {
            if (verdict.Landed) return "UNLOCKED";
            return verdict.Judgement == StrikeJudgement.Late ? "TOO SLOW" : "THE CHEST BITES";
        }

        protected override void OnBuild()
        {
            _backRoot = Draw.Group(Back, "Dial");
            _cueRoot = Draw.Group(Cues, "Dial");

            _face = Draw.Image(_backRoot, "Face", ChallengeSprites.Dot, ChallengeTheme.Obsidian, Vector2.zero, Vector2.one * (DialRadius * 2f + 40f));
            _rim = Draw.Arc(_backRoot, "Rim", DialRadius, 10f, Color.white);
            _ticks = Draw.Arc(_backRoot, "Ticks", DialRadius - 18f, 12f, Color.white);
            _ticks.Dashes = 24;
            _ticks.DashFill = 0.12f;
            _keyhole = Draw.Image(_backRoot, "Keyhole", ChallengeSprites.Keyhole, Color.white, Vector2.zero, new Vector2(88f, 88f));
            _pins = new PipRow(_backRoot, "Pin", 6, ChallengeSprites.Keyhole, 54f);
            for (int i = 0; i < MaxPicks; i++)
            {
                _picks[i] = Draw.Sliced(_backRoot, "Pick" + i, Color.white, Vector2.zero, new Vector2(12f, 64f));
                _picks[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, -24f);
            }

            _timer = Draw.Arc(_cueRoot, "Timer", DialRadius + 26f, 9f, Color.white);
            _good = Draw.Arc(_cueRoot, "Good", SweetRadius, 50f, Color.white);
            _perfect = Draw.Arc(_cueRoot, "Perfect", SweetRadius, 50f, Color.white);
            _needle = Draw.Group(_cueRoot, "Needle");
            _needleBar = Draw.Sliced(_needle, "Bar", Color.white, Vector2.zero, new Vector2(16f, DialRadius - 24f));
            _needleBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            _needleTip = Draw.Image(_needle, "Tip", ChallengeSprites.Diamond, Color.white, new Vector2(0f, DialRadius - 22f), new Vector2(40f, 40f));
            _hub = Draw.Image(_cueRoot, "Hub", ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(52f, 52f));
            _bursts = new RingBursts(_cueRoot, "Burst", 4);
        }

        protected override void OnBind()
        {
            _lock = (Lockpick)Challenge;
            var room = Room;
            _center = RoomPoint(room != null ? room.Lock : null, new Vector2(0f, 120f));
            _center.x = Mathf.Clamp(_center.x, -ActionSpace.HalfWidth + DialRadius + 40f, ActionSpace.HalfWidth - DialRadius - 40f);
            _center.y = Mathf.Clamp(_center.y, -560f, 400f);
            _backRoot.anchoredPosition = _center;
            _cueRoot.anchoredPosition = _center;

            _pinsSet = _lock.PinsSet;
            _picksLeft = _lock.PicksLeft;
            _sweetPop = 0f;
            _shake = -1f;
            _jab = -1f;
            _bursts.Clear();

            _rim.color = ChallengeTheme.Fade(Theme.Ivory, 0.55f);
            _ticks.color = ChallengeTheme.Fade(Theme.Ivory, 0.3f);
            _keyhole.color = ChallengeTheme.Fade(Theme.Gold, 0.55f);
            _needleBar.color = Theme.Ivory;
            _needleTip.color = Theme.GoldPale;
            _hub.color = Theme.Amber;

            float rowY = -DialRadius - 70f;
            _pins.Layout(_lock.PinCount, new Vector2(-40f, rowY), 64f);
            _pins.Set(_pinsSet, Theme.Gold, ChallengeTheme.Fade(Theme.Ivory, 0.3f));
            float picksX = -40f + (_lock.PinCount * 0.5f) * 64f + 48f;
            for (int i = 0; i < MaxPicks; i++)
            {
                bool used = i < _lock.PicksLeft;
                Draw.Show(_picks[i], used);
                _picks[i].rectTransform.anchoredPosition = new Vector2(picksX + i * 30f, rowY);
                _picks[i].color = Theme.Ivory;
            }

            PlaceSweetSpot();
        }

        private void PlaceSweetSpot()
        {
            if (_lock.PinsSet >= _lock.PinCount)
            {
                Draw.Show(_good, false);
                Draw.Show(_perfect, false);
                return;
            }

            float sweet = (float)_lock.SweetSpots[_lock.PinsSet];
            float good = (float)_lock.GoodDegrees;
            float perfect = (float)_lock.PerfectDegrees;
            Draw.Show(_good, true);
            Draw.Show(_perfect, true);
            _good.StartAngle = sweet - good;
            _good.Sweep = good * 2f;
            _perfect.StartAngle = sweet - perfect;
            _perfect.Sweep = perfect * 2f;
            _sweetPop = 0f;
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            _pins.Tick(dt);
            if (_lock == null || Challenge == null) return;

            if (_lock.PinsSet != _pinsSet)
            {
                for (int i = _pinsSet; i < _lock.PinsSet; i++) PinSet(i);
                _pinsSet = _lock.PinsSet;
                _pins.Set(_pinsSet, Theme.Gold, ChallengeTheme.Fade(Theme.Ivory, 0.3f));
                PlaceSweetSpot();
            }

            if (_lock.PicksLeft < _picksLeft)
            {
                for (int i = _lock.PicksLeft; i < _picksLeft && i < MaxPicks; i++) _picks[i].color = ChallengeTheme.Fade(Theme.Danger, 0.35f);
                _picksLeft = _lock.PicksLeft;
                Snap();
            }

            // The needle.
            float angle = (float)_lock.PickAngle;
            float wobble = 0f;
            if (_shake >= 0f)
            {
                _shake += dt;
                wobble = Mathf.Sin(_shake * 70f) * 9f * (1f - Mathf.Clamp01(_shake / 0.35f));
                if (_shake > 0.35f) _shake = -1f;
            }

            _needle.localEulerAngles = new Vector3(0f, 0f, -(angle + wobble));
            float jab = 1f;
            if (_jab >= 0f)
            {
                _jab += dt;
                jab = 1f + 0.12f * Mathf.Sin(Mathf.Clamp01(_jab / 0.14f) * Mathf.PI);
                if (_jab > 0.14f) _jab = -1f;
            }

            _needle.localScale = new Vector3(jab, jab, 1f);

            // The sweet spot brightens while the needle is inside it.
            if (_lock.PinsSet < _lock.PinCount)
            {
                double off = Distance(angle, _lock.SweetSpots[_lock.PinsSet]);
                bool inGood = off <= _lock.GoodDegrees;
                bool inPerfect = off <= _lock.PerfectDegrees;
                float pop = 1f;
                if (_sweetPop >= 0f)
                {
                    _sweetPop += dt;
                    float k = Mathf.Clamp01(_sweetPop / 0.25f);
                    pop = Draw.EaseOutBack(k);
                    if (k >= 1f) _sweetPop = -1f;
                }

                _good.Thickness = 50f * pop;
                _perfect.Thickness = (Sense.EagleEye ? 58f : 50f) * pop;
                _good.color = ChallengeTheme.Fade(inGood ? Theme.GoldPale : Theme.Ivory, inGood ? 0.6f : 0.32f);
                _perfect.color = ChallengeTheme.Fade(Theme.Gold, inPerfect ? 1f : Sense.EagleEye ? 0.9f : 0.7f);
                _needleTip.color = inGood ? Theme.Gold : Theme.GoldPale;
            }

            // The time, round the rim.
            float left = _lock.TimeLimit > 0 ? (float)(_lock.TimeLeft / _lock.TimeLimit) : 0f;
            _timer.Sweep = 360f * left;
            _timer.color = left < 0.25f ? Theme.Danger : ChallengeTheme.Fade(Theme.Ivory, 0.8f);
        }

        private void PinSet(int pin)
        {
            float sweet = (float)_lock.SweetSpots[pin] * Mathf.Deg2Rad;
            var at = new Vector2(Mathf.Sin(sweet), Mathf.Cos(sweet)) * SweetRadius;
            _bursts.Fire(at, 16f, 90f, Theme.Gold, 0.35f, 10f);
            _bursts.Fire(Vector2.zero, 40f, DialRadius, ChallengeTheme.Fade(Theme.GoldPale, 0.6f), 0.3f, 6f);
            S.Feedback.Play(Sfx.Tink, 0.75f, 1f + 0.08f * pin);
            S.Feedback.Note(2 * (pin + 1), 0.6f);
            var room = Room;
            if (room != null) Light(room.Lock, Theme.Gold, 0.9f);
        }

        private void Snap()
        {
            _shake = 0f;
            float a = (float)_lock.PickAngle * Mathf.Deg2Rad;
            var tip = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (DialRadius - 22f);
            _bursts.Fire(tip, 10f, 70f, Theme.Danger, 0.3f, 8f);
            S.Feedback.Play(Sfx.Shatter, 0.55f, 1.3f);
            S.Overlay.Flash(Theme.Danger, 0.3f, 0.25f);
            if (_lock.PicksLeft > 0)
                S.Popups.Show(JudgementStyle.Info, "SNAP!", _lock.PicksLeft == 1 ? "LAST PICK" : null, JudgeAnchor, 0.8f);
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (e.Action.Kind == ActionKind.Press) _jab = 0f;
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            base.OnJudged(verdict, index);
            var c = verdict.Judgement == StrikeJudgement.Perfect ? Theme.Gold : verdict.Landed ? Theme.Ivory : Theme.Danger;
            _bursts.Fire(Vector2.zero, DialRadius * 0.5f, DialRadius * 1.4f, c, 0.45f, 14f);
        }

        protected override void OnUnbind()
        {
            _lock = null;
            _bursts.Clear();
        }

        private static double Distance(double a, double b)
        {
            double apart = (a - b) % 360.0;
            if (apart < 0) apart += 360.0;
            return System.Math.Min(apart, 360.0 - apart);
        }
    }
}
