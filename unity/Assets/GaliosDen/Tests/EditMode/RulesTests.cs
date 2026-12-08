using System;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class BalanceTests
    {
        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(6, true)]
        [TestCase(7, false)]
        public void Boss_guards_every_third_floor(int floor, bool boss)
        {
            Assert.That(Balance.IsBossFloor(floor), Is.EqualTo(boss));
            Assert.That(Balance.IsBossSlot(floor, Balance.FloorSize), Is.EqualTo(boss));
            Assert.That(Balance.IsBossSlot(floor, 1), Is.False);
        }

        [Test]
        public void Formulas_match_the_rules_document()
        {
            Assert.That(Balance.HeroAttackMin(0), Is.EqualTo(8));
            Assert.That(Balance.HeroAttackMax(1, 0), Is.EqualTo(42));
            Assert.That(Balance.HeroAttackMax(9, 2), Is.EqualTo(42 + 3 + 6));
            Assert.That(Balance.HealAmount(2), Is.EqualTo(40));
            Assert.That(Balance.HealAmount(6), Is.EqualTo(78));
            Assert.That(Balance.HealthPotionDropPercent(1), Is.EqualTo(47));
            Assert.That(Balance.HealthPotionDropPercent(300), Is.EqualTo(10));
            Assert.That(Balance.CommonHpMin(4), Is.EqualTo(24));
            Assert.That(Balance.CommonHpMax(4), Is.EqualTo(90));
            Assert.That(Balance.MonkAttack(2), Is.EqualTo(45));
            Assert.That(Balance.GalioHp(15, 2), Is.EqualTo(185 + 75 + 150));
            Assert.That(Balance.GoldReward(EnemyKind.Galio, 3), Is.EqualTo(450));
            Assert.That(Balance.GoldReward(EnemyKind.GoldRat, 2), Is.EqualTo(60));
        }

        [Test]
        public void Windup_shrinks_with_depth_down_to_a_floor()
        {
            Assert.That(Balance.WindupSeconds(1), Is.EqualTo(1.2).Within(1e-9));
            Assert.That(Balance.WindupSeconds(11), Is.LessThan(Balance.WindupSeconds(10)));
            Assert.That(Balance.WindupSeconds(100), Is.EqualTo(Balance.MinWindupSeconds));
        }
    }

    public sealed class SeededRandomTests
    {
        [Test]
        public void Same_seed_gives_same_sequence()
        {
            var a = new SeededRandom(42);
            var b = new SeededRandom(42);
            var rollsA = Enumerable.Range(0, 100).Select(_ => a.Range(0, 1000)).ToArray();
            var rollsB = Enumerable.Range(0, 100).Select(_ => b.Range(0, 1000)).ToArray();
            Assert.That(rollsA, Is.EqualTo(rollsB));
        }

        [Test]
        public void Range_is_inclusive_at_both_ends()
        {
            var random = new SeededRandom(7);
            var rolls = Enumerable.Range(0, 2000).Select(_ => random.Range(1, 3)).ToArray();
            Assert.That(rolls.Min(), Is.EqualTo(1));
            Assert.That(rolls.Max(), Is.EqualTo(3));
        }

        [Test]
        public void Percent_edges_are_certain()
        {
            var random = new SeededRandom(1);
            Assert.That(Enumerable.Range(0, 200).All(_ => random.Percent(100)));
            Assert.That(Enumerable.Range(0, 200).All(_ => !random.Percent(0)));
        }

        [Test]
        public void Empty_range_throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SeededRandom(1).Range(5, 4));
        }
    }

    public sealed class TimingJudgeTests
    {
        [TestCase(0.0, StrikeJudgement.Perfect)]
        [TestCase(-0.075, StrikeJudgement.Perfect)]
        [TestCase(0.075, StrikeJudgement.Perfect)]
        [TestCase(-0.076, StrikeJudgement.Good)]
        [TestCase(-0.20, StrikeJudgement.Good)]
        [TestCase(-0.201, StrikeJudgement.Whiff)]
        [TestCase(0.12, StrikeJudgement.Good)]
        [TestCase(0.121, StrikeJudgement.Late)]
        public void Judges_the_tap_against_the_impact(double delta, StrikeJudgement expected)
        {
            Assert.That(TimingJudge.Judge(delta), Is.EqualTo(expected));
        }
    }

    public sealed class HeroTests
    {
        [Test]
        public void Health_potion_heals_up_to_max_and_is_spent()
        {
            var hero = new Hero(HeroLoadout.Default);
            hero.TakeDamage(10);
            var result = hero.DrinkHealthPotion(depth: 1);
            Assert.That(result.Accepted, Is.True);
            Assert.That(result.Amount, Is.EqualTo(10));
            Assert.That(hero.Hp, Is.EqualTo(hero.MaxHp));
            Assert.That(hero.HealthPotions, Is.EqualTo(Balance.StartingHealthPotions - 1));
        }

        [Test]
        public void Health_potion_is_refused_at_full_health_and_kept()
        {
            var hero = new Hero(HeroLoadout.Default);
            var result = hero.DrinkHealthPotion(depth: 1);
            Assert.That(result.Accepted, Is.False);
            Assert.That(result.Refusal, Is.EqualTo(PotionRefusal.FullHealth));
            Assert.That(hero.HealthPotions, Is.EqualTo(Balance.StartingHealthPotions));
        }

        [Test]
        public void Health_potion_is_refused_when_none_are_left()
        {
            var hero = new Hero(new HeroLoadout(100, 0, 0));
            hero.TakeDamage(50);
            Assert.That(hero.DrinkHealthPotion(1).Refusal, Is.EqualTo(PotionRefusal.NoPotion));
        }

        [Test]
        public void Rage_gives_three_doubled_strikes()
        {
            var hero = new Hero(HeroLoadout.Default);
            hero.Collect(new LootDrop(0, healthPotion: false, ragePotion: true));
            Assert.That(hero.DrinkRagePotion().Amount, Is.EqualTo(3));

            var multipliers = Enumerable.Range(0, 4).Select(_ => hero.ConsumeRage()).ToArray();
            Assert.That(multipliers, Is.EqualTo(new[] { 2, 2, 2, 1 }));
            Assert.That(hero.IsRaging, Is.False);
        }

        [Test]
        public void Damage_never_takes_hp_below_zero()
        {
            var hero = new Hero(HeroLoadout.Default);
            Assert.That(hero.TakeDamage(500), Is.EqualTo(100));
            Assert.That(hero.Hp, Is.Zero);
            Assert.That(hero.IsDead, Is.True);
        }

        [Test]
        public void Attack_roll_never_misses_entirely()
        {
            var hero = new Hero(HeroLoadout.Default);
            Assert.That(hero.RollAttack(TestRandom.AlwaysLow(), depth: 1), Is.EqualTo(8));
        }
    }

    public sealed class EnemyTests
    {
        [Test]
        public void Monk_dodges_anything_but_a_perfect()
        {
            var monk = new OneHitMonk(floor: 2, depth: 7);
            Assert.That(monk.Filter(StrikeJudgement.Good, TestRandom.AlwaysLow()), Is.EqualTo(StrikeJudgement.Whiff));
            Assert.That(monk.Filter(StrikeJudgement.Perfect, TestRandom.AlwaysLow()), Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(monk.MaxHp, Is.EqualTo(1));
            Assert.That(monk.RollAttack(TestRandom.AlwaysLow()), Is.EqualTo(45));
        }

        [Test]
        public void Servants_add_to_galio_instead_of_replacing_his_hp()
        {
            // The v1 Java code had `galioHealth = +75`, which set Galio to 75 HP.
            var fed = new GatekeeperGalio(floor: 3, depth: 15, servantsMet: 2);
            var plain = new GatekeeperGalio(floor: 3, depth: 15, servantsMet: 0);
            Assert.That(fed.MaxHp - plain.MaxHp, Is.EqualTo(150));
            Assert.That(plain.MaxHp, Is.EqualTo(260));
        }

        [Test]
        public void Galio_winds_up_slower_and_can_slam()
        {
            var galio = new GatekeeperGalio(3, 15, 0);
            var slam = galio.PlanSwing(TestRandom.AlwaysLow(percent: true));
            Assert.That(slam.Heavy, Is.True);
            Assert.That(slam.WindupSeconds, Is.EqualTo(Balance.WindupSeconds(15) * 1.15).Within(1e-9));
        }

        [Test]
        public void Common_enemy_rolls_inside_its_ranges()
        {
            var low = new StandardEnemy(EnemyCatalog.Commons[0], 1, 4, TestRandom.AlwaysLow());
            var high = new StandardEnemy(EnemyCatalog.Commons[0], 1, 4, TestRandom.AlwaysHigh());
            Assert.That(low.MaxHp, Is.EqualTo(24));
            Assert.That(high.MaxHp, Is.EqualTo(90));
            Assert.That(high.RollAttack(TestRandom.AlwaysHigh()), Is.EqualTo(30));
        }

        [Test]
        public void Catalog_has_unique_ids_and_no_removed_names()
        {
            var all = EnemyCatalog.All().ToList();
            Assert.That(all.Select(d => d.Id).Distinct().Count(), Is.EqualTo(all.Count));
            string[] removed = { "One Punch Man", "Jon Snow", "Harambe", "Chucky", "Freddy", "Minatour" };
            Assert.That(all.Any(d => removed.Any(r => d.Name.Contains(r))), Is.False);
        }
    }
}
