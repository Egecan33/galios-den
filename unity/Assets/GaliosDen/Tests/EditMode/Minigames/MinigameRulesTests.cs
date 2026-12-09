using System;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Tests.Patterns;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Minigames
{
    /// <summary>Each minigame's own rules: how it is won, how it is lost and what the hero's profile changes.</summary>
    public sealed class MinigameRulesTests
    {
        private static T Game<T>(MinigameId id, int floor = 1, ulong seed = 1, TimingProfile timing = null) where T : Challenge =>
            (T)Games.Create(id, floor, seed, timing);

        private static ChallengeVerdict Only(Challenge game)
        {
            Assert.That(game.IsDone, "the game should be over");
            return game.Verdicts.Single();
        }

        // Lockpick

        /// <summary>Taps when the pick is <paramref name="offDegrees"/> past the current pin's sweet spot.</summary>
        private static void TapPin(Lockpick lockpick, double offDegrees)
        {
            int pin = lockpick.PinsSet;
            double ahead = (lockpick.SweetSpots[pin] + offDegrees - lockpick.PickAngle + 720) % 360;
            ChallengeRunner.Tap(lockpick, lockpick.Elapsed + ahead / lockpick.PinSpeeds[pin]);
        }

        [Test]
        public void Lockpick_three_clean_pins_is_perfect()
        {
            var lockpick = Game<Lockpick>(MinigameId.Lockpick);
            for (int pin = 0; pin < 3; pin++)
            {
                TapPin(lockpick, 0);
                Assert.That(lockpick.PinsSet, Is.EqualTo(pin + 1));
            }

            Assert.That(Only(lockpick).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(lockpick).Score, Is.EqualTo(1));
            Assert.That(Only(lockpick).IncomingScale, Is.Zero);
        }

        [Test]
        public void Lockpick_pins_set_off_centre_are_good()
        {
            var lockpick = Game<Lockpick>(MinigameId.Lockpick);
            TapPin(lockpick, 0);
            TapPin(lockpick, 10);
            TapPin(lockpick, -10);
            Assert.That(Only(lockpick).Judgement, Is.EqualTo(StrikeJudgement.Good));
        }

        [Test]
        public void Lockpick_a_wild_tap_snaps_a_pick_and_the_second_lets_the_chest_bite()
        {
            var lockpick = Game<Lockpick>(MinigameId.Lockpick);
            TapPin(lockpick, 0);
            TapPin(lockpick, 40);
            Assert.That(lockpick.PinsSet, Is.EqualTo(1));
            Assert.That(lockpick.PicksLeft, Is.EqualTo(1));
            Assert.That(lockpick.IsDone, Is.False);
            TapPin(lockpick, -40);
            var verdict = Only(lockpick);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(verdict.IncomingScale, Is.EqualTo(1));
            Assert.That(verdict.Score, Is.EqualTo(1 / 3.0).Within(1e-9));
        }

        [Test]
        public void Lockpick_sweeps_faster_for_each_pin_and_never_jumps()
        {
            var lockpick = Game<Lockpick>(MinigameId.Lockpick);
            Assert.That(lockpick.PinSpeeds, Is.Ordered.Ascending);
            Assert.That(lockpick.PinSpeeds.Distinct().Count(), Is.EqualTo(3));
            Assert.That(Game<Lockpick>(MinigameId.Lockpick, 40).PinSpeeds[0], Is.EqualTo(lockpick.PinSpeeds[0] * Contexts.Speed(40)).Within(1e-9));

            TapPin(lockpick, 0);
            double before = lockpick.PickAngle;
            ChallengeRunner.AdvanceTo(lockpick, lockpick.Elapsed + 0.1);
            double moved = (lockpick.PickAngle - before + 360) % 360;
            Assert.That(moved, Is.EqualTo(lockpick.PinSpeeds[1] * 0.1).Within(1e-6), "on from where it was, at the second pin's speed");
        }

        [Test]
        public void Lockpick_bands_follow_the_window_scales()
        {
            var normal = Game<Lockpick>(MinigameId.Lockpick);
            Assert.That(normal.GoodDegrees, Is.EqualTo(16));
            Assert.That(normal.PerfectDegrees, Is.EqualTo(7));
            var wide = Game<Lockpick>(MinigameId.Lockpick, timing: Contexts.Profile(t =>
            {
                t.GoodScale = 1.5;
                t.PerfectScale = 2;
            }));
            Assert.That(wide.GoodDegrees, Is.EqualTo(24).Within(1e-9));
            Assert.That(wide.PerfectDegrees, Is.EqualTo(14).Within(1e-9));
            Assert.That(Game<Lockpick>(MinigameId.Lockpick, timing: Contexts.Profile(t => t.PerfectScale = 10)).PerfectDegrees, Is.EqualTo(16));
        }

        // Spike Run

        [Test]
        public void Spike_run_rows_can_always_be_cleared()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var run = Game<SpikeRun>(MinigameId.SpikeRun, Contexts.DepthForSeed(seed) * 3, (ulong)seed);
                Assert.That(run.MarkerLead, Is.GreaterThanOrEqualTo(PatternTuning.MinReactionSeconds));
                for (int i = 0; i < run.Rows.Count; i++)
                {
                    var row = run.Rows[i];
                    Assert.That(row.HasSpike(row.CoinLane), Is.False);
                    Assert.That(Enumerable.Range(Lanes.Left, 3).Count(row.HasSpike), Is.InRange(1, 2));
                    if (i > 0) Assert.That(Math.Abs(row.CoinLane - run.Rows[i - 1].CoinLane), Is.LessThanOrEqualTo(1));
                }
            }
        }

        [Test]
        public void Spike_run_following_the_coins_is_perfect_with_every_coin()
        {
            var run = Game<SpikeRun>(MinigameId.SpikeRun);
            ChallengeRunner.At(run, 0.05, PlayerAction.Press(0, Lanes.HeroY));
            for (int i = 0; i < run.Rows.Count; i++)
            {
                double at = i == 0 ? run.Rows[0].MarkerAt : run.Rows[i - 1].ArrivesAt + 0.01;
                ChallengeRunner.At(run, at, PlayerAction.Move(Lanes.CenterOf(run.Rows[i].CoinLane), Lanes.HeroY));
            }

            var verdict = ChallengeRunner.Finish(run).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(verdict.Score, Is.EqualTo(1));
            Assert.That(verdict.Hits, Is.Zero);
        }

        [TestCase(2, StrikeJudgement.Good)]
        [TestCase(3, StrikeJudgement.Late)]
        public void Spike_run_takes_two_spikes_but_not_three(int spikes, StrikeJudgement judgement)
        {
            var run = Game<SpikeRun>(MinigameId.SpikeRun);
            ChallengeRunner.At(run, 0.05, PlayerAction.Press(0, Lanes.HeroY));
            for (int i = 0; i < run.Rows.Count; i++)
            {
                var row = run.Rows[i];
                int lane = i < spikes ? Enumerable.Range(Lanes.Left, 3).First(row.HasSpike) : row.CoinLane;
                double at = i == 0 ? row.MarkerAt : run.Rows[i - 1].ArrivesAt + 0.01;
                ChallengeRunner.At(run, at, PlayerAction.Move(Lanes.CenterOf(lane), Lanes.HeroY));
            }

            var verdict = ChallengeRunner.Finish(run).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(judgement));
            Assert.That(verdict.Hits, Is.EqualTo(spikes));
            Assert.That(verdict.Score, Is.EqualTo((run.Rows.Count - spikes) / (double)run.Rows.Count).Within(1e-9));
            Assert.That(verdict.IncomingScale, Is.EqualTo(verdict.Landed ? 0 : 1));
        }

        [Test]
        public void Spike_run_standing_still_meets_every_middle_spike()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var run = Game<SpikeRun>(MinigameId.SpikeRun, seed: seed);
                int middle = run.Rows.Count(r => r.HasSpike(Lanes.Middle));
                var verdict = ChallengeRunner.Idle(run).Single();
                Assert.That(verdict.Hits, Is.EqualTo(middle));
                Assert.That(verdict.Landed, Is.EqualTo(middle <= 2));
            }
        }

        // Rune Door

        /// <summary>Traces the current rune from <paramref name="at"/>, a dot every <paramref name="perDot"/> seconds, then lifts.</summary>
        private static void TraceRune(RuneDoor door, double at, double perDot = 0.1)
        {
            var dots = door.Runes[door.CurrentRune].Dots;
            ChallengeRunner.At(door, at, PlayerAction.Press(dots[0].X, dots[0].Y));
            for (int i = 1; i < dots.Count; i++) ChallengeRunner.At(door, at + i * perDot, PlayerAction.Move(dots[i].X, dots[i].Y));
            ChallengeRunner.At(door, at + dots.Count * perDot, PlayerAction.Release(dots[dots.Count - 1].X, dots[dots.Count - 1].Y));
        }

        [Test]
        public void Rune_door_shows_three_different_runes()
        {
            for (ulong seed = 1; seed <= 50; seed++)
            {
                var door = Game<RuneDoor>(MinigameId.RuneDoor, 9, seed);
                Assert.That(door.Runes.Count, Is.EqualTo(3));
                Assert.That(door.Runes.Distinct().Count(), Is.EqualTo(3));
            }
        }

        [Test]
        public void Rune_door_traced_briskly_is_perfect()
        {
            var door = Game<RuneDoor>(MinigameId.RuneDoor);
            for (int rune = 0; rune < 3; rune++) TraceRune(door, door.Elapsed + 0.2);
            Assert.That(Only(door).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(door).Score, Is.EqualTo(1));
        }

        [Test]
        public void Rune_door_with_a_slow_rune_is_good()
        {
            var door = Game<RuneDoor>(MinigameId.RuneDoor);
            TraceRune(door, door.Elapsed + door.RuneTime * 0.7);
            Assert.That(door.CurrentRune, Is.EqualTo(1));
            TraceRune(door, door.Elapsed + 0.2);
            TraceRune(door, door.Elapsed + 0.2);
            Assert.That(Only(door).Judgement, Is.EqualTo(StrikeJudgement.Good));
        }

        [Test]
        public void Rune_door_stays_shut_when_a_rune_fades()
        {
            var door = Game<RuneDoor>(MinigameId.RuneDoor);
            TraceRune(door, 0.2);
            var verdict = ChallengeRunner.Finish(door).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(verdict.Score, Is.EqualTo(1 / 3.0).Within(1e-9));
            Assert.That(door.Elapsed, Is.EqualTo(door.RuneStartedAt + door.RuneTime).Within(ChallengeRunner.Step));
        }

        [Test]
        public void Rune_door_lifting_mid_rune_starts_it_over()
        {
            var door = Game<RuneDoor>(MinigameId.RuneDoor);
            var dots = door.Runes[0].Dots;
            ChallengeRunner.At(door, 0.2, PlayerAction.Press(dots[0].X, dots[0].Y));
            ChallengeRunner.At(door, 0.3, PlayerAction.Move(dots[1].X, dots[1].Y));
            Assert.That(door.DotsReached, Is.EqualTo(2));
            ChallengeRunner.At(door, 0.35, PlayerAction.Release(dots[1].X, dots[1].Y));
            Assert.That(door.DotsReached, Is.Zero);
            Assert.That(door.CurrentRune, Is.Zero);
        }

        [Test]
        public void Rune_door_time_and_radius_come_from_the_profile()
        {
            var normal = Game<RuneDoor>(MinigameId.RuneDoor);
            var bookworm = Game<RuneDoor>(MinigameId.RuneDoor, timing: Contexts.Profile(t => t.ExtraTimeScale = 1.4));
            var steady = Game<RuneDoor>(MinigameId.RuneDoor, timing: Contexts.Profile(t => t.TraceRadiusScale = 1.5));
            Assert.That(normal.RuneTime, Is.EqualTo(4).Within(1e-9));
            Assert.That(bookworm.RuneTime, Is.EqualTo(5.6).Within(1e-9));
            Assert.That(steady.HitRadius, Is.EqualTo(PatternTuning.GlyphHitRadius * 1.5).Within(1e-9));
            Assert.That(Game<RuneDoor>(MinigameId.RuneDoor, 12).RuneTime, Is.EqualTo(4 / Contexts.Speed(12)).Within(1e-9));
        }

        // Brew

        /// <summary>Taps flask <paramref name="flask"/> at its centre at <paramref name="at"/>.</summary>
        private static void TapFlask(Brew brew, double at, int flask)
        {
            var spot = Brew.FlaskPosition(flask);
            ChallengeRunner.Tap(brew, at, spot.X, spot.Y);
        }

        [TestCase(1, 4)]
        [TestCase(4, 5)]
        [TestCase(8, 6)]
        [TestCase(40, 6)]
        public void Brew_sequences_grow_from_four_to_six(int floor, int length)
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var brew = Game<Brew>(MinigameId.Brew, floor, seed);
                Assert.That(brew.Sequence.Count, Is.EqualTo(length));
                Assert.That(brew.Sequence.All(f => f >= 0 && f < Brew.FlaskCount));
                for (int i = 1; i < length; i++) Assert.That(brew.Sequence[i], Is.Not.EqualTo(brew.Sequence[i - 1]));
                for (int i = 0; i < length; i++) Assert.That(brew.FlashingAt(brew.FlashTimes[i] + 0.01), Is.EqualTo(brew.Sequence[i]));
            }
        }

        [Test]
        public void Brew_tapped_back_quickly_is_perfect_and_taps_during_the_show_are_ignored()
        {
            var brew = Game<Brew>(MinigameId.Brew);
            TapFlask(brew, brew.FlashTimes[1], brew.Sequence[0]);
            Assert.That(brew.Progress, Is.Zero);
            for (int i = 0; i < brew.Sequence.Count; i++) TapFlask(brew, brew.InputOpensAt + 0.3 + i * 0.3, brew.Sequence[i]);
            Assert.That(Only(brew).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(brew).Score, Is.EqualTo(1));
        }

        [Test]
        public void Brew_tapped_back_slowly_is_good()
        {
            var brew = Game<Brew>(MinigameId.Brew);
            for (int i = 0; i < brew.Sequence.Count; i++) TapFlask(brew, brew.InputOpensAt + 0.5 + i * 1.5, brew.Sequence[i]);
            Assert.That(Only(brew).Judgement, Is.EqualTo(StrikeJudgement.Good));
        }

        [Test]
        public void Brew_a_wrong_flask_fizzles_at_once_and_a_tap_between_flasks_does_nothing()
        {
            var brew = Game<Brew>(MinigameId.Brew);
            ChallengeRunner.Tap(brew, brew.InputOpensAt + 0.2, (Brew.FlaskPosition(0).X + Brew.FlaskPosition(1).X) / 2, 0);
            Assert.That(brew.IsDone, Is.False);
            TapFlask(brew, brew.InputOpensAt + 0.4, brew.Sequence[0]);
            TapFlask(brew, brew.InputOpensAt + 0.7, (brew.Sequence[1] + 1) % Brew.FlaskCount);
            var verdict = Only(brew);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(verdict.Score, Is.EqualTo(0.25));
            Assert.That(verdict.IncomingScale, Is.EqualTo(1));
        }

        // Rat Chase

        /// <summary>Taps hole <paramref name="hole"/> at its centre at <paramref name="at"/>.</summary>
        private static void TapHole(RatChase chase, double at, int hole)
        {
            var spot = RatChase.HolePosition(hole);
            ChallengeRunner.Tap(chase, at, spot.X, spot.Y);
        }

        [Test]
        public void Rat_chase_route_never_repeats_a_hole_and_each_peek_is_fair()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                var chase = Game<RatChase>(MinigameId.RatChase, Contexts.DepthForSeed(seed) * 3, (ulong)seed);
                Assert.That(chase.Visits.Count, Is.GreaterThanOrEqualTo(RatChase.CatchesNeeded + 2));
                for (int i = 0; i < chase.Visits.Count; i++)
                {
                    var visit = chase.Visits[i];
                    Assert.That(visit.Hole, Is.InRange(0, RatChase.HoleCount - 1));
                    Assert.That(visit.EndsAt, Is.LessThanOrEqualTo(chase.Duration));
                    if (i > 0) Assert.That(visit.Hole, Is.Not.EqualTo(chase.Visits[i - 1].Hole));
                    if (i < chase.Visits.Count - 1) Assert.That(visit.EndsAt - visit.StartsAt, Is.GreaterThanOrEqualTo(PatternTuning.MinReactionSeconds));
                }
            }
        }

        [Test]
        public void Rat_chase_five_catches_is_perfect_at_once()
        {
            var chase = Game<RatChase>(MinigameId.RatChase);
            for (int i = 0; i < RatChase.CatchesNeeded; i++) TapHole(chase, chase.Visits[i].StartsAt + 0.3, chase.Visits[i].Hole);
            Assert.That(Only(chase).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(chase).Score, Is.EqualTo(1));
            Assert.That(chase.Elapsed, Is.LessThan(chase.Duration));
        }

        [Test]
        public void Rat_chase_three_catches_is_good_and_pays_by_the_catch()
        {
            var chase = Game<RatChase>(MinigameId.RatChase);
            for (int i = 0; i < 3; i++) TapHole(chase, chase.Visits[i].StartsAt + 0.3, chase.Visits[i].Hole);
            var verdict = ChallengeRunner.Finish(chase).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(verdict.Score, Is.EqualTo(0.6).Within(1e-9));
        }

        [Test]
        public void Rat_chase_a_wrong_hole_scares_the_rat_off_for_that_peek()
        {
            var chase = Game<RatChase>(MinigameId.RatChase);
            var first = chase.Visits[0];
            TapHole(chase, first.StartsAt + 0.2, (first.Hole + 1) % RatChase.HoleCount);
            Assert.That(chase.IsRatUp(chase.Elapsed), Is.False);
            TapHole(chase, first.StartsAt + 0.4, first.Hole);
            Assert.That(chase.Catches, Is.Zero);

            // A tap that misses every hole does not scare it.
            var second = chase.Visits[1];
            ChallengeRunner.Tap(chase, second.StartsAt + 0.1, 0.25, 0);
            Assert.That(chase.IsRatUp(chase.Elapsed), Is.True);
            TapHole(chase, second.StartsAt + 0.3, second.Hole);
            Assert.That(chase.Catches, Is.EqualTo(1));
        }

        // Temper

        [Test]
        public void Temper_on_every_beat_is_perfect()
        {
            var temper = Game<Temper>(MinigameId.Temper);
            foreach (double beat in temper.CountInTimes) ChallengeRunner.Tap(temper, beat);
            Assert.That(temper.Results, Is.All.Null, "count-in strikes are ignored");
            foreach (double beat in temper.BeatTimes) ChallengeRunner.Tap(temper, beat);
            Assert.That(temper.Points, Is.EqualTo(8));
            Assert.That(Only(temper).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(temper).Score, Is.EqualTo(1));
        }

        [Test]
        public void Temper_near_the_beat_scores_half_and_four_points_is_good()
        {
            var temper = Game<Temper>(MinigameId.Temper);
            foreach (double beat in temper.BeatTimes) ChallengeRunner.Tap(temper, beat + 0.1);
            Assert.That(temper.Results, Is.All.EqualTo(StrikeJudgement.Good));
            Assert.That(Only(temper).Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(Only(temper).Score, Is.EqualTo(0.5));
        }

        [Test]
        public void Temper_a_wild_strike_spoils_the_nearest_beat()
        {
            var temper = Game<Temper>(MinigameId.Temper);
            ChallengeRunner.Tap(temper, temper.BeatTimes[1] - 0.3);
            Assert.That(temper.Results[1], Is.EqualTo(StrikeJudgement.Whiff));
            ChallengeRunner.Tap(temper, temper.BeatTimes[2]);
            Assert.That(temper.Results[2], Is.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void Temper_beats_a_strike_skips_over_are_lost()
        {
            // Wide windows overlap the gap, so beat 0 is still open when a strike comes nearer beat 1.
            var temper = Game<Temper>(MinigameId.Temper, timing: Contexts.Profile(t => t.GoodScale = 2));
            double at = temper.BeatTimes[0] + temper.Interval * 0.53;
            Assert.That(at - temper.BeatTimes[0], Is.LessThan(temper.Windows.GoodLate));
            ChallengeRunner.Tap(temper, at);
            Assert.That(temper.Results.Take(2), Is.EqualTo(new StrikeJudgement?[] { StrikeJudgement.Whiff, StrikeJudgement.Good }));
        }

        [Test]
        public void Temper_stopping_early_fails()
        {
            var temper = Game<Temper>(MinigameId.Temper);
            for (int i = 0; i < 3; i++) ChallengeRunner.Tap(temper, temper.BeatTimes[i]);
            var verdict = ChallengeRunner.Finish(temper).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(verdict.Score, Is.EqualTo(3 / 8.0));
        }

        [Test]
        public void Temper_windows_follow_the_profile()
        {
            var sharp = Game<Temper>(MinigameId.Temper, timing: Contexts.Profile(t => t.PerfectScale = 2));
            Assert.That(sharp.Windows.PerfectEarly, Is.EqualTo(0.14).Within(1e-9));
            Assert.That(Game<Temper>(MinigameId.Temper, 12).Interval, Is.EqualTo(0.55 / Contexts.Speed(12)).Within(1e-9));
        }

        // Skull Cups

        /// <summary>Taps a cup as soon as the cups stop: the coin's, or the one beside it.</summary>
        private static void PickCup(SkullCups cups, bool right)
        {
            int slot = right ? cups.Round.CoinEndSlot : (cups.Round.CoinEndSlot + 1) % SkullCups.CupCount;
            var spot = SkullCups.SlotPosition(slot);
            ChallengeRunner.Tap(cups, cups.RoundStartedAt + cups.Round.PickOpensAt + 0.1, spot.X, spot.Y);
        }

        /// <summary>Waits out the reveal after a pick.</summary>
        private static void NextRound(SkullCups cups) => ChallengeRunner.AdvanceTo(cups, cups.Elapsed + SkullCups.RevealSeconds);

        [Test]
        public void SkullCups_three_coins_found_is_perfect()
        {
            var cups = Game<SkullCups>(MinigameId.SkullCups);
            for (int round = 0; round < SkullCups.RoundCount; round++)
            {
                Assert.That(cups.RoundIndex, Is.EqualTo(round));
                PickCup(cups, true);
                Assert.That(cups.IsRevealing, "the cups lift after a pick");
                Assert.That(cups.Found[round], Is.True);
                NextRound(cups);
            }

            Assert.That(Only(cups).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(cups).Score, Is.EqualTo(1));
            Assert.That(Only(cups).IncomingScale, Is.Zero);
        }

        [Test]
        public void SkullCups_two_coins_found_is_good_whichever_round_is_lost()
        {
            for (int lost = 0; lost < SkullCups.RoundCount; lost++)
            {
                var cups = Game<SkullCups>(MinigameId.SkullCups, seed: 4);
                for (int round = 0; round < SkullCups.RoundCount; round++)
                {
                    PickCup(cups, round != lost);
                    NextRound(cups);
                }

                Assert.That(Only(cups).Judgement, Is.EqualTo(StrikeJudgement.Good), "lost round " + lost);
                Assert.That(Only(cups).Score, Is.EqualTo(2.0 / 3).Within(1e-9));
            }
        }

        [Test]
        public void SkullCups_two_wrong_cups_end_the_game_early()
        {
            var cups = Game<SkullCups>(MinigameId.SkullCups);
            PickCup(cups, false);
            Assert.That(cups.PickedSlot, Is.Not.EqualTo(cups.Round.CoinEndSlot));
            NextRound(cups);
            PickCup(cups, false);
            NextRound(cups);
            var verdict = Only(cups);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(verdict.IncomingScale, Is.EqualTo(1));
            Assert.That(verdict.Score, Is.Zero);
            Assert.That(cups.RoundIndex, Is.EqualTo(1), "the third round is never played");
        }

        [Test]
        public void SkullCups_one_coin_is_not_enough()
        {
            var cups = Game<SkullCups>(MinigameId.SkullCups);
            PickCup(cups, true);
            NextRound(cups);
            PickCup(cups, false);
            NextRound(cups);
            PickCup(cups, false);
            NextRound(cups);
            Assert.That(Only(cups).Landed, Is.False);
            Assert.That(Only(cups).Score, Is.EqualTo(1.0 / 3).Within(1e-9));
        }

        [Test]
        public void SkullCups_taps_during_the_shuffle_and_between_cups_are_ignored()
        {
            var cups = Game<SkullCups>(MinigameId.SkullCups);
            var wrong = SkullCups.SlotPosition((cups.Round.CoinEndSlot + 1) % SkullCups.CupCount);
            ChallengeRunner.Tap(cups, cups.Round.ShowSeconds * 0.5, wrong.X, wrong.Y);
            ChallengeRunner.Tap(cups, cups.Round.Swaps[1].StartsAt + 0.05, wrong.X, wrong.Y);
            Assert.That(cups.IsPicking, Is.False);
            Assert.That(cups.LostCount, Is.Zero, "nothing is picked before the cups stop");

            ChallengeRunner.Tap(cups, cups.Round.PickOpensAt + 0.1, 0.25, -0.08);
            ChallengeRunner.Tap(cups, cups.Round.PickOpensAt + 0.2, 0, 0.6);
            Assert.That(cups.IsPicking, "a tap between cups picks nothing");
            Assert.That(SkullCups.SlotAt(0.25, -0.08), Is.Null);
            Assert.That(SkullCups.SlotAt(-0.5, 0.1), Is.EqualTo(0));
            Assert.That(SkullCups.SlotAt(0.45, -0.1), Is.EqualTo(2));
            Assert.That(SkullCups.SlotAt(0, -0.08), Is.EqualTo(1));
        }

        [Test]
        public void SkullCups_a_round_nobody_picks_in_is_lost()
        {
            var cups = Game<SkullCups>(MinigameId.SkullCups);
            ChallengeRunner.AdvanceTo(cups, cups.Round.PickClosesAt + 0.01);
            Assert.That(cups.IsRevealing);
            Assert.That(cups.Found[0], Is.False);
            Assert.That(cups.PickedSlot, Is.Null);
            ChallengeRunner.AdvanceTo(cups, cups.Round.PickClosesAt + SkullCups.RevealSeconds + 0.01);
            Assert.That(cups.RoundIndex, Is.EqualTo(1));
            Assert.That(cups.RoundStartedAt, Is.EqualTo(cups.Rounds[0].PickClosesAt + SkullCups.RevealSeconds).Within(1e-9), "the next round starts when the reveal ends, not a frame later");

            PickCup(cups, true);
            NextRound(cups);
            PickCup(cups, true);
            NextRound(cups);
            Assert.That(Only(cups).Judgement, Is.EqualTo(StrikeJudgement.Good));
        }

        [Test]
        public void SkullCups_every_shuffle_can_be_followed()
        {
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var cups = Game<SkullCups>(MinigameId.SkullCups, 1 + (int)(seed % 20), seed);
                foreach (var round in cups.Rounds)
                {
                    Assert.That(round.Swaps[0].Moves(round.CoinSlot), "the first swap moves the coin's cup");
                    int slot = round.CoinSlot;
                    for (int i = 0; i < round.Swaps.Count; i++)
                    {
                        var swap = round.Swaps[i];
                        Assert.That(swap.SlotA, Is.LessThan(swap.SlotB));
                        if (i > 0)
                        {
                            var before = round.Swaps[i - 1];
                            Assert.That(swap.SlotA != before.SlotA || swap.SlotB != before.SlotB, "no swap undoes the one before it");
                            Assert.That(swap.StartsAt, Is.GreaterThan(before.EndsAt));
                        }

                        slot = swap.After(slot);
                    }

                    Assert.That(round.CoinEndSlot, Is.EqualTo(slot));
                    Assert.That(round.CupPlace(round.CoinSlot, round.PickOpensAt, out _, out _), Is.EqualTo(slot).Within(1e-9));
                    Assert.That(round.CupPlace(round.CoinSlot, 0, out _, out _), Is.EqualTo(round.CoinSlot));

                    // The three cups always stand on three different places.
                    var middle = round.Swaps[0];
                    double half = (middle.StartsAt + middle.EndsAt) / 2;
                    double a = round.CupPlace(middle.SlotA, half, out double travel, out bool toRight);
                    double b = round.CupPlace(middle.SlotB, half, out _, out bool otherToRight);
                    Assert.That(travel, Is.EqualTo(0.5).Within(1e-9));
                    Assert.That(a, Is.EqualTo(b).Within(1e-9), "the two cups cross in the middle");
                    Assert.That(toRight, Is.True);
                    Assert.That(otherToRight, Is.False);
                }
            }
        }

        [Test]
        public void SkullCups_deeper_floors_shuffle_more_and_faster()
        {
            var first = Game<SkullCups>(MinigameId.SkullCups);
            Assert.That(first.Rounds.Select(r => r.Swaps.Count).ToArray(), Is.EqualTo(new[] { 3, 4, 5 }));
            Assert.That(first.Rounds[0].Swaps[0].EndsAt - first.Rounds[0].Swaps[0].StartsAt, Is.EqualTo(0.42).Within(1e-9));
            Assert.That(first.Rounds[2].Swaps[0].EndsAt - first.Rounds[2].Swaps[0].StartsAt, Is.EqualTo(0.30).Within(1e-9));
            Assert.That(first.Rounds[0].ShowSeconds, Is.EqualTo(0.6).Within(1e-9));

            Assert.That(Game<SkullCups>(MinigameId.SkullCups, 7).Rounds.Select(r => r.Swaps.Count).ToArray(), Is.EqualTo(new[] { 4, 5, 6 }));
            var deep = Game<SkullCups>(MinigameId.SkullCups, 40);
            Assert.That(deep.Rounds.Select(r => r.Swaps.Count).ToArray(), Is.EqualTo(new[] { 5, 6, 7 }), "never more than two extra swaps");
            Assert.That(deep.Rounds[0].Swaps[0].EndsAt - deep.Rounds[0].Swaps[0].StartsAt, Is.EqualTo(0.42 / Contexts.Speed(40)).Within(1e-9));
            Assert.That(deep.Rounds[2].Swaps[0].EndsAt - deep.Rounds[2].Swaps[0].StartsAt, Is.EqualTo(0.22).Within(1e-9), "a swap never gets too quick to follow");
            Assert.That(deep.Rounds[0].PickClosesAt - deep.Rounds[0].PickOpensAt, Is.EqualTo(first.Rounds[0].PickClosesAt - first.Rounds[0].PickOpensAt).Within(1e-9), "the time to pick does not shrink");
        }

        // Chain Haul

        private static void Hold(ChainHaul haul, double from, double to)
        {
            ChallengeRunner.At(haul, from, PlayerAction.Press(0, -0.3));
            ChallengeRunner.At(haul, to, PlayerAction.Release(0, -0.3));
        }

        /// <summary>Plays the haul by the gauge: pulls up to the red, eases off, and gives slack ahead of every tug.</summary>
        private static void HaulByTheGauge(ChainHaul haul)
        {
            while (!haul.IsDone)
            {
                double? tug = haul.TugWarnedAt(haul.Elapsed);
                bool tugWouldSlip = tug.HasValue && haul.Tension - haul.Fall * (tug.Value - haul.Elapsed) > 0.5;
                bool want = haul.IsHolding ? haul.Tension < 0.85 && !tugWouldSlip : haul.Tension <= 0.6 && !tugWouldSlip;
                if (want != haul.IsHolding) haul.Handle(want ? PlayerAction.Press(0, -0.3) : PlayerAction.Release(0, -0.3));
                haul.Advance(ChallengeRunner.Step);
            }
        }

        [Test]
        public void ChainHaul_winds_tension_on_while_held_and_bleeds_it_off_when_let_go()
        {
            var haul = Game<ChainHaul>(MinigameId.ChainHaul);
            Assert.That(haul.Rise, Is.EqualTo(0.8).Within(1e-9));
            ChallengeRunner.At(haul, 0, PlayerAction.Press(0, -0.3));
            ChallengeRunner.AdvanceTo(haul, 0.5);
            Assert.That(haul.IsHolding);
            Assert.That(haul.Tension, Is.EqualTo(0.4).Within(1e-9));
            Assert.That(haul.Progress, Is.EqualTo(0.5 / 7.5).Within(1e-9), "a slack chain hauls slowly");
            Assert.That(haul.IsBiting, Is.False);

            ChallengeRunner.AdvanceTo(haul, 1.0);
            Assert.That(haul.Tension, Is.EqualTo(0.8).Within(1e-9));
            Assert.That(haul.IsBiting);
            double bitingSince = ChainHaul.BiteTension / 0.8;
            Assert.That(haul.Progress, Is.EqualTo(bitingSince / 7.5 + (1.0 - bitingSince) / 3.4).Within(1e-9), "in the bite it climbs more than twice as fast");

            double held = haul.Progress;
            ChallengeRunner.At(haul, 1.0, PlayerAction.Release(0, -0.3));
            ChallengeRunner.AdvanceTo(haul, 1.25);
            Assert.That(haul.Tension, Is.EqualTo(0.4).Within(1e-9), "slack bleeds off twice as fast as holding winds on");
            Assert.That(haul.Progress, Is.EqualTo(held).Within(1e-9), "the chest stays where it is");
            ChallengeRunner.AdvanceTo(haul, 1.9);
            Assert.That(haul.Tension, Is.Zero);
        }

        [Test]
        public void ChainHaul_a_chain_never_let_go_slips_twice_and_snaps()
        {
            var haul = Game<ChainHaul>(MinigameId.ChainHaul);
            ChallengeRunner.At(haul, 0, PlayerAction.Press(0, -0.3));
            ChallengeRunner.AdvanceTo(haul, 1.26);
            Assert.That(haul.Slips, Is.EqualTo(1));
            Assert.That(haul.LastSlipAt, Is.EqualTo(1.25).Within(1e-9));
            Assert.That(haul.Tension, Is.EqualTo(0.3 + 0.8 * 0.01).Within(1e-6), "a slip lets most of the tension go");
            var verdict = ChallengeRunner.Finish(haul).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(verdict.IncomingScale, Is.EqualTo(1));
            Assert.That(haul.Slips, Is.EqualTo(ChainHaul.MaxSlips));
            Assert.That(haul.Elapsed, Is.LessThan(2.2), "the second slip ends it at once");
        }

        [Test]
        public void ChainHaul_a_slip_drops_the_chest_back()
        {
            var haul = Game<ChainHaul>(MinigameId.ChainHaul);
            ChallengeRunner.At(haul, 0, PlayerAction.Press(0, -0.3));
            ChallengeRunner.AdvanceTo(haul, 1.24);
            double before = haul.Progress;
            ChallengeRunner.AdvanceTo(haul, 1.25);
            Assert.That(haul.Slips, Is.EqualTo(1));
            Assert.That(haul.Progress, Is.LessThan(before - 0.11));
        }

        [Test]
        public void ChainHaul_a_tug_jolts_the_tension_and_slips_a_tight_chain()
        {
            var slack = Game<ChainHaul>(MinigameId.ChainHaul);
            double tug = slack.Tugs[0];
            Assert.That(slack.TugWarnedAt(tug - slack.TugLead - 0.05), Is.Null);
            Assert.That(slack.TugWarnedAt(tug - slack.TugLead + 0.05), Is.EqualTo(tug), "bubbles rise ahead of the tug");
            ChallengeRunner.AdvanceTo(slack, tug + 0.001);
            Assert.That(slack.TugsPassed, Is.EqualTo(1));
            Assert.That(slack.Tension, Is.EqualTo(ChainHaul.TugJolt - slack.Fall * 0.001).Within(1e-6));
            Assert.That(slack.Slips, Is.Zero, "a slack chain takes the tug");

            var tight = Game<ChainHaul>(MinigameId.ChainHaul);
            ChallengeRunner.At(tight, tug - 1.0, PlayerAction.Press(0, -0.3));
            ChallengeRunner.AdvanceTo(tight, tug + 0.001);
            Assert.That(tight.Slips, Is.EqualTo(1), "0.8 of tension and a tug is past the limit");
            Assert.That(tight.LastSlipAt, Is.EqualTo(tug).Within(1e-9));
        }

        [Test]
        public void ChainHaul_hauled_by_the_gauge_is_perfect_and_one_slip_makes_it_good()
        {
            var clean = Game<ChainHaul>(MinigameId.ChainHaul);
            HaulByTheGauge(clean);
            Assert.That(Only(clean).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(clean).Score, Is.EqualTo(1));
            Assert.That(clean.Slips, Is.Zero);
            Assert.That(clean.Elapsed, Is.InRange(5.0, 9.0), "a clean haul takes its time but fits the limit");

            var rough = Game<ChainHaul>(MinigameId.ChainHaul);
            ChallengeRunner.At(rough, 0, PlayerAction.Press(0, -0.3));
            ChallengeRunner.AdvanceTo(rough, 1.26);
            HaulByTheGauge(rough);
            Assert.That(Only(rough).Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(rough.Slips, Is.EqualTo(1));
            Assert.That(Only(rough).IncomingScale, Is.Zero);
        }

        [Test]
        public void ChainHaul_a_chest_still_under_water_at_the_limit_fails_late()
        {
            var haul = Game<ChainHaul>(MinigameId.ChainHaul);
            Hold(haul, 0, 0.5);
            var verdict = ChallengeRunner.Finish(haul).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(verdict.Score, Is.EqualTo(0.5 / 7.5).Within(1e-9), "the score is how far up it got");
            Assert.That(haul.Elapsed, Is.EqualTo(haul.Duration).Within(ChallengeRunner.Step));
        }

        [Test]
        public void ChainHaul_moves_the_same_in_long_frames_and_short()
        {
            var fine = Game<ChainHaul>(MinigameId.ChainHaul, 9, 5);
            var coarse = Game<ChainHaul>(MinigameId.ChainHaul, 9, 5);
            double[] flips = { 0.2, 1.1, 1.5, 2.6, 3.1, 4.4 };
            bool down = false;
            foreach (double at in flips)
            {
                down = !down;
                var action = down ? PlayerAction.Press(0, -0.3) : PlayerAction.Release(0, -0.3);
                ChallengeRunner.At(fine, at, action);
                coarse.Advance(at - coarse.Elapsed);
                coarse.Handle(action);
                Assert.That(coarse.Tension, Is.EqualTo(fine.Tension).Within(1e-6), "tension at " + at);
                Assert.That(coarse.Progress, Is.EqualTo(fine.Progress).Within(1e-6), "progress at " + at);
                Assert.That(coarse.Slips, Is.EqualTo(fine.Slips));
            }
        }

        [Test]
        public void ChainHaul_deeper_floors_wind_faster_and_tug_more()
        {
            var first = Game<ChainHaul>(MinigameId.ChainHaul);
            Assert.That(first.Tugs.Count, Is.EqualTo(2));
            Assert.That(first.TugLead, Is.EqualTo(0.8).Within(1e-9));
            Assert.That(first.Duration, Is.EqualTo(10));

            var deep = Game<ChainHaul>(MinigameId.ChainHaul, 40);
            Assert.That(deep.Tugs.Count, Is.EqualTo(3));
            Assert.That(Game<ChainHaul>(MinigameId.ChainHaul, 6).Tugs.Count, Is.EqualTo(2));
            Assert.That(Game<ChainHaul>(MinigameId.ChainHaul, 7).Tugs.Count, Is.EqualTo(3));
            Assert.That(deep.Rise, Is.EqualTo(0.8 * Contexts.Speed(40)).Within(1e-9));
            Assert.That(deep.Fall, Is.EqualTo(first.Fall), "slack bleeds off the same at any depth");
            Assert.That(deep.TugLead, Is.EqualTo(0.8 / Contexts.Speed(40)).Within(1e-9));
            Assert.That(deep.Duration, Is.EqualTo(10), "the limit does not shrink");

            for (ulong seed = 1; seed <= 50; seed++)
            {
                var haul = Game<ChainHaul>(MinigameId.ChainHaul, 1 + (int)(seed % 20), seed);
                Assert.That(haul.Tugs[0], Is.GreaterThanOrEqualTo(2.0));
                Assert.That(haul.Tugs[haul.Tugs.Count - 1], Is.LessThan(8.0));
                for (int i = 1; i < haul.Tugs.Count; i++)
                {
                    Assert.That(haul.Tugs[i] - haul.Tugs[i - 1], Is.GreaterThanOrEqualTo(1.4 - 1e-9), "tugs keep their distance");
                }
            }
        }

        // Dart Gallery

        /// <summary>Swipes at dart <paramref name="index"/> a moment after it leaves its slot.</summary>
        private static void Answer(DartHall hall, int index, bool right = true)
        {
            var dart = hall.Darts[index];
            var direction = right ? dart.Answer : SweepAttack.Opposite(dart.Answer);
            ChallengeRunner.Swipe(hall, dart.ShownAt + 0.25, direction);
        }

        [Test]
        public void DartHall_every_dart_knocked_away_is_perfect()
        {
            var hall = Game<DartHall>(MinigameId.DartHall);
            Assert.That(hall.Darts.Count, Is.EqualTo(7));
            for (int i = 0; i < hall.Darts.Count; i++)
            {
                Answer(hall, i);
                Assert.That(hall.Fates[i], Is.EqualTo(DartFate.Deflected));
            }

            var verdict = Only(hall);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(verdict.Score, Is.EqualTo(1));
            Assert.That(verdict.Hits, Is.Zero);
            Assert.That(hall.Elapsed, Is.LessThan(hall.Duration), "the last swipe ends it; nothing is left in the air");
        }

        [Test]
        public void DartHall_up_to_two_hits_is_good_and_a_third_fails()
        {
            var good = Game<DartHall>(MinigameId.DartHall);
            for (int i = 0; i < good.Darts.Count; i++)
            {
                if (i != 1 && i != 4) Answer(good, i);
            }

            var verdict = ChallengeRunner.Finish(good).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(verdict.Hits, Is.EqualTo(2));
            Assert.That(verdict.Score, Is.EqualTo(5.0 / 7).Within(1e-9));
            Assert.That(good.Fates[1], Is.EqualTo(DartFate.Hit));

            var failed = Game<DartHall>(MinigameId.DartHall);
            for (int i = 3; i < failed.Darts.Count; i++) Answer(failed, i);
            verdict = ChallengeRunner.Finish(failed).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(verdict.IncomingScale, Is.EqualTo(1));
            Assert.That(verdict.Hits, Is.EqualTo(3), "the room charges for each dart that landed");
            Assert.That(verdict.Score, Is.EqualTo(4.0 / 7).Within(1e-9));
        }

        [Test]
        public void DartHall_doing_nothing_takes_every_dart()
        {
            var hall = Game<DartHall>(MinigameId.DartHall, 10);
            var verdict = ChallengeRunner.Idle(hall).Single();
            Assert.That(hall.Darts.Count, Is.EqualTo(9));
            Assert.That(verdict.Hits, Is.EqualTo(9));
            Assert.That(hall.Hits, Is.EqualTo(9));
            Assert.That(hall.Elapsed, Is.EqualTo(hall.Duration).Within(ChallengeRunner.Step));
        }

        [Test]
        public void DartHall_a_swipe_the_wrong_way_opens_the_guard_to_the_nearest_dart()
        {
            var hall = Game<DartHall>(MinigameId.DartHall);
            Answer(hall, 0, right: false);
            Assert.That(hall.IsOpenTo(0));
            Assert.That(hall.Fates[0], Is.EqualTo(DartFate.Flying));
            ChallengeRunner.Swipe(hall, hall.Elapsed + 0.1, hall.Darts[0].Answer);
            Assert.That(hall.Fates[0], Is.EqualTo(DartFate.Flying), "it cannot be stopped any more");
            ChallengeRunner.AdvanceTo(hall, hall.Darts[0].ArrivesAt + 0.01);
            Assert.That(hall.Fates[0], Is.EqualTo(DartFate.Hit));

            for (int i = 1; i < hall.Darts.Count; i++) Answer(hall, i);
            Assert.That(Only(hall).Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(Only(hall).Hits, Is.EqualTo(1));
        }

        [Test]
        public void DartHall_swipes_with_nothing_in_the_air_cost_nothing()
        {
            var hall = Game<DartHall>(MinigameId.DartHall);
            ChallengeRunner.Swipe(hall, 0.2, SwipeDirection.Left);
            ChallengeRunner.Swipe(hall, 0.4, SwipeDirection.Up);
            Assert.That(hall.IsFlying(0, hall.Elapsed), Is.False);
            for (int i = 0; i < hall.Darts.Count; i++) Assert.That(hall.IsOpenTo(i), Is.False);
            for (int i = 0; i < hall.Darts.Count; i++) Answer(hall, i);
            Assert.That(Only(hall).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void DartHall_two_darts_in_the_air_can_be_answered_in_either_order()
        {
            // Find a gallery whose last two darts share the air and come from different sides.
            for (ulong seed = 1; seed <= 200; seed++)
            {
                var hall = Game<DartHall>(MinigameId.DartHall, 1, seed);
                int last = hall.Darts.Count - 1;
                var first = hall.Darts[last - 1];
                var second = hall.Darts[last];
                if (first.Side == second.Side || second.ShownAt >= first.ArrivesAt - 0.15) continue;

                for (int i = 0; i < last - 1; i++) Answer(hall, i);
                ChallengeRunner.Swipe(hall, second.ShownAt + 0.07, second.Answer);
                Assert.That(hall.Fates[last], Is.EqualTo(DartFate.Deflected), "the far dart goes first");
                Assert.That(hall.IsOpenTo(last - 1), Is.False, "and the near one is not opened by it");
                ChallengeRunner.Swipe(hall, hall.Elapsed + 0.03, first.Answer);
                Assert.That(Only(hall).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
                return;
            }

            Assert.Fail("no gallery with two darts in the air was found");
        }

        [Test]
        public void DartHall_a_mirror_handed_hero_swipes_away_from_side_darts()
        {
            var mirrored = Game<DartHall>(MinigameId.DartHall, 1, 3, Contexts.Profile(t => t.MirrorSwipes = true));
            var plain = Game<DartHall>(MinigameId.DartHall, 1, 3);
            for (int i = 0; i < plain.Darts.Count; i++)
            {
                Assert.That(plain.Darts[i].Answer, Is.EqualTo(plain.Darts[i].Side));
                Assert.That(mirrored.Darts[i].Side, Is.EqualTo(plain.Darts[i].Side), "the darts fly the same");
                var side = plain.Darts[i].Side;
                var flipped = SweepAttack.Opposite(side);
                Assert.That(mirrored.Darts[i].Answer, Is.EqualTo(flipped), "every side trades places with the one across");
            }

            Assert.That(plain.Darts.Select(d => d.Side).Distinct().Count(), Is.GreaterThan(1));
            for (int i = 0; i < mirrored.Darts.Count; i++) Answer(mirrored, i);
            Assert.That(Only(mirrored).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void DartHall_deeper_floors_send_more_darts_closer_together()
        {
            var first = Game<DartHall>(MinigameId.DartHall);
            Assert.That(first.Flight, Is.EqualTo(0.85).Within(1e-9));
            Assert.That(first.Darts[0].ShownAt, Is.EqualTo(0.6).Within(1e-9));
            Assert.That(first.Darts[1].ShownAt - first.Darts[0].ShownAt, Is.EqualTo(1.05).Within(1e-9));
            Assert.That(first.Darts[2].ShownAt - first.Darts[1].ShownAt, Is.EqualTo(1.05 * 0.9).Within(1e-9), "each wait is shorter than the last");
            Assert.That(first.Duration, Is.InRange(6.0, 7.0));

            Assert.That(Game<DartHall>(MinigameId.DartHall, 5).Darts.Count, Is.EqualTo(8));
            var deep = Game<DartHall>(MinigameId.DartHall, 40);
            Assert.That(deep.Darts.Count, Is.EqualTo(9));
            Assert.That(deep.Flight, Is.EqualTo(0.85 / Contexts.Speed(40)).Within(1e-9));
            Assert.That(deep.Flight, Is.GreaterThanOrEqualTo(PatternTuning.MinReactionSeconds));
            for (int i = 1; i < deep.Darts.Count; i++)
            {
                Assert.That(deep.Darts[i].ShownAt - deep.Darts[i - 1].ShownAt, Is.GreaterThanOrEqualTo(0.4 - 1e-9), "never closer than the floor");
                Assert.That(deep.Darts[i].ArrivesAt - deep.Darts[i].ShownAt, Is.EqualTo(deep.Flight).Within(1e-9));
            }
        }
    }
}
