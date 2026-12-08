using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class CharacterTraitTests
    {
        [Test]
        public void Every_character_has_its_own_style_and_line()
        {
            var all = EnemyCatalog.All().ToList();
            foreach (var d in all)
            {
                Assert.That(d.Traits.Trait, Is.Not.Empty, d.Name);
                Assert.That(d.Traits.Tell, Is.Not.Empty, d.Name);
                Assert.That(d.Traits.Quote, Is.Not.Empty, d.Name);
            }

            // The Servant's style is its rule (it feeds the boss), so it may share a plain stat line.
            // In the first edition the traits were the whole style; in the den the moves are too.
            var fighters = all.Where(d => d.Kind != EnemyKind.Servant).ToList();
            string Style(EnemyDefinition d) =>
                d.Traits.Signature + "|" + (World.BossCatalog.FromEnemyId(d.Id).HasValue
                    ? string.Join(",", World.BossCatalog.Get(World.BossCatalog.FromEnemyId(d.Id).Value).AllMoves)
                    : string.Join(",", World.BiomeCatalog.AllMoves(d.Id)));
            Assert.That(fighters.Select(Style).Distinct().Count(), Is.EqualTo(fighters.Count));
            var firstEdition = EnemyCatalog.Commons.Concat(EnemyCatalog.Bosses).Concat(new[] { EnemyCatalog.Monk }).ToList();
            Assert.That(firstEdition.Select(d => d.Traits.Signature).Distinct().Count(), Is.EqualTo(firstEdition.Count));
            Assert.That(all.Select(d => d.Traits.Quote).Distinct().Count(), Is.EqualTo(all.Count));
        }

        [Test]
        public void Bosses_rotate_every_third_floor()
        {
            Assert.That(Balance.BossFor(3), Is.EqualTo(EnemyKind.Galio));
            Assert.That(Balance.BossFor(6), Is.EqualTo(EnemyKind.Hexmother));
            Assert.That(Balance.BossFor(9), Is.EqualTo(EnemyKind.Colossus));
            Assert.That(Balance.BossFor(12), Is.EqualTo(EnemyKind.ShadeKnight));
            Assert.That(Balance.BossFor(15), Is.EqualTo(EnemyKind.Galio));
            Assert.That(() => Balance.BossFor(4), Throws.TypeOf<System.ArgumentOutOfRangeException>());

            var boss = EncounterFactory.CreateEnemy(6, 5, 30, 1, TestRandom.AlwaysLow());
            Assert.That(boss.Kind, Is.EqualTo(EnemyKind.Hexmother));
            Assert.That(boss, Is.InstanceOf<Boss>());
            Assert.That(boss.MaxHp, Is.EqualTo(Balance.BossHp(30, 1, 0.85)));
        }

        [Test]
        public void A_feint_always_breaks_off_before_the_good_window_opens()
        {
            var shortest = new SwingPlan(Balance.MinSwingSeconds, false, feint: true);
            double tapAtBreak = shortest.FeintSeconds - shortest.WindupSeconds;
            Assert.That(TimingJudge.Judge(tapAtBreak), Is.EqualTo(StrikeJudgement.Whiff));
        }

        [Test]
        public void After_a_feint_the_real_swing_comes_fast()
        {
            var hex = Boss.Create(EnemyKind.Hexmother, 6, 30, 0);
            var feint = hex.PlanSwing(TestRandom.AlwaysLow(percent: true));
            var real = hex.PlanSwing(TestRandom.AlwaysLow(percent: true));
            Assert.That(feint.Feint, Is.True);
            Assert.That(real.Feint, Is.False);
            Assert.That(real.WindupSeconds, Is.LessThan(feint.WindupSeconds));
        }

        [Test]
        public void Shade_knight_hides_every_ring_and_strikes_in_pairs()
        {
            var shade = Boss.Create(EnemyKind.ShadeKnight, 12, 60, 0);
            var first = shade.PlanSwing(TestRandom.AlwaysLow());
            var twin = shade.PlanSwing(TestRandom.AlwaysLow());
            var third = shade.PlanSwing(TestRandom.AlwaysLow());
            Assert.That(first.Hidden && twin.Hidden && third.Hidden, Is.True);
            Assert.That(twin.WindupSeconds, Is.LessThan(first.WindupSeconds));
            Assert.That(third.WindupSeconds, Is.EqualTo(first.WindupSeconds).Within(1e-9));
        }

        [Test]
        public void Colossus_armor_halves_good_hits_but_not_perfect_ones()
        {
            var colossus = Boss.Create(EnemyKind.Colossus, 9, 45, 0);
            Assert.That(colossus.AdjustIncoming(80, StrikeJudgement.Good), Is.EqualTo(40));
            Assert.That(colossus.AdjustIncoming(80, StrikeJudgement.Perfect), Is.EqualTo(80));
        }

        [Test]
        public void Thorns_prick_only_on_good_hits()
        {
            var skeletons = new StandardEnemy(Find("skeletons"), 1, 6, TestRandom.AlwaysLow());
            Assert.That(skeletons.ThornsDamage(StrikeJudgement.Good), Is.EqualTo(Balance.ThornsDamage(6)));
            Assert.That(skeletons.ThornsDamage(StrikeJudgement.Perfect), Is.Zero);
        }

        [Test]
        public void Dodgers_turn_some_good_hits_into_misses()
        {
            var phantom = new StandardEnemy(Find("phantom"), 1, 3, TestRandom.AlwaysLow());
            Assert.That(phantom.Filter(StrikeJudgement.Good, TestRandom.AlwaysLow(percent: true)), Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(phantom.Filter(StrikeJudgement.Good, TestRandom.AlwaysLow(percent: false)), Is.EqualTo(StrikeJudgement.Good));
            Assert.That(phantom.Filter(StrikeJudgement.Perfect, TestRandom.AlwaysLow(percent: true)), Is.EqualTo(StrikeJudgement.Perfect));
        }

        [Test]
        public void Menders_and_vampires_heal_but_never_past_full()
        {
            var ghoul = new StandardEnemy(Find("ghoul"), 1, 10, TestRandom.AlwaysHigh());
            Assert.That(ghoul.Regenerate(), Is.Zero);
            ghoul.TakeDamage(30);
            int mended = ghoul.Regenerate();
            Assert.That(mended, Is.EqualTo(ghoul.MaxHp * 6 / 100));

            var vampire = new StandardEnemy(Find("vampire"), 1, 10, TestRandom.AlwaysHigh());
            vampire.TakeDamage(20);
            Assert.That(vampire.Drain(50), Is.EqualTo(20));
            Assert.That(vampire.Hp, Is.EqualTo(vampire.MaxHp));
        }

        [Test]
        public void A_feint_in_a_real_duel_restarts_the_windup_without_a_hit()
        {
            var (run, duel, pilot) = FightUntil(EnemyKind.Hexmother, seed: 21);
            int feints = 0;
            duel.Feinted += _ => feints++;

            // Win normal swings perfectly until the Hexmother starts a feint.
            int guard = 0;
            while (!(duel.State == DuelState.WindingUp && duel.Swing.Feint))
            {
                Assert.That(++guard, Is.LessThan(20000), "no feint seen");
                duel.Advance(RunSimulator.Step);
                if (duel.State == DuelState.WindingUp && !duel.Swing.Feint && pilot.ShouldTap(duel)) duel.Tap();
            }

            var feint = duel.Swing;
            int hp = run.Hero.Hp;
            while (feints == 0) duel.Advance(RunSimulator.Step);

            Assert.That(run.Hero.Hp, Is.EqualTo(hp));
            Assert.That(duel.State, Is.EqualTo(DuelState.WindingUp));
            Assert.That(duel.Swing.Feint, Is.False);
            Assert.That(duel.Swing.WindupSeconds, Is.LessThan(feint.WindupSeconds));
        }

        [Test]
        public void Tapping_into_a_feint_is_a_whiff()
        {
            var (run, duel, pilot) = FightUntil(EnemyKind.Hexmother, seed: 21);
            int guard = 0;
            while (!(duel.State == DuelState.WindingUp && duel.Swing.Feint))
            {
                Assert.That(++guard, Is.LessThan(20000), "no feint seen");
                duel.Advance(RunSimulator.Step);
                if (duel.State == DuelState.WindingUp && !duel.Swing.Feint && pilot.ShouldTap(duel)) duel.Tap();
            }

            while (duel.StateTime < duel.Swing.FeintSeconds * 0.8) duel.Advance(RunSimulator.Step);
            int hp = run.Hero.Hp;
            Assert.That(duel.Tap(), Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(run.Hero.Hp, Is.LessThan(hp));
        }

        [Test]
        public void A_perfect_player_can_beat_all_four_bosses()
        {
            var result = RunSimulator.Play(5, TimingPilot.Perfect(), new SensiblePolicy(13));
            Assert.That(result.Outcome, Is.EqualTo(RunOutcome.Escaped));
            Assert.That(result.BossesDefeated, Is.EqualTo(4));
        }

        private static EnemyDefinition Find(string id) => EnemyCatalog.All().Single(d => d.Id == id);

        /// <summary>Plays perfectly (a perfect player is never hit) until the given boss walks in.</summary>
        private static (Run, Duel, TimingPilot) FightUntil(EnemyKind kind, ulong seed)
        {
            var run = new Run(HeroLoadout.Default, new SeededRandom(seed));
            var duel = new Duel(run);
            var pilot = TimingPilot.Perfect();
            duel.WindupStarted += _ => pilot.OnWindup(duel);
            run.Start();
            for (int i = 0; i < 400000; i++)
            {
                if (run.Phase == RunPhase.EnemyDefeated) run.NextEncounter();
                else if (run.Phase == RunPhase.FloorCleared) run.Descend();
                if (run.Current.Enemy.Kind == kind) return (run, duel, pilot);
                duel.Advance(RunSimulator.Step);
                if (duel.State == DuelState.WindingUp && pilot.ShouldTap(duel)) duel.Tap();
            }

            Assert.Fail($"Never met {kind}.");
            return default;
        }
    }
}
