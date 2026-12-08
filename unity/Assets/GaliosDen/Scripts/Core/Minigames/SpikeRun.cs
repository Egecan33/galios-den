using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>One row of the corridor: a coin in one lane, spikes in one or both of the others.</summary>
    public readonly struct SpikeRow
    {
        /// <summary>One bit per lane, from the left.</summary>
        private readonly int _spikeLanes;

        public SpikeRow(double markerAt, double arrivesAt, int coinLane, int spikeLanes)
        {
            MarkerAt = markerAt;
            ArrivesAt = arrivesAt;
            CoinLane = coinLane;
            _spikeLanes = spikeLanes;
        }

        /// <summary>When the row's warning shows at the top of the corridor.</summary>
        public double MarkerAt { get; }

        /// <summary>When the row reaches the hero: a spike in the hero's lane hits, a coin is picked up.</summary>
        public double ArrivesAt { get; }

        public int CoinLane { get; }

        public bool HasSpike(int lane) => (_spikeLanes & LaneBit(lane)) != 0;

        internal static int LaneBit(int lane) => 1 << (lane - Lanes.Left);
    }

    /// <summary>
    /// Trap Corridor: rows of spikes run down three lanes for 6 s, with a coin
    /// in the gap of each row. Drag the hero between lanes to grab the coins
    /// and miss the spikes. No hits is Perfect, at most two is Good, more and
    /// the corridor wins. The verdict's score is the share of coins taken and
    /// its hits the spikes that struck.
    /// <para>
    /// Every row can be cleared: its coin lane is at most one lane from the
    /// last row's, so following the coins never needs more than one step
    /// between rows, and each row is announced at least the reaction floor
    /// before it arrives.
    /// </para>
    /// </summary>
    public sealed class SpikeRun : Challenge
    {
        /// <summary>DESIGN: the corridor lasts 6 s at tempo 1.</summary>
        private const double RunSeconds = 6;

        /// <summary>A row arrives this long after its warning, at tempo 1.</summary>
        private const double MarkerLeadSeconds = 0.7;

        /// <summary>Rows arrive this far apart, at tempo 1.</summary>
        private const double RowSpacingSeconds = 0.65;

        private const double FirstMarkerAt = 0.2;

        /// <summary>The chance a row spikes both lanes beside the coin rather than one.</summary>
        private const double BothSpikesChance = 0.5;

        /// <summary>DESIGN: two spikes is still a Good run.</summary>
        private const int MaxGoodHits = 2;

        /// <summary>The run is judged this long after the last row, so its blast reads before the verdict.</summary>
        private const double JudgeDelaySeconds = 0.1;

        /// <summary>Pilots: the reaction to a row's warning.</summary>
        private const double ReactAfterMarkerSeconds = 0.25;

        /// <summary>Pilots step into a lane this long after the row before has passed, never before.</summary>
        private const double SettleSeconds = 0.02;

        /// <summary>Pilots put the finger on the hero this early.</summary>
        private const double FingerDownAt = 0.05;

        private readonly SpikeRow[] _rows;
        private int _nextRow;

        public SpikeRun(MinigameContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            MarkerLead = PatternTuning.ReactionAtTempo(MarkerLeadSeconds, context.Speed);
            RowSpacing = PatternTuning.ReactionAtTempo(RowSpacingSeconds, context.Speed);
            double run = PatternTuning.AtTempo(RunSeconds, context.Speed);
            int count = Math.Max(1, 1 + (int)Math.Floor((run - FirstMarkerAt - MarkerLead) / RowSpacing));

            _rows = new SpikeRow[count];
            int coin = random.Range(Lanes.Left, Lanes.Right);
            for (int i = 0; i < count; i++)
            {
                if (i > 0) coin = Math.Max(Lanes.Left, Math.Min(Lanes.Right, coin + random.Range(-1, 1)));
                double marker = FirstMarkerAt + i * RowSpacing;
                _rows[i] = new SpikeRow(marker, marker + MarkerLead, coin, Spikes(coin, random));
            }

            JudgeAt = _rows[count - 1].ArrivesAt + JudgeDelaySeconds;
        }

        public override string Verb => MinigameCatalog.Info(MinigameId.SpikeRun).Verb;

        public override double Duration => JudgeAt;

        /// <summary>Every row, in arrival order.</summary>
        public IReadOnlyList<SpikeRow> Rows => _rows;

        /// <summary>How long each row's warning shows before it arrives.</summary>
        public double MarkerLead { get; }

        public double RowSpacing { get; }

        public double JudgeAt { get; }

        /// <summary>The lane the hero runs in: wherever the finger last pressed or moved to.</summary>
        public int HeroLane { get; private set; } = Lanes.Middle;

        public int Coins { get; private set; }

        public int Hits { get; private set; }

        /// <summary>Rows that have reached the hero so far.</summary>
        public int RowsPassed => _nextRow;

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            double y = Lanes.HeroY;
            plan.Add(FingerDownAt, PlayerAction.Press(Lanes.CenterOf(Lanes.Middle), y));
            int lane = Lanes.Middle;
            double handFree = FingerDownAt;
            for (int i = 0; i < _rows.Length; i++)
            {
                int target = _rows[i].CoinLane;
                if (target == lane) continue;
                // The run mistake: the pilot freezes at the first step it has to take
                // and stays in that lane to the end.
                if (plan.Mistake) break;

                double start = _rows[i].MarkerAt + ReactAfterMarkerSeconds + plan.Jitter();
                // Never leave a lane before the row in front of it has passed.
                if (i > 0) start = Math.Max(start, _rows[i - 1].ArrivesAt + SettleSeconds);
                start = Math.Max(start, handFree);
                handFree = plan.Slide(start, new ActionPoint(Lanes.CenterOf(lane), y), new ActionPoint(Lanes.CenterOf(target), y), plan.DragPace);
                lane = target;
            }

            plan.Add(JudgeAt, PlayerAction.Release(Lanes.CenterOf(lane), y));
            return plan.Build();
        }

        protected override void OnAdvance()
        {
            while (_nextRow < _rows.Length && _rows[_nextRow].ArrivesAt <= Elapsed)
            {
                var row = _rows[_nextRow];
                if (row.HasSpike(HeroLane)) Hits++;
                else if (row.CoinLane == HeroLane) Coins++;
                _nextRow++;
            }

            if (Elapsed < JudgeAt) return;
            double score = Coins / (double)_rows.Length;
            if (Hits == 0) Judge(MinigameResults.Cleared(StrikeJudgement.Perfect, score));
            else if (Hits <= MaxGoodHits) Judge(MinigameResults.Cleared(StrikeJudgement.Good, score, Hits));
            else Judge(MinigameResults.Failed(StrikeJudgement.Late, score, Hits));
            Finish();
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind == ActionKind.Press || action.Kind == ActionKind.Move) HeroLane = Lanes.LaneOf(action.X);
        }

        /// <summary>Spikes for a row: one or both of the lanes beside the coin.</summary>
        private static int Spikes(int coin, IRandom random)
        {
            int first = coin == Lanes.Left ? Lanes.Middle : Lanes.Left;
            int second = coin == Lanes.Right ? Lanes.Middle : Lanes.Right;
            if (random.NextDouble() < BothSpikesChance) return SpikeRow.LaneBit(first) | SpikeRow.LaneBit(second);
            return SpikeRow.LaneBit(random.Range(0, 1) == 0 ? first : second);
        }
    }
}
