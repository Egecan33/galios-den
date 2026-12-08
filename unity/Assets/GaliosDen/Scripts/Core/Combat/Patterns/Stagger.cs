using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>
    /// The reward for parrying a whole combo: the enemy reels and the hero
    /// slashes freely. Every swipe, any way, is a slash (Good, 0.35x), up to
    /// <see cref="MaxSlashes"/>. Three arrows show a finisher: swipe them in
    /// order and it lands (Perfect, 1.5x, or 2.5x when every parry of the
    /// combo was Perfect) and the stagger ends at once. A wrong swipe still
    /// slashes but starts the finisher over. Time running out simply ends
    /// the stagger; it has no failure verdict.
    /// <para>
    /// A Clumsy hero's slashes sometimes slip: which of the slashes slip is
    /// rolled up front (<see cref="SlashSlips"/>). A slipped slash is a miss
    /// (Whiff, 0x) and, since the blade never landed, starts the finisher over.
    /// </para>
    /// </summary>
    public sealed class Stagger : Challenge
    {
        /// <summary>DESIGN: the enemy reels for 2.4 s at tempo 1, never under 1.2 s.</summary>
        private const double WindowSeconds = 2.4;

        private const double MinWindowSeconds = 1.2;

        /// <summary>DESIGN: up to 8 slashes, each 0.35x an attack roll.</summary>
        private const int SlashLimit = 8;

        private const double SlashOutgoing = 0.35;

        private const int FinisherLength = 3;

        /// <summary>DESIGN: the finisher lands for 1.5x, or 2.5x after an all-Perfect combo.</summary>
        private const double FinisherOutgoing = 1.5;

        private const double PerfectFinisherOutgoing = 2.5;

        /// <summary>Pilots keep this much of the window spare, so the last swipe is not lost to the bell.</summary>
        private const double SpareSeconds = 0.1;

        /// <summary>Pilots keep a steadier rhythm between swipes than their reaction to the start.</summary>
        private const double SwipeJitterScale = 0.25;

        private static readonly SwipeDirection[] Directions =
            { SwipeDirection.Left, SwipeDirection.Right, SwipeDirection.Up, SwipeDirection.Down };

        private readonly SwipeDirection[] _arrows = new SwipeDirection[FinisherLength];
        private readonly SwipeDirection[] _expected = new SwipeDirection[FinisherLength];
        private readonly bool[] _slips = new bool[SlashLimit];

        public Stagger(bool allPerfect, PatternContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));
            AllPerfect = allPerfect;
            Window = Math.Max(MinWindowSeconds, PatternTuning.AtTempo(WindowSeconds, context.Speed));
            for (int i = 0; i < FinisherLength; i++)
            {
                _arrows[i] = Directions[random.Range(0, Directions.Length - 1)];
                _expected[i] = context.Timing.Expected(_arrows[i]);
            }

            // Rolled only for a Clumsy hero, so everyone else's seeds play the same.
            for (int i = 0; i < SlashLimit && context.Timing.SlipChance > 0; i++) _slips[i] = random.NextDouble() < context.Timing.SlipChance;
        }

        public override string Verb => "STAGGER";

        public override double Duration => Window;

        /// <summary>How long the enemy reels.</summary>
        public double Window { get; }

        /// <summary>Every parry of the combo was Perfect, so the finisher hits harder.</summary>
        public bool AllPerfect { get; }

        /// <summary>The finisher's outgoing scale.</summary>
        public double FinisherScale => AllPerfect ? PerfectFinisherOutgoing : FinisherOutgoing;

        /// <summary>The finisher's arrows, as drawn over the enemy.</summary>
        public IReadOnlyList<SwipeDirection> FinisherArrows => _arrows;

        /// <summary>The swipes that count for each arrow: mirrored for a Mirror-Handed hero.</summary>
        public IReadOnlyList<SwipeDirection> FinisherSwipes => _expected;

        /// <summary>Finisher arrows matched so far, 0 to 3; a wrong swipe puts it back to 0.</summary>
        public int FinisherProgress { get; private set; }

        public bool FinisherLanded => FinisherProgress == FinisherLength;

        /// <summary>Clumsy: which of the slashes, in swipe order, slip.</summary>
        public IReadOnlyList<bool> SlashSlips => _slips;

        /// <summary>Slashes swung so far, slipped ones included.</summary>
        public int Slashes { get; private set; }

        public int MaxSlashes => SlashLimit;

        public double TimeLeft => Math.Max(0, Window - Elapsed);

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double interval = 1 / plan.SwipesPerSecond;
            double start = Math.Max(PatternTuning.SwipeLeadSeconds, PatternTuning.ReactionSeconds + plan.Jitter());
            double lastSwipe = Window - SpareSeconds;
            int swipesThatFit = Math.Max(0, (int)Math.Floor((lastSwipe - start) / interval) + 1);
            // Bank the free slashes the time allows, then go for the finisher.
            int freeSlashes = Math.Max(0, Math.Min(SlashLimit - FinisherLength, swipesThatFit - FinisherLength));

            int progress = 0;
            double previous = double.NegativeInfinity;
            for (int swipe = 0; progress < FinisherLength; swipe++)
            {
                double at = PlanBuilder.After(previous + PatternTuning.SwipeLeadSeconds, start + swipe * interval + plan.Jitter(SwipeJitterScale));
                if (at >= Window) break;

                SwipeDirection direction;
                if (swipe < freeSlashes)
                {
                    // Any way but the first arrow's, so the finisher waits at the start.
                    direction = SweepAttack.Opposite(_expected[0]);
                }
                else if (plan.Slips())
                {
                    direction = SweepAttack.Opposite(_expected[progress]);
                    progress = 0;
                }
                else
                {
                    direction = _expected[progress];
                    // A slipped blade restarts the finisher; the pilot sees it and starts over.
                    progress = swipe < SlashLimit && _slips[swipe] ? 0 : progress + 1;
                }

                plan.Swipe(at, direction);
                previous = at + PatternTuning.TapHoldSeconds;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed >= Window) Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Swipe) return;
            bool slipped = false;
            if (Slashes < SlashLimit)
            {
                slipped = _slips[Slashes];
                Slashes++;
                Judge(Outcomes.Offense(slipped ? StrikeJudgement.Whiff : StrikeJudgement.Good, SlashOutgoing));
            }

            FinisherProgress = !slipped && action.Direction == _expected[FinisherProgress] ? FinisherProgress + 1 : 0;
            if (!FinisherLanded) return;
            Judge(Outcomes.Offense(StrikeJudgement.Perfect, FinisherScale));
            Finish();
        }
    }
}
