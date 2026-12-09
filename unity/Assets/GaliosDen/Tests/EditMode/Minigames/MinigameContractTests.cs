using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Tests.Patterns;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Minigames
{
    /// <summary>Minigames as a run builds them: the floor sets the tempo the way depth does for patterns.</summary>
    internal static class Games
    {
        public static MinigameContext AtFloor(int floor, TimingProfile timing = null) =>
            new MinigameContext(floor, Contexts.Speed(floor), timing ?? TimingProfile.Default);

        public static Challenge Create(MinigameId id, int floor, ulong seed, TimingProfile timing = null) =>
            MinigameFactory.Create(id, AtFloor(floor, timing), new SeededRandom(seed));

        public static IEnumerable<MinigameId> All => Enum.GetValues(typeof(MinigameId)).Cast<MinigameId>();
    }

    /// <summary>
    /// What every minigame promises: one verdict, always; a flawless pilot
    /// clears it Perfect; doing nothing fails; a seed replays the same game.
    /// </summary>
    public sealed class MinigameContractTests
    {
        private const int Seeds = 200;

        private static IEnumerable<MinigameId> AllGames => Games.All;

        [TestCaseSource(nameof(AllGames))]
        public void Perfect_pilot_clears_every_game_perfectly(MinigameId id)
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var game = Games.Create(id, Contexts.DepthForSeed(seed), (ulong)seed);
                var verdict = ChallengeRunner.Play(game, PilotSkill.Perfect, (ulong)seed).Single();
                Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Perfect), $"{id} seed {seed}");
                Assert.That(verdict.IncomingScale, Is.Zero, $"{id} seed {seed}");
            }
        }

        [TestCaseSource(nameof(AllGames))]
        public void Perfect_pilot_is_never_beaten_even_on_floor_forty(MinigameId id)
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var game = Games.Create(id, 40, (ulong)seed);
                Assert.That(ChallengeRunner.Play(game, PilotSkill.Perfect, (ulong)seed).Single().Landed, $"{id} seed {seed}");
            }
        }

        [TestCase(MinigameId.Lockpick)]
        [TestCase(MinigameId.RuneDoor)]
        [TestCase(MinigameId.Brew)]
        [TestCase(MinigameId.RatChase)]
        [TestCase(MinigameId.Temper)]
        [TestCase(MinigameId.SkullCups)]
        [TestCase(MinigameId.ChainHaul)]
        [TestCase(MinigameId.DartHall)]
        public void Doing_nothing_fails_late_and_wins_nothing(MinigameId id)
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var verdict = ChallengeRunner.Idle(Games.Create(id, Contexts.DepthForSeed(seed), (ulong)seed)).Single();
                Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Late));
                Assert.That(verdict.IncomingScale, Is.EqualTo(1));
                Assert.That(verdict.Score, Is.Zero);
            }
        }

        [TestCaseSource(nameof(AllGames))]
        public void Every_game_ends_in_exactly_one_verdict(MinigameId id)
        {
            foreach (var skill in new[] { PilotSkill.Human, PilotSkill.Novice })
            {
                for (int seed = 1; seed <= 100; seed++)
                {
                    var game = Games.Create(id, Contexts.DepthForSeed(seed), (ulong)seed);
                    var verdicts = ChallengeRunner.Play(game, skill, (ulong)seed);
                    Assert.That(verdicts.Count, Is.EqualTo(1), $"{id} seed {seed}");
                    Assert.That(verdicts[0].Defense, Is.EqualTo(DefenseKind.None));
                    Assert.That(verdicts[0].Score, Is.InRange(0, 1));
                    Assert.That(verdicts[0].IncomingScale, Is.EqualTo(verdicts[0].Landed ? 0 : 1));
                }
            }
        }

        [TestCaseSource(nameof(AllGames))]
        public void Same_seed_replays_the_same_game(MinigameId id)
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                int floor = Contexts.DepthForSeed(seed);
                var a = Games.Create(id, floor, (ulong)seed);
                var b = Games.Create(id, floor, (ulong)seed);
                var planA = a.PlanSolution(PilotSkill.Human, new SeededRandom((ulong)seed * 7));
                var planB = b.PlanSolution(PilotSkill.Human, new SeededRandom((ulong)seed * 7));
                Assert.That(planB.Select(Describe), Is.EqualTo(planA.Select(Describe)), $"{id} seed {seed}: plan");
                var verdictA = ChallengeRunner.Run(a, planA).Single();
                var verdictB = ChallengeRunner.Run(b, planB).Single();
                Assert.That(Describe(verdictB), Is.EqualTo(Describe(verdictA)), $"{id} seed {seed}: verdict");
                Assert.That(b.Elapsed, Is.EqualTo(a.Elapsed));
            }
        }

        [TestCaseSource(nameof(AllGames))]
        public void Plans_are_in_time_order_and_never_before_the_start(MinigameId id)
        {
            foreach (var skill in new[] { PilotSkill.Perfect, PilotSkill.Human, PilotSkill.Novice })
            {
                for (int seed = 1; seed <= 50; seed++)
                {
                    var plan = Games.Create(id, Contexts.DepthForSeed(seed), (ulong)seed).PlanSolution(skill, new SeededRandom((ulong)seed));
                    Assert.That(plan.Select(a => a.At), Is.Ordered, $"{id} seed {seed}");
                    Assert.That(plan.All(a => a.At >= 0), $"{id} seed {seed}");
                }
            }
        }

        [Test]
        public void Catalog_describes_every_game_with_the_room_the_rule_and_the_reward()
        {
            var ids = Games.All.ToList();
            Assert.That(MinigameCatalog.All.Select(i => i.Id), Is.EqualTo(ids));
            foreach (var id in ids)
            {
                var info = MinigameCatalog.Info(id);
                Assert.That(info.RoomName, Is.Not.Empty);
                Assert.That(info.GameName, Is.Not.Empty);
                Assert.That(info.IconKey, Does.StartWith("minigame."));
                Assert.That(info.RuleLine, Does.EndWith("."), id.ToString());
                Assert.That(info.RuleLine.TrimEnd('.'), Does.Not.Contain(". "), $"{id}: one sentence");
                Assert.That(info.RewardText, Does.Contain("Perfect:").And.Contain("Good:").And.Contain("Fail:"), id.ToString());

                var game = MinigameFactory.Create(id, MinigameContext.Basic(), new SeededRandom(1));
                Assert.That(game.Verb, Is.EqualTo(info.Verb));
                Assert.That(game.Duration, Is.GreaterThan(0));
            }

            Assert.That(MinigameCatalog.All.Select(i => i.RoomName).Distinct().Count(), Is.EqualTo(ids.Count));
        }

        private static string Describe(ScheduledAction a) => $"{a.At:R} {a.Action}";

        private static string Describe(ChallengeVerdict v) =>
            $"{v.Judgement} in {v.IncomingScale:R} out {v.OutgoingScale:R} score {v.Score:R} hits {v.Hits}";
    }

    /// <summary>
    /// The minigames have skill in them too: over floors 1 to 12 a Human
    /// clears each 70 to 97% of the time (Perfect or Good), a Novice clearly less.
    /// </summary>
    public sealed class MinigameStatisticsTests
    {
        private const int Seeds = 400;
        private const double HumanFloor = 0.70;
        private const double HumanCeiling = 0.97;
        private const double NoviceGap = 0.05;

        private static IEnumerable<MinigameId> AllGames => Games.All;

        [TestCaseSource(nameof(AllGames))]
        public void Human_clears_most_but_not_all_and_the_novice_clearly_fewer(MinigameId id)
        {
            double human = ClearRate(id, PilotSkill.Human, out double humanPerfect);
            double novice = ClearRate(id, PilotSkill.Novice, out double novicePerfect);
            TestContext.WriteLine($"RATE {id,-18} human {human:P1}  novice {novice:P1}  human perfect {humanPerfect:P1}  novice perfect {novicePerfect:P1}");

            Assert.That(human, Is.InRange(HumanFloor, HumanCeiling));
            Assert.That(novice, Is.LessThanOrEqualTo(human - NoviceGap));
        }

        private static double ClearRate(MinigameId id, PilotSkill skill, out double perfectRate)
        {
            int cleared = 0;
            int perfect = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var game = Games.Create(id, Contexts.DepthForSeed(seed), (ulong)seed);
                var verdict = ChallengeRunner.Play(game, skill, (ulong)(seed + 10_000)).Single();
                if (verdict.Landed) cleared++;
                if (verdict.Judgement == StrikeJudgement.Perfect) perfect++;
            }

            perfectRate = perfect / (double)Seeds;
            return cleared / (double)Seeds;
        }
    }
}
