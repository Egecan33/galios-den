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
    /// Stagger: the enemy reels (STAGGER slams in) and the hero gets a short
    /// window of free slashes, each streaking across the enemy and lighting a
    /// pip, then the three finisher arrows: swiped in order they land the
    /// FINISHER. A wrong swipe (or a slipped blade) resets the arrows, which
    /// shake red. The bar is the window running out.
    /// </summary>
    public sealed class StaggerView : ChallengeView
    {
        private const int Arrows = 3;
        private const int MaxPips = 8;
        private const int Streaks = 4;
        private const float RowY = -130f;
        private const float BarWidth = 600f;
        private const float StreakSeconds = 0.28f;

        private static readonly Vector2[] StreakOffsets =
        {
            new Vector2(-30f, 20f), new Vector2(25f, -25f), new Vector2(-10f, -40f), new Vector2(35f, 30f),
        };

        private readonly Image[] _plates = new Image[Arrows];
        private readonly Image[] _arrows = new Image[Arrows];
        private readonly Image[] _pips = new Image[MaxPips];
        private readonly LineGraphic[] _streaks = new LineGraphic[Streaks];
        private readonly float[] _streakAge = new float[Streaks];
        private TextMeshProUGUI _caption;
        private bool _slamPending;
        private TextMeshProUGUI _mirrored;
        private Image _barBack;
        private Image _barFill;
        private RingBursts _bursts;

        private Stagger _stagger;
        private int _progress;
        private int _slashes;
        private int _nextStreak;
        private float _shake = -1f;
        private bool _finished;

        public override ChallengeTurn Turn => ChallengeTurn.Offense;

        public override InputKind Input => InputKind.Swipe;

        /// <summary>The STAGGER slam already names the moment; the pill says what to do.</summary>
        public override string Verb => "SLASH";

        protected override float RetireSeconds => 0.45f;

        protected override void OnBuild()
        {
            _caption = Draw.Display(S.Ui, Back, "Caption", "FINISHER", 34f, new Vector2(0f, RowY + 122f), new Vector2(600f, 50f));
            _mirrored = Draw.Text(S.Ui, Back, "Mirrored", "MIRRORED", 28f, Color.white, new Vector2(0f, RowY + 166f), new Vector2(300f, 40f), 0.2f);
            _barBack = Draw.Sliced(Back, "BarBack", ChallengeTheme.Obsidian, new Vector2(0f, RowY - 138f), new Vector2(BarWidth + 20f, 36f));
            for (int i = 0; i < MaxPips; i++)
                _pips[i] = Draw.Image(Back, "Pip" + i, ChallengeSprites.Diamond, Color.white, new Vector2((i - (MaxPips - 1) * 0.5f) * 48f, RowY - 196f), new Vector2(30f, 30f));

            for (int i = 0; i < Streaks; i++)
            {
                _streaks[i] = Draw.Line(Cues, "Streak" + i, 22f, Color.white, 2);
                _streaks[i].TailAlpha = 0.15f;
                _streakAge[i] = -1f;
            }

            for (int i = 0; i < Arrows; i++)
            {
                _plates[i] = Draw.Sliced(Cues, "Plate" + i, ChallengeTheme.Obsidian, new Vector2((i - 1) * 190f, RowY), new Vector2(156f, 156f));
                _arrows[i] = Draw.Image(_plates[i].rectTransform, "Arrow", ChallengeSprites.Arrow, Color.white, Vector2.zero, new Vector2(112f, 112f));
            }

            _barFill = Draw.Sliced(Cues, "BarFill", Color.white, Vector2.zero, new Vector2(BarWidth, 22f));
            _barFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _barFill.rectTransform.anchoredPosition = new Vector2(-BarWidth * 0.5f, RowY - 138f);
            _bursts = new RingBursts(Cues, "Burst", 5);
        }

        protected override void OnBind()
        {
            _stagger = (Stagger)Challenge;
            _progress = 0;
            _slashes = 0;
            _nextStreak = 0;
            _shake = -1f;
            _finished = false;
            _bursts.Clear();
            Draw.GoldFill(_caption, Theme);
            Draw.Show(_mirrored, Sense.MirrorHanded);
            Draw.Plain(_mirrored, Theme.Teal);
            for (int i = 0; i < Arrows; i++)
            {
                _arrows[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, Draw.ArrowAngle(_stagger.FinisherArrows[i]));
                _plates[i].rectTransform.anchoredPosition = new Vector2((i - 1) * 190f, RowY);
                _plates[i].rectTransform.localScale = Vector3.one;
            }

            for (int i = 0; i < MaxPips; i++)
            {
                Draw.Show(_pips[i], i < _stagger.MaxSlashes);
                _pips[i].color = ChallengeTheme.Fade(Theme.Ivory, 0.25f);
            }

            for (int i = 0; i < Streaks; i++)
            {
                _streakAge[i] = -1f;
                Draw.Show(_streaks[i], false);
            }

            _slamPending = true; // on the first tick, once the pill is up, so the word knows to clear it
            S.Feedback.Play(Sfx.Slam, 0.7f);
            S.Feedback.EnemyWindup(0f);
        }

        protected override void OnTick(float dt)
        {
            if (_slamPending)
            {
                _slamPending = false;
                S.Popups.Show(JudgementStyle.Slam, "STAGGER", null, S.EnemyStage + new Vector2(0f, 170f), 1.15f);
            }

            _bursts.Tick(dt);
            TickStreaks(dt);
            if (_stagger == null) return;

            if (_stagger.FinisherProgress < _progress && !_stagger.FinisherLanded) _shake = 0f;
            _progress = _stagger.FinisherProgress;
            TickPips(dt);
            TickArrows(dt);

            float left = _stagger.Window > 0 ? Mathf.Clamp01((float)(_stagger.TimeLeft / _stagger.Window)) : 0f;
            bool running = !_stagger.IsDone;
            Draw.Show(_barFill, running && left > 0f);
            if (running)
            {
                _barFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(22f, BarWidth * left), 22f);
                _barFill.color = left > 0.25f ? Theme.Ivory : Theme.Danger;
            }
        }

        private void TickPips(float dt)
        {
            int slashes = _stagger.Slashes;
            var slips = _stagger.SlashSlips;
            for (int i = _slashes; i < slashes && i < MaxPips; i++)
            {
                _pips[i].color = slips[i] ? Theme.Danger : Theme.Gold;
                _pips[i].rectTransform.localScale = Vector3.one * 1.35f;
            }

            _slashes = slashes;
            for (int i = 0; i < _slashes && i < MaxPips; i++)
            {
                var rt = _pips[i].rectTransform;
                float s = Mathf.MoveTowards(rt.localScale.x, 1f, dt * 2.5f);
                if (!Mathf.Approximately(s, rt.localScale.x)) rt.localScale = new Vector3(s, s, 1f);
            }
        }

        private void TickArrows(float dt)
        {
            float shakeX = 0f;
            float shakeK = 0f;
            if (_shake >= 0f)
            {
                _shake += dt;
                shakeK = Mathf.Clamp01(1f - _shake / 0.3f);
                shakeX = Mathf.Sin(_shake * 70f) * 14f * shakeK * (Sense.ReducedMotion ? 0.3f : 1f);
                if (_shake >= 0.3f) _shake = -1f;
            }

            for (int i = 0; i < Arrows; i++)
            {
                bool done = i < _progress || _stagger.FinisherLanded;
                bool next = i == _progress && !_stagger.FinisherLanded;
                float pulse = next ? 1f + 0.07f * Mathf.Sin(Age * 9f) : 1f;
                var rt = _plates[i].rectTransform;
                rt.anchoredPosition = new Vector2((i - 1) * 190f + shakeX, RowY);
                rt.localScale = new Vector3(pulse, pulse, 1f);
                Color plate = done ? Theme.Gold : Color.Lerp(ChallengeTheme.Obsidian, Theme.Danger, shakeK * 0.7f);
                _plates[i].color = plate;
                _arrows[i].color = done ? ChallengeTheme.Obsidian : next ? Theme.GoldPale : ChallengeTheme.Fade(Theme.Ivory, 0.7f);
            }
        }

        private void TickStreaks(float dt)
        {
            for (int i = 0; i < Streaks; i++)
            {
                if (_streakAge[i] < 0f) continue;
                _streakAge[i] += dt;
                float k = _streakAge[i] / StreakSeconds;
                if (k >= 1f)
                {
                    _streakAge[i] = -1f;
                    Draw.Show(_streaks[i], false);
                    continue;
                }

                _streaks[i].Width = Mathf.Lerp(26f, 6f, k);
                var c = _streaks[i].color;
                c.a = 1f - k * k;
                _streaks[i].color = c;
            }
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_stagger == null || _stagger.IsDone || e.Action.Kind != ActionKind.Swipe) return;

            // Seen before Stagger counts it: whether this blade slips.
            int slash = _stagger.Slashes;
            bool slip = slash < _stagger.MaxSlashes && _stagger.SlashSlips[slash];
            var dir = GestureInput.Heading(e.Action.Direction);
            var center = S.EnemyStage + StreakOffsets[_nextStreak % StreakOffsets.Length];
            int i = _nextStreak++ % Streaks;
            var streak = _streaks[i];
            streak.Clear();
            streak.Add(center - dir * 200f);
            streak.Add(center + dir * 200f);
            streak.color = slip ? Theme.Miss : Theme.GoldPale;
            streak.Width = 26f;
            _streakAge[i] = 0f;
            Draw.Show(streak, true);
            S.Feedback.HeroSlash(e.Action.Direction, false, !slip, false);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            if (verdict.Judgement != StrikeJudgement.Perfect || _finished) return;
            _finished = true;
            for (int i = 0; i < Arrows; i++) _bursts.Fire(_plates[i].rectTransform.anchoredPosition, 40f, 140f, Theme.Gold, 0.4f, 10f);
            _bursts.Fire(S.EnemyStage, 60f, 320f, Theme.Gold, 0.5f, 18f);
            S.Feedback.HeroFinisher();
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            sub = null;
            if (verdict.Judgement == StrikeJudgement.Perfect)
            {
                style = JudgementStyle.Slam;
                main = "FINISHER";
                sub = _stagger != null && _stagger.AllPerfect ? "PERFECT" : null;
                return true;
            }

            if (!verdict.Landed)
            {
                style = JudgementStyle.Miss;
                main = "SLIP";
                return true;
            }

            // A free slash: the streak and the pip say it; no words.
            style = JudgementStyle.Good;
            main = null;
            return false;
        }

        protected override void OnUnbind()
        {
            _stagger = null;
            _bursts.Clear();
        }
    }
}
