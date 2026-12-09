using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>The Armory tab end to end: wearing, levelling, mending, parting with gear, the shrine and the packs.</summary>
    public sealed class ArmoryTests
    {
        private const string Shelf = "Content/Armory/Sheet/Body/GEAR Shelf/Gear/Content/";

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        // ---------- A family with gear ----------

        internal static GearItem Item(string id, GearRarity rarity) => GearItem.Create(id, rarity);

        /// <summary>An escape that banks gold and wears what is worn.</summary>
        internal static RunSummary Bank(Progression family, int gold, int kills = 0, int hits = 0, int floors = 0, BossId? boss = null)
        {
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = floors + 1, GoldCarried = gold };
            report.Stats.Kills = kills;
            report.Stats.HitsTaken = hits;
            report.Stats.FloorsCleared = floors;
            if (boss.HasValue) report.Stats.BossesDefeated.Add(boss.Value);
            return family.Record(report);
        }

        /// <summary>One worn item in every slot, a few loose ones in the stash and gold to spend.</summary>
        internal static void Stock(Progression family, int gold = 4000)
        {
            family.TutorialDone = true;
            foreach (var item in new[]
            {
                Item("bone-handled-axe", GearRarity.Rare), Item("gravemoss-mail", GearRarity.Epic), Item("gilded-tooth", GearRarity.Uncommon),
                Item("rusted-barbute", GearRarity.Rare), Item("mud-caked-boots", GearRarity.Common), Item("signet-of-dust", GearRarity.Legendary),
            })
            {
                family.Receive(item);
            }

            family.EquipBest();
            family.Receive(Item("bone-handled-axe", GearRarity.Common));
            family.Receive(Item("gravemoss-mail", GearRarity.Uncommon));
            family.Receive(Item("rusted-barbute", GearRarity.Common));
            family.Receive(Item("gilded-tooth", GearRarity.Common));
            var other = GearCatalog.For(GearSlot.Weapon).First(b => b.Id != "bone-handled-axe");
            family.Receive(new GearItem(other, GearRarity.Uncommon));
            if (gold > 0) Bank(family, gold);
        }

        private static ArmoryPage Armory => UiHarness.Context.Hall.ArmoryPage;

        private static IEnumerator Open(System.Action<Progression> prepare, int width = 1080, int height = 1920)
        {
            yield return UiHarness.Load(prepare);
            yield return UiHarness.Resolution(width, height);
            yield return UiHarness.Wait(0.4f);
            UiHarness.Context.Hall.Select(HallTab.Armory);
            Armory.Dice = new SeededRandom(21);
            yield return UiHarness.Wait(0.7f);
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
        }

        // ---------- The gear shelf ----------

        [UnityTest]
        public IEnumerator The_armory_shows_the_worn_slots_and_the_stash() => GearShelfAt(1080, 1920, "armory-gear");

        [UnityTest]
        public IEnumerator The_armory_fits_a_tall_phone() => GearShelfAt(1080, 2340, "armory-gear-phone");

        [UnityTest]
        public IEnumerator The_armory_fits_at_390x664() => GearShelfAt(780, 1328, "armory-gear-390x664");

        [UnityTest]
        public IEnumerator The_armory_fits_at_360x640() => GearShelfAt(720, 1280, "armory-gear-360x640");

        private static IEnumerator GearShelfAt(int width, int height, string capture)
        {
            yield return Open(family => Stock(family), width, height);
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            Assert.That(UiHarness.Context.Hall.Tab, Is.EqualTo(HallTab.Armory));

            foreach (var slot in GearSlots.All)
            {
                var card = armory.WornCard(slot);
                Assert.That(card.Item, Is.SameAs(family.Gear.Equipped(slot)), slot + " card shows another item");
                Assert.That(card.NameText, Is.EqualTo(family.Gear.Equipped(slot).Name));
            }

            int loose = family.Gear.Stash.Count(i => !family.Gear.IsEquipped(i));
            Assert.That(loose, Is.GreaterThanOrEqualTo(5));
            Assert.That(armory.StashShown, Is.EqualTo(loose), "the stash lists everything that is not worn");
            Assert.That(armory.ShardsText, Does.Contain(family.Gear.Shards.ToString()));

            // The default order is rarest first.
            for (int i = 1; i < armory.StashShown; i++)
            {
                Assert.That(armory.StashCard(i - 1).Item.Rarity, Is.GreaterThanOrEqualTo(armory.StashCard(i).Item.Rarity), "the stash is not sorted by rarity");
            }

            var names = new List<string>();
            foreach (var slot in GearSlots.All) names.Add(Shelf + "Worn " + slot);
            names.Add(Shelf + "EquipBest");
            names.Add(Shelf + "RepairAll");
            names.Add(Shelf + "Sort");
            names.Add(Shelf + "Filter All");
            foreach (var slot in GearSlots.All) names.Add(Shelf + "Filter " + slot);
            names.Add("TabBar");
            var problems = UiHarness.Problems("Hall", names);
            var tabs = Enumerable.Range(0, 7).Select(i => "TabBar/Tabs/" + UiHarness.Find("Hall/TabBar/Tabs").transform.GetChild(i).name).ToList();
            problems.AddRange(UiHarness.Problems("Hall", tabs));

            // Every control of the page is big enough for a thumb.
            var page = UiHarness.Find("Hall/Content/Armory").GetComponent<RectTransform>();
            foreach (var button in page.GetComponentsInChildren<Button>(false))
            {
                var size = ((RectTransform)button.transform).rect.size;
                if (size.x < 96f || size.y < 96f) problems.Add(button.name + " is too small to tap: " + size);
            }

            Assert.That(problems, Is.Empty);
            yield return UiHarness.Capture(capture);
        }

        [UnityTest]
        public IEnumerator The_stash_filters_by_slot_and_sorts_by_power()
        {
            yield return Open(family => Stock(family));
            var family = UiHarness.Context.Progression;
            var armory = Armory;

            armory.SetFilter((int)GearSlot.Weapon);
            yield return null;
            Assert.That(armory.Filter, Is.EqualTo(GearSlot.Weapon));
            int weapons = family.Gear.Stash.Count(i => i.Slot == GearSlot.Weapon && !family.Gear.IsEquipped(i));
            Assert.That(armory.StashShown, Is.EqualTo(weapons));
            for (int i = 0; i < armory.StashShown; i++) Assert.That(armory.StashCard(i).Item.Slot, Is.EqualTo(GearSlot.Weapon));

            armory.SetFilter((int)GearSlot.Weapon);
            yield return null;
            Assert.That(armory.Filter, Is.Null, "tapping the filter again shows every slot");

            armory.SortButton.Press();
            yield return null;
            Assert.That(armory.SortedByPower, Is.True);
            for (int i = 1; i < armory.StashShown; i++)
            {
                Assert.That(armory.StashCard(i - 1).Item.Power, Is.GreaterThanOrEqualTo(armory.StashCard(i).Item.Power), "the stash is not sorted by power");
            }
        }

        [UnityTest]
        public IEnumerator An_item_is_worn_and_taken_off_from_its_sheet()
        {
            yield return Open(family => Stock(family));
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            var worn = family.Gear.Equipped(GearSlot.Weapon);
            var loose = family.Gear.Find(GearItem.KeyOf("bone-handled-axe", GearRarity.Common));
            var card = Enumerable.Range(0, armory.StashShown).Select(armory.StashCard).First(c => ReferenceEquals(c.Item, loose));

            card.Press();
            yield return UiHarness.Wait(0.5f);
            var sheet = armory.Sheet;
            Assert.That(sheet.Visible, Is.True, "tapping an item did not open its sheet");
            Assert.That(sheet.Item, Is.SameAs(loose));
            Assert.That(sheet.LineCount, Is.GreaterThanOrEqualTo(worn.Lines.Count), "the lines the worn item would lose are listed too");
            Assert.That(sheet.LineText(0), Is.EqualTo(loose.Primary.Text));
            Assert.That(sheet.LineChange(0), Does.StartWith("-"), "a Common against the Rare worn is a loss");
            Assert.That(sheet.LineChangeColor(0), Is.EqualTo(UiColors.Danger));
            yield return UiHarness.Capture("armory-sheet");

            sheet.EquipButton.Press();
            yield return null;
            Assert.That(family.Gear.Equipped(GearSlot.Weapon), Is.SameAs(loose), "EQUIP did not wear the item");
            Assert.That(armory.WornCard(GearSlot.Weapon).Item, Is.SameAs(loose), "the worn card did not follow");
            Assert.That(sheet.EquipButton.LabelText, Is.EqualTo("TAKE OFF"));
            Assert.That(sheet.LineChange(0), Is.Empty, "the worn item has nothing to compare with");

            sheet.EquipButton.Press();
            yield return null;
            Assert.That(family.Gear.Equipped(GearSlot.Weapon), Is.Null, "TAKE OFF did not empty the slot");
            Assert.That(armory.WornCard(GearSlot.Weapon).Empty, Is.True);
            Assert.That(sheet.LineChange(0), Does.StartWith("+"), "against an empty slot every line is a gain");
            Assert.That(sheet.LineChangeColor(0), Is.EqualTo(UiColors.Heal));

            sheet.CloseButton.Press();
            yield return UiHarness.Wait(0.4f);
            Assert.That(sheet.Visible, Is.False);

            armory.EquipBestButton.Press();
            yield return null;
            Assert.That(family.Gear.Equipped(GearSlot.Weapon), Is.SameAs(worn), "EQUIP BEST did not put the best weapon back");
            Assert.That(armory.EquipBestButton.Locked, Is.True, "nothing better waits, so the button says so");
        }

        [UnityTest]
        public IEnumerator Level_up_spends_shards_and_says_why_when_it_cannot()
        {
            yield return Open(family => Stock(family));
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            var axe = family.Gear.Equipped(GearSlot.Weapon);
            int cost = axe.NextLevelCost.Value;
            Assert.That(family.Gear.Shards, Is.LessThan(cost), "the family starts without the shards");

            armory.WornCard(GearSlot.Weapon).Press();
            yield return UiHarness.Wait(0.4f);
            var sheet = armory.Sheet;
            Assert.That(sheet.LevelButton.Locked, Is.True, "level up is offered without the shards");
            sheet.LevelButton.Press();
            yield return null;
            Assert.That(axe.Level, Is.EqualTo(0), "a locked button still levelled the item");

            // Copies of an owned item turn into shards.
            while (family.Gear.Shards < cost) family.Receive(Item("bone-handled-axe", GearRarity.Rare));
            yield return null;
            Assert.That(sheet.LevelButton.Locked, Is.False, "the button did not unlock with the shards in hand");
            Assert.That(sheet.LevelButton.LabelText, Does.Contain(cost.ToString()));
            int before = family.Gear.Shards;
            double power = axe.Power;

            sheet.LevelButton.Press();
            yield return null;
            Assert.That(axe.Level, Is.EqualTo(1));
            Assert.That(family.Gear.Shards, Is.EqualTo(before - cost));
            Assert.That(axe.Power, Is.GreaterThan(power));
            Assert.That(armory.WornCard(GearSlot.Weapon).KickerText, Does.Contain("+1"));
        }

        [UnityTest]
        public IEnumerator Worn_gear_is_mended_for_gold_one_item_or_all()
        {
            yield return Open(family =>
            {
                Stock(family, 0);
                Bank(family, 6000, kills: 30, hits: 40, floors: 6);
            });
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            var axe = family.Gear.Equipped(GearSlot.Weapon);
            Assert.That(axe.MissingDurability, Is.GreaterThan(0), "thirty fights wear a weapon");
            Assert.That(armory.WornCard(GearSlot.Weapon).BarValue, Is.LessThan(1f));

            armory.WornCard(GearSlot.Weapon).Press();
            yield return UiHarness.Wait(0.4f);
            var sheet = armory.Sheet;
            int cost = axe.RepairCost;
            int wallet = family.Wallet;
            Assert.That(sheet.RepairButton.Locked, Is.False);
            Assert.That(sheet.RepairButton.LabelText, Does.Contain(cost.ToString()));
            sheet.RepairButton.Press();
            yield return null;
            Assert.That(axe.MissingDurability, Is.EqualTo(0), "REPAIR did not mend the item");
            Assert.That(family.Wallet, Is.EqualTo(wallet - cost));
            Assert.That(sheet.RepairButton.Locked, Is.True, "a whole item still offers a repair");
            sheet.CloseButton.Press();
            yield return UiHarness.Wait(0.3f);

            int all = family.RepairAllCost;
            Assert.That(all, Is.GreaterThan(0), "armor, helm, charm, boots and ring are still worn down");
            Assert.That(armory.RepairAllButton.LabelText, Does.Contain(all.ToString()));
            wallet = family.Wallet;
            armory.RepairAllButton.Press();
            yield return null;
            Assert.That(family.RepairAllCost, Is.EqualTo(0));
            Assert.That(family.Wallet, Is.EqualTo(wallet - all));
            Assert.That(armory.RepairAllButton.Locked, Is.True);
            foreach (var slot in GearSlots.All) Assert.That(armory.WornCard(slot).Item.MissingDurability, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Selling_a_common_is_done_at_once_and_a_rare_asks_first()
        {
            yield return Open(family => Stock(family));
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            var sheet = armory.Sheet;

            var common = family.Gear.Find(GearItem.KeyOf("rusted-barbute", GearRarity.Common));
            sheet.Open(common);
            yield return UiHarness.Wait(0.3f);
            int wallet = family.Wallet;
            int value = common.SellValue;
            sheet.SellButton.Press();
            yield return null;
            Assert.That(family.Gear.Owns(common), Is.False, "a Common sells without asking");
            Assert.That(family.Wallet, Is.EqualTo(wallet + value));
            yield return UiHarness.Wait(0.4f);
            Assert.That(sheet.Visible, Is.False, "the sheet of a sold item stays open");

            var rare = family.Gear.Equipped(GearSlot.Helm);
            Assert.That(rare.Rarity, Is.EqualTo(GearRarity.Rare));
            sheet.Open(rare);
            yield return UiHarness.Wait(0.3f);
            wallet = family.Wallet;
            sheet.SellButton.Press();
            yield return null;
            Assert.That(sheet.Confirming, Is.True, "a Rare sold without asking");
            Assert.That(family.Gear.Owns(rare), Is.True);
            yield return UiHarness.Capture("armory-confirm");

            sheet.KeepButton.Press();
            yield return null;
            Assert.That(sheet.Confirming, Is.False);
            Assert.That(family.Gear.Owns(rare), Is.True, "KEEP IT sold the item");

            sheet.SellButton.Press();
            yield return null;
            value = rare.SellValue;
            sheet.ConfirmButton.Press();
            yield return null;
            Assert.That(family.Gear.Owns(rare), Is.False, "the confirmed sale did not happen");
            Assert.That(family.Wallet, Is.EqualTo(wallet + value));
            Assert.That(family.Gear.Equipped(GearSlot.Helm), Is.Null, "a sold item is still worn");
            Assert.That(armory.WornCard(GearSlot.Helm).Empty, Is.True);
        }

        [UnityTest]
        public IEnumerator Salvage_gives_shards_and_asks_first_for_a_rare()
        {
            yield return Open(family => Stock(family));
            var family = UiHarness.Context.Progression;
            var sheet = Armory.Sheet;

            var common = family.Gear.Find(GearItem.KeyOf("gilded-tooth", GearRarity.Common));
            sheet.Open(common);
            yield return UiHarness.Wait(0.3f);
            int shards = family.Gear.Shards;
            int value = common.SalvageValue;
            Assert.That(sheet.SalvageButton.LabelText, Does.Contain(value.ToString()));
            sheet.SalvageButton.Press();
            yield return null;
            Assert.That(family.Gear.Owns(common), Is.False);
            Assert.That(family.Gear.Shards, Is.EqualTo(shards + value));
            yield return UiHarness.Wait(0.4f);

            var epic = family.Gear.Equipped(GearSlot.Armor);
            sheet.Open(epic);
            yield return UiHarness.Wait(0.3f);
            shards = family.Gear.Shards;
            value = epic.SalvageValue;
            sheet.SalvageButton.Press();
            yield return null;
            Assert.That(sheet.Confirming, Is.True, "an Epic was salvaged without asking");
            Assert.That(family.Gear.Owns(epic), Is.True);
            sheet.ConfirmButton.Press();
            yield return null;
            Assert.That(family.Gear.Owns(epic), Is.False);
            Assert.That(family.Gear.Shards, Is.EqualTo(shards + value));
            Assert.That(Armory.ShardsText, Does.Contain(family.Gear.Shards.ToString()));
        }

        // ---------- The shrine ----------

        [UnityTest]
        public IEnumerator One_pull_costs_gold_plays_a_reveal_and_lands_in_the_stash()
        {
            yield return Open(family => Stock(family));
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            armory.Pick(ArmoryPage.Shelf.Shrine);
            yield return UiHarness.Wait(0.6f);

            // The odds and the pity are on the shelf as plain numbers.
            for (int i = 0; i < GearRarities.Count; i++)
            {
                Assert.That(armory.RateText((GearRarity)i), Is.EqualTo(ShrineTuning.RatePercent[i] + "%"));
            }

            Assert.That(armory.EpicPityText, Does.Contain(family.Gear.Pity.PullsToEpic.ToString()));
            Assert.That(armory.LegendaryPityText, Does.Contain(family.Gear.Pity.PullsToLegendary.ToString()));
            Assert.That(armory.PullOneButton.LabelText, Does.Contain(ShrineTuning.SinglePullCost.ToString()));
            Assert.That(armory.PullTenButton.LabelText, Does.Contain(ShrineTuning.TenPullCost.ToString()));
            Assert.That(UiHarness.Find("Hall/Content/Armory/Sheet/Body/SHRINE Shelf/GoldOnly").activeInHierarchy, Is.True, "the shrine does not say it takes gold only");
            Assert.That(ArmoryPage.ShrineNote, Does.Contain("gold"));
            yield return UiHarness.Capture("armory-shrine");

            int wallet = family.Wallet;
            int pulls = family.Gear.Pity.TotalPulls;
            int owned = family.Gear.Stash.Count;
            int shards = family.Gear.Shards;
            armory.PullOneButton.Press();
            yield return null;
            var reveal = armory.Reveal;
            Assert.That(reveal.Showing, Is.True, "the pull played no reveal");
            Assert.That(family.Wallet, Is.EqualTo(wallet - ShrineTuning.SinglePullCost));
            Assert.That(family.Gear.Pity.TotalPulls, Is.EqualTo(pulls + 1));
            Assert.That(reveal.Count, Is.EqualTo(1));
            Assert.That(reveal.InSummary, Is.False, "the reveal went straight to its summary");

            yield return Until(() => reveal.InSummary, 12f);
            Assert.That(reveal.InSummary, Is.True, "the reveal never reached its summary");
            Assert.That(reveal.Revealed, Is.EqualTo(1));
            Assert.That(reveal.TileShown(0), Is.True);
            Assert.That(reveal.TileShown(1), Is.False);
            bool copy = family.Gear.Stash.Count == owned;
            if (copy)
            {
                Assert.That(reveal.TileTag(0), Does.Contain("SHARDS"));
                Assert.That(family.Gear.Shards, Is.GreaterThan(shards));
            }
            else
            {
                Assert.That(reveal.TileTag(0), Is.EqualTo("NEW"));
            }
            yield return UiHarness.Wait(0.5f);
            yield return UiHarness.Capture("armory-pull-summary");

            reveal.DoneButton.Press();
            yield return UiHarness.Wait(0.4f);
            Assert.That(reveal.Showing, Is.False);
            Assert.That(armory.EpicPityText, Does.Contain(family.Gear.Pity.PullsToEpic.ToString()), "the pity counter did not follow the pull");
        }

        [UnityTest]
        public IEnumerator Ten_pulls_reveal_in_sequence_and_a_tap_skips_to_the_summary()
        {
            yield return Open(family => Stock(family));
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            armory.Pick(ArmoryPage.Shelf.Shrine);
            yield return UiHarness.Wait(0.4f);

            int wallet = family.Wallet;
            armory.PullTenButton.Press();
            yield return null;
            var reveal = armory.Reveal;
            Assert.That(reveal.Showing, Is.True);
            Assert.That(reveal.Count, Is.EqualTo(ShrineTuning.TenPulls));
            Assert.That(family.Wallet, Is.EqualTo(wallet - ShrineTuning.TenPullCost));

            // The items come one after another.
            yield return Until(() => reveal.Revealed >= 2, 20f);
            Assert.That(reveal.Revealed, Is.GreaterThanOrEqualTo(2), "the pulls are not revealed one by one");
            Assert.That(reveal.InSummary, Is.False);
            yield return UiHarness.Capture("armory-reveal");

            reveal.SkipButton.Press();
            yield return Until(() => reveal.InSummary, 2f);
            Assert.That(reveal.InSummary, Is.True, "the skip did not reach the summary");
            Assert.That(reveal.Revealed, Is.LessThan(ShrineTuning.TenPulls), "the skip waited for every reveal");
            for (int i = 0; i < ShrineTuning.TenPulls; i++) Assert.That(reveal.TileShown(i), Is.True, "tile " + i + " is missing from the summary");
            Assert.That(reveal.TotalsText, Does.Contain(ShrineTuning.TenPullCost.ToString()));
            Assert.That(reveal.PityText, Does.Contain(family.Gear.Pity.PullsToLegendary.ToString()));
            yield return UiHarness.Wait(0.8f);
            yield return UiHarness.Capture("armory-ten-summary");

            reveal.DoneButton.Press();
            yield return UiHarness.Wait(0.4f);
            Assert.That(reveal.Showing, Is.False);
        }

        [UnityTest]
        public IEnumerator A_pull_the_family_cannot_pay_for_says_so()
        {
            yield return Open(family => Stock(family, 0));
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            armory.Pick(ArmoryPage.Shelf.Shrine);
            yield return UiHarness.Wait(0.4f);
            Assert.That(family.Wallet, Is.LessThan(ShrineTuning.SinglePullCost));
            Assert.That(armory.PullOneButton.Locked, Is.True);
            Assert.That(armory.PullTenButton.Locked, Is.True);
            int owned = family.Gear.Stash.Count;
            armory.PullOneButton.Press();
            armory.Pull(1);
            yield return null;
            Assert.That(armory.Reveal.Showing, Is.False);
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(owned));
        }

        // ---------- The packs ----------

        [UnityTest]
        public IEnumerator Buying_a_pack_tears_it_open_and_shows_what_came_out()
        {
            yield return Open(family =>
            {
                Stock(family, 0);
                Bank(family, 3000, boss: BossId.Galio);
            });
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            armory.Pick(ArmoryPage.Shelf.Packs);
            yield return UiHarness.Wait(0.7f);
            yield return UiHarness.Capture("armory-packs");

            var pack = PackCatalog.Get(PackId.CryptCache);
            Assert.That(family.CheckPack(pack.Id), Is.EqualTo(PackCheck.Ok));
            Assert.That(armory.PackButton(pack.Id).Locked, Is.False);
            Assert.That(armory.PackButton(pack.Id).LabelText, Does.Contain(pack.Price.ToString()));
            Assert.That(armory.PackLockText(pack.Id), Does.Contain(GearRarities.NameOf(pack.GuaranteeFloor)));
            Assert.That(armory.PackOddsText(pack.Id), Does.Contain(ShrineTuning.RatePercent[0] + "%"), "the odds of each item are not on the card");

            int wallet = family.Wallet;
            armory.PackButton(pack.Id).Press();
            yield return null;
            var reveal = armory.Reveal;
            Assert.That(reveal.Showing, Is.True, "the pack played no opening");
            Assert.That(reveal.Count, Is.EqualTo(pack.ItemCount));
            Assert.That(family.Wallet, Is.EqualTo(wallet - pack.Price));
            yield return UiHarness.Wait(0.5f);
            yield return UiHarness.Capture("armory-pack-opening");

            yield return Until(() => reveal.InSummary, 25f);
            Assert.That(reveal.InSummary, Is.True, "the pack never showed what came out");
            Assert.That(reveal.Revealed, Is.EqualTo(pack.ItemCount));
            for (int i = 0; i < pack.ItemCount; i++) Assert.That(reveal.TileShown(i), Is.True);
            Assert.That(reveal.TileShown(pack.ItemCount), Is.False);
            reveal.DoneButton.Press();
            yield return UiHarness.Wait(0.4f);
            Assert.That(reveal.Showing, Is.False);
        }

        [UnityTest]
        public IEnumerator A_locked_pack_names_its_boss_and_cannot_be_bought()
        {
            yield return Open(family => Stock(family));
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            armory.Pick(ArmoryPage.Shelf.Packs);
            yield return UiHarness.Wait(0.5f);

            var pack = PackCatalog.Get(PackId.RoyalCoffer);
            string boss = BossCatalog.Get(pack.RequiredBoss).Name;
            Assert.That(family.CheckPack(pack.Id), Is.EqualTo(PackCheck.Locked));
            Assert.That(armory.PackButton(pack.Id).Locked, Is.True);
            Assert.That(armory.PackLockText(pack.Id), Does.Contain(boss), "the locked pack does not name its boss");

            int wallet = family.Wallet;
            int owned = family.Gear.Stash.Count;
            armory.PackButton(pack.Id).Press();
            armory.Buy(pack.Id);
            yield return null;
            Assert.That(armory.Reveal.Showing, Is.False, "a locked pack opened");
            Assert.That(family.Wallet, Is.EqualTo(wallet));
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(owned));
        }
    }
}
