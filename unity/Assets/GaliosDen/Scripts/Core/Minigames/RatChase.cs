using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>One peek of the Gold Rat: which hole, and when it pops up and ducks.</summary>
    public readonly struct RatVisit
    {
        public RatVisit(int hole, double startsAt, double endsAt)
        {
            Hole = hole;
            StartsAt = startsAt;
            EndsAt = endsAt;
        }

        public int Hole { get; }

        public double StartsAt { get; }

        public double EndsAt { get; }
    }

    /// <summary>
    /// Rat Hole: the Gold Rat darts between six holes; tap it five times in
    /// 7 s. Each peek can be caught once. Tapping an empty hole scares the
    /// rat down for the rest of that peek, so drumming on every hole never
    /// pays. Five catches is Perfect and ends the chase at once; three or
    /// four is Good; fewer and the rat gets away. The score is catches out of
    /// five, for DESIGN's pay per catch.
    /// <para>
    /// The rat's route is rolled up front and never peeks from the same hole
    /// twice in a row; each peek lasts the reaction floor or longer.
    /// </para>
    /// </summary>
    public sealed class RatChase : Challenge
    {
        public const int HoleCount = 6;

        /// <summary>DESIGN: five catches in 7 s.</summary>
        public const int CatchesNeeded = 5;

        private const double ChaseSeconds = 7;

        /// <summary>Three catches is still a Good chase.</summary>
        private const int GoodCatches = 3;

        /// <summary>Each peek lasts this long at tempo 1.</summary>
        private const double PeekSeconds = 0.9;

        private const double FirstPeekAt = 0.3;

        /// <summary>Holes sit in two rows of three, this far apart.</summary>
        private const double HoleSpacingX = 0.5;

        private const double HoleRowY = 0.25;

        /// <summary>A tap this close to a hole's centre taps that hole.</summary>
        private const double HoleRadius = 0.18;

        /// <summary>Pilots: how long it takes to spot the rat and get a finger on it.</summary>
        private const double AimReactionSeconds = 0.35;

        private const int HolesPerRow = 3;

        private readonly RatVisit[] _visits;
        private int _spentVisit = -1;

        public RatChase(MinigameContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            double peek = PatternTuning.ReactionAtTempo(PeekSeconds, context.Speed);
            int count = (int)Math.Ceiling((ChaseSeconds - FirstPeekAt) / peek);
            _visits = new RatVisit[count];
            int hole = -1;
            for (int i = 0; i < count; i++)
            {
                // Any hole but the one it just left.
                hole = hole < 0 ? random.Range(0, HoleCount - 1) : (hole + random.Range(1, HoleCount - 1)) % HoleCount;
                double start = FirstPeekAt + i * peek;
                _visits[i] = new RatVisit(hole, start, Math.Min(ChaseSeconds, start + peek));
            }
        }

        public override string Verb => MinigameCatalog.Info(MinigameId.RatChase).Verb;

        public override double Duration => ChaseSeconds;

        /// <summary>The rat's whole route.</summary>
        public IReadOnlyList<RatVisit> Visits => _visits;

        public int Catches { get; private set; }

        /// <summary>The peek on at <paramref name="time"/>, or null while the rat is underground.</summary>
        public int? VisitAt(double time)
        {
            for (int i = 0; i < _visits.Length; i++)
            {
                if (time >= _visits[i].StartsAt && time < _visits[i].EndsAt) return i;
            }

            return null;
        }

        /// <summary>Whether the rat shows at <paramref name="time"/>: in a peek that was neither caught nor scared off.</summary>
        public bool IsRatUp(double time)
        {
            int? visit = VisitAt(time);
            return visit.HasValue && visit.Value != _spentVisit;
        }

        /// <summary>Where a hole is, in action space: two rows of three.</summary>
        public static ActionPoint HolePosition(int hole) =>
            new ActionPoint((hole % HolesPerRow - 1) * HoleSpacingX, hole < HolesPerRow ? HoleRowY : -HoleRowY);

        /// <summary>The hole under a tap, or null when it misses every hole.</summary>
        public static int? HoleAt(double x, double y)
        {
            for (int hole = 0; hole < HoleCount; hole++)
            {
                if (HolePosition(hole).DistanceTo(x, y) <= HoleRadius) return hole;
            }

            return null;
        }

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double previous = double.NegativeInfinity;
            // The pilot cannot see which taps landed, so it chases every peek; taps after the fifth catch do nothing.
            for (int i = 0; i < _visits.Length; i++)
            {
                // The chase mistake: after the first peek the pilot falls a peek behind,
                // tapping where the rat just was, for the rest of the chase.
                var spot = HolePosition(plan.Mistake && i > 0 ? _visits[i - 1].Hole : _visits[i].Hole);
                double tap = PlanBuilder.After(previous, _visits[i].StartsAt + AimReactionSeconds + plan.Jitter());
                if (tap >= ChaseSeconds) break;
                plan.Tap(tap, spot.X + plan.Scatter(), spot.Y + plan.Scatter());
                previous = tap + PatternTuning.TapHoldSeconds;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            if (Elapsed < ChaseSeconds) return;
            var judgement = Catches >= GoodCatches ? StrikeJudgement.Good : StrikeJudgement.Late;
            Judge(judgement.Lands() ? MinigameResults.Cleared(judgement, Score) : MinigameResults.Failed(judgement, Score));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Press) return;
            int? visit = VisitAt(Elapsed);
            int? hole = HoleAt(action.X, action.Y);
            if (!visit.HasValue || visit.Value == _spentVisit || !hole.HasValue) return;

            // Caught or scared, the rat ducks for the rest of this peek.
            _spentVisit = visit.Value;
            if (hole.Value != _visits[visit.Value].Hole) return;
            Catches++;
            if (Catches < CatchesNeeded) return;
            Judge(MinigameResults.Cleared(StrikeJudgement.Perfect, Score));
            Finish();
        }

        private double Score => Catches / (double)CatchesNeeded;
    }
}
