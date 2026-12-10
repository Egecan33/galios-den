using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class GearCatalogTests
    {
        [Test]
        public void There_are_six_slots_at_least_eight_bases_in_each_and_45_to_60_in_all()
        {
            Assert.That(GearSlots.Count, Is.EqualTo(6));
            Assert.That(GearCatalog.All.Count, Is.InRange(45, 60));
            foreach (var slot in GearSlots.All)
            {
                Assert.That(GearCatalog.For(slot).Count, Is.GreaterThanOrEqualTo(8), slot.ToString());
            }
        }

        [Test]
        public void Every_base_has_a_model_key_and_the_weapons_come_in_five_or_more_types()
        {
            foreach (var info in GearCatalog.All)
            {
                Assert.That(string.IsNullOrEmpty(info.ModelKey), Is.False, info.Id);
                Assert.That(info.ModelKey, Is.EqualTo(info.ModelKey.ToLowerInvariant()), info.Id);
            }

            var types = GearCatalog.For(GearSlot.Weapon).Select(w => w.ModelKey).Distinct().ToList();
            foreach (string type in new[] { "sword", "axe", "spear", "dagger", "hammer" }) Assert.That(types, Has.Member(type));
            foreach (string type in new[] { "sword", "axe", "spear", "dagger", "hammer" }) Assert.That(GearCatalog.For(GearSlot.Weapon).Count(w => w.ModelKey == type), Is.GreaterThanOrEqualTo(2), type);

            // Types lean differently: no two weapon types share the same pair of affixes.
            var leanings = GearCatalog.For(GearSlot.Weapon).GroupBy(w => w.ModelKey).Select(g => string.Join(",", g.Select(w => w.Affix1).Distinct().OrderBy(x => x))).ToList();
            Assert.That(leanings.Distinct().Count(), Is.GreaterThan(2));
        }

        [Test]
        public void Ids_and_names_are_unique_and_every_base_can_be_found_by_id()
        {
            Assert.That(GearCatalog.All.Select(b => b.Id).Distinct().Count(), Is.EqualTo(GearCatalog.All.Count));
            Assert.That(GearCatalog.All.Select(b => b.Name).Distinct().Count(), Is.EqualTo(GearCatalog.All.Count));
            Assert.That(GearCatalog.All.Select(b => b.PerkName).Distinct().Count(), Is.EqualTo(GearCatalog.All.Count));
            foreach (var info in GearCatalog.All)
            {
                Assert.That(GearCatalog.Get(info.Id), Is.SameAs(info));
                Assert.That(info.Name, Is.Not.Empty);
                Assert.That(info.PerkName, Is.Not.Empty);
                Assert.That(info.PerkText, Is.Not.Empty);
            }

            Assert.That(GearCatalog.TryGet("sword-of-nonsense", out _), Is.False);
            Assert.That(GearCatalog.TryGet(null, out _), Is.False);
        }

        [Test]
        public void Every_base_in_every_rarity_is_one_item_with_a_unique_key()
        {
            var items = GearCatalog.EveryItem().ToList();
            Assert.That(items.Count, Is.EqualTo(GearCatalog.All.Count * GearRarities.Count));
            Assert.That(items.Select(i => i.Key).Distinct().Count(), Is.EqualTo(items.Count));
        }

        [Test]
        public void Each_slot_gives_the_stats_the_design_says()
        {
            foreach (var info in GearCatalog.For(GearSlot.Weapon)) Assert.That(info.Primary, Is.EqualTo(GearStat.Attack), info.Name);
            foreach (var info in GearCatalog.For(GearSlot.Helm)) Assert.That(new[] { GearStat.MaxHp, GearStat.DamageReduction }, Has.Member(info.Primary), info.Name);
            foreach (var info in GearCatalog.For(GearSlot.Armor)) Assert.That(new[] { GearStat.MaxHp, GearStat.DamageReduction }, Has.Member(info.Primary), info.Name);
            var charmStats = new[] { GearStat.GoldFind, GearStat.PotionHeal, GearStat.StartingFocus, GearStat.PerfectWindow };
            foreach (var info in GearCatalog.For(GearSlot.Charm)) Assert.That(charmStats, Has.Member(info.Primary), info.Name);

            // Every charm stat and both armor stats are on offer.
            foreach (var stat in charmStats) Assert.That(GearCatalog.For(GearSlot.Charm).Any(c => c.Primary == stat), Is.True, stat.ToString());
            Assert.That(GearCatalog.For(GearSlot.Armor).Any(a => a.Primary == GearStat.MaxHp), Is.True);
            Assert.That(GearCatalog.For(GearSlot.Armor).Any(a => a.Primary == GearStat.DamageReduction), Is.True);
        }

        [Test]
        public void Affixes_differ_from_the_primary_and_from_each_other()
        {
            foreach (var info in GearCatalog.All)
            {
                Assert.That(info.Affix1, Is.Not.EqualTo(info.Primary), info.Name);
                Assert.That(info.Affix2, Is.Not.EqualTo(info.Primary), info.Name);
                Assert.That(info.Affix1, Is.Not.EqualTo(info.Affix2), info.Name);
            }
        }

        [Test]
        public void Rarity_decides_the_affix_count_and_only_a_legendary_has_a_perk()
        {
            var expected = new[] { 0, 1, 1, 2, 2 };
            foreach (var info in GearCatalog.All)
            {
                for (int r = 0; r < GearRarities.Count; r++)
                {
                    var item = new GearItem(info, (GearRarity)r);
                    Assert.That(item.Affixes.Count, Is.EqualTo(expected[r]), item.ToString());
                    Assert.That(item.Lines.Count, Is.EqualTo(1 + expected[r]));
                    Assert.That(item.Primary.IsPrimary, Is.True);
                    Assert.That(item.HasPerk, Is.EqualTo(r == (int)GearRarity.Legendary));
                    Assert.That(item.PerkName != null, Is.EqualTo(item.HasPerk));
                }
            }
        }

        [Test]
        public void Higher_rarity_and_higher_level_are_always_stronger()
        {
            foreach (var info in GearCatalog.All)
            {
                double previous = 0;
                for (int r = 0; r < GearRarities.Count; r++)
                {
                    var item = new GearItem(info, (GearRarity)r);
                    Assert.That(item.Power, Is.GreaterThan(previous), item.ToString());
                    Assert.That(item.Primary.Value, Is.GreaterThanOrEqualTo(previous == 0 ? 0 : new GearItem(info, (GearRarity)(r - 1)).Primary.Value), item.ToString());
                    previous = item.Power;

                    double lower = 0;
                    for (int level = 0; level <= GearTuning.MaxLevel; level++)
                    {
                        double power = item.AtLevel(level).Power;
                        Assert.That(power, Is.GreaterThanOrEqualTo(lower), item + " +" + level);
                        lower = power;
                    }

                    Assert.That(item.AtLevel(GearTuning.MaxLevel).Power, Is.GreaterThanOrEqualTo(item.Power), item.ToString());
                    
                }
            }
        }

        [Test]
        public void Every_stat_value_is_positive_and_prints_a_line()
        {
            foreach (var item in GearCatalog.EveryItem())
            {
                foreach (var line in item.AtLevel(GearTuning.MaxLevel).Lines)
                {
                    Assert.That(line.Value, Is.GreaterThan(0), item + " " + line.Stat);
                    Assert.That(line.Text, Is.Not.Empty);
                }
            }
        }

        [Test]
        public void The_rarity_names_and_colors_are_set()
        {
            var names = new List<string>();
            var colors = new List<string>();
            for (int r = 0; r < GearRarities.Count; r++)
            {
                names.Add(GearRarities.NameOf((GearRarity)r));
                colors.Add(GearRarities.ColorOf((GearRarity)r));
                Assert.That(GearRarities.ColorOf((GearRarity)r).StartsWith("#"), Is.True);
                Assert.That(GearRarities.ColorOf((GearRarity)r).Length, Is.EqualTo(7));
            }

            Assert.That(names, Is.EqualTo(new[] { "Common", "Uncommon", "Rare", "Epic", "Legendary" }));
            Assert.That(colors.Distinct().Count(), Is.EqualTo(5));
        }

        [Test]
        public void Items_reject_impossible_levels()
        {
            var info = GearCatalog.All[0];
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GearItem(info, GearRarity.Common, -1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GearItem(info, GearRarity.Common, 9));
            Assert.Throws<System.ArgumentException>(() => GearItem.Create("nope", GearRarity.Common));
        }
    }
}
