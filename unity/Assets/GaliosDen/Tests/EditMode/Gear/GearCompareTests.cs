using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class GearCompareTests
    {
        private static GearItem Item(string id, GearRarity rarity, int level = 0) => GearItem.Create(id, rarity, level);

        [Test]
        public void An_empty_slot_makes_every_line_a_gain()
        {
            var axe = Item("bone-handled-axe", GearRarity.Epic);
            var compare = GearComparison.Of(axe, null);

            Assert.That(compare.Worn, Is.Null);
            Assert.That(compare.IsWorn, Is.False);
            Assert.That(compare.Lines.Count, Is.EqualTo(axe.Lines.Count));
            Assert.That(compare.Lines.All(l => l.Sign == 1 && l.OnItem), Is.True);
            Assert.That(compare.Lines[0].IsPrimary, Is.True);
            Assert.That(compare.Lines[0].Change, Is.EqualTo(axe.Primary.Value));
            Assert.That(compare.PowerChange, Is.EqualTo(axe.Power).Within(1e-9));
        }

        [Test]
        public void A_rarer_copy_of_the_same_base_gains_on_every_shared_line()
        {
            var common = Item("bone-handled-axe", GearRarity.Common);
            var rare = Item("bone-handled-axe", GearRarity.Rare);

            var up = GearComparison.Of(rare, common);
            var primary = up.Lines.First(l => l.IsPrimary);
            Assert.That(primary.Worn, Is.EqualTo(common.Primary.Value));
            Assert.That(primary.Change, Is.EqualTo(GearTuning.Round(primary.Stat, rare.Primary.Value - common.Primary.Value)));
            Assert.That(primary.Sign, Is.EqualTo(1));
            Assert.That(up.PowerChange, Is.GreaterThan(0));

            var down = GearComparison.Of(common, rare);
            Assert.That(down.Lines.First(l => l.IsPrimary).Sign, Is.EqualTo(-1));
            Assert.That(down.PowerChange, Is.EqualTo(-up.PowerChange).Within(1e-9));
        }

        [Test]
        public void Stats_only_the_worn_item_has_are_listed_as_losses()
        {
            var worn = Item("bone-handled-axe", GearRarity.Epic);
            var bare = Item("bone-handled-axe", GearRarity.Common);
            var compare = GearComparison.Of(bare, worn);

            int lost = worn.Lines.Count - bare.Lines.Count;
            Assert.That(lost, Is.GreaterThan(0), "an Epic carries affixes a Common lacks");
            var losses = compare.Lines.Where(l => !l.OnItem).ToList();
            Assert.That(losses.Count, Is.EqualTo(lost));
            Assert.That(losses.All(l => l.Sign == -1 && l.Value == 0 && l.Worn > 0), Is.True);
            Assert.That(losses.All(l => l.Text == GearTuning.Format(l.Stat, l.Worn)), Is.True);
            Assert.That(compare.Lines.Count, Is.EqualTo(worn.Lines.Count));
        }

        [Test]
        public void The_worn_item_compares_to_itself_with_no_change()
        {
            var worn = Item("gravemoss-mail", GearRarity.Legendary, 2);
            var compare = GearComparison.Of(worn, worn);

            Assert.That(compare.IsWorn, Is.True);
            Assert.That(compare.Lines.Count, Is.EqualTo(worn.Lines.Count));
            Assert.That(compare.Lines.All(l => l.Sign == 0 && l.ChangeText.TrimEnd('%') == "0"), Is.True);
            Assert.That(compare.PowerChange, Is.EqualTo(0));
        }

        [Test]
        public void Change_text_is_signed_and_marks_percent_stats()
        {
            Assert.That(new GearDelta(GearStat.Attack, 6, 4, true).ChangeText, Is.EqualTo("+2"));
            Assert.That(new GearDelta(GearStat.Attack, 3, 4.5, true).ChangeText, Is.EqualTo("-1.5"));
            Assert.That(new GearDelta(GearStat.MaxHp, 20, 8, true).ChangeText, Is.EqualTo("+12"));
            Assert.That(new GearDelta(GearStat.GoldFind, 7.5, 5, false).ChangeText, Is.EqualTo("+2.5%"));
            Assert.That(new GearDelta(GearStat.DamageReduction, 0, 3, false).ChangeText, Is.EqualTo("-3%"));
            Assert.That(new GearDelta(GearStat.StartingFocus, 1, 1, false).ChangeText, Is.EqualTo("0"));
            Assert.That(GearComparison.IsPercent(GearStat.PerfectWindow), Is.True);
            Assert.That(GearComparison.IsPercent(GearStat.StartingFocus), Is.False);
        }

        [Test]
        public void Salvage_value_is_what_salvaging_gives()
        {
            var family = Progression.NewGame(new SeededRandom(9));
            var plain = Item("bone-handled-axe", GearRarity.Rare);
            family.Receive(plain);
            Assert.That(plain.SalvageValue, Is.EqualTo(GearTuning.SalvageShards(GearRarity.Rare)));

            // A second copy turns into shards; spend what the family has on levels and the item is worth more.
            for (int i = 0; i < 12; i++) family.Receive(Item("bone-handled-axe", GearRarity.Rare));
            int levels = 0;
            while (family.TryLevelUp(plain)) levels++;
            Assert.That(levels, Is.GreaterThan(0), "twelve duplicates pay for at least one level");
            Assert.That(plain.SalvageValue, Is.GreaterThan(GearTuning.SalvageShards(GearRarity.Rare)));

            int promised = plain.SalvageValue;
            int before = family.Gear.Shards;
            Assert.That(family.Salvage(plain), Is.EqualTo(promised));
            Assert.That(family.Gear.Shards, Is.EqualTo(before + promised));
        }

        [Test]
        public void Items_of_different_slots_cannot_be_compared()
        {
            var axe = Item("bone-handled-axe", GearRarity.Rare);
            var mail = Item("gravemoss-mail", GearRarity.Rare);
            Assert.That(() => GearComparison.Of(axe, mail), Throws.ArgumentException);
            Assert.That(() => GearComparison.Of(null, mail), Throws.ArgumentNullException);
        }

        [Test]
        public void The_worn_line_says_which_copy_is_worn_and_is_silent_for_the_worn_item()
        {
            var common = Item("bone-handled-axe", GearRarity.Common, 2);
            var rare = Item("bone-handled-axe", GearRarity.Rare);
            var mail = Item("bone-handled-axe", GearRarity.Epic);

            Assert.That(GearComparison.Of(rare, common).WornLine, Is.EqualTo("Against the Common " + common.Name + ", level 2, worn now."));
            Assert.That(GearComparison.Of(rare, null).WornLine, Is.EqualTo("Nothing is worn in this slot."));
            Assert.That(GearComparison.Of(rare, rare).WornLine, Is.Null, "the worn item is not compared with itself");

            // Another copy of the worn item (the same key and level) is the worn item.
            var copy = Item("bone-handled-axe", GearRarity.Rare);
            Assert.That(GearComparison.Of(copy, rare).IsWorn, Is.True);
            Assert.That(GearComparison.Of(copy, rare).WornLine, Is.Null);

            // Same name and rarity at another level: the level tells them apart.
            var levelled = Item("bone-handled-axe", GearRarity.Rare, 3);
            var line = GearComparison.Of(rare, levelled).WornLine;
            Assert.That(line, Is.EqualTo("Against the " + rare.Name + " at level 3, worn now."));

            var other = GearCatalog.All.First(b => b.Slot == rare.Slot && b.Name != rare.Name);
            Assert.That(GearComparison.Of(Item(other.Id, GearRarity.Rare), rare).WornLine, Is.EqualTo("Against " + rare.Name + ", worn now."));
            foreach (var pair in new[] { (rare, common), (common, rare), (mail, rare) })
                Assert.That(GearComparison.Of(pair.Item1, pair.Item2).WornLine, Does.Not.EqualTo("Against " + pair.Item1.Name + ", worn now."), "an item set against its own name");
        }
    }
}
