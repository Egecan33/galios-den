using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Gestures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// The hero's slash chain (Standard, Light and Heavy): arrow plates slide
    /// along a track to a strike line on the darbuka's beat; swipe each one's
    /// way as it crosses. Time maps to distance, so the gold band around the
    /// line is the Perfect window and the pale band the Good one. Arrows are
    /// drawn as shown; a Mirror-Handed heir gets a MIRRORED tag and swipes
    /// them the other way. A Seasick heir's line drifts; an Eagle Eye pings
    /// just before each beat; beat pips light under the line for Perfect
    /// Pitch and the Bard.
    /// </summary>
    public sealed class SlashChainView : ChallengeView
    {
        private const int MaxBeats = 6;
        private const float TrackY = -40f;
        private const float LineX = -280f;
        private const float Speed = 760f;
        private const float EdgeX = 500f;
        private const float ResultSeconds = 0.32f;

        private readonly Image[] _plates = new Image[MaxBeats];
        private readonly Image[] _arrows = new Image[MaxBeats];
        private readonly Image[] _pips = new Image[MaxBeats];
        private readonly float[] _resultAge = new float[MaxBeats];
        private readonly float[] _resultX = new float[MaxBeats];
        private Image _track;
        private RectTransform _line;
        private Image _goodBand;
        private Image _perfectBand;
        private Image _strike;
        private TextMeshProUGUI _mirrored;
        private RingBursts _bursts;

        private AttackChain _chain;
        private int _count;
        private int _beat;
        private bool _countIn;
        private int _pinged;
        private bool _swipePending;
        private int _swipeBeat;
        private SwipeDirection _swipeDir;
        private int _wordIndex;
        private string _wordSub;

        public override ChallengeTurn Turn => ChallengeTurn.Offense;

        public override InputKind Input => InputKind.Swipe;

        public override Vector2 JudgeAnchor => new Vector2(LineX + Drift, TrackY + 160f + (_wordIndex % 2) * 80f);

        private float Drift => Sense != null ? Sense.Drift(Age) : 0f;

        private bool HeavyStyle => _chain != null && _chain.Style.HitScale > 1.0;

        protected override void OnBuild()
        {
            _track = Draw.Sliced(Back, "Track", ChallengeTheme.ObsidianSoft, new Vector2(110f, TrackY), new Vector2(940f, 176f));
            _mirrored = Draw.Text(S.Ui, Back, "Mirrored", "MIRRORED", 28f, Color.white, new Vector2(LineX, TrackY - 128f), new Vector2(300f, 40f), 0.2f);
            for (int i = 0; i < MaxBeats; i++)
                _pips[i] = Draw.Image(Back, "Pip" + i, ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(22f, 22f));

            _line = Draw.Group(Cues, "Line");
            _goodBand = Draw.Image(_line, "Good", null, Color.white, Vector2.zero, new Vector2(60f, 168f));
            _perfectBand = Draw.Image(_line, "Perfect", null, Color.white, Vector2.zero, new Vector2(30f, 168f));
            _strike = Draw.Image(_line, "Strike", null, Color.white, Vector2.zero, new Vector2(8f, 200f));
            for (int i = 0; i < MaxBeats; i++)
            {
                _plates[i] = Draw.Sliced(Cues, "Plate" + i, ChallengeTheme.Obsidian, Vector2.zero, new Vector2(136f, 136f));
                _arrows[i] = Draw.Image(_plates[i].rectTransform, "Arrow", ChallengeSprites.Arrow, Color.white, Vector2.zero, new Vector2(96f, 96f));
            }

            _bursts = new RingBursts(Cues, "Burst", 5);
        }

        protected override void OnBind()
        {
            _chain = (AttackChain)Challenge;
            _count = Mathf.Min(MaxBeats, _chain.BeatTimes.Count);
            _beat = 0;
            _pinged = 0;
            _countIn = false;
            _swipePending = false;
            _wordIndex = 0;
            _wordSub = null;
            _bursts.Clear();

            // Time maps to distance: the bands are the windows around the line.
            var w = _chain.Windows;
            SetBand(_goodBand, w.GoodEarly, w.GoodLate);
            SetBand(_perfectBand, w.PerfectEarly, w.PerfectLate);
            _goodBand.color = ChallengeTheme.Fade(Theme.Ivory, 0.18f);
            _perfectBand.color = ChallengeTheme.Fade(Theme.Gold, Sense.EagleEye ? 0.75f : 0.5f);
            _strike.color = Theme.GoldPale;
            _track.color = ChallengeTheme.ObsidianSoft;

            Draw.Show(_mirrored, Sense.MirrorHanded);
            Draw.Plain(_mirrored, Theme.Teal);

            bool heavy = HeavyStyle;
            float plate = heavy ? 156f : 136f;
            for (int i = 0; i < MaxBeats; i++)
            {
                bool used = i < _count;
                Draw.Show(_plates[i], used);
                Draw.Show(_pips[i], used && Sense.BeatPips);
                _resultAge[i] = -1f;
                if (!used) continue;
                _plates[i].rectTransform.sizeDelta = new Vector2(plate, plate);
                _plates[i].rectTransform.localScale = Vector3.one;
                _arrows[i].rectTransform.sizeDelta = new Vector2(plate * 0.72f, plate * 0.72f);
                _arrows[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, Draw.ArrowAngle(_chain.Arrows[i]));
                _pips[i].rectTransform.anchoredPosition = new Vector2(LineX + (i - (_count - 1) * 0.5f) * 38f, TrackY - 170f);
            }
        }

        private static void SetBand(Image band, double early, double late)
        {
            float width = (float)(early + late) * Speed;
            band.rectTransform.sizeDelta = new Vector2(Mathf.Max(6f, width), 168f);
            band.rectTransform.anchoredPosition = new Vector2((float)(early - late) * Speed * 0.5f, 0f);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_chain == null) return;
            double now = _chain.Elapsed;
            float drift = Drift;
            _line.anchoredPosition = new Vector2(LineX + drift, TrackY);
            TickBeats(now);
            TickPlates(now, dt);
        }

        /// <summary>The darbuka counts in and strikes each beat; the pips (when shown) light with it.</summary>
        private void TickBeats(double now)
        {
            var beats = _chain.BeatTimes;
            if (!_countIn && now >= beats[0] - _chain.BeatSpacing)
            {
                _countIn = true;
                if (beats[0] - _chain.BeatSpacing >= 0) S.Feedback.Drum(false, 0.45f);
            }

            while (_beat < _count && now >= beats[_beat])
            {
                S.Feedback.Drum(_beat == 0 || HeavyStyle, 0.6f);
                _beat++;
            }

            if (Sense.EagleEye)
            {
                while (_pinged < _count && now >= beats[_pinged] - 0.12)
                {
                    if (!_chain.Results[_pinged].HasValue)
                        _bursts.Fire(new Vector2(LineX + Drift, TrackY), 40f, 110f, ChallengeTheme.Fade(Theme.Gold, 0.8f), 0.2f, 5f);
                    _pinged++;
                }
            }

            if (!Sense.BeatPips) return;
            for (int i = 0; i < _count; i++)
            {
                bool lit = i < _beat;
                _pips[i].color = lit ? Theme.Gold : ChallengeTheme.Fade(Theme.Ivory, 0.3f);
            }
        }

        private void TickPlates(double now, float dt)
        {
            var beats = _chain.BeatTimes;
            var results = _chain.Results;
            float approach = (EdgeX - LineX) / Speed;
            bool heavy = HeavyStyle;
            for (int i = 0; i < _count; i++)
            {
                var plate = _plates[i];
                var result = results[i];
                if (result.HasValue && _resultAge[i] < 0f)
                {
                    _resultAge[i] = 0f;
                    _resultX[i] = Mathf.Clamp(LineX + (float)(beats[i] - now) * Speed, LineX - 120f, LineX + 140f);
                    bool landed = result.Value.Lands();
                    Color c = result.Value == StrikeJudgement.Perfect ? Theme.Gold : landed ? Theme.Ivory : Theme.Danger;
                    _bursts.Fire(new Vector2(_resultX[i], TrackY), 50f, landed ? 130f : 90f, c, 0.3f, result.Value == StrikeJudgement.Perfect ? 12f : 7f);
                }

                if (_resultAge[i] >= 0f)
                {
                    _resultAge[i] += dt;
                    float k = Mathf.Clamp01(_resultAge[i] / ResultSeconds);
                    bool landed = result.HasValue && result.Value.Lands();
                    bool perfect = result.HasValue && result.Value == StrikeJudgement.Perfect;
                    float y = landed ? TrackY + 40f * k : TrackY - 70f * k * k;
                    plate.rectTransform.anchoredPosition = new Vector2(_resultX[i], y);
                    float s = landed ? 1f + 0.35f * Mathf.Sin(k * Mathf.PI) : 1f;
                    plate.rectTransform.localScale = new Vector3(s, s, 1f);
                    Draw.Alpha(plate, perfect ? Theme.Gold : landed ? Theme.Ivory : Theme.Danger, 0.9f * (1f - k));
                    Draw.Alpha(_arrows[i], ChallengeTheme.Obsidian, 1f - k);
                    Draw.Show(plate, k < 1f);
                    continue;
                }

                float x = LineX + (float)(beats[i] - now) * Speed;
                float appear = Mathf.Clamp01((EdgeX + 60f - x) / 90f);
                float progress = Mathf.Clamp01(1f - (float)(beats[i] - now) / approach);
                float alpha = appear * Sense.CueAlpha(progress);
                plate.rectTransform.anchoredPosition = new Vector2(x, TrackY);
                plate.rectTransform.localScale = Vector3.one;
                Draw.Show(plate, alpha > 0.001f);
                bool next = i == _chain.NextBeat;
                Draw.Alpha(plate, ChallengeTheme.Obsidian, alpha);
                Draw.Alpha(_arrows[i], heavy ? Theme.Amber : next ? Theme.GoldPale : Theme.Ivory, alpha);
            }
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_chain == null || _chain.IsDone || e.Action.Kind != ActionKind.Swipe) return;

            // Seen before the chain judges it: the same beat AttackChain picks (the nearest pending one).
            int nearest = _chain.NextBeat;
            if (nearest >= _count) return;
            double now = _chain.Elapsed;
            var beats = _chain.BeatTimes;
            for (int i = nearest + 1; i < _count; i++)
            {
                if (System.Math.Abs(now - beats[i]) < System.Math.Abs(now - beats[nearest])) nearest = i;
            }

            _swipePending = true;
            _swipeBeat = nearest;
            _swipeDir = e.Action.Direction;
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            _wordIndex = index;
            _wordSub = null;
            if (!_swipePending || index != _swipeBeat) return;
            _swipePending = false;

            bool rightWay = _swipeDir == _chain.ExpectedSwipes[index];
            if (!verdict.Landed)
            {
                if (rightWay && _chain.Slips[index]) _wordSub = "SLIP";
                else if (!rightWay) _wordSub = "WRONG WAY";
            }

            S.Feedback.HeroSlash(_swipeDir, HeavyStyle, verdict.Landed, verdict.Judgement == StrikeJudgement.Perfect);
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            ChallengeWords.Default(Turn, verdict, out style, out main, out sub);
            if (!verdict.Landed && index == _wordIndex && _wordSub != null) sub = _wordSub;
            return true;
        }

        protected override void OnUnbind()
        {
            _chain = null;
            _bursts.Clear();
        }
    }
}
