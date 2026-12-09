using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class GearSaveTests
    {
        private static Progression GearFamily()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            var report = new RunReport { Outcome = RunOutcome.Escaped, Floor = 6, GoldCarried = 100000 };
            report.Stats.BossesDefeated.Add(BossId.Galio);
            family.Record(report);
            family.PullShrine(10, new SeededRandom(4));
            family.PullShrine(10, new SeededRandom(5));
            family.PullShrine(1, new SeededRandom(6));
            family.BuyPack(PackId.CryptCache, new SeededRandom(7));
            family.Receive(GearItem.Create("tallow-dagger", GearRarity.Legendary));
            family.Receive(GearItem.Create("tallow-dagger", GearRarity.Legendary));
            family.EquipBest();
            var weapon = family.Gear.Weapon;
            while (family.TryLevelUp(weapon) && weapon.Level < 2) { }
            return family;
        }

        [Test]
        public void The_stash_loadout_shards_and_pity_survive_a_save_and_load()
        {
            var original = GearFamily();
            Assert.That(original.Gear.Stash.Count, Is.GreaterThan(5));
            Assert.That(original.Gear.Pity.TotalPulls, Is.EqualTo(21));
            Assert.That(original.Gear.Loadout.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(original.Gear.Weapon.Level, Is.GreaterThan(0));

            var loaded = new Progression(original.ToSaveData());
            Assert.That(loaded.Gear.Stash.Select(i => i.Key + "+" + i.Level), Is.EqualTo(original.Gear.Stash.Select(i => i.Key + "+" + i.Level)));
            Assert.That(loaded.Gear.Loadout.Select(i => i.Key), Is.EqualTo(original.Gear.Loadout.Select(i => i.Key)));
            Assert.That(loaded.Gear.Shards, Is.EqualTo(original.Gear.Shards));
            Assert.That(loaded.Gear.Pity.SinceEpic, Is.EqualTo(original.Gear.Pity.SinceEpic));
            Assert.That(loaded.Gear.Pity.SinceLegendary, Is.EqualTo(original.Gear.Pity.SinceLegendary));
            Assert.That(loaded.Gear.Pity.TotalPulls, Is.EqualTo(original.Gear.Pity.TotalPulls));
            Assert.That(loaded.Gear.IsEquipped(loaded.Gear.Weapon), Is.True);

            // The loaded loadout is the same objects as the stash: leveling one changes the worn one.
            Assert.That(loaded.Gear.Stash, Has.Member(loaded.Gear.Weapon));

            var a = original.BuildProfile();
            var b = loaded.BuildProfile();
            Assert.That(b.AttackBonus, Is.EqualTo(a.AttackBonus));
            Assert.That(b.MaxHp, Is.EqualTo(a.MaxHp));
            Assert.That(b.Gear.Power, Is.EqualTo(a.Gear.Power).Within(1e-9));
        }

        [Test]
        public void A_second_save_of_the_loaded_family_is_identical()
        {
            var first = GearFamily().ToSaveData();
            var second = new Progression(first).ToSaveData();
            Assert.That(second.gear.stash.Select(s => s.baseId + s.rarity + s.level), Is.EqualTo(first.gear.stash.Select(s => s.baseId + s.rarity + s.level)));
            Assert.That(second.gear.equipped, Is.EqualTo(first.gear.equipped));
            Assert.That(second.gear.shards, Is.EqualTo(first.gear.shards));
            Assert.That(second.gear.pullsSinceEpic, Is.EqualTo(first.gear.pullsSinceEpic));
            Assert.That(second.gear.pullsSinceLegendary, Is.EqualTo(first.gear.pullsSinceLegendary));
            Assert.That(second.gear.totalPulls, Is.EqualTo(first.gear.totalPulls));
        }

        [Test]
        public void An_old_save_with_no_gear_loads_as_an_empty_locker()
        {
            var save = Progression.NewGame(new SeededRandom(1)).ToSaveData();
            save.gear = null;
            var loaded = new Progression(save);
            Assert.That(loaded.Gear.Stash, Is.Empty);
            Assert.That(loaded.Gear.Shards, Is.EqualTo(0));
            Assert.That(loaded.Gear.Loadout, Is.Empty);
            Assert.That(loaded.Gear.Pity.TotalPulls, Is.EqualTo(0));
            Assert.That(loaded.BuildProfile().Gear.Power, Is.EqualTo(0));
        }

        [Test]
        public void A_damaged_save_loads_what_it_can_and_drops_the_rest()
        {
            var save = GearFamily().ToSaveData();
            int good = save.gear.stash.Count;
            save.gear.stash.Add(new GearItemRecord { baseId = "sword-that-was-removed", rarity = "Rare", level = 1 });
            save.gear.stash.Add(new GearItemRecord { baseId = "bone-handled-axe", rarity = "Shiny", level = 1 });
            save.gear.stash.Add(new GearItemRecord { baseId = "tallow-dagger", rarity = "Common", level = 99 });
            save.gear.stash.Add(new GearItemRecord { baseId = save.gear.stash[0].baseId, rarity = save.gear.stash[0].rarity, level = 0 });
            save.gear.equipped.Add("nothing-here:Rare");
            save.gear.shards = -50;
            save.gear.pullsSinceEpic = -3;
            save.gear.pullsSinceLegendary = 9999;

            var loaded = new Progression(save);
            Assert.That(loaded.Gear.Stash.Count, Is.InRange(good, good + 1), "the level-99 dagger is kept at the cap, the rest are dropped");
            Assert.That(loaded.Gear.Stash.All(i => i.Level >= 0 && i.Level <= GearTuning.MaxLevel), Is.True);
            Assert.That(loaded.Gear.Shards, Is.GreaterThanOrEqualTo(0));
            Assert.That(loaded.Gear.Pity.SinceEpic, Is.GreaterThanOrEqualTo(0));
            Assert.That(loaded.Gear.Pity.PullsToLegendary, Is.GreaterThanOrEqualTo(1));
            Assert.That(loaded.Gear.Loadout.Count, Is.LessThanOrEqualTo(GearSlots.Count));
            Assert.That(loaded.Gear.Stash.Select(i => i.Key).Distinct().Count(), Is.EqualTo(loaded.Gear.Stash.Count), "no duplicates by key");
        }

        [Test]
        public void Equipped_gear_that_the_stash_lost_is_not_worn()
        {
            var save = GearFamily().ToSaveData();
            save.gear.stash.Clear();
            var loaded = new Progression(save);
            Assert.That(loaded.Gear.Loadout, Is.Empty);
            Assert.That(loaded.BuildProfile().AttackBonus, Is.EqualTo(Progression.NewGame(new SeededRandom(1)).BuildProfile().AttackBonus));
        }
    }
}
