using System;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class FeatAndCodexTests
    {
        private static FamilyState Family(int combos = 0, int curses = 0, int generation = 1) =>
            new FamilyState(generation, 0, null, null, null, curses, combos);

        private static RunReport Report(GameModeId mode, RunOutcome outcome, int floor = 1, int gold = 0)
        {
            return new RunReport { Mode = mode, Outcome = outcome, Floor = floor, GoldCarried = gold };
        }

        private static bool Met(FeatId feat, RunReport report, FamilyState family = null) =>
            FeatTracker.IsMet(FeatCatalog.Get(feat), report, family ?? Family());

        // Feats

        [Test]
        public void There_are_27_feats_in_enum_order_with_distinct_names()
        {
            Assert.That(FeatCatalog.All.Count, Is.EqualTo(27), "DESIGN's 24, the secret boss's and the two shiny finds");
            Assert.That(Enum.GetValues(typeof(FeatId)).Length, Is.EqualTo(27));
            for (int i = 0; i < FeatCatalog.All.Count; i++) Assert.That((int)FeatCatalog.All[i].Id, Is.EqualTo(i));
            Assert.That(FeatCatalog.All.Select(f => f.Name).Distinct().Count(), Is.EqualTo(27));
            Assert.That(FeatCatalog.All.All(f => f.RewardGold > 0), Is.True);
        }

        [Test]
        public void No_feat_asks_for_floor_20_any_more()
        {
            var depthFeats = FeatCatalog.All.Where(f => f.Id.ToString().StartsWith("ReachFloor", StringComparison.Ordinal));
            Assert.That(depthFeats.Select(f => f.Target), Is.EqualTo(new[] { 7, 13 }));
        }

        [Test]
        public void Beating_the_First_Keeper_is_the_sagas_end_feat()
        {
            var feat = FeatCatalog.Get(FeatId.BeatFirstKeeper);
            Assert.That(feat.Name, Is.EqualTo("Saga's End"));
            Assert.That(feat.RewardGold, Is.EqualTo(1500));

            var report = Report(GameModeId.Bloodline, RunOutcome.Fallen, 15);
            Assert.That(Met(FeatId.BeatFirstKeeper, report), Is.False);
            report.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            Assert.That(Met(FeatId.BeatFirstKeeper, report), Is.True);
        }

        [Test]
        public void Six_discovered_combos_earn_the_matchmaker()
        {
            var feat = FeatCatalog.Get(FeatId.DiscoverSixCombos);
            Assert.That(feat.Target, Is.EqualTo(6));
            var report = Report(GameModeId.Bloodline, RunOutcome.Fallen);
            Assert.That(Met(FeatId.DiscoverSixCombos, report, Family(combos: 5)), Is.False);
            Assert.That(Met(FeatId.DiscoverSixCombos, report, Family(combos: 6)), Is.True);
        }

        [TestCase(GameModeId.Bloodline, true)]
        [TestCase(GameModeId.DailyDen, true)]
        [TestCase(GameModeId.Classic, true)]
        [TestCase(GameModeId.Gauntlet, false)]
        [TestCase(GameModeId.BossRush, false)]
        public void Depth_feats_count_only_in_modes_that_track_depth(GameModeId mode, bool counts)
        {
            Assert.That(Met(FeatId.ReachFloor13, Report(mode, RunOutcome.Fallen, 13)), Is.EqualTo(counts));
            Assert.That(Met(FeatId.ReachFloor13, Report(mode, RunOutcome.Fallen, 12)), Is.False);
        }

        [Test]
        public void Mode_feats_need_their_mode()
        {
            Assert.That(Met(FeatId.DailyDenFinished, Report(GameModeId.DailyDen, RunOutcome.Escaped)), Is.True);
            Assert.That(Met(FeatId.DailyDenFinished, Report(GameModeId.DailyDen, RunOutcome.Fallen)), Is.False);
            Assert.That(Met(FeatId.DailyDenFinished, Report(GameModeId.Bloodline, RunOutcome.Escaped)), Is.False);

            var gauntlet = Report(GameModeId.Gauntlet, RunOutcome.Fallen);
            gauntlet.Stats.Kills = 50;
            Assert.That(Met(FeatId.Gauntlet50Kills, gauntlet), Is.True);

            var rush = Report(GameModeId.BossRush, RunOutcome.Fallen);
            rush.Stats.BossesDefeated.AddRange(new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus });
            Assert.That(Met(FeatId.BossRushCleared, rush), Is.False);
            rush.Stats.BossesDefeated.Add(BossId.ShadeKnight);
            Assert.That(Met(FeatId.BossRushCleared, rush), Is.True);

            var den = Report(GameModeId.Bloodline, RunOutcome.Fallen);
            den.Stats.BossesDefeated.AddRange(rush.Stats.BossesDefeated);
            Assert.That(Met(FeatId.BossRushCleared, den), Is.False);
        }

        [Test]
        public void Gold_and_curse_feats_read_the_run()
        {
            Assert.That(Met(FeatId.EscapeWith1000, Report(GameModeId.Bloodline, RunOutcome.Escaped, gold: 1000)), Is.True);
            Assert.That(Met(FeatId.EscapeWith1000, Report(GameModeId.Bloodline, RunOutcome.Fallen, gold: 5000)), Is.False);
            Assert.That(Met(FeatId.ThreeCurses, Report(GameModeId.Bloodline, RunOutcome.Fallen), Family(curses: 2)), Is.False);
            Assert.That(Met(FeatId.ThreeCurses, Report(GameModeId.Bloodline, RunOutcome.Fallen), Family(curses: 3)), Is.True);
        }

        [Test]
        public void Shiny_feats_read_what_the_family_has_found()
        {
            var fall = Report(GameModeId.Bloodline, RunOutcome.Fallen);
            FamilyState Shinies(int any, int legendary) => new FamilyState(1, 0, null, null, null, 0, 0, any, legendary);
            Assert.That(Met(FeatId.FirstShiny, fall, Shinies(0, 0)), Is.False);
            Assert.That(Met(FeatId.FirstShiny, fall, Shinies(1, 0)), Is.True);
            Assert.That(Met(FeatId.ShinyLegendary, fall, Shinies(3, 0)), Is.False);
            Assert.That(Met(FeatId.ShinyLegendary, fall, Shinies(1, 1)), Is.True);
        }

        [Test]
        public void A_banked_shiny_earns_its_feat_when_the_descent_ends()
        {
            var codex = new Codex();
            Assert.That(codex.ShinyFound, Is.Zero);
            codex.FindGear(Gear.GearItem.Create(Gear.GearCatalog.All[0].Id, Gear.GearRarity.Rare, 0, shiny: true));
            Assert.That(codex.ShinyFound, Is.EqualTo(1));
            Assert.That(codex.ShinyFoundOf(Gear.GearRarity.Rare), Is.EqualTo(1));
            Assert.That(codex.ShinyFoundOf(Gear.GearRarity.Legendary), Is.Zero);
            codex.FindGear(Gear.GearItem.Create(Gear.GearCatalog.All[0].Id, Gear.GearRarity.Legendary));
            Assert.That(codex.ShinyFoundOf(Gear.GearRarity.Legendary), Is.Zero, "a plain Legendary is not a shiny one");
            codex.FindGear(Gear.GearItem.Create(Gear.GearCatalog.All[1].Id, Gear.GearRarity.Legendary, 0, shiny: true));
            Assert.That(codex.ShinyFoundOf(Gear.GearRarity.Legendary), Is.EqualTo(1));
        }

        [Test]
        public void Evaluate_skips_earned_feats_and_keeps_catalog_order()
        {
            var report = Report(GameModeId.Bloodline, RunOutcome.Escaped, 13, 1200);
            report.Stats.BossesDefeated.Add(BossId.Hexmother);
            report.Stats.BossesDefeated.Add(BossId.Galio);

            var met = FeatTracker.Evaluate(report, Family(combos: 6), new[] { FeatId.ReachFloor7 });
            Assert.That(met, Is.EqualTo(new[]
            {
                FeatId.DiscoverSixCombos, FeatId.BeatGalio, FeatId.BeatHexmother, FeatId.EscapeWith1000, FeatId.ReachFloor13,
            }));
        }

        [Test]
        public void A_feat_is_earned_once()
        {
            var book = new FeatBook();
            Assert.That(book.Earn(FeatId.Bargain), Is.True);
            Assert.That(book.Earn(FeatId.Bargain), Is.False);
            Assert.That(book.Earned, Is.EqualTo(new[] { FeatId.Bargain }));
        }

        // Codex

        private static Heir Child(int id, params GeneId[] genes) =>
            new Heir(id, 1, 2, "Mira", HeroClassId.Knight, genes, Array.Empty<GeneId>(), LineageTestKit.ParentLook);

        [Test]
        public void A_gene_remembers_the_heir_who_showed_it_first()
        {
            var codex = new Codex();
            Assert.That(codex.HasSeen(GeneId.Giant), Is.False);
            Assert.That(codex.FirstSeenBy(GeneId.Giant), Is.Null);

            Assert.That(codex.See(GeneId.Giant, 5), Is.True);
            Assert.That(codex.See(GeneId.Giant, 9), Is.False);
            Assert.That(codex.FirstSeenBy(GeneId.Giant), Is.EqualTo(5));

            codex.See(GeneId.Lucky);
            Assert.That(codex.FirstSeenBy(GeneId.Lucky), Is.EqualTo(Codex.NoHeir));
        }

        [Test]
        public void Only_genes_and_combos_an_heir_brought_first_are_new()
        {
            var codex = new Codex();
            codex.SeeHeir(Child(2, GeneId.Giant));
            var mira = Child(3, GeneId.Giant, GeneId.Glutton);
            codex.SeeHeir(mira);

            Assert.That(codex.NewGenesOf(mira), Is.EqualTo(new[] { GeneId.Glutton }));
            Assert.That(codex.NewCombosOf(mira), Is.EqualTo(new[] { GeneComboId.Mountain }));
            Assert.That(codex.FirstSeenBy(GeneComboId.Mountain), Is.EqualTo(3));

            var sibling = Child(4, GeneId.Giant, GeneId.Glutton);
            codex.SeeHeir(sibling);
            Assert.That(codex.NewGenesOf(sibling), Is.Empty);
            Assert.That(codex.NewCombosOf(sibling), Is.Empty);
        }

        [Test]
        public void Meeting_an_elite_meets_the_enemy_too()
        {
            var codex = new Codex();
            Assert.That(codex.MeetElite("bone-hound"), Is.True);
            Assert.That(codex.MeetElite("bone-hound"), Is.False);
            Assert.That(codex.HasMet("bone-hound"), Is.True);
            Assert.That(codex.HasMetElite("bone-hound"), Is.True);

            Assert.That(codex.Meet("ink-imp"), Is.True);
            Assert.That(codex.HasMetElite("ink-imp"), Is.False);
            Assert.That(codex.HasMet(null), Is.False);
            Assert.Throws<ArgumentException>(() => codex.Meet(""));
        }

        [Test]
        public void A_run_fills_the_codex()
        {
            var stats = new RunStats();
            stats.EnemiesMet.Add("gravedigger");
            stats.EnemiesDefeated.Add(EnemyCatalog.Monk.Id);
            stats.ElitesMet.Add("crystal-golem");
            stats.PatternsMet.Add(PatternId.Strike);
            stats.PatternsPerfected.Add(PatternId.Feint);
            stats.MinigamesPlayed.Add(MinigameId.Lockpick);
            stats.MinigamesPerfected.Add(MinigameId.RuneDoor);

            var codex = new Codex();
            codex.Absorb(stats);

            Assert.That(codex.Enemies, Is.EquivalentTo(new[] { "gravedigger", EnemyCatalog.Monk.Id, "crystal-golem" }));
            Assert.That(codex.Elites, Is.EquivalentTo(new[] { "crystal-golem" }));
            Assert.That(codex.HasSeen(PatternId.Feint) && codex.HasPerfected(PatternId.Feint), Is.True);
            Assert.That(codex.HasSeen(PatternId.Strike) && !codex.HasPerfected(PatternId.Strike), Is.True);
            Assert.That(codex.HasSeen(MinigameId.RuneDoor) && codex.HasPerfected(MinigameId.RuneDoor), Is.True);
            Assert.That(codex.HasSeen(MinigameId.Lockpick), Is.True);
        }

        [Test]
        public void Heirlooms_and_lessons_are_kept()
        {
            var codex = new Codex();
            Assert.That(codex.Find(HeirloomId.KeepersLantern), Is.True);
            Assert.That(codex.Find(HeirloomId.KeepersLantern), Is.False);
            Assert.That(codex.HasFound(HeirloomId.KeepersLantern), Is.True);
            Assert.That(codex.HasFound(HeirloomId.Gatekey), Is.False);

            Assert.That(codex.Teach(PatternId.Sweep), Is.True);
            Assert.That(codex.IsTaught(PatternId.Sweep) && codex.HasSeen(PatternId.Sweep), Is.True);
        }
    }
}
