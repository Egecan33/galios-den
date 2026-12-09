using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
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
    /// <summary>The Pact of Damnation: its catalog, its effects on the hero and the den, its unlocks, bounties, records and save.</summary>
    public sealed class PactTests
    {
        private static readonly BossId[] AllBosses = { BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight, BossId.FirstKeeper };

        private static Pact Sworn(PactConditionId id, int rank = 1) => new Pact().With(id, rank);

        private static HeroProfile Knight(Pact pact, GameModeId mode = GameModeId.Bloodline) =>
            SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FullManor(), PactReport.AllHeirlooms, null, mode, SimFamilies.MaxGear(), pact);

        private static RunReport Beat(Pact pact, params BossId[] bosses)
        {
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 6, Pact = pact ?? new Pact() };
            report.Stats.BossesDefeated.AddRange(bosses);
            return report;
        }

        private static void NextHeir(Progression family, int seed = 2)
        {
            family.OfferChildren(new SeededRandom((ulong)seed));
            family.ChooseHeir(0);
        }

        /// <summary>A family that has felled the given bosses, with an heir ready.</summary>
        private static Progression Veteran(params BossId[] bosses)
        {
            var family = Progression.NewGame(new SeededRandom(5));
            family.Pact.Opened = true;
            family.Record(Beat(null, bosses));
            NextHeir(family);
            return family;
        }

        // The catalog.

        [Test]
        public void The_pact_has_twenty_conditions_of_one_to_four_ranks_worth_fifty_Blight()
        {
            Assert.That(PactCatalog.Count, Is.EqualTo(20));
            Assert.That(PactCatalog.MaxBlight, Is.EqualTo(50));
            Assert.That(PactCatalog.All.Select(c => c.Name).Distinct().Count(), Is.EqualTo(20));
            for (int i = 0; i < PactCatalog.Count; i++)
            {
                var condition = PactCatalog.All[i];
                Assert.That((int)condition.Id, Is.EqualTo(i));
                Assert.That(condition.MaxRank, Is.InRange(1, 4), condition.Name);
                Assert.That(string.IsNullOrEmpty(condition.Flavor), Is.False, condition.Name);
                for (int rank = 1; rank <= condition.MaxRank; rank++)
                {
                    Assert.That(condition.Ranks[rank - 1].Points, Is.GreaterThan(0), condition.Name);
                    Assert.That(condition.RuleAt(rank).Length, Is.InRange(8, 80), condition.Name + " " + rank);
                }
            }
        }

        [Test]
        public void Every_boss_unlocks_conditions_starting_with_the_Gatekeeper()
        {
            foreach (var boss in AllBosses) Assert.That(PactCatalog.UnlockedBy(boss).Count(), Is.GreaterThanOrEqualTo(2), boss.ToString());
            Assert.That(PactCatalog.All.Sum(c => c.MaxPoints), Is.EqualTo(PactCatalog.MaxBlight));
            Assert.That(PactRules.MaxBlight(new BossId[0]), Is.Zero);
            int galio = PactRules.MaxBlight(new[] { BossId.Galio });
            int two = PactRules.MaxBlight(new[] { BossId.Galio, BossId.Hexmother });
            Assert.That(galio, Is.GreaterThan(0).And.LessThan(two));
            Assert.That(PactRules.MaxBlight(AllBosses), Is.EqualTo(PactCatalog.MaxBlight));
        }

        [Test]
        public void A_pact_counts_its_Blight_and_round_trips_as_text()
        {
            var pact = new Pact().With(PactConditionId.WhettedFangs, 2).With(PactConditionId.StoneSkin, 1).With(PactConditionId.ColdHearth, 9);
            Assert.That(pact.Rank(PactConditionId.ColdHearth), Is.EqualTo(2), "ranks clamp to the last");
            Assert.That(pact.Blight, Is.EqualTo(2 + 1 + 4));
            Assert.That(Pact.Parse(pact.ToCode()).Blight, Is.EqualTo(pact.Blight));
            Assert.That(Pact.Parse(pact.ToCode()).ToCode(), Is.EqualTo(pact.ToCode()));
            Assert.That(Pact.Parse("WhettedFangs:2, nonsense, StoneSkin:x, :3").Blight, Is.EqualTo(2), "bad entries are skipped");
            Assert.That(pact.With(PactConditionId.WhettedFangs, 0).IsSworn(PactConditionId.WhettedFangs), Is.False);
            Assert.That(new Pact().IsEmpty && new Pact().Blight == 0, Is.True);
        }

        [Test]
        public void The_standard_pact_reaches_every_Blight_exactly()
        {
            for (int blight = 0; blight <= PactCatalog.MaxBlight; blight++) Assert.That(PactRules.Standard(blight).Blight, Is.EqualTo(blight));
            var galioOnly = PactRules.Standard(50, id => PactCatalog.Get(id).UnlockedBy == BossId.Galio);
            Assert.That(galioOnly.Blight, Is.EqualTo(PactRules.MaxBlight(new[] { BossId.Galio })));
        }

        // Modes.

        [Test]
        public void Bloodline_Boss_Rush_and_Gauntlet_take_the_pact_and_only_Bloodline_pays_bounties()
        {
            foreach (GameModeId mode in Enum.GetValues(typeof(GameModeId)))
            {
                bool takes = mode == GameModeId.Bloodline || mode == GameModeId.BossRush || mode == GameModeId.Gauntlet;
                Assert.That(PactRules.Applies(mode), Is.EqualTo(takes), mode.ToString());
                Assert.That(PactRules.PaysBounties(mode), Is.EqualTo(mode == GameModeId.Bloodline), mode.ToString());
            }

            var harsh = PactRules.Standard(20);
            foreach (var mode in new[] { GameModeId.DailyDen, GameModeId.TrainingYard, GameModeId.Classic })
            {
                var profile = Knight(harsh, mode);
                Assert.That(profile.Blight, Is.Zero, mode.ToString());
                Assert.That(profile.Pact.IsEmpty, Is.True, mode.ToString());
            }
        }

        // Effects on the hero and the den.

        [Test]
        public void Each_condition_changes_the_profile_it_names()
        {
            var plain = Knight(new Pact());
            Assert.That(Knight(Sworn(PactConditionId.WhettedFangs, 3)).EnemyDamageScale, Is.EqualTo(plain.EnemyDamageScale * 1.18).Within(1e-9));
            Assert.That(Knight(Sworn(PactConditionId.BloatedFlesh, 2)).EnemyHpScale, Is.EqualTo(plain.EnemyHpScale * 1.16).Within(1e-9));
            Assert.That(Knight(Sworn(PactConditionId.BitterDraughts, 1)).StartingHealthPotions, Is.EqualTo(plain.StartingHealthPotions - 1));
            Assert.That(Knight(Sworn(PactConditionId.BitterDraughts, 3)).PotionHealScale, Is.EqualTo(plain.PotionHealScale * 0.5).Within(1e-9));
            Assert.That(Knight(Sworn(PactConditionId.WitheredHeir, 2)).MaxHp, Is.LessThan(plain.MaxHp * 0.9));
            Assert.That(Knight(Sworn(PactConditionId.QuickenedPulse, 2)).PatternSpeedScale, Is.EqualTo(plain.PatternSpeedScale * 1.06).Within(1e-9));
            Assert.That(Knight(Sworn(PactConditionId.NarrowPath, 3)).Timing.GoodScale, Is.EqualTo(plain.Timing.GoodScale * 0.85).Within(1e-9));
            var veiled = Knight(Sworn(PactConditionId.VeiledDen));
            Assert.That(veiled.Timing.AlwaysFadeRings && veiled.Timing.DecoyChance >= PactTuning.FalseRingChance, Is.True);
            var rusted = Knight(Sworn(PactConditionId.RustAndRot));
            Assert.That(rusted.MaxHp, Is.LessThan(plain.MaxHp));
            Assert.That(rusted.AttackBonus, Is.LessThan(plain.AttackBonus));
            Assert.That(Knight(Sworn(PactConditionId.StoneSkin, 2)).GoodBlowScale, Is.EqualTo(0.45));
            Assert.That(plain.HasGatekey, Is.True);
            Assert.That(Knight(Sworn(PactConditionId.SleepingRelics)).HasGatekey, Is.False, "the heirlooms sleep");
            Assert.That(Knight(Sworn(PactConditionId.EndlessLitany, 2)).ComboLengthBonus, Is.EqualTo(plain.ComboLengthBonus + 2));
            var cold = Knight(Sworn(PactConditionId.ColdHearth, 2));
            Assert.That(cold.MaxHp < plain.MaxHp && cold.AttackBonus < plain.AttackBonus && cold.StartingHealthPotions < plain.StartingHealthPotions, Is.True);
            Assert.That(Knight(Sworn(PactConditionId.ColdHearth, 1)).MaxHp, Is.EqualTo(plain.MaxHp), "rank 1 leaves the Forge burning");
        }

        [Test]
        public void Tainted_Blood_adds_a_burden_that_pays_no_gold()
        {
            var plain = Knight(new Pact());
            var tainted = Knight(Sworn(PactConditionId.TaintedBlood));
            Assert.That(tainted.PactBurden.HasValue, Is.True);
            Assert.That(plain.PactBurden.HasValue, Is.False);
            Assert.That(tainted.RunGoldScale, Is.LessThanOrEqualTo(plain.RunGoldScale + PactRules.GoldBonus(2) + 1e-9));
        }

        [Test]
        public void The_Gates_Toll_keeps_a_share_and_the_Sealed_Gate_shuts_after_a_boss()
        {
            Assert.That(PactRules.GateKeeps(Sworn(PactConditionId.GateToll, 2)), Is.EqualTo(0.7));
            bool tolled = false;
            bool sealedSeen = false;
            for (ulong seed = 1; seed <= 30 && !(tolled && sealedSeen); seed++)
            {
                var pact = new Pact().With(PactConditionId.GateToll, 2).With(PactConditionId.SealedGate, 1);
                var run = RunSimulator.Simulate(new RunSetup(Knight(pact), seed), PilotSkill.Perfect, BotPolicy.Pushing(7), seed, watch: (r, d) =>
                {
                    if (r.Phase == RunPhase.FloorCleared && Rules.Balance.IsBossFloor(r.Floor))
                    {
                        Assert.That(r.GateSealed && !r.CanEscape, Is.True, "sealed on floor " + r.Floor);
                        sealedSeen = true;
                    }
                });
                if (run.Outcome == RunOutcome.Escaped && run.Report.GateToll > 0)
                {
                    tolled = true;
                    double kept = run.Report.GoldCarried / (double)(run.Report.GoldCarried + run.Report.GateToll);
                    Assert.That(kept, Is.EqualTo(0.7).Within(0.02));
                }
            }

            Assert.That(tolled, Is.True, "some escape paid the toll");
        }

        [Test]
        public void Pact_free_seeds_replay_exactly_as_before()
        {
            var a = RunSimulator.Simulate(new RunSetup(Knight(new Pact()), 9), PilotSkill.Human, BotPolicy.Pushing(10), 9);
            var b = RunSimulator.Simulate(new RunSetup(Knight(null), 9), PilotSkill.Human, BotPolicy.Pushing(10), 9);
            Assert.That(a.Floor, Is.EqualTo(b.Floor));
            Assert.That(a.Report.GoldCarried, Is.EqualTo(b.Report.GoldCarried));
        }

        [Test]
        public void Bots_run_under_every_condition_at_its_last_rank()
        {
            foreach (var condition in PactCatalog.All)
            {
                var run = RunSimulator.Simulate(new RunSetup(Knight(Sworn(condition.Id, condition.MaxRank)), 3), PilotSkill.Human, BotPolicy.Pushing(10), 3);
                Assert.That(run.Report.Blight, Is.EqualTo(condition.MaxPoints), condition.Name);
            }

            var all = RunSimulator.Simulate(new RunSetup(Knight(PactRules.Standard(PactCatalog.MaxBlight)), 4), PilotSkill.Perfect, BotPolicy.Pushing(15), 4);
            Assert.That(all.Report.Blight, Is.EqualTo(PactCatalog.MaxBlight));
        }

        [Test]
        public void Sands_cost_health_once_the_floor_runs_long_and_say_so()
        {
            bool bitten = false;
            for (ulong seed = 1; seed <= 10 && !bitten; seed++)
            {
                var profile = Knight(new Pact().With(PactConditionId.Hourglass, 2).With(PactConditionId.BloatedFlesh, 3).With(PactConditionId.StoneSkin, 2));
                RunSimulator.Simulate(new RunSetup(profile, seed), PilotSkill.Human, BotPolicy.Pushing(10), seed, watch: (run, duel) =>
                {
                    Assert.That(run.SandSeconds, Is.EqualTo(70));
                    duel.EventRaised += e =>
                    {
                        if (e.Kind == DuelEventKind.HeroHit && e.Source == BlowSource.Sand)
                        {
                            Assert.That(run.SandRanOut, Is.True);
                            bitten = true;
                        }
                    };
                });
            }

            Assert.That(bitten, Is.True);
        }

        [Test]
        public void Wardens_Wrath_teaches_each_boss_a_different_move()
        {
            Assert.That(AllBosses.Select(PactRules.WardenMove).Distinct().Count(), Is.EqualTo(AllBosses.Length));
        }

        // Rewards.

        [Test]
        public void Blight_shifts_loot_rarer_and_scores_higher_within_caps()
        {
            var weights = new[] { 60, 25, 10, 4, 1 };
            var shifted = PactRules.ShiftWeights(weights, PactRules.LootShift(10));
            Assert.That(shifted[0] / (double)shifted.Sum(), Is.LessThan(weights[0] / (double)weights.Sum()), "fewer Commons");
            Assert.That(shifted[4] / (double)shifted.Sum(), Is.GreaterThan(weights[4] / (double)weights.Sum()), "more Legendaries");
            Assert.That(PactRules.ShiftWeights(weights, 0), Is.EqualTo(weights));
            Assert.That(PactRules.ScoreMultiplier(12), Is.EqualTo(2.2).Within(1e-9));
            Assert.That(PactRules.ScoreWithBlight(1000, 5), Is.EqualTo(1500));
            Assert.That(PactRules.GoldBonus(100), Is.EqualTo(PactTuning.GoldBonusCap));
            Assert.That(Knight(PactRules.Standard(10)).RunGoldScale, Is.GreaterThan(Knight(new Pact()).RunGoldScale));
        }

        [Test]
        public void Bounties_pay_once_per_boss_per_threshold()
        {
            var family = Veteran(AllBosses);
            Assert.That(family.Swear(PactRules.Standard(9)), Is.True);
            int wallet = family.Wallet;
            int shards = family.Gear.Shards;
            var summary = family.Record(Beat(family.SwornPact, BossId.Galio, BossId.Hexmother));
            var expected = PactRules.Bounty(BossId.Galio, 8);
            Assert.That(summary.Bounties.Select(b => b.Boss), Is.EquivalentTo(new[] { BossId.Galio, BossId.Hexmother }));
            Assert.That(summary.Bounties.All(b => b.Threshold == 8), Is.True);
            Assert.That(family.Gear.Shards - shards, Is.EqualTo(summary.Bounties.Sum(b => b.Shards)));
            Assert.That(family.Wallet - wallet, Is.GreaterThanOrEqualTo(summary.Bounties.Sum(b => b.Gold)));
            Assert.That(expected.Gold, Is.EqualTo(52));
            Assert.That(summary.Blight, Is.EqualTo(9));
            Assert.That(family.Pact.HasClaimed(BossId.Galio, 8), Is.True);

            NextHeir(family, 3);
            var again = family.Record(Beat(family.SwornPact, BossId.Galio));
            Assert.That(again.Bounties, Is.Empty, "the same boss at the same threshold pays once");
            Assert.That(family.Pact.OpenBounties(9).Any(b => b.Boss == BossId.Galio), Is.False);
            Assert.That(family.Pact.OpenBounties(10).Any(b => b.Boss == BossId.Galio && b.Threshold == 10), Is.True);

            NextHeir(family, 4);
            family.Swear(PactRules.Standard(10));
            var higher = family.Record(Beat(family.SwornPact, BossId.Galio));
            Assert.That(higher.Bounties.Single().Threshold, Is.EqualTo(10));
        }

        [Test]
        public void Bounties_and_milestones_pay_Sigils_through_the_live_reward_door_uncapped()
        {
            var family = Veteran(AllBosses);
            family.Clock = Live.FixedClock.On(2026, 12, 9);
            Assert.That(family.Swear(PactRules.Standard(50)), Is.True);
            var summary = family.Record(Beat(family.SwornPact, AllBosses));
            Assert.That(summary.Bounties.Count, Is.EqualTo(AllBosses.Length));
            Assert.That(summary.NewMilestones.Count, Is.EqualTo(PactRules.AllMilestones.Count));

            var pactLines = family.Live.Ledger.Lines.Where(l => l.Source == Live.RewardSource.Pact).ToList();
            int bountySigils = summary.Bounties.Sum(b => b.Sigils);
            int milestoneSigils = PactRewards.MilestoneSigils * summary.NewMilestones.Count;
            Assert.That(pactLines.All(l => l.Kind == Live.RewardKind.Sigils), Is.True, "the pact pays only Sigils through the reward door");
            Assert.That(pactLines.Sum(l => l.Amount), Is.EqualTo(bountySigils + milestoneSigils));

            // One run at Blight 50 pays more than the daily cap: the pact is a one-time track, so nothing is cut.
            Assert.That(bountySigils + milestoneSigils, Is.GreaterThan(Live.RewardCaps.SigilsPerDay));
            Assert.That(family.Live.Sigils, Is.GreaterThanOrEqualTo(bountySigils + milestoneSigils));

            // Modest next to the live economy: every bounty of every boss (the secret one too) and every milestone pay less than a daily player's month (about 590).
            int lifetime = PactRewards.MilestoneSigils * PactRules.AllMilestones.Count;
            foreach (BossId boss in Enum.GetValues(typeof(BossId)))
            {
                foreach (int t in new[] { 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 25, 30, 35, 40, 45, 50 }) lifetime += PactRules.Bounty(boss, t).Sigils;
            }

            Assert.That(lifetime, Is.LessThan(590));
        }

        [Test]
        public void An_open_board_score_carries_the_runs_real_Blight()
        {
            var family = Veteran(AllBosses);
            family.Swear(PactRules.Standard(12));
            var report = Beat(family.SwornPact, BossId.Galio);
            var summary = family.Record(report);
            Assert.That(Live.LiveScore.BlightOf(summary), Is.EqualTo(12));
            Assert.That(Live.LiveScore.Open(report, summary), Is.EqualTo(Live.LiveScore.Open(report.Stats.FloorsCleared, report.Floor, report.Stats.DistinctBossesDefeated, report.GoldCarried, 12)));
            Assert.That(Live.LiveScore.BlightOf(new RunSummary()), Is.EqualTo(0));
        }

        [Test]
        public void Boss_Rush_under_a_pact_pays_no_bounty()
        {
            var family = Veteran(AllBosses);
            family.Swear(PactRules.Standard(10));
            var report = Beat(family.SwornPact, BossId.Galio);
            report.Mode = GameModeId.BossRush;
            Assert.That(family.Record(report).Bounties, Is.Empty);
        }

        [Test]
        public void The_pact_opens_for_good_with_the_third_boss_in_a_Bloodline_run()
        {
            Assert.That(PactRules.OpeningBoss, Is.EqualTo(BossId.Colossus));
            Assert.That(BossCatalog.All[2].Id, Is.EqualTo(PactRules.OpeningBoss), "the third boss in den order");
            var family = Progression.NewGame(new SeededRandom(3));
            family.Record(Beat(null, BossId.Galio, BossId.Hexmother));
            Assert.That(family.PactOpen, Is.False, "two bosses are not enough");
            Assert.That(family.MaxBlight, Is.Zero);
            Assert.That(family.IsPactUnlocked(PactConditionId.WhettedFangs), Is.False);
            NextHeir(family);

            var rush = Beat(null, BossId.Colossus);
            rush.Mode = GameModeId.BossRush;
            Assert.That(family.Record(rush).PactOpened, Is.False, "only a Bloodline kill counts");
            Assert.That(family.PactOpen, Is.False);

            var summary = family.Record(Beat(null, BossId.Colossus));
            Assert.That(summary.PactOpened, Is.True);
            Assert.That(family.PactOpen && family.IsPactUnlocked(PactConditionId.WhettedFangs), Is.True);
            NextHeir(family);
            Assert.That(family.Record(Beat(null, BossId.Colossus)).PactOpened, Is.False, "it opens once");

            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.PactOpen, Is.True, "the save remembers it");
        }

        [Test]
        public void An_old_save_opens_the_pact_only_with_the_third_boss_or_pact_progress()
        {
            var galioOnly = Progression.NewGame(new SeededRandom(3));
            galioOnly.Record(Beat(null, BossId.Galio));
            var data = galioOnly.ToSaveData();
            data.pact.opened = 0;
            Assert.That(new Progression(data).PactOpen, Is.False, "an old save that only felled Gabalio is closed");

            var colossus = Progression.NewGame(new SeededRandom(3));
            colossus.Record(Beat(null, BossId.Galio, BossId.Hexmother, BossId.Colossus));
            data = colossus.ToSaveData();
            data.pact.opened = 0;
            Assert.That(new Progression(data).PactOpen, Is.True, "an old save past the Colossus is open");

            var sworn = Progression.NewGame(new SeededRandom(3));
            sworn.Record(Beat(null, BossId.Galio));
            data = sworn.ToSaveData();
            data.pact.opened = 0;
            data.pact.highestBlight = 2;
            Assert.That(new Progression(data).PactOpen, Is.True, "a family with pact progress keeps it");

            data.pact.highestBlight = 0;
            data.pact.bounties.Add(PactRules.BountyKey(BossId.Galio, 2));
            Assert.That(new Progression(data).PactOpen, Is.True, "a claimed bounty keeps it open");

            data = sworn.ToSaveData();
            data.pact = null;
            Assert.That(new Progression(data).PactOpen, Is.False, "a save from before the pact is closed");
        }

        [Test]
        public void Records_milestones_and_unlocks_are_noted_on_the_summary()
        {
            var family = Progression.NewGame(new SeededRandom(8));
            Assert.That(family.PactOpen, Is.False);
            Assert.That(family.Swear(PactRules.Standard(4)), Is.False, "no pact before the Bone Colossus falls");
            var gatekeeper = family.Record(Beat(null, BossId.Galio));
            Assert.That(gatekeeper.PactOpened, Is.False, "Gabalio no longer opens the pact");
            Assert.That(gatekeeper.ConditionsUnlocked, Is.Empty, "a closed pact unlocks nothing to show");
            NextHeir(family);
            var first = family.Record(Beat(null, BossId.Colossus));
            Assert.That(first.PactOpened, Is.True);
            Assert.That(family.PactOpen, Is.True);
            NextHeir(family);

            Assert.That(family.Swear(PactRules.Standard(50)), Is.True);
            Assert.That(family.SwornPact.Blight, Is.EqualTo(family.MaxBlight), "locked conditions fall away");
            Assert.That(family.SetPactRank(PactConditionId.ColdHearth, 1), Is.False);
            family.ClearPact();
            Assert.That(family.SwornPact.IsEmpty, Is.True);
            family.Swear(PactRules.Standard(8, family.IsPactUnlocked));
            var heir = family.Bloodline.Current;
            var summary = family.Record(Beat(family.SwornPact, BossId.Galio));
            Assert.That(summary.NewRecords, Is.EquivalentTo(new[] { BossId.Galio }));
            Assert.That(family.Pact.Record(heir.Class, BossId.Galio), Is.EqualTo(8));
            Assert.That(summary.NewMilestones.Select(m => m.Blight), Is.EquivalentTo(new[] { 4, 8 }));
            Assert.That(family.Pact.Title, Is.EqualTo("Bitter-Sworn"));
            Assert.That(family.Pact.HighestBlight, Is.EqualTo(8));
        }

        [Test]
        public void The_save_remembers_the_pact_and_old_saves_load_empty()
        {
            var family = Veteran(AllBosses);
            family.Swear(PactRules.Standard(12));
            family.Record(Beat(family.SwornPact, BossId.Colossus));
            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.SwornPact.ToCode(), Is.EqualTo(family.SwornPact.ToCode()));
            Assert.That(loaded.Pact.HasClaimed(BossId.Colossus, 12), Is.True);
            Assert.That(loaded.Pact.HighestBlight, Is.EqualTo(12));
            Assert.That(loaded.Pact.MilestoneIds, Is.EquivalentTo(family.Pact.MilestoneIds));
            Assert.That(loaded.Pact.RecordEntries(), Is.EquivalentTo(family.Pact.RecordEntries()));

            var old = family.ToSaveData();
            old.pact = null;
            var fromOld = new Progression(old);
            Assert.That(fromOld.SwornPact.IsEmpty && fromOld.Pact.HighestBlight == 0, Is.True);
        }

        [Test]
        public void Rust_and_Rot_wears_gear_twice_as_fast()
        {
            Assert.That(PactRules.WearScale(Sworn(PactConditionId.RustAndRot)), Is.EqualTo(2));
            Assert.That(PactRules.WearScale(new Pact()), Is.EqualTo(1));
        }
    }
}
