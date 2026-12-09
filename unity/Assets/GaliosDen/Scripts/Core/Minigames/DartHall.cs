using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>How a dart ended.</summary>
    public enum DartFate
    {
        /// <summary>Still in its slot or in the air.</summary>
        Flying,

        /// <summary>Knocked away by a swipe toward its side.</summary>
        Deflected,

        /// <summary>It reached the hero.</summary>
        Hit,
    }

    /// <summary>One dart of the gallery: the side it flies in from and when.</summary>
    public readonly struct Dart
    {
        public Dart(SwipeDirection side, SwipeDirection answer, double shownAt, double arrivesAt)
        {
            Side = side;
            Answer = answer;
            ShownAt = shownAt;
            ArrivesAt = arrivesAt;
        }

        /// <summary>The side it comes from, as drawn: Left is the left wall, Up the ceiling.</summary>
        public SwipeDirection Side { get; }

        /// <summary>The swipe that knocks it away: toward <see cref="Side"/>, or its mirror for a Mirror-Handed hero.</summary>
        public SwipeDirection Answer { get; }

        /// <summary>When it leaves its slot and can be answered.</summary>
        public double ShownAt { get; }

        /// <summary>When it reaches the hero.</summary>
        public double ArrivesAt { get; }
    }

    /// <summary>
    /// Dart Gallery: darts fly in from the four sides one after another, each
    /// a little sooner after the last, so later ones share the air. Swipe
    /// toward a dart's side while it flies to knock it away. A swipe toward a
    /// side with no dart in the air opens the guard: the nearest dart can no
    /// longer be stopped. Swipes with nothing in the air cost nothing. No
    /// hits is Perfect, at most two is Good, more and the gallery wins. The
    /// score is the share of darts knocked away and the hits the ones that landed.
    /// <para>
    /// Every dart flies for at least the reaction floor, and a swipe answers
    /// the nearest dart from its side, so two in the air can be answered in
    /// either order.
    /// </para>
    /// </summary>
    public sealed class DartHall : Challenge
    {
        /// <summary>DESIGN: seven darts, one more every five floors, at most nine.</summary>
        private const int BaseDarts = 7;

        private const int FloorsPerExtraDart = 5;
        private const int MaxDarts = 9;

        /// <summary>At tempo 1: a dart flies this long from its slot to the hero.</summary>
        private const double FlightSeconds = 0.85;

        /// <summary>At tempo 1: the wait before the second dart; each later wait is this share of the one before.</summary>
        private const double FirstGapSeconds = 1.05;

        private const double GapShrink = 0.9;

        /// <summary>Darts never leave their slots closer together than this, however fast the tempo.</summary>
        private const double MinGapSeconds = 0.4;

        private const double FirstDartAt = 0.6;

        /// <summary>DESIGN: two darts is still a Good gallery.</summary>
        private const int MaxGoodHits = 2;

        /// <summary>Pilots: how long it takes to read a dart's side and start the swipe.</summary>
        private const double ReadSeconds = 0.3;

        /// <summary>Pilots do not swing at a dart they cannot reach this long before it lands.</summary>
        private const double ReachMarginSeconds = 0.03;

        /// <summary>Pilot mistakes: the pilot freezes with at least this many darts still to come, enough to lose the gallery.</summary>
        private const int FreezeWithDartsLeft = 3;

        private static readonly SwipeDirection[] Sides =
            { SwipeDirection.Left, SwipeDirection.Right, SwipeDirection.Up, SwipeDirection.Down };

        private readonly Dart[] _darts;
        private readonly DartFate[] _fates;
        private readonly bool[] _open;
        private int _settled;

        public DartHall(MinigameContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            int count = Math.Min(MaxDarts, BaseDarts + context.Floor / FloorsPerExtraDart);
            Flight = PatternTuning.ReactionAtTempo(FlightSeconds, context.Speed);
            _darts = new Dart[count];
            _fates = new DartFate[count];
            _open = new bool[count];
            double at = FirstDartAt;
            double gap = FirstGapSeconds;
            for (int i = 0; i < count; i++)
            {
                var side = Sides[random.Range(0, Sides.Length - 1)];
                _darts[i] = new Dart(side, context.Timing.Expected(side), at, at + Flight);
                at += Math.Max(MinGapSeconds, PatternTuning.AtTempo(gap, context.Speed));
                gap *= GapShrink;
            }
        }

        public override string Verb => MinigameCatalog.Info(MinigameId.DartHall).Verb;

        public override double Duration => _darts[_darts.Length - 1].ArrivesAt;

        /// <summary>Every dart, in the order they fly.</summary>
        public IReadOnlyList<Dart> Darts => _darts;

        /// <summary>How each dart ended so far.</summary>
        public IReadOnlyList<DartFate> Fates => _fates;

        /// <summary>How long a dart is in the air at this tempo.</summary>
        public double Flight { get; }

        public int Deflected { get; private set; }

        public int Hits { get; private set; }

        /// <summary>Whether a wrong swipe opened the guard to dart <paramref name="index"/>: it will land whatever comes next.</summary>
        public bool IsOpenTo(int index) => _open[index];

        /// <summary>Whether dart <paramref name="index"/> is in the air at <paramref name="time"/>.</summary>
        public bool IsFlying(int index, double time) =>
            _fates[index] == DartFate.Flying && time >= _darts[index].ShownAt && time < _darts[index].ArrivesAt;

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            // The gallery mistake: the pilot freezes partway and lets the rest through.
            int freezeAt = plan.Mistake ? plan.Pick(_darts.Length - FreezeWithDartsLeft + 1) : _darts.Length;
            double handFree = 0;
            for (int i = 0; i < freezeAt; i++)
            {
                var dart = _darts[i];
                double swipeAt = Math.Max(dart.ShownAt + ReadSeconds + plan.Jitter(), handFree + PatternTuning.SwipeLeadSeconds);
                swipeAt = Math.Max(swipeAt, dart.ShownAt + PatternTuning.MinActionGapSeconds);
                // Too late for this one: a swing now would only open the guard to the next.
                if (swipeAt > dart.ArrivesAt - ReachMarginSeconds) continue;
                // Any swipe can go the wrong way: the other side instead of the dart's.
                var direction = plan.Slips() ? SweepAttack.Opposite(dart.Answer) : dart.Answer;
                plan.Swipe(swipeAt, direction);
                handFree = swipeAt - PatternTuning.SwipeLeadSeconds + 1 / plan.SwipesPerSecond;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            for (int i = _settled; i < _darts.Length; i++)
            {
                if (_fates[i] != DartFate.Flying || _darts[i].ArrivesAt > Elapsed) continue;
                _fates[i] = DartFate.Hit;
                Hits++;
            }

            EndIfOver();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Swipe) return;
            // Darts fly in launch order and for the same time, so the first one in the air is the nearest.
            int nearest = -1;
            for (int i = _settled; i < _darts.Length; i++)
            {
                if (!IsFlying(i, Elapsed) || _open[i]) continue;
                if (_darts[i].Answer == action.Direction)
                {
                    _fates[i] = DartFate.Deflected;
                    Deflected++;
                    EndIfOver();
                    return;
                }

                if (nearest < 0) nearest = i;
            }

            if (nearest >= 0) _open[nearest] = true;
        }

        private void EndIfOver()
        {
            while (_settled < _darts.Length && _fates[_settled] != DartFate.Flying) _settled++;
            if (_settled < _darts.Length) return;
            double score = Deflected / (double)_darts.Length;
            if (Hits == 0) Judge(MinigameResults.Cleared(StrikeJudgement.Perfect, score));
            else if (Hits <= MaxGoodHits) Judge(MinigameResults.Cleared(StrikeJudgement.Good, score, Hits));
            else Judge(MinigameResults.Failed(StrikeJudgement.Late, score, Hits));
            Finish();
        }
    }
}
