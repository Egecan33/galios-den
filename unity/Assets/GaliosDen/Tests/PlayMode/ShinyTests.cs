using System.Collections;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Shiny items in the game: the gleam and the "SHINY" kicker on the card and
    /// the sheet at three phone sizes, a shiny beside its plain copy, the
    /// confirmation before parting with one, Reduced Motion keeping the mark,
    /// the shrine's shiny reveal and the Codex's star.
    /// </summary>
    public sealed class ShinyPlayTests
    {
        private const string Axe = "bone-handled-axe";

        /// <summary>Rolls like a seeded die, but every item comes shiny.</summary>
        private sealed class ShinyDice : IRandom
        {
            private readonly SeededRandom _inner;

            public ShinyDice(ulong seed) => _inner = new SeededRandom(seed);

            public int Range(int minInclusive, int maxInclusive) => _inner.Range(minInclusive, maxInclusive);

            public double NextDouble() => 0.9999;

            public bool Percent(int percent) => _inner.Percent(percent);
        }

        [TearDown]
        public void TearDown()
        {
            Motion.Reduced = false;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static ArmoryPage Armory => UiHarness.Context.Hall.ArmoryPage;

        /// <summary>The Armory's family, with a Shiny Rare axe and a plain Rare copy in the stash.</summary>
        private static void WithShiny(Progression family)
        {
            ArmoryTests.Stock(family);
            family.Receive(GearItem.Create(Axe, GearRarity.Rare, 0, true));
            family.EquipBest();
        }

        private static IEnumerator Open(System.Action<Progression> prepare, int width, int height)
        {
            yield return UiHarness.Load(prepare);
            yield return UiHarness.Resolution(width, height);
            yield return UiHarness.Wait(0.4f);
            UiHarness.Context.Hall.Select(HallTab.Armory);
            Armory.Dice = new SeededRandom(21);
            yield return UiHarness.Wait(0.7f);
        }

        [UnityTest]
        public IEnumerator A_shiny_gleams_on_its_card_and_sheet_at_390x844() => CardAndSheet(1080, 2337, "shiny-390x844");

        [UnityTest]
        public IEnumerator A_shiny_gleams_on_its_card_and_sheet_at_390x664() => CardAndSheet(1080, 1839, "shiny-390x664");

        [UnityTest]
        public IEnumerator A_shiny_gleams_on_its_card_and_sheet_at_1080x1920() => CardAndSheet(1080, 1920, "shiny-1080x1920");

        private static IEnumerator CardAndSheet(int width, int height, string capture)
        {
            yield return Open(WithShiny, width, height);
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            var shiny = family.Gear.Find(GearItem.KeyOf(Axe, GearRarity.Rare, true));
            Assert.That(shiny, Is.Not.Null);
            Assert.That(family.Gear.IsEquipped(shiny), Is.True, "equip best wears the shiny over its plain copy");

            var card = armory.ShinyCard();
            Assert.That(card, Is.Not.Null, "no card shows the shiny");
            Assert.That(card.Item, Is.SameAs(shiny));
            Assert.That(card.Gleam.On && card.Gleam.Moving, Is.True, "the shiny card does not gleam");
            Assert.That(card.Gleam.Mark.gameObject.activeInHierarchy, Is.True);
            Assert.That(card.KickerText, Does.StartWith("SHINY RARE"));
            var plain = Enumerable.Range(0, armory.StashShown).Select(armory.StashCard).FirstOrDefault(c => c.Item != null && c.Item.Base.Id == Axe && c.Item.Rarity == GearRarity.Rare && !c.Item.IsShiny);
            Assert.That(plain, Is.Not.Null, "the plain copy is not on the shelf beside it");
            Assert.That(plain.Gleam.On, Is.False, "a plain item gleams");
            Assert.That(plain.KickerText, Does.Not.Contain("SHINY"));
            yield return UiHarness.Capture(capture + "-shelf");

            armory.Sheet.Open(shiny);
            yield return UiHarness.Wait(0.5f);
            var sheet = armory.Sheet;
            Assert.That(sheet.Gleam.On, Is.True, "the sheet does not gleam");
            var kicker = sheet.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == "Kicker");
            Assert.That(kicker.text, Does.StartWith("SHINY RARE"));
            kicker.ForceMeshUpdate();
            Assert.That(kicker.isTextOverflowing, Is.False, "the shiny kicker overflows: " + kicker.text);
            var screen = ((RectTransform)sheet.transform).rect;
            var mark = sheet.Gleam.Mark.rectTransform;
            var corners = new Vector3[4];
            mark.GetWorldCorners(corners);
            var root = (RectTransform)sheet.transform;
            Vector2 min = root.InverseTransformPoint(corners[0]), max = root.InverseTransformPoint(corners[2]);
            Assert.That(min.x >= screen.xMin && max.x <= screen.xMax && min.y >= screen.yMin && max.y <= screen.yMax, Is.True, "the shiny mark leaves the screen");
            yield return UiHarness.Capture(capture + "-sheet");
        }

        [UnityTest]
        public IEnumerator Selling_or_salvaging_even_a_common_shiny_asks_first()
        {
            yield return Open(family =>
            {
                ArmoryTests.Stock(family);
                family.Receive(GearItem.Create("rusted-barbute", GearRarity.Common, 0, true));
            }, 1080, 2337);
            var family = UiHarness.Context.Progression;
            var sheet = Armory.Sheet;
            var shiny = family.Gear.Find(GearItem.KeyOf("rusted-barbute", GearRarity.Common, true));
            Assert.That(shiny, Is.Not.Null);
            int value = shiny.SellValue;
            Assert.That(value, Is.EqualTo(GearItem.Create("rusted-barbute", GearRarity.Common).SellValue * 5));

            sheet.Open(shiny);
            yield return UiHarness.Wait(0.3f);
            sheet.SalvageButton.Press();
            yield return null;
            Assert.That(sheet.Confirming, Is.True, "a shiny was salvaged without asking");
            sheet.KeepButton.Press();
            yield return null;
            Assert.That(family.Gear.Owns(shiny), Is.True);

            int wallet = family.Wallet;
            sheet.SellButton.Press();
            yield return null;
            Assert.That(sheet.Confirming, Is.True, "a shiny was sold without asking");
            Assert.That(family.Gear.Owns(shiny), Is.True);
            yield return UiHarness.Capture("shiny-confirm");
            sheet.ConfirmButton.Press();
            yield return null;
            Assert.That(family.Gear.Owns(shiny), Is.False);
            Assert.That(family.Wallet, Is.EqualTo(wallet + value), "a shiny sells for five times as much");
        }

        [UnityTest]
        public IEnumerator Reduced_motion_keeps_the_mark_and_stops_the_sweep()
        {
            yield return Open(WithShiny, 1080, 2337);
            Motion.Reduced = true;
            yield return UiHarness.Wait(0.2f);
            var card = Armory.ShinyCard();
            Assert.That(card.Gleam.On, Is.True, "Reduced Motion hid the shiny mark");
            Assert.That(card.Gleam.Mark.gameObject.activeInHierarchy, Is.True);
            Assert.That(card.Gleam.Moving, Is.False, "the sheen still sweeps under Reduced Motion");
            var scale = card.Gleam.Mark.rectTransform.localScale;
            yield return UiHarness.Wait(0.4f);
            Assert.That(card.Gleam.Mark.rectTransform.localScale, Is.EqualTo(scale), "the mark still pulses under Reduced Motion");
        }

        [UnityTest]
        public IEnumerator The_shrine_gives_a_shiny_its_own_reveal_and_the_codex_stars_it()
        {
            yield return Open(family => ArmoryTests.Stock(family), 1080, 2337);
            var family = UiHarness.Context.Progression;
            var armory = Armory;
            armory.Dice = new ShinyDice(7);
            armory.Pick(ArmoryPage.Shelf.Shrine);
            yield return UiHarness.Wait(0.6f);
            armory.PullOneButton.Press();
            yield return null;
            var reveal = armory.Reveal;
            float until = Time.realtimeSinceStartup + 12f;
            while (Time.realtimeSinceStartup < until && reveal.ShinyShown == 0 && !reveal.InSummary) yield return null;
            Assert.That(reveal.ShinyShown, Is.EqualTo(1), "the shiny had no reveal of its own");
            Assert.That(reveal.CardIsShiny, Is.True);
            yield return UiHarness.Capture("shiny-reveal");
            until = Time.realtimeSinceStartup + 12f;
            while (Time.realtimeSinceStartup < until && !reveal.InSummary) yield return null;
            Assert.That(reveal.TileName(0), Does.StartWith("Shiny "));
            reveal.DoneButton.Press();
            yield return UiHarness.Wait(0.4f);

            var shiny = family.Gear.Stash.First(i => i.IsShiny);
            Assert.That(family.Codex.ShinyFound, Is.EqualTo(1));
            UiHarness.Context.Hall.Select(HallTab.Codex);
            yield return null;
            var codex = UiHarness.Context.Hall.CodexPage;
            codex.SetOpen(CodexBook.GearFound, true);
            until = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < until && !codex.Settled) yield return null;
            codex.BuildAll();
            yield return null;
            var tile = codex.Tiles(CodexBook.GearFound).First(t => t.Entry.Key == CodexBook.GearKey(shiny.Base.Id));
            Assert.That(tile.ShowsShiny, Is.True, "the Codex does not star the shiny's base");
            Assert.That(codex.Tiles(CodexBook.GearFound).Count(t => t.ShowsShiny), Is.EqualTo(1));
        }
    }
}
