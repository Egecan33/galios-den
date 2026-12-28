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
    /// shake red. The arrow to swipe now is a gold tile with a dark arrow; a
    /// landed one shrinks to a dark tile with a gold one and a cut through it.
    /// The bar is the window running out. The finisher is the fight's biggest
    /// answer: two rings and rays off the enemy, a flash and a held frame.
    /// </summary>
    public sealed class StaggerView : ChallengeView
    {
        private const int Arrows = 3;
        private const int MaxPips = 8;
        private const int Streaks = 4;
        private const float RowY = -380f;
        /// <summary>Narrow enough for its tray to stay between the two round buttons and their labels.</summary>
        private const float BarWidth = 500f;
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
        private readonly float[] _tile = new float[Arrows];
        private Image _board;
        private float _boom = -1f;
        private bool _finished;

        public override ChallengeTurn Turn => ChallengeTurn.Offense;

        public override InputKind Input => InputKind.Swipe;

        /// <summary>The STAGGER slam already names the moment; the pill says what to do.</summary>
        public override string Verb => "SLASH";

        /// <summary>The free slashes are not judged: they neither add to the Perfects in a row nor end them.</summary>
        public override bool CountsInRow(int index) => false;

        protected override float RetireSeconds => 0.45f;

        protected override void OnBuild()
        {
            _board = Draw.Sliced(Back, "Board", ChallengeTheme.Plate, new Vector2(0f, RowY - 166f), new Vector2(BarWidth + 64f, 124f));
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
            _bursts = new RingBursts(Cues, "Burst", 8);

            // Last, so the rings and streaks pass behind the lettering.
            _caption = Draw.Display(S.Ui, Cues, "Caption", "FINISHER", 44f, new Vector2(0f, RowY + 132f), new Vector2(700f, 60f));
            _mirrored = Draw.Text(S.Ui, Cues, "Mirrored", "MIRRORED", 32f, Color.white, new Vector2(0f, RowY + 182f), new Vector2(300f, 44f), 0.2f);
        }

        protected override void OnBind()
        {
            _stagger = (Stagger)Challenge;
            _progress = 0;
            _slashes = 0;
            _nextStreak = 0;
            _shake = -1f;
            _finished = false;
            _boom = -1f;
            _bursts.Clear();
            _board.color = ChallengeTheme.Plate;
            Draw.GoldFill(_caption, Theme);
            Draw.Show(_mirrored, Sense.MirrorHanded);
            Draw.Plain(_mirrored, Theme.Teal);
            for (int i = 0; i < Arrows; i++)
            {
                _arrows[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, Draw.ArrowAngle(_stagger.FinisherArrows[i]));
                _plates[i].rectTransform.anchoredPosition = new Vector2((i - 1) * 190f, RowY);
                _tile[i] = i == 0 ? 1f : 0.86f;
                _plates[i].rectTransform.localScale = new Vector3(_tile[i], _tile[i], 1f);
            }

            for (int i = 0; i < MaxPips; i++)
            {
                Draw.Show(_pips[i], i < _stagger.MaxSlashes);
                _pips[i].color = ChallengeTheme.Fade(Theme.Ivory, 0.25f);
                _pips[i].rectTransform.localScale = Vector3.one;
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
            for (int i = _progress; i < _stagger.FinisherProgress && i < Arrows; i++) Step(i);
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

        /// <summary>One finisher arrow in: the tile rings and the oud climbs towards the blow.</summary>
        private void Step(int i)
        {
            _bursts.Fire(new Vector2((i - 1) * 190f, RowY), 70f, 140f + i * 25f, Theme.Gold, 0.32f, 10f);
            S.Feedback.Note(i * 2, 0.55f);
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
                // A slipped slash leaves a small pip, so it is told apart by more than its colour.
                float s = Mathf.MoveTowards(rt.localScale.x, slips[i] ? 0.6f : 1f, dt * 2.5f);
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
                float size = next ? 1f : 0.86f;
                _tile[i] = Mathf.MoveTowards(_tile[i], size, dt * 2.4f);
                float pulse = _tile[i] + (next && !Sense.ReducedMotion ? 0.05f * Mathf.Sin(Age * 9f) : 0f);
                if (_boom >= 0f) pulse += 0.3f * Mathf.Sin(Mathf.Clamp01(_boom / 0.3f) * Mathf.PI);
                var rt = _plates[i].rectTransform;
                rt.anchoredPosition = new Vector2((i - 1) * 190f + shakeX, RowY);
                rt.localScale = new Vector3(pulse, pulse, 1f);
                bool lit = next || _stagger.FinisherLanded;
                _plates[i].color = Color.Lerp(lit ? Theme.Gold : Tile, Theme.Danger, shakeK * 0.8f);
                _arrows[i].color = lit ? Shade : done ? Theme.Gold : ChallengeTheme.Fade(Theme.Ivory, 0.6f);
            }

            if (_boom >= 0f) _boom += dt;
        }

        /// <summary>A waiting or spent tile: solid, so the arrow on it reads over the hero.</summary>
        private static readonly Color Tile = new Color(0.13f, 0.085f, 0.18f, 0.96f);

        private static readonly Color Shade = new Color(0.09f, 0.045f, 0.12f, 1f);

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
            _boom = 0f;
            _bursts.Fire(S.EnemyStage, 60f, 380f, Theme.Gold, 0.55f, 26f);
            _bursts.Fire(S.EnemyStage, 30f, 240f, Theme.GoldPale, 0.4f, 14f);
            _bursts.Rays(S.EnemyStage, 130f, 430f, Theme.GoldPale, 18, 0.55f, 130f, 7f);
            if (Context.Juice)
            {
                // Twice a Perfect's held frame, and the whole screen answers.
                Context.Time?.Hitstop(ChallengeFeedback.PerfectHitstop * 2f);
                S.Overlay.Flash(Theme.GoldPale, 0.6f, 0.45f);
                if (!Sense.ReducedMotion)
                {
                    Context.Camera?.Punch(4f);
                    Context.Camera?.Shake(0.34f);
                }

                // The Perfect under it already plays its note and its crit: one low dum is all the room left before it clips.
                S.Feedback.Drum(true, 0.7f, 0.85f);
            }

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
