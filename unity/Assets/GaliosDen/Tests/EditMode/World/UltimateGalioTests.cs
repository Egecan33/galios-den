using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// Ultimate Galio, the secret sixth boss: the Gatekeeper again, harder,
    /// waiting on floor 18 for a hero who beat the First Keeper in the same run.
    /// </summary>
    public sealed class UltimateGalioTests
    {
        private static readonly BossId[] Keeper = { BossId.FirstKeeper };

        private static HeroProfile Late => BalanceReport.LateKnight;

        /// <summary>A den run from <paramref name="floor"/> to its boss, with <paramref name="beaten"/> already fallen in it.</summary>
        private static SimulatedRun From(int floor, ulong seed, params BossId[] beaten) =>
            RunSimulator.Simulate(new RunSetup(Late, seed) { StartFloor = floor }, PilotSkill.Perfect, BotPolicy.Pushing(floor), seed, true,
                (run, duel) => run.Stats.BossesDefeated.AddRange(beaten));

        private static EncounterLog BossOf(SimulatedRun sim)
        {
            var bosses = sim.Encounters.Where(e => e.IsBoss).ToList();
            Assert.That(bosses.Count, Is.EqualTo(1), "the run reached its floor's boss");
            return bosses[0];
        }

        // ---------- The catalog ----------

        [Test]
        public void He_is_the_sixth_boss_and_stays_out_of_the_floor_rotation()
        {
            Assert.That((int)BossId.UltimateGalio, Is.EqualTo(5), "appended: the first five keep their order");
            Assert.That(BossCatalog.All.Count, Is.EqualTo(6));
            Assert.That(BossCatalog.All[5].Id, Is.EqualTo(BossId.UltimateGalio));
            Assert.That(BossCatalog.RotationLength, Is.EqualTo(5));
            for (int floor = 3; floor <= 150; floor += 3)
            {
                Assert.That(BossCatalog.BossFor(floor), Is.Not.EqualTo(BossId.UltimateGalio), "floor " + floor);
            }

            Assert.That(BossCatalog.IsSecret(BossId.UltimateGalio), Is.True);
            Assert.That(BossCatalog.All.Count(b => BossCatalog.IsSecret(b.Id)), Is.EqualTo(1));
        }

        [Test]
        public void He_fights_with_Galios_kit_and_four_meaner_phases()
        {
            var boss = BossCatalog.Get(BossId.UltimateGalio);
            Assert.That(boss.EnemyId, Is.EqualTo("ultimate-galio"));
            Assert.That(boss.Name, Is.EqualTo("Ultimate Gabalio"));
            Assert.That(boss.Home, Is.EqualTo(BiomeId.Deep));
            Assert.That(boss.PhasesReplace, Is.False);
            Assert.That(boss.DefinedPhases, Is.EqualTo(4));

            Assert.That(BossCatalog.Moves(BossId.UltimateGalio, 1), Is.EqualTo(new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge }));
            Assert.That(BossCatalog.Moves(BossId.UltimateGalio, 2), Is.EqualTo(new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge, PatternId.Sweep, PatternId.Feint }));
            Assert.That(BossCatalog.Moves(BossId.UltimateGalio, 3).Count, Is.EqualTo(7));
            Assert.That(BossCatalog.Moves(BossId.UltimateGalio, 4).Last(), Is.EqualTo(PatternId.Shadow));
            for (int phase = 1; phase <= BossCatalog.FullPhases; phase++)
            {
                Assert.That(BossCatalog.ShowsWeakSpot(BossId.UltimateGalio, phase), Is.False, "phase " + phase);
                foreach (var move in BossCatalog.Moves(BossId.Galio, phase))
                {
                    Assert.That(BossCatalog.Moves(BossId.UltimateGalio, phase), Has.Member(move), $"Galio's {move} in phase {phase}");
                }
            }
        }

        [Test]
        public void The_enemy_catalog_knows_him_by_id_and_he_fights_as_Galio()
        {
            var ultimate = EnemyCatalog.UltimateGalio;
            Assert.That(ultimate.Id, Is.EqualTo("ultimate-galio"));
            Assert.That(ultimate.Name, Is.EqualTo("Ultimate Gabalio"));
            Assert.That(ultimate.Archetype, Is.EqualTo(Archetype.Gatekeeper));
            Assert.That(ultimate.Kind, Is.EqualTo(EnemyKind.Galio), "the fight code and the balance tables treat him as Galio");
            Assert.That(ultimate.Variant, Is.EqualTo("ultimate"), "the view builds the red-eyed Galio from the variant");

            Assert.That(EnemyCatalog.Find("ultimate-galio"), Is.SameAs(ultimate));
            Assert.That(EnemyCatalog.BossDefinition(BossId.UltimateGalio), Is.SameAs(ultimate));
            Assert.That(EnemyCatalog.BossDefinition(EnemyKind.Galio), Is.SameAs(EnemyCatalog.Galio), "the kind still finds the Gatekeeper");
            Assert.That(EnemyCatalog.Bosses.Contains(ultimate), Is.False, "the first edition's rotation is still four");

            Assert.That(BossCatalog.FromEnemyId("ultimate-galio"), Is.EqualTo(BossId.UltimateGalio));
            Assert.That(BossCatalog.FromKind(EnemyKind.Galio), Is.EqualTo(BossId.Galio));
            Assert.That(BossCatalog.KindOf(BossId.UltimateGalio), Is.EqualTo(EnemyKind.Galio));
            Assert.That(BiomeCatalog.HomeOf("ultimate-galio"), Is.EqualTo(BiomeId.Deep));
        }

        [Test]
        public void He_is_tougher_than_Galio_and_hits_harder_than_Galio_and_the_First_Keeper()
        {
            var ultimate = EnemyCatalog.UltimateGalio;
            Assert.That(DenHp(ultimate), Is.GreaterThan(DenHp(EnemyCatalog.Galio)), "HP against Galio");
            foreach (var other in new[] { EnemyCatalog.Galio, EnemyCatalog.FirstKeeper })
            {
                Assert.That(DenAttack(ultimate), Is.GreaterThan(DenAttack(other)), "attack against " + other.Name);
                Assert.That(ultimate.Traits.WindupScale, Is.LessThan(other.Traits.WindupScale), "faster than " + other.Name);
            }

            Assert.That(ultimate.Traits.GoodDamagePercent, Is.LessThanOrEqualTo(EnemyCatalog.FirstKeeper.Traits.GoodDamagePercent), "armored");
            Assert.That(ultimate.Traits.HeavyPercent, Is.GreaterThan(EnemyCatalog.Galio.Traits.HeavyPercent));

            var info = BossCatalog.Get(BossId.UltimateGalio);
            Assert.That(info.HpScale, Is.EqualTo(ultimate.Traits.HpScale));
            Assert.That(info.AttackScale, Is.EqualTo(ultimate.Traits.AttackScale));
            Assert.That(info.GoodDamagePercent, Is.EqualTo(ultimate.Traits.GoodDamagePercent));
        }

        /// <summary>The boss's share of the boss HP line in the den, as the run scales it.</summary>
        private static double DenHp(EnemyDefinition boss) => boss.Traits.HpScale * DenBalance.HpScale(boss.Id, boss.Kind, 18);

        private static double DenAttack(EnemyDefinition boss) => boss.Traits.AttackScale * DenBalance.AttackScale(boss.Id, boss.Kind);

        // ---------- The secret ----------

        [Test]
        public void He_wakes_on_Galios_floors_past_the_First_Keeper_once_the_Keeper_has_fallen()
        {
            Assert.That(BossCatalog.WakesUltimate(18, Keeper), Is.True);
            Assert.That(BossCatalog.WakesUltimate(33, Keeper), Is.True, "the next time the rotation comes back to Galio");

            Assert.That(BossCatalog.WakesUltimate(18, new BossId[0]), Is.False, "the Keeper still stands");
            Assert.That(BossCatalog.WakesUltimate(18, new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight }), Is.False);
            Assert.That(BossCatalog.WakesUltimate(18, null), Is.False);
            Assert.That(BossCatalog.WakesUltimate(3, Keeper), Is.False, "the first Galio is the Gatekeeper");
            Assert.That(BossCatalog.WakesUltimate(15, Keeper), Is.False);
            Assert.That(BossCatalog.WakesUltimate(21, Keeper), Is.False, "the Hexmother's floor");
            Assert.That(BossCatalog.WakesUltimate(30, Keeper), Is.False, "the Keeper's own floor");
            Assert.That(BossCatalog.WakesUltimate(17, Keeper), Is.False, "no boss on this floor");
        }

        [Test]
        public void He_wakes_once_per_run()
        {
            var both = new[] { BossId.FirstKeeper, BossId.UltimateGalio };
            Assert.That(BossCatalog.WakesUltimate(18, both), Is.False);
            Assert.That(BossCatalog.WakesUltimate(33, both), Is.False);
            Assert.That(BossCatalog.WakesUltimate(33, new HashSet<BossId>(Keeper)), Is.True, "walked past on floor 18, he waits on 33");
        }

        [Test]
        public void A_den_run_meets_him_on_floor_18_after_the_First_Keeper()
        {
            var sim = From(18, 7, BossId.FirstKeeper);
            var boss = BossOf(sim);

            Assert.That(boss.EnemyId, Is.EqualTo("ultimate-galio"));
            Assert.That(boss.Encounter.Boss, Is.EqualTo(BossId.UltimateGalio));
            Assert.That(boss.Encounter.Floor, Is.EqualTo(18));
            Assert.That(boss.Encounter.PhaseCount, Is.EqualTo(4));
            Assert.That(boss.Kind, Is.EqualTo(EnemyKind.Galio));
            Assert.That(boss.Encounter.Enemy.Name, Is.EqualTo("Ultimate Gabalio"));
            Assert.That(sim.Stats.EnemiesMet, Has.Member("ultimate-galio"));
            Assert.That(sim.Stats.EnemiesMet, Has.No.Member("galio"));
        }

        [Test]
        public void Beating_him_is_credited_to_him_and_not_to_Galio()
        {
            var sim = From(18, 7, BossId.FirstKeeper);
            Assert.That(BossOf(sim).Won, Is.True, "a perfect pilot beats him");
            Assert.That(sim.Stats.BossesDefeated, Is.EqualTo(new[] { BossId.FirstKeeper, BossId.UltimateGalio }));
            Assert.That(sim.Beat(BossId.Galio), Is.False);
        }

        [Test]
        public void Without_the_First_Keeper_floor_18_is_the_Gatekeeper_again()
        {
            var sim = From(18, 7);
            var boss = BossOf(sim);
            Assert.That(boss.EnemyId, Is.EqualTo("galio"));
            Assert.That(boss.Encounter.Boss, Is.EqualTo(BossId.Galio));
            Assert.That(sim.Stats.EnemiesMet, Has.No.Member("ultimate-galio"));
        }

        [Test]
        public void After_he_falls_the_later_Galio_floors_are_the_Gatekeepers()
        {
            var boss = BossOf(From(33, 9, BossId.FirstKeeper, BossId.UltimateGalio));
            Assert.That(boss.EnemyId, Is.EqualTo("galio"));
            Assert.That(boss.Encounter.Boss, Is.EqualTo(BossId.Galio));
        }

        [Test]
        public void A_run_that_beats_the_First_Keeper_on_15_finds_him_on_18()
        {
            var sim = RunSimulator.Simulate(new RunSetup(Late, 3) { StartFloor = 13 }, PilotSkill.Perfect, BotPolicy.Pushing(18), 3, true);
            var bosses = sim.Encounters.Where(e => e.IsBoss).ToList();
            Assert.That(bosses.Select(e => e.Encounter.Floor).ToArray(), Is.EqualTo(new[] { 15, 18 }));
            Assert.That(bosses.Select(e => e.EnemyId).ToArray(), Is.EqualTo(new[] { "first-keeper", "ultimate-galio" }));
        }

        [Test]
        public void Only_the_den_hides_him()
        {
            var den = new Run(new RunSetup(Late, 1));
            var daily = new Run(new RunSetup(Late, 1, GameModeId.DailyDen));
            var classic = new Run(new RunSetup(Late, 1, GameModeId.Classic));
            var rush = new Run(new RunSetup(Late, 1, GameModeId.BossRush));
            var gauntlet = new Run(new RunSetup(Late, 1, GameModeId.Gauntlet));
            var firstEdition = new Run(HeroLoadout.Default, new SeededRandom(1));
            foreach (var run in new[] { den, daily, classic, rush, gauntlet, firstEdition })
            {
                Assert.That(run.WakesUltimate(18), Is.False, run.Mode + ": the Keeper still stands");
                run.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            }

            Assert.That(den.WakesUltimate(18), Is.True);
            Assert.That(den.WakesUltimate(17), Is.False);
            Assert.That(den.WakesUltimate(21), Is.False);
            Assert.That(daily.WakesUltimate(18), Is.True, "the Daily Den is the den");
            Assert.That(classic.WakesUltimate(18), Is.False, "Classic keeps the original rules");
            Assert.That(rush.WakesUltimate(18), Is.False);
            Assert.That(gauntlet.WakesUltimate(18), Is.False);
            Assert.That(firstEdition.WakesUltimate(18), Is.False);
            Assert.That(ModeCatalog.RulesFor(GameModeId.BossRush).BossRushSequence, Has.No.Member(BossId.UltimateGalio));
        }

        // ---------- The Codex keeps the secret ----------

        [Test]
        public void The_bestiary_lists_him_only_once_he_has_been_met()
        {
            var codex = new Codex();
            Assert.That(CodexKnowledge.IsListed(EnemyCatalog.UltimateGalio, codex), Is.False);
            Assert.That(CodexKnowledge.IsListed(EnemyCatalog.Galio, codex), Is.True, "an unmet enemy keeps its sealed row");
            Assert.That(CodexKnowledge.IsListed(EnemyCatalog.FirstKeeper, codex), Is.True);
            Assert.That(EnemyCatalog.All().Count(e => !CodexKnowledge.IsListed(e, codex)), Is.EqualTo(1), "he is the only secret");

            var sim = From(18, 7, BossId.FirstKeeper);
            codex.Absorb(sim.Stats);
            Assert.That(codex.HasMet("ultimate-galio"), Is.True);
            Assert.That(codex.Meetings(CodexKnowledge.EnemyKey("ultimate-galio")), Is.EqualTo(1));
            Assert.That(CodexKnowledge.IsListed(EnemyCatalog.UltimateGalio, codex), Is.True);
        }

        [Test]
        public void A_save_from_before_the_Codex_kept_count_still_lists_him_once_met()
        {
            var codex = new Codex();
            codex.Meet("ultimate-galio");
            Assert.That(CodexKnowledge.IsListed(EnemyCatalog.UltimateGalio, codex), Is.True);
        }

        [Test]
        public void His_bestiary_entry_opens_with_how_he_woke()
        {
            var facts = CodexKnowledge.Facts(EnemyCatalog.UltimateGalio, 1);
            Assert.That(facts[0].Known, Is.True);
            Assert.That(facts[0].Text, Is.EqualTo("Ultimate Gabalio, woken by the First Keeper's fall."));
        }

        [Test]
        public void He_has_a_lesson_of_his_own_kept_off_the_list_of_lessons()
        {
            var lesson = LessonCatalog.For(BossId.UltimateGalio);
            Assert.That(lesson, Is.Not.Null);
            Assert.That(lesson.Kind, Is.EqualTo(LessonKind.Boss));
            Assert.That(lesson.Boss, Is.EqualTo(BossId.UltimateGalio), "the game draws this boss beside the lesson");
            Assert.That(lesson.Id, Is.EqualTo("boss:UltimateGalio"));
            Assert.That(lesson.Title, Is.EqualTo("Ultimate Gabalio"));
            Assert.That(string.IsNullOrEmpty(lesson.Verb), Is.False);
            Assert.That(lesson.Lines.Count >= 2 && lesson.Lines.Count <= 3, Is.True);
            foreach (string line in lesson.Lines) Assert.That(line.Length > 0 && line.Length <= 120, Is.True, line);

            Assert.That(LessonCatalog.Get(lesson.Id), Is.SameAs(lesson));
            Assert.That(LessonCatalog.Secrets.Contains(lesson), Is.True);
            Assert.That(LessonCatalog.All.Contains(lesson), Is.False, "the list of lessons would give him away");
            Assert.That(LessonCatalog.All.Any(l => l.Kind == LessonKind.Boss || l.Boss.HasValue), Is.False);
            foreach (var other in new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight, BossId.FirstKeeper })
            {
                Assert.That(LessonCatalog.For(other), Is.Null, other + " is taught by the Bosses lesson alone");
            }
        }

        [Test]
        public void The_Codex_lists_his_lesson_only_once_the_family_has_read_it()
        {
            var lesson = LessonCatalog.For(BossId.UltimateGalio);
            var family = Progression.NewGame(new SeededRandom(3));
            var before = CodexKnowledge.ListedLessons(family.Codex);
            Assert.That(before.Count, Is.EqualTo(LessonCatalog.All.Count));
            Assert.That(before.Contains(lesson), Is.False);

            family.MarkLearned(lesson);
            var after = CodexKnowledge.ListedLessons(family.Codex);
            Assert.That(after.Count, Is.EqualTo(LessonCatalog.All.Count + 1));
            Assert.That(after[after.Count - 1], Is.SameAs(lesson), "after every lesson that was always listed");

            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.HasLearned(lesson), Is.True);
            Assert.That(CodexKnowledge.ListedLessons(loaded.Codex).Contains(lesson), Is.True);
        }

        [Test]
        public void The_Codex_learns_him_like_a_boss_and_knows_all_four_phases()
        {
            Assert.That(CodexKnowledge.Needed(EnemyCatalog.UltimateGalio), Is.EqualTo(CodexKnowledge.BossMeetings));
            Assert.That(CodexKnowledge.Moves(EnemyCatalog.UltimateGalio), Is.EqualTo(BossCatalog.Get(BossId.UltimateGalio).AllMoves));
            Assert.That(CodexKnowledge.Moves(EnemyCatalog.UltimateGalio), Has.Member(PatternId.Shadow), "the fourth phase's move");
            Assert.That(CodexKnowledge.Moves(EnemyCatalog.Galio), Is.EqualTo(BossCatalog.Get(BossId.Galio).AllMoves));
        }

        // ---------- The reward ----------

        private static RunReport Report(params BossId[] beaten)
        {
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 18 };
            report.Stats.BossesDefeated.AddRange(beaten);
            return report;
        }

        [Test]
        public void The_Last_Gate_keeps_its_appended_place_and_does_not_name_him()
        {
            var feat = FeatCatalog.Get(FeatId.BeatUltimateGalio);
            // Appended after the 24 first feats; the shiny feats came after it, so saved feats keep their place.
            Assert.That((int)FeatId.BeatUltimateGalio, Is.EqualTo(24));
            Assert.That(FeatCatalog.All[24], Is.SameAs(feat), "appended: saved feats keep their place");
            Assert.That(feat.Name, Is.EqualTo("The Last Gate"));
            Assert.That(feat.RewardGold, Is.EqualTo(3000));
            Assert.That(feat.RewardGold, Is.GreaterThan(FeatCatalog.All.Where(f => f != feat).Max(f => f.RewardGold)), "the richest feat");
            Assert.That(feat.Description.Contains("Galio"), Is.False, feat.Description);
            Assert.That(feat.Description.Contains("Ultimate"), Is.False, feat.Description);

            var family = new FamilyState(1, 0, null, null, null, 0);
            Assert.That(FeatTracker.IsMet(feat, Report(BossId.Galio, BossId.FirstKeeper, BossId.Galio), family), Is.False, "the Gatekeeper twice is not him");
            Assert.That(FeatTracker.IsMet(feat, Report(BossId.FirstKeeper, BossId.UltimateGalio), family), Is.True);
        }

        [Test]
        public void Beating_him_pays_the_feat_once_and_brings_no_heirloom()
        {
            Assert.That(HeirloomCatalog.ForBoss(BossId.UltimateGalio), Is.Null);
            Assert.That(HeirloomCatalog.All.Any(h => h.Source == BossId.UltimateGalio), Is.False);

            var progression = Progression.NewGame(new SeededRandom(21));
            var first = progression.Record(Report(BossId.FirstKeeper, BossId.UltimateGalio));
            Assert.That(first.NewHeirlooms, Is.EqualTo(new[] { HeirloomId.KeepersLantern }), "the Keeper's, nothing of his");
            Assert.That(first.NewFeats, Has.Member(FeatId.BeatUltimateGalio));
            Assert.That(first.FeatGold, Is.EqualTo(first.NewFeats.Sum(f => FeatCatalog.Get(f).RewardGold)));
            Assert.That(first.Story.Contains("Ultimate Gabalio"), Is.True, first.Story);
            Assert.That(progression.Stats.HasBeaten(BossId.UltimateGalio), Is.True);
            Assert.That(progression.Stats.HasBeaten(BossId.Galio), Is.False);

            progression.OfferChildren(new SeededRandom(2));
            progression.ChooseHeir(0);
            var second = progression.Record(Report(BossId.FirstKeeper, BossId.UltimateGalio));
            Assert.That(second.NewFeats, Has.No.Member(FeatId.BeatUltimateGalio));
            Assert.That(second.NewHeirlooms, Is.Empty);
        }

        [Test]
        public void A_save_remembers_him_by_name()
        {
            var progression = Progression.NewGame(new SeededRandom(21));
            int founder = progression.Bloodline.Current.Id;
            progression.Record(Report(BossId.FirstKeeper, BossId.UltimateGalio));

            var save = progression.ToSaveData();
            Assert.That(save.stats.bossesBeaten, Has.Member("UltimateGalio"));
            var loaded = new Progression(save);
            Assert.That(loaded.Stats.HasBeaten(BossId.UltimateGalio), Is.True);
            Assert.That(loaded.Feats.Has(FeatId.BeatUltimateGalio), Is.True);
            Assert.That(loaded.Bloodline.Get(founder).BossesDefeated, Has.Member(BossId.UltimateGalio));
        }
    }
}
