using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Gestures;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>Whose turn a challenge belongs to; it decides the words and the hero's reaction.</summary>
    public enum ChallengeTurn
    {
        /// <summary>An enemy attack: answered with a parry or a dodge.</summary>
        Defense,

        /// <summary>The hero's own turn: the slash chain, a weak spot, the stagger.</summary>
        Offense,

        /// <summary>An event room.</summary>
        Minigame,
    }

    /// <summary>One sound cue's visual twin as shown: when (challenge clock) and which cue (the view's own numbering).</summary>
    public readonly struct CuePulse
    {
        public CuePulse(double at, int kind)
        {
            At = at;
            Kind = kind;
        }

        public double At { get; }

        public int Kind { get; }
    }

    /// <summary>
    /// Draws one kind of challenge as it advances. A view is built once (its
    /// parts and pools), then bound to each challenge of its kind in turn, so
    /// a fight never creates objects per attack. The presenter owns the clock,
    /// the input and the shared parts (pill, judgement words, touch
    /// feedback, juice); a view reads the challenge's public state every
    /// frame and adds its own feedback for actions and verdicts.
    /// <para>
    /// Views draw on the stage (<see cref="ChallengeStage"/>): action-space
    /// points map with <see cref="ActionSpace.ToStage(ActionPoint)"/>, world
    /// anchors with <see cref="ChallengeStage.WorldToStage"/>.
    /// </para>
    /// </summary>
    public abstract class ChallengeView : IKeyTargets
    {
        private CanvasGroup _backGroup;
        private CanvasGroup _cueGroup;
        private float _retire = -1f;

        protected ChallengeServices S { get; private set; }

        protected ChallengeViewContext Context { get; private set; }

        protected PerceptionState Sense { get; private set; }

        protected ChallengeTheme Theme => Sense.Theme;

        /// <summary>Parts that change rarely: tracks, lanes, guides.</summary>
        protected RectTransform Back { get; private set; }

        /// <summary>Parts that move every frame: rings, markers.</summary>
        protected RectTransform Cues { get; private set; }

        public Challenge Challenge { get; private set; }

        public bool Bound => Challenge != null;

        /// <summary>Seconds since the challenge started, as a float for drawing.</summary>
        protected float Now => Challenge != null ? (float)Challenge.Elapsed : 0f;

        /// <summary>Unscaled seconds since this view was bound, for idle motion.</summary>
        protected float Age { get; private set; }

        /// <summary>The last swipe the player made in this challenge, for the hero's dodge.</summary>
        public SwipeDirection LastSwipe { get; private set; }

        // ---------- What the presenter asks ----------

        public virtual ChallengeTurn Turn => ChallengeTurn.Defense;

        public virtual InputKind Input => InputKind.Tap;

        /// <summary>The words in the pill; the challenge's verb by default.</summary>
        public virtual string Verb => Challenge.Verb;

        /// <summary>Where the pill floats; null to ride above the enemy.</summary>
        public virtual Vector2? PillAnchor => null;

        /// <summary>Where judgement words pop.</summary>
        public virtual Vector2 JudgeAnchor => S.EnemyStage + new Vector2(0f, 230f);

        // What keys and a pad act on (IKeyTargets); a finger needs none of it.

        public virtual KeyboardStyle Keyboard => KeyboardStyle.Default;

        public virtual IReadOnlyList<ActionPoint> KeyPath => null;

        public virtual int KeyPathReached => 0;

        public virtual Vector2 KeyCursorStart => Vector2.zero;

        public virtual bool KeyCursorOver(Vector2 at) => false;

        public virtual int KeySpots => 0;

        public virtual int KeySpotStart => 0;

        public virtual Vector2 KeySpot(int index) => Vector2.zero;

        public virtual float KeySpotRadius => 90f;

        /// <summary>The keys that answer this challenge, for the verb pill.</summary>
        public virtual KeySign[] KeySigns => KeyCap.Answering(Keyboard, Input);

        public virtual bool SingleFinger => false;

        /// <summary>False when the view draws its own ink under the finger.</summary>
        public virtual bool TouchTrail => true;

        public virtual bool HoldRing => false;

        /// <summary>
        /// True for a game whose sounds tell the player what to do (a drummed
        /// rhythm, a beat to count, a winch's tension). Each such cue also has a
        /// twin on screen; starting one muted puts up the sound notice.
        /// </summary>
        public virtual bool SoundCues => false;

        /// <summary>True while the game listens for the player's ear: the music and ambience step back (<see cref="ChallengeFeedback.Listen"/>).</summary>
        public virtual bool Listening => false;

        private readonly System.Collections.Generic.List<CuePulse> _pulses = new System.Collections.Generic.List<CuePulse>();

        /// <summary>
        /// Every sound cue's visual twin this challenge has shown, in order: the
        /// challenge clock when it showed and what kind it was. The muted-play
        /// tests win the sound games by these alone.
        /// </summary>
        public System.Collections.Generic.IReadOnlyList<CuePulse> CuePulses => _pulses;

        /// <summary>Records a cue's visual twin, shown now (call it where the cue's sound is played).</summary>
        protected void Pulse(int kind = 0) => _pulses.Add(new CuePulse(Challenge != null ? Challenge.Elapsed : 0, kind));

        /// <summary>Where keyboard presses land, in action space; null for the thumb point.</summary>
        public virtual Vector2? KeyboardAim => null;

        /// <summary>
        /// The clip the hero answers a landed verdict with. Core reports some
        /// answers as dodges that the hero should not play as a sidestep (a
        /// Flurry blocked, a Grapple broken): those views answer Parry.
        /// </summary>
        public virtual DefenseKind HeroAnswer(ChallengeVerdict verdict) => verdict.Defense;

        /// <summary>
        /// The action the challenge receives for a gesture. By default the
        /// gesture's own; a room whose targets the player sees in the world
        /// (the rat holes, the flasks) maps a touch on a world target to the
        /// point the rules judge, so the thing that looks tappable is.
        /// </summary>
        public virtual PlayerAction MapInput(in GestureEvent e) => e.Action;

        /// <summary>
        /// Whether the run counts this verdict in its Perfects in a row: every
        /// answer in a fight, and an event room's first and only one.
        /// </summary>
        public virtual bool CountsInRow(int index) => Turn != ChallengeTurn.Minigame || index == 0;

        /// <summary>True while the attack on screen cannot be answered yet: a touch now is nothing, and the presenter says so.</summary>
        public virtual bool NotYet => false;

        /// <summary>Whether this verdict calls for a heavy flinch.</summary>
        public virtual bool HeavyHit(ChallengeVerdict verdict) => verdict.IncomingScale >= 1.35;

        // ---------- Lifecycle, driven by the presenter ----------

        /// <summary>The challenge type this view is pooled under.</summary>
        internal System.Type PoolKey { get; private set; }

        internal void Build(ChallengeServices services, System.Type key)
        {
            S = services;
            PoolKey = key;
            string name = key.Name;
            Back = Draw.Group(services.Stage.Back, name);
            Cues = Draw.Group(services.Stage.Cues, name);
            _backGroup = Back.gameObject.AddComponent<CanvasGroup>();
            _cueGroup = Cues.gameObject.AddComponent<CanvasGroup>();
            _backGroup.blocksRaycasts = false;
            _cueGroup.blocksRaycasts = false;
            OnBuild();
            SetVisible(false);
        }

        internal void Bind(Challenge challenge, ChallengeViewContext context, PerceptionState sense)
        {
            Challenge = challenge;
            Context = context;
            Sense = sense;
            Age = 0f;
            LastSwipe = SwipeDirection.None;
            _retire = -1f;
            _pulses.Clear();
            SetAlpha(1f);
            SetVisible(true);
            Back.SetAsLastSibling();
            Cues.SetAsLastSibling();
            OnBind();
        }

        internal void Tick(float dt)
        {
            Age += dt;
            OnTick(dt);
        }

        internal void Gesture(in GestureEvent e)
        {
            if (e.Action.Kind == ActionKind.Swipe) LastSwipe = e.Action.Direction;
            OnGesture(e);
        }

        internal void Judge(ChallengeVerdict verdict, int index) => OnJudged(verdict, index);

        /// <summary>The challenge is over: fade out while the last feedback plays.</summary>
        internal void Retire() => _retire = 0f;

        /// <summary>Advances the fade; true once the view is gone and can be reused.</summary>
        internal bool TickRetire(float dt)
        {
            if (_retire < 0f) return false;
            _retire += dt;
            Age += dt;
            OnTick(dt);
            float k = Mathf.Clamp01(_retire / RetireSeconds);
            SetAlpha(1f - k * k);
            if (k < 1f) return false;
            Unbind();
            return true;
        }

        internal void Unbind()
        {
            OnUnbind();
            SetVisible(false);
            Challenge = null;
            Context = null;
            _retire = -1f;
        }

        protected virtual float RetireSeconds => 0.3f;

        private void SetVisible(bool visible)
        {
            Back.gameObject.SetActive(visible);
            Cues.gameObject.SetActive(visible);
        }

        private void SetAlpha(float alpha)
        {
            _backGroup.alpha = alpha;
            _cueGroup.alpha = alpha;
        }

        /// <summary>Creates the view's parts and pools, once.</summary>
        protected abstract void OnBuild();

        /// <summary>Configures the parts for a new challenge.</summary>
        protected abstract void OnBind();

        /// <summary>Draws the challenge's current state; <paramref name="dt"/> is unscaled.</summary>
        protected abstract void OnTick(float dt);

        protected virtual void OnGesture(in GestureEvent e)
        {
        }

        protected virtual void OnJudged(ChallengeVerdict verdict, int index)
        {
        }

        protected virtual void OnUnbind()
        {
        }

        /// <summary>
        /// The words for a verdict. Defaults follow the turn: PERFECT / PARRY /
        /// DODGE / MISS for attacks, CRIT / HIT / MISS for the hero's turn,
        /// PERFECT / GOOD / FAILED for rooms. Return false for no words.
        /// </summary>
        public virtual bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            ChallengeWords.Default(Turn, verdict, out style, out main, out sub);
            return true;
        }

        // ---------- Helpers for views ----------

        protected Vector2 Stage(ActionPoint point) => ActionSpace.ToStage(point);

        protected Vector2 Stage(double x, double y) => ActionSpace.ToStage(x, y);

        /// <summary>A world anchor on the stage, or <paramref name="fallback"/> when there is none.</summary>
        protected Vector2 Anchor(Transform world, Vector2 fallback)
        {
            if (world == null) return fallback;
            return S.Stage.WorldToStage(world.position, out var at) ? at : fallback;
        }
    }

    /// <summary>The default judgement words.</summary>
    public static class ChallengeWords
    {
        public static void Default(ChallengeTurn turn, ChallengeVerdict verdict, out JudgementStyle style, out string main, out string sub)
        {
            var j = verdict.Judgement;
            sub = null;
            switch (turn)
            {
                case ChallengeTurn.Offense:
                    if (j == StrikeJudgement.Perfect)
                    {
                        style = JudgementStyle.Perfect;
                        main = "CRIT!";
                        sub = "PERFECT";
                    }
                    else if (j == StrikeJudgement.Good)
                    {
                        style = JudgementStyle.Good;
                        main = "HIT";
                    }
                    else
                    {
                        style = JudgementStyle.Miss;
                        main = "MISS";
                    }

                    return;
                case ChallengeTurn.Minigame:
                    if (j == StrikeJudgement.Perfect)
                    {
                        style = JudgementStyle.Perfect;
                        main = "PERFECT";
                    }
                    else if (j == StrikeJudgement.Good)
                    {
                        style = JudgementStyle.Good;
                        main = "GOOD";
                    }
                    else
                    {
                        style = JudgementStyle.Miss;
                        main = "FAILED";
                    }

                    return;
            }

            if (verdict.Landed)
            {
                bool perfect = j == StrikeJudgement.Perfect;
                if (verdict.Defense == DefenseKind.Dodge)
                {
                    style = perfect ? JudgementStyle.Perfect : JudgementStyle.Dodge;
                    main = perfect ? "PERFECT" : "DODGE";
                    sub = perfect ? "DODGE" : verdict.Hits > 0 ? "GRAZED" : null;
                }
                else
                {
                    style = perfect ? JudgementStyle.Perfect : JudgementStyle.Parry;
                    main = perfect ? "PERFECT" : "PARRY";
                    sub = perfect ? "PARRY" : null;
                }

                return;
            }

            style = JudgementStyle.Miss;
            main = "MISS";
            sub = j == StrikeJudgement.Whiff ? "TOO EARLY" : "TOO LATE";
        }
    }
}
