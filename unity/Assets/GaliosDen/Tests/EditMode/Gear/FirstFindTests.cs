using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The first kill of a descent drops an item, and a fall still sends that first find home.</summary>
    public sealed class FirstFindTests
    {
        [Test]
        public void The_first_kill_always_drops_and_later_commons_only_sometimes()
        {
            Assert.That(GearDrops.Roll(DropSource.Common, 1, TestRandom.AlwaysHigh(), 0, true), Is.Not.Null, "the first find skips the drop chance");
            Assert.That(GearDrops.Roll(DropSource.Common, 1, TestRandom.AlwaysHigh(), 0, false), Is.Null);
        }

        [Test]
        public void Every_simulated_run_that_kills_something_finds_an_item()
        {
            for (int i = 0; i < 40; i++)
            {
                var setup = RunSetup.ForFamily(Progression.NewGame(new SeededRandom((ulong)i + 1)), Modes.GameModeId.Bloodline, 500UL + (ulong)i);
                var run = RunSimulator.Simulate(setup, PilotSkill.Novice, BotPolicy.Sensible(), 900UL + (ulong)i);
                if (run.Stats.Kills == 0) continue;
                Assert.That(run.Report.Stats.FirstFind, Is.Not.Null);
                Assert.That(run.Stats.GearFound, Has.Member(run.Report.Stats.FirstFind));
            }
        }

        [Test]
        public void A_fall_banks_the_first_find_and_leaves_the_rest_on_the_body()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            int heirId = family.Bloodline.Current.Id;
            var first = GearItem.Create("tallow-dagger", GearRarity.Common);
            var later = GearItem.Create("hexwire-whip", GearRarity.Rare);
            var report = new RunReport { Outcome = RunOutcome.Fallen, Floor = 2, GoldCarried = 40 };
            report.Stats.GearFound.Add(first);
            report.Stats.GearFound.Add(later);
            report.Stats.FirstFind = first;

            var summary = family.Record(report);
            Assert.That(family.Gear.Owns(first), Is.True, "the first find went home");
            Assert.That(family.Gear.Owns(later), Is.False);
            Assert.That(summary.FirstFindKept, Is.Not.Null);
            Assert.That(summary.GearBanked.Select(g => g.Item), Is.EquivalentTo(new[] { family.Gear.Owned(first) }));
            Assert.That(summary.GearLost, Is.EquivalentTo(new[] { later }));
            Assert.That(family.BodyOf(heirId).Items, Has.Member(later).And.No.Member(first));
        }

        [Test]
        public void A_fall_sends_a_fifth_of_the_purse_home_before_any_vault()
        {
            var family = Progression.NewGame(new SeededRandom(4));
            int before = family.Wallet;
            var summary = family.Record(new RunReport { Outcome = RunOutcome.Fallen, Floor = 2, GoldCarried = 100 });
            Assert.That(summary.VaultKept, Is.EqualTo(20));
            Assert.That(family.Wallet - before - summary.FeatGold, Is.EqualTo(20));
        }
    }
}
