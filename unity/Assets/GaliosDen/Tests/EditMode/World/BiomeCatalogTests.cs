using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class BiomeCatalogTests
    {
        private static readonly string[] DeepNatives = { "abyss-eye", "rust-sentinel", "den-leech", "mirror-shade" };

        private static IEnumerable<EnemyMoveSet> EveryMoveSet() =>
            BiomeCatalog.All.SelectMany(b => b.Residents.Concat(b.Wanderers));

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
        public void Each_biome_boss_rules_its_biome_and_guards_its_last_floor()
        {
            foreach (var biome in BiomeCatalog.All)
            {
                Assert.That(BossCatalog.Get(biome.Boss).Home, Is.EqualTo(biome.Id), biome.Name);
                Assert.That(BiomeCatalog.BiomeFor(biome.FirstFloor), Is.EqualTo(biome.Id));
                if (biome.Id == BiomeId.Deep) continue;
                int bossFloor = biome.FirstFloor + BiomeCatalog.FloorsPerBiome - 1;
                Assert.That(BossCatalog.BossFor(bossFloor), Is.EqualTo(biome.Boss), biome.Name);
            }

            Assert.That(BiomeCatalog.Get(BiomeId.Deep).Boss, Is.EqualTo(BossId.FirstKeeper));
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
        public void Every_enemy_old_and_new_has_exactly_one_home_biome()
        {
            var all = EnemyCatalog.All().ToList();
            Assert.That(all.Count, Is.EqualTo(56), "28 + 20 commons, the Servant, the Monk, four bosses, the First Keeper and the secret Ultimate Galio");

            foreach (var enemy in all)
            {
                // A boss lives in the biome the boss table gives it; the secret one is no biome's own boss.
                int homes = BiomeCatalog.All.Count(b =>
                    b.Residents.Any(r => r.EnemyId == enemy.Id) ||
                    b.Wanderers.Any(w => w.EnemyId == enemy.Id) ||
                    BossCatalog.All.Any(boss => boss.EnemyId == enemy.Id && boss.Home == b.Id));
                Assert.That(homes, Is.EqualTo(1), enemy.Id);
                Assert.DoesNotThrow(() => BiomeCatalog.HomeOf(enemy.Id), enemy.Id);
            }

            Assert.That(BiomeCatalog.HomeOf("first-keeper"), Is.EqualTo(BiomeId.Deep));
            Assert.That(BiomeCatalog.HomeOf("ultimate-galio"), Is.EqualTo(BiomeId.Deep));
            Assert.That(BiomeCatalog.All.Count(b => BossCatalog.Get(b.Boss).EnemyId == "ultimate-galio"), Is.Zero, "no biome names him");
        }

        [Test]
        public void The_biome_table_names_only_known_enemies()
        {
            foreach (var set in EveryMoveSet())
            {
                Assert.That(DenRoster.Find(set.EnemyId), Is.Not.Null, set.EnemyId);
            }

            Assert.That(EveryMoveSet().Select(s => s.EnemyId).Distinct().Count(), Is.EqualTo(EveryMoveSet().Count()));
        }

        [Test]
        public void Each_biome_pools_its_residents_and_the_Deep_pools_everyone()
        {
            Assert.That(BiomeCatalog.Pool(BiomeId.Crypt).Count, Is.EqualTo(12));
            Assert.That(BiomeCatalog.Pool(BiomeId.HexLibrary).Count, Is.EqualTo(11));
            Assert.That(BiomeCatalog.Pool(BiomeId.OssuaryForge).Count, Is.EqualTo(10));
            Assert.That(BiomeCatalog.Pool(BiomeId.ShadowCourt).Count, Is.EqualTo(11));
            Assert.That(BiomeCatalog.Pool(BiomeId.Deep).Count, Is.EqualTo(48));
            Assert.That(BiomeCatalog.AllResidents.Select(s => s.EnemyId),
                Is.EquivalentTo(EnemyCatalog.Commons.Concat(DenRoster.NewEnemies).Select(e => e.Id)));
            Assert.That(BiomeCatalog.Pool(BiomeId.Crypt).Select(e => e.EnemyId), Does.Contain("gold-rat").And.Not.Contain("servant"));
        }

        [Test]
        public void Deep_natives_appear_only_from_floor_13()
        {
            foreach (var native in DeepNatives)
            {
                Assert.That(BiomeCatalog.HomeOf(native), Is.EqualTo(BiomeId.Deep));
                for (int floor = 1; floor < BiomeCatalog.DeepFirstFloor; floor++)
                {
                    Assert.That(BiomeCatalog.CanAppearOn(native, floor), Is.False, $"{native} on floor {floor}");
                }

                Assert.That(BiomeCatalog.CanAppearOn(native, 13), Is.True, native);
                Assert.That(BiomeCatalog.CanAppearOn(native, 30), Is.True, native);
            }

            Assert.That(BiomeCatalog.CanAppearOn("skeletons", 13), Is.True, "the Deep draws from everyone");
            Assert.That(BiomeCatalog.CanAppearOn("skeletons", 4), Is.False);
        }

        [TestCase("gravedigger", BiomeId.Crypt, new[] { PatternId.Heavy, PatternId.Sweep })]
        [TestCase("coffin-mimic", BiomeId.Crypt, new[] { PatternId.Grapple, PatternId.Heavy })]
        [TestCase("candle-wraith", BiomeId.Crypt, new[] { PatternId.Twin, PatternId.Flurry })]
        [TestCase("bone-hound", BiomeId.Crypt, new[] { PatternId.Twin, PatternId.Strike })]
        [TestCase("ink-imp", BiomeId.HexLibrary, new[] { PatternId.Feint, PatternId.Bomb })]
        [TestCase("librarian-lich", BiomeId.HexLibrary, new[] { PatternId.Sigil, PatternId.Chant })]
        [TestCase("living-tome", BiomeId.HexLibrary, new[] { PatternId.Flurry, PatternId.Sigil })]
        [TestCase("crystal-golem", BiomeId.HexLibrary, new[] { PatternId.Heavy, PatternId.Charge, PatternId.WeakSpot })]
        [TestCase("forge-golem", BiomeId.OssuaryForge, new[] { PatternId.Charge, PatternId.Heavy })]
        [TestCase("ember-bats", BiomeId.OssuaryForge, new[] { PatternId.Volley, PatternId.Flurry })]
        [TestCase("chain-jailer", BiomeId.OssuaryForge, new[] { PatternId.Grapple, PatternId.Sweep })]
        [TestCase("slag-slime", BiomeId.OssuaryForge, new[] { PatternId.Bomb, PatternId.Grapple })]
        [TestCase("masked-courtier", BiomeId.ShadowCourt, new[] { PatternId.Feint, PatternId.Chant })]
        [TestCase("royal-executioner", BiomeId.ShadowCourt, new[] { PatternId.Heavy, PatternId.Charge })]
        [TestCase("twin-shadows", BiomeId.ShadowCourt, new[] { PatternId.Twin, PatternId.Sweep, PatternId.Shadow })]
        [TestCase("crossbow-guard", BiomeId.ShadowCourt, new[] { PatternId.Volley, PatternId.Strike })]
        [TestCase("abyss-eye", BiomeId.Deep, new[] { PatternId.Shadow, PatternId.Volley, PatternId.WeakSpot })]
        [TestCase("rust-sentinel", BiomeId.Deep, new[] { PatternId.Charge, PatternId.Heavy, PatternId.Sweep })]
        [TestCase("den-leech", BiomeId.Deep, new[] { PatternId.Grapple, PatternId.Flurry })]
        [TestCase("mirror-shade", BiomeId.Deep, new[] { PatternId.Feint, PatternId.Chant, PatternId.Sweep })]
        public void New_enemies_live_where_the_design_puts_them_with_its_moves(string id, BiomeId home, PatternId[] moves)
        {
            Assert.That(BiomeCatalog.HomeOf(id), Is.EqualTo(home));
            Assert.That(BiomeCatalog.AllMoves(id), Is.EqualTo(moves));
            Assert.That(DenRoster.NewEnemies.Any(e => e.Id == id), Is.True);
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
            Assert.That(BiomeCatalog.MovesFor("twin-shadows", 10), Is.EqualTo(new[] { PatternId.Twin }));
        }

        [Test]
        public void Every_Deep_enemy_uses_all_its_moves()
        {
            foreach (var set in BiomeCatalog.AllResidents)
            {
                Assert.That(BiomeCatalog.MovesFor(set.EnemyId, 13), Is.EqualTo(BiomeCatalog.AllMoves(set.EnemyId)), set.EnemyId);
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
        [TestCase("coffin-mimic", PatternId.Grapple)]
        [TestCase("abyss-eye", PatternId.Shadow)]
        [TestCase("servant", PatternId.Strike)]
        [TestCase("monk", PatternId.Strike)]
        public void The_signature_move_comes_first(string enemyId, PatternId signature)
        {
            Assert.That(BiomeCatalog.AllMoves(enemyId)[0], Is.EqualTo(signature));
            Assert.That(BiomeCatalog.MovesFor(enemyId, 1), Is.EqualTo(new[] { signature }));
        }

        [Test]
        public void Servants_and_the_monk_keep_their_moves_anywhere()
        {
            Assert.That(BiomeCatalog.MovesFor("servant", 8), Is.EqualTo(new[] { PatternId.Strike }));
            Assert.That(BiomeCatalog.AttackMovesFor("monk", 20), Is.EqualTo(new[] { PatternId.Strike }));
            Assert.That(BiomeCatalog.HomeOf("servant"), Is.EqualTo(BiomeId.Crypt));
        }

        [Test]
        public void Bosses_have_no_common_moves()
        {
            Assert.Throws<ArgumentException>(() => BiomeCatalog.MovesFor("galio", 3));
            Assert.Throws<ArgumentException>(() => BiomeCatalog.MovesFor("first-keeper", 15));
            Assert.Throws<ArgumentException>(() => BiomeCatalog.MovesFor("nobody", 1));
        }

        [Test]
        public void Weak_spot_is_a_hero_turn_marker_not_an_attack()
        {
            Assert.That(BiomeCatalog.AttackMovesFor("earth-wizard", 6), Is.EqualTo(new[] { PatternId.Heavy, PatternId.Sigil }));
            Assert.That(BiomeCatalog.ShowsWeakSpot("earth-wizard", 5), Is.False);
            Assert.That(BiomeCatalog.ShowsWeakSpot("earth-wizard", 6), Is.True);
            Assert.That(BiomeCatalog.WeakSpotPercent("earth-wizard", 6), Is.EqualTo(50));
            Assert.That(BiomeCatalog.AttackMovesFor("oversized-spider", 11), Is.EqualTo(new[] { PatternId.Volley }));
            Assert.That(BiomeCatalog.AttackMovesFor("crystal-golem", 6), Is.EqualTo(new[] { PatternId.Heavy, PatternId.Charge }));
            Assert.That(BiomeCatalog.WeakSpotPercent("abyss-eye", 13), Is.EqualTo(50));
            Assert.That(BiomeCatalog.WeakSpotPercent("skeletons", 3), Is.Zero);
        }

        [Test]
        public void The_monk_always_shows_a_weak_spot_and_only_strikes()
        {
            foreach (int floor in new[] { 2, 5, 13 })
            {
                Assert.That(BiomeCatalog.AttackMovesFor("monk", floor), Is.EqualTo(new[] { PatternId.Strike }));
                Assert.That(BiomeCatalog.WeakSpotPercent("monk", floor), Is.EqualTo(100));
            }
        }

        [Test]
        public void Every_enemy_has_an_attack_at_every_tier()
        {
            foreach (var set in EveryMoveSet())
            {
                Assert.That(set.Signature, Is.Not.EqualTo(PatternId.WeakSpot), set.EnemyId);
                for (int floor = 1; floor <= 13; floor++)
                {
                    Assert.That(BiomeCatalog.AttackMovesFor(set.EnemyId, floor), Is.Not.Empty, $"{set.EnemyId} on floor {floor}");
                }
            }

            Assert.Throws<ArgumentException>(() => new EnemyMoveSet("odd", PatternId.WeakSpot, PatternId.Strike));
        }

        [TestCase(1, false, 1, 1)]
        [TestCase(2, false, 1, 2)]
        [TestCase(3, false, 1, 3)]
        [TestCase(5, false, 1, 2)]
        [TestCase(3, true, 1, 4)]
        [TestCase(12, true, 1, 4)]
        [TestCase(14, false, 1, 4)]
        public void Combos_grow_with_the_tier(int floor, bool boss, int min, int max)
        {
            var range = BiomeCatalog.ComboRangeFor(floor, boss);
            Assert.That(range.Min, Is.EqualTo(min));
            Assert.That(range.Max, Is.EqualTo(max));
        }

        [Test]
        public void A_longer_combo_shifts_both_ends()
        {
            var range = BiomeCatalog.ComboRangeFor(2, false).Longer(1);
            Assert.That((range.Min, range.Max), Is.EqualTo((2, 3)));
            Assert.That(range.ToString(), Is.EqualTo("2-3"));
            Assert.Throws<ArgumentOutOfRangeException>(() => range.Longer(-1));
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
            foreach (var set in EveryMoveSet()) used.UnionWith(set.Moves);
            foreach (var boss in BossCatalog.All) used.UnionWith(boss.AllMoves);
            Assert.That(used, Is.EquivalentTo(Enum.GetValues(typeof(PatternId))));
        }
    }
}
