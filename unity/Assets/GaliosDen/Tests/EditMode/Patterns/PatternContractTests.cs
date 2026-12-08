using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Patterns
{
    /// <summary>
    /// What every combat challenge promises, checked on all of them: a
    /// flawless pilot always gets the best answer, doing nothing fails the way
    /// DESIGN says, and a seed replays the same timeline.
    /// </summary>
    public sealed class PatternContractTests
    {
        private const int Seeds = 200;

        private static IEnumerable<object> AllCases => ChallengeCase.All.Cast<object>();

        [TestCaseSource(nameof(AllCases))]
        public void Perfect_pilot_gets_the_best_verdict_every_time(object boxed)
        {
            var @case = (ChallengeCase)boxed;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var challenge = @case.Create(Contexts.Basic(), (ulong)seed);
                var verdicts = ChallengeRunner.Play(challenge, PilotSkill.Perfect, (ulong)seed);
                Assert.That(verdicts, Is.Not.Empty, $"{@case} seed {seed}");
                if (@case.Turn == CaseTurn.Stagger)
                {
                    var stagger = (Stagger)challenge;
                    Assert.That(stagger.FinisherLanded, $"{@case} seed {seed}: finisher");
                    Assert.That(stagger.Slashes, Is.EqualTo(stagger.MaxSlashes), $"{@case} seed {seed}: slashes");
                }
                else
                {
                    Assert.That(verdicts.Select(v => v.Judgement), Is.All.EqualTo(StrikeJudgement.Perfect), $"{@case} seed {seed}");
                }
            }
        }

        [TestCaseSource(nameof(AllCases))]
        public void Perfect_pilot_is_never_beaten_even_at_depth_forty(object boxed)
        {
            // DESIGN, fair difficulty: nothing is scheduled that the Perfect pilot cannot answer at depth 40.
            var @case = (ChallengeCase)boxed;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var challenge = @case.Create(Contexts.AtDepth(40), (ulong)seed);
                ChallengeRunner.Play(challenge, PilotSkill.Perfect, (ulong)seed);
                Assert.That(@case.Successes(challenge), Is.All.True, $"{@case} seed {seed}");
            }
        }

        [TestCase(PatternId.Strike, StrikeJudgement.Late, 1.0, 1)]
        [TestCase(PatternId.Heavy, StrikeJudgement.Late, 1.5, 1)]
        [TestCase(PatternId.Feint, StrikeJudgement.Late, 1.0, 1)]
        [TestCase(PatternId.Shadow, StrikeJudgement.Late, 1.0, 1)]
        [TestCase(PatternId.Twin, StrikeJudgement.Late, 1.0, 2)]
        [TestCase(PatternId.Charge, StrikeJudgement.Late, 1.3, 1)]
        [TestCase(PatternId.Sweep, StrikeJudgement.Late, 1.0, 1)]
        [TestCase(PatternId.Flurry, StrikeJudgement.Late, 1.0, 1)]
        [TestCase(PatternId.Grapple, StrikeJudgement.Late, 1.3, 1)]
        [TestCase(PatternId.Sigil, StrikeJudgement.Late, 1.2, 1)]
        [TestCase(PatternId.Chant, StrikeJudgement.Late, 1.0, 1)]
        [TestCase(PatternId.Bomb, StrikeJudgement.Late, 1.4, 1)]
        [TestCase(PatternId.WeakSpot, StrikeJudgement.Late, 0.0, 1)]
        public void Doing_nothing_fails_as_documented(PatternId id, StrikeJudgement judgement, double incoming, int count)
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var verdicts = ChallengeRunner.Idle(PatternFactory.Create(id, Contexts.AtDepth(seed % 12 + 1), new SeededRandom((ulong)seed)));
                Assert.That(verdicts.Count, Is.EqualTo(count));
                foreach (var verdict in verdicts)
                {
                    Assert.That(verdict.Judgement, Is.EqualTo(judgement));
                    Assert.That(verdict.IncomingScale, Is.EqualTo(incoming).Within(1e-9));
                    Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.None));
                    Assert.That(verdict.Landed, Is.False);
                }
            }
        }

        [TestCaseSource(nameof(AllCases))]
        public void Same_seed_replays_the_same_timeline(object boxed)
        {
            var @case = (ChallengeCase)boxed;
            for (int seed = 1; seed <= 25; seed++)
            {
                var context = Contexts.AtDepth(Contexts.DepthForSeed(seed));
                var a = @case.Create(context, (ulong)seed);
                var b = @case.Create(context, (ulong)seed);
                var planA = a.PlanSolution(PilotSkill.Human, new SeededRandom((ulong)seed * 7));
                var planB = b.PlanSolution(PilotSkill.Human, new SeededRandom((ulong)seed * 7));

                Assert.That(planB.Select(Describe), Is.EqualTo(planA.Select(Describe)), $"{@case} seed {seed}: plan");
                ChallengeRunner.Run(a, planA);
                ChallengeRunner.Run(b, planB);
                Assert.That(b.Verdicts.Select(Describe), Is.EqualTo(a.Verdicts.Select(Describe)), $"{@case} seed {seed}: verdicts");
                Assert.That(b.Elapsed, Is.EqualTo(a.Elapsed), $"{@case} seed {seed}: end");
            }
        }

        [TestCaseSource(nameof(AllCases))]
        public void Plans_are_in_time_order_and_never_before_the_start(object boxed)
        {
            var @case = (ChallengeCase)boxed;
            foreach (var skill in new[] { PilotSkill.Perfect, PilotSkill.Human, PilotSkill.Novice })
            {
                for (int seed = 1; seed <= 50; seed++)
                {
                    var plan = @case.Create(Contexts.AtDepth(Contexts.DepthForSeed(seed)), (ulong)seed).PlanSolution(skill, new SeededRandom((ulong)seed));
                    Assert.That(plan.Select(a => a.At), Is.Ordered, $"{@case} seed {seed}");
                    Assert.That(plan.All(a => a.At >= 0), $"{@case} seed {seed}");
                }
            }
        }

        [TestCaseSource(nameof(AllCases))]
        public void Every_challenge_says_what_it_wants(object boxed)
        {
            var challenge = ((ChallengeCase)boxed).Create(Contexts.Basic(), 1);
            Assert.That(challenge.Verb, Is.Not.Empty);
            Assert.That(challenge.Duration, Is.GreaterThan(0));
        }

        [Test]
        public void Catalog_covers_every_pattern_with_a_verb_that_matches_the_challenge()
        {
            var ids = System.Enum.GetValues(typeof(PatternId)).Cast<PatternId>().ToList();
            Assert.That(PatternCatalog.All.Select(i => i.Id), Is.EqualTo(ids));
            foreach (var id in ids)
            {
                var info = PatternCatalog.Info(id);
                Assert.That(info.Name, Is.Not.Empty);
                Assert.That(info.IconKey, Does.StartWith("pattern."));
                Assert.That(info.HowTo, Does.EndWith("."), id.ToString());
                Assert.That(info.HowTo.TrimEnd('.'), Does.Not.Contain(". "), $"{id}: one sentence");
                Assert.That(PatternFactory.Create(id, Contexts.Basic(), new SeededRandom(1)).Verb, Does.StartWith(info.Verb));
            }

            Assert.That(PatternCatalog.All.Select(i => i.Name).Distinct().Count(), Is.EqualTo(ids.Count));
            Assert.That(PatternCatalog.Info(PatternId.WeakSpot).IsHeroTurn, Is.True);
            Assert.That(PatternCatalog.All.Count(i => i.IsHeroTurn), Is.EqualTo(1));
        }

        [TestCase(PatternId.Heavy, false, true)]
        [TestCase(PatternId.Charge, true, false)]
        [TestCase(PatternId.Sweep, false, true)]
        [TestCase(PatternId.Volley, false, true)]
        [TestCase(PatternId.Bomb, true, false)]
        [TestCase(PatternId.Strike, true, true)]
        public void Catalog_matches_how_each_attack_is_answered(PatternId id, bool parry, bool dodge)
        {
            Assert.That(PatternCatalog.Info(id).CanParry, Is.EqualTo(parry));
            Assert.That(PatternCatalog.Info(id).CanDodge, Is.EqualTo(dodge));
        }

        [TestCaseSource(nameof(AllCases))]
        public void A_pilot_answers_only_the_way_the_attack_allows(object boxed)
        {
            var @case = (ChallengeCase)boxed;
            if (@case.Turn != CaseTurn.Defense) Assert.Pass("Hero turn: every verdict is Defense.None.");
            var info = PatternCatalog.Info((PatternId)System.Enum.Parse(typeof(PatternId), @case.Name));
            foreach (var preference in new[] { DefenseKind.Parry, DefenseKind.Dodge })
            {
                for (int seed = 1; seed <= 100; seed++)
                {
                    var challenge = @case.Create(Contexts.AtDepth(Contexts.DepthForSeed(seed)), (ulong)seed);
                    var verdicts = ChallengeRunner.Play(challenge, PilotSkill.Human.Preferring(preference), (ulong)seed);
                    foreach (var v in verdicts)
                    {
                        Assert.That(v.Landed, Is.EqualTo(v.Defense != DefenseKind.None), $"{@case}: only answers land");
                        if (v.Defense == DefenseKind.Parry) Assert.That(info.CanParry, $"{@case} was parried");
                        if (v.Defense == DefenseKind.Dodge) Assert.That(info.CanDodge, $"{@case} was dodged");
                        if (v.Landed && v.Defense == DefenseKind.Parry) Assert.That(v.IncomingScale, Is.Zero);
                    }
                }
            }
        }

        private static string Describe(ScheduledAction a) => $"{a.At:R} {a.Action}";

        private static string Describe(ChallengeVerdict v) =>
            $"{v.Judgement} {v.Defense} in {v.IncomingScale:R} out {v.OutgoingScale:R} score {v.Score:R} hits {v.Hits}";
    }
}
