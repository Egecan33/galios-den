using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>The shape of a hero's slash chain: how many beats, how hard each lands, and whether they are all chops.</summary>
    public sealed class AttackChainStyle
    {
        public AttackChainStyle(int beats, double hitScale, bool chopsOnly)
        {
            if (beats < 1) throw new ArgumentOutOfRangeException(nameof(beats));
            if (hitScale <= 0) throw new ArgumentOutOfRangeException(nameof(hitScale));
            Beats = beats;
            HitScale = hitScale;
            ChopsOnly = chopsOnly;
        }

        public int Beats { get; }

        /// <summary>Multiplies every beat's outgoing scale.</summary>
        public double HitScale { get; }

        /// <summary>Every arrow is ↓: a heavy weapon only chops.</summary>
        public bool ChopsOnly { get; }

        /// <summary>DESIGN: the chain every class swings unless it has its own: 3 beats at 1x.</summary>
        public static AttackChainStyle Standard { get; } = new AttackChainStyle(3, 1, false);

        /// <summary>DESIGN: the Duelist's 4 light beats.</summary>
        public static AttackChainStyle Light { get; } = new AttackChainStyle(4, 1, false);

        /// <summary>DESIGN: the Brute's 2 heavy beats at 1.5x each, always chops.</summary>
        public static AttackChainStyle Heavy { get; } = new AttackChainStyle(2, 1.5, true);
    }

    /// <summary>
    /// SLASH: the hero's turn. Beat markers, each with an arrow, slide to the
    /// strike line at the darbuka's tempo; swipe the arrow's way as each one
    /// arrives. One verdict per beat, in beat order: the right way with
    /// Perfect timing is a crit (2x the style's hit scale), with Good timing
    /// a hit (1x), and the wrong way or off the beat a miss (Whiff, 0x).
    /// Presses do nothing; nobody hits the hero on their own turn.
    /// <para>
    /// A swipe is judged against the nearest beat not yet judged. Beats it
    /// skips over are missed, and a beat that passes its window unanswered
    /// is missed, so a wild swipe costs a beat and flailing never pays.
    /// </para>
    /// <para>
    /// A Clumsy hero's slashes sometimes slip: which beats slip is rolled up
    /// front (<see cref="Slips"/>), and a slipped beat is a miss whatever the
    /// timing. Perfect Pitch widens only this chain's Perfect window.
    /// </para>
    /// </summary>
    public sealed class AttackChain : Challenge
    {
        /// <summary>DESIGN: beats are 0.42 s apart at tempo 1.</summary>
        private const double BeatSpacingSeconds = 0.42;

        /// <summary>DESIGN: the first beat reaches the strike line 0.6 s in, whatever the tempo, so the hand can find it.</summary>
        private const double FirstBeatAt = 0.6;

        /// <summary>DESIGN: ±0.06 s is Perfect and ±0.14 s Good, before the hero's window scales.</summary>
        private const double PerfectSeconds = 0.06;

        private const double GoodSeconds = 0.14;

        /// <summary>DESIGN: a crit deals 2x, a hit 1x, before the style's hit scale.</summary>
        private const double CritMultiplier = 2;

        private const double HitMultiplier = 1;

        private static readonly SwipeDirection[] Directions =
            { SwipeDirection.Left, SwipeDirection.Right, SwipeDirection.Up, SwipeDirection.Down };

        private readonly double[] _beatTimes;
        private readonly SwipeDirection[] _arrows;
        private readonly SwipeDirection[] _expected;
        private readonly StrikeJudgement?[] _results;
        private readonly bool[] _slips;
        private int _next;

        public AttackChain(AttackChainStyle style, PatternContext context, IRandom random)
        {
            Style = style ?? throw new ArgumentNullException(nameof(style));
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            BeatSpacing = PatternTuning.AtTempo(BeatSpacingSeconds, context.Speed);
            var timing = context.Timing;
            double good = GoodSeconds * timing.GoodScale;
            Windows = new TimingWindows(PerfectSeconds * timing.PerfectScale * timing.ChainPerfectScale, good, good);

            _beatTimes = new double[style.Beats];
            _arrows = new SwipeDirection[style.Beats];
            _expected = new SwipeDirection[style.Beats];
            _results = new StrikeJudgement?[style.Beats];
            _slips = new bool[style.Beats];
            for (int i = 0; i < style.Beats; i++)
            {
                _beatTimes[i] = FirstBeatAt + i * BeatSpacing;
                _arrows[i] = style.ChopsOnly ? SwipeDirection.Down : Directions[random.Range(0, Directions.Length - 1)];
                _expected[i] = timing.Expected(_arrows[i]);
            }

            // Rolled only for a Clumsy hero, so everyone else's seeds play the same.
            for (int i = 0; i < style.Beats && timing.SlipChance > 0; i++) _slips[i] = random.NextDouble() < timing.SlipChance;
        }

        public AttackChainStyle Style { get; }

        public override string Verb => "SLASH";

        public override double Duration => _beatTimes[_beatTimes.Length - 1] + Windows.GoodLate;

        /// <summary>When each beat reaches the strike line.</summary>
        public IReadOnlyList<double> BeatTimes => _beatTimes;

        /// <summary>The arrow drawn on each beat.</summary>
        public IReadOnlyList<SwipeDirection> Arrows => _arrows;

        /// <summary>The swipe each beat wants: its arrow, mirrored for a Mirror-Handed hero.</summary>
        public IReadOnlyList<SwipeDirection> ExpectedSwipes => _expected;

        /// <summary>Clumsy: the beats whose slash slips, a miss whatever the timing.</summary>
        public IReadOnlyList<bool> Slips => _slips;

        /// <summary>How each beat went so far; null for beats still coming.</summary>
        public IReadOnlyList<StrikeJudgement?> Results => _results;

        /// <summary>The first beat not judged yet; equals the beat count once the chain is over.</summary>
        public int NextBeat => _next;

        /// <summary>Seconds between beats at this tempo; views slide markers at this rate.</summary>
        public double BeatSpacing { get; }

        /// <summary>The windows around each beat, after the hero's profile (the same on both sides).</summary>
        public TimingWindows Windows { get; }

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double previous = double.NegativeInfinity;
            for (int i = 0; i < _beatTimes.Length; i++)
            {
                double at = PlanBuilder.After(previous + PatternTuning.SwipeLeadSeconds, _beatTimes[i] + plan.Jitter());
                // Every swipe can go the wrong way, at the pilot's mistake rate.
                var direction = plan.Slips() ? SweepAttack.Opposite(_expected[i]) : _expected[i];
                plan.Swipe(at, direction);
                previous = at + PatternTuning.TapHoldSeconds;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            while (_next < _beatTimes.Length && Elapsed - _beatTimes[_next] > Windows.GoodLate) Settle(_next, StrikeJudgement.Whiff);
            if (_next == _beatTimes.Length) Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Swipe) return;
            int beat = NearestPending();
            while (_next < beat) Settle(_next, StrikeJudgement.Whiff);

            var judgement = action.Direction == _expected[beat] && !_slips[beat] ? Windows.Judge(Elapsed - _beatTimes[beat]) : StrikeJudgement.Whiff;
            Settle(beat, judgement.Lands() ? judgement : StrikeJudgement.Whiff);
            if (_next == _beatTimes.Length) Finish();
        }

        private int NearestPending()
        {
            int nearest = _next;
            for (int i = _next + 1; i < _beatTimes.Length; i++)
            {
                if (Math.Abs(Elapsed - _beatTimes[i]) < Math.Abs(Elapsed - _beatTimes[nearest])) nearest = i;
            }

            return nearest;
        }

        private void Settle(int beat, StrikeJudgement judgement)
        {
            _results[beat] = judgement;
            _next = beat + 1;
            double multiplier = judgement == StrikeJudgement.Perfect ? CritMultiplier : HitMultiplier;
            Judge(Outcomes.Offense(judgement, multiplier * Style.HitScale));
        }
    }
}
