using System;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class BossCatalogTests
    {
        [TestCase(3, BossId.Galio, 3)]
        [TestCase(6, BossId.Hexmother, 3)]
        [TestCase(9, BossId.Colossus, 3)]
        [TestCase(12, BossId.ShadeKnight, 3)]
        [TestCase(15, BossId.FirstKeeper, 4)]
        [TestCase(18, BossId.Galio, 4)]
        [TestCase(21, BossId.Hexmother, 4)]
        [TestCase(24, BossId.Colossus, 4)]
        [TestCase(27, BossId.ShadeKnight, 4)]
        [TestCase(30, BossId.FirstKeeper, 4)]
        [TestCase(33, BossId.Galio, 4)]
        public void Five_bosses_rotate_and_gain_a_fourth_phase_from_floor_18(int floor, BossId boss, int phases)
        {
            Assert.That(BossCatalog.BossFor(floor), Is.EqualTo(boss));
            Assert.That(BossCatalog.PhaseCount(floor), Is.EqualTo(phases));
        }

        [Test]
        public void Only_every_third_floor_has_a_boss()
        {
            Assert.That(BossCatalog.IsBossFloor(15), Is.True);
            Assert.That(BossCatalog.IsBossFloor(16), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => BossCatalog.BossFor(16));
            Assert.That(BossCatalog.FinalBossFloor, Is.EqualTo(15));
        }

        [Test]
        public void Phases_change_at_even_shares_of_hp()
        {
            Assert.That(BossCatalog.PhaseThresholds(3), Is.EqualTo(new[] { 2.0 / 3, 1.0 / 3 }).Within(1e-9));
            Assert.That(BossCatalog.PhaseThresholds(4), Is.EqualTo(new[] { 0.75, 0.5, 0.25 }).Within(1e-9));
            Assert.That(BossCatalog.PhaseThresholds(1), Is.Empty);
        }

        [Test]
        public void Biome_boss_phases_add_one_move_each_and_the_fourth_uses_all()
        {
            Assert.That(BossCatalog.Moves(BossId.Galio, 1), Is.EqualTo(new[] { PatternId.Strike, PatternId.Heavy }));
            Assert.That(BossCatalog.Moves(BossId.Galio, 2), Is.EqualTo(new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge }));
            Assert.That(BossCatalog.Moves(BossId.Galio, 3), Is.EqualTo(new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge, PatternId.Sweep }));
            Assert.That(BossCatalog.Moves(BossId.Hexmother, 2), Is.EqualTo(new[] { PatternId.Feint, PatternId.Sigil, PatternId.Chant }));
            Assert.That(BossCatalog.Moves(BossId.Colossus, 3).Last(), Is.EqualTo(PatternId.Grapple));
            Assert.That(BossCatalog.Moves(BossId.ShadeKnight, 4), Is.EqualTo(new[] { PatternId.Shadow, PatternId.Twin, PatternId.Sweep, PatternId.Chant }));
            Assert.Throws<ArgumentOutOfRangeException>(() => BossCatalog.Moves(BossId.Galio, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => BossCatalog.Moves(BossId.Galio, 0));
        }

        [Test]
        public void The_First_Keeper_fights_as_each_boss_in_turn()
        {
            var bosses = new[] { BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight };
            for (int phase = 1; phase <= 4; phase++)
            {
                Assert.That(BossCatalog.Moves(BossId.FirstKeeper, phase), Is.EqualTo(BossCatalog.Get(bosses[phase - 1]).AllMoves), $"phase {phase}");
            }

            Assert.That(BossCatalog.ShowsWeakSpot(BossId.FirstKeeper, 3), Is.True, "the Colossus's phase");
            Assert.That(BossCatalog.ShowsWeakSpot(BossId.FirstKeeper, 1), Is.False);
        }

        [Test]
        public void The_First_Keeper_is_tough_armored_and_rules_the_Deep()
        {
            var keeper = BossCatalog.Get(BossId.FirstKeeper);
            Assert.That(keeper.EnemyId, Is.EqualTo("first-keeper"));
            Assert.That(keeper.Name, Is.EqualTo("The First Keeper"));
            Assert.That(keeper.HpScale, Is.EqualTo(1.6));
            Assert.That(keeper.AttackScale, Is.EqualTo(1.2));
            Assert.That(keeper.GoodDamagePercent, Is.EqualTo(50));
            Assert.That(keeper.Home, Is.EqualTo(BiomeId.Deep));
            Assert.That(keeper.DefinedPhases, Is.EqualTo(4));
        }

        [Test]
        public void The_four_biome_bosses_match_the_enemy_catalog()
        {
            foreach (var definition in EnemyCatalog.Bosses)
            {
                var id = BossCatalog.FromKind(definition.Kind);
                Assert.That(id.HasValue, Is.True, definition.Id);
                var boss = BossCatalog.Get(id.Value);
                Assert.That(boss.EnemyId, Is.EqualTo(definition.Id));
                Assert.That(boss.Name, Is.EqualTo(definition.Name));
                Assert.That(BossCatalog.KindOf(id.Value), Is.EqualTo(definition.Kind));
                Assert.That(BossCatalog.FromEnemyId(definition.Id), Is.EqualTo(id));
                Assert.That(id.Value.ToString(), Is.EqualTo(definition.Kind.ToString()), "saved names stay valid");
            }

            Assert.That(BossCatalog.KindOf(BossId.FirstKeeper), Is.Null);
            Assert.That(BossCatalog.FromKind(EnemyKind.Common), Is.Null);
            Assert.That(BossCatalog.FromEnemyId("skeletons"), Is.Null);
        }

        [Test]
        public void Weak_spot_is_not_a_boss_attack()
        {
            Assert.That(BossCatalog.AttackMoves(BossId.Colossus, 1), Is.EqualTo(new[] { PatternId.Heavy }));
            Assert.That(BossCatalog.ShowsWeakSpot(BossId.Colossus, 1), Is.True);
            Assert.That(BossCatalog.WeakSpotPercent(BossId.Colossus, 1), Is.EqualTo(50));
            Assert.That(BossCatalog.WeakSpotPercent(BossId.Galio, 4), Is.Zero);
        }

        [Test]
        public void Every_boss_attacks_in_every_phase()
        {
            foreach (var boss in BossCatalog.All)
            {
                for (int phase = 1; phase <= BossCatalog.FullPhases; phase++)
                {
                    Assert.That(BossCatalog.AttackMoves(boss.Id, phase), Is.Not.Empty, $"{boss.Name} phase {phase}");
                }
            }

            Assert.That(BossCatalog.All.Select(b => b.Id), Is.EqualTo(Enum.GetValues(typeof(BossId))));
        }
    }
}
