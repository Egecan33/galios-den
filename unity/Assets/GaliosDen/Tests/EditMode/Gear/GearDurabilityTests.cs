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
    public sealed class GearDurabilityTests
    {
        private static GearItem Item(string id, GearRarity rarity, int level = 0) => GearItem.Create(id, rarity, level);

        /// <summary>A family wearing one item in each slot.</summary>
        private static Progression Dressed()
        {
            var family = Progression.NewGame(new SeededRandom(4));
            foreach (var item in new[]
            {
                Item("bone-handled-axe", GearRarity.Rare), Item("gravemoss-mail", GearRarity.Rare), Item("gilded-tooth", GearRarity.Rare),
                Item("rusted-barbute", GearRarity.Rare), Item("mud-caked-boots", GearRarity.Rare), Item("signet-of-dust", GearRarity.Rare),
            })
            {
                family.Receive(item);
            }

            family.EquipBest();
            return family;
        }

        /// <summary>Records a run and picks the next heir, as the game does.</summary>
        private static RunSummary Play(Progression family, RunReport report)
        {
            var summary = family.Record(report);
            if (family.NeedsHeir)
            {
                family.OfferChildren(new SeededRandom(9));
                family.ChooseHeir(0);
            }

            return summary;
        }

        private static RunReport Run(int kills, int hits, int floors, RunOutcome outcome = RunOutcome.Escaped)
        {
            var report = new RunReport { Outcome = outcome, Floor = floors + 1, GoldCarried = 0 };
            report.Stats.Kills = kills;
            report.Stats.HitsTaken = hits;
            report.Stats.FloorsCleared = floors;
            return report;
        }

        [Test]
        public void Every_item_starts_whole_and_rarity_and_level_raise_the_maximum()
        {
            foreach (var slot in GearSlots.All)
            {
                int last = 0;
                for (int r = 0; r < GearRarities.Count; r++)
                {
                    int max = GearTuning.MaxDurability(slot, (GearRarity)r, 0);
                    Assert.That(max, Is.GreaterThan(last), slot + " " + (GearRarity)r);
                    last = max;
                }

                Assert.That(GearTuning.MaxDurability(slot, GearRarity.Rare, 5), Is.GreaterThan(GearTuning.MaxDurability(slot, GearRarity.Rare, 0)));
            }

            foreach (var item in GearCatalog.EveryItem())
            {
                Assert.That(item.Durability, Is.EqualTo(item.MaxDurability));
                Assert.That(item.IsBroken, Is.False);
                Assert.That(item.RepairCost, Is.EqualTo(0));
            }
        }

        [Test]
        public void Each_slot_wears_the_way_its_type_says()
        {
            Assert.That(GearTuning.WearOf(GearSlot.Weapon), Is.EqualTo(GearWear.PerFight));
            Assert.That(GearTuning.WearOf(GearSlot.Armor), Is.EqualTo(GearWear.PerHit));
            Assert.That(GearTuning.WearOf(GearSlot.Helm), Is.EqualTo(GearWear.PerHit));
            Assert.That(GearTuning.WearOf(GearSlot.Charm), Is.EqualTo(GearWear.PerFloor));
            Assert.That(GearTuning.WearOf(GearSlot.Boots), Is.EqualTo(GearWear.PerFloor));
            Assert.That(GearTuning.WearOf(GearSlot.Ring), Is.EqualTo(GearWear.PerFloor));
            foreach (var info in GearCatalog.All) Assert.That(info.Wear, Is.EqualTo(GearTuning.WearOf(info.Slot)));
        }

        [Test]
        public void A_run_wears_the_worn_gear_by_fights_hits_and_floors()
        {
            var family = Dressed();
            var worn = family.Gear.Loadout.ToDictionary(i => i.Slot);
            var before = worn.ToDictionary(p => p.Key, p => p.Value.Durability);
            Play(family, Run(kills: 9, hits: 4, floors: 3));
            Assert.That(before[GearSlot.Weapon] - worn[GearSlot.Weapon].Durability, Is.EqualTo(9));
            Assert.That(before[GearSlot.Armor] - worn[GearSlot.Armor].Durability, Is.EqualTo(4));
            Assert.That(before[GearSlot.Helm] - worn[GearSlot.Helm].Durability, Is.EqualTo(4));
            Assert.That(before[GearSlot.Charm] - worn[GearSlot.Charm].Durability, Is.EqualTo(3));
            Assert.That(before[GearSlot.Boots] - worn[GearSlot.Boots].Durability, Is.EqualTo(3));
            Assert.That(before[GearSlot.Ring] - worn[GearSlot.Ring].Durability, Is.EqualTo(3));
        }

        [Test]
        public void Only_worn_gear_wears_and_the_daily_den_does_not_wear_gear()
        {
            var family = Dressed();
            var spare = Item("tallow-dagger", GearRarity.Common);
            family.Receive(spare);
            Play(family, Run(10, 5, 3));
            Assert.That(family.Gear.Find(spare.Key).Durability, Is.EqualTo(spare.MaxDurability));

            var daily = new RunReport { Mode = GameModeId.DailyDen, Outcome = RunOutcome.Escaped, GoldCarried = 5, DailyDate = 20261210 };
            daily.Stats.Kills = 30;
            int weapon = family.Gear.Weapon.Durability;
            Play(family, daily);
            Assert.That(family.Gear.Weapon.Durability, Is.EqualTo(weapon));
        }

        [Test]
        public void A_broken_item_stays_worn_but_gives_nothing_until_it_is_repaired()
        {
            var family = Dressed();
            var axe = family.Gear.Weapon;
            int attack = family.BuildProfile().AttackBonus;
            Assert.That(attack, Is.GreaterThan(0));

            var summary = Play(family, Run(kills: 500, hits: 0, floors: 0));
            Assert.That(axe.IsBroken, Is.True);
            Assert.That(axe.Durability, Is.EqualTo(0));
            Assert.That(summary.GearBroke, Has.Member(axe));
            Assert.That(family.Gear.Weapon, Is.SameAs(axe), "still worn");
            Assert.That(family.BuildProfile().AttackBonus, Is.LessThan(attack));
            Assert.That(family.BuildProfile().Gear.Power, Is.LessThan(GearBonus.Of(family.Gear.Loadout.Concat(new[] { Item("bone-handled-axe", GearRarity.Rare) })).Power));

            Play(family, Run(kills: 5, hits: 0, floors: 0));
            Assert.That(axe.Durability, Is.EqualTo(0), "it stays at zero");

            family.Receive(GearItem.Create("tallow-dagger", GearRarity.Legendary));
            family.Equip(family.Gear.Find("tallow-dagger:Legendary"));
            Assert.That(family.BuildProfile().AttackBonus, Is.GreaterThan(0));
        }

        [Test]
        public void A_fully_broken_loadout_adds_exactly_nothing()
        {
            var items = Dressed().Gear.Loadout.ToList();
            foreach (var item in items) item.Durability = 0;
            var bonus = GearBonus.Of(items);
            Assert.That(bonus.Power, Is.EqualTo(0));
            Assert.That(bonus.Attack, Is.EqualTo(0));
            Assert.That(bonus.MaxHp, Is.EqualTo(0));
            Assert.That(bonus.Perks, Is.Empty);
        }

        [Test]
        public void Repair_costs_gold_scaled_by_rarity_level_and_what_is_missing()
        {
            Assert.That(GearTuning.RepairCost(GearRarity.Rare, 0, 0), Is.EqualTo(0));
            Assert.That(GearTuning.RepairCost(GearRarity.Rare, 0, 1), Is.EqualTo(1), "at least one gold when anything is missing");
            Assert.That(GearTuning.RepairCost(GearRarity.Rare, 0, 40), Is.GreaterThan(GearTuning.RepairCost(GearRarity.Rare, 0, 20)));
            Assert.That(GearTuning.RepairCost(GearRarity.Epic, 0, 40), Is.GreaterThan(GearTuning.RepairCost(GearRarity.Rare, 0, 40)));
            Assert.That(GearTuning.RepairCost(GearRarity.Rare, 4, 40), Is.GreaterThan(GearTuning.RepairCost(GearRarity.Rare, 0, 40)));
            for (int r = 1; r < GearRarities.Count; r++) Assert.That(GearTuning.RepairPointGold[r], Is.GreaterThan(GearTuning.RepairPointGold[r - 1]));

            var item = Item("bone-handled-axe", GearRarity.Rare, 2);
            item.Durability = 0;
            Assert.That(item.RepairCost, Is.EqualTo(GearTuning.RepairCost(GearRarity.Rare, 2, item.MaxDurability)));
        }

        [Test]
        public void Repairing_takes_the_gold_and_restores_full_durability()
        {
            var family = Dressed();
            var axe = family.Gear.Weapon;
            Assert.That(family.CheckRepair(axe), Is.EqualTo(RepairCheck.Whole));
            Assert.That(family.Repair(axe), Is.False);

            Play(family, Run(20, 0, 0));
            int cost = axe.RepairCost;
            Assert.That(cost, Is.GreaterThan(0));
            Assert.That(family.CheckRepair(axe), Is.EqualTo(RepairCheck.Ok).Or.EqualTo(RepairCheck.NeedsGold));
            int wallet = family.Wallet;
            if (wallet < cost)
            {
                Assert.That(family.Repair(axe), Is.False);
                Assert.That(family.Wallet, Is.EqualTo(wallet));
                Play(family, new RunReport { Outcome = RunOutcome.Escaped, Floor = 2, GoldCarried = 5000 });
                wallet = family.Wallet;
            }

            Assert.That(family.Repair(axe), Is.True);
            Assert.That(wallet - family.Wallet, Is.EqualTo(cost));
            Assert.That(axe.Durability, Is.EqualTo(axe.MaxDurability));
            Assert.That(family.CheckRepair(Item("hexwire-whip", GearRarity.Rare)), Is.EqualTo(RepairCheck.NotOwned));
        }

        [Test]
        public void Repair_all_worn_mends_what_the_wallet_reaches_cheapest_first()
        {
            var family = Dressed();
            Play(family, new RunReport { Outcome = RunOutcome.Escaped, Floor = 2, GoldCarried = 100000 });
            Play(family, Run(30, 12, 6));
            int total = family.RepairAllCost;
            Assert.That(total, Is.GreaterThan(0));
            int wallet = family.Wallet;
            Assert.That(family.RepairWorn(), Is.EqualTo(total));
            Assert.That(wallet - family.Wallet, Is.EqualTo(total));
            Assert.That(family.RepairAllCost, Is.EqualTo(0));
        }

        [Test]
        public void Leveling_up_raises_the_maximum_and_the_durability_with_it()
        {
            var family = Dressed();
            var axe = family.Gear.Weapon;
            Play(family, Run(10, 0, 0));
            int before = axe.Durability;
            int max = axe.MaxDurability;
            family.Receive(Item("bone-handled-axe", GearRarity.Legendary));
            family.Receive(Item("bone-handled-axe", GearRarity.Legendary));
            // The Rare axe needs shards of its own: duplicates of it.
            while (family.Gear.Shards < axe.NextLevelCost.Value) family.Receive(Item("bone-handled-axe", GearRarity.Rare));
            Assert.That(family.TryLevelUp(axe), Is.True);
            Assert.That(axe.MaxDurability, Is.GreaterThan(max));
            Assert.That(axe.Durability, Is.GreaterThanOrEqualTo(before));
            Assert.That(axe.MissingDurability, Is.EqualTo(max - before), "the gap does not grow");
        }

        [Test]
        public void Leveling_up_a_broken_item_does_not_mend_it()
        {
            var family = Dressed();
            var axe = family.Gear.Weapon;
            axe.Durability = 0;
            while (family.Gear.Shards < axe.NextLevelCost.Value) family.Receive(Item("bone-handled-axe", GearRarity.Rare));
            Assert.That(family.TryLevelUp(axe), Is.True);
            Assert.That(axe.Level, Is.EqualTo(1));
            Assert.That(axe.IsBroken, Is.True, "only gold mends it");
            Assert.That(axe.RepairCost, Is.EqualTo(GearTuning.RepairCost(GearRarity.Rare, 1, axe.MaxDurability)));
        }

        [Test]
        public void Equip_best_and_the_empty_slots_take_a_whole_item_before_a_broken_one()
        {
            var family = Progression.NewGame(new SeededRandom(4));
            var axe = Item("bone-handled-axe", GearRarity.Epic);
            var whip = Item("hexwire-whip", GearRarity.Rare);
            axe.Durability = 0;
            family.Receive(axe);
            Assert.That(family.Gear.BestFor(GearSlot.Weapon), Is.SameAs(axe), "a broken item is still better than none: it can be mended");
            family.Receive(whip);
            Assert.That(axe.Power, Is.GreaterThan(whip.Power));

            Assert.That(family.FillEmptySlots(), Is.EqualTo(1));
            Assert.That(family.Gear.Weapon, Is.SameAs(whip));
            Assert.That(family.EquipBest(), Is.EqualTo(0), "the working whip is not swapped for the broken axe");
            family.Equip(axe);
            Assert.That(family.EquipBest(), Is.EqualTo(1));
            Assert.That(family.Gear.Weapon, Is.SameAs(whip));

            axe.Durability = axe.MaxDurability;
            family.EquipBest();
            Assert.That(family.Gear.Weapon, Is.SameAs(axe), "mended, it is the best again");
        }

        [Test]
        public void A_leveled_item_brought_home_beats_the_plain_copy_the_family_found_meanwhile()
        {
            var family = Progression.NewGame(new SeededRandom(4));
            var plain = Item("bone-handled-axe", GearRarity.Legendary);
            family.Receive(plain);
            family.EquipBest();

            // The +5 axe an ancestor lost comes back from the body; it has seen some use.
            var lost = Item("bone-handled-axe", GearRarity.Legendary, 5);
            lost.Durability -= 7;
            int shards = family.Gear.Shards;
            var report = new RunReport { Outcome = RunOutcome.Escaped, Floor = 4, GoldCarried = 0 };
            report.Stats.GearFound.Add(lost);
            var summary = Play(family, report);

            var owned = family.Gear.Find(lost.Key);
            Assert.That(owned.Level, Is.EqualTo(5), "the levels are kept");
            Assert.That(owned.MissingDurability, Is.EqualTo(7), "and so is its wear");
            Assert.That(family.Gear.Weapon, Is.SameAs(owned), "still worn");
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(1));
            Assert.That(summary.GearBanked[0].IsDuplicate, Is.True);
            Assert.That(family.Gear.Shards - shards, Is.EqualTo(GearTuning.DuplicateShards(GearRarity.Legendary)), "the plain copy breaks into shards");

            // The other way round nothing is lost either: a plain copy never lowers a leveled one.
            var again = new RunReport { Outcome = RunOutcome.Escaped, Floor = 4, GoldCarried = 0 };
            again.Stats.GearFound.Add(Item("bone-handled-axe", GearRarity.Legendary));
            Play(family, again);
            Assert.That(family.Gear.Find(lost.Key).Level, Is.EqualTo(5));
            Assert.That(family.Gear.Find(lost.Key).MissingDurability, Is.EqualTo(7));
        }

        [Test]
        public void Worn_gear_keeps_its_wear_through_a_save_and_old_saves_load_whole()
        {
            var family = Dressed();
            Play(family, Run(11, 6, 2));
            var loaded = new Progression(family.ToSaveData());
            foreach (var item in family.Gear.Stash)
            {
                var copy = loaded.Gear.Find(item.Key);
                Assert.That(copy.Durability, Is.EqualTo(item.Durability), item.Key);
                Assert.That(copy.MaxDurability, Is.EqualTo(item.MaxDurability));
            }

            var save = family.ToSaveData();
            foreach (var record in save.gear.stash) record.worn = 0;
            foreach (var item in new Progression(save).Gear.Stash) Assert.That(item.Durability, Is.EqualTo(item.MaxDurability));

            save.gear.stash[0].worn = 99999;
            Assert.That(new Progression(save).Gear.Stash[0].Durability, Is.EqualTo(0), "a damaged save cannot go below zero");
        }

        [Test]
        public void Wear_costs_a_real_but_small_share_of_a_typical_runs_gold()
        {
            // A late run: 40 kills, 10 hits, 6 floors on a Rare +2 loadout.
            double total = 0;
            foreach (var slot in GearSlots.All)
            {
                var item = new GearItem(GearCatalog.For(slot)[0], GearRarity.Rare, 2);
                int amount = item.Base.Wear == GearWear.PerFight ? 40 : item.Base.Wear == GearWear.PerHit ? 10 : 6;
                total += GearTuning.RepairCost(item.Rarity, item.Level, amount);
            }

            TestContext.WriteLine("repair per late run: " + total);
            Assert.That(total, Is.InRange(20, 90));
        }

        // ---------- Selling ----------

        [Test]
        public void Selling_pays_gold_removes_the_item_and_pays_less_for_a_worn_out_one()
        {
            var family = Dressed();
            var tooth = family.Gear.Charm;
            int whole = tooth.SellValue;
            Assert.That(whole, Is.EqualTo(GearTuning.SellValue(tooth.Rarity, tooth.Level, 1)));
            tooth.Durability = 0;
            Assert.That(tooth.SellValue, Is.LessThan(whole));
            Assert.That(tooth.SellValue, Is.GreaterThan(0));

            int wallet = family.Wallet;
            Assert.That(family.Sell(tooth), Is.EqualTo(tooth.SellValue));
            Assert.That(family.Wallet - wallet, Is.EqualTo(tooth.SellValue));
            Assert.That(family.Gear.Owns(tooth), Is.False);
            Assert.That(family.Gear.Charm, Is.Null);
            Assert.That(family.Sell(tooth), Is.EqualTo(-1));
            Assert.That(family.Codex.HasFound(tooth), Is.True, "the codex remembers what was sold");
        }

        [Test]
        public void Selling_pays_more_for_rarer_and_higher_level_items_and_far_less_than_a_pull_costs()
        {
            for (int r = 1; r < GearRarities.Count; r++) Assert.That(GearTuning.SellGold[r], Is.GreaterThan(GearTuning.SellGold[r - 1]));
            Assert.That(GearTuning.SellValue(GearRarity.Rare, 3, 1), Is.GreaterThan(GearTuning.SellValue(GearRarity.Rare, 0, 1)));

            // The shrine's average pull sells for much less than the pull costs: selling is not a way to farm gold.
            double mean = 0;
            for (int r = 0; r < GearRarities.Count; r++) mean += ShrineTuning.RatePercent[r] / 100.0 * GearTuning.SellGold[r];
            TestContext.WriteLine("mean sale of a pull: " + mean);
            Assert.That(mean, Is.LessThan(ShrineTuning.SinglePullCost * 0.5));
        }

        [Test]
        public void Salvaging_pays_shards_and_selling_pays_gold_each_a_different_sink_and_source()
        {
            var family = Dressed();
            var ring = family.Gear.Find("signet-of-dust:Rare");
            int shards = family.Gear.Shards;
            int wallet = family.Wallet;
            family.Salvage(ring);
            Assert.That(family.Gear.Shards, Is.GreaterThan(shards));
            Assert.That(family.Wallet, Is.EqualTo(wallet), "salvaging gives no gold");
            var boots = family.Gear.Find("mud-caked-boots:Rare");
            shards = family.Gear.Shards;
            family.Sell(boots);
            Assert.That(family.Gear.Shards, Is.EqualTo(shards), "selling gives no shards");
        }

        // ---------- The codex and the lessons ----------

        [Test]
        public void Every_item_the_family_holds_is_listed_in_the_codex_and_the_list_is_saved()
        {
            var family = Progression.NewGame(new SeededRandom(1));
            var axe = Item("bone-handled-axe", GearRarity.Epic);
            Assert.That(family.Codex.HasFound(axe), Is.False);
            family.Receive(axe);
            Assert.That(family.Codex.HasFound(axe), Is.True);
            Assert.That(family.Codex.HasFoundGear("bone-handled-axe:Epic"), Is.True);

            var report = new RunReport { Outcome = RunOutcome.Escaped, Floor = 3, GoldCarried = 2000 };
            var hammer = Item("gatebar-maul", GearRarity.Rare);
            report.Stats.GearFound.Add(hammer);
            Play(family, report);
            Assert.That(family.Codex.HasFound(hammer), Is.True);
            family.PullShrine(10, new SeededRandom(3));
            Assert.That(family.Codex.FoundGear.Count, Is.EqualTo(family.Gear.Stash.Count), "everything held is listed");

            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.Codex.FoundGear, Is.EquivalentTo(family.Codex.FoundGear));
            var old = family.ToSaveData();
            old.codex.gear = null;
            Assert.That(new Progression(old).Codex.FoundGear, Is.Empty);
        }

        [Test]
        public void A_fall_does_not_list_gear_that_was_never_banked()
        {
            var family = Progression.NewGame(new SeededRandom(1));
            var report = new RunReport { Outcome = RunOutcome.Fallen, Floor = 3, GoldCarried = 5 };
            var hammer = Item("gatebar-maul", GearRarity.Rare);
            report.Stats.GearFound.Add(hammer);
            Play(family, report);
            Assert.That(family.Codex.HasFound(hammer), Is.False);
        }

        [Test]
        public void There_is_a_first_meeting_lesson_for_every_new_gear_rule()
        {
            foreach (GearLesson gear in System.Enum.GetValues(typeof(GearLesson)))
            {
                var lesson = LessonCatalog.For(gear);
                Assert.That(lesson.Kind, Is.EqualTo(LessonKind.Gear));
                Assert.That(lesson.Lines.Count, Is.InRange(2, 3));
            }

            var family = Progression.NewGame(new SeededRandom(1));
            var durability = LessonCatalog.For(GearLesson.Durability);
            Assert.That(family.HasLearned(durability), Is.False);
            family.MarkLearned(durability);
            Assert.That(new Progression(family.ToSaveData()).HasLearned(durability), Is.True);
        }

        [Test]
        public void The_run_counts_floors_cleared()
        {
            var setup = new RunSetup(SimFamilies.Profile(HeroClassId.Knight, null, SimFamilies.FullManor(), SimFamilies.ThreeHeirlooms, null, GameModeId.Bloodline, SimFamilies.LateGear()), 3);
            var run = RunSimulator.Simulate(setup, GaliosDen.Core.Combat.PilotSkill.Perfect, BotPolicy.Pushing(3), 1);
            Assert.That(run.Stats.FloorsCleared, Is.GreaterThanOrEqualTo(3));
            Assert.That(run.Stats.FloorsCleared, Is.LessThanOrEqualTo(run.Floor));
        }
    }
}
