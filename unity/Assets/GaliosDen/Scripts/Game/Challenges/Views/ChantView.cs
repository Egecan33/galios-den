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
    /// Chant: the enemy drums a rhythm, then the hero taps it back. Both rows
    /// share one time axis, so the rhythm is something to read as well as
    /// hear: a Tone-Deaf heir hears nothing and still sees every beat. The
    /// first tap anchors the answer; each later tap lands as a dot next to
    /// the ring where it belonged, gold when it is within the Perfect error.
    /// Each drum stroke flares its drum with a ring (gold for the opening dum),
    /// so the rhythm plays as well with the sound off; the music steps back
    /// while the chant lasts.
    /// </summary>
    public sealed class ChantView : ChallengeView
    {
        private const int MaxBeats = 6;
        private const float RowWidth = 720f;

        private readonly Image[] _demo = new Image[MaxBeats];
        private readonly ArcGraphic[] _targets = new ArcGraphic[MaxBeats];
        private readonly Image[] _taps = new Image[MaxBeats];
        private readonly float[] _tapPop = new float[MaxBeats];
        private readonly double[] _tapTimes = new double[MaxBeats];
        private readonly float[] _demoPop = new float[MaxBeats];
        private Image _demoPlate;
        private Image _responsePlate;
        private Image _captionPlate;
        private Image _demoLine;
        private Image _responseLine;
        private Image _demoHead;
        private Image _responseHead;
        private Image _timeBack;
        private Image _timeFill;
        private TextMeshProUGUI _caption;
        private TextMeshProUGUI _accuracy;
        private RingBursts _bursts;

        private ChantAttack _chant;
        private int _count;
        private int _tapCount;
        private int _demoBeat;
        private bool _response;
        private float _demoY;
        private float _responseY;
        private float _length;
        private float _enemyPose;

        public override InputKind Input => InputKind.Rhythm;

        public override bool SoundCues => true;

        /// <summary>The whole chant: the drum to learn, then the answer kept in time by ear.</summary>
        public override bool Listening => _chant != null && !_chant.IsDone;

        public override Vector2 JudgeAnchor => new Vector2(0f, (_demoY + _responseY) * 0.5f + 10f);

        protected override void OnBuild()
        {
            _demoPlate = Draw.Sliced(Back, "DemoPlate", ChallengeTheme.Plate, Vector2.zero, new Vector2(RowWidth + 150f, 124f));
            _responsePlate = Draw.Sliced(Back, "ResponsePlate", ChallengeTheme.Plate, Vector2.zero, new Vector2(RowWidth + 150f, 168f));
            _captionPlate = Draw.Sliced(Back, "CaptionPlate", ChallengeTheme.Plate, Vector2.zero, new Vector2(260f, 60f));
            _demoLine = Draw.Image(Back, "DemoLine", null, Color.white, Vector2.zero, new Vector2(RowWidth + 60f, 6f));
            _responseLine = Draw.Image(Back, "ResponseLine", null, Color.white, Vector2.zero, new Vector2(RowWidth + 60f, 6f));
            _timeBack = Draw.Sliced(Back, "TimeBack", ChallengeTheme.ObsidianSoft, Vector2.zero, new Vector2(RowWidth + 16f, 22f));
            _caption = Draw.Display(S.Ui, Back, "Caption", "LISTEN", 34f, Vector2.zero, new Vector2(RowWidth, 50f));
            _accuracy = Draw.Text(S.Ui, Back, "Accuracy", "", 30f, Color.white, Vector2.zero, new Vector2(RowWidth, 40f), 0.2f);
            for (int i = 0; i < MaxBeats; i++)
            {
                // The dum's place is the wide ring, a tek's the small one: the two strokes differ in shape, not only in colour.
                _targets[i] = Draw.Arc(Back, "Target" + i, i == 0 ? 40f : 28f, 6f, Color.white);
            }

            _timeFill = Draw.Sliced(Cues, "TimeFill", Color.white, Vector2.zero, new Vector2(RowWidth, 14f));
            _timeFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _demoHead = Draw.Image(Cues, "DemoHead", null, Color.white, Vector2.zero, new Vector2(6f, 96f));
            _responseHead = Draw.Image(Cues, "ResponseHead", null, Color.white, Vector2.zero, new Vector2(6f, 96f));
            for (int i = 0; i < MaxBeats; i++)
            {
                _demo[i] = Draw.Image(Cues, "Drum" + i, i == 0 ? ChallengeSprites.Drum : ChallengeSprites.Diamond, Color.white, Vector2.zero, i == 0 ? new Vector2(96f, 96f) : new Vector2(58f, 58f));
                _taps[i] = Draw.Image(Cues, "Tap" + i, ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(40f, 40f));
            }

            _bursts = new RingBursts(Cues, "Burst", MaxBeats + 2);
        }

        protected override void OnBind()
        {
            _chant = (ChantAttack)Challenge;
            _count = Mathf.Min(MaxBeats, _chant.BeatCount);
            _length = Mathf.Max(0.01f, (float)_chant.BeatOffsets[_chant.BeatCount - 1]);
            _tapCount = 0;
            _demoBeat = 0;
            _response = false;
            _enemyPose = 0f;
            _demoY = Mathf.Clamp(S.EnemyStage.y - 200f, -200f, 140f);
            _responseY = _demoY - 220f;

            Place(_demoLine.rectTransform, 0f, _demoY);
            Place(_responseLine.rectTransform, 0f, _responseY);
            Place(_demoPlate.rectTransform, 0f, _demoY);
            Place(_responsePlate.rectTransform, 0f, _responseY - 26f);
            _demoLine.color = ChallengeTheme.Fade(Theme.Ivory, 0.3f);
            _responseLine.color = ChallengeTheme.Fade(Theme.Ivory, 0.3f);
            Place(_timeBack.rectTransform, 0f, _responseY - 70f);
            _timeFill.rectTransform.anchoredPosition = new Vector2(-RowWidth * 0.5f, _responseY - 70f);
            Caption("LISTEN", _demoY + 100f);
            Draw.GoldFill(_caption, Theme);
            Place(_accuracy.rectTransform, 0f, _responseY - 142f);
            _accuracy.text = string.Empty;
            Draw.Show(_responseHead, false);
            _bursts.Clear();

            for (int i = 0; i < MaxBeats; i++)
            {
                bool used = i < _count;
                Draw.Show(_demo[i], used);
                Draw.Show(_targets[i], used);
                Draw.Show(_taps[i], false);
                _tapPop[i] = -1f;
                _demoPop[i] = -1f;
                if (!used) continue;
                float x = X(_chant.BeatOffsets[i]);
                _demo[i].rectTransform.anchoredPosition = new Vector2(x, _demoY);
                _demo[i].rectTransform.localScale = Vector3.one;
                _demo[i].color = ChallengeTheme.Fade(Theme.Ivory, 0.3f);
                _targets[i].rectTransform.anchoredPosition = new Vector2(x, _responseY);
                _targets[i].color = ChallengeTheme.Fade(Theme.Ivory, 0.2f);
            }
        }

        /// <summary>The line over the row that is played now, on a plate as wide as its words.</summary>
        private void Caption(string text, float y)
        {
            _caption.text = text;
            Place(_caption.rectTransform, 0f, y);
            Place(_captionPlate.rectTransform, 0f, y);
            _captionPlate.rectTransform.sizeDelta = new Vector2(_caption.GetPreferredValues().x + 60f, 58f);
        }

        private static void Place(RectTransform rt, float x, float y) => rt.anchoredPosition = new Vector2(x, y);

        /// <summary>A rhythm offset (seconds from the first beat) on the row.</summary>
        private float X(double offset) => -RowWidth * 0.5f + RowWidth * Mathf.Clamp((float)offset / _length, -0.08f, 1.12f);

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_chant == null) return;
            double now = _chant.Elapsed;
            if (_tapCount > _chant.Presses && !_chant.IsDone) _tapCount = _chant.Presses;

            TickDemo(now, dt);
            if (!_response && _chant.Phase == ChantPhase.Response) BeginResponse();
            TickResponse(now, dt);

            _enemyPose = Mathf.Max(0f, _enemyPose - dt * 2.5f);
            S.Feedback.EnemyWindup(_enemyPose);
        }

        private void TickDemo(double now, float dt)
        {
            var times = _chant.DemoBeatTimes;
            while (_demoBeat < _count && now >= times[_demoBeat])
            {
                // The drum and its twin: the drum on the row flares and rings out, gold and wide for the
                // dum that opens the rhythm, ivory and tight for each tek. Enough to play by with no sound.
                bool dum = _demoBeat == 0;
                _demoPop[_demoBeat] = 0f;
                S.Feedback.Drum(dum, dum ? CueLevels.ChantDum : CueLevels.ChantTek);
                var at = _demo[_demoBeat].rectTransform.anchoredPosition;
                if (dum) _bursts.Fire(at, 34f, 120f, ChallengeTheme.Fade(Theme.Gold, 0.95f), 0.4f, 10f);
                else _bursts.Fire(at, 30f, 96f, Theme.Ivory, 0.3f, 10f);
                Pulse(dum ? 1 : 0);
                _enemyPose = 0.55f;
                _demoBeat++;
            }

            for (int i = 0; i < _count; i++)
            {
                bool played = i < _demoBeat;
                float scale = 1f;
                if (_demoPop[i] >= 0f)
                {
                    _demoPop[i] += dt;
                    float k = Mathf.Clamp01(_demoPop[i] / 0.25f);
                    scale = 1f + 0.5f * (1f - k) * (1f - k);
                    if (k >= 1f) _demoPop[i] = -1f;
                }

                _demo[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
                _demo[i].color = played ? (i == 0 ? Theme.Gold : Theme.Ivory) : ChallengeTheme.Fade(Theme.Ivory, 0.3f);
            }

            // The playhead sweeps the enemy's row while it drums.
            double first = times[0];
            bool demo = _chant.Phase == ChantPhase.Demo;
            Draw.Show(_demoHead, demo && now >= first - 0.3);
            if (demo) Place(_demoHead.rectTransform, X(now - first), _demoY);
            Draw.Alpha(_demoHead, Theme.GoldPale, 0.8f);
        }

        private void BeginResponse()
        {
            _response = true;
            Caption("YOUR TURN", _responseY + 92f);
            for (int i = 0; i < _count; i++) _demo[i].color = ChallengeTheme.Fade(Theme.Ivory, 0.45f);
            _bursts.Fire(_targets[0].rectTransform.anchoredPosition, 20f, 70f, ChallengeTheme.Fade(Theme.Gold, 0.9f), 0.35f, 6f);
        }

        private void TickResponse(double now, float dt)
        {
            bool open = _response && !_chant.IsDone;
            double opens = _chant.ResponseOpensAt;
            double closes = _chant.ResponseClosesAt;
            float left = open ? Mathf.Clamp01((float)((closes - now) / (closes - opens))) : 0f;
            Draw.Show(_timeFill, open);
            if (open)
            {
                _timeFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(14f, RowWidth * left), 14f);
                _timeFill.color = left > 0.25f ? Theme.Ivory : Theme.Danger;
            }

            // The rings show where each answer belongs; they wake up once the first tap anchors the rhythm.
            var anchor = _chant.AnchorAt;
            for (int i = 0; i < _count; i++)
            {
                bool answered = i < _tapCount;
                float alpha = !_response ? 0.2f : anchor.HasValue || i == 0 ? (answered ? 0.4f : 0.9f) : 0.35f;
                Color c = i == 0 && !anchor.HasValue && _response ? Theme.Gold : Theme.Ivory;
                if (i == 0 && !anchor.HasValue && _response) _targets[i].Thickness = 6f + 3f * Mathf.Abs(Mathf.Sin(Age * 6f));
                else _targets[i].Thickness = 6f;
                Draw.Alpha(_targets[i], c, alpha);
            }

            bool head = anchor.HasValue && open && now - anchor.Value <= _length + 0.4;
            Draw.Show(_responseHead, head);
            if (head)
            {
                Place(_responseHead.rectTransform, X(now - anchor.Value), _responseY);
                Draw.Alpha(_responseHead, Theme.GoldPale, 0.8f);
            }

            for (int i = 0; i < _tapCount && i < _count; i++)
            {
                if (_tapPop[i] < 0f) continue;
                _tapPop[i] += dt;
                float k = Mathf.Clamp01(_tapPop[i] / 0.2f);
                float s = 1f + 0.6f * (1f - k);
                _taps[i].rectTransform.localScale = new Vector3(s, s, 1f);
                if (k >= 1f) _tapPop[i] = -1f;
            }
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_chant == null || _chant.IsDone || e.Action.Kind != ActionKind.Press) return;
            if (_chant.Phase != ChantPhase.Response || _tapCount >= _count) return;

            // Seen before the challenge counts it, at the same moment.
            int i = _tapCount++;
            double now = _chant.Elapsed;
            _tapTimes[i] = now;
            double anchor = i == 0 ? now : _chant.AnchorAt.GetValueOrDefault(now);
            double error = i == 0 ? 0 : System.Math.Abs(now - (anchor + _chant.BeatOffsets[i]));
            Color c = error <= _chant.PerfectError ? Theme.Gold : error <= _chant.GoodError ? Theme.Ivory : Theme.Danger;
            var tap = _taps[i];
            tap.rectTransform.anchoredPosition = new Vector2(X(now - anchor), _responseY);
            tap.color = c;
            tap.rectTransform.localScale = Vector3.one * 1.6f;
            _tapPop[i] = 0f;
            Draw.Show(tap, true);
            S.Feedback.Drum(i == 0, 0.55f, 1.05f);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            if (_chant.Presses > 1)
            {
                // Once per chant, on the verdict: the only string built here.
                _accuracy.text = string.Format("off by {0:0} ms", _chant.MeanError * 1000.0);
                Draw.Plain(_accuracy, verdict.Judgement == StrikeJudgement.Perfect ? Theme.Gold : verdict.Landed ? Theme.Ivory : Theme.Miss);
            }

            Color c = verdict.Judgement == StrikeJudgement.Perfect ? Theme.Gold : verdict.Landed ? Theme.Ivory : Theme.Danger;
            for (int i = 0; i < _count; i++) _bursts.Fire(_targets[i].rectTransform.anchoredPosition, 24f, 64f, c, 0.35f, 5f);
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            sub = null;
            if (verdict.Landed && verdict.Judgement == StrikeJudgement.Perfect)
            {
                style = JudgementStyle.Perfect;
                main = "PERFECT";
                sub = "ON THE BEAT";
            }
            else if (verdict.Landed)
            {
                style = JudgementStyle.Good;
                main = "GOOD";
                sub = "IN RHYTHM";
            }
            else
            {
                style = JudgementStyle.Miss;
                main = "MISS";
                sub = verdict.Judgement == StrikeJudgement.Late ? "TOO LATE" : "OFF BEAT";
            }

            return true;
        }

        protected override void OnUnbind()
        {
            _chant = null;
            _bursts.Clear();
        }
    }
}
