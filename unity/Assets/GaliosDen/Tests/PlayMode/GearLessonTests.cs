using System.Collections;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The seven gear lessons, each at its moment, once, with its picture, and
    /// never for the autopilot; the Codex's gear shelf and the gear lessons in
    /// its guide; the heir wearing the family's gear.
    /// </summary>
    public sealed class GearLessonTests
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static GameDirector Director => GameDirector.Current;

        /// <summary>Every lesson but the gear ones is read (and the gear ones named), so only the gear cards under test come up.</summary>
        private static void ReadAllBut(Progression family, params GearLesson[] unread)
        {
            var keep = unread.Select(LessonCatalog.For).ToList();
            foreach (var lesson in LessonCatalog.All)
            {
                if (!keep.Contains(lesson)) family.MarkLearned(lesson);
            }
        }

        private static string TitleOf(GearLesson lesson) => LessonCatalog.For(lesson).Title;

        private static IEnumerator Tap(LessonCard card)
        {
            yield return UiHarness.Wait(LessonCard.MinRead + 0.4f);
            card.GetComponentInChildren<Button>(true).onClick.Invoke();
            yield return GearDenTests.Until(() => !card.Showing, 3f);
            Assert.That(card.Showing, Is.False, "a tap did not close the lesson");
            yield return UiHarness.Wait(0.4f);
        }

        /// <summary>The card is up with <paramref name="lesson"/>, carries its own moving picture, and the family has it read.</summary>
        private static void AssertTeaches(LessonCard card, GearLesson lesson, GearDemo.Kind picture)
        {
            Assert.That(card, Is.Not.Null, "no lesson card for " + lesson);
            Assert.That(card.Showing, Is.True, "the " + lesson + " lesson is not up");
            Assert.That(card.LastTitle, Is.EqualTo(TitleOf(lesson)));
            Assert.That(card.Pictured, Is.True, "the " + lesson + " lesson has no picture");
            Assert.That(card.GearPicture, Is.Not.Null);
            Assert.That(card.GearPicture.gameObject.activeInHierarchy, Is.True);
            Assert.That(card.GearPicture.Showing, Is.EqualTo(picture));
            Assert.That(UiHarness.Context.Progression.HasLearned(LessonCatalog.For(lesson)), Is.True);
        }

        [Test]
        public void Every_gear_lesson_has_its_own_picture()
        {
            var seen = new System.Collections.Generic.HashSet<GearDemo.Kind>();
            foreach (GearLesson lesson in System.Enum.GetValues(typeof(GearLesson)))
            {
                Assert.That(GearDemo.TryFor(LessonCatalog.For(lesson), out var kind), Is.True, lesson + " has no picture");
                Assert.That(kind, Is.EqualTo(GearDemo.For(lesson)));
                Assert.That(seen.Add(kind), Is.True, lesson + " shares its picture with another lesson");
            }

            Assert.That(seen.Count, Is.EqualTo(8));
            Assert.That(GearDemo.TryFor(LessonCatalog.For(BasicLesson.Potions), out _), Is.False, "a lesson that is not about gear got a gear picture");
        }

        // ---------- The Hall ----------

        [UnityTest]
        public IEnumerator Coming_home_with_gear_teaches_wearing_wear_and_packs_once_each()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family =>
            {
                ArmoryTests.Stock(family, 0);
                ArmoryTests.Bank(family, 3000, kills: 30, hits: 40, floors: 6, boss: BossId.Galio);
                ReadAllBut(family, GearLesson.Equipping, GearLesson.Durability, GearLesson.Packs);
            });
            yield return UiHarness.Resolution(1080, 1920);
            var hall = UiHarness.Context.Hall;
            var family = UiHarness.Context.Progression;
            Assert.That(family.RepairAllCost, Is.GreaterThan(0));
            Assert.That(family.UnlockedPacks.Count, Is.GreaterThan(0));

            // Good to know: each comes as a tip (the next ones queue behind it), tapped open here.
            LessonCard card = null;
            yield return UiHarness.ReadTip(LessonCatalog.For(GearLesson.Equipping), x => card = x);
            AssertTeaches(card, GearLesson.Equipping, GearDemo.Kind.Wear);
            yield return UiHarness.Wait(0.9f);
            yield return UiHarness.Capture("lesson-equipping");
            yield return Tap(card);

            yield return UiHarness.ReadTip(LessonCatalog.For(GearLesson.Durability), x => card = x);
            AssertTeaches(card, GearLesson.Durability, GearDemo.Kind.Durability);
            yield return UiHarness.Wait(1.4f);
            yield return UiHarness.Capture("lesson-durability");
            yield return Tap(card);

            yield return UiHarness.ReadTip(LessonCatalog.For(GearLesson.Packs), x => card = x);
            AssertTeaches(card, GearLesson.Packs, GearDemo.Kind.Pack);
            yield return UiHarness.Wait(1.0f);
            yield return UiHarness.Capture("lesson-packs");
            yield return Tap(card);

            yield return UiHarness.Wait(1.2f);
            Assert.That(card.Showing, Is.False, "a fourth card came up");
            Assert.That(card.Shown, Is.EqualTo(3));
            Assert.That(hall.Teaching, Is.False);

            // Home again: nothing is taught twice.
            hall.Hide();
            hall.Show(HallTab.Descend);
            yield return UiHarness.Wait(1.6f);
            Assert.That(card.Showing, Is.False);
            Assert.That(card.Shown, Is.EqualTo(3), "a gear lesson was taught twice");
        }

        // ---------- The Armory ----------

        [UnityTest]
        public IEnumerator The_shrine_teaches_itself_and_the_first_pull_teaches_wearing()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                ArmoryTests.Bank(family, 2000);
                ReadAllBut(family, GearLesson.Shrine, GearLesson.Equipping);
            });
            yield return UiHarness.Resolution(1080, 1920);
            yield return UiHarness.Wait(1.2f);
            var hall = UiHarness.Context.Hall;
            var family = UiHarness.Context.Progression;
            Assert.That(hall.LessonCard, Is.Null, "the Hall taught gear to a family that owns none");

            hall.Select(HallTab.Armory);
            var armory = hall.ArmoryPage;
            armory.Dice = new GaliosDen.Core.Randomness.SeededRandom(21);
            yield return UiHarness.Wait(0.8f);
            Assert.That(armory.LessonCard, Is.Null, "the empty gear shelf taught something");

            armory.Pick(ArmoryPage.Shelf.Shrine);
            LessonCard card = null;
            yield return UiHarness.ReadTip(LessonCatalog.For(GearLesson.Shrine), x => card = x);
            AssertTeaches(card, GearLesson.Shrine, GearDemo.Kind.Shrine);
            yield return UiHarness.Wait(1.2f);
            yield return UiHarness.Capture("lesson-shrine");
            yield return Tap(card);

            // The shrine a second time: nothing.
            armory.Pick(ArmoryPage.Shelf.Packs);
            yield return UiHarness.Wait(0.4f);
            armory.Pick(ArmoryPage.Shelf.Shrine);
            yield return UiHarness.Wait(0.8f);
            Assert.That(card.Shown, Is.EqualTo(1), "the shrine was taught twice");

            // A first pull puts something in the stash; the gear shelf then teaches wearing it.
            armory.PullOneButton.Press();
            yield return null;
            Assert.That(armory.Reveal.Showing, Is.True);
            armory.Reveal.Skip();
            yield return GearDenTests.Until(() => armory.Reveal.InSummary, 3f);
            armory.Reveal.DoneButton.Press();
            yield return UiHarness.Wait(0.5f);
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(1));
            Assert.That(card.Showing, Is.False, "the lesson came up under the reveal");

            armory.Pick(ArmoryPage.Shelf.Gear);
            yield return UiHarness.ReadTip(LessonCatalog.For(GearLesson.Equipping), x => card = x);
            AssertTeaches(card, GearLesson.Equipping, GearDemo.Kind.Wear);
            yield return Tap(card);
            Assert.That(card.Shown, Is.EqualTo(2));
        }

        // ---------- The den ----------

        [UnityTest]
        public IEnumerator The_first_drop_and_the_first_recovery_are_taught_once()
        {
            UiHarness.Lessons = true;
            yield return GearDenTests.Descend(family =>
            {
                GearDenTests.LeaveBody(family);
                ReadAllBut(family, GearLesson.FirstDrop, GearLesson.Recovery);
            });
            var c = UiHarness.Context;
            var family = c.Progression;
            var run = Director.Run;
            var presenter = Director.Presenter;
            Assert.That(presenter.LessonsOn, Is.True);

            var first = ArmoryTests.Item("rusted-barbute", GearRarity.Rare);
            run.Stats.GearFound.Add(first);
            GearDenTests.Raise(run, nameof(Run.GearDropped), first);
            Director.StartCoroutine(presenter.TeachGear());
            LessonCard card = null;
            yield return UiHarness.ReadTip(LessonCatalog.For(GearLesson.FirstDrop), x => card = x);
            AssertTeaches(card, GearLesson.FirstDrop, GearDemo.Kind.Drop);
            Assert.That(presenter.Drops.Playing, Is.EqualTo(0), "the lesson did not wait for the item to land in the satchel");
            Assert.That(c.Hud.SatchelCount, Is.EqualTo(1));
            yield return UiHarness.Wait(1.2f);
            yield return UiHarness.Capture("lesson-first-drop");
            yield return Tap(card);

            var second = ArmoryTests.Item("gilded-tooth", GearRarity.Common);
            run.Stats.GearFound.Add(second);
            GearDenTests.Raise(run, nameof(Run.GearDropped), second);
            Director.StartCoroutine(presenter.TeachGear());
            yield return UiHarness.Wait(2.4f);
            Assert.That(card.Showing, Is.False, "the second drop was taught again");
            Assert.That(card.Shown, Is.EqualTo(1));

            Assert.That(family.Bloodline.All.Any(h => h.Fate == HeirFate.Fell), Is.True);
            var fallen = family.Bloodline.All.First(h => h.Fate == HeirFate.Fell);
            var body = family.BodyOf(fallen.Id);
            var back = new[] { body.Best };
            var recovery = new GearRecovery(fallen, back, body.Count);
            run.Stats.GearFound.AddRange(back);
            GearDenTests.Raise(run, nameof(Run.GearRecovered), recovery);
            Director.StartCoroutine(presenter.TeachGear());
            yield return UiHarness.ReadTip(LessonCatalog.For(GearLesson.Recovery), x => card = x);
            AssertTeaches(card, GearLesson.Recovery, GearDemo.Kind.Recovery);
            yield return Tap(card);
            Assert.That(card.Shown, Is.EqualTo(2));
        }

        // ---------- The summary ----------

        [UnityTest]
        public IEnumerator A_body_and_a_broken_item_are_taught_on_the_summary()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family =>
            {
                ArmoryTests.Stock(family, 0);
                ReadAllBut(family, GearLesson.Body, GearLesson.Durability);
            });
            yield return UiHarness.Resolution(1080, 1920);
            yield return UiHarness.Wait(1.2f);
            var c = UiHarness.Context;
            var family = c.Progression;
            Assert.That(c.Hall.LessonCard, Is.Null, "whole gear was taught as worn down");

            var heir = family.Bloodline.Current;
            var fall = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 6, GoldCarried = 310, KillerName = "The Hexmother" };
            fall.Stats.Kills = 4000;
            fall.Stats.HitsTaken = 4000;
            fall.Stats.FloorsCleared = 400;
            fall.Stats.GearFound.Add(ArmoryTests.Item("rusted-barbute", GearRarity.Epic));
            var summary = family.Record(fall);
            Assert.That(summary.GearBody, Is.Not.Null);
            Assert.That(summary.GearBroke.Count, Is.GreaterThan(0));

            c.Summary.Show(new RunEnd { Escaped = false, Floor = 6, GoldCarried = 310, Kills = 21, Killer = "The Hexmother", Mode = GameModeId.Bloodline }, summary, heir);
            Director.StartCoroutine(Director.TeachSummary(summary));
            var presenter = Director.Presenter;
            LessonCard card = null;
            yield return UiHarness.ReadTip(LessonCatalog.For(GearLesson.Body), x => card = x);
            AssertTeaches(card, GearLesson.Body, GearDemo.Kind.Body);
            // The summary raises itself over everything; the card has to be over the summary to be read and tapped.
            var overlay = card.transform.parent;
            var summaryRoot = UiHarness.Find("RunSummary").transform;
            Assert.That(overlay.parent, Is.SameAs(summaryRoot.parent));
            Assert.That(overlay.GetSiblingIndex(), Is.GreaterThan(summaryRoot.GetSiblingIndex()),
                "the lesson is drawn under the summary: " + string.Join(", ", Enumerable.Range(0, overlay.parent.childCount).Select(i => overlay.parent.GetChild(i).name)));
            yield return UiHarness.Wait(1.6f);
            yield return UiHarness.Capture("lesson-body");
            yield return Tap(card);

            yield return UiHarness.ReadTip(LessonCatalog.For(GearLesson.Durability), x => card = x);
            AssertTeaches(card, GearLesson.Durability, GearDemo.Kind.Durability);
            yield return Tap(card);
            Assert.That(card.Shown, Is.EqualTo(2));

            // The same summary again teaches nothing.
            Director.StartCoroutine(Director.TeachSummary(summary));
            yield return UiHarness.Wait(3f);
            Assert.That(card.Shown, Is.EqualTo(2));
        }

        // ---------- The autopilot ----------

        [UnityTest]
        public IEnumerator The_autopilot_is_taught_nothing_and_looks_after_its_gear()
        {
            GameBootstrap.PrepareFamily = family =>
            {
                ArmoryTests.Stock(family, 0);
                ArmoryTests.Bank(family, 6000, kills: 30, hits: 40, floors: 6, boss: BossId.Galio);
                family.Unequip(GearSlot.Weapon);
                family.Unequip(GearSlot.Ring);
                foreach (var lesson in LessonCatalog.All)
                {
                    if (lesson.Kind != LessonKind.Gear) family.MarkLearned(lesson);
                }

                // Checked here: a slow first frame can pass the autopilot's 1.5 s in the Hall before the test looks.
                Assert.That(family.Gear.Equipped(GearSlot.Weapon), Is.Null);
                Assert.That(family.RepairAllCost, Is.GreaterThan(0));
            };
            LaunchOptions.Override = LaunchOptions.Create("perfect", speed: 1f, seed: 7);
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            while (GameDirector.Current == null) yield return null;
            yield return null;

            var c = GameBootstrap.Current;
            var family = c.Progression;
            Assert.That(Director.Autopilot, Is.Not.Null);
            Assert.That(c.Hall.LessonsOn, Is.False);
            Assert.That(c.Hall.ArmoryPage.LessonsOn, Is.False);

            // It descends by itself; by then it has dressed and mended.
            yield return GearDenTests.Until(() => Director.Run != null, 10f);
            Assert.That(Director.Run, Is.Not.Null, "the autopilot never descended");
            foreach (var slot in GearSlots.All)
            {
                Assert.That(family.Gear.Equipped(slot), Is.SameAs(family.Gear.BestFor(slot)), "the autopilot left the " + slot + " slot worse than it could be");
            }

            Assert.That(family.RepairAllCost, Is.EqualTo(0), "the autopilot went down with worn gear it could afford to mend");
            Assert.That(c.Hall.LessonCard, Is.Null, "the autopilot was shown a lesson in the Hall");

            // A drop teaches it nothing either.
            yield return GearDenTests.Until(() => Director.Presenter.Enemy != null, 8f);
            var run = Director.Run;
            var item = ArmoryTests.Item("rusted-barbute", GearRarity.Epic);
            run.Stats.GearFound.Add(item);
            GearDenTests.Raise(run, nameof(Run.GearDropped), item);
            Director.StartCoroutine(Director.Presenter.TeachGear());
            yield return UiHarness.Wait(2.6f);
            Assert.That(Director.Presenter.LessonCard == null || !Director.Presenter.LessonCard.Showing, Is.True, "the autopilot was shown the drop lesson");
            foreach (GearLesson lesson in System.Enum.GetValues(typeof(GearLesson)))
            {
                Assert.That(family.HasLearned(LessonCatalog.For(lesson)), Is.False, "the autopilot's family was marked as taught " + lesson);
            }
        }

        // ---------- The Codex ----------

        [UnityTest]
        public IEnumerator The_codex_lists_gear_by_slot_and_pictures_the_gear_lessons()
        {
            yield return UiHarness.Load(family => ArmoryTests.Stock(family));
            yield return UiHarness.Resolution(1080, 1920);
            yield return UiHarness.Wait(0.4f);
            var hall = UiHarness.Context.Hall;
            var family = UiHarness.Context.Progression;
            hall.Select(HallTab.Codex);
            var codex = hall.CodexPage;
            yield return UiHarness.Wait(0.6f);

            // The gear lessons: each page has the same moving picture its card showed.
            var lessons = codex.Entries(CodexBook.GearRules);
            Assert.That(lessons.Count, Is.EqualTo(LessonCatalog.All.Count(l => l.Kind == LessonKind.Gear)));
            foreach (var entry in lessons)
            {
                var lesson = LessonCatalog.All.First(l => CodexBook.LessonKey(l) == entry.Key);
                Assert.That(GearDemo.TryFor(lesson, out var kind), Is.True, lesson.Title + " has no gear picture");
                Assert.That(entry.Picture.Kind, Is.EqualTo(CodexPictureKind.Demo), lesson.Title + " shows a medallion, not its picture");
                Assert.That(entry.Picture.DemoKey, Is.EqualTo("gear:" + kind));
            }

            // The gear found: one page per base, slot by slot.
            var pages = codex.Entries(CodexBook.GearFound);
            Assert.That(pages.Count, Is.EqualTo(GearCatalog.All.Count));
            int index = 0, found = 0, sealedPages = 0;
            foreach (var slot in GearSlots.All)
            {
                foreach (var info in GearCatalog.For(slot))
                {
                    var entry = pages[index++];
                    int held = CodexBook.GearHeld(family.Codex, info, out _);
                    found += held;
                    Assert.That(entry.Key, Is.EqualTo(CodexBook.GearKey(info.Id)));
                    // Its own model, photographed as the hero wears it; its silhouette icon stands in until the photo is taken.
                    Assert.That(entry.Picture.Kind, Is.EqualTo(CodexPictureKind.Gear));
                    Assert.That(entry.Picture.GearBase, Is.SameAs(info), info.Name + " shows another base");
                    Assert.That(entry.Picture.Icon, Is.EqualTo(GearUi.IconOf(info)), info.Name + " does not show its own shape");
                    Assert.That(entry.Kicker, Does.StartWith(GearUi.SlotName(slot).ToUpperInvariant()), info.Name + " is filed under another slot");
                    if (held == 0)
                    {
                        sealedPages++;
                        Assert.That(entry.Known, Is.False);
                        Assert.That(entry.Name, Does.StartWith("Unfound"), "a base never held gives its name away");
                        Assert.That(entry.Facts[0].Text, Is.EqualTo(CodexBook.UnfoundGear));
                        Assert.That(entry.Picture.Ink.maxColorComponent, Is.LessThan(0.35f), "the silhouette of " + info.Name + " is not dark");
                        Assert.That(entry.Picture.IsPhoto, Is.True, info.Name + " shows a lock instead of its silhouette (a sealed photo is drawn dark)");
                        continue;
                    }

                    Assert.That(entry.Known, Is.True);
                    Assert.That(entry.Name, Is.EqualTo(info.Name));
                    Assert.That(entry.Kicker, Does.Contain(held + " OF " + GearRarities.Count));
                    string rarities = entry.Facts[0].Text;
                    for (int r = 0; r < GearRarities.Count; r++)
                    {
                        var rarity = (GearRarity)r;
                        bool has = family.Codex.HasFoundGear(GearItem.KeyOf(info.Id, rarity));
                        string lit = GearUi.Tinted(GearUi.RarityName(rarity), Color.Lerp(GearUi.RarityColor(rarity), Color.white, 0.2f));
                        Assert.That(rarities.Contains(lit), Is.EqualTo(has), info.Name + " " + rarity + (has ? " is not in its colour" : " is lit though never held"));
                    }
                }
            }

            Assert.That(found, Is.EqualTo(family.Codex.FoundGear.Count));
            Assert.That(found, Is.GreaterThanOrEqualTo(11), "the stocked family found too little");
            Assert.That(sealedPages, Is.GreaterThan(0), "nothing is left to find");

            // Both sections open, and nothing in them spills.
            codex.SetOpen(CodexBook.GearRules, true);
            codex.SetOpen(CodexBook.GearFound, true);
            for (int i = 0; i < 120 && !codex.Settled; i++) yield return null;
            Assert.That(codex.Tiles(CodexBook.GearFound).Count, Is.EqualTo(pages.Count));
            codex.Scroll.content.anchoredPosition = new Vector2(0f, -((RectTransform)codex.Header(CodexBook.GearFound).transform).anchoredPosition.y);
            yield return UiHarness.Wait(0.6f);
            yield return UiHarness.Capture("codex-gear");
            Assert.That(codex.OpenEntry(pages.First(e => e.Known).Key), Is.True);
            yield return UiHarness.Wait(0.5f);
            yield return UiHarness.Capture("codex-gear-sheet");
            codex.CloseSheet();
            Assert.That(UiHarness.Problems("Hall", new[] { "TabBar" }), Is.Empty);
        }

        // ---------- The heir ----------

        [UnityTest]
        public IEnumerator The_heir_wears_the_familys_gear_in_the_hall_and_in_the_den()
        {
            // No run is banked here: an escape would retire the heir, and nobody would stand by the fire.
            yield return UiHarness.Load(family => ArmoryTests.Stock(family, 0));
            yield return UiHarness.Resolution(1080, 1920);
            yield return UiHarness.Wait(0.5f);
            var c = UiHarness.Context;
            var family = c.Progression;
            foreach (var slot in GearSlots.All)
            {
                Assert.That(c.Hero.Model.GearKey(slot), Is.EqualTo(family.Gear.Equipped(slot).Base.ModelKey), "the heir by the fire does not wear the " + slot);
            }

            yield return UiHarness.Capture("hall-heir-geared");

            // Live: taking the weapon off in the Armory takes it off the heir; putting the best back on dresses the heir again.
            c.Hall.Select(HallTab.Armory);
            yield return UiHarness.Wait(0.5f);
            var armory = c.Hall.ArmoryPage;
            armory.WornCard(GearSlot.Weapon).Press();
            yield return UiHarness.Wait(0.4f);
            armory.Sheet.EquipButton.Press();
            yield return null;
            Assert.That(family.Gear.Equipped(GearSlot.Weapon), Is.Null);
            Assert.That(c.Hero.Model.GearPart(GearSlot.Weapon), Is.Null, "the heir still holds a weapon that was taken off");
            Assert.That(c.Hero.Model.GearKey(GearSlot.Armor), Is.EqualTo(family.Gear.Equipped(GearSlot.Armor).Base.ModelKey));
            armory.Sheet.CloseButton.Press();
            yield return UiHarness.Wait(0.3f);
            armory.EquipBestButton.Press();
            yield return null;
            Assert.That(c.Hero.Model.GearKey(GearSlot.Weapon), Is.EqualTo(family.Gear.Equipped(GearSlot.Weapon).Base.ModelKey), "EQUIP BEST did not dress the heir");

            // And down in the den.
            c.Hall.Select(HallTab.Descend);
            yield return UiHarness.Wait(0.3f);
            c.Hall.PressDescend();
            yield return GearDenTests.Until(() => Director.Run != null && Director.Presenter.Enemy != null, 10f);
            Assert.That(Director.Run, Is.Not.Null);
            yield return UiHarness.Wait(1.2f);
            foreach (var slot in GearSlots.All)
            {
                Assert.That(c.Hero.Model.GearKey(slot), Is.EqualTo(family.Gear.Equipped(slot).Base.ModelKey), "the heir in the den does not wear the " + slot);
            }

            yield return UiHarness.Capture("den-heir-geared");
        }
    }
}
