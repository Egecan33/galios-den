using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>One telegraphed bolt: a marker glows on its lane, then the bolt lands there.</summary>
    public readonly struct Bolt
    {
        public Bolt(int lane, double markerAt, double landsAt)
        {
            Lane = lane;
            MarkerAt = markerAt;
            LandsAt = landsAt;
        }

        /// <summary><see cref="Lanes.Left"/>, <see cref="Lanes.Middle"/> or <see cref="Lanes.Right"/>.</summary>
        public int Lane { get; }

        /// <summary>When the marker appears on the lane.</summary>
        public double MarkerAt { get; }

        /// <summary>When the bolt lands; the hero is hit if standing in its lane at that moment.</summary>
        public double LandsAt { get; }
    }

    /// <summary>
    /// DODGE: the enemy fires telegraphed bolts at three lanes; drag the hero
    /// out of each marked lane before its bolt lands. It can only be dodged:
    /// no hits is a Perfect dodge, one hit still a dodge with chip damage,
    /// two or more a failure.
    /// <para>
    /// Half the bolts are aimed at the lane a sensible hero would be standing
    /// in, so the volley asks for real dodges; the rest fall anywhere.
    /// The schedule is always dodgeable by a human: one bolt lands at a time,
    /// at least <see cref="MinBoltGapSeconds"/> apart, each marker shows at
    /// least the reaction floor before its bolt, and a single step to a
    /// neighbouring lane always escapes the next bolt.
    /// </para>
    /// </summary>
    public sealed class VolleyAttack : Challenge
    {
        /// <summary>DESIGN: 4 bolts, one more every 6 floors of depth, at most 8.</summary>
        private const int BaseBolts = 4;

        private const int DepthPerExtraBolt = 6;
        private const int MaxBolts = 8;

        /// <summary>DESIGN: bolts land 0.7 s after their marker, at tempo 1.</summary>
        private const double MarkerLeadSeconds = 0.7;

        private const double FirstMarkerAt = 0.2;

        /// <summary>Bolts never land closer than this, whatever the tempo, so there is always time for one step.</summary>
        private const double MinBoltGapSeconds = 0.25;

        /// <summary>The gap between landings at tempo 1 is rolled in this range.</summary>
        private const double BoltGapMinSeconds = 0.35;

        private const double BoltGapMaxSeconds = 0.65;

        /// <summary>The volley is judged this long after the last bolt lands, so its blast reads before the verdict.</summary>
        private const double JudgeDelaySeconds = 0.1;

        /// <summary>The share of bolts aimed at where a sensible hero stands rather than at a random lane.</summary>
        private const double AimedShare = 0.5;

        /// <summary>DESIGN: each hit is 0.35x chip damage.</summary>
        private const double ChipScale = 0.35;

        /// <summary>Pilots: the reaction to a marker.</summary>
        private const double ReactAfterMarkerSeconds = 0.25;

        /// <summary>Pilots step into a lane this long after its bolt has landed, never before.</summary>
        private const double SettleSeconds = 0.02;

        /// <summary>Pilots put the finger on the hero this early.</summary>
        private const double FingerDownAt = 0.05;

        private readonly Bolt[] _bolts;
        private int _nextLanding;

        public VolleyAttack(PatternContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            int count = Math.Min(MaxBolts, BaseBolts + context.Depth / DepthPerExtraBolt);
            MarkerLead = PatternTuning.ReactionAtTempo(MarkerLeadSeconds, context.Speed);
            _bolts = new Bolt[count];
            double marker = FirstMarkerAt;
            int sensibleLane = Lanes.Middle;
            int? previousLane = null;
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    double gap = (BoltGapMinSeconds + (BoltGapMaxSeconds - BoltGapMinSeconds) * random.NextDouble()) / context.Speed;
                    marker += Math.Max(MinBoltGapSeconds, gap);
                }

                int lane = random.NextDouble() < AimedShare ? sensibleLane : random.Range(Lanes.Left, Lanes.Right);
                _bolts[i] = new Bolt(lane, marker, marker + MarkerLead);
                // Follow the hero the pilot's own rule would keep safe, so the next aim is fair.
                if (lane == sensibleLane) sensibleLane = StepAside(sensibleLane, previousLane);
                previousLane = lane;
            }

            JudgeAt = _bolts[count - 1].LandsAt + JudgeDelaySeconds;
        }

        public override string Verb => PatternCatalog.Info(PatternId.Volley).Verb;

        public override double Duration => JudgeAt;

        /// <summary>Every bolt, in landing order.</summary>
        public IReadOnlyList<Bolt> Bolts => _bolts;

        /// <summary>How long each marker shows before its bolt lands.</summary>
        public double MarkerLead { get; }

        /// <summary>When the volley is judged.</summary>
        public double JudgeAt { get; }

        /// <summary>The lane the hero stands in: wherever the finger last pressed or moved to.</summary>
        public int HeroLane { get; private set; } = Lanes.Middle;

        /// <summary>Bolts that have hit the hero so far.</summary>
        public int Hits { get; private set; }

        /// <summary>Bolts that have landed so far, hit or not.</summary>
        public int Landed => _nextLanding;

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double y = Lanes.HeroY;
            plan.Add(FingerDownAt, PlayerAction.Press(Lanes.CenterOf(Lanes.Middle), y));
            int lane = Lanes.Middle;
            double handFree = FingerDownAt;
            for (int i = 0; i < _bolts.Length; i++)
            {
                var bolt = _bolts[i];
                if (bolt.Lane != lane) continue;
                // The dodge mistake: the pilot freezes under the first bolt it has to
                // dodge and stays put for the rest of the volley.
                if (plan.Mistake) break;

                int? previousLane = i > 0 ? _bolts[i - 1].Lane : (int?)null;
                int target = StepAside(lane, previousLane);
                double start = bolt.MarkerAt + ReactAfterMarkerSeconds + plan.Jitter();
                if (i > 0 && target == previousLane) start = Math.Max(start, _bolts[i - 1].LandsAt + SettleSeconds);
                start = Math.Max(start, handFree);
                handFree = plan.Slide(start, new ActionPoint(Lanes.CenterOf(lane), y), new ActionPoint(Lanes.CenterOf(target), y), plan.DragPace);
                lane = target;
            }

            plan.Add(JudgeAt, PlayerAction.Release(Lanes.CenterOf(lane), y));
            return plan.Build();
        }

        protected override void OnAdvance()
        {
            while (_nextLanding < _bolts.Length && _bolts[_nextLanding].LandsAt <= Elapsed)
            {
                if (_bolts[_nextLanding].Lane == HeroLane) Hits++;
                _nextLanding++;
            }

            if (Elapsed < JudgeAt) return;
            if (Hits == 0) Judge(ChallengeVerdict.Dodged(StrikeJudgement.Perfect));
            else if (Hits == 1) Judge(ChallengeVerdict.Dodged(StrikeJudgement.Good, ChipScale, 1));
            else Judge(new ChallengeVerdict(StrikeJudgement.Late, ChipScale * Hits, hits: Hits));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind == ActionKind.Press || action.Kind == ActionKind.Move) HeroLane = Lanes.LaneOf(action.X);
        }

        /// <summary>
        /// One step to a neighbouring lane, which always leaves the marked one.
        /// From the middle, it avoids the lane whose bolt may not have landed yet.
        /// </summary>
        private static int StepAside(int lane, int? previousLane)
        {
            if (lane != Lanes.Middle) return Lanes.Middle;
            return previousLane == Lanes.Left ? Lanes.Right : Lanes.Left;
        }
    }
}
