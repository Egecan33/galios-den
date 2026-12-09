using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>
    /// Sunken Chest: hold to haul a chest up on its chain, let go to give it
    /// slack. Holding winds tension on; letting go bleeds it off. The chest
    /// climbs only while the chain is held, and more than twice as fast while
    /// the tension is in the bite (the upper part of the gauge), so the quick
    /// way up is to ride close to the limit. At the limit a link slips: the
    /// chest drops back a little and the tension falls away. A second slip
    /// snaps the chain.
    /// <para>
    /// Something below tugs back two or three times: bubbles warn of it, then
    /// the tension jumps. A chain held tight when the tug comes slips. Up with
    /// no slip is Perfect, up with one is Good; a snapped chain or a chest
    /// still under water after 10 s fails. The score is how far up it got.
    /// </para>
    /// <para>
    /// The tugs are rolled up front and everything else follows from the
    /// finger alone. The motion is exact however long a frame is: each step
    /// runs to the next thing that happens (the bite, the limit, a tug, the top).
    /// </para>
    /// </summary>
    public sealed class ChainHaul : Challenge
    {
        /// <summary>DESIGN: the second slip snaps the chain.</summary>
        public const int MaxSlips = 2;

        /// <summary>From this tension up the chain bites and the chest climbs fast.</summary>
        public const double BiteTension = 0.55;

        /// <summary>DESIGN: 10 s to get the chest out, at any tempo.</summary>
        private const double LimitSeconds = 10;

        /// <summary>Tension wound on per second of holding at tempo 1, and bled off per second of slack at any tempo.</summary>
        private const double RisePerSecond = 0.8;

        private const double FallPerSecond = 1.6;

        /// <summary>Seconds of holding that bring the chest all the way up: in the bite, and below it.</summary>
        private const double BiteHaulSeconds = 3.4;

        private const double SlackHaulSeconds = 7.5;

        /// <summary>A slip leaves this much tension and drops the chest this far.</summary>
        private const double SlipTension = 0.3;

        private const double SlipDrop = 0.12;

        /// <summary>A tug adds this much tension at once.</summary>
        public const double TugJolt = 0.3;

        /// <summary>Bubbles warn of a tug this long before it, at tempo 1.</summary>
        private const double TugLeadSeconds = 0.8;

        /// <summary>DESIGN: two tugs, three from floor 7 on, spread over this stretch of the haul.</summary>
        private const int BaseTugs = 2;

        private const int ThirdTugFloor = 7;
        private const double FirstTugAfter = 2.0;
        private const double LastTugBefore = 8.0;
        private const double MinTugGapSeconds = 1.4;

        /// <summary>Pilots: the finger goes down this early, lets go at this tension and takes hold again at this one.</summary>
        private const double FingerDownAt = 0.15;

        private const double PilotReleaseTension = 0.86;
        private const double PilotGrabTension = 0.6;

        /// <summary>Letting go of a climbing needle is judged by eye, so a pilot's release carries this much more timing error.</summary>
        private const double ReleaseNoiseScale = 1.25;

        /// <summary>The bubbles count a tug in, so easing off for one is timed a little better than a plain action.</summary>
        private const double TugNoiseScale = 0.75;

        /// <summary>Pilots ease off so a tug finds the chain at this tension, and do not take hold again until it has passed.</summary>
        private const double PilotTugTension = 0.5;

        private const double PilotTugHysteresis = 0.1;

        /// <summary>Pilot mistakes: within this many pulls the pilot clamps on and never lets go again.</summary>
        private const int ClampWithinPulls = 3;

        /// <summary>The grain of a pilot's watching: it decides this often.</summary>
        private const double PilotStepSeconds = 1.0 / 240;

        private const double Epsilon = 1e-9;

        private readonly double[] _tugs;
        private readonly Haul _haul;

        public ChainHaul(MinigameContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            Rise = RisePerSecond * context.Speed;
            TugLead = PatternTuning.ReactionAtTempo(TugLeadSeconds, context.Speed);
            int count = context.Floor >= ThirdTugFloor ? BaseTugs + 1 : BaseTugs;
            _tugs = new double[count];
            double span = (LastTugBefore - FirstTugAfter) / count;
            for (int i = 0; i < count; i++)
            {
                // One tug in each stretch, never closer than the gap to the next.
                _tugs[i] = FirstTugAfter + i * span + random.NextDouble() * (span - MinTugGapSeconds);
            }

            _haul = new Haul(this, 1);
        }

        public override string Verb => MinigameCatalog.Info(MinigameId.ChainHaul).Verb;

        public override double Duration => LimitSeconds;

        /// <summary>Tension wound on per second of holding at this tempo.</summary>
        public double Rise { get; }

        /// <summary>Tension bled off per second of slack.</summary>
        public double Fall => FallPerSecond;

        /// <summary>When each tug comes.</summary>
        public IReadOnlyList<double> Tugs => _tugs;

        /// <summary>How long before a tug its bubbles rise.</summary>
        public double TugLead { get; }

        /// <summary>0 slack to 1 the limit.</summary>
        public double Tension => _haul.Tension;

        /// <summary>0 on the bottom to 1 out of the water.</summary>
        public double Progress => _haul.Progress;

        public bool IsHolding => _haul.Holding;

        /// <summary>Held in the bite: the chest is climbing fast.</summary>
        public bool IsBiting => _haul.Holding && _haul.Tension >= BiteTension;

        public int Slips => _haul.Slips;

        /// <summary>When the chain last slipped; negative before any slip.</summary>
        public double LastSlipAt => _haul.LastSlipAt;

        /// <summary>Tugs that have come so far.</summary>
        public int TugsPassed => _haul.NextTug;

        /// <summary>The tug whose bubbles are rising at <paramref name="time"/>, or null.</summary>
        public double? TugWarnedAt(double time)
        {
            int next = _haul.NextTug;
            if (next >= _tugs.Length || time < _tugs[next] - TugLead) return null;
            return _tugs[next];
        }

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            // The haul mistake: after a pull or two the pilot clamps on and never lets go, and the chain snaps.
            int clampAfter = plan.Mistake ? 1 + plan.Pick(ClampWithinPulls) : int.MaxValue;
            // A hand needs a moment between going down and coming up.
            double handGap = 0.5 / skill.TapsPerSecond;
            double y = PatternTuning.ThumbY;

            // The pilot plans pulls for the whole 10 s: a finger a frame late leaves the real chest a
            // little lower than the planned one, and the pulls after the top never reach the game.
            var haul = new Haul(this, double.PositiveInfinity);
            double last = FingerDownAt + Math.Abs(plan.Jitter());
            haul.Step(last);
            haul.Holding = true;
            plan.Add(last, PlayerAction.Press(0, y));
            int pulls = 1;
            double releaseAt = ReleasePoint(plan);
            double grabAt = GrabPoint(plan);
            double tugAt = TugPoint(plan);
            int tugSeen = 0;
            while (!haul.Over)
            {
                haul.Step(PilotStepSeconds);
                if (haul.Over) break;
                if (haul.NextTug != tugSeen)
                {
                    tugSeen = haul.NextTug;
                    tugAt = TugPoint(plan);
                }

                // With the chain let go now, this is the tension the next tug would find.
                bool warned = haul.NextTug < _tugs.Length && haul.Time >= _tugs[haul.NextTug] - TugLead;
                double atTug = warned ? haul.Tension - FallPerSecond * (_tugs[haul.NextTug] - haul.Time) : double.NegativeInfinity;
                bool clamped = pulls > clampAfter;
                bool want = haul.Holding
                    ? clamped || (haul.Tension < releaseAt && atTug < tugAt)
                    : haul.Tension <= grabAt && atTug < tugAt - PilotTugHysteresis;
                if (want == haul.Holding || haul.Time < last + handGap) continue;

                haul.Holding = want;
                last = haul.Time;
                plan.Add(last, want ? PlayerAction.Press(0, y) : PlayerAction.Release(0, y));
                if (want)
                {
                    pulls++;
                    releaseAt = ReleasePoint(plan);
                }
                else
                {
                    grabAt = GrabPoint(plan);
                }
            }

            if (haul.Holding) plan.Add(haul.Time + PatternTuning.TapHoldSeconds, PlayerAction.Release(0, y));
            return plan.Build();
        }

        /// <summary>A needle climbing at <see cref="Rise"/> turns a pilot's timing error into a tension error.</summary>
        private double ReleasePoint(PlanBuilder plan) => PilotReleaseTension + Rise * plan.Jitter(ReleaseNoiseScale);

        private double GrabPoint(PlanBuilder plan) => Math.Max(0, PilotGrabTension - FallPerSecond * Math.Abs(plan.Jitter()));

        private double TugPoint(PlanBuilder plan) => PilotTugTension + (Rise + FallPerSecond) * plan.Jitter(TugNoiseScale);

        protected override void OnAdvance()
        {
            _haul.Step(Elapsed - _haul.Time);
            if (!_haul.Over) return;
            double score = _haul.Progress;
            if (_haul.Up) Judge(MinigameResults.Cleared(_haul.Slips == 0 ? StrikeJudgement.Perfect : StrikeJudgement.Good, score));
            else if (_haul.Snapped) Judge(MinigameResults.Failed(StrikeJudgement.Whiff, score));
            else Judge(MinigameResults.Failed(StrikeJudgement.Late, score));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind == ActionKind.Press) _haul.Holding = true;
            else if (action.Kind == ActionKind.Release) _haul.Holding = false;
        }

        /// <summary>
        /// The chain's state and how it moves. The challenge owns one; a pilot
        /// planning its pulls runs another from the start, which is how it knows
        /// where the needle will be.
        /// </summary>
        private sealed class Haul
        {
            private readonly ChainHaul _game;
            private readonly double _top;

            /// <param name="top">The progress that ends the haul: 1, or infinity for a pilot planning past the top.</param>
            public Haul(ChainHaul game, double top)
            {
                _game = game;
                _top = top;
            }

            public double Time;
            public double Tension;
            public double Progress;
            public bool Holding;
            public int Slips;
            public int NextTug;
            public double LastSlipAt = -1;
            public bool Up;
            public bool Snapped;
            public bool TimedOut;

            public bool Over => Up || Snapped || TimedOut;

            public void Step(double seconds)
            {
                var tugs = _game._tugs;
                while (seconds > 0 && !Over)
                {
                    // Run to whichever comes first: the end of the step, the bite, the limit, slack, the top, a tug or time.
                    double step = Math.Min(seconds, LimitSeconds - Time);
                    if (NextTug < tugs.Length) step = Math.Min(step, tugs[NextTug] - Time);
                    double haulRate = 0;
                    if (Holding)
                    {
                        bool biting = Tension >= BiteTension;
                        haulRate = 1 / (biting ? BiteHaulSeconds : SlackHaulSeconds);
                        if (!biting) step = Math.Min(step, (BiteTension - Tension) / _game.Rise);
                        step = Math.Min(step, (1 - Tension) / _game.Rise);
                        step = Math.Min(step, (_top - Progress) / haulRate);
                    }
                    else if (Tension > 0)
                    {
                        step = Math.Min(step, Tension / FallPerSecond);
                    }

                    step = Math.Max(0, step);
                    Time += step;
                    seconds -= step;
                    Progress += haulRate * step;
                    Tension += (Holding ? _game.Rise : -FallPerSecond) * step;
                    if (Tension < Epsilon) Tension = 0;
                    if (Math.Abs(Tension - BiteTension) < Epsilon) Tension = BiteTension;

                    if (Progress >= _top - Epsilon)
                    {
                        Progress = _top;
                        Up = true;
                        return;
                    }

                    if (Holding && Tension >= 1 - Epsilon) Slip();
                    if (!Over && NextTug < tugs.Length && Time >= tugs[NextTug] - Epsilon)
                    {
                        NextTug++;
                        Tension += TugJolt;
                        if (Tension >= 1 - Epsilon) Slip();
                    }

                    if (!Over && Time >= LimitSeconds - Epsilon) TimedOut = true;
                }
            }

            private void Slip()
            {
                Slips++;
                LastSlipAt = Time;
                Tension = SlipTension;
                Progress = Math.Max(0, Progress - SlipDrop);
                if (Slips >= MaxSlips) Snapped = true;
            }
        }
    }
}
