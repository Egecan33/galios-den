using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// How hard Ultimate Galio is, on a small fixed sample. The late family
    /// (full manor, three heirlooms) plays floor 18 twice with the same seeds:
    /// once in a run where the First Keeper has fallen, so Ultimate Galio
    /// stands at the gate, and once in a run where it has not, so Galio does.
    /// The heroes and the floor are the same; only the boss differs.
    /// DESIGN ("Ultimate Gabalio" and "Balance targets") holds the target.
    /// </summary>
    public sealed class UltimateGalioBandTests
    {
        private const int Runs = 600;
        private const int Floor = 18;

        private static Gate _galio;
        private static Gate _ultimate;

        private static Gate Galio => _galio ?? (_galio = Play(PilotSkill.Human, Runs, false));

        private static Gate Ultimate => _ultimate ?? (_ultimate = Play(PilotSkill.Human, Runs, true));

        [Test]
        public void The_same_heroes_reach_either_boss()
        {
            Assert.That(Galio.Boss, Is.EqualTo("galio"));
            Assert.That(Ultimate.Boss, Is.EqualTo("ultimate-galio"));
            Assert.That(Ultimate.Met, Is.EqualTo(Galio.Met));
            Assert.That(Galio.Met, Is.GreaterThan(Runs / 2));
        }

        [Test]
        public void A_human_with_a_full_manor_beats_him_about_one_time_in_five()
        {
            TestContext.WriteLine($"human, full manor, floor {Floor}: beats Ultimate Galio {Ultimate.Rate:P0} of {Ultimate.Met} fights");
            Assert.That(Ultimate.Rate, Is.InRange(0.18, 0.45));
        }

        [Test]
        public void A_human_beats_him_clearly_less_often_than_Galio_on_the_same_floor()
        {
            TestContext.WriteLine($"human, full manor, floor {Floor}: beats Galio {Galio.Rate:P0}, Ultimate Galio {Ultimate.Rate:P0}");
            Assert.That(Ultimate.Won, Is.LessThanOrEqualTo(Galio.Won * 0.9));
        }

        [Test]
        public void A_perfect_pilot_beats_him()
        {
            var perfect = Play(PilotSkill.Perfect, 60, true);
            Assert.That(perfect.Boss, Is.EqualTo("ultimate-galio"));
            Assert.That(perfect.Met, Is.EqualTo(60));
            Assert.That(perfect.Rate, Is.GreaterThanOrEqualTo(0.95));
        }

        /// <summary>
        /// Prints the whole road instead: the late family from floor 10, through the
        /// First Keeper on 15, to floor 18. Of 60,000 runs about 1,500 get there,
        /// so it takes several minutes.
        /// </summary>
        [Test, Explicit("Prints the road from the First Keeper to Ultimate Galio; several minutes.")]
        public void Print_the_road_from_the_First_Keeper()
        {
            const int runs = 60000;
            foreach (bool ultimate in new[] { false, true })
            {
                int keeper = 0, met = 0, won = 0;
                for (int i = 0; i < runs; i++)
                {
                    var setup = new RunSetup(BalanceReport.LateKnight, (ulong)(1000 + i)) { StartFloor = BalanceReport.LateStartFloor };
                    // Marking him beaten keeps him asleep, so the same heroes meet Galio instead.
                    var played = RunSimulator.Simulate(setup, PilotSkill.Human, BotPolicy.Pushing(Floor), (ulong)(77 + i), true,
                        (run, duel) => { if (!ultimate) run.Stats.BossesDefeated.Add(BossId.UltimateGalio); });
                    if (!played.Beat(BossId.FirstKeeper)) continue;
                    keeper++;
                    var gate = played.Encounters.FirstOrDefault(e => e.IsBoss && e.Encounter.Floor == Floor);
                    if (gate == null) continue;
                    met++;
                    if (gate.Won) won++;
                }

                TestContext.WriteLine($"{(ultimate ? "Ultimate Galio" : "Galio")}: {keeper} of {runs} beat the First Keeper, {met} reached floor {Floor}'s boss, {won} beat it ({(met == 0 ? 0 : (double)won / met):P1})");
            }
        }

        /// <summary>Floor 18 played <paramref name="runs"/> times by the late family; den seed 1000 + i and pilot seed 77 + i, as in the balance report.</summary>
        private static Gate Play(PilotSkill skill, int runs, bool keeperFell)
        {
            var gate = new Gate();
            for (int i = 0; i < runs; i++)
            {
                var setup = new RunSetup(BalanceReport.LateKnight, (ulong)(1000 + i)) { StartFloor = Floor };
                var played = RunSimulator.Simulate(setup, skill, BotPolicy.Pushing(Floor), (ulong)(77 + i), true,
                    (run, duel) => { if (keeperFell) run.Stats.BossesDefeated.Add(BossId.FirstKeeper); });
                var boss = played.Encounters.FirstOrDefault(e => e.IsBoss);
                if (boss == null) continue;
                gate.Boss = boss.EnemyId;
                gate.Met++;
                if (boss.Won) gate.Won++;
            }

            return gate;
        }

        /// <summary>What happened at the floor's boss over a batch of runs.</summary>
        private sealed class Gate
        {
            public string Boss;
            public int Met;
            public int Won;

            public double Rate => Met == 0 ? 0 : (double)Won / Met;
        }
    }
}
