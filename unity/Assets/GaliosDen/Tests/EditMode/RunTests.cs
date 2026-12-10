using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class EncounterFactoryTests
    {
        [Test]
        public void First_floor_only_has_common_enemies()
        {
            var random = new SeededRandom(3);
            for (int i = 0; i < 2000; i++)
            {
                var enemy = EncounterFactory.CreateEnemy(1, 1 + i % 5, 1 + i % 5, 0, random);
                Assert.That(enemy.Kind, Is.EqualTo(EnemyKind.Common).Or.EqualTo(EnemyKind.GoldRat));
            }
        }

        [Test]
        public void Deeper_floors_bring_monks_and_servants_at_about_the_stated_odds()
        {
            var random = new SeededRandom(11);
            var kinds = Enumerable.Range(0, 20000)
                .Select(_ => EncounterFactory.CreateEnemy(2, 1, 6, 0, random).Kind)
                .ToList();
            double monks = kinds.Count(k => k == EnemyKind.Monk) / (double)kinds.Count;
            double servants = kinds.Count(k => k == EnemyKind.Servant) / (double)kinds.Count;
            Assert.That(monks, Is.EqualTo(0.08).Within(0.01));
            Assert.That(servants, Is.EqualTo(0.10).Within(0.01));
        }

        [Test]
        public void Galio_holds_the_last_slot_of_boss_floors()
        {
            var random = new SeededRandom(5);
            Assert.That(EncounterFactory.CreateEnemy(3, 5, 15, 1, random), Is.InstanceOf<GatekeeperGalio>());
            Assert.That(EncounterFactory.CreateEnemy(3, 4, 14, 1, random), Is.Not.InstanceOf<GatekeeperGalio>());
            Assert.That(EncounterFactory.CreateEnemy(2, 5, 10, 1, random), Is.Not.InstanceOf<GatekeeperGalio>());
        }
    }

    public sealed class RunTests
    {
        private static Run NewRun(ulong seed = 1, HeroLoadout? loadout = null)
        {
            var run = new Run(loadout ?? HeroLoadout.Default, new SeededRandom(seed));
            run.Start();
            return run;
        }

        private static void KillCurrentEnemy(Run run)
        {
            while (run.Phase == RunPhase.Fighting)
            {
                run.ResolveStrike(StrikeJudgement.Perfect);
            }
        }

        private static void ClearFloor(Run run)
        {
            while (true)
            {
                KillCurrentEnemy(run);
                if (run.Phase != RunPhase.EnemyDefeated) break;
                run.NextEncounter();
            }
        }

        [Test]
        public void A_run_starts_on_floor_one_fighting_its_first_enemy()
        {
            var run = NewRun();
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fighting));
            Assert.That(run.Floor, Is.EqualTo(1));
            Assert.That(run.Slot, Is.EqualTo(1));
            Assert.That(run.Depth, Is.EqualTo(1));
            Assert.That(run.Current.Enemy, Is.Not.Null);
        }

        [Test]
        public void Perfect_strikes_never_hurt_the_hero()
        {
            var run = NewRun();
            ClearFloor(run);
            Assert.That(run.Hero.Hp, Is.EqualTo(run.Hero.MaxHp));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.FloorCleared));
            Assert.That(run.Kills, Is.EqualTo(Balance.FloorSize));
        }

        [Test]
        public void Missed_swings_hurt_and_can_end_the_run()
        {
            var run = NewRun();
            RunResult ended = null;
            run.Ended += result => ended = result;

            while (!run.IsOver)
            {
                var outcome = run.ResolveStrike(StrikeJudgement.Late);
                Assert.That(outcome.DamageTaken, Is.GreaterThan(0));
                Assert.That(outcome.DamageDealt, Is.Zero);
            }

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            Assert.That(ended, Is.Not.Null);
            Assert.That(ended.Outcome, Is.EqualTo(RunOutcome.Fallen));
        }

        [Test]
        public void Escaping_banks_the_gold()
        {
            var run = NewRun();
            ClearFloor(run);
            int gold = run.Gold;
            Assert.That(gold, Is.GreaterThanOrEqualTo(Balance.FloorSize * 10));

            var result = run.Escape();
            Assert.That(result.Outcome, Is.EqualTo(RunOutcome.Escaped));
            Assert.That(result.GoldBanked, Is.EqualTo(gold));
            Assert.That(result.GoldLost, Is.Zero);
        }

        [Test]
        public void Falling_loses_the_gold()
        {
            var run = NewRun();
            ClearFloor(run);
            int gold = run.Gold;
            run.Descend();
            while (!run.IsOver) run.ResolveStrike(StrikeJudgement.Whiff);

            Assert.That(run.Result.GoldBanked, Is.Zero);
            Assert.That(run.Result.GoldLost, Is.GreaterThanOrEqualTo(gold));
        }

        [Test]
        public void Floor_three_ends_with_galio_and_pays_the_boss_bonus()
        {
            var run = NewRun(seed: 99, loadout: new HeroLoadout(100000, 0, 0));
            var bosses = new List<Enemy>();
            run.EncounterStarted += e => { if (e.IsBoss) bosses.Add(e.Enemy); };

            ClearFloor(run);
            run.Descend();
            ClearFloor(run);
            run.Descend();
            int before = run.Gold;
            ClearFloor(run);

            Assert.That(bosses, Has.Count.EqualTo(1));
            Assert.That(run.BossesDefeated, Is.EqualTo(1));
            Assert.That(run.Gold - before, Is.GreaterThanOrEqualTo(Balance.GoldReward(EnemyKind.Galio, 3)));
        }

        [Test]
        public void Servant_count_feeds_galio_then_resets()
        {
            var run = NewRun(seed: 2024, loadout: new HeroLoadout(100000, 0, 0));
            GatekeeperGalio galio = null;
            int servantsBeforeGalio = 0;
            run.EncounterStarted += e =>
            {
                if (e.Enemy is GatekeeperGalio g) galio = g;
                else if (e.Enemy.Kind == EnemyKind.Servant) servantsBeforeGalio++;
            };

            for (int floor = 1; floor <= 3; floor++)
            {
                ClearFloor(run);
                if (floor < 3) run.Descend();
            }

            Assert.That(galio, Is.Not.Null);
            Assert.That(galio.ServantsMet, Is.EqualTo(servantsBeforeGalio));
            Assert.That(run.ServantsMet, Is.Zero);
        }

        [Test]
        public void Rage_doubles_a_landed_strike_and_reports_it()
        {
            var run = new Run(HeroLoadout.Default, TestRandom.AlwaysLow(percent: true));
            run.Start();
            run.Hero.Collect(new LootDrop(0, false, true));
            run.DrinkRagePotion();

            var outcome = run.ResolveStrike(StrikeJudgement.Good);
            Assert.That(outcome.Raged, Is.True);
            Assert.That(outcome.DamageDealt, Is.EqualTo(Math.Min(16, run.Current.Enemy.MaxHp)));
            Assert.That(run.Hero.RageCharges, Is.EqualTo(2));
        }

        [Test]
        public void Wrong_phase_actions_throw_instead_of_corrupting_state()
        {
            var run = NewRun();
            Assert.Throws<InvalidOperationException>(() => run.Descend());
            Assert.Throws<InvalidOperationException>(() => run.Escape());
            Assert.Throws<InvalidOperationException>(() => run.NextEncounter());
            Assert.Throws<InvalidOperationException>(() => run.Start());
        }

        [Test]
        public void Potions_are_refused_once_the_run_is_over()
        {
            var run = NewRun();
            while (!run.IsOver) run.ResolveStrike(StrikeJudgement.Late);
            Assert.That(run.DrinkHealthPotion().Refusal, Is.EqualTo(PotionRefusal.RunOver));
        }
    }

    public sealed class DuelTests
    {
        private const double Step = 1.0 / 60.0;

        private static (Run run, Duel duel) Start(ulong seed = 1)
        {
            var run = new Run(HeroLoadout.Default, new SeededRandom(seed));
            var duel = new Duel(run);
            run.Start();
            return (run, duel);
        }

        private static void AdvanceUntil(Duel duel, Func<bool> condition, double limit = 10)
        {
            double t = 0;
            while (!condition())
            {
                duel.Advance(Step);
                t += Step;
                if (t > limit) Assert.Fail("Condition never became true.");
            }
        }

        [Test]
        public void Taps_during_the_approach_are_ignored()
        {
            var (run, duel) = Start();
            Assert.That(duel.State, Is.EqualTo(DuelState.Approaching));
            Assert.That(duel.Tap(), Is.Null);
            Assert.That(run.Hero.Hp, Is.EqualTo(run.Hero.MaxHp));
        }

        [Test]
        public void The_windup_starts_after_the_approach()
        {
            var (_, duel) = Start();
            SwingPlan? started = null;
            duel.WindupStarted += plan => started = plan;
            AdvanceUntil(duel, () => duel.State == DuelState.WindingUp);
            Assert.That(started.HasValue, Is.True);
            Assert.That(started.Value.WindupSeconds, Is.EqualTo(Balance.WindupSeconds(1)).Within(1e-9));
        }

        [Test]
        public void A_tap_on_the_impact_is_perfect()
        {
            var (_, duel) = Start();
            AdvanceUntil(duel, () => duel.State == DuelState.WindingUp);
            AdvanceUntil(duel, () => duel.TimeToImpact <= 0);
            Assert.That(duel.Tap(), Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(duel.State, Is.EqualTo(DuelState.Recovering).Or.EqualTo(DuelState.Idle));
        }

        [Test]
        public void An_early_tap_whiffs()
        {
            var (run, duel) = Start();
            AdvanceUntil(duel, () => duel.State == DuelState.WindingUp);
            Assert.That(duel.Tap(), Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(run.Hero.Hp, Is.LessThan(run.Hero.MaxHp));
        }

        [Test]
        public void No_tap_means_the_swing_lands_late()
        {
            var (run, duel) = Start();
            StrikeOutcome? outcome = null;
            duel.Resolved += o => outcome = o;
            AdvanceUntil(duel, () => outcome.HasValue);
            Assert.That(outcome.Value.Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(run.Hero.Hp, Is.LessThan(run.Hero.MaxHp));
        }

        [Test]
        public void The_duel_goes_idle_when_the_enemy_falls_and_restarts_on_the_next()
        {
            var (run, duel) = Start();
            while (run.Phase == RunPhase.Fighting)
            {
                AdvanceUntil(duel, () => duel.State == DuelState.WindingUp && duel.TimeToImpact <= 0);
                duel.Tap();
            }

            Assert.That(duel.State, Is.EqualTo(DuelState.Idle));
            run.NextEncounter();
            Assert.That(duel.State, Is.EqualTo(DuelState.Approaching));
        }
    }

    public sealed class ProgressionTests
    {
        [Test]
        public void Upgrades_cost_gold_and_stop_at_their_max_level()
        {
            var progression = new Progression(new ProgressionSnapshot { wallet = 10000 });
            int bought = 0;
            while (progression.TryBuy(UpgradeType.Flask)) bought++;

            Assert.That(bought, Is.EqualTo(4));
            Assert.That(progression.IsMaxed(UpgradeType.Flask), Is.True);
            Assert.That(progression.NextCost(UpgradeType.Flask), Is.Null);
            Assert.That(progression.Wallet, Is.EqualTo(10000 - 100 - 450 - 1000 - 2200), "the Apothecary's prices");
        }

        [Test]
        public void Cannot_buy_without_gold()
        {
            var progression = new Progression();
            Assert.That(progression.TryBuy(UpgradeType.Sword), Is.False);
            Assert.That(progression.Level(UpgradeType.Sword), Is.Zero);
        }

        [Test]
        public void Loadout_reflects_upgrades()
        {
            var progression = new Progression(new ProgressionSnapshot { heartLevel = 2, flaskLevel = 1, swordLevel = 3 });
            var loadout = progression.CreateLoadout();
            Assert.That(loadout.MaxHp, Is.EqualTo(130));
            Assert.That(loadout.StartingHealthPotions, Is.EqualTo(4));
            Assert.That(loadout.SwordLevel, Is.EqualTo(3));
        }

        [Test]
        public void Recording_runs_banks_gold_and_tracks_the_best()
        {
            var progression = new Progression();
            Assert.That(progression.Record(new RunResult(RunOutcome.Escaped, 120, 0, 2, 10, 10, 0)), Is.True);
            Assert.That(progression.Record(new RunResult(RunOutcome.Fallen, 0, 300, 4, 18, 17, 1)), Is.False);

            Assert.That(progression.Wallet, Is.EqualTo(180), "the fall sent a fifth of its 300 home");
            Assert.That(progression.BestScore, Is.EqualTo(120));
            Assert.That(progression.DeepestFloor, Is.EqualTo(4));
            Assert.That(progression.Runs, Is.EqualTo(2));
        }
    }
}
