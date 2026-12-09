using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>One swap of a shuffle: the cups on two slots trade places. Times count from the round's start.</summary>
    public readonly struct CupSwap
    {
        public CupSwap(int slotA, int slotB, double startsAt, double endsAt)
        {
            SlotA = slotA;
            SlotB = slotB;
            StartsAt = startsAt;
            EndsAt = endsAt;
        }

        /// <summary>The two slots that trade cups, the lower one first.</summary>
        public int SlotA { get; }

        public int SlotB { get; }

        public double StartsAt { get; }

        public double EndsAt { get; }

        public bool Moves(int slot) => slot == SlotA || slot == SlotB;

        /// <summary>Where a cup on <paramref name="slot"/> stands after the swap.</summary>
        public int After(int slot) => slot == SlotA ? SlotB : slot == SlotB ? SlotA : slot;
    }

    /// <summary>
    /// One round of the cups: the coin shows under a cup, the cups come down
    /// and trade places, then one may be picked. Every time counts from the
    /// round's start, because a round begins when the one before it is over.
    /// </summary>
    public sealed class CupRound
    {
        private readonly CupSwap[] _swaps;

        internal CupRound(int coinSlot, CupSwap[] swaps, double showSeconds, double pickSeconds)
        {
            CoinSlot = coinSlot;
            _swaps = swaps;
            ShowSeconds = showSeconds;
            PickOpensAt = swaps[swaps.Length - 1].EndsAt;
            PickClosesAt = PickOpensAt + pickSeconds;
            int slot = coinSlot;
            for (int i = 0; i < swaps.Length; i++) slot = swaps[i].After(slot);
            CoinEndSlot = slot;
        }

        /// <summary>The slot the coin is shown on. Cups are named after the slot they start the round on, so this is also the coin's cup.</summary>
        public int CoinSlot { get; }

        /// <summary>Where the coin's cup stands once the shuffle is over: the slot to tap.</summary>
        public int CoinEndSlot { get; }

        public IReadOnlyList<CupSwap> Swaps => _swaps;

        /// <summary>The coin's cup stays lifted this long, then comes down.</summary>
        public double ShowSeconds { get; }

        /// <summary>The shuffle is over and a cup may be picked.</summary>
        public double PickOpensAt { get; }

        /// <summary>A round nobody picks in is lost at this time.</summary>
        public double PickClosesAt { get; }

        /// <summary>The swap under way at <paramref name="time"/>, or -1 between swaps.</summary>
        public int SwapAt(double time)
        {
            for (int i = 0; i < _swaps.Length; i++)
            {
                if (time >= _swaps[i].StartsAt && time < _swaps[i].EndsAt) return i;
            }

            return -1;
        }

        /// <summary>
        /// Where <paramref name="cup"/> is along the row at <paramref name="time"/>,
        /// in slots (0 left, 2 right): whole numbers at rest, in between while it
        /// travels. <paramref name="travel"/> is how far through a swap it is (0 at
        /// rest) and <paramref name="toRight"/> which way it is going.
        /// </summary>
        public double CupPlace(int cup, double time, out double travel, out bool toRight)
        {
            travel = 0;
            toRight = false;
            int slot = cup;
            for (int i = 0; i < _swaps.Length; i++)
            {
                var swap = _swaps[i];
                if (time < swap.StartsAt) break;
                int next = swap.After(slot);
                if (time < swap.EndsAt && next != slot)
                {
                    travel = (time - swap.StartsAt) / (swap.EndsAt - swap.StartsAt);
                    toRight = next > slot;
                    return slot + (next - slot) * travel;
                }

                slot = next;
            }

            return slot;
        }
    }

    /// <summary>
    /// Gambler's Table: a coin goes under one of three skull cups, the cups
    /// trade places, and the player taps the cup that hides it. Three rounds,
    /// each with more swaps and faster ones. All three found is Perfect, two
    /// is Good, fewer and the table keeps its coin; the game stops as soon as
    /// two rounds are lost. The score is the share of rounds found.
    /// <para>
    /// The first swap of a round always moves the coin's cup and no swap
    /// repeats the one before it, so there is always something to follow and
    /// a shuffle never undoes itself. Taps before the cups stop are ignored,
    /// as are taps between cups. A round nobody picks in is lost.
    /// </para>
    /// </summary>
    public sealed class SkullCups : Challenge
    {
        public const int CupCount = 3;

        /// <summary>DESIGN: three rounds; two found is still a Good game.</summary>
        public const int RoundCount = 3;

        public const int GoodRounds = 2;

        /// <summary>The cups stand in a row this far apart, a little under the middle of the screen where a thumb reaches all three.</summary>
        private const double SlotSpacing = 0.5;

        private const double SlotY = -0.08;

        /// <summary>A tap this close to a slot's centre picks its cup. Neighbours never overlap.</summary>
        private const double SlotRadius = 0.22;

        /// <summary>DESIGN: three swaps in the first round and one more each round; one more again every six floors, at most two.</summary>
        private const int BaseSwaps = 3;

        private const int FloorsPerExtraSwap = 6;
        private const int MaxExtraSwaps = 2;

        /// <summary>At tempo 1: how long a swap takes in each round.</summary>
        private static readonly double[] SwapSeconds = { 0.42, 0.36, 0.30 };

        /// <summary>However fast the tempo, a swap the eye can follow takes this long.</summary>
        private const double MinSwapSeconds = 0.22;

        /// <summary>At tempo 1: the coin's cup stays up this long, then the cups rest a moment before the first swap.</summary>
        private const double ShowSeconds = 0.6;

        private const double SettleSeconds = 0.2;

        /// <summary>A breath between two swaps.</summary>
        private const double SwapGapSeconds = 0.04;

        /// <summary>The time to pick a cup once they stop, at any tempo.</summary>
        private const double PickSeconds = 2.5;

        /// <summary>After a pick the cups lift for this long before the next round starts or the game is judged.</summary>
        public const double RevealSeconds = 0.5;

        /// <summary>Pilots: the time to settle on a cup and get a finger to it once the cups stop.</summary>
        private const double PickReactionSeconds = 0.35;

        /// <summary>Pilots never tap sooner than this after the cups stop, whatever their noise.</summary>
        private const double MinPickDelaySeconds = 0.08;

        /// <summary>
        /// Pilots: the chance the eye stays behind on a swap that moves the cup it
        /// follows is this times the pilot's timing noise over the swap's length,
        /// so quick swaps shake off shaky eyes and a flawless pilot never loses it.
        /// </summary>
        private const double LoseTrackPerNoise = 0.4;

        private readonly CupRound[] _rounds = new CupRound[RoundCount];
        private readonly bool?[] _found = new bool?[RoundCount];
        private double _revealUntil = -1;
        private StrikeJudgement _lastMiss = StrikeJudgement.Late;

        public SkullCups(MinigameContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));

            double show = PatternTuning.ReactionAtTempo(ShowSeconds, context.Speed);
            int extra = Math.Min(MaxExtraSwaps, (context.Floor - 1) / FloorsPerExtraSwap);
            for (int r = 0; r < RoundCount; r++)
            {
                double swapSeconds = Math.Max(MinSwapSeconds, PatternTuning.AtTempo(SwapSeconds[r], context.Speed));
                var swaps = new CupSwap[BaseSwaps + r + extra];
                int coin = random.Range(0, CupCount - 1);
                int lastPair = -1;
                double at = show + SettleSeconds;
                for (int i = 0; i < swaps.Length; i++)
                {
                    int pair;
                    if (i == 0)
                    {
                        // The first swap moves the coin's cup: one of the two pairs that hold its slot.
                        int other = (coin + random.Range(1, CupCount - 1)) % CupCount;
                        pair = PairOf(coin, other);
                    }
                    else
                    {
                        // Any pair but the one that just swapped.
                        pair = (lastPair + random.Range(1, CupCount - 1)) % CupCount;
                    }

                    lastPair = pair;
                    swaps[i] = new CupSwap(PairLow(pair), PairHigh(pair), at, at + swapSeconds);
                    at += swapSeconds + SwapGapSeconds;
                }

                _rounds[r] = new CupRound(coin, swaps, show, PickSeconds);
            }
        }

        public override string Verb => MinigameCatalog.Info(MinigameId.SkullCups).Verb;

        /// <summary>With nobody picking, the first two rounds run out and the game is lost.</summary>
        public override double Duration => _rounds[0].PickClosesAt + RevealSeconds + _rounds[1].PickClosesAt + RevealSeconds;

        public IReadOnlyList<CupRound> Rounds => _rounds;

        /// <summary>The round being played, 0 to 2.</summary>
        public int RoundIndex { get; private set; }

        public CupRound Round => _rounds[RoundIndex];

        /// <summary>When the current round began, on the challenge's clock.</summary>
        public double RoundStartedAt { get; private set; }

        /// <summary>Seconds into the current round.</summary>
        public double RoundTime => Elapsed - RoundStartedAt;

        /// <summary>How each round went: true found, false lost, null not settled yet.</summary>
        public IReadOnlyList<bool?> Found => _found;

        public int FoundCount { get; private set; }

        public int LostCount { get; private set; }

        /// <summary>The slot tapped this round; null before the pick and for a round that ran out.</summary>
        public int? PickedSlot { get; private set; }

        /// <summary>The round is settled and the cups are lifted to show where the coin was.</summary>
        public bool IsRevealing => _revealUntil >= 0;

        /// <summary>The cups have stopped and one may be picked.</summary>
        public bool IsPicking => !IsDone && !IsRevealing && RoundTime >= Round.PickOpensAt;

        /// <summary>Where a slot is, in action space.</summary>
        public static ActionPoint SlotPosition(int slot) => new ActionPoint(SlotX(slot), SlotY);

        /// <summary>Where a place along the row is (whole slots or in between), in action space.</summary>
        public static double SlotX(double slot) => (slot - (CupCount - 1) / 2.0) * SlotSpacing;

        /// <summary>The slot under a tap, or null when it lands between cups.</summary>
        public static int? SlotAt(double x, double y)
        {
            for (int slot = 0; slot < CupCount; slot++)
            {
                if (SlotPosition(slot).DistanceTo(x, y) <= SlotRadius) return slot;
            }

            return null;
        }

        public override IReadOnlyList<ScheduledAction> PlanSolution(PilotSkill skill, IRandom random)
        {
            var plan = new PlanBuilder(skill, random);
            // The table mistake: the pilot blinks as one round's coin is shown and has to guess.
            int blinkRound = plan.Mistake ? plan.Pick(RoundCount) : -1;
            double start = 0;
            int lost = 0;
            for (int r = 0; r < RoundCount && lost < RoundCount - GoodRounds + 1; r++)
            {
                var round = _rounds[r];
                int eye = round.CoinSlot;
                bool lostIt = false;
                for (int i = 0; i < round.Swaps.Count; i++)
                {
                    var swap = round.Swaps[i];
                    if (!lostIt && swap.Moves(eye) && skill.TimingNoise > 0)
                    {
                        // The eye stays where the cup was: from here on it follows the wrong cup.
                        double chance = LoseTrackPerNoise * skill.TimingNoise / (swap.EndsAt - swap.StartsAt);
                        if (plan.Uniform(0, 1) < chance)
                        {
                            lostIt = true;
                            continue;
                        }
                    }

                    eye = swap.After(eye);
                }

                if (r == blinkRound) eye = (round.CoinEndSlot + 1 + plan.Pick(CupCount - 1)) % CupCount;
                var spot = SlotPosition(eye);
                double open = start + round.PickOpensAt;
                double tap = Math.Max(open + MinPickDelaySeconds, open + PickReactionSeconds + plan.Jitter());
                plan.Tap(tap, spot.X + plan.Scatter(), spot.Y + plan.Scatter());
                if (eye != round.CoinEndSlot) lost++;
                start = tap + RevealSeconds;
            }

            return plan.Build();
        }

        protected override void OnAdvance()
        {
            while (!IsDone)
            {
                if (!IsRevealing)
                {
                    double closes = RoundStartedAt + Round.PickClosesAt;
                    if (Elapsed < closes) return;
                    // Nobody picked: the round is lost and the cups lift from the moment it ran out.
                    Settle(false, StrikeJudgement.Late, closes);
                }

                if (Elapsed < _revealUntil) return;
                NextRound();
            }
        }

        protected override void OnAction(PlayerAction action)
        {
            if (action.Kind != ActionKind.Press || !IsPicking) return;
            int? slot = SlotAt(action.X, action.Y);
            if (!slot.HasValue) return;
            PickedSlot = slot;
            Settle(slot.Value == Round.CoinEndSlot, StrikeJudgement.Whiff, Elapsed);
        }

        private void Settle(bool found, StrikeJudgement miss, double at)
        {
            _found[RoundIndex] = found;
            if (found)
            {
                FoundCount++;
            }
            else
            {
                LostCount++;
                _lastMiss = miss;
            }

            _revealUntil = at + RevealSeconds;
        }

        private void NextRound()
        {
            bool over = RoundIndex == RoundCount - 1 || LostCount > RoundCount - GoodRounds;
            if (over)
            {
                double score = FoundCount / (double)RoundCount;
                if (FoundCount == RoundCount) Judge(MinigameResults.Cleared(StrikeJudgement.Perfect, score));
                else if (FoundCount >= GoodRounds) Judge(MinigameResults.Cleared(StrikeJudgement.Good, score));
                else Judge(MinigameResults.Failed(_lastMiss, score));
                Finish();
                return;
            }

            RoundStartedAt = _revealUntil;
            _revealUntil = -1;
            PickedSlot = null;
            RoundIndex++;
        }

        // The three pairs of slots, numbered so that "any other pair" is a step around a ring: 0 = (0,1), 1 = (1,2), 2 = (0,2).
        private static int PairOf(int a, int b)
        {
            int low = Math.Min(a, b);
            int high = Math.Max(a, b);
            return high - low == 2 ? 2 : low;
        }

        private static int PairLow(int pair) => pair == 1 ? 1 : 0;

        private static int PairHigh(int pair) => pair == 0 ? 1 : 2;
    }
}
