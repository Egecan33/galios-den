using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat
{
    /// <summary>What the player's finger did. Positions are in action space.</summary>
    public enum ActionKind
    {
        Press,
        Release,
        Swipe,
        Move,
    }

    public enum SwipeDirection
    {
        None,
        Left,
        Right,
        Up,
        Down,
    }

    /// <summary>
    /// One input, in a normalised action space: x runs from -1 (left edge) to 1
    /// (right edge), y from -1 (bottom) to 1 (top). The game maps the screen
    /// into it; challenges never see pixels. A gesture arrives as Press, any
    /// number of Moves, at most one Swipe (once the finger travels far and
    /// fast enough), then Release.
    /// </summary>
    public readonly struct PlayerAction
    {
        private PlayerAction(ActionKind kind, double x, double y, SwipeDirection direction)
        {
            Kind = kind;
            X = x;
            Y = y;
            Direction = direction;
        }

        public ActionKind Kind { get; }
        public double X { get; }
        public double Y { get; }

        /// <summary>Set for <see cref="ActionKind.Swipe"/> only.</summary>
        public SwipeDirection Direction { get; }

        public static PlayerAction Press(double x = 0, double y = 0) => new PlayerAction(ActionKind.Press, x, y, SwipeDirection.None);
        public static PlayerAction Release(double x = 0, double y = 0) => new PlayerAction(ActionKind.Release, x, y, SwipeDirection.None);
        public static PlayerAction Move(double x, double y) => new PlayerAction(ActionKind.Move, x, y, SwipeDirection.None);

        /// <summary>A swipe; x and y are where the finger went down.</summary>
        public static PlayerAction Swipe(SwipeDirection direction, double x = 0, double y = 0)
        {
            if (direction == SwipeDirection.None) throw new ArgumentOutOfRangeException(nameof(direction));
            return new PlayerAction(ActionKind.Swipe, x, y, direction);
        }

        public override string ToString() =>
            Kind == ActionKind.Swipe ? $"Swipe {Direction} ({X:0.##}, {Y:0.##})" : $"{Kind} ({X:0.##}, {Y:0.##})";
    }

    /// <summary>How the hero answered one enemy attack.</summary>
    public enum DefenseKind
    {
        /// <summary>Not a defence: an offence beat, a minigame, or the attack got through.</summary>
        None,

        /// <summary>Met head-on with tight timing. Parry every attack of a combo and the hero counters.</summary>
        Parry,

        /// <summary>Avoided with a wider window. Safe, but it breaks the counter.</summary>
        Dodge,
    }

    /// <summary>
    /// How a challenge ended for one beat. On the enemy's turn each attack
    /// ends in one of these: parried, dodged, or taken. On the hero's turn
    /// each beat of the attack chain ends in one: Perfect (crit), Good (hit)
    /// or a miss. A minigame ends in exactly one.
    /// </summary>
    public readonly struct ChallengeVerdict
    {
        public ChallengeVerdict(StrikeJudgement judgement, double incomingScale, double outgoingScale = 1, double score = 0, int hits = 0, DefenseKind defense = DefenseKind.None)
        {
            if (incomingScale < 0) throw new ArgumentOutOfRangeException(nameof(incomingScale));
            if (outgoingScale < 0) throw new ArgumentOutOfRangeException(nameof(outgoingScale));
            Judgement = judgement;
            IncomingScale = incomingScale;
            OutgoingScale = outgoingScale;
            Score = Math.Max(0, Math.Min(1, score));
            Hits = hits;
            Defense = defense;
        }

        /// <summary>Parry or Dodge when an enemy attack was answered; None otherwise.</summary>
        public DefenseKind Defense { get; }

        /// <summary>An enemy attack met with a parry, perfect or not; counts toward the combo counter.</summary>
        public static ChallengeVerdict Parried(StrikeJudgement judgement, double outgoingScale = 1) =>
            new ChallengeVerdict(judgement, 0, outgoingScale, 1, 0, DefenseKind.Parry);

        /// <summary>An enemy attack avoided; <paramref name="chipScale"/> of it may still graze the hero.</summary>
        public static ChallengeVerdict Dodged(StrikeJudgement judgement, double chipScale = 0, int hits = 0) =>
            new ChallengeVerdict(judgement, chipScale, 1, 1, hits, DefenseKind.Dodge);

        public StrikeJudgement Judgement { get; }

        /// <summary>Share of the enemy's attack roll the hero takes. 0 when the challenge was beaten cleanly.</summary>
        public double IncomingScale { get; }

        /// <summary>Multiplier on the hero's counter when the judgement lands.</summary>
        public double OutgoingScale { get; }

        /// <summary>0 to 1: how much of a minigame was won (coins, catches). Unused by most patterns.</summary>
        public double Score { get; }

        /// <summary>How many times the hero was hit inside the challenge (Volley bolts, Spike Run spikes).</summary>
        public int Hits { get; }

        public bool Landed => Judgement.Lands();

        /// <summary>Beaten cleanly: the counter lands and nothing gets through.</summary>
        public static ChallengeVerdict Beaten(StrikeJudgement judgement, double outgoingScale = 1) =>
            new ChallengeVerdict(judgement, 0, outgoingScale, 1);

        /// <summary>Failed: no counter, the hero takes <paramref name="incomingScale"/> of the attack.</summary>
        public static ChallengeVerdict Failed(StrikeJudgement judgement, double incomingScale = 1) =>
            new ChallengeVerdict(judgement, incomingScale, 1, 0);

        public override string ToString() => $"{Judgement} in x{IncomingScale:0.##} out x{OutgoingScale:0.##}";
    }

    /// <summary>
    /// The hero's side of every challenge: how forgiving the windows are and
    /// which senses the hero lacks. Built once per run from class, genes,
    /// manor, heirlooms and curses; challenges only read it.
    /// </summary>
    public sealed class TimingProfile
    {
        public static TimingProfile Default => new TimingProfile();

        /// <summary>Multiplies the Perfect window of every timed challenge.</summary>
        public double PerfectScale { get; set; } = 1;

        /// <summary>Multiplies the Good window of every timed challenge.</summary>
        public double GoodScale { get; set; } = 1;

        /// <summary>Multiplies the dodge window of every attack that can be dodged.</summary>
        public double DodgeScale { get; set; } = 1;

        /// <summary>Multiplies how many taps mash challenges need. Below 1 is easier.</summary>
        public double MashScale { get; set; } = 1;

        /// <summary>Multiplies how close a trace must pass to each glyph dot.</summary>
        public double TraceRadiusScale { get; set; } = 1;

        /// <summary>Multiplies the time limit of Sigil, Chant and the rune door.</summary>
        public double ExtraTimeScale { get; set; } = 1;

        /// <summary>Mirror-Handed: swipes count mirrored (the arrow left wants a swipe right).</summary>
        public bool MirrorSwipes { get; set; }

        /// <summary>Night-Blind or the Fog curse: every ring fades halfway.</summary>
        public bool AlwaysFadeRings { get; set; }

        /// <summary>Ghost-Touched: rings never fade, even Shadow strikes. Wins over every fade.</summary>
        public bool NeverFadeRings { get; set; }

        /// <summary>Perfect Pitch: multiplies the Perfect window of the slash chain only.</summary>
        public double ChainPerfectScale { get; set; } = 1;

        /// <summary>Paranoid: chance per ring attack of an extra decoy ring that must not be tapped.</summary>
        public double DecoyChance { get; set; }

        /// <summary>Clumsy: chance per slash that it slips whatever the timing.</summary>
        public double SlipChance { get; set; }

        /// <summary>Hex Thread: feints show themselves as they start.</summary>
        public bool FeintTell { get; set; }

        /// <summary>Tone-Deaf: no beat or chant sounds. Presentation reads it; rules do not change.</summary>
        public bool Silent { get; set; }

        public TimingProfile Clone() => (TimingProfile)MemberwiseClone();

        public SwipeDirection Expected(SwipeDirection shown)
        {
            if (!MirrorSwipes) return shown;
            switch (shown)
            {
                case SwipeDirection.Left: return SwipeDirection.Right;
                case SwipeDirection.Right: return SwipeDirection.Left;
                case SwipeDirection.Up: return SwipeDirection.Down;
                case SwipeDirection.Down: return SwipeDirection.Up;
                default: return shown;
            }
        }
    }

    /// <summary>How well a bot plays a challenge's planned solution.</summary>
    public readonly struct PilotSkill
    {
        public PilotSkill(double timingNoise, double mistakeChance, double tapsPerSecond, DefenseKind preference = DefenseKind.Parry)
        {
            TimingNoise = timingNoise;
            MistakeChance = mistakeChance;
            TapsPerSecond = tapsPerSecond;
            Preference = preference;
        }

        /// <summary>
        /// How the bot answers an attack that can be both parried and dodged.
        /// Parry (also what None and the default mean) goes for the counter;
        /// Dodge takes the wider, safer window. Attacks with only one answer ignore it.
        /// </summary>
        public DefenseKind Preference { get; }

        public bool PrefersDodge => Preference == DefenseKind.Dodge;

        /// <summary>The same hands, answering attacks the other way.</summary>
        public PilotSkill Preferring(DefenseKind preference) =>
            new PilotSkill(TimingNoise, MistakeChance, TapsPerSecond, preference);

        /// <summary>Standard deviation, in seconds, added to every planned action.</summary>
        public double TimingNoise { get; }

        /// <summary>Chance per challenge to make a real mistake (wrong direction, early tap, lift mid-trace).</summary>
        public double MistakeChance { get; }

        /// <summary>How fast the bot can mash.</summary>
        public double TapsPerSecond { get; }

        public static PilotSkill Perfect => new PilotSkill(0, 0, 9);
        public static PilotSkill Human => new PilotSkill(0.045, 0.06, 6.5);
        public static PilotSkill Novice => new PilotSkill(0.09, 0.15, 4.5);
    }

    /// <summary>An action a pilot should perform <see cref="At"/> seconds after the challenge started.</summary>
    public readonly struct ScheduledAction
    {
        public ScheduledAction(double at, PlayerAction action)
        {
            At = at;
            Action = action;
        }

        public double At { get; }
        public PlayerAction Action { get; }
    }

    /// <summary>
    /// A short test of the player's hands: an enemy attack pattern or an event
    /// minigame. It runs on its own clock and reports verdicts; it knows
    /// nothing about screens, sounds or the run around it.
    /// <para>
    /// Contract: all randomness is drawn in the constructor, so the timeline
    /// is fixed by the player's actions alone and <see cref="PlanSolution"/>
    /// can be computed up front. Time only moves through <see cref="Advance"/>;
    /// an action applies at the current <see cref="Elapsed"/>.
    /// </para>
    /// </summary>
    public abstract class Challenge
    {
        private readonly List<ChallengeVerdict> _verdicts = new List<ChallengeVerdict>();

        /// <summary>Raised once per strike; Twin Strike raises it twice.</summary>
        public event Action<ChallengeVerdict> Judged;

        /// <summary>The short instruction shown as the challenge starts: TAP, HOLD, SWIPE, MASH…</summary>
        public abstract string Verb { get; }

        /// <summary>Seconds since the challenge started.</summary>
        public double Elapsed { get; private set; }

        /// <summary>The time it lasts if the player does nothing; views use it for bars and rings.</summary>
        public abstract double Duration { get; }

        public bool IsDone { get; private set; }

        public IReadOnlyList<ChallengeVerdict> Verdicts => _verdicts;

        public void Advance(double deltaSeconds)
        {
            if (deltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (IsDone) return;
            Elapsed += deltaSeconds;
            OnAdvance();
        }

        public void Handle(PlayerAction action)
        {
            if (IsDone) return;
            OnAction(action);
        }

        /// <summary>
        /// The actions that beat this challenge, timed from its start, played
        /// as a bot of the given skill would. Noise and mistakes come from
        /// <paramref name="random"/>, never from the challenge's own stream.
        /// </summary>
        public abstract IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random);

        /// <summary>Called after the clock moves. Resolve anything that timed out here.</summary>
        protected abstract void OnAdvance();

        protected abstract void OnAction(PlayerAction action);

        protected void Judge(ChallengeVerdict verdict)
        {
            if (IsDone) throw new InvalidOperationException("The challenge is already over.");
            _verdicts.Add(verdict);
            Judged?.Invoke(verdict);
        }

        protected void Finish() => IsDone = true;

        /// <summary>
        /// Gaussian noise for pilots. Internal as well as protected so the
        /// shared plan helpers roll noise exactly the way challenges do.
        /// </summary>
        protected internal static double Noise(IRandom random, double sigma)
        {
            if (sigma <= 0) return 0;
            double u1 = 1.0 - random.NextDouble();
            double u2 = random.NextDouble();
            return sigma * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }
    }
}
