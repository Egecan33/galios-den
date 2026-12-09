using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class GearBodyTests
    {
        private static GearItem Item(string id, GearRarity rarity, int level = 0) => GearItem.Create(id, rarity, level);

        /// <summary>A family with two weapons, two armors and a charm, the better ones worn.</summary>
        private static Progression Geared()
        {
            var family = Progression.NewGame(new SeededRandom(2));
            foreach (var item in new[]
            {
                Item("bone-handled-axe", GearRarity.Epic), Item("tallow-dagger", GearRarity.Common),
                Item("gravemoss-mail", GearRarity.Rare), Item("colossus-hide-jerkin", GearRarity.Uncommon),
                Item("gilded-tooth", GearRarity.Rare),
            })
            {
                family.Receive(item);
            }

            family.EquipBest();
            return family;
        }

        private static RunReport Fall(int floor, params GearItem[] carried)
        {
            var report = new RunReport { Outcome = RunOutcome.Fallen, Floor = floor, GoldCarried = 50 };
            report.Stats.GearFound.AddRange(carried);
            return report;
        }

        [Test]
        public void A_fall_leaves_the_carried_loot_on_the_body_where_the_heir_fell()
        {
            var family = Geared();
            int heirId = family.Bloodline.Current.Id;
            var loot = Item("hexwire-whip", GearRarity.Rare);
            var summary = family.Record(Fall(5, loot));
            var body = family.BodyOf(heirId);
            Assert.That(body, Is.Not.Null);
            Assert.That(body.Floor, Is.EqualTo(5));
            Assert.That(body.Items, Has.Member(loot));
            Assert.That(summary.GearBody, Is.SameAs(body));
            Assert.That(summary.GearLost, Has.Member(loot));
            Assert.That(family.BodiesOn(5).Count, Is.EqualTo(1));
            Assert.That(family.BodiesOn(4), Is.Empty);
            Assert.That(family.Gear.Owns(loot), Is.False);
        }

        [Test]
        public void An_escape_leaves_no_body()
        {
            var family = Geared();
            var report = Fall(5, Item("hexwire-whip", GearRarity.Rare));
            report.Outcome = RunOutcome.Escaped;
            family.Record(report);
            Assert.That(family.Gear.Bodies, Is.Empty);
        }

        [Test]
        public void A_worn_item_can_stay_on_the_body_but_the_only_item_of_a_slot_never_does()
        {
            var family = Geared();
            var worn = family.Gear.Loadout.ToList();
            var charm = family.Gear.Charm;
            Assert.That(GearBodyRules.IsProtected(family.Gear, charm), Is.True, "the only charm");
            Assert.That(GearBodyRules.IsProtected(family.Gear, family.Gear.Weapon), Is.False);

            var always = TestRandom.AlwaysLow(true);
            var lost = GearBodyRules.RollLosses(family.Gear, always);
            Assert.That(lost, Has.Member(family.Gear.Weapon));
            Assert.That(lost, Has.Member(family.Gear.Armor));
            Assert.That(lost, Has.No.Member(charm));
            Assert.That(GearBodyRules.RollLosses(family.Gear, TestRandom.AlwaysLow(false)), Is.Empty);
            Assert.That(family.Gear.Loadout.Count, Is.EqualTo(worn.Count), "rolling does not change the locker");
        }

        [Test]
        public void Losses_over_many_falls_are_a_third_of_the_worn_items_that_can_be_lost()
        {
            var family = Geared();
            var random = new SeededRandom(3);
            int weapons = 0;
            const int trials = 20000;
            for (int i = 0; i < trials; i++)
            {
                if (GearBodyRules.RollLosses(family.Gear, random).Any(x => x.Slot == GearSlot.Weapon)) weapons++;
            }

            Assert.That(weapons * 100.0 / trials, Is.EqualTo(GearBodyRules.EquippedLossPercent).Within(1.5));
        }

        [Test]
        public void A_lost_worn_item_goes_on_the_body_and_the_next_best_is_worn()
        {
            var family = Geared();
            var axe = family.Gear.Weapon;
            var body = family.Gear.LeaveBody(family.Bloodline.Current.Id, 4, new GearItem[0], new[] { axe });
            Assert.That(body.Items, Has.Member(axe));
            Assert.That(family.Gear.Owns(axe), Is.False);
            Assert.That(family.Gear.Weapon.Base.Id, Is.EqualTo("tallow-dagger"));
        }

        [Test]
        public void A_shade_gives_back_the_best_item_for_sure_and_the_others_at_a_chance_never_all_by_rule()
        {
            var held = new List<GearItem>
            {
                Item("tallow-dagger", GearRarity.Common), Item("bone-handled-axe", GearRarity.Legendary),
                Item("gravemoss-mail", GearRarity.Rare), Item("gilded-tooth", GearRarity.Uncommon),
            };
            var worst = GearBodyRules.Recover(held, TestRandom.AlwaysLow(false));
            Assert.That(worst.Count, Is.EqualTo(1));
            Assert.That(worst[0].Rarity, Is.EqualTo(GearRarity.Legendary));
            Assert.That(GearBodyRules.Recover(held, TestRandom.AlwaysLow(true)).Count, Is.EqualTo(4), "the best of luck brings all back");

            var random = new SeededRandom(5);
            double others = 0;
            const int trials = 10000;
            for (int i = 0; i < trials; i++) others += GearBodyRules.Recover(held, random).Count - 1;
            Assert.That(others / trials / 3 * 100, Is.EqualTo(GearBodyRules.RecoverOtherPercent).Within(2));
            Assert.That(GearBodyRules.Recover(new List<GearItem>(), random), Is.Empty);
        }

        [Test]
        public void Laying_a_shade_to_rest_banks_the_recovered_gear_on_an_escape_and_ends_the_body()
        {
            var family = Geared();
            int fallenId = family.Bloodline.Current.Id;
            var loot = Item("hexwire-whip", GearRarity.Epic);
            family.Record(Fall(3, loot));
            family.OfferChildren(new SeededRandom(1));
            family.ChooseHeir(0);

            var held = family.BodyItems(fallenId);
            Assert.That(held.Count, Is.GreaterThan(0));
            var back = GearBodyRules.Recover(held, new SeededRandom(1));
            var escape = new RunReport { Outcome = RunOutcome.Escaped, Floor = 4, GoldCarried = 10 };
            escape.Stats.ShadesLaidToRest.Add(fallenId);
            escape.Stats.GearFound.AddRange(back);
            var summary = family.Record(escape);
            Assert.That(summary.ShadesLaidToRest.Count, Is.EqualTo(1));
            Assert.That(family.Gear.Owns(loot) || !back.Contains(loot), Is.True);
            Assert.That(family.BodyOf(fallenId), Is.Null, "the rest is gone for good");
            Assert.That(family.Gear.Bodies, Is.Empty);
        }

        [Test]
        public void Bodies_survive_a_save_and_old_saves_have_none()
        {
            var family = Geared();
            int id = family.Bloodline.Current.Id;
            family.Record(Fall(6, Item("hexwire-whip", GearRarity.Rare, 2), Item("lantern-pike", GearRarity.Epic)));
            var loaded = new Progression(family.ToSaveData());
            var body = loaded.BodyOf(id);
            Assert.That(body, Is.Not.Null);
            Assert.That(body.Floor, Is.EqualTo(6));
            Assert.That(body.Items.Select(i => i.Key + "+" + i.Level), Is.EqualTo(family.BodyOf(id).Items.Select(i => i.Key + "+" + i.Level)));

            var old = family.ToSaveData();
            old.gear.bodies = null;
            Assert.That(new Progression(old).Gear.Bodies, Is.Empty);

            var haunted = family.ToSaveData();
            haunted.gear.bodies.Add(new GearBodyRecord { heirId = 9999, floor = 3, items = new List<GearItemRecord> { new GearItemRecord { baseId = "tallow-dagger", rarity = "Common" } } });
            haunted.gear.bodies.Add(null);
            Assert.That(new Progression(haunted).Gear.Bodies.Count, Is.EqualTo(1), "a body with no fallen heir is dropped");
        }

        [Test]
        public void A_run_for_the_family_can_see_the_bodies()
        {
            var family = Geared();
            int id = family.Bloodline.Current.Id;
            family.Record(Fall(3, Item("hexwire-whip", GearRarity.Rare)));
            family.OfferChildren(new SeededRandom(1));
            family.ChooseHeir(0);
            var setup = RunSetup.ForFamily(family, Modes.GameModeId.Bloodline, 1);
            Assert.That(setup.BodyOf, Is.Not.Null);
            Assert.That(setup.BodyOf(id).Count, Is.GreaterThan(0));
            Assert.That(setup.ShadesOn(3).Select(h => h.Id), Has.Member(id));
        }
    }
}
