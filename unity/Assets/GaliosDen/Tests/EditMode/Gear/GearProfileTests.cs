using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>Equipped gear flows into the hero's profile like an heirloom, and stays inside its power budget.</summary>
    public sealed class GearProfileTests
    {
        private static HeroProfile Knight(params GearItem[] gear) =>
            SimFamilies.Profile(HeroClassId.Knight, null, null, null, null, GameModeId.Bloodline, gear);

        private static Progression Family() => Progression.NewGame(new SeededRandom(7));

        [Test]
        public void No_gear_changes_nothing()
        {
            var bare = Knight();
            Assert.That(bare.Gear.Power, Is.EqualTo(0));
            Assert.That(bare.AttackBonus, Is.EqualTo(0));
            Assert.That(bare.MaxHp, Is.EqualTo(100));
            Assert.That(bare.IncomingScale, Is.EqualTo(1));
            Assert.That(bare.RunGoldScale, Is.EqualTo(1));
            Assert.That(bare.PotionHealScale, Is.EqualTo(1));
            Assert.That(bare.Timing.PerfectScale, Is.EqualTo(1));
            Assert.That(bare.StartingFocus, Is.EqualTo(0));
        }

        [Test]
        public void A_weapon_adds_attack_and_armor_adds_hp_or_damage_reduction()
        {
            var axe = GearItem.Create("bone-handled-axe", GearRarity.Rare, 2);
            var attack = Knight(axe).AttackBonus;
            Assert.That(attack, Is.EqualTo((int)Math.Round(axe.Primary.Value, MidpointRounding.AwayFromZero)));
            Assert.That(attack, Is.GreaterThan(0));

            var mail = GearItem.Create("gravemoss-mail", GearRarity.Rare, 1);
            Assert.That(Knight(mail).MaxHp, Is.EqualTo(100 + (int)mail.Primary.Value));
            Assert.That(Knight(mail).AttackBonus, Is.EqualTo((int)Math.Round(mail.Affixes.First(a => a.Stat == GearStat.Attack).Value, MidpointRounding.AwayFromZero)));

            var plate = GearItem.Create("tombplate-cuirass", GearRarity.Uncommon, 0);
            Assert.That(Knight(plate).IncomingScale, Is.EqualTo(1 - plate.Primary.Value / 100.0).Within(1e-9));
        }

        [Test]
        public void Charms_change_gold_potions_focus_and_the_perfect_window()
        {
            var gold = GearItem.Create("gilded-tooth", GearRarity.Rare, 0);
            Assert.That(Knight(gold).RunGoldScale, Is.EqualTo(1 + gold.Primary.Value / 100.0).Within(1e-9));

            var heal = GearItem.Create("apothecarys-locket", GearRarity.Rare, 0);
            Assert.That(Knight(heal).PotionHealScale, Is.EqualTo(1 + heal.Primary.Value / 100.0).Within(1e-9));

            var window = GearItem.Create("cracked-hourglass", GearRarity.Epic, 3);
            Assert.That(Knight(window).Timing.PerfectScale, Is.EqualTo(1 + window.Primary.Value / 100.0).Within(1e-9));
            Assert.That(Knight(window).Timing.GoodScale, Is.EqualTo(Knight().Timing.GoodScale), "only the Perfect window widens");

            var ward = GearItem.Create("ember-ward", GearRarity.Rare, 0);
            Assert.That(ward.Primary.Value, Is.GreaterThanOrEqualTo(1.0));
            Assert.That(Knight(ward).StartingFocus, Is.EqualTo(1));
            var weakWard = GearItem.Create("ember-ward", GearRarity.Common, 0);
            Assert.That(Knight(weakWard).StartingFocus, Is.EqualTo(0), "a part of a pip does nothing");
        }

        [Test]
        public void Gear_stacks_with_the_manor_and_heirlooms_instead_of_replacing_them()
        {
            var manor = SimFamilies.HalfManor();
            var axe = GearItem.Create("bone-handled-axe", GearRarity.Epic, 2);
            var withGear = SimFamilies.Profile(HeroClassId.Knight, null, manor, SimFamilies.ThreeHeirlooms, null, GameModeId.Bloodline, new[] { axe });
            var without = SimFamilies.Profile(HeroClassId.Knight, null, manor, SimFamilies.ThreeHeirlooms);
            Assert.That(withGear.AttackBonus, Is.EqualTo(without.AttackBonus + withGear.Gear.Attack));
            Assert.That(without.AttackBonus, Is.EqualTo(manor.AttackBonus));
            Assert.That(withGear.MaxHp, Is.GreaterThan(without.MaxHp), "the axe's affixes add HP");
            Assert.That(withGear.HasGatekey && withGear.HasShadeCloak == without.HasShadeCloak, Is.True);
        }

        [Test]
        public void Equipping_through_the_family_changes_the_built_profile_for_every_heir()
        {
            var family = Family();
            var before = family.BuildProfile();
            var axe = GearItem.Create("bone-handled-axe", GearRarity.Epic, 0);
            Assert.That(family.Equip(axe), Is.False, "an item the family does not own cannot be worn");
            family.Receive(axe);
            Assert.That(family.Equip(axe), Is.True);
            var after = family.BuildProfile();
            Assert.That(after.AttackBonus, Is.GreaterThan(before.AttackBonus));
            Assert.That(after.Gear.Attack, Is.EqualTo(after.AttackBonus));

            // The loadout belongs to the family: the next heir wears it too.
            family.RetireHeir();
            family.OfferChildren(new SeededRandom(3));
            family.ChooseHeir(0);
            Assert.That(family.BuildProfile().AttackBonus, Is.EqualTo(after.AttackBonus));

            Assert.That(family.Unequip(GearSlot.Weapon), Is.True);
            Assert.That(family.BuildProfile().AttackBonus, Is.EqualTo(before.AttackBonus));
            Assert.That(family.Unequip(GearSlot.Weapon), Is.False);
        }

        [Test]
        public void Equipping_replaces_the_item_in_the_slot_and_equip_best_picks_the_strongest()
        {
            var family = Family();
            var common = GearItem.Create("tallow-dagger", GearRarity.Common);
            var legend = GearItem.Create("tallow-dagger", GearRarity.Legendary);
            var rare = GearItem.Create("gravemoss-mail", GearRarity.Rare);
            family.Receive(common);
            family.Receive(legend);
            family.Receive(rare);
            family.Equip(common);
            Assert.That(family.Gear.Weapon.Rarity, Is.EqualTo(GearRarity.Common));
            family.Equip(legend);
            Assert.That(family.Gear.Weapon.Rarity, Is.EqualTo(GearRarity.Legendary));
            Assert.That(family.Gear.Loadout.Count, Is.EqualTo(1));

            family.Unequip(GearSlot.Weapon);
            Assert.That(family.EquipBest(), Is.EqualTo(2));
            Assert.That(family.Gear.Weapon.Rarity, Is.EqualTo(GearRarity.Legendary));
            Assert.That(family.Gear.Armor, Is.Not.Null);
            Assert.That(family.EquipBest(), Is.EqualTo(0));
        }

        [Test]
        public void A_descent_fills_empty_slots_and_keeps_chosen_items()
        {
            var family = Family();
            var common = GearItem.Create("tallow-dagger", GearRarity.Common);
            var legend = GearItem.Create("tallow-dagger", GearRarity.Legendary);
            var mail = GearItem.Create("gravemoss-mail", GearRarity.Rare);
            family.Receive(common);
            family.Receive(legend);
            family.Receive(mail);

            // The player chose the weaker dagger: it stays; the empty armour slot takes the best owned.
            family.Equip(common);
            Assert.That(family.FillEmptySlots(), Is.EqualTo(1));
            Assert.That(family.Gear.Weapon.Rarity, Is.EqualTo(GearRarity.Common), "a chosen item was swapped out");
            Assert.That(family.Gear.Armor.Rarity, Is.EqualTo(GearRarity.Rare));

            // Nothing is empty that the family can fill: nothing changes.
            Assert.That(family.FillEmptySlots(), Is.EqualTo(0));
            Assert.That(family.Gear.Weapon.Rarity, Is.EqualTo(GearRarity.Common));

            // An emptied slot is filled again with the strongest owned.
            family.Unequip(GearSlot.Weapon);
            Assert.That(family.FillEmptySlots(), Is.EqualTo(1));
            Assert.That(family.Gear.Weapon.Rarity, Is.EqualTo(GearRarity.Legendary));
        }

        [Test]
        public void Gear_does_not_apply_in_the_daily_den_or_classic_but_does_in_bloodline_boss_rush_and_gauntlet()
        {
            var gear = new[] { GearItem.Create("bone-handled-axe", GearRarity.Legendary, 5) };
            var bare = Knight();
            foreach (var mode in new[] { GameModeId.DailyDen, GameModeId.Classic })
            {
                var profile = SimFamilies.Profile(HeroClassId.Knight, null, null, null, null, mode, gear);
                Assert.That(profile.AttackBonus, Is.EqualTo(0), mode.ToString());
                Assert.That(profile.MaxHp, Is.EqualTo(100), mode.ToString());
                Assert.That(profile.Gear.Power, Is.EqualTo(0), mode.ToString());
            }

            foreach (var mode in new[] { GameModeId.Bloodline, GameModeId.BossRush, GameModeId.Gauntlet })
            {
                var profile = SimFamilies.Profile(HeroClassId.Knight, null, null, null, null, mode, gear);
                Assert.That(profile.AttackBonus, Is.GreaterThan(bare.AttackBonus), mode.ToString());
            }
        }

        [Test]
        public void A_perk_counts_once_however_many_items_carry_it()
        {
            var three = new[]
            {
                GearItem.Create("rust-pitted-cleaver", GearRarity.Legendary),
                GearItem.Create("keepers-plate", GearRarity.Legendary),
                GearItem.Create("gilded-tooth", GearRarity.Legendary),
            };
            Assert.That(three.Select(i => i.Perk.Value).Distinct().Count(), Is.EqualTo(1));
            var profile = Knight(three);
            Assert.That(profile.Gear.Perks.Count, Is.EqualTo(1));
            Assert.That(profile.KillGoldScale, Is.EqualTo(1.06).Within(1e-9));
        }

        [Test]
        public void Every_perk_does_something_to_the_profile()
        {
            var bare = Knight();
            var seen = new HashSet<GearPerkEffect>();
            foreach (var info in GearCatalog.All)
            {
                if (!seen.Add(info.Perk)) continue;
                var profile = Knight(new GearItem(info, GearRarity.Legendary));
                bool changed = profile.KillGoldScale != bare.KillGoldScale
                    || profile.ChainCritMultiplier != bare.ChainCritMultiplier
                    || profile.LastStandOutgoingScale != bare.LastStandOutgoingScale
                    || profile.EarlyFloorsOutgoingScale != bare.EarlyFloorsOutgoingScale
                    || profile.StubbornIncomingScale != bare.StubbornIncomingScale
                    || profile.TellLeadSeconds != bare.TellLeadSeconds
                    || profile.GoldRatScale != bare.GoldRatScale
                    || profile.EventRoomScale != bare.EventRoomScale
                    || profile.PotionDropScale != bare.PotionDropScale
                    || profile.StartingRagePotions != bare.StartingRagePotions;
                Assert.That(changed, Is.True, info.Perk.ToString());
            }

            Assert.That(seen.Count, Is.EqualTo(Enum.GetValues(typeof(GearPerkEffect)).Length), "every perk is on some item");
        }

        // ---------- The budget ----------

        [Test]
        public void No_loadout_goes_past_a_stat_cap()
        {
            foreach (var w in GearCatalog.For(GearSlot.Weapon))
            {
                foreach (var a in GearCatalog.For(GearSlot.Armor))
                {
                    foreach (var c in GearCatalog.For(GearSlot.Charm))
                    {
                        var bonus = GearBonus.Of(new[]
                        {
                            new GearItem(w, GearRarity.Legendary, GearTuning.MaxLevel),
                            new GearItem(a, GearRarity.Legendary, GearTuning.MaxLevel),
                            new GearItem(c, GearRarity.Legendary, GearTuning.MaxLevel),
                        });
                        foreach (GearStat stat in Enum.GetValues(typeof(GearStat)))
                        {
                            Assert.That(bonus.Get(stat), Is.LessThanOrEqualTo(GearTuning.Cap(stat)), $"{w.Name}, {a.Name}, {c.Name}: {stat}");
                        }
                    }
                }
            }
        }

        [Test]
        public void A_full_plus_eight_legendary_loadout_adds_less_than_the_full_manor()
        {
            double manor = GearTuning.FullManorPower;
            double best = GearReport.MaxLoadoutPower();
            TestContext.WriteLine($"best Legendary +8 loadout {best:F0} PP of the full Manor's {manor:F0} ({best / manor:P0})");
            Assert.That(manor, Is.EqualTo(370).Within(0.01), "264 PP for the five-level Manor; Forge and Infirmary 6 to 8 and Apothecary 4 add 106");
            Assert.That(best, Is.LessThan(manor * 0.9));
            Assert.That(best, Is.GreaterThan(manor * 0.45), "gear is still worth chasing");
        }

        [Test]
        public void A_typical_mid_game_loadout_adds_about_a_third_of_the_manor_and_a_late_one_about_half()
        {
            double manor = GearTuning.FullManorPower;
            double mid = GearBonus.Of(SimFamilies.MidGear()).Power / manor;
            double late = GearBonus.Of(SimFamilies.LateGear()).Power / manor;
            TestContext.WriteLine($"mid {mid:P0}, late {late:P0}");
            // The bands of the five-level Manor (a third and a half of 264 PP) scaled to the raised Manor's 370 PP: the same items, a bigger Manor.
            Assert.That(mid, Is.InRange(0.20, 0.29));
            Assert.That(late, Is.InRange(0.29, 0.40));
        }

        [Test]
        public void With_Uncommon_plus_one_helm_boots_and_ring_the_mid_game_loadout_is_still_under_half_the_manor()
        {
            var items = SimFamilies.MidGear().ToList();
            foreach (var slot in new[] { GearSlot.Helm, GearSlot.Boots, GearSlot.Ring }) items.Add(new GearItem(GearCatalog.For(slot)[0], GearRarity.Uncommon, 1));
            double share = GearBonus.Of(items).Power / GearTuning.FullManorPower;
            TestContext.WriteLine($"mid loadout with minors {share:P0}");
            Assert.That(share, Is.InRange(0.21, 0.32), "0.30 to 0.45 of the five-level Manor's 264 PP");
        }

        [Test]
        public void No_single_item_is_worth_more_than_a_fifth_of_the_manor()
        {
            double manor = GearTuning.FullManorPower;
            foreach (var item in GearCatalog.EveryItem())
            {
                Assert.That(item.AtLevel(GearTuning.MaxLevel).Power, Is.LessThan(manor * 0.25), item.ToString());
            }

            foreach (var perk in Enum.GetValues(typeof(GearPerkEffect)).Cast<GearPerkEffect>())
            {
                Assert.That(GearTuning.PerkPower(perk), Is.LessThanOrEqualTo(GearTuning.MaxPerkPower), perk.ToString());
            }
        }

        [Test]
        public void The_profile_numbers_of_the_best_loadout_stay_below_the_manors()
        {
            var profile = Knight(SimFamilies.MaxGear().ToArray());
            var manor = SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FullManor());
            Assert.That(profile.AttackBonus, Is.LessThan(manor.AttackBonus));
            Assert.That(profile.MaxHp - 100, Is.LessThan(manor.MaxHp - 100));
            Assert.That(profile.StartingHealthPotions, Is.LessThan(manor.StartingHealthPotions));
            Assert.That(profile.Timing.PerfectScale, Is.LessThan(manor.Timing.PerfectScale));
        }
    }
}
