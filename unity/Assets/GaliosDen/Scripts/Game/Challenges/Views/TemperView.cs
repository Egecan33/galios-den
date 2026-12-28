using GaliosDen.Core.Combat;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Forge Anvil: a beat track. Two count-in rings and then eight beats
    /// slide in from the right toward the anvil line; tap as each one
    /// reaches it. The Good window is the ivory band at the line, the Perfect
    /// window the gold one. Each strike swings the hero's hammer; the results
    /// fill a row of pips and the points meter climbs toward Good (4) and
    /// Perfect (7). The count-in is a drum and a number (the drum is silent
    /// for a Tone-Deaf heir; the number and pips stay).
    /// </summary>
    public sealed class TemperView : MinigameView
    {
        private const int Beats = 8;
        private const int CountIn = 2;
        private const float TrackY = -60f;
        private const float StrikeX = -300f;
        private const float Spacing = 200f;
        private const float RightEdge = 470f;
        private const float GoodPoints = 4f;
        private const float PerfectPoints = 7f;

        private static readonly string[] CountWords = { "1", "2" };

        private Image _track;
        private Image _trackRim;
        private RectTransform _line;
        private Image _goodBand;
        private Image _perfectBand;
        private Image _strike;
        private RectTransform _hammerPivot;
        private Image _hammer;
        private readonly Image[] _beats = new Image[Beats];
        private readonly ArcGraphic[] _counts = new ArcGraphic[CountIn];
        private TextMeshProUGUI _countWord;
        private PipRow _results;
        private TimeBar _points;
        private Image _goodMark;
        private RingBursts _bursts;

        private Temper _temper;
        private float _speed;
        private int _settled;
        private int _counted;
        private int _shownCount = -1;
        private float _countPop = -1f;
        private float _swing = -1f;
        private bool _tapPending;
        private int _pinged;

        protected override MinigameId Id => MinigameId.Temper;

        public override Vector2 JudgeAnchor => new Vector2(0f, 260f);

        public override bool SoundCues => true;

        public override bool Listening => _temper != null && !_temper.IsDone;

        protected override string Subtitle(ChallengeVerdict verdict)
        {
            if (!verdict.Landed) return "THE BLADE CRACKS";
            return verdict.Judgement == StrikeJudgement.Perfect ? "MASTERWORK" : "TEMPERED";
        }

        protected override void OnBuild()
        {
            // A gold-lined lane like the slash chain's, and a plate under the score: both stay readable over the fire.
            _trackRim = Draw.Sliced(Back, "TrackRim", Color.white, new Vector2(85f, TrackY), new Vector2(956f, 146f));
            Draw.Sliced(Back, "ScorePlate", ChallengeTheme.Plate, new Vector2(0f, -275f), new Vector2(640f, 172f));
            _track = Draw.Sliced(Back, "Track", Color.white, new Vector2(85f, TrackY), new Vector2(950f, 140f));
            _results = new PipRow(Back, "Result", Beats, ChallengeSprites.Diamond, 40f);
            _goodMark = Draw.Image(Back, "GoodMark", ChallengeSprites.Diamond, Color.white, Vector2.zero, new Vector2(24f, 24f));

            _line = Draw.Group(Cues, "Line");
            _goodBand = Draw.Sliced(_line, "Good", Color.white, Vector2.zero, new Vector2(60f, 140f));
            _perfectBand = Draw.Sliced(_line, "Perfect", Color.white, Vector2.zero, new Vector2(30f, 140f));
            _strike = Draw.Sliced(_line, "Strike", Color.white, Vector2.zero, new Vector2(10f, 170f));
            _hammerPivot = Draw.Group(_line, "HammerPivot");
            _hammerPivot.anchoredPosition = new Vector2(70f, 120f);
            _hammer = Draw.Image(_hammerPivot, "Hammer", ChallengeSprites.Hammer, Color.white, new Vector2(-40f, 40f), new Vector2(120f, 120f));

            for (int i = 0; i < CountIn; i++) _counts[i] = Draw.Arc(Cues, "Count" + i, 26f, 7f, Color.white);
            for (int i = 0; i < Beats; i++) _beats[i] = Draw.Image(Cues, "Beat" + i, ChallengeSprites.Diamond, Color.white, Vector2.zero, new Vector2(74f, 74f));
            _countWord = Draw.Display(S.Ui, Cues, "CountWord", "", 120f, new Vector2(0f, 200f), new Vector2(300f, 160f));
            _points = new TimeBar(Cues, "Points", new Vector2(0f, -330f), 560f, 22f);
            _bursts = new RingBursts(Cues, "Burst", 6);
        }

        protected override void OnBind()
        {
            _temper = (Temper)Challenge;
            _speed = _temper.Interval > 0 ? Spacing / (float)_temper.Interval : Spacing;
            _settled = 0;
            _counted = 0;
            _shownCount = -1;
            _countPop = -1f;
            _swing = -1f;
            _tapPending = false;
            _pinged = 0;
            _bursts.Clear();

            _track.color = ChallengeTheme.Obsidian;
            _trackRim.color = ChallengeTheme.Fade(Theme.Pick(ChallengeTheme.Rim), 0.55f);
            var w = _temper.Windows;
            float goodWidth = (float)(w.GoodEarly + w.GoodLate) * _speed;
            float perfectWidth = (float)(w.PerfectEarly + w.PerfectLate) * _speed;
            // Early presses meet a beat still to the right of the line.
            _goodBand.rectTransform.sizeDelta = new Vector2(goodWidth, 140f);
            _goodBand.rectTransform.anchoredPosition = new Vector2((float)(w.GoodEarly - w.GoodLate) * 0.5f * _speed, 0f);
            _perfectBand.rectTransform.sizeDelta = new Vector2(Mathf.Max(8f, perfectWidth), 140f);
            _perfectBand.rectTransform.anchoredPosition = new Vector2((float)(w.PerfectEarly - w.PerfectLate) * 0.5f * _speed, 0f);
            _goodBand.color = ChallengeTheme.Fade(Theme.Ivory, 0.24f);
            _perfectBand.color = ChallengeTheme.Fade(Theme.Gold, Sense.EagleEye ? 0.8f : 0.62f);
            _hammer.color = Theme.Ivory;
            _hammerPivot.localEulerAngles = new Vector3(0f, 0f, 35f);

            for (int i = 0; i < Beats; i++) _beats[i].gameObject.SetActive(false);
            for (int i = 0; i < CountIn; i++) _counts[i].gameObject.SetActive(false);
            _countWord.SetText(string.Empty);
            Draw.GoldFill(_countWord, Theme);

            _results.Layout(Beats, new Vector2(0f, -220f), 62f);
            _results.Set(0, Theme.Gold, ChallengeTheme.Fade(Theme.Ivory, 0.25f));
            _points.Mark(PerfectPoints / Beats, Theme.Gold);
            _points.Set(0f, Theme.Ivory);
            _goodMark.rectTransform.anchoredPosition = new Vector2((GoodPoints / Beats - 0.5f) * 560f, -330f);
            _goodMark.color = Theme.Ivory;
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            _results.Tick(dt);
            if (_temper == null || Challenge == null) return;
            double now = _temper.Elapsed;

            float drift = Sense.Drift(Age);
            _line.anchoredPosition = new Vector2(StrikeX + drift, TrackY);

            TickCountIn(now, dt);
            TickBeats(now);
            TickSettled();
            TickHammer(dt);

            // The line lights while the next beat is inside its Perfect window.
            bool hot = false;
            var w = _temper.Windows;
            for (int i = _settled; i < Beats; i++)
            {
                if (_temper.Results[i].HasValue) continue;
                double delta = now - _temper.BeatTimes[i];
                hot = delta >= -w.PerfectEarly && delta <= w.PerfectLate;
                if (Sense.EagleEye && i >= _pinged && delta >= -0.14)
                {
                    _pinged = i + 1;
                    _bursts.Fire(new Vector2(StrikeX + drift, TrackY), 20f, 90f, ChallengeTheme.Fade(Theme.Gold, 0.8f), 0.2f, 5f);
                }

                break;
            }

            _strike.color = hot ? Theme.Gold : Theme.Ivory;
            _strike.rectTransform.localScale = hot ? new Vector3(1.6f, 1.05f, 1f) : Vector3.one;
        }

        private void TickCountIn(double now, float dt)
        {
            var counts = _temper.CountInTimes;
            while (_counted < counts.Count && now >= counts[_counted])
            {
                // The count's sound and its twin (the ring at the anvil line and the big number).
                bool last = _counted == counts.Count - 1;
                S.Feedback.Drum(last, CueLevels.AnvilCount);
                S.Feedback.BeatNote(CueLevels.AnvilNoteDegree, CueLevels.AnvilNote);
                _bursts.Fire(new Vector2(StrikeX, TrackY), 26f, last ? 110f : 80f, ChallengeTheme.Fade(last ? Theme.Gold : Theme.Ivory, 0.85f), 0.25f, last ? 9f : 6f);
                Pulse(last ? 1 : 0);
                _counted++;
            }

            int show = _counted > 0 && now < _temper.BeatTimes[0] - _temper.Interval * 0.4 ? _counted : 0;
            if (show != _shownCount)
            {
                _shownCount = show;
                _countWord.SetText(show > 0 && show <= CountWords.Length ? CountWords[show - 1] : string.Empty);
                _countPop = show > 0 ? 0f : -1f;
            }

            float pop = 1f;
            if (_countPop >= 0f)
            {
                _countPop += dt;
                pop = Draw.EaseOutBack(_countPop / 0.2f);
                if (_countPop > 0.2f) _countPop = -1f;
            }

            _countWord.rectTransform.localScale = new Vector3(pop, pop, 1f);

            for (int i = 0; i < counts.Count && i < CountIn; i++)
            {
                float x = StrikeX + (float)(counts[i] - now) * _speed;
                bool visible = x <= RightEdge && x >= StrikeX - 40f;
                Draw.Show(_counts[i], visible);
                if (!visible) continue;
                _counts[i].rectTransform.anchoredPosition = new Vector2(x, TrackY);
                float edge = Mathf.Clamp01((RightEdge - x) / 80f);
                _counts[i].color = ChallengeTheme.Fade(Theme.Ivory, 0.75f * edge * Sense.CueAlpha(1f - (x - StrikeX) / (RightEdge - StrikeX)));
            }
        }

        private void TickBeats(double now)
        {
            var times = _temper.BeatTimes;
            float late = (float)_temper.Windows.GoodLate * _speed;
            bool next = true;
            for (int i = 0; i < Beats && i < times.Count; i++)
            {
                float x = StrikeX + (float)(times[i] - now) * _speed;
                bool visible = !_temper.Results[i].HasValue && x <= RightEdge && x >= StrikeX - late - 30f;
                Draw.Show(_beats[i], visible);
                if (!visible) continue;
                _beats[i].rectTransform.anchoredPosition = new Vector2(x, TrackY);
                // The beat to answer now is the big one; the ones behind it wait smaller.
                float size = next ? 1.18f : 0.8f;
                _beats[i].rectTransform.localScale = new Vector3(size, size, 1f);
                float edge = Mathf.Clamp01((RightEdge - x) / 80f);
                float progress = 1f - (x - StrikeX) / (RightEdge - StrikeX);
                Draw.Alpha(_beats[i], next ? Theme.GoldPale : Theme.Amber, edge * Sense.CueAlpha(progress));
                next = false;
            }
        }

        private void TickSettled()
        {
            var results = _temper.Results;
            bool changed = false;
            while (_settled < Beats && results[_settled].HasValue)
            {
                var r = results[_settled].Value;
                Settle(_settled, r);
                _settled++;
                changed = true;
            }

            // The press settles the last beat it reached (any skipped before it are Whiffs):
            // that is the one the hammer struck. A press that settled nothing swings at air.
            if (changed && _tapPending)
            {
                var struck = results[_settled - 1].Value;
                bool lands = struck.Lands();
                S.Feedback.HeroSlash(SwipeDirection.Down, true, lands, struck == StrikeJudgement.Perfect);
                if (!lands) S.Feedback.Play(Sfx.Click, 0.5f, 0.8f);
            }

            _tapPending = false;
            if (!changed) return;
            float points = 0f;
            for (int i = 0; i < Beats; i++)
            {
                var r = results[i];
                if (r == StrikeJudgement.Perfect) points += 1f;
                else if (r == StrikeJudgement.Good) points += 0.5f;
            }

            _points.Set(points / Beats, points >= PerfectPoints ? Theme.Gold : points >= GoodPoints ? Theme.Ivory : Theme.Amber);
        }

        private void Settle(int beat, StrikeJudgement result)
        {
            bool lands = result.Lands();
            bool perfect = result == StrikeJudgement.Perfect;
            var c = perfect ? Theme.Gold : lands ? Theme.Ivory : Theme.Danger;
            _results.Paint(beat, c);
            _results.Pop(beat);
            var at = new Vector2(StrikeX, TrackY);
            if (lands)
            {
                _bursts.Fire(at, 30f, perfect ? 150f : 110f, c, perfect ? 0.35f : 0.28f, perfect ? 12f : 8f);
                S.Feedback.Play(Sfx.Tink, perfect ? 0.8f : 0.6f, perfect ? 1.25f : 1f);
                if (perfect) S.Feedback.Note(Mathf.Min(7, beat), 0.5f, 1);
                var room = Room;
                if (room != null) Light(room.Anvil, c, perfect ? 1.2f : 0.9f);
            }
            else
            {
                _bursts.Fire(at, 20f, 70f, ChallengeTheme.Fade(Theme.Danger, 0.8f), 0.25f, 6f);
            }
        }

        private void TickHammer(float dt)
        {
            float angle = 35f;
            if (_swing >= 0f)
            {
                _swing += dt;
                float k = Mathf.Clamp01(_swing / 0.22f);
                // Down fast, back up slower.
                angle = k < 0.3f ? Mathf.Lerp(35f, -40f, k / 0.3f) : Mathf.Lerp(-40f, 35f, (k - 0.3f) / 0.7f);
                if (k >= 1f) _swing = -1f;
            }

            _hammerPivot.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (e.Action.Kind != ActionKind.Press) return;
            _swing = 0f;
            _tapPending = true;
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            base.OnJudged(verdict, index);
            var c = verdict.Judgement == StrikeJudgement.Perfect ? Theme.Gold : verdict.Landed ? Theme.Ivory : Theme.Danger;
            _bursts.Fire(new Vector2(0f, TrackY), 120f, 520f, c, 0.45f, 14f);
            var room = Room;
            if (room != null && verdict.Landed) Light(room.Blade, Theme.Gold, 1.4f);
        }

        protected override void OnUnbind()
        {
            _temper = null;
            _bursts.Clear();
        }
    }
}
