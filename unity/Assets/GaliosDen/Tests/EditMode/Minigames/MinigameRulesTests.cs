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
    }
}
