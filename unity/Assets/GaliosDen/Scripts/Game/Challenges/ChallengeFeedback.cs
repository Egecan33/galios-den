using GaliosDen.Core.Combat;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Platform;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The juice around every verdict, shared by all views: the judgement
    /// words, hit-stop and the camera nudge on a Perfect with a rising oud
    /// note, the red edge flash and a short shake on a failure, the darbuka,
    /// and the hero's clips (parry, dodge, flinch, slash, finisher) with
    /// their sparks landing on the clip's <c>Impact</c>. Every service is
    /// optional; reduced motion drops the shakes and keeps the rest.
    /// </summary>
    public sealed class ChallengeFeedback
    {
        /// <summary>DESIGN: a Perfect gets 60 ms of hit-stop.</summary>
        public const float PerfectHitstop = 0.06f;

        /// <summary>A Perfect whose blade or shield still has to land: a blink when it is judged, the real stop on contact.</summary>
        private const float JudgedHitstop = 0.025f, ContactHitstop = 0.055f;

        private const int MaxPending = 16;

        private readonly ChallengeServices _s;
        private readonly Pending[] _pending = new Pending[MaxPending];
        private ChallengeViewContext _context = new ChallengeViewContext();
        private PerceptionState _sense = new PerceptionState();
        private int _row;
        private float _clock;

        public ChallengeFeedback(ChallengeServices services)
        {
            _s = services;
        }

        private enum Spark
        {
            None,
            Parry,
            PerfectParry,
            Enemy,
            EnemyHeavy,
            Hero,
        }

        /// <summary>The note of a row of Perfects: an accent under the steel.</summary>
        private const float RowNote = 0.35f;

        /// <summary>The thin tick of two blades that touch.</summary>
        private const float ParryTick = 0.4f;

        private SoundBank Sound => _context.Sound;

        private bool Juice => _context.Juice;

        public void Bind(ChallengeViewContext context, PerceptionState sense)
        {
            Listen(false);
            _context = context ?? new ChallengeViewContext();
            _sense = sense ?? new PerceptionState();
            // The run's own count; without a run (the Training Yard, the Lab) the row goes on from the last challenge.
            if (_context.PerfectsInARow.HasValue) _row = _context.PerfectsInARow.Value;
            Warm();
        }

        /// <summary>Perfects in a row so far, this challenge's included (tests read it).</summary>
        public int PerfectsInARow => _row;

        /// <summary>The blade's arc shows how long the row is.</summary>
        private void Warm()
        {
            if (_context.Hero != null) _context.Hero.Heat = PerfectRow.StepOf(_row);
        }

        /// <summary>
        /// While the view listens for the player's ear (<see cref="ChallengeView.Listening"/>),
        /// the music and ambience step back so its cues stand clear; false gives them back.
        /// </summary>
        public void Listen(bool on)
        {
            var sound = on ? Sound : null;
            if (_listeningTo == sound) return;
            _listeningTo?.Listen(this, false);
            _listeningTo = sound;
            _listeningTo?.Listen(this, true);
        }

        private SoundBank _listeningTo;

        /// <summary>The words, the juice and the hero's answer for one verdict.</summary>
        public void Verdict(ChallengeView view, ChallengeVerdict verdict, int index)
        {
            bool counted = view.CountsInRow(index);
            int before = _row;
            if (counted) _row = PerfectRow.After(_row, verdict.Judgement);
            bool broke = _row == 0 && PerfectRow.StepOf(before) > 0;
            Warm();

            if (view.Describe(verdict, index, out var style, out var main, out var sub))
            {
                int shown = broke ? before : counted && PerfectRow.StepOf(_row) > 0 ? _row : 0;
                _s.Popups.Show(style, main, sub, view.JudgeAnchor, view.Turn == ChallengeTurn.Offense && verdict.Judgement != StrikeJudgement.Perfect ? 0.85f : 1f, shown, broke);
            }

            // The end of a row is heard too: a low tek.
            if (broke && Juice) Sound?.Play(Sfx.Tek, 0.4f, 0.7f);

            bool perfect = verdict.Judgement == StrikeJudgement.Perfect && verdict.Landed;
            if (perfect) Perfect(BladeFollows(view, verdict), counted ? _row : 0);
            else if (verdict.Landed) Good(view.Turn, BladeFollows(view, verdict));
            else Fail(view.Turn, verdict, view.HeavyHit(verdict));

            if (view.Turn == ChallengeTurn.Defense) Defend(view, verdict);
        }

        /// <summary>A cut or a parry is on its way, so the weight belongs to the moment it lands (<see cref="Fire"/>).</summary>
        private bool BladeFollows(ChallengeView view, ChallengeVerdict verdict)
        {
            var hero = _context.Hero;
            if (!_context.HeroReactions || hero == null || !hero.Alive) return false;
            return view.Turn == ChallengeTurn.Offense || (view.Turn == ChallengeTurn.Defense && view.HeroAnswer(verdict) == DefenseKind.Parry);
        }

        /// <param name="row">The Perfects in a row, this one included; 0 when it counts in no row.</param>
        public void Perfect(bool bladeFollows = false, int row = 0)
        {
            if (!Juice) return;
            _context.Time?.Hitstop(bladeFollows ? JudgedHitstop : PerfectHitstop);
            if (!_sense.ReducedMotion)
            {
                _context.Camera?.Punch(2.2f);
                _context.Camera?.Shake(0.12f);
            }

            _s.Overlay.Flash(_sense.Theme.Amber, 0.28f, 0.26f);
            // Every third Perfect of a row has a quiet note, higher up the Hicaz scale each time.
            if (PerfectRow.Sings(row)) Sound?.Note(Mathf.Min(row - 1, 7), RowNote, 1);
            if (!bladeFollows) Sound?.Play(Sfx.Crit, 0.55f);
            Haptics.Light();
        }

        private void Good(ChallengeTurn turn, bool bladeFollows)
        {
            if (!Juice) return;
            if (turn == ChallengeTurn.Offense) Sound?.Play(Sfx.Hit, 0.6f);
            // A parry ticks once, as the blades touch (Fire).
            else if (!bladeFollows) Sound?.Play(Sfx.Tink, ParryTick);
        }

        private void Fail(ChallengeTurn turn, ChallengeVerdict verdict, bool heavy)
        {
            if (!Juice) return;
            bool hurts = verdict.IncomingScale > 0 && turn == ChallengeTurn.Defense;
            _s.Overlay.Flash(_sense.Theme.Danger, hurts ? (heavy ? 0.78f : 0.58f) : 0.34f, 0.32f);
            if (!_sense.ReducedMotion && turn != ChallengeTurn.Minigame) _context.Camera?.Shake(hurts ? (heavy ? 0.5f : 0.32f) : 0.15f);
            Sound?.Play(verdict.Judgement == StrikeJudgement.Whiff ? Sfx.Whiff : hurts ? Sfx.Hurt : Sfx.Click, 0.7f, hurts && heavy ? 0.8f : 1f);
            if (hurts) Haptics.Heavy();
        }

        // ---------- Sounds the views ask for ----------

        /// <summary>A darbuka stroke on the beat: dum or tek. Silent for a Tone-Deaf heir.</summary>
        public void Drum(bool dum, float volume = 0.6f, float pitch = 1f)
        {
            if (_sense.ToneDeaf) return;
            Sound?.Play(dum ? Sfx.Dum : Sfx.Tek, volume, pitch, 0.01f);
        }

        public void Play(Sfx sfx, float volume = 0.7f, float pitch = 1f) => Sound?.Play(sfx, volume, pitch);

        /// <summary>A sound the player acts on (<see cref="CueLevels"/>).</summary>
        public void Cue(Sfx sfx, float volume, float pitch = 1f) => Sound?.Cue(sfx, volume, pitch);

        /// <summary>An oud note: flasks, pins and coins climb the scale.</summary>
        public void Note(int degree, float volume = 0.6f, int octave = 0) => Sound?.Note(degree, volume, octave);

        /// <summary>A tonal beat (chant demo, anvil count-in): silent for a Tone-Deaf heir.</summary>
        public void BeatNote(int degree, float volume = 0.55f)
        {
            if (_sense.ToneDeaf) return;
            Sound?.Note(degree, volume);
        }

        // ---------- The enemy ----------

        public void EnemyWindup(float progress)
        {
            if (!_context.DriveEnemy || _context.Enemy == null) return;
            _context.Enemy.WindUp(progress);
        }

        public void EnemyStrike(float strength = 1f)
        {
            if (!_context.DriveEnemy || _context.Enemy == null) return;
            _context.Enemy.Strike(strength);
        }

        // ---------- The hero ----------

        private void Defend(ChallengeView view, ChallengeVerdict verdict)
        {
            var hero = _context.Hero;
            if (!_context.HeroReactions || hero == null || !hero.Alive) return;
            var answer = verdict.Landed ? view.HeroAnswer(verdict) : DefenseKind.None;
            if (answer == DefenseKind.Parry)
            {
                hero.Parry(verdict.Judgement == StrikeJudgement.Perfect);
                ScheduleParry(hero.Impact, verdict.Judgement == StrikeJudgement.Perfect);
            }
            else if (answer == DefenseKind.Dodge)
            {
                hero.Dodge(view.LastSwipe != SwipeDirection.None ? view.LastSwipe : SwipeDirection.Left);
            }
            else if (verdict.IncomingScale > 0)
            {
                bool heavy = view.HeavyHit(verdict);
                EnemyStrike(heavy ? 1.4f : 1f);
                hero.Hit(heavy);
                Schedule(hero.Impact, Spark.Hero, _sense.Theme.Danger);
            }
        }

        /// <summary>One cut of the hero's blade; sparks fly off the enemy as it lands when <paramref name="lands"/>.</summary>
        public void HeroSlash(SwipeDirection direction, bool heavy, bool lands, bool crit)
        {
            var hero = _context.Hero;
            Sound?.Play(Sfx.Swing, 0.45f, heavy ? 0.85f : 1.05f);
            if (!_context.HeroReactions || hero == null || !hero.Alive) return;
            hero.Slash(direction == SwipeDirection.None ? SwipeDirection.Right : direction, heavy);
            if (lands) Schedule(hero.Impact, crit ? Spark.EnemyHeavy : Spark.Enemy, crit ? _sense.Theme.Gold : _sense.Theme.Ivory);
        }

        public void HeroCounter(bool crit)
        {
            var hero = _context.Hero;
            if (!_context.HeroReactions || hero == null || !hero.Alive) return;
            hero.Counter();
            Schedule(hero.Impact, crit ? Spark.EnemyHeavy : Spark.Enemy, crit ? _sense.Theme.Gold : _sense.Theme.Ivory);
        }

        public void HeroFinisher()
        {
            var hero = _context.Hero;
            if (!_context.HeroReactions || hero == null || !hero.Alive) return;
            hero.Finisher();
            Schedule(hero.Impact, Spark.EnemyHeavy, _sense.Theme.Gold);
        }

        public void HeroParry(bool perfect)
        {
            var hero = _context.Hero;
            if (!_context.HeroReactions || hero == null || !hero.Alive) return;
            hero.Parry(perfect);
            ScheduleParry(hero.Impact, perfect);
        }

        public void HeroDodge(SwipeDirection direction)
        {
            var hero = _context.Hero;
            if (!_context.HeroReactions || hero == null || !hero.Alive) return;
            hero.Dodge(direction);
        }

        public void HeroFlinch(bool heavy)
        {
            var hero = _context.Hero;
            if (!_context.HeroReactions || hero == null || !hero.Alive) return;
            hero.Hit(heavy);
            Schedule(hero.Impact, Spark.Hero, _sense.Theme.Danger);
        }

        public void HeroCast()
        {
            var hero = _context.Hero;
            if (!_context.HeroReactions || hero == null || !hero.Alive) return;
            hero.Cast();
        }

        public void Reset()
        {
            for (int i = 0; i < MaxPending; i++) _pending[i].Kind = Spark.None;
        }

        /// <summary>Lands the scheduled sparks; <paramref name="dt"/> is game time, like the clips.</summary>
        public void Tick(float dt)
        {
            _clock += dt;
            for (int i = 0; i < MaxPending; i++)
            {
                if (_pending[i].Kind == Spark.None || _clock < _pending[i].At) continue;
                Fire(_pending[i]);
                _pending[i].Kind = Spark.None;
            }
        }

        private void ScheduleParry(float delay, bool perfect) =>
            Schedule(delay, perfect ? Spark.PerfectParry : Spark.Parry, perfect ? _sense.Theme.Gold : _sense.Theme.Ivory);

        private void Schedule(float delay, Spark kind, Color color)
        {
            for (int i = 0; i < MaxPending; i++)
            {
                if (_pending[i].Kind != Spark.None) continue;
                _pending[i] = new Pending { At = _clock + Mathf.Max(0f, delay), Kind = kind, Color = color };
                return;
            }
        }

        private void Fire(Pending pending)
        {
            var fx = _context.Fx;
            var hero = _context.Hero;
            // A run of Perfects warms the blows and makes them larger, a step at a time.
            int step = PerfectRow.StepOf(_row);
            var color = Color.Lerp(pending.Color, _sense.Theme.Ember, 0.2f * step);
            switch (pending.Kind)
            {
                case Spark.Parry:
                case Spark.PerfectParry:
                    if (hero != null) fx?.Parry(hero.ParrySpark, color, pending.Kind == Spark.PerfectParry, step);
                    if (pending.Kind == Spark.PerfectParry)
                    {
                        if (Juice) _context.Time?.Hitstop(ContactHitstop);
                        Sound?.Play(Sfx.Crit, 0.55f);
                    }

                    Sound?.Play(Sfx.Tink, ParryTick, 1.1f);
                    break;
                case Spark.Enemy:
                case Spark.EnemyHeavy:
                    var focus = _context.FocusPoint;
                    if (focus.HasValue)
                    {
                        bool heavy = pending.Kind == Spark.EnemyHeavy;
                        fx?.Blow(focus.Value, color, heavy, step);
                        if (heavy && !_sense.ReducedMotion) fx?.Shockwave(focus.Value, color, 2.2f);
                        _context.Enemy?.TakeHit(heavy, Color.white);
                        if (heavy && Juice) _context.Time?.Hitstop(ContactHitstop);
                    }

                    Sound?.Play(pending.Kind == Spark.EnemyHeavy ? Sfx.Crit : Sfx.Hit, 0.65f);
                    break;
                case Spark.Hero:
                    if (hero != null) fx?.Wound(hero.Focus, pending.Color, false);
                    break;
            }
        }

        private struct Pending
        {
            public float At;
            public Spark Kind;
            public Color Color;
        }
    }
}
