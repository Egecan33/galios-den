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
    /// Pitch and the Bard. The arrow to answer now is a gold tile with a dark
    /// arrow, the ones behind it wait small and dark; a landed tile leaves
    /// with a cut the way it was swiped, a longer one for each in a row.
    /// </summary>
    public sealed class SlashChainView : ChallengeView
    {
        private const int MaxBeats = 6;
        private const float TrackY = -40f;
        private const float LineX = -280f;
        private const float Speed = 760f;
        private const float EdgeX = 500f;
        private const float ResultSeconds = 0.32f;
        private const float LaneHeight = 172f;
        private const float SocketSize = 176f;
        private const int Cuts = 3;
        private const float CutSeconds = 0.26f;

        /// <summary>Steps of the Hicaz scale that sit well over the tonic each landed slash plays.</summary>
        private static readonly int[] Climb = { 0, 2, 4, 7, 7, 7 };

        private readonly Image[] _plates = new Image[MaxBeats];
        private readonly Image[] _arrows = new Image[MaxBeats];
        private readonly Image[] _pips = new Image[MaxBeats];
        private readonly float[] _resultAge = new float[MaxBeats];
        private readonly float[] _resultX = new float[MaxBeats];
        private readonly Vector2[] _leave = new Vector2[MaxBeats];
        private readonly float[] _scale = new float[MaxBeats];
        private readonly LineGraphic[] _cuts = new LineGraphic[Cuts];
        private readonly float[] _cutAge = new float[Cuts];
        private readonly float[] _cutWidth = new float[Cuts];
        private int _nextCut;
        private int _run;
        private float _strikeGlow;
        private Image _track;
        private Image _laneTop;
        private Image _laneFoot;
        private Image _socket;
        private Image _socketBed;
        private Image _markTop;
        private Image _markFoot;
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

        public override Vector2 JudgeAnchor => new Vector2(LineX + Drift, TrackY + 160f);

        private float Drift => Sense != null ? Sense.Drift(Age) : 0f;

        private bool HeavyStyle => _chain != null && _chain.Style.HitScale > 1.0;

        protected override void OnBuild()
        {
            // The lane runs in from past the right edge and ends in a round cap behind the strike mark.
            _track = Draw.Sliced(Back, "Track", ChallengeTheme.Plate, new Vector2(110f, TrackY), new Vector2(1000f, LaneHeight));
            _laneTop = Draw.Image(Back, "LaneTop", null, Color.white, new Vector2(124f, TrackY + LaneHeight * 0.5f - 2f), new Vector2(972f, 4f));
            _laneFoot = Draw.Image(Back, "LaneFoot", null, Color.white, new Vector2(124f, TrackY - LaneHeight * 0.5f + 2f), new Vector2(972f, 4f));
            _mirrored = Draw.Text(S.Ui, Back, "Mirrored", "MIRRORED", 32f, Color.white, new Vector2(LineX, TrackY - 142f), new Vector2(300f, 44f), 0.2f);
            for (int i = 0; i < MaxBeats; i++)
                _pips[i] = Draw.Image(Back, "Pip" + i, ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(22f, 22f));

            _line = Draw.Group(Cues, "Line");
            // The socket a tile fills on its beat; the timing bands lie inside it.
            _socket = Draw.Sliced(_line, "Socket", Color.white, Vector2.zero, new Vector2(SocketSize, SocketSize));
            _socketBed = Draw.Sliced(_line, "SocketBed", ChallengeTheme.Obsidian, Vector2.zero, new Vector2(SocketSize - 10f, SocketSize - 10f));
            _goodBand = Draw.Image(_line, "Good", null, Color.white, Vector2.zero, new Vector2(60f, 168f));
            _perfectBand = Draw.Image(_line, "Perfect", null, Color.white, Vector2.zero, new Vector2(30f, 168f));
            _strike = Draw.Image(_line, "Strike", null, Color.white, Vector2.zero, new Vector2(8f, 196f));
            _markTop = Draw.Image(_line, "MarkTop", ChallengeSprites.Spike, Color.white, new Vector2(0f, 112f), new Vector2(46f, 40f));
            _markTop.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
            _markFoot = Draw.Image(_line, "MarkFoot", ChallengeSprites.Spike, Color.white, new Vector2(0f, -112f), new Vector2(46f, 40f));
            for (int i = 0; i < MaxBeats; i++)
            {
                _plates[i] = Draw.Sliced(Cues, "Plate" + i, ChallengeTheme.Obsidian, Vector2.zero, new Vector2(136f, 136f));
                _arrows[i] = Draw.Image(_plates[i].rectTransform, "Arrow", ChallengeSprites.Arrow, Color.white, Vector2.zero, new Vector2(96f, 96f));
            }

            for (int i = 0; i < Cuts; i++)
            {
                _cuts[i] = Draw.Line(Cues, "Cut" + i, 20f, Color.white, 2);
                _cuts[i].TailAlpha = 0.05f;
                _cutAge[i] = -1f;
            }

            _bursts = new RingBursts(Cues, "Burst", 6);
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
            _run = 0;
            _nextCut = 0;
            _strikeGlow = 0f;
            for (int i = 0; i < Cuts; i++)
            {
                _cutAge[i] = -1f;
                Draw.Show(_cuts[i], false);
            }

            // Time maps to distance: the bands are the windows around the line.
            var w = _chain.Windows;
            SetBand(_goodBand, w.GoodEarly, w.GoodLate);
            SetBand(_perfectBand, w.PerfectEarly, w.PerfectLate);
            _goodBand.color = ChallengeTheme.Fade(Theme.Ivory, 0.16f);
            _perfectBand.color = ChallengeTheme.Fade(Theme.Gold, Sense.EagleEye ? 0.8f : 0.5f);
            _track.color = ChallengeTheme.Plate;
            _laneTop.color = _laneFoot.color = ChallengeTheme.Fade(Theme.Gold, 0.55f);
            _socket.color = Theme.Pick(ChallengeTheme.Rim);
            _socketBed.color = Socket;

            Draw.Show(_mirrored, Sense.MirrorHanded);
            Draw.Plain(_mirrored, Theme.Teal);

            bool heavy = HeavyStyle;
            float plate = heavy ? 152f : 140f;
            for (int i = 0; i < MaxBeats; i++)
            {
                bool used = i < _count;
                Draw.Show(_plates[i], used);
                Draw.Show(_pips[i], used && Sense.BeatPips);
                _resultAge[i] = -1f;
                if (!used) continue;
                _plates[i].rectTransform.sizeDelta = new Vector2(plate, plate);
                _scale[i] = i == 0 ? 1f : 0.78f;
                _leave[i] = Vector2.zero;
                _plates[i].rectTransform.localScale = new Vector3(_scale[i], _scale[i], 1f);
                _arrows[i].rectTransform.sizeDelta = new Vector2(plate * 0.74f, plate * 0.74f);
                _arrows[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, Draw.ArrowAngle(_chain.Arrows[i]));
                _pips[i].rectTransform.anchoredPosition = new Vector2(LineX + (i - (_count - 1) * 0.5f) * 38f, TrackY - 184f);
            }
        }

        private static void SetBand(Image band, double early, double late)
        {
            float width = (float)(early + late) * Speed;
            band.rectTransform.sizeDelta = new Vector2(Mathf.Max(6f, width), SocketSize - 26f);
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
            TickCuts(dt);

            // The mark answers each landed slash, brighter the longer the row.
            _strikeGlow = Mathf.MoveTowards(_strikeGlow, 0f, dt * 3.2f);
            var mark = Color.Lerp(Theme.Gold, Theme.GoldPale, _strikeGlow);
            _strike.color = ChallengeTheme.Fade(mark, 0.85f);
            _markTop.color = _markFoot.color = mark;
            float reach = 112f + (Sense.ReducedMotion ? 0f : 16f * _strikeGlow);
            _markTop.rectTransform.anchoredPosition = new Vector2(0f, reach);
            _markFoot.rectTransform.anchoredPosition = new Vector2(0f, -reach);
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
                if (result.HasValue && _resultAge[i] < 0f) Resolve(i, result.Value, now);

                if (_resultAge[i] >= 0f)
                {
                    _resultAge[i] += dt;
                    float k = Mathf.Clamp01(_resultAge[i] / ResultSeconds);
                    bool landed = result.HasValue && result.Value.Lands();
                    bool perfect = result.HasValue && result.Value == StrikeJudgement.Perfect;
                    var at = new Vector2(_resultX[i], TrackY);
                    if (landed) at += _leave[i] * (Sense.ReducedMotion ? 0f : 190f * Draw.EaseOutCubic(k));
                    else at.y -= 90f * k * k;
                    plate.rectTransform.anchoredPosition = at;
                    float s = landed ? 1.12f - 0.3f * k : 1f - 0.15f * k;
                    plate.rectTransform.localScale = new Vector3(s, s, 1f);
                    plate.rectTransform.localEulerAngles = new Vector3(0f, 0f, landed || Sense.ReducedMotion ? 0f : -16f * k);
                    Draw.Alpha(plate, perfect ? Theme.GoldPale : landed ? Theme.Ivory : Theme.Danger, 1f - k * k);
                    Draw.Alpha(_arrows[i], ChallengeTheme.Obsidian, 1f - k);
                    Draw.Show(plate, k < 1f);
                    continue;
                }

                float x = LineX + (float)(beats[i] - now) * Speed;
                float appear = Mathf.Clamp01((EdgeX + 60f - x) / 90f);
                float progress = Mathf.Clamp01(1f - (float)(beats[i] - now) / approach);
                float alpha = appear * Sense.CueAlpha(progress);
                plate.rectTransform.anchoredPosition = new Vector2(x, TrackY);
                Draw.Show(plate, alpha > 0.001f);

                // The one to answer now is lit and full size; the rest wait small and dark behind it.
                bool next = i == _chain.NextBeat;
                _scale[i] = Mathf.MoveTowards(_scale[i], next ? 1f : 0.78f, dt * 2.6f);
                plate.rectTransform.localScale = new Vector3(_scale[i], _scale[i], 1f);
                plate.rectTransform.localEulerAngles = Vector3.zero;
                float lit = Mathf.InverseLerp(0.78f, 1f, _scale[i]);
                float wait = i - _chain.NextBeat > 1 ? 0.6f : 0.85f;
                Draw.Alpha(plate, Color.Lerp(Lining, heavy ? Theme.Amber : Theme.Gold, lit), alpha);
                Draw.Alpha(_arrows[i], Color.Lerp(ChallengeTheme.Fade(heavy ? Theme.Amber : Theme.Ivory, wait), Shade, lit), alpha);
            }
        }

        /// <summary>A waiting tile: a shade lighter than the lane it slides in.</summary>
        private static readonly Color Lining = new Color(0.2f, 0.14f, 0.27f, 1f);

        private static readonly Color Socket = new Color(0.1f, 0.06f, 0.14f, 1f);

        private static readonly Color Shade = new Color(0.09f, 0.045f, 0.12f, 1f);

        /// <summary>A judged tile: where it leaves to, its ring, and the cut through it. Slashes landed in a row grow both.</summary>
        private void Resolve(int i, StrikeJudgement judgement, double now)
        {
            _resultAge[i] = 0f;
            _resultX[i] = Mathf.Clamp(LineX + (float)(_chain.BeatTimes[i] - now) * Speed, LineX - 120f, LineX + 140f);
            bool landed = judgement.Lands();
            bool perfect = judgement == StrikeJudgement.Perfect;
            var at = new Vector2(_resultX[i], TrackY);
            if (!landed)
            {
                _run = 0;
                _bursts.Fire(at, 50f, 90f, Theme.Danger, 0.3f, 7f);
                return;
            }

            _leave[i] = GestureInput.Heading(_chain.ExpectedSwipes[i]);
            float grow = Mathf.Min(_run, 5) * 22f;
            Color c = perfect ? Theme.Gold : Theme.Ivory;
            _bursts.Fire(at, 60f, 140f + grow, c, 0.32f, perfect ? 13f : 8f);
            Cut(at, _leave[i], 150f + grow, perfect ? Theme.GoldPale : Theme.Ivory, perfect ? 26f : 18f);
            _strikeGlow = 1f;

            // A Perfect already climbs the scale by itself; a row of good hits climbs here.
            if (!perfect && _run > 0) S.Feedback.Note(Climb[Mathf.Min(_run, Climb.Length - 1)], 0.3f);
            _run++;
        }

        private void Cut(Vector2 at, Vector2 dir, float reach, Color color, float width)
        {
            int i = _nextCut++ % Cuts;
            var cut = _cuts[i];
            cut.Clear();
            cut.Add(at - dir * reach);
            cut.Add(at + dir * (reach + 60f));
            cut.color = color;
            cut.Width = width;
            _cutAge[i] = 0f;
            _cutWidth[i] = width;
            Draw.Show(cut, true);
        }

        private void TickCuts(float dt)
        {
            for (int i = 0; i < Cuts; i++)
            {
                if (_cutAge[i] < 0f) continue;
                _cutAge[i] += dt;
                float k = _cutAge[i] / CutSeconds;
                if (k >= 1f)
                {
                    _cutAge[i] = -1f;
                    Draw.Show(_cuts[i], false);
                    continue;
                }

                _cuts[i].Width = Mathf.Lerp(_cutWidth[i], 3f, k);
                var c = _cuts[i].color;
                c.a = 1f - k * k;
                _cuts[i].color = c;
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
