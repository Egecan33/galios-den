using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Model;
using GaliosDen.Core.Rules;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class BiomeCatalogTests
    {
        [TestCase(1, BiomeId.Crypt, 1)]
        [TestCase(3, BiomeId.Crypt, 3)]
        [TestCase(4, BiomeId.HexLibrary, 1)]
        [TestCase(5, BiomeId.HexLibrary, 2)]
        [TestCase(9, BiomeId.OssuaryForge, 3)]
        [TestCase(10, BiomeId.ShadowCourt, 1)]
        [TestCase(12, BiomeId.ShadowCourt, 3)]
        [TestCase(13, BiomeId.Deep, 3)]
        [TestCase(40, BiomeId.Deep, 3)]
        public void Floors_fall_into_biomes_of_three(int floor, BiomeId biome, int tier)
        {
            Assert.That(BiomeCatalog.BiomeFor(floor), Is.EqualTo(biome));
            Assert.That(BiomeCatalog.TierFor(floor), Is.EqualTo(tier));
        }

        [Test]
        public void Each_biome_boss_guards_its_third_floor()
        {
            foreach (var biome in BiomeCatalog.All.Where(b => b.Boss != null))
            {
                int bossFloor = biome.FirstFloor + BiomeCatalog.FloorsPerBiome - 1;
                Assert.That(Balance.BossFor(bossFloor), Is.EqualTo(biome.Boss.Boss), biome.Name);
                Assert.That(BiomeCatalog.BiomeFor(biome.FirstFloor), Is.EqualTo(biome.Id));
            }
        }

        [Test]
        public void Biomes_have_names_palettes_and_flavour()
        {
            Assert.That(BiomeCatalog.All.Count, Is.EqualTo(Enum.GetValues(typeof(BiomeId)).Length));
            foreach (var biome in BiomeCatalog.All)
            {
                Assert.That(BiomeCatalog.Get(biome.Id), Is.SameAs(biome));
                Assert.That(biome.Name, Is.Not.Empty);
                Assert.That(biome.PaletteKey, Is.Not.Empty);
                Assert.That(biome.Flavour, Is.Not.Empty);
            }

            Assert.That(BiomeCatalog.All.Select(b => b.PaletteKey).Distinct().Count(), Is.EqualTo(BiomeCatalog.All.Count));
        }

        [Test]
        public void Every_enemy_in_the_catalog_has_exactly_one_home_biome()
        {
            var all = EnemyCatalog.All().ToList();
            Assert.That(all.Count, Is.EqualTo(34));

            foreach (var enemy in all)
            {
                int homes = BiomeCatalog.All.Count(b =>
                    b.Residents.Any(r => r.EnemyId == enemy.Id) ||
                    b.Wanderers.Any(w => w.EnemyId == enemy.Id) ||
                    (b.Boss != null && b.Boss.Boss == enemy.Kind && enemy.Kind != EnemyKind.Common));
                Assert.That(homes, Is.EqualTo(1), enemy.Id);
                Assert.DoesNotThrow(() => BiomeCatalog.HomeOf(enemy.Id), enemy.Id);
            }

            var ids = new HashSet<string>(all.Select(e => e.Id));
            foreach (var biome in BiomeCatalog.All)
            {
                foreach (var set in biome.Residents.Concat(biome.Wanderers))
                {
                    Assert.That(ids, Does.Contain(set.EnemyId), "the biome table names only catalog enemies");
                }
            }
        }

        [Test]
        public void Each_biome_pools_its_residents_and_the_Deep_pools_everyone()
        {
            Assert.That(BiomeCatalog.Pool(BiomeId.Crypt).Count, Is.EqualTo(8));
            Assert.That(BiomeCatalog.Pool(BiomeId.HexLibrary).Count, Is.EqualTo(7));
            Assert.That(BiomeCatalog.Pool(BiomeId.OssuaryForge).Count, Is.EqualTo(6));
            Assert.That(BiomeCatalog.Pool(BiomeId.ShadowCourt).Count, Is.EqualTo(7));
            Assert.That(BiomeCatalog.Pool(BiomeId.Deep), Is.EquivalentTo(EnemyCatalog.Commons));
            Assert.That(BiomeCatalog.Pool(BiomeId.Crypt).Select(e => e.Id), Does.Contain("gold-rat").And.Not.Contain("servant"));
        }

        [Test]
        public void Moves_grow_with_the_tier()
        {
            Assert.That(BiomeCatalog.MovesFor("skeletons", 1), Is.EqualTo(new[] { PatternId.Strike }));
            Assert.That(BiomeCatalog.MovesFor("skeletons", 2), Is.EqualTo(new[] { PatternId.Strike, PatternId.Twin }));
            Assert.That(BiomeCatalog.MovesFor("earth-wizard", 4), Is.EqualTo(new[] { PatternId.Heavy }));
            Assert.That(BiomeCatalog.MovesFor("earth-wizard", 5), Is.EqualTo(new[] { PatternId.Heavy, PatternId.Sigil }));
            Assert.That(BiomeCatalog.MovesFor("earth-wizard", 6), Is.EqualTo(new[] { PatternId.Heavy, PatternId.Sigil, PatternId.WeakSpot }));
            Assert.That(BiomeCatalog.MovesFor("yourself-but-better", 11), Is.EqualTo(new[] { PatternId.Sweep, PatternId.Feint }));
            Assert.That(BiomeCatalog.MovesFor("baby-zombie", 3), Is.EqualTo(new[] { PatternId.Strike }));
        }

        [Test]
        public void Every_Deep_enemy_uses_all_its_moves()
        {
            foreach (var enemy in EnemyCatalog.Commons)
            {
                Assert.That(BiomeCatalog.MovesFor(enemy.Id, 13), Is.EqualTo(BiomeCatalog.AllMoves(enemy.Id)), enemy.Id);
            }
        }

        [TestCase("zombie", PatternId.Heavy)]
        [TestCase("craving-giant-rat", PatternId.Twin)]
        [TestCase("fire-wizard", PatternId.Sigil)]
        [TestCase("dancing-demons", PatternId.Chant)]
        [TestCase("grump", PatternId.Charge)]
        [TestCase("mutant", PatternId.Flurry)]
        [TestCase("ninja-flamingo", PatternId.Volley)]
        [TestCase("oversized-spider", PatternId.Volley)]
        [TestCase("servant", PatternId.Strike)]
        [TestCase("monk", PatternId.WeakSpot)]
        public void The_signature_move_comes_first(string enemyId, PatternId signature)
        {
            Assert.That(BiomeCatalog.AllMoves(enemyId)[0], Is.EqualTo(signature));
            Assert.That(BiomeCatalog.MovesFor(enemyId, 1), Is.EqualTo(new[] { signature }));
        }

        [Test]
        public void Servants_and_the_monk_keep_their_moves_anywhere()
        {
            Assert.That(BiomeCatalog.MovesFor("servant", 8), Is.EqualTo(new[] { PatternId.Strike }));
            Assert.That(BiomeCatalog.MovesFor("monk", 20), Is.EqualTo(new[] { PatternId.WeakSpot }));
            Assert.That(BiomeCatalog.HomeOf("servant"), Is.EqualTo(BiomeId.Crypt));
        }

        [Test]
        public void Boss_phases_add_one_move_each()
        {
            Assert.That(BiomeCatalog.BossMoves(EnemyKind.Galio, 1), Is.EqualTo(new[] { PatternId.Strike, PatternId.Heavy }));
            Assert.That(BiomeCatalog.BossMoves(EnemyKind.Galio, 2), Is.EqualTo(new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge }));
            Assert.That(BiomeCatalog.BossMoves(EnemyKind.Galio, 3), Is.EqualTo(new[] { PatternId.Strike, PatternId.Heavy, PatternId.Charge, PatternId.Sweep }));
            Assert.That(BiomeCatalog.BossMoves(EnemyKind.Hexmother, 2), Is.EqualTo(new[] { PatternId.Feint, PatternId.Sigil, PatternId.Chant }));
            Assert.That(BiomeCatalog.BossMoves(EnemyKind.Colossus, 3).Last(), Is.EqualTo(PatternId.Grapple));
            Assert.That(BiomeCatalog.BossMoves(EnemyKind.ShadeKnight, 4), Is.EqualTo(new[] { PatternId.Shadow, PatternId.Twin, PatternId.Sweep, PatternId.Chant }));
            Assert.Throws<ArgumentOutOfRangeException>(() => BiomeCatalog.BossMoves(EnemyKind.Common, 1));
            Assert.Throws<ArgumentException>(() => BiomeCatalog.MovesFor("galio", 3));
        }

        [Test]
        public void Deep_bosses_have_a_fourth_phase()
        {
            Assert.That(BiomeCatalog.BossPhaseCount(3), Is.EqualTo(3));
            Assert.That(BiomeCatalog.BossPhaseCount(15), Is.EqualTo(4));
            Assert.That(BiomeCatalog.PhaseThresholds(3), Is.EqualTo(new[] { 2.0 / 3, 1.0 / 3 }).Within(1e-9));
            Assert.That(BiomeCatalog.PhaseThresholds(4), Is.EqualTo(new[] { 0.75, 0.5, 0.25 }).Within(1e-9));
        }

        [Test]
        public void Classic_uses_strike_and_heavy_only()
        {
            Assert.That(BiomeCatalog.ClassicMoves, Is.EqualTo(new[] { PatternId.Strike, PatternId.Heavy }));
        }

        [Test]
        public void Every_pattern_is_used_somewhere()
        {
            var used = new HashSet<PatternId>();
            foreach (var enemy in EnemyCatalog.All().Where(e => e.Kind == EnemyKind.Common || e.Kind == EnemyKind.GoldRat || e.Kind == EnemyKind.Servant || e.Kind == EnemyKind.Monk))
            {
                used.UnionWith(BiomeCatalog.AllMoves(enemy.Id));
            }

            foreach (var boss in EnemyCatalog.Bosses) used.UnionWith(BiomeCatalog.BossMoves(boss.Kind, 4));
            Assert.That(used, Is.EquivalentTo(Enum.GetValues(typeof(PatternId))));
        }
    }
}
