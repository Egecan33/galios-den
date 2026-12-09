using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class GearDropTests
    {
        private static double Share(IEnumerable<GearItem> items, Func<GearItem, bool> test)
        {
            var list = items.ToList();
            return list.Count(test) * 100.0 / list.Count;
        }

        [Test]
        public void Commons_rarely_drop_elites_often_and_bosses_always()
        {
            var random = new SeededRandom(5);
            const int kills = 100000;
            int common = 0, elite = 0, boss = 0;
            for (int i = 0; i < kills; i++)
            {
                if (GearDrops.Roll(DropSource.Common, 1, random) != null) common++;
                if (GearDrops.Roll(DropSource.Elite, 1, random) != null) elite++;
                if (GearDrops.Roll(DropSource.Boss, 1, random) != null) boss++;
            }

            Assert.That(common * 100.0 / kills, Is.EqualTo(3).Within(0.4));
            Assert.That(elite * 100.0 / kills, Is.EqualTo(30).Within(0.8));
            Assert.That(boss, Is.EqualTo(kills));
        }

        [Test]
        public void Elites_never_drop_a_common_and_bosses_never_drop_below_rare_on_any_floor()
        {
            var random = new SeededRandom(8);
            for (int floor = 1; floor <= 20; floor++)
            {
                for (int i = 0; i < 3000; i++)
                {
                    var elite = GearDrops.Roll(DropSource.Elite, floor, random);
                    if (elite != null) Assert.That(elite.Rarity, Is.GreaterThanOrEqualTo(GearRarity.Uncommon), "floor " + floor);
                    var boss = GearDrops.Roll(DropSource.Boss, floor, random);
                    Assert.That(boss.Rarity, Is.GreaterThanOrEqualTo(GearRarity.Rare), "floor " + floor);
                    Assert.That(boss.Level, Is.EqualTo(0), "drops arrive at +0");
                }
            }

            // The worst dice still obey the floors.
            Assert.That(GearRoller.RollRarity(GearDrops.Weights(1), GearRarity.Rare, TestRandom.AlwaysLow()), Is.EqualTo(GearRarity.Rare));
            Assert.That(GearRoller.RollRarity(GearDrops.Weights(1), GearRarity.Uncommon, TestRandom.AlwaysLow()), Is.EqualTo(GearRarity.Uncommon));
        }

        [Test]
        public void Deeper_floors_shift_the_odds_up_and_the_odds_on_the_card_match_the_dice()
        {
            double Better(int floor) => GearDrops.Odds(DropSource.Common, floor).Skip(2).Sum();
            Assert.That(Better(4), Is.GreaterThan(Better(1)));
            Assert.That(Better(7), Is.GreaterThan(Better(4)));
            Assert.That(Better(10), Is.GreaterThan(Better(7)));
            Assert.That(Better(13), Is.GreaterThan(Better(10)));
            Assert.That(GearDrops.Odds(DropSource.Common, 99), Is.EqualTo(GearDrops.Odds(DropSource.Common, 13)));
            Assert.That(GearDrops.Odds(DropSource.Boss, 1)[0], Is.EqualTo(0));
            Assert.That(GearDrops.Odds(DropSource.Boss, 8).Sum(), Is.EqualTo(100).Within(0.001));

            var random = new SeededRandom(21);
            var rolled = Enumerable.Range(0, 60000).Select(_ => GearDrops.Roll(DropSource.Boss, 8, random)).ToList();
            var odds = GearDrops.Odds(DropSource.Boss, 8);
            for (int r = 2; r < GearRarities.Count; r++)
            {
                Assert.That(Share(rolled, i => (int)i.Rarity == r), Is.EqualTo(odds[r]).Within(1.0), ((GearRarity)r).ToString());
            }
        }

        [Test]
        public void A_drop_can_be_any_of_the_24_bases()
        {
            var random = new SeededRandom(2);
            var bases = new HashSet<string>();
            for (int i = 0; i < 3000; i++) bases.Add(GearDrops.Roll(DropSource.Boss, 8, random).Base.Id);
            Assert.That(bases.Count, Is.EqualTo(GearCatalog.All.Count));
        }

        // ---------- Inside a run ----------

        private static List<(GearItem Item, bool Boss, bool Elite, int Floor)> Drops(HeroProfile profile, GameModeId mode, int seeds, out List<SimulatedRun> runs, int start = 1)
        {
            var found = new List<(GearItem, bool, bool, int)>();
            runs = new List<SimulatedRun>();
            for (int i = 0; i < seeds; i++)
            {
                var setup = new RunSetup(profile, (ulong)(500 + i), mode) { StartFloor = start };
                runs.Add(RunSimulator.Simulate(setup, PilotSkill.Perfect, BotPolicy.Pushing(15), (ulong)(9 + i), false, (run, duel) =>
                {
                    run.GearDropped += item => found.Add((item, run.Current.IsBoss, run.Current.IsElite, run.Floor));
                }));
            }

            return found;
        }

        private static HeroProfile Strong => SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FullManor(), SimFamilies.ThreeHeirlooms, null, GameModeId.Bloodline, SimFamilies.LateGear());

        [Test]
        public void A_run_raises_one_event_per_find_and_lists_them_in_the_report()
        {
            var found = Drops(Strong, GameModeId.Bloodline, 20, out var runs);
            Assert.That(found.Count, Is.GreaterThan(20));
            Assert.That(runs.Sum(r => r.Report.GearFound.Count), Is.EqualTo(found.Count));
            foreach (var run in runs) Assert.That(run.Stats.GearFound, Is.SameAs(run.Report.GearFound));
        }

        [Test]
        public void Bosses_in_a_run_always_leave_rare_gear_and_elites_never_leave_common_gear()
        {
            var found = Drops(Strong, GameModeId.Bloodline, 40, out var runs);
            var bossDrops = found.Where(f => f.Boss).ToList();
            var eliteDrops = found.Where(f => f.Elite && !f.Boss).ToList();
            Assert.That(bossDrops, Is.Not.Empty);
            Assert.That(eliteDrops, Is.Not.Empty);
            Assert.That(bossDrops.All(f => f.Item.Rarity >= GearRarity.Rare), Is.True);
            Assert.That(eliteDrops.All(f => f.Item.Rarity >= GearRarity.Uncommon), Is.True);

            int bossesBeaten = runs.Sum(r => r.Stats.BossesDefeated.Count);
            Assert.That(bossDrops.Count, Is.EqualTo(bossesBeaten), "every boss kill dropped gear");
        }

        [Test]
        public void The_same_seed_finds_the_same_gear_and_another_seed_finds_other_gear()
        {
            Drops(Strong, GameModeId.Bloodline, 6, out var a);
            Drops(Strong, GameModeId.Bloodline, 6, out var b);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(a[i].Report.GearFound.Select(g => g.Key + g.Level), Is.EqualTo(b[i].Report.GearFound.Select(g => g.Key + g.Level)));
            }

            Assert.That(a.SelectMany(r => r.Report.GearFound.Select(g => g.Key)).Distinct().Count(), Is.GreaterThan(3));
        }

        [Test]
        public void Gear_does_not_drop_in_the_daily_den_or_classic_but_does_in_bloodline_and_the_gauntlet()
        {
            Drops(Strong, GameModeId.DailyDen, 5, out var daily);
            Assert.That(daily.Sum(r => r.Report.GearFound.Count), Is.EqualTo(0));
            Drops(Strong, GameModeId.Bloodline, 5, out var bloodline);
            Assert.That(bloodline.Sum(r => r.Report.GearFound.Count), Is.GreaterThan(0));
            Assert.That(ModeCatalog.RulesFor(GameModeId.Classic).GearDrops, Is.False);
            Assert.That(ModeCatalog.RulesFor(GameModeId.Bloodline).GearDrops, Is.True);
            Assert.That(ModeCatalog.RulesFor(GameModeId.BossRush).GearDrops, Is.False, "boss rush wears gear but finds none");
            Assert.That(ModeCatalog.RulesFor(GameModeId.BossRush).GearApplies, Is.True);
        }

        [Test]
        public void Finding_gear_does_not_change_how_the_fights_go()
        {
            // The gear dice have their own seed: the same den and pilot give the same floors and gold.
            var setup = new RunSetup(Strong, 777);
            var a = RunSimulator.Simulate(setup, PilotSkill.Human, BotPolicy.Pushing(15), 3);
            var b = RunSimulator.Simulate(new RunSetup(Strong, 777), PilotSkill.Human, BotPolicy.Pushing(15), 3);
            Assert.That(a.Floor, Is.EqualTo(b.Floor));
            Assert.That(a.GoldCarried, Is.EqualTo(b.GoldCarried));
            Assert.That(a.Stats.Kills, Is.EqualTo(b.Stats.Kills));
        }

        // ---------- Banking ----------

        private static RunReport Report(RunOutcome outcome, params GearItem[] found)
        {
            var report = new RunReport { Outcome = outcome, Floor = 6, GoldCarried = 100 };
            report.Stats.GearFound.AddRange(found);
            return report;
        }

        [Test]
        public void An_escape_banks_the_gear_like_gold()
        {
            var family = Progression.NewGame(new SeededRandom(1));
            var axe = GearItem.Create("bone-handled-axe", GearRarity.Rare);
            var mail = GearItem.Create("gravemoss-mail", GearRarity.Epic);
            int events = 0;
            family.Changed += () => events++;
            var summary = family.Record(Report(RunOutcome.Escaped, axe, mail));
            Assert.That(summary.GearBanked.Count, Is.EqualTo(2));
            Assert.That(summary.GearBanked.All(g => g.IsNew), Is.True);
            Assert.That(summary.GearLost, Is.Empty);
            Assert.That(summary.GearShards, Is.EqualTo(0));
            Assert.That(family.Gear.Owns(axe), Is.True);
            Assert.That(family.Gear.Owns(mail), Is.True);
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(2));
            Assert.That(events, Is.GreaterThan(0));
        }

        [Test]
        public void A_fall_loses_the_gear_with_the_gold()
        {
            var family = Progression.NewGame(new SeededRandom(1));
            var axe = GearItem.Create("bone-handled-axe", GearRarity.Rare);
            var summary = family.Record(Report(RunOutcome.Fallen, axe));
            Assert.That(summary.GearBanked, Is.Empty);
            Assert.That(summary.GearLost.Count, Is.EqualTo(1));
            Assert.That(summary.GearLost[0].Key, Is.EqualTo(axe.Key));
            Assert.That(family.Gear.Stash, Is.Empty);
            Assert.That(family.Gear.Shards, Is.EqualTo(0));
        }

        [Test]
        public void Banked_duplicates_turn_into_shards_in_the_summary()
        {
            var family = Progression.NewGame(new SeededRandom(1));
            family.Receive(GearItem.Create("bone-handled-axe", GearRarity.Rare));
            var summary = family.Record(Report(RunOutcome.Escaped, GearItem.Create("bone-handled-axe", GearRarity.Rare), GearItem.Create("bone-handled-axe", GearRarity.Rare)));
            Assert.That(summary.GearBanked.Count(g => g.IsDuplicate), Is.EqualTo(2));
            Assert.That(summary.GearShards, Is.EqualTo(2 * GearTuning.DuplicateShards(GearRarity.Rare)));
            Assert.That(family.Gear.Shards, Is.EqualTo(summary.GearShards));
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(1));
        }

        [Test]
        public void The_daily_den_and_classic_reports_bank_no_gear_even_if_a_report_carries_some()
        {
            var family = Progression.NewGame(new SeededRandom(1));
            var daily = new RunReport { Mode = GameModeId.DailyDen, Outcome = RunOutcome.Escaped, GoldCarried = 10, DailyDate = 20261209 };
            daily.Stats.GearFound.Add(GearItem.Create("bone-handled-axe", GearRarity.Rare));
            var summary = family.Record(daily);
            Assert.That(summary.GearBanked, Is.Empty);
            Assert.That(family.Gear.Stash, Is.Empty);
        }

        [Test]
        public void A_drop_in_a_run_shows_on_the_loot_event_too()
        {
            var seen = new List<LootDrop>();
            var setup = new RunSetup(Strong, 500);
            RunSimulator.Simulate(setup, PilotSkill.Perfect, BotPolicy.Pushing(15), 9, false, (run, duel) => run.LootDropped += loot => seen.Add(loot));
            Assert.That(seen.Any(l => l.HasGear), Is.True);
            Assert.That(seen.Where(l => l.HasGear).All(l => l.Gear != null), Is.True);
            Assert.That(seen.Where(l => !l.HasGear).All(l => l.Gear == null), Is.True);
        }
    }
}
