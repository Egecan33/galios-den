using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>Boss spoils: what a felled boss leaves for the rest of the descent, and what the Pact takes away.</summary>
    public sealed class BossSpoilsTests
    {
        [Test]
        public void The_pact_takes_a_tenth_of_the_spoils_per_Blight()
        {
            Assert.That(BossSpoils.ShareAt(0), Is.EqualTo(1.0).Within(1e-9));
            Assert.That(BossSpoils.ShareAt(5), Is.EqualTo(0.5).Within(1e-9));
            Assert.That(BossSpoils.ShareAt(BossSpoils.BlightThatTakesAll), Is.EqualTo(0.0).Within(1e-9));
            Assert.That(BossSpoils.ShareAt(30), Is.EqualTo(0.0).Within(1e-9));
        }

        [Test]
        public void A_felled_boss_adds_attack_for_the_rest_of_the_descent()
        {
            var taken = new List<BossSpoils>();
            int attackBefore = -1, attackAfter = -1;
            RunSimulator.Simulate(DepthReport.Maxed().Setup(1000), PilotSkill.Perfect, BotPolicy.Pushing(4), 77, false, (run, duel) =>
            {
                run.SpoilsTaken += s =>
                {
                    taken.Add(s);
                    attackAfter = run.Hero.AttackBonus;
                };
                run.EncounterStarted += e =>
                {
                    if (e.IsBoss && attackBefore < 0) attackBefore = run.Hero.AttackBonus;
                };
            });

            Assert.That(taken, Is.Not.Empty, "the perfect pilot fells Gabalio on floor 3");
            Assert.That(taken[0].Boss, Is.EqualTo(BossId.Galio));
            Assert.That(taken[0].AttackGained, Is.EqualTo(BossSpoils.Attack));
            Assert.That(attackAfter - attackBefore, Is.EqualTo(BossSpoils.Attack));
        }

        [Test]
        public void At_Blight_10_a_boss_leaves_nothing()
        {
            var taken = new List<BossSpoils>();
            var result = RunSimulator.Simulate(DepthReport.Maxed(PactRules.Standard(10)).Setup(1000), PilotSkill.Perfect, BotPolicy.Pushing(4), 77, false,
                (run, duel) => run.SpoilsTaken += taken.Add);
            Assert.That(result.Beat(BossId.Galio), Is.True, "Gabalio fell");
            Assert.That(taken, Is.Empty);
        }
    }
}
