using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// Shiny items: a property of one item (any rarity, any source), 15% stronger
    /// lines, 25% slower wear, five times the price, kept by saves and levels, and
    /// a different item from a plain copy of the same base.
    /// </summary>
    public sealed class ShinyTests
    {
        private static string AnyWeapon => GearCatalog.For(GearSlot.Weapon)[0].Id;

        [Test]
        public void The_odds_are_one_in_forty_leaned_a_little_by_Blight_and_capped()
        {
            Assert.That(GearShiny.Chance(0), Is.EqualTo(1.0 / 40).Within(1e-9));
            Assert.That(GearShiny.Chance(10), Is.EqualTo(1.2 / 40).Within(1e-9));
            Assert.That(GearShiny.Chance(100), Is.EqualTo(1.5 / 40).Within(1e-9), "the lean is capped");

            var random = new SeededRandom(17);
            int shiny = 0;
            const int rolls = 40000;
            for (int i = 0; i < rolls; i++)
            {
                if (GearRoller.Roll(GearDrops.Weights(5), GearRarity.Common, null, random).IsShiny) shiny++;
            }

            Assert.That(shiny / (double)rolls, Is.EqualTo(1.0 / 40).Within(0.003));
        }

        [Test]
        public void Every_rarity_can_be_shiny_and_a_Legendary_shiny_is_rarer_still()
        {
            var random = new SeededRandom(5);
            var rarities = Enumerable.Range(0, 60000)
                .Select(_ => GearRoller.Roll(GearDrops.Weights(13), GearRarity.Common, null, random))
                .Where(i => i.IsShiny).Select(i => i.Rarity).ToList();
            foreach (GearRarity rarity in System.Enum.GetValues(typeof(GearRarity))) Assert.That(rarities, Does.Contain(rarity), rarity + " never came shiny");
            Assert.That(rarities.Count(r => r == GearRarity.Legendary), Is.LessThan(rarities.Count / 10));
        }

        [Test]
        public void A_shiny_is_stronger_wears_slower_and_is_worth_five_times_as_much()
        {
            var plain = GearItem.Create(AnyWeapon, GearRarity.Rare, 2);
            var shiny = GearItem.Create(AnyWeapon, GearRarity.Rare, 2, true);
            Assert.That(shiny.Power / plain.Power, Is.EqualTo(1.15).Within(0.03));
            for (int i = 0; i < plain.Lines.Count; i++) Assert.That(shiny.Lines[i].Value, Is.GreaterThanOrEqualTo(plain.Lines[i].Value));
            Assert.That(shiny.MaxDurability, Is.EqualTo(plain.MaxDurability));
            Assert.That(shiny.SellValue, Is.EqualTo(plain.SellValue * 5));
            Assert.That(shiny.SalvageValue - plain.SalvageValue, Is.EqualTo(GearTuning.SalvageShards(GearRarity.Rare) * 4), "the rarity's shards are five times; the level refund is not");
            Assert.That(shiny.DuplicateShards, Is.EqualTo(GearTuning.DuplicateShards(GearRarity.Rare) * 5));
            Assert.That(shiny.FullName, Is.EqualTo("Shiny Rare " + shiny.Name));
            Assert.That(plain.FullName, Is.EqualTo("Rare " + plain.Name));
            Assert.That(shiny.AtLevel(4).IsShiny, Is.True, "a level keeps the shine");

            var family = Progression.NewGame(new SeededRandom(3));
            family.GrantLiveItem(plain);
            family.GrantLiveItem(shiny);
            var locker = family.Gear;
            Assert.That(locker.Stash.Count(i => i.Base.Id == AnyWeapon), Is.EqualTo(2), "a shiny and a plain copy are different items");
            Assert.That(locker.BestFor(GearSlot.Weapon), Is.SameAs(locker.Owned(shiny)), "equip best prefers the shiny");
            var grant = family.GrantLiveItem(GearItem.Create(AnyWeapon, GearRarity.Rare, 0, true));
            Assert.That(grant.IsDuplicate, Is.True);
            Assert.That(grant.ShardsGained, Is.EqualTo(GearTuning.DuplicateShards(GearRarity.Rare) * 5));

            family.Equip(locker.Owned(plain));
            locker.WearDown(8, 8, 8);
            int plainLost = locker.Owned(plain).MissingDurability;
            family.Equip(locker.Owned(shiny));
            locker.WearDown(8, 8, 8);
            Assert.That(locker.Owned(shiny).MissingDurability, Is.EqualTo(6));
            Assert.That(plainLost, Is.EqualTo(8));
        }

        [Test]
        public void Saves_keep_the_shine_and_old_saves_load_plain()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            var shiny = GearItem.Create(AnyWeapon, GearRarity.Epic, 0, true);
            family.GrantLiveItem(shiny);
            family.GrantLiveItem(GearItem.Create(AnyWeapon, GearRarity.Epic));
            family.Equip(family.Gear.Owned(shiny));
            var data = family.ToSaveData();
            var loaded = new Progression(data);
            Assert.That(loaded.Gear.Stash.Count(i => i.IsShiny), Is.EqualTo(1));
            Assert.That(loaded.Gear.Weapon.IsShiny, Is.True, "the worn shiny is still the one worn");
            Assert.That(loaded.Codex.ShinyFound, Is.EqualTo(1));
            Assert.That(loaded.Codex.HasFoundGear(GearItem.KeyOf(AnyWeapon, GearRarity.Epic)), Is.True, "a shiny also fills its plain rarity in the Codex");

            foreach (var record in data.gear.stash) record.shiny = false;
            data.gear.equipped.Clear();
            var old = new Progression(data);
            Assert.That(old.Gear.Stash.Any(i => i.IsShiny), Is.False, "a save from before shiny items loads every item plain");
        }

        [Test]
        public void The_comparison_line_names_the_shiny()
        {
            var worn = GearItem.Create(AnyWeapon, GearRarity.Rare, 1, true);
            var item = GearItem.Create(AnyWeapon, GearRarity.Rare, 1);
            Assert.That(GearComparison.Of(item, worn).WornLine, Does.Contain("the Shiny Rare " + worn.Name));
        }
    }
}
