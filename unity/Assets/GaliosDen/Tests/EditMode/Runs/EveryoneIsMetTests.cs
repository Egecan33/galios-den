using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>Nobody in the roster is dead weight: a perfect hand walking the den meets every enemy, every elite trait and every den event.</summary>
    public sealed class EveryoneIsMetTests
    {
        [Test]
        public void The_den_deals_every_enemy_every_elite_trait_and_every_event()
        {
            var met = new HashSet<string>();
            var traits = new HashSet<EliteTrait>();
            var events = new HashSet<DenEventId>();
            var profile = new HeroProfileBuilder().WithGenes(GeneId.Loudmouth).WithParentName("Kaan").Build();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var setup = new RunSetup(profile, seed);
                RunSimulator.Simulate(setup, PilotSkill.Perfect, BotPolicy.Pushing(18), seed + 7, false, (run, duel) =>
                {
                    run.EncounterStarted += e =>
                    {
                        met.Add(e.Enemy.Definition.Id);
                        if (e.EliteTrait.HasValue) traits.Add(e.EliteTrait.Value);
                    };
                    run.EventOffered += card => events.Add(card.Id);
                });
            }

            var roster = BiomeCatalog.AllResidents.Select(set => set.EnemyId)
                .Concat(BiomeCatalog.All.SelectMany(b => b.Wanderers).Select(set => set.EnemyId))
                .Concat(BossCatalog.All.Select(b => b.EnemyId)).ToList();
            Assert.That(roster.Count, Is.EqualTo(56), "48 commons, the Servant, the Monk and six bosses (the Fallen Kin need a family)");
            Assert.That(roster.Where(id => !met.Contains(id)), Is.Empty, "never met");
            Assert.That(EliteRules.AllTraits.Where(t => !traits.Contains(t)), Is.Empty, "traits no elite had");
            Assert.That(DenEventCatalog.All.Select(e => e.Id).Where(id => !events.Contains(id)), Is.Empty, "events never dealt");
        }
    }
}
