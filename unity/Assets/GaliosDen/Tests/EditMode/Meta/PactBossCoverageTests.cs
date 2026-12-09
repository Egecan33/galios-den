using System;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// Every boss, the secret Ultimate Gabalio included, meets every Pact condition at every rank. The bosses are read
    /// from the enum, so a boss added later is covered without touching this file.
    /// </summary>
    public sealed class PactBossCoverageTests
    {
        private static BossId[] EveryBoss => (BossId[])Enum.GetValues(typeof(BossId));

        [Test]
        public void Every_boss_takes_every_pact_condition_at_every_rank()
        {
            var problems = new System.Collections.Generic.List<string>();
            foreach (var boss in EveryBoss)
            {
                foreach (var condition in PactCatalog.All)
                {
                    for (int rank = 1; rank <= condition.MaxRank; rank++)
                    {
                        var pact = new Pact().With(condition.Id, rank);
                        int wardens = PactRules.WardensRank(pact);
                        var encounter = new Encounter(18, 5, 18, new Boss(EnemyCatalog.BossDefinition(boss), 18, 18, 0), 5);
                        try
                        {
                            encounter.UseBossMoves(boss, 18, 1, false, wardens);
                        }
                        catch (Exception e)
                        {
                            problems.Add($"{boss} under {condition.Id} {rank}: {e.GetType().Name}");
                            continue;
                        }

                        if (wardens >= 1 && !encounter.WardenMove.HasValue) problems.Add($"{boss} under {condition.Id} {rank}: no learned move");
                    }
                }
            }

            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void Wardens_Wrath_teaches_every_boss_a_move_of_its_own_it_never_used()
        {
            var moves = EveryBoss.Select(PactRules.WardenMove).ToList();
            Assert.That(moves.Distinct().Count(), Is.EqualTo(EveryBoss.Length), "each boss learns a different move");
            foreach (var boss in EveryBoss)
                Assert.That(BossCatalog.Get(boss).AllMoves, Does.Not.Contain(PactRules.WardenMove(boss)), boss + " already used its learned move");
        }

        /// <summary>
        /// A maxed house with Wardens' Wrath sworn at its top rank plays on past the secret boss on floor 18. Before the
        /// fix the learned move of Ultimate Gabalio threw, and every such descent crashed on floor 18.
        /// </summary>
        [Test]
        public void A_pacted_descent_plays_past_Ultimate_Gabalio_on_floor_18()
        {
            var pact = new Pact().With(PactConditionId.WardensWrath, PactCatalog.Get(PactConditionId.WardensWrath).MaxRank);
            var batch = DepthReport.Descents(DepthReport.Maxed(pact), PilotSkill.Perfect, 6, false, BotPolicy.Pushing(20));

            Assert.That(batch.Rate(r => r.Beat(BossId.UltimateGalio)), Is.GreaterThan(0), "a perfect pilot meets and beats Ultimate Gabalio under the pact");
            Assert.That(batch.Runs.Max(r => r.DeepestCleared), Is.GreaterThan(18), "the descent goes on past floor 18");
        }
    }
}
