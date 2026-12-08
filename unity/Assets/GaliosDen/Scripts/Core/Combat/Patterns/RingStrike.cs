using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// The five ring patterns: Strike, Heavy Slam, Feint, Shadow Strike and
    /// Twin Strike. A ring closes on the impact. The hero answers with a TAP
    /// (a parry, judged by the ring windows) or a SWIPE in any direction (a
    /// dodge, judged by the wider dodge windows). A Heavy Slam cannot be
    /// parried: a tap is a hit at 1.5x, so it must be dodged.
    /// <para>
    /// Every gesture starts with a press, so a press is only judged once it
    /// proves to be a tap: on its release, against the moment the finger went
    /// down. If it turns into a swipe first, the swipe is judged as a dodge.
    /// A finger still down when the ring runs out counts as a tap.
    /// </para>
    /// <para>
    /// A Paranoid hero sometimes sees a decoy ring: it appears in the first
    /// half of the real ring's windup and closes too fast, before the real
    /// one. Pressing while it closes, when the real ring is not within its
    /// windows, is a Whiff.
    /// </para>
    /// <para>
    /// All times are seconds since the challenge started. Twin Strike's
    /// second ring is only scheduled once the first resolves, so read the
    /// current ring's members every frame rather than caching them.
    /// </para>
    /// </summary>
    public sealed class RingStrike : Challenge
    {
        /// <summary>Twin Strike's second ring is a quick follow-up, not a second full swing.</summary>
        private const double TwinFollowUpScale = 0.65;

        /// <summary>A breath between the twin rings, so the second never starts under the finger that answered the first.</summary>
        private const double TwinGapSeconds = 0.12;

        /// <summary>DESIGN: a Heavy Slam that gets through, or is tapped, takes 1.5x.</summary>
        private const double HeavyHitScale = 1.5;

        /// <summary>Pilot mistakes: an early answer lands this far before its window opens, so it is a clear Whiff.</summary>
        private const double EarlyMarginSeconds = 0.15;

        /// <summary>Pilot mistakes: a pilot that bites on a feint taps at this share of the fake ring's life.</summary>
        private const double FeintBiteFraction = 0.8;

        /// <summary>A decoy appears somewhere in this first share of the real ring's windup...</summary>
        private const double DecoyAppearsWithin = 0.5;

        /// <summary>...and closes over this share of the time the real ring has left, so it shrinks visibly too fast.</summary>
        private const double DecoyPaceMin = 0.55;

        private const double DecoyPaceMax = 0.75;

        private readonly double _followUpWindup;
        private readonly bool _hidden;
        private double _ringStart;
        private double _ringWindup;
        private double? _pressAt;

        public RingStrike(PatternId pattern, PatternContext context, IRandom random)
        {
            if (!Handles(pattern)) throw new ArgumentOutOfRangeException(nameof(pattern), pattern, "Not a ring pattern.");
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            Pattern = pattern;
            ParryWindows = TimingWindows.ForRing(context.Timing);
            DodgeWindows = PatternTuning.DodgeWindows(context.Timing);
            LateLimit = Math.Max(ParryWindows.GoodLate, DodgeWindows.GoodLate);
            Heavy = pattern == PatternId.Heavy;
            _hidden = !context.Timing.NeverFadeRings && (pattern == PatternId.Shadow || context.Timing.AlwaysFadeRings);
            _ringWindup = context.WindupSeconds;

            switch (pattern)
            {
                case PatternId.Feint:
                    FeintBreakAt = context.WindupSeconds * Balance.FeintBreakFraction;
                    _followUpWindup = FollowUp(context.WindupSeconds, Balance.QuickFollowUpScale);
                    RingCount = 2;
                    StrikeCount = 1;
                    Duration = FeintBreakAt.Value + _followUpWindup + LateLimit;
                    break;
                case PatternId.Twin:
                    _followUpWindup = FollowUp(context.WindupSeconds, TwinFollowUpScale);
                    RingCount = 2;
                    StrikeCount = 2;
                    Duration = context.WindupSeconds + LateLimit + TwinGapSeconds + _followUpWindup + LateLimit;
                    break;
                default:
                    RingCount = 1;
                    StrikeCount = 1;
                    Duration = context.WindupSeconds + LateLimit;
                    break;
            }

            // Rolled only for a Paranoid hero, so everyone else's seeds play the same.
            if (context.Timing.DecoyChance > 0 && random.NextDouble() < context.Timing.DecoyChance)
            {
                double realStart = FeintBreakAt.GetValueOrDefault();
                double realImpact = realStart + (pattern == PatternId.Feint ? _followUpWindup : context.WindupSeconds);
                double appears = realStart + random.NextDouble() * DecoyAppearsWithin * (realImpact - realStart);
                double pace = DecoyPaceMin + (DecoyPaceMax - DecoyPaceMin) * random.NextDouble();
                DecoyAppearsAt = appears;
                DecoyImpactTime = appears + (realImpact - appears) * pace;
            }
        }

        public PatternId Pattern { get; }

        public override string Verb => PatternCatalog.Info(Pattern).Verb;

        public override double Duration { get; }

        /// <summary>The windows a tap is judged with, after the hero's profile.</summary>
        public TimingWindows ParryWindows { get; }

        /// <summary>The wider windows a swipe is judged with, after the hero's profile.</summary>
        public TimingWindows DodgeWindows { get; }

        /// <summary>How long after the impact a ring stays open for a late answer: the later of the two windows.</summary>
        public double LateLimit { get; }

        /// <summary>Heavy Slam: draw the ring red. It cannot be parried, and a hit takes 1.5x.</summary>
        public bool Heavy { get; }

        /// <summary>False for a Heavy Slam, whose only answer is a dodge.</summary>
        public bool CanParry => !Heavy;

        /// <summary>Rings this pattern draws: 2 for Feint (fake, then real) and Twin, else 1.</summary>
        public int RingCount { get; }

        /// <summary>Verdicts this pattern ends in: 2 for Twin, else 1.</summary>
        public int StrikeCount { get; }

        /// <summary>The ring being shown, from 0. Feint's ring 0 is the fake one.</summary>
        public int RingIndex { get; private set; }

        /// <summary>Feint only: this ring will break, and any press now is a Whiff.</summary>
        public bool IsFakeRing => Pattern == PatternId.Feint && RingIndex == 0;

        /// <summary>Feint only: when the fake ring breaks and the real one starts. Null for other patterns.</summary>
        public double? FeintBreakAt { get; }

        /// <summary>When the current ring appeared. For Twin's second ring this is in the future during the short gap.</summary>
        public double RingStartedAt => _ringStart;

        /// <summary>How long the current ring takes to close.</summary>
        public double RingWindup => _ringWindup;

        /// <summary>When the current ring closes. For the fake ring, when it would have closed.</summary>
        public double ImpactTime => _ringStart + _ringWindup;

        /// <summary>0 as the current ring appears, 1 at the impact, above 1 while the late window is still open.</summary>
        public double RingProgress => Math.Max(0, (Elapsed - _ringStart) / _ringWindup);

        /// <summary>Twin only: the first ring has resolved and the second has not appeared yet. Input is ignored.</summary>
        public bool IsBetweenRings => Elapsed < _ringStart;

        /// <summary>
        /// When the current ring fades out (Shadow Strike, Night-Blind, Fog);
        /// null when it stays visible. Hiding changes only what is drawn: the
        /// darbuka keeps the beat and the windows stay the same.
        /// </summary>
        public double? HidesAfter => _hidden ? _ringStart + _ringWindup * Balance.HiddenRingFraction : (double?)null;

        public bool IsRingHidden => HidesAfter.HasValue && Elapsed >= HidesAfter.Value;

        /// <summary>A Paranoid hero's decoy ring was rolled for this attack.</summary>
        public bool HasDecoy => DecoyAppearsAt.HasValue;

        /// <summary>When the decoy ring appears; null without one.</summary>
        public double? DecoyAppearsAt { get; }

        /// <summary>When the decoy ring closes and vanishes, always before the real impact; null without one.</summary>
        public double? DecoyImpactTime { get; }

        /// <summary>0 as the decoy appears, 1 as it closes. Draw it like a real ring; only its pace gives it away.</summary>
        public double DecoyProgress => HasDecoy
            ? Math.Max(0, Math.Min(1, (Elapsed - DecoyAppearsAt.Value) / (DecoyImpactTime.Value - DecoyAppearsAt.Value)))
            : 0;

        /// <summary>The decoy is on screen and closing at <paramref name="time"/>.</summary>
        public bool IsDecoyClosingAt(double time) =>
            HasDecoy && time >= DecoyAppearsAt.Value && time <= DecoyImpactTime.Value;

        /// <summary>The patterns this class plays.</summary>
        public static bool Handles(PatternId pattern) =>
            pattern == PatternId.Strike || pattern == PatternId.Heavy || pattern == PatternId.Feint ||
            pattern == PatternId.Shadow || pattern == PatternId.Twin;

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            bool dodge = Heavy || skill.PrefersDodge;
            double noiseScale = (_hidden ? PatternTuning.HiddenRingNoiseScale : 1) * (dodge ? 1 : PatternTuning.ParryNoiseScale);
            var windows = dodge ? DodgeWindows : ParryWindows;

            if (Pattern == PatternId.Feint)
            {
                double breakAt = FeintBreakAt.GetValueOrDefault();
                // The feint's whole point: a pilot that bites touches the fake ring.
                if (plan.Mistake && HasDecoy) Answer(plan, dodge, DecoyImpactTime.GetValueOrDefault() + plan.Jitter());
                else if (plan.Mistake) plan.Tap(breakAt * FeintBiteFraction);
                else Answer(plan, dodge, breakAt + _followUpWindup + plan.Jitter(noiseScale));
                return plan.Build();
            }

            // A Paranoid hero's natural slip is answering the decoy as it closes; anyone else answers one ring early.
            bool biteDecoy = plan.Mistake && HasDecoy;
            int mistakeRing = plan.Mistake && !HasDecoy ? plan.Pick(StrikeCount) : -1;
            double start = 0;
            double windup = _ringWindup;
            for (int ring = 0; ring < StrikeCount; ring++)
            {
                double impact = start + windup;
                double at = ring == 0 && biteDecoy ? DecoyImpactTime.GetValueOrDefault() + plan.Jitter()
                    : ring == mistakeRing ? Math.Max(start + PatternTuning.SwipeLeadSeconds, impact - windows.GoodEarly - EarlyMarginSeconds)
                    : impact + plan.Jitter(noiseScale);
                double answered = Answer(plan, dodge, at);

                // The next twin ring hangs off the moment this one resolved.
                double resolved = Math.Min(Math.Max(0, answered), impact + LateLimit);
                start = resolved + TwinGapSeconds;
                windup = _followUpWindup;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            while (!IsDone)
            {
                if (IsFakeRing && Elapsed >= FeintBreakAt.GetValueOrDefault())
                {
                    StartRing(1, FeintBreakAt.GetValueOrDefault(), _followUpWindup);
                    continue;
                }

                if (Elapsed - ImpactTime > LateLimit)
                {
                    if (_pressAt.HasValue) ResolveTap(_pressAt.Value, ImpactTime + LateLimit);
                    else Resolve(StrikeJudgement.Late, DefenseKind.None, ImpactTime + LateLimit);
                    continue;
                }

                return;
            }
        }

        protected override void OnAction(PlayerAction action)
        {
            if (IsBetweenRings) return;
            switch (action.Kind)
            {
                case ActionKind.Press:
                    if (IsFakeRing) Resolve(StrikeJudgement.Whiff, DefenseKind.None, Elapsed);
                    else if (!_pressAt.HasValue) _pressAt = Elapsed;
                    return;
                case ActionKind.Release:
                    if (_pressAt.HasValue) ResolveTap(_pressAt.Value, Elapsed);
                    return;
                case ActionKind.Swipe:
                    if (IsFakeRing) Resolve(StrikeJudgement.Whiff, DefenseKind.None, Elapsed);
                    else Resolve(Judged(DodgeWindows, Elapsed), DefenseKind.Dodge, Elapsed);
                    return;
            }
        }

        /// <summary>Plans one answer at <paramref name="at"/>; returns when the ring will see it resolved.</summary>
        private static double Answer(PlanBuilder plan, bool dodge, double at)
        {
            if (dodge)
            {
                plan.Swipe(at, SwipeDirection.Left);
                return at;
            }

            plan.Tap(at);
            return at + PatternTuning.TapHoldSeconds;
        }

        private static double FollowUp(double windup, double scale) => Math.Max(Balance.MinSwingSeconds, windup * scale);

        private void StartRing(int index, double start, double windup)
        {
            RingIndex = index;
            _ringStart = start;
            _ringWindup = windup;
        }

        /// <summary>A press that turned out to be a tap: a parry, judged from when the finger went down.</summary>
        private void ResolveTap(double pressedAt, double now)
        {
            if (Heavy) Resolve(StrikeJudgement.Whiff, DefenseKind.None, now);
            else Resolve(Judged(ParryWindows, pressedAt), DefenseKind.Parry, now);
        }

        /// <summary>An answer at <paramref name="time"/>: a Whiff if it went for the decoy, else as the windows say.</summary>
        private StrikeJudgement Judged(TimingWindows windows, double time)
        {
            var judgement = windows.Judge(time - ImpactTime);
            return IsDecoyClosingAt(time) && !judgement.Lands() ? StrikeJudgement.Whiff : judgement;
        }

        private void Resolve(StrikeJudgement judgement, DefenseKind answer, double at)
        {
            _pressAt = null;
            if (!judgement.Lands()) Judge(ChallengeVerdict.Failed(judgement, Heavy ? HeavyHitScale : 1));
            else if (answer == DefenseKind.Parry) Judge(ChallengeVerdict.Parried(judgement));
            else Judge(ChallengeVerdict.Dodged(judgement));

            if (Pattern == PatternId.Twin && RingIndex == 0) StartRing(1, at + TwinGapSeconds, _followUpWindup);
            else Finish();
        }
    }
}
