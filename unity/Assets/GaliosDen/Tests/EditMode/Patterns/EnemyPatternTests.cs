using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Patterns
{
    /// <summary>Charge, Sweep, Flurry, Grapple, Chant, Volley and Bomb: each answer, each failure and each profile effect.</summary>
    public sealed class EnemyPatternTests
    {
        private static T Create<T>(PatternId id, TimingProfile timing = null, ulong seed = 1) where T : Challenge =>
            (T)PatternFactory.Create(id, Contexts.Basic(timing), new SeededRandom(seed));

        private static ChallengeVerdict Only(Challenge challenge)
        {
            Assert.That(challenge.IsDone, "the attack should be over");
            Assert.That(challenge.Verdicts.Count, Is.EqualTo(1));
            return challenge.Verdicts[0];
        }

        // Charge

        [Test]
        public void Charge_released_on_the_line_is_a_perfect_parry()
        {
            var charge = Create<ChargeAttack>(PatternId.Charge);
            Assert.That(charge.ImpactTime, Is.EqualTo(1.2 * 1.5).Within(1e-9));
            ChallengeRunner.At(charge, 0.2, PlayerAction.Press(0, -0.3));
            Assert.That(charge.IsHolding, Is.True);
            Assert.That(charge.HoldStartedAt, Is.EqualTo(0.2).Within(1e-9));
            ChallengeRunner.At(charge, charge.ImpactTime, PlayerAction.Release(0, -0.3));
            Assert.That(charge.FillProgress, Is.EqualTo(1).Within(1e-9));
            Assert.That(Only(charge).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(charge).Defense, Is.EqualTo(DefenseKind.Parry));
        }

        [Test]
        public void Charge_released_early_is_a_whiff_and_held_too_long_is_late()
        {
            var early = Create<ChargeAttack>(PatternId.Charge);
            ChallengeRunner.At(early, 0.2, PlayerAction.Press(0, -0.3));
            ChallengeRunner.At(early, early.ImpactTime - 0.5, PlayerAction.Release(0, -0.3));
            Assert.That(Only(early).Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(Only(early).IncomingScale, Is.EqualTo(1));

            var held = Create<ChargeAttack>(PatternId.Charge);
            ChallengeRunner.At(held, 0.2, PlayerAction.Press(0, -0.3));
            ChallengeRunner.Finish(held);
            Assert.That(Only(held).Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(Only(held).IncomingScale, Is.EqualTo(1.3));
        }

        [Test]
        public void Charge_cannot_be_dodged()
        {
            var charge = Create<ChargeAttack>(PatternId.Charge);
            ChallengeRunner.Swipe(charge, charge.ImpactTime, SwipeDirection.Left);
            Assert.That(Only(charge).Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(Only(charge).IncomingScale, Is.EqualTo(1.3));
        }

        [Test]
        public void Charge_windows_are_the_ring_windows_at_one_point_two_times()
        {
            var charge = Create<ChargeAttack>(PatternId.Charge, Contexts.Profile(t => t.GoodScale = 2));
            Assert.That(charge.Windows.GoodEarly, Is.EqualTo(Balance.GoodEarlyWindow * 1.2 * 2).Within(1e-9));
            Assert.That(charge.Windows.PerfectEarly, Is.EqualTo(Balance.PerfectWindow * 1.2).Within(1e-9));
        }

        // Sweep

        [Test]
        public void Sweep_dodged_the_arrows_way_on_the_impact_is_perfect()
        {
            var sweep = Create<SweepAttack>(PatternId.Sweep);
            Assert.That(sweep.Expected, Is.EqualTo(sweep.Shown));
            Assert.That(sweep.Verb, Is.EqualTo("SWIPE " + SweepAttack.Arrow(sweep.Shown)));
            ChallengeRunner.Swipe(sweep, sweep.ImpactTime, sweep.Expected);
            Assert.That(Only(sweep).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(sweep).Defense, Is.EqualTo(DefenseKind.Dodge));
        }

        [Test]
        public void Sweep_swiped_the_wrong_way_is_a_whiff_and_taps_do_nothing()
        {
            var sweep = Create<SweepAttack>(PatternId.Sweep);
            ChallengeRunner.Tap(sweep, sweep.ImpactTime);
            Assert.That(sweep.IsDone, Is.False);
            ChallengeRunner.Swipe(sweep, sweep.ImpactTime + 0.06, SweepAttack.Opposite(sweep.Expected));
            Assert.That(Only(sweep).Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(Only(sweep).IncomingScale, Is.EqualTo(1));
        }

        [Test]
        public void Mirror_handed_heroes_sweep_against_the_arrow()
        {
            var mirrored = Contexts.Profile(t => t.MirrorSwipes = true);
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var sweep = Create<SweepAttack>(PatternId.Sweep, mirrored, seed);
                Assert.That(sweep.Expected, Is.EqualTo(SweepAttack.Opposite(sweep.Shown)));
            }

            var shown = Create<SweepAttack>(PatternId.Sweep, mirrored);
            ChallengeRunner.Swipe(shown, shown.ImpactTime, shown.Shown);
            Assert.That(Only(shown).Judgement, Is.EqualTo(StrikeJudgement.Whiff));

            var expected = Create<SweepAttack>(PatternId.Sweep, mirrored);
            ChallengeRunner.Swipe(expected, expected.ImpactTime, expected.Expected);
            Assert.That(Only(expected).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
        }

        // Flurry

        [Test]
        public void Flurry_filled_in_time_is_a_perfect_parry_the_moment_it_fills()
        {
            var flurry = Create<FlurryAttack>(PatternId.Flurry);
            Assert.That(flurry.Required, Is.EqualTo(10));
            for (int i = 0; i < flurry.Required; i++) ChallengeRunner.Tap(flurry, 0.1 + i * 0.1);
            Assert.That(Only(flurry).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(flurry).Defense, Is.EqualTo(DefenseKind.Parry));
            Assert.That(flurry.Elapsed, Is.LessThan(flurry.TimeLimit));
        }

        [Test]
        public void Flurry_over_sixty_percent_full_is_a_dodge_and_less_takes_the_rest()
        {
            var most = Create<FlurryAttack>(PatternId.Flurry);
            for (int i = 0; i < 6; i++) ChallengeRunner.Tap(most, 0.1 + i * 0.1);
            ChallengeRunner.Finish(most);
            Assert.That(Only(most).Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(Only(most).Defense, Is.EqualTo(DefenseKind.Dodge));

            var few = Create<FlurryAttack>(PatternId.Flurry);
            for (int i = 0; i < 3; i++) ChallengeRunner.Tap(few, 0.1 + i * 0.1);
            ChallengeRunner.Finish(few);
            Assert.That(Only(few).Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(Only(few).IncomingScale, Is.EqualTo(0.7).Within(1e-9));
        }

        [TestCase(0.5, 5)]
        [TestCase(1.5, 15)]
        [TestCase(0.01, 1)]
        public void Mash_scale_changes_the_taps_flurry_and_grapple_need(double scale, int taps)
        {
            var timing = Contexts.Profile(t => t.MashScale = scale);
            Assert.That(Create<FlurryAttack>(PatternId.Flurry, timing).Required, Is.EqualTo(taps));
            Assert.That(Create<GrappleAttack>(PatternId.Grapple, timing).Required, Is.EqualTo(taps));
        }

        [Test]
        public void Flurry_jabs_are_spread_over_its_time()
        {
            var flurry = Create<FlurryAttack>(PatternId.Flurry);
            Assert.That(flurry.JabTimes.Count, Is.EqualTo(8));
            Assert.That(flurry.JabTimes, Is.Ordered);
            Assert.That(flurry.JabTimes.All(t => t > 0 && t < flurry.TimeLimit));
        }

        // Grapple

        [Test]
        public void Grapple_counts_only_presses_that_switch_sides()
        {
            var grapple = Create<GrappleAttack>(PatternId.Grapple);
            for (int i = 0; i < 5; i++) ChallengeRunner.Tap(grapple, 0.1 + i * 0.05, -0.5);
            Assert.That(grapple.Counted, Is.EqualTo(1));
            Assert.That(grapple.LastSide, Is.EqualTo(GrappleSide.Left));
            ChallengeRunner.Tap(grapple, 0.5, 0.5);
            Assert.That(grapple.Counted, Is.EqualTo(2));
            Assert.That(grapple.LastSide, Is.EqualTo(GrappleSide.Right));
        }

        [Test]
        public void Grapple_broken_in_the_first_half_is_a_parry_and_later_a_dodge()
        {
            var fast = Create<GrappleAttack>(PatternId.Grapple);
            for (int i = 0; i < fast.Required; i++) ChallengeRunner.Tap(fast, 0.05 + i * 0.1, i % 2 == 0 ? -0.5 : 0.5);
            Assert.That(Only(fast).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(fast).Defense, Is.EqualTo(DefenseKind.Parry));

            var slow = Create<GrappleAttack>(PatternId.Grapple);
            for (int i = 0; i < slow.Required; i++) ChallengeRunner.Tap(slow, 0.05 + i * 0.2, i % 2 == 0 ? -0.5 : 0.5);
            Assert.That(Only(slow).Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(Only(slow).Defense, Is.EqualTo(DefenseKind.Dodge));
        }

        // Chant

        [Test]
        public void Chant_ignores_presses_during_the_demo()
        {
            var chant = Create<ChantAttack>(PatternId.Chant);
            Assert.That(chant.Phase, Is.EqualTo(ChantPhase.Demo));
            foreach (double beat in chant.DemoBeatTimes) ChallengeRunner.Tap(chant, beat);
            Assert.That(chant.Presses, Is.Zero);
            Assert.That(chant.IsDone, Is.False);
            ChallengeRunner.AdvanceTo(chant, chant.ResponseOpensAt);
            Assert.That(chant.Phase, Is.EqualTo(ChantPhase.Response));
        }

        [TestCase(0.0, StrikeJudgement.Perfect, DefenseKind.Parry)]
        [TestCase(0.1, StrikeJudgement.Good, DefenseKind.Dodge)]
        [TestCase(0.2, StrikeJudgement.Whiff, DefenseKind.None)]
        public void Chant_is_judged_by_the_mean_rhythm_error(double error, StrikeJudgement judgement, DefenseKind defense)
        {
            var chant = Create<ChantAttack>(PatternId.Chant, seed: 2);
            double anchor = chant.ResponseOpensAt + 0.3;
            for (int i = 0; i < chant.BeatCount; i++) ChallengeRunner.Tap(chant, anchor + chant.BeatOffsets[i] + (i == 0 ? 0 : error));
            Assert.That(chant.MeanError, Is.EqualTo(error).Within(ChallengeRunner.Step));
            Assert.That(Only(chant).Judgement, Is.EqualTo(judgement));
            Assert.That(Only(chant).Defense, Is.EqualTo(defense));
        }

        [Test]
        public void Chant_with_too_few_presses_is_a_whiff()
        {
            var chant = Create<ChantAttack>(PatternId.Chant);
            ChallengeRunner.Tap(chant, chant.ResponseOpensAt + 0.3);
            ChallengeRunner.Finish(chant);
            Assert.That(Only(chant).Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(Only(chant).IncomingScale, Is.EqualTo(1));
        }

        [Test]
        public void Extra_time_lengthens_the_chant_response()
        {
            var normal = Create<ChantAttack>(PatternId.Chant);
            var bookworm = Create<ChantAttack>(PatternId.Chant, Contexts.Profile(t => t.ExtraTimeScale = 1.4));
            Assert.That(bookworm.BeatOffsets, Is.EqualTo(normal.BeatOffsets));
            Assert.That(bookworm.ResponseClosesAt - bookworm.ResponseOpensAt,
                Is.EqualTo((normal.ResponseClosesAt - normal.ResponseOpensAt) * 1.4).Within(1e-9));
        }

        [Test]
        public void Chants_grow_from_three_to_five_beats_with_depth()
        {
            for (ulong seed = 1; seed <= 100; seed++)
            {
                var shallow = (ChantAttack)PatternFactory.Create(PatternId.Chant, Contexts.AtDepth(1), new SeededRandom(seed));
                var deep = (ChantAttack)PatternFactory.Create(PatternId.Chant, Contexts.AtDepth(40), new SeededRandom(seed));
                Assert.That(shallow.BeatCount, Is.EqualTo(3));
                Assert.That(deep.BeatCount, Is.InRange(3, 5));
                Assert.That(deep.DemoBeatTimes.Last(), Is.LessThan(deep.ResponseOpensAt));
            }
        }

        // Volley

        [Test]
        public void Volley_schedules_only_dodgeable_bolts()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                int depth = Contexts.DepthForSeed(seed) * 3;
                var volley = (VolleyAttack)PatternFactory.Create(PatternId.Volley, Contexts.AtDepth(depth), new SeededRandom((ulong)seed));
                Assert.That(volley.Bolts.Count, Is.InRange(4, 8));
                Assert.That(volley.MarkerLead, Is.GreaterThanOrEqualTo(Balance.MinSwingSeconds));
                for (int i = 0; i < volley.Bolts.Count; i++)
                {
                    var bolt = volley.Bolts[i];
                    Assert.That(bolt.Lane, Is.InRange(Lanes.Left, Lanes.Right));
                    Assert.That(bolt.LandsAt - bolt.MarkerAt, Is.EqualTo(volley.MarkerLead).Within(1e-9));
                    if (i > 0) Assert.That(bolt.LandsAt - volley.Bolts[i - 1].LandsAt, Is.GreaterThanOrEqualTo(0.25 - 1e-9));
                }

                Assert.That(volley.JudgeAt, Is.GreaterThan(volley.Bolts.Last().LandsAt));
            }
        }

        [Test]
        public void Volley_standing_still_is_hit_by_every_middle_bolt()
        {
            for (ulong seed = 1; seed <= 50; seed++)
            {
                var volley = Create<VolleyAttack>(PatternId.Volley, seed: seed);
                int middle = volley.Bolts.Count(b => b.Lane == Lanes.Middle);
                var verdict = ChallengeRunner.Idle(volley).Single();
                Assert.That(volley.Hits, Is.EqualTo(middle));
                Assert.That(verdict.Hits, Is.EqualTo(middle));
                if (middle == 0) Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Perfect));
                else if (middle == 1) Assert.That(verdict.IncomingScale, Is.EqualTo(0.35).Within(1e-9));
                else Assert.That(verdict.IncomingScale, Is.EqualTo(0.35 * middle).Within(1e-9));
                Assert.That(verdict.Landed, Is.EqualTo(middle <= 1));
            }
        }

        [Test]
        public void Volley_walking_into_every_bolt_is_late_with_chip_damage_per_hit()
        {
            var volley = Create<VolleyAttack>(PatternId.Volley);
            ChallengeRunner.At(volley, 0.05, PlayerAction.Press(0, Lanes.HeroY));
            foreach (var bolt in volley.Bolts) ChallengeRunner.At(volley, bolt.LandsAt - 0.1, PlayerAction.Move(Lanes.CenterOf(bolt.Lane), Lanes.HeroY));
            var verdict = ChallengeRunner.Finish(volley).Single();
            Assert.That(volley.HeroLane, Is.EqualTo(volley.Bolts.Last().Lane));
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(verdict.Hits, Is.EqualTo(volley.Bolts.Count));
            Assert.That(verdict.IncomingScale, Is.EqualTo(0.35 * volley.Bolts.Count).Within(1e-9));
        }

        [Test]
        public void Volley_one_hit_is_still_a_dodge_with_chip_damage()
        {
            var volley = Create<VolleyAttack>(PatternId.Volley);
            var first = volley.Bolts[0];
            ChallengeRunner.At(volley, 0.05, PlayerAction.Press(Lanes.CenterOf(first.Lane), Lanes.HeroY));
            ChallengeRunner.AdvanceTo(volley, first.LandsAt + 0.01);
            // Take the first bolt, then step out of each later one's lane once the bolt before it has landed.
            for (int i = 1; i < volley.Bolts.Count; i++)
            {
                var bolt = volley.Bolts[i];
                int safe = bolt.Lane == Lanes.Middle ? Lanes.Left : Lanes.Middle;
                if (volley.HeroLane == bolt.Lane) ChallengeRunner.At(volley, bolt.MarkerAt + 0.1, PlayerAction.Move(Lanes.CenterOf(safe), Lanes.HeroY));
                ChallengeRunner.AdvanceTo(volley, bolt.LandsAt + 0.01);
            }

            var verdict = ChallengeRunner.Finish(volley).Single();
            Assert.That(verdict.Hits, Is.EqualTo(1));
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.Dodge));
            Assert.That(verdict.IncomingScale, Is.EqualTo(0.35).Within(1e-9));
        }

        // Bomb

        [Test]
        public void Bomb_flicked_back_in_the_red_zone_is_a_perfect_parry_at_half_damage()
        {
            var bomb = Create<BombAttack>(PatternId.Bomb);
            double at = (bomb.RedZoneStartsAt + bomb.FlightTime) / 2;
            ChallengeRunner.AdvanceTo(bomb, at - 0.1);
            var grab = bomb.BombPosition(at - 0.1);
            ChallengeRunner.At(bomb, at - 0.1, PlayerAction.Press(grab.X, grab.Y));
            Assert.That(bomb.IsGrabbed, Is.True);
            ChallengeRunner.At(bomb, at, PlayerAction.Swipe(SwipeDirection.Up, grab.X, grab.Y));
            var verdict = Only(bomb);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.Parry));
            Assert.That(verdict.OutgoingScale, Is.EqualTo(0.5));
            Assert.That(verdict.IncomingScale, Is.Zero);
        }

        [Test]
        public void Bomb_flicked_back_before_the_red_zone_is_good()
        {
            var bomb = Create<BombAttack>(PatternId.Bomb);
            double at = bomb.RedZoneStartsAt / 2;
            ChallengeRunner.AdvanceTo(bomb, at);
            var spot = bomb.CurrentPosition;
            ChallengeRunner.At(bomb, at, PlayerAction.Swipe(SwipeDirection.Up, spot.X, spot.Y));
            Assert.That(Only(bomb).Judgement, Is.EqualTo(StrikeJudgement.Good));
        }

        [Test]
        public void Bomb_ignores_other_swipes_and_swipes_off_the_bomb()
        {
            var bomb = Create<BombAttack>(PatternId.Bomb);
            double at = bomb.RedZoneStartsAt;
            ChallengeRunner.AdvanceTo(bomb, at);
            var spot = bomb.CurrentPosition;
            bomb.Handle(PlayerAction.Swipe(SwipeDirection.Down, spot.X, spot.Y));
            bomb.Handle(PlayerAction.Swipe(SwipeDirection.Up, spot.X + 0.6, spot.Y));
            Assert.That(bomb.IsDone, Is.False);
            ChallengeRunner.Finish(bomb);
            Assert.That(Only(bomb).Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(Only(bomb).IncomingScale, Is.EqualTo(1.4));
        }

        [Test]
        public void Bomb_flies_from_the_enemy_to_the_hero()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var bomb = Create<BombAttack>(PatternId.Bomb, seed: seed);
                Assert.That(bomb.BombPosition(0).Y, Is.EqualTo(0.45).Within(1e-9));
                Assert.That(bomb.BombPosition(bomb.FlightTime).Y, Is.EqualTo(-0.55).Within(1e-9));
                Assert.That(bomb.BombPosition(bomb.FlightTime / 2).Y, Is.GreaterThan(-0.05), "it arcs above the straight line");
            }
        }
    }
}
