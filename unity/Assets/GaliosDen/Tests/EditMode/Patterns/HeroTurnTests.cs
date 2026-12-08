using System;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Patterns
{
    /// <summary>The hero's turn: the weak spot, the slash chain and the stagger. Nobody hits the hero here.</summary>
    public sealed class HeroTurnTests
    {
        private static WeakSpotAttack WeakSpot(TimingProfile timing = null, int depth = 1, ulong seed = 1) =>
            (WeakSpotAttack)PatternFactory.Create(PatternId.WeakSpot, Contexts.AtDepth(depth, timing), new SeededRandom(seed));

        private static AttackChain Chain(AttackChainStyle style, TimingProfile timing = null, ulong seed = 1) =>
            PatternFactory.CreateAttackChain(style, Contexts.Basic(timing), new SeededRandom(seed));

        private static Stagger Stagger(bool allPerfect = false, TimingProfile timing = null, ulong seed = 1, int depth = 1) =>
            PatternFactory.CreateStagger(allPerfect, Contexts.AtDepth(depth, timing), new SeededRandom(seed));

        private static void AssertHeroTurn(ChallengeVerdict verdict)
        {
            Assert.That(verdict.IncomingScale, Is.Zero, "nobody hits the hero on their own turn");
            Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.None));
        }

        // Weak spot

        [TestCase(0.0, StrikeJudgement.Perfect, 2.5)]
        [TestCase(0.15, StrikeJudgement.Good, 1.0)]
        [TestCase(0.3, StrikeJudgement.Whiff, 0.0)]
        public void A_weak_spot_tap_lands_by_how_close_it_is(double offset, StrikeJudgement judgement, double outgoing)
        {
            var spot = WeakSpot();
            var at = spot.SpotPosition(0.5);
            ChallengeRunner.Tap(spot, 0.5, at.X + offset, at.Y);
            var verdict = spot.Verdicts.Single();
            Assert.That(verdict.Judgement, Is.EqualTo(judgement));
            Assert.That(verdict.OutgoingScale, Is.EqualTo(outgoing));
            Assert.That(verdict.Score, Is.EqualTo(outgoing > 0 ? 1 : 0));
            Assert.That(verdict.Hits, Is.Zero, "nobody hits the hero");
            AssertHeroTurn(verdict);
        }

        [Test]
        public void Weak_spot_size_follows_the_hand_and_the_perfect_scale()
        {
            var steady = WeakSpot(Contexts.Profile(t => t.TraceRadiusScale = 1.5));
            Assert.That(steady.OuterRadius, Is.EqualTo(0.3).Within(1e-9));
            Assert.That(steady.CoreRadius, Is.EqualTo(0.15).Within(1e-9));

            var sharp = WeakSpot(Contexts.Profile(t => t.PerfectScale = 1.5));
            Assert.That(sharp.OuterRadius, Is.EqualTo(0.2).Within(1e-9));
            Assert.That(sharp.CoreRadius, Is.EqualTo(0.15).Within(1e-9));

            var huge = WeakSpot(Contexts.Profile(t => t.PerfectScale = 5));
            Assert.That(huge.CoreRadius, Is.EqualTo(huge.OuterRadius), "the core never outgrows the spot");
        }

        [Test]
        public void Weak_spots_start_drifting_at_depth_five()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var still = WeakSpot(depth: 4, seed: seed);
                Assert.That(still.Drifts, Is.False);
                Assert.That(still.SpotPosition(still.OpenTime), Is.EqualTo(still.SpotPosition(0)));

                var deep = WeakSpot(depth: 30, seed: seed);
                Assert.That(deep.SpotPosition(0).DistanceTo(deep.SpotPosition(deep.OpenTime)), Is.LessThanOrEqualTo(0.3 + 1e-9));
            }

            Assert.That(Enumerable.Range(1, 30).Count(s => WeakSpot(depth: 30, seed: (ulong)s).Drifts), Is.GreaterThan(25));
        }

        // Slash chain

        [Test]
        public void Chain_styles_set_the_beats_the_scale_and_the_brutes_chops()
        {
            Assert.That(Chain(AttackChainStyle.Standard).BeatTimes.Count, Is.EqualTo(3));
            Assert.That(Chain(AttackChainStyle.Light).BeatTimes.Count, Is.EqualTo(4));
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var heavy = Chain(AttackChainStyle.Heavy, seed: seed);
                Assert.That(heavy.Arrows.Count, Is.EqualTo(2));
                Assert.That(heavy.Arrows, Is.All.EqualTo(SwipeDirection.Down));
            }

            var arrows = Enumerable.Range(1, 30).SelectMany(s => Chain(AttackChainStyle.Light, seed: (ulong)s).Arrows).Distinct().Count();
            Assert.That(arrows, Is.EqualTo(4), "standard chains roll every direction");
        }

        [Test]
        public void A_slash_the_arrows_way_on_the_beat_is_a_crit_and_near_it_a_hit()
        {
            var chain = Chain(AttackChainStyle.Heavy);
            ChallengeRunner.Swipe(chain, chain.BeatTimes[0], chain.ExpectedSwipes[0]);
            ChallengeRunner.Swipe(chain, chain.BeatTimes[1] + 0.1, chain.ExpectedSwipes[1]);
            Assert.That(chain.IsDone, Is.True);
            Assert.That(chain.Verdicts.Select(v => v.Judgement), Is.EqualTo(new[] { StrikeJudgement.Perfect, StrikeJudgement.Good }));
            Assert.That(chain.Verdicts.Select(v => v.OutgoingScale), Is.EqualTo(new[] { 3.0, 1.5 }));
            foreach (var verdict in chain.Verdicts) AssertHeroTurn(verdict);
        }

        [Test]
        public void A_slash_the_wrong_way_or_off_the_beat_misses_and_presses_do_nothing()
        {
            var chain = Chain(AttackChainStyle.Standard);
            ChallengeRunner.Tap(chain, chain.BeatTimes[0]);
            Assert.That(chain.Verdicts, Is.Empty);
            ChallengeRunner.Swipe(chain, chain.BeatTimes[0], SweepAttack.Opposite(chain.ExpectedSwipes[0]));
            ChallengeRunner.Swipe(chain, chain.BeatTimes[1] + 0.2, chain.ExpectedSwipes[1]);
            ChallengeRunner.Finish(chain);
            Assert.That(chain.Verdicts.Select(v => v.Judgement), Is.EqualTo(new[] { StrikeJudgement.Whiff, StrikeJudgement.Whiff, StrikeJudgement.Whiff }));
            Assert.That(chain.Verdicts.Select(v => v.OutgoingScale), Is.All.Zero);
            Assert.That(chain.Results, Is.All.EqualTo(StrikeJudgement.Whiff));
        }

        [Test]
        public void A_swipe_is_judged_against_the_nearest_beat_and_skipped_beats_are_missed()
        {
            // Wide Good windows overlap the gap between beats, so beat 0 is still open
            // when a swipe comes nearer beat 1.
            var chain = Chain(AttackChainStyle.Light, Contexts.Profile(t => t.GoodScale = 2));
            double at = chain.BeatTimes[1] - 0.17;
            Assert.That(at - chain.BeatTimes[0], Is.LessThan(chain.Windows.GoodLate));
            ChallengeRunner.Swipe(chain, at, chain.ExpectedSwipes[1]);
            Assert.That(chain.NextBeat, Is.EqualTo(2));
            Assert.That(chain.Results.Take(2), Is.EqualTo(new StrikeJudgement?[] { StrikeJudgement.Whiff, StrikeJudgement.Good }));
            Assert.That(chain.Verdicts.Select(v => v.Judgement), Is.EqualTo(new[] { StrikeJudgement.Whiff, StrikeJudgement.Good }));
        }

        [Test]
        public void Mirror_handed_heroes_slash_against_the_arrows()
        {
            var mirrored = Contexts.Profile(t => t.MirrorSwipes = true);
            var chain = Chain(AttackChainStyle.Standard, mirrored);
            for (int i = 0; i < chain.Arrows.Count; i++) Assert.That(chain.ExpectedSwipes[i], Is.EqualTo(SweepAttack.Opposite(chain.Arrows[i])));
            Assert.That(chain.Arrows, Is.EqualTo(Chain(AttackChainStyle.Standard).Arrows), "mirroring changes the answer, not the arrows");

            ChallengeRunner.Swipe(chain, chain.BeatTimes[0], chain.Arrows[0]);
            Assert.That(chain.Verdicts.Single().Judgement, Is.EqualTo(StrikeJudgement.Whiff));
        }

        [Test]
        public void Perfect_pitch_widens_only_the_chains_perfect_window()
        {
            var normal = Chain(AttackChainStyle.Standard);
            var pitch = Chain(AttackChainStyle.Standard, Contexts.Profile(t => t.ChainPerfectScale = 2));
            Assert.That(normal.Windows.PerfectEarly, Is.EqualTo(0.06).Within(1e-9));
            Assert.That(pitch.Windows.PerfectEarly, Is.EqualTo(0.12).Within(1e-9));
            Assert.That(pitch.Windows.GoodEarly, Is.EqualTo(normal.Windows.GoodEarly));

            ChallengeRunner.Swipe(normal, normal.BeatTimes[0] + 0.1, normal.ExpectedSwipes[0]);
            ChallengeRunner.Swipe(pitch, pitch.BeatTimes[0] + 0.1, pitch.ExpectedSwipes[0]);
            Assert.That(normal.Verdicts[0].Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(pitch.Verdicts[0].Judgement, Is.EqualTo(StrikeJudgement.Perfect));

            var stacked = Chain(AttackChainStyle.Standard, Contexts.Profile(t =>
            {
                t.ChainPerfectScale = 2;
                t.PerfectScale = 2;
            }));
            Assert.That(stacked.Windows.PerfectEarly, Is.EqualTo(stacked.Windows.GoodEarly), "Perfect stops at the Good window");
        }

        [Test]
        public void A_clumsy_heros_slipped_slashes_miss_whatever_the_timing()
        {
            var clumsy = Chain(AttackChainStyle.Light, Contexts.Profile(t => t.SlipChance = 1));
            Assert.That(clumsy.Slips, Is.All.True);
            for (int i = 0; i < clumsy.BeatTimes.Count; i++) ChallengeRunner.Swipe(clumsy, clumsy.BeatTimes[i], clumsy.ExpectedSwipes[i]);
            Assert.That(clumsy.Verdicts.Select(v => v.Judgement), Is.All.EqualTo(StrikeJudgement.Whiff));
        }

        [Test]
        public void Slips_are_rolled_up_front_and_never_change_the_arrows()
        {
            var sometimes = Contexts.Profile(t => t.SlipChance = 0.5);
            int slipped = 0;
            for (ulong seed = 1; seed <= 50; seed++)
            {
                Assert.That(Chain(AttackChainStyle.Light, seed: seed).Slips, Is.All.False);
                var clumsy = Chain(AttackChainStyle.Light, sometimes, seed);
                Assert.That(clumsy.Arrows, Is.EqualTo(Chain(AttackChainStyle.Light, seed: seed).Arrows));
                slipped += clumsy.Slips.Count(s => s);
            }

            Assert.That(slipped / 200.0, Is.InRange(0.35, 0.65));
        }

        [Test]
        public void Unanswered_beats_are_missed_and_the_chain_ends_after_the_last()
        {
            var chain = Chain(AttackChainStyle.Standard);
            ChallengeRunner.Idle(chain);
            Assert.That(chain.Verdicts.Count, Is.EqualTo(3));
            Assert.That(chain.Verdicts.Select(v => v.Judgement), Is.All.EqualTo(StrikeJudgement.Whiff));
            Assert.That(chain.Elapsed, Is.LessThanOrEqualTo(chain.Duration + ChallengeRunner.Step));
        }

        // Stagger

        [Test]
        public void The_stagger_window_shrinks_with_tempo_but_never_under_one_point_two_seconds()
        {
            Assert.That(Stagger().Window, Is.EqualTo(2.4).Within(1e-9));
            Assert.That(Stagger(depth: 40).Window, Is.EqualTo(Math.Max(1.2, 2.4 / Contexts.Speed(40))).Within(1e-9));
        }

        [Test]
        public void Every_swipe_slashes_up_to_eight()
        {
            var stagger = Stagger();
            var wrong = SweepAttack.Opposite(stagger.FinisherSwipes[0]);
            for (int i = 0; i < 10; i++) ChallengeRunner.Swipe(stagger, 0.1 + i * 0.15, wrong);
            Assert.That(stagger.Slashes, Is.EqualTo(8));
            Assert.That(stagger.Verdicts.Count, Is.EqualTo(8));
            foreach (var verdict in stagger.Verdicts)
            {
                Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Good));
                Assert.That(verdict.OutgoingScale, Is.EqualTo(0.35));
                AssertHeroTurn(verdict);
            }
        }

        [TestCase(false, 1.5)]
        [TestCase(true, 2.5)]
        public void The_finisher_lands_and_ends_the_stagger_at_once(bool allPerfect, double outgoing)
        {
            var stagger = Stagger(allPerfect);
            for (int i = 0; i < 3; i++) ChallengeRunner.Swipe(stagger, 0.2 + i * 0.2, stagger.FinisherSwipes[i]);
            Assert.That(stagger.FinisherLanded, Is.True);
            Assert.That(stagger.IsDone, Is.True);
            Assert.That(stagger.Elapsed, Is.LessThan(stagger.Window));
            var finisher = stagger.Verdicts.Last();
            Assert.That(finisher.Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(finisher.OutgoingScale, Is.EqualTo(outgoing));
            Assert.That(stagger.Verdicts.Count, Is.EqualTo(4), "three slashes, then the finisher");
        }

        [Test]
        public void A_wrong_swipe_starts_the_finisher_over()
        {
            var stagger = Stagger(seed: 4);
            ChallengeRunner.Swipe(stagger, 0.2, stagger.FinisherSwipes[0]);
            ChallengeRunner.Swipe(stagger, 0.4, stagger.FinisherSwipes[1]);
            Assert.That(stagger.FinisherProgress, Is.EqualTo(2));
            ChallengeRunner.Swipe(stagger, 0.6, SweepAttack.Opposite(stagger.FinisherSwipes[2]));
            Assert.That(stagger.FinisherProgress, Is.Zero);
            Assert.That(stagger.IsDone, Is.False);
        }

        [Test]
        public void Running_out_of_time_just_ends_the_stagger()
        {
            var idle = Stagger();
            Assert.That(ChallengeRunner.Idle(idle), Is.Empty);
            Assert.That(idle.IsDone, Is.True);

            var slashing = Stagger();
            ChallengeRunner.Swipe(slashing, 0.3, SweepAttack.Opposite(slashing.FinisherSwipes[0]));
            ChallengeRunner.Finish(slashing);
            Assert.That(slashing.Verdicts.Count, Is.EqualTo(1));
            Assert.That(slashing.FinisherLanded, Is.False);
        }

        [Test]
        public void A_clumsy_heros_slipped_slash_misses_and_breaks_the_finisher()
        {
            var stagger = Stagger(timing: Contexts.Profile(t => t.SlipChance = 1));
            Assert.That(stagger.SlashSlips, Is.All.True);
            for (int i = 0; i < 3; i++) ChallengeRunner.Swipe(stagger, 0.2 + i * 0.2, stagger.FinisherSwipes[i]);
            Assert.That(stagger.FinisherProgress, Is.Zero);
            Assert.That(stagger.Verdicts.Select(v => v.Judgement), Is.All.EqualTo(StrikeJudgement.Whiff));
            Assert.That(stagger.Verdicts.Select(v => v.OutgoingScale), Is.All.Zero);
        }

        [Test]
        public void Mirror_handed_heroes_swipe_the_finisher_against_its_arrows()
        {
            var stagger = Stagger(timing: Contexts.Profile(t => t.MirrorSwipes = true));
            for (int i = 0; i < 3; i++) Assert.That(stagger.FinisherSwipes[i], Is.EqualTo(SweepAttack.Opposite(stagger.FinisherArrows[i])));
        }
    }
}
