using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.World;
using GaliosDen.Game.Characters;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Real things in place of icons: an item on a card is its photograph, on its sheet the model turns, and the shrine
    /// and the packs play their ceremony in 3D. Nothing of it stays in memory once its screen is gone.
    /// </summary>
    public sealed class TreasureTests
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        private static ArmoryPage Armory => UiHarness.Context.Hall.ArmoryPage;

        private static IEnumerator Open()
        {
            yield return UiHarness.Load(family =>
            {
                ArmoryTests.Stock(family, 0);
                ArmoryTests.Bank(family, 5000, boss: BossId.Galio);
            });
            yield return UiHarness.Resolution(780, 1688);
            UiHarness.Context.Hall.Select(HallTab.Armory);
            yield return UiHarness.Wait(0.8f);
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
        }

        // ---------- Cards and the sheet ----------

        [UnityTest]
        public IEnumerator A_card_shows_the_item_itself_and_an_empty_slot_its_silhouette()
        {
            yield return Open();
            CodexPhotos.Shared.Flush();
            yield return UiHarness.Wait(0.4f);
            foreach (var slot in GearSlots.All)
            {
                var card = Armory.WornCard(slot);
                Assert.That(card.Picture.Photo.Subject.Key, Is.EqualTo(PhotoSubject.Of(card.Item).Key), slot + " shows another item");
                Assert.That(card.Picture.Photo.Ready, Is.True, slot + " still shows its silhouette");
            }

            var family = UiHarness.Context.Progression;
            family.Unequip(GearSlot.Helm);
            Armory.Refresh();
            var empty = Armory.WornCard(GearSlot.Helm);
            Assert.That(empty.Empty, Is.True);
            Assert.That(empty.Picture.Photo.Subject.IsNone, Is.True);
            Assert.That(empty.Picture.Photo.Ready, Is.False, "an empty slot shows the picture of what lay there");
        }

        [Test]
        public void A_broken_or_a_shiny_item_has_a_picture_of_its_own()
        {
            var look = new GearLook(GearSlot.Weapon, "sword", GearRarity.Rare, false);
            var keys = new[] { look, new GearLook(GearSlot.Weapon, "sword", GearRarity.Rare, true), new GearLook(GearSlot.Weapon, "sword", GearRarity.Rare, false, 0, true), new GearLook(GearSlot.Weapon, "sword", GearRarity.Epic, false) }
                .Select(l => PhotoSubject.Of(l).Key).ToList();
            Assert.That(keys.Distinct().Count(), Is.EqualTo(keys.Count));
        }

        [UnityTest]
        public IEnumerator The_sheet_turns_the_model_and_frees_it_when_it_closes()
        {
            yield return Open();
            var sheet = Armory.Sheet;
            Armory.WornCard(GearSlot.Weapon).Press();
            yield return null;
            Assert.That(sheet.Picture.Turning, Is.False, "the model is built while the sheet opens");
            Assert.That(sheet.Picture.Photo.Arrived, Is.True, "the sheet opens without its photograph");
            yield return Until(() => sheet.Picture.Turning, 3f);
            var photos = CodexPhotos.Shared;
            Assert.That(sheet.Picture.Turning, Is.True, "the sheet shows no model");
            Assert.That(photos.LiveTexture, Is.Not.Null);
            var texture = photos.LiveTexture;
            sheet.Refresh();
            Assert.That(photos.LiveTexture, Is.SameAs(texture), "a refresh built the same model again");
            sheet.Close();
            yield return UiHarness.Wait(0.5f);
            Assert.That(sheet.Picture.Turning, Is.False);
            Assert.That(photos.LiveTexture, Is.Null, "the turning model stayed in memory");
        }

        // ---------- The ceremony ----------

        [UnityTest]
        public IEnumerator The_shrine_takes_the_gold_and_the_light_climbs_to_the_rarity()
        {
            yield return Open();
            var reveal = Armory.Reveal;
            int landed = 0;
            reveal.Stage(new[] { ArmoryTests.Item("bone-handled-axe", GearRarity.Epic) }, null, null);
            Assert.That(reveal.Act, Is.Not.Null, "no ceremony was set up");
            reveal.Act.CoinLanded += () => landed++;
            Assert.That(CodexPhotos.Shared.LiveTexture, Is.Not.Null);
            yield return null;
            Assert.That(reveal.Act.CoinsComing, Is.GreaterThan(0), "no gold flies into the shrine");
            Assert.That(reveal.Act.Showing, Is.Null, "the item was there before the light");
            var act = reveal.Act;
            yield return Until(() => act.Showing != null, 6f);
            Assert.That(act.Showing, Is.Not.Null, "the item never rose");
            Assert.That(landed, Is.GreaterThan(0), "the gold never landed");
            Assert.That(act.CoinsComing, Is.EqualTo(0), "gold was still flying when the item rose");
            Assert.That(act.Lit, Is.EqualTo((int)GearRarity.Epic + 1), "the marks do not count the rarity");

            yield return Until(() => reveal.InSummary, 8f);
            Assert.That(reveal.InSummary, Is.True);
            yield return null;
            Assert.That(reveal.Act, Is.Null);
            Assert.That(CodexPhotos.Shared.LiveTexture, Is.Null, "the shrine stayed in memory behind the summary");
            reveal.DoneButton.Press();
        }

        [UnityTest]
        public IEnumerator A_pack_lays_out_its_row_and_a_copy_leaves_shards()
        {
            yield return Open();
            var reveal = Armory.Reveal;
            var items = new List<GearItem>
            {
                ArmoryTests.Item("gravemoss-mail", GearRarity.Common), ArmoryTests.Item("rusted-barbute", GearRarity.Uncommon), ArmoryTests.Item("mud-caked-boots", GearRarity.Common),
            };
            reveal.Stage(items, PackId.CryptCache, i => i == 1);
            yield return Until(() => reveal.Seated == 1, 8f);
            Assert.That(reveal.Seated, Is.EqualTo(1), "the first item did not take its place");
            Assert.That(reveal.InSummary, Is.False);
            yield return Until(() => reveal.InSummary, 10f);
            Assert.That(reveal.Seated, Is.EqualTo(3));
            Assert.That(reveal.TileTag(1), Does.Contain("SHARDS"));
            Assert.That(CodexPhotos.Shared.LiveTexture, Is.Null);
        }

        [UnityTest]
        public IEnumerator Skipping_or_closing_the_ceremony_frees_it([Values(false, true)] bool reduced)
        {
            yield return Open();
            Motion.Reduced = reduced;
            var reveal = Armory.Reveal;
            var photos = CodexPhotos.Shared;
            var items = Enumerable.Range(0, 10).Select(i => ArmoryTests.Item("bone-handled-axe", (GearRarity)(i % 5))).ToList();
            for (int round = 0; round < 3; round++)
            {
                reveal.Stage(items, round == 1 ? PackId.RoyalCoffer : (PackId?)null, null);
                yield return UiHarness.Wait(0.3f + 0.7f * round);
                Assert.That(photos.Bytes, Is.LessThan(24L * 1024 * 1024));
                if (!reveal.InSummary) reveal.Skip();
                yield return Until(() => reveal.InSummary, 2f);
                Assert.That(photos.Playing, Is.Null);
                Assert.That(photos.LiveTexture, Is.Null);
                reveal.DoneButton.Press();
                yield return UiHarness.Wait(0.3f);
                Assert.That(reveal.Showing, Is.False);
            }

            Assert.That(GameObject.Find("CodexPhotos/LiveStage").transform.childCount, Is.EqualTo(0), "models were left on the stage");
        }

        // ---------- The boards ----------

        [Test]
        public void A_rival_house_keeps_its_face_and_has_one_of_its_own()
        {
            var houses = new[] { "Karaca", "Karaman", "Vural", "Vuran", "Sezer", "Aksoy", "Aktan", "Demir", "Demirel" };
            foreach (var house in houses)
            {
                Assert.That(PhotoSubject.Face(RivalFace.Of(house, HeroClassId.Bard)).Key, Is.EqualTo(PhotoSubject.Face(RivalFace.Of(house, HeroClassId.Bard)).Key), house + " changed its face");
                Assert.That(RivalFace.Of(house, HeroClassId.Bard).Class, Is.EqualTo(HeroClassId.Bard));
            }

            Assert.That(houses.Select(h => PhotoSubject.Face(RivalFace.Of(h, HeroClassId.Bard)).Key).Distinct().Count(), Is.EqualTo(houses.Length), "two rival houses share a face");
        }
    }
}
