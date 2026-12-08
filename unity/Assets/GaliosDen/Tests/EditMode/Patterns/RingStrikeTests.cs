using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Patterns
{
    /// <summary>Strike, Heavy Slam, Feint, Shadow Strike and Twin Strike: parries, dodges, fading rings and decoys.</summary>
    public sealed class RingStrikeTests
    {
        private const int Seeds = 400;

        private static RingStrike Ring(PatternId id, TimingProfile timing = null, ulong seed = 1) =>
            (RingStrike)PatternFactory.Create(id, Contexts.Basic(timing), new SeededRandom(seed));

        /// <summary>The first Paranoid strike, over the seeds, whose decoy matches <paramref name="wanted"/>.</summary>
        private static RingStrike ParanoidStrike(System.Func<RingStrike, bool> wanted)
        {
            var paranoid = Contexts.Profile(t => t.DecoyChance = 1);
            for (ulong seed = 1; seed <= 200; seed++)
            {
                var ring = Ring(PatternId.Strike, paranoid, seed);
                if (wanted(ring)) return ring;
            }

            Assert.Fail("No seed rolled such a decoy.");
            return null;
        }

        private static ChallengeVerdict Only(Challenge challenge)
        {
            Assert.That(challenge.IsDone, "the attack should be over");
            Assert.That(challenge.Verdicts.Count, Is.EqualTo(1));
            return challenge.Verdicts[0];
        }

        [Test]
        public void A_tap_on_the_impact_is_a_perfect_parry()
        {
            var ring = Ring(PatternId.Strike);
            ChallengeRunner.Tap(ring, ring.ImpactTime);
            var verdict = Only(ring);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.Parry));
            Assert.That(verdict.IncomingScale, Is.Zero);
        }

        [Test]
        public void A_tap_inside_the_good_window_is_a_good_parry()
        {
            var ring = Ring(PatternId.Strike);
            ChallengeRunner.Tap(ring, ring.ImpactTime - (Balance.PerfectWindow + Balance.GoodEarlyWindow) / 2);
            var verdict = Only(ring);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.Parry));
        }

        [Test]
        public void A_tap_before_the_window_is_a_whiff_that_gets_hit()
        {
            var ring = Ring(PatternId.Strike);
            ChallengeRunner.Tap(ring, ring.ImpactTime - Balance.GoodEarlyWindow - 0.05);
            var verdict = Only(ring);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.None));
            Assert.That(verdict.IncomingScale, Is.EqualTo(1));
        }

        [Test]
        public void A_tap_is_judged_when_the_finger_went_down_even_if_it_stays_down()
        {
            var ring = Ring(PatternId.Strike);
            ChallengeRunner.At(ring, ring.ImpactTime, PlayerAction.Press(0, -0.3));
            ChallengeRunner.Finish(ring);
            Assert.That(Only(ring).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(ring).Defense, Is.EqualTo(DefenseKind.Parry));
        }

        [TestCase(SwipeDirection.Left)]
        [TestCase(SwipeDirection.Right)]
        [TestCase(SwipeDirection.Up)]
        [TestCase(SwipeDirection.Down)]
        public void A_swipe_any_way_dodges_with_the_wider_window(SwipeDirection direction)
        {
            var ring = Ring(PatternId.Strike);
            // Too early for a parry, still inside the dodge window.
            double at = ring.ImpactTime - (Balance.GoodEarlyWindow + PatternTuning.DodgeEarlySeconds) / 2;
            ChallengeRunner.Swipe(ring, at, direction);
            var verdict = Only(ring);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.Dodge));
            Assert.That(verdict.IncomingScale, Is.Zero);
        }

        [Test]
        public void A_swipe_on_the_impact_is_a_perfect_dodge()
        {
            var ring = Ring(PatternId.Strike);
            ChallengeRunner.Swipe(ring, ring.ImpactTime, SwipeDirection.Up);
            Assert.That(Only(ring).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(Only(ring).Defense, Is.EqualTo(DefenseKind.Dodge));
        }

        [Test]
        public void A_heavy_slam_cannot_be_parried_a_tap_takes_the_heavy_hit()
        {
            var ring = Ring(PatternId.Heavy);
            Assert.That(ring.CanParry, Is.False);
            ChallengeRunner.Tap(ring, ring.ImpactTime);
            var verdict = Only(ring);
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(verdict.IncomingScale, Is.EqualTo(1.5));
        }

        [Test]
        public void A_heavy_slam_is_dodged_with_a_swipe()
        {
            var ring = Ring(PatternId.Heavy);
            ChallengeRunner.Swipe(ring, ring.ImpactTime, SwipeDirection.Left);
            Assert.That(Only(ring).Defense, Is.EqualTo(DefenseKind.Dodge));
            Assert.That(Only(ring).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void Touching_the_feints_first_ring_is_a_whiff()
        {
            var ring = Ring(PatternId.Feint);
            Assert.That(ring.IsFakeRing, Is.True);
            ChallengeRunner.Tap(ring, ring.FeintBreakAt.Value * 0.8);
            Assert.That(Only(ring).Judgement, Is.EqualTo(StrikeJudgement.Whiff));
        }

        [Test]
        public void After_the_feint_breaks_the_quick_real_ring_is_parried()
        {
            var ring = Ring(PatternId.Feint);
            double breakAt = ring.FeintBreakAt.Value;
            Assert.That(breakAt, Is.EqualTo(1.2 * Balance.FeintBreakFraction).Within(1e-9));
            ChallengeRunner.AdvanceTo(ring, breakAt + ChallengeRunner.Step);
            Assert.That(ring.IsFakeRing, Is.False);
            Assert.That(ring.RingStartedAt, Is.EqualTo(breakAt).Within(1e-9));
            Assert.That(ring.RingWindup, Is.EqualTo(1.2 * Balance.QuickFollowUpScale).Within(1e-9));
            ChallengeRunner.Tap(ring, ring.ImpactTime);
            Assert.That(Only(ring).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void Twin_strike_ends_in_two_verdicts_with_a_gap_between_the_rings()
        {
            var ring = Ring(PatternId.Twin);
            Assert.That(ring.StrikeCount, Is.EqualTo(2));
            ChallengeRunner.Tap(ring, ring.ImpactTime);
            Assert.That(ring.Verdicts.Count, Is.EqualTo(1));
            Assert.That(ring.RingIndex, Is.EqualTo(1));
            Assert.That(ring.IsBetweenRings, Is.True);

            // Input in the gap is ignored.
            ring.Handle(PlayerAction.Press(0, -0.3));
            ring.Handle(PlayerAction.Release(0, -0.3));
            Assert.That(ring.Verdicts.Count, Is.EqualTo(1));

            Assert.That(ring.RingWindup, Is.EqualTo(1.2 * 0.65).Within(1e-9));
            ChallengeRunner.Swipe(ring, ring.ImpactTime, SwipeDirection.Right);
            Assert.That(ring.IsDone, Is.True);
            Assert.That(ring.Verdicts.Select(v => v.Defense), Is.EqualTo(new[] { DefenseKind.Parry, DefenseKind.Dodge }));
            Assert.That(ring.Verdicts.Select(v => v.Judgement), Is.All.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void The_ring_reports_its_progress_for_the_view()
        {
            var ring = Ring(PatternId.Strike);
            Assert.That(ring.RingProgress, Is.Zero);
            ChallengeRunner.AdvanceTo(ring, ring.ImpactTime / 2);
            Assert.That(ring.RingProgress, Is.EqualTo(0.5).Within(1e-9));
            ChallengeRunner.AdvanceTo(ring, ring.ImpactTime);
            Assert.That(ring.RingProgress, Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void A_shadow_strike_hides_its_ring_halfway_but_keeps_its_windows()
        {
            var ring = Ring(PatternId.Shadow);
            Assert.That(ring.HidesAfter, Is.EqualTo(1.2 * Balance.HiddenRingFraction).Within(1e-9));
            ChallengeRunner.AdvanceTo(ring, ring.HidesAfter.Value - 0.05);
            Assert.That(ring.IsRingHidden, Is.False);
            ChallengeRunner.AdvanceTo(ring, ring.HidesAfter.Value + 0.05);
            Assert.That(ring.IsRingHidden, Is.True);
            ChallengeRunner.Tap(ring, ring.ImpactTime);
            Assert.That(Only(ring).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void Night_blind_fades_every_ring_and_ghost_touched_fades_none()
        {
            Assert.That(Ring(PatternId.Strike).HidesAfter, Is.Null);
            Assert.That(Ring(PatternId.Strike, Contexts.Profile(t => t.AlwaysFadeRings = true)).HidesAfter, Is.Not.Null);

            var ghost = Contexts.Profile(t =>
            {
                t.NeverFadeRings = true;
                t.AlwaysFadeRings = true;
            });
            foreach (var id in new[] { PatternId.Strike, PatternId.Shadow, PatternId.Feint, PatternId.Twin, PatternId.Heavy })
            {
                var ring = Ring(id, ghost);
                Assert.That(ring.HidesAfter, Is.Null, id.ToString());
                ChallengeRunner.AdvanceTo(ring, 0.95);
                Assert.That(ring.IsRingHidden, Is.False, id.ToString());
            }
        }

        [Test]
        public void Window_scales_widen_the_windows_and_perfect_never_outgrows_good()
        {
            var wide = Ring(PatternId.Strike, Contexts.Profile(t =>
            {
                t.PerfectScale = 2;
                t.GoodScale = 1.5;
                t.DodgeScale = 2;
            }));
            Assert.That(wide.ParryWindows.PerfectEarly, Is.EqualTo(Balance.PerfectWindow * 2).Within(1e-9));
            Assert.That(wide.ParryWindows.GoodEarly, Is.EqualTo(Balance.GoodEarlyWindow * 1.5).Within(1e-9));
            Assert.That(wide.DodgeWindows.GoodEarly, Is.EqualTo(PatternTuning.DodgeEarlySeconds * 2).Within(1e-9));

            var clamped = Ring(PatternId.Strike, Contexts.Profile(t => t.PerfectScale = 10));
            Assert.That(clamped.ParryWindows.PerfectEarly, Is.EqualTo(clamped.ParryWindows.GoodEarly));
            Assert.That(clamped.ParryWindows.PerfectLate, Is.EqualTo(clamped.ParryWindows.GoodLate));

            // A tap that is only Good by default is Perfect with twice the window.
            double at = Ring(PatternId.Strike).ImpactTime - Balance.PerfectWindow * 1.5;
            var normal = Ring(PatternId.Strike);
            ChallengeRunner.Tap(normal, at);
            ChallengeRunner.Tap(wide, at);
            Assert.That(Only(normal).Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(Only(wide).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void A_wider_dodge_window_saves_an_early_swipe()
        {
            double at = Ring(PatternId.Strike).ImpactTime - PatternTuning.DodgeEarlySeconds * 1.5;
            var normal = Ring(PatternId.Strike);
            var nimble = Ring(PatternId.Strike, Contexts.Profile(t => t.DodgeScale = 2));
            ChallengeRunner.Swipe(normal, at, SwipeDirection.Left);
            ChallengeRunner.Swipe(nimble, at, SwipeDirection.Left);
            Assert.That(Only(normal).Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(Only(nimble).Defense, Is.EqualTo(DefenseKind.Dodge));
        }

        [Test]
        public void No_decoys_unless_the_hero_is_paranoid()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                Assert.That(Ring(PatternId.Strike, seed: (ulong)seed).HasDecoy, Is.False);
                Assert.That(Ring(PatternId.Strike, seed: (ulong)seed).DecoyProgress, Is.Zero);
            }
        }

        [TestCase(PatternId.Strike)]
        [TestCase(PatternId.Heavy)]
        [TestCase(PatternId.Shadow)]
        [TestCase(PatternId.Twin)]
        [TestCase(PatternId.Feint)]
        public void A_decoy_appears_in_the_first_half_of_the_real_windup_and_closes_before_it(PatternId id)
        {
            var paranoid = Contexts.Profile(t => t.DecoyChance = 1);
            for (int seed = 1; seed <= 50; seed++)
            {
                var ring = Ring(id, paranoid, (ulong)seed);
                Assert.That(ring.HasDecoy, Is.True);
                double realStart = ring.FeintBreakAt ?? 0;
                double realWindup = id == PatternId.Feint ? 1.2 * Balance.QuickFollowUpScale : 1.2;
                double realImpact = realStart + realWindup;
                Assert.That(ring.DecoyAppearsAt.Value, Is.InRange(realStart, realStart + realWindup / 2));
                Assert.That(ring.DecoyImpactTime.Value, Is.GreaterThan(ring.DecoyAppearsAt.Value));
                Assert.That(ring.DecoyImpactTime.Value, Is.LessThan(realImpact));

                // Shrinking at the wrong pace: it closes faster than the real ring over the same stretch.
                double decoyRate = 1 / (ring.DecoyImpactTime.Value - ring.DecoyAppearsAt.Value);
                double realRate = 1 / (realImpact - ring.DecoyAppearsAt.Value);
                Assert.That(decoyRate, Is.GreaterThan(realRate));
            }
        }

        [Test]
        public void The_decoy_reports_its_progress_and_pressing_as_it_closes_is_a_whiff()
        {
            var ring = ParanoidStrike(r => r.DecoyImpactTime.Value < r.ImpactTime - r.ParryWindows.GoodEarly);
            double appears = ring.DecoyAppearsAt.Value;
            double closes = ring.DecoyImpactTime.Value;
            ChallengeRunner.AdvanceTo(ring, (appears + closes) / 2);
            Assert.That(ring.IsDecoyClosingAt(ring.Elapsed), Is.True);
            Assert.That(ring.DecoyProgress, Is.EqualTo(0.5).Within(0.02));

            ChallengeRunner.Tap(ring, closes);
            Assert.That(Only(ring).Judgement, Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(Only(ring).IncomingScale, Is.EqualTo(1));
        }

        [Test]
        public void A_press_as_the_decoy_closes_inside_the_real_window_still_parries()
        {
            var ring = ParanoidStrike(r => r.DecoyImpactTime.Value > r.ImpactTime - r.ParryWindows.GoodEarly + 0.01);
            ChallengeRunner.Tap(ring, ring.DecoyImpactTime.Value);
            Assert.That(Only(ring).Defense, Is.EqualTo(DefenseKind.Parry));
            Assert.That(Only(ring).Landed, Is.True);
        }

        [Test]
        public void A_paranoid_hero_who_ignores_the_decoy_parries_the_real_ring()
        {
            var ring = Ring(PatternId.Strike, Contexts.Profile(t => t.DecoyChance = 1), 3);
            ChallengeRunner.AdvanceTo(ring, ring.DecoyImpactTime.Value + 0.01);
            Assert.That(ring.DecoyProgress, Is.EqualTo(1));
            ChallengeRunner.Tap(ring, ring.ImpactTime);
            Assert.That(Only(ring).Judgement, Is.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void A_human_ignores_decoys_most_of_the_time_and_a_novice_bites_more()
        {
            var paranoid = Contexts.Profile(t => t.DecoyChance = 1);
            // With a decoy on screen, a pilot's only slip is biting it, so its whiffs are
            // its bites plus the odd answer that was simply too early.
            int humanBites = 0;
            int noviceBites = 0;
            int humanLanded = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var context = Contexts.AtDepth(Contexts.DepthForSeed(seed), paranoid);
                var human = PatternFactory.Create(PatternId.Strike, context, new SeededRandom((ulong)seed));
                var novice = PatternFactory.Create(PatternId.Strike, context, new SeededRandom((ulong)seed));
                var humanVerdict = ChallengeRunner.Play(human, PilotSkill.Human, (ulong)seed).Single();
                var noviceVerdict = ChallengeRunner.Play(novice, PilotSkill.Novice, (ulong)seed).Single();
                if (humanVerdict.Judgement == StrikeJudgement.Whiff) humanBites++;
                if (noviceVerdict.Judgement == StrikeJudgement.Whiff) noviceBites++;
                if (humanVerdict.Landed) humanLanded++;
            }

            double humanRate = humanBites / (double)Seeds;
            Assert.That(humanRate, Is.InRange(0.01, PilotSkill.Human.MistakeChance * 2), "human bites about as often as it slips");
            Assert.That(noviceBites, Is.GreaterThan(humanBites));
            Assert.That(humanLanded / (double)Seeds, Is.GreaterThan(0.7));
        }

        [Test]
        public void The_perfect_pilot_never_bites_a_decoy()
        {
            var paranoid = Contexts.Profile(t => t.DecoyChance = 1);
            foreach (var id in new[] { PatternId.Strike, PatternId.Feint, PatternId.Twin, PatternId.Shadow, PatternId.Heavy })
            {
                for (int seed = 1; seed <= 100; seed++)
                {
                    var ring = Ring(id, paranoid, (ulong)seed);
                    var verdicts = ChallengeRunner.Play(ring, PilotSkill.Perfect, (ulong)seed);
                    Assert.That(verdicts.Select(v => v.Judgement), Is.All.EqualTo(StrikeJudgement.Perfect), $"{id} seed {seed}");
                }
            }
        }

        [Test]
        public void A_pilot_that_prefers_dodging_swipes_and_one_that_prefers_parrying_taps()
        {
            var ring = Ring(PatternId.Strike);
            Assert.That(ChallengeRunner.Play(ring, PilotSkill.Perfect.Preferring(DefenseKind.Dodge), 1).Single().Defense, Is.EqualTo(DefenseKind.Dodge));
            ring = Ring(PatternId.Strike);
            Assert.That(ChallengeRunner.Play(ring, PilotSkill.Perfect, 1).Single().Defense, Is.EqualTo(DefenseKind.Parry));
        }
    }
}
