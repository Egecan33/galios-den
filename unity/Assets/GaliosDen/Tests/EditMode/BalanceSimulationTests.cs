using System.Linq;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// Scripted players prove the game has skill in it: doing nothing or
    /// mashing must lose, timing well must win (see docs/GAME_RULES.md).
    /// </summary>
    public sealed class BalanceSimulationTests
    {
        private const int Seeds = 200;

        private static RunResult[] PlayMany(System.Func<ulong, IPilot> pilot, System.Func<IRunPolicy> policy) =>
            Enumerable.Range(1, Seeds)
                .Select(i => RunSimulator.Play((ulong)i, pilot((ulong)i), policy()))
                .ToArray();

        [Test]
        public void Idle_player_always_falls_on_the_first_floor()
        {
            var results = PlayMany(_ => new IdlePilot(), () => new SensiblePolicy());
            Assert.That(results.All(r => r.Outcome == RunOutcome.Fallen && r.Floor == 1));
        }

        [Test]
        public void Masher_never_gets_past_the_first_floor()
        {
            var results = PlayMany(_ => new MasherPilot(), () => new SensiblePolicy());
            Assert.That(results.All(r => r.Outcome == RunOutcome.Fallen && r.Floor == 1));
        }

        [Test]
        public void Frame_perfect_player_beats_galio_every_time()
        {
            var results = PlayMany(_ => TimingPilot.Perfect(), () => new SensiblePolicy(targetFloor: 3));
            Assert.That(results.All(r => r.Outcome == RunOutcome.Escaped && r.BossesDefeated == 1));
        }

        [Test]
        public void Human_like_player_usually_clears_the_first_floor()
        {
            var results = PlayMany(TimingPilot.Human, () => new SensiblePolicy(targetFloor: 3));
            double clearedFloorOne = results.Count(r => r.Floor >= 2 || r.Outcome == RunOutcome.Escaped) / (double)Seeds;
            double beatGalio = results.Count(r => r.BossesDefeated > 0) / (double)Seeds;
            TestContext.WriteLine($"human: cleared floor 1 {clearedFloorOne:P0}, beat Galio {beatGalio:P0}");

            Assert.That(clearedFloorOne, Is.GreaterThan(0.6));
            Assert.That(beatGalio, Is.GreaterThan(0.15));
        }

        [Test]
        public void Greedy_descent_always_ends_in_a_fall_so_escaping_is_a_real_choice()
        {
            var results = PlayMany(TimingPilot.Human, () => new GreedyPolicy());
            var floors = results.Select(r => r.Floor).OrderBy(f => f).ToArray();
            int median = floors[floors.Length / 2];
            TestContext.WriteLine($"greedy human: median floor {median}, deepest {floors.Last()}");

            Assert.That(results.All(r => r.Outcome == RunOutcome.Fallen));
            Assert.That(median, Is.InRange(2, 15));
        }

        [Test]
        public void Same_seed_and_pilot_replay_the_same_run()
        {
            var a = RunSimulator.Play(77, TimingPilot.Human(5), new SensiblePolicy());
            var b = RunSimulator.Play(77, TimingPilot.Human(5), new SensiblePolicy());
            Assert.That(
                (a.Outcome, a.GoldBanked, a.GoldLost, a.Floor, a.Depth, a.Kills),
                Is.EqualTo((b.Outcome, b.GoldBanked, b.GoldLost, b.Floor, b.Depth, b.Kills)));
        }
    }
}
