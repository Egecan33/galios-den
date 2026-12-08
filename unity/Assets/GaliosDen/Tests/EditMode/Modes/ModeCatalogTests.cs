using System;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class ModeCatalogTests
    {
        [Test]
        public void Six_modes_in_enum_order()
        {
            Assert.That(ModeCatalog.All, Has.Count.EqualTo(Enum.GetValues(typeof(GameModeId)).Length));
            for (int i = 0; i < ModeCatalog.All.Count; i++) Assert.That((int)ModeCatalog.All[i].Id, Is.EqualTo(i));
            Assert.That(ModeCatalog.All.Select(m => m.Name), Is.Unique);
            Assert.Throws<ArgumentOutOfRangeException>(() => ModeCatalog.Get((GameModeId)99));
        }

        [Test]
        public void Bloodline_is_the_full_game()
        {
            var rules = ModeCatalog.RulesFor(GameModeId.Bloodline);
            Assert.That(rules.UsesBiomes && rules.HasEvents && rules.EscapeAllowed, Is.True);
            Assert.That(rules.ClassesApply && rules.GenesApply && rules.ManorApplies && rules.HeirloomsApply && rules.CursesApply, Is.True);
            Assert.That(rules.EndsHeir && rules.PaysWallet && rules.UsesMapRoom && rules.TracksDepth, Is.True);
            Assert.That(rules.HeirSource, Is.EqualTo(HeirSource.CurrentHeir));
        }

        [Test]
        public void Only_Bloodline_ends_an_heir_or_takes_curses()
        {
            foreach (var mode in ModeCatalog.All.Where(m => m.Id != GameModeId.Bloodline))
            {
                Assert.That(mode.Rules.EndsHeir, Is.False, mode.Name);
                Assert.That(mode.Rules.CursesApply, Is.False, mode.Name);
                Assert.That(mode.Rules.UsesMapRoom, Is.False, mode.Name);
            }
        }

        [Test]
        public void Each_side_mode_has_its_own_rules()
        {
            var daily = ModeCatalog.RulesFor(GameModeId.DailyDen);
            Assert.That(daily.HeirSource, Is.EqualTo(HeirSource.DailyHeir));
            Assert.That(daily.ManorApplies || daily.HeirloomsApply || daily.PaysWallet, Is.False);

            var rush = ModeCatalog.RulesFor(GameModeId.BossRush);
            Assert.That(rush.BossRushSequence, Is.EqualTo(new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight }));
            Assert.That(rush.PotionsBetweenBosses, Is.EqualTo(1));
            Assert.That(rush.EscapeAllowed, Is.False);

            var gauntlet = ModeCatalog.RulesFor(GameModeId.Gauntlet);
            Assert.That(gauntlet.Endless, Is.True);
            Assert.That(gauntlet.GauntletStepKills, Is.EqualTo(5));
            Assert.That(gauntlet.GauntletPotionKills, Is.EqualTo(10));
            Assert.That(gauntlet.PaysWallet || gauntlet.TracksDepth, Is.False);

            var classic = ModeCatalog.RulesFor(GameModeId.Classic);
            Assert.That(classic.ClassicPatterns && classic.PaysWallet, Is.True);
            Assert.That(classic.ClassesApply || classic.GenesApply || classic.HasEvents || classic.UsesBiomes, Is.False);

            var yard = ModeCatalog.RulesFor(GameModeId.TrainingYard);
            Assert.That(yard.IsPractice, Is.True);
            Assert.That(yard.PaysWallet, Is.False);
        }

        [Test]
        public void Modes_unlock_from_the_familys_records()
        {
            var progression = Progression.NewGame(new SeededRandom(4));
            Assert.That(ModeCatalog.IsUnlocked(GameModeId.Bloodline, progression), Is.True);
            Assert.That(ModeCatalog.IsUnlocked(GameModeId.Classic, progression), Is.True);
            Assert.That(ModeCatalog.IsUnlocked(GameModeId.TrainingYard, progression), Is.True);
            Assert.That(ModeCatalog.IsUnlocked(GameModeId.DailyDen, progression), Is.False);
            Assert.That(ModeCatalog.IsUnlocked(GameModeId.BossRush, progression), Is.False);
            Assert.That(ModeCatalog.IsUnlocked(GameModeId.Gauntlet, progression), Is.False);
            Assert.That(ModeCatalog.Get(GameModeId.Gauntlet).UnlockValue, Is.EqualTo(ModeCatalog.GauntletUnlockFloor));
            Assert.Throws<ArgumentNullException>(() => ModeCatalog.IsUnlocked(GameModeId.Bloodline, null));
        }

        // Scores

        private static RunReport Report(GameModeId mode, RunOutcome outcome, int gold)
        {
            return new RunReport { Mode = mode, Outcome = outcome, GoldCarried = gold };
        }

        [Test]
        public void Den_modes_score_the_gold_banked_on_an_escape()
        {
            Assert.That(ModeCatalog.Score(Report(GameModeId.Bloodline, RunOutcome.Escaped, 640)), Is.EqualTo(640));
            Assert.That(ModeCatalog.Score(Report(GameModeId.DailyDen, RunOutcome.Escaped, 210)), Is.EqualTo(210));
            Assert.That(ModeCatalog.Score(Report(GameModeId.Classic, RunOutcome.Fallen, 900)), Is.Zero);
            Assert.That(ModeCatalog.Score(Report(GameModeId.TrainingYard, RunOutcome.Escaped, 900)), Is.Zero);
            Assert.Throws<ArgumentNullException>(() => ModeCatalog.Score(null));
        }

        [Test]
        public void The_Gauntlet_scores_kills()
        {
            var report = Report(GameModeId.Gauntlet, RunOutcome.Fallen, 500);
            report.Stats.Kills = 37;
            Assert.That(ModeCatalog.Score(report), Is.EqualTo(37));
        }

        [Test]
        public void The_Boss_Rush_scores_bosses_gold_and_time_once_cleared()
        {
            var partial = Report(GameModeId.BossRush, RunOutcome.Fallen, 120);
            partial.Stats.BossesDefeated.AddRange(new[] { BossId.Galio, BossId.Galio, BossId.Hexmother });
            partial.Stats.Seconds = 100;
            Assert.That(ModeCatalog.Score(partial), Is.EqualTo(2 * ModeCatalog.BossRushPointsPerBoss + 120));

            var cleared = Report(GameModeId.BossRush, RunOutcome.Fallen, 300);
            cleared.Stats.BossesDefeated.AddRange(new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight });
            cleared.Stats.Seconds = 499.2;
            Assert.That(ModeCatalog.Score(cleared), Is.EqualTo(4000 + 300 + (600 - 500) * 5));

            cleared.Stats.Seconds = 900;
            Assert.That(ModeCatalog.Score(cleared), Is.EqualTo(4300));
        }

        // The Daily Den

        [Test]
        public void A_date_key_reads_as_the_date()
        {
            Assert.That(DailyDen.DateKey(2026, 12, 8), Is.EqualTo(20261208));
            Assert.That(DailyDen.DateKey(2028, 2, 29), Is.EqualTo(20280229));
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyDen.DateKey(2026, 2, 30));
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyDen.DateKey(2026, 13, 1));
        }

        [Test]
        public void Everyone_gets_the_same_heir_and_den_on_the_same_day()
        {
            ulong seed = DailyDen.SeedFor(2026, 12, 8);
            Assert.That(DailyDen.SeedFor(2026, 12, 8), Is.EqualTo(seed));
            Assert.That(DailyDen.SeedFor(2026, 12, 9), Is.Not.EqualTo(seed));

            var a = DailyDen.HeirFor(seed);
            var b = DailyDen.HeirFor(seed);
            Assert.That(b.Title, Is.EqualTo(a.Title));
            Assert.That(b.Class, Is.EqualTo(a.Class));
            Assert.That(b.Genes, Is.EqualTo(a.Genes));
            Assert.That(b.Look, Is.EqualTo(a.Look));

            var denA = DailyDen.DenRandom(seed);
            var denB = DailyDen.DenRandom(seed);
            for (int i = 0; i < 20; i++) Assert.That(denB.Range(0, 1000), Is.EqualTo(denA.Range(0, 1000)));
        }

        [Test]
        public void The_days_heir_is_a_stranger_with_two_genes()
        {
            for (int day = 1; day <= 28; day++)
            {
                var heir = DailyDen.HeirFor(DailyDen.SeedFor(2027, 2, day));
                Assert.That(heir.Id, Is.EqualTo(DailyDen.HeirId));
                Assert.That(heir.HasParent, Is.False);
                Assert.That(heir.Genes, Has.Count.EqualTo(DailyDen.GeneCount));
                Assert.That(GeneCatalog.Compatible(heir.Genes[0], heir.Genes[1]), Is.True);
                Assert.That(heir.Genes.Any(g => GeneCatalog.Get(g).NeedsParent), Is.False, heir.Title);
            }
        }

        [Test]
        public void Different_days_bring_different_heirs()
        {
            var titles = Enumerable.Range(1, 30)
                .Select(day => DailyDen.HeirFor(DailyDen.SeedFor(2026, 11, day)))
                .Select(h => h.Title + h.Class + string.Join(",", h.Genes))
                .Distinct()
                .Count();
            Assert.That(titles, Is.GreaterThan(25));
        }
    }
}
