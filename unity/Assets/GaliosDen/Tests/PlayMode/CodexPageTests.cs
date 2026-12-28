using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The Codex as a picture book: collapsible sections, a tile with a
    /// picture for every entry, a sheet per tile that walks its section, and
    /// no text anywhere that overflows its box or leaves its panel, on a
    /// phone and on a tall 1080x1920 screen, with every page filled.
    /// </summary>
    public sealed class CodexPageTests
    {
        private const float Slack = 3f;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            CodexPage.ForgetSession();
        }

        [UnityTest]
        public IEnumerator A_full_Codex_fits_a_phone() => FullCodex(390, 844, "phone");

        [UnityTest]
        public IEnumerator A_full_Codex_fits_a_tall_screen() => FullCodex(1080, 1920, "tall");

        [UnityTest]
        public IEnumerator A_full_Codex_fits_at_390x664() => FullCodex(390, 664, "short");

        [UnityTest]
        public IEnumerator A_full_Codex_fits_at_360x640() => FullCodex(360, 640, "small");

        private static IEnumerator FullCodex(int width, int height, string label)
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                Fill(family);
            });
            yield return UiHarness.Resolution(width, height);
            yield return WaitForHall();
            yield return OpenCodex();
            var codexPage = UiHarness.Context.Hall.CodexPage;
            bool gallery = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"));

            // Every section is listed, the secret boss included now that he has been met.
            var ids = codexPage.SectionIds;
            foreach (var section in CodexBook.Sections) Assert.That(ids, Does.Contain(section.Id), section.Id + " is hidden in a full Codex");
            Assert.That(codexPage.KnownCount, Is.EqualTo(codexPage.ListedCount), "a full Codex still has sealed pages");

            foreach (var id in ids) codexPage.SetOpen(id, true);
            yield return Settle(codexPage);
            codexPage.Photos.Flush();
            yield return null;
            yield return null;

            var problems = new List<string>();
            Check(codexPage.Root.Find("Count").GetComponent<TMP_Text>(), codexPage.Root, true, problems);
            foreach (var id in ids)
            {
                var header = (RectTransform)codexPage.Header(id).transform;
                foreach (var text in header.GetComponentsInChildren<TMP_Text>(false)) Check(text, header, true, problems);

                var entries = codexPage.Entries(id);
                var tiles = codexPage.Tiles(id);
                Assert.That(tiles.Count, Is.EqualTo(entries.Count), id + " did not build a tile per entry");
                for (int i = 0; i < tiles.Count; i++)
                {
                    var tile = tiles[i];
                    Assert.That(tile.Entry.Key, Is.EqualTo(entries[i].Key), id + " tile " + i + " shows the wrong entry");
                    Assert.That(tile.HasPicture, Is.True, tile.Entry.Key + " has no picture");
                    if (entries[i].Picture.Kind == CodexPictureKind.Demo) Assert.That(tile.Demo, Is.Not.Null, tile.Entry.Key + " has no picture of its own");
                    if (entries[i].Picture.IsPhoto)
                    {
                        Assert.That(tile.PhotoReady, Is.True, tile.Entry.Key + " has no photo");
                        // The whole model is in the shot with a margin all round: no head or bow touching the frame.
                        var framed = codexPage.Photos.Request(entries[i].Picture).Framed;
                        if (framed.xMin < 0.02f || framed.yMin < 0.02f || framed.xMax > 0.98f || framed.yMax > 0.98f)
                            problems.Add(tile.Entry.Key + "'s photo touches its frame (" + framed + ")");
                        if (Mathf.Max(framed.width, framed.height) < 0.55f)
                            problems.Add(tile.Entry.Key + "'s photo is too small in its frame (" + framed + ")");
                    }

                    // A known tile's name reads at a real size, not squeezed to the smallest the label allows.
                    var tileName = tile.Label;
                    tileName.ForceMeshUpdate(true);
                    if (tile.Entry.Known && tileName.enableAutoSizing && tileName.fontSize <= tileName.fontSizeMin + 0.5f)
                        problems.Add(tile.Entry.Key + "'s tile name \"" + tileName.text + "\" is squeezed to " + tileName.fontSize);
                    if (tile.Entry.Key == CodexBook.LessonKey(LessonCatalog.For(PactLesson.Opened)) && tileName.fontSize < tileName.fontSizeMax - 0.5f)
                        problems.Add("the pact's tile name \"" + tileName.text + "\" shrinks to " + tileName.fontSize);
                    foreach (var text in tile.GetComponentsInChildren<TMP_Text>(false)) Check(text, tile.Rect, true, problems);
                }
            }

            if (gallery)
            {
                foreach (var id in new[] { CodexBook.Creatures, CodexBook.Genes })
                {
                    codexPage.Scroll.content.anchoredPosition = new Vector2(0f, -((RectTransform)codexPage.Header(id).transform).anchoredPosition.y);
                    yield return UiHarness.Wait(0.4f);
                    yield return UiHarness.Capture("codex-" + label + "-" + id);
                }
            }

            // Every sheet: the card's labels stay in the card, the scrolling facts stay in its width.
            int opened = 0;
            foreach (var id in ids)
            {
                foreach (var entry in codexPage.Entries(id))
                {
                    Assert.That(codexPage.OpenEntry(entry.Key), Is.True, "no sheet for " + entry.Key);
                    var sheet = codexPage.Sheet;
                    Canvas.ForceUpdateCanvases();
                    Assert.That(sheet.Entry.Key, Is.EqualTo(entry.Key));
                    Assert.That(sheet.Title.text, Is.EqualTo(entry.Name));
                    // The page speaks the game's names, never the code's.
                    foreach (var fact in entry.Facts)
                    {
                        if (fact.Text != null && fact.Text.IndexOf("galio", StringComparison.OrdinalIgnoreCase) >= 0) problems.Add(entry.Key + " " + fact.Label + " says \"" + fact.Text + "\"");
                        if (fact.Label == "Seen" && fact.Text != null && fact.Text.IndexOf(' ') < 0) problems.Add(entry.Key + " Seen shows an id: " + fact.Text);
                    }

                    if (entry.Name.IndexOf("galio", StringComparison.OrdinalIgnoreCase) >= 0 || (entry.Kicker ?? string.Empty).IndexOf("galio", StringComparison.OrdinalIgnoreCase) >= 0)
                        problems.Add(entry.Key + " is titled \"" + entry.Name + "\" / \"" + entry.Kicker + "\"");
                    var content = sheet.Body.content;
                    foreach (var text in sheet.Panel.GetComponentsInChildren<TMP_Text>(false))
                    {
                        bool scrolled = text.transform.IsChildOf(content);
                        Check(text, sheet.Panel, !scrolled, problems);
                    }

                    if (entry.Picture.IsPhoto) Assert.That(sheet.LivePhoto, Is.Not.Null, entry.Key + " has no live photo");
                    if (entry.Picture.Kind == CodexPictureKind.Demo)
                    {
                        Assert.That(sheet.Demo, Is.Not.Null, entry.Key + " has no moving picture on its sheet");
                        Assert.That(sheet.Demo.enabled, Is.True, entry.Key + "'s picture does not move on its sheet");
                    }

                    if (++opened % 12 == 0) yield return null;
                }
            }

            if (gallery)
            {
                foreach (var key in new[] { CodexBook.EnemyKey("gravedigger"), "gene:" + GeneCatalog.All[0].Id, CodexBook.LessonKey(LessonCatalog.All[0]) })
                {
                    codexPage.OpenEntry(key);
                    yield return UiHarness.Wait(0.6f);
                    yield return UiHarness.Capture("codex-" + label + "-sheet-" + key.Replace(':', '-'));
                }
            }

            codexPage.CloseSheet();
            Assert.That(problems, Is.Empty, string.Join("\n", problems.Take(40)));
        }

        [UnityTest]
        public IEnumerator Sections_open_and_close_and_the_page_remembers()
        {
            CodexPage.ForgetSession();
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            yield return WaitForHall();
            yield return OpenCodex();
            var page = UiHarness.Context.Hall.CodexPage;
            var first = page.SectionIds[0];
            Assert.That(page.IsOpen(first), Is.True, "the first section starts open");
            Assert.That(page.IsOpen(CodexBook.Rules), Is.False, "the others start closed");
            Assert.That(page.Tiles(CodexBook.Rules), Is.Empty, "a closed section builds nothing");

            page.Header(CodexBook.Rules).onClick.Invoke();
            yield return Settle(page);
            Assert.That(page.IsOpen(CodexBook.Rules), Is.True);
            Assert.That(page.Tiles(CodexBook.Rules).Count, Is.EqualTo(page.Entries(CodexBook.Rules).Count));
            var body = page.Tiles(CodexBook.Rules)[0].transform.parent;
            Assert.That(body.gameObject.activeInHierarchy, Is.True);
            float open = ((RectTransform)body).rect.height;
            Assert.That(open, Is.GreaterThan(200f), "the open grid has no height");

            page.Header(CodexBook.Rules).onClick.Invoke();
            yield return UiHarness.Wait(0.2f);
            Assert.That(page.IsOpen(CodexBook.Rules), Is.False);
            yield return Settle(page);
            Assert.That(body.gameObject.activeSelf, Is.False, "a closed grid still shows");

            // Remembered across tabs.
            page.Toggle(CodexBook.Genes);
            UiHarness.Context.Hall.Select(HallTab.Family);
            yield return UiHarness.Wait(0.3f);
            UiHarness.Context.Hall.Select(HallTab.Codex);
            yield return Settle(page);
            Assert.That(page.IsOpen(CodexBook.Genes), Is.True, "the Codex forgot what was open");
            Assert.That(page.IsOpen(first), Is.True);
            page.SetOpen(CodexBook.Genes, false);
        }

        [UnityTest]
        public IEnumerator A_tile_opens_its_sheet_which_walks_its_section_and_closes_three_ways()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            yield return WaitForHall();
            yield return OpenCodex();
            var page = UiHarness.Context.Hall.CodexPage;
            page.SetOpen(CodexBook.Rules, true);
            yield return Settle(page);
            var tiles = page.Tiles(CodexBook.Rules);
            Assert.That(tiles.Count, Is.GreaterThan(3));
            Assert.That(tiles[1].Mark, Is.EqualTo(CodexMark.New), "a lesson read in the den but never opened here is new");
            int before = page.NewCount;

            tiles[1].Press();
            yield return null;
            var sheet = page.Sheet;
            Assert.That(sheet.Open, Is.True, "the tap opened nothing");
            Assert.That(sheet.Entry.Key, Is.EqualTo(tiles[1].Entry.Key));
            Assert.That(sheet.Title.text, Is.EqualTo(tiles[1].Entry.Name));
            Assert.That(page.SheetOpen, Is.True);
            Assert.That(tiles[1].Mark, Is.Not.EqualTo(CodexMark.New), "the opened page is still new");
            Assert.That(page.NewCount, Is.EqualTo(before - 1));
            Assert.That(UiHarness.Context.Progression.Codex.HasRead(tiles[1].Entry.Key), Is.True);

            Press(sheet, "Next");
            Assert.That(sheet.Index, Is.EqualTo(2));
            Assert.That(sheet.Entry.Key, Is.EqualTo(tiles[2].Entry.Key));
            Press(sheet, "Previous");
            Press(sheet, "Previous");
            Assert.That(sheet.Index, Is.EqualTo(0));
            Press(sheet, "Previous");
            Assert.That(sheet.Index, Is.EqualTo(tiles.Count - 1), "previous from the first does not wrap to the last");

            Press(sheet, "Close");
            Assert.That(sheet.Open, Is.False, "the close button did not close it");
            yield return UiHarness.Wait(0.3f);

            tiles[0].Press();
            Assert.That(sheet.Open, Is.True);
            sheet.transform.Find("Scrim").GetComponent<Button>().onClick.Invoke();
            Assert.That(sheet.Open, Is.False, "a tap on the dark did not close it");

            tiles[0].Press();
            Assert.That(sheet.Open, Is.True);
            // What Android's back does through the director.
            page.CloseSheet();
            Assert.That(sheet.Open, Is.False, "back did not close it");
        }

        [UnityTest]
        public IEnumerator Read_marks_are_saved_when_a_sheet_or_the_codex_closes_not_on_every_page()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            yield return WaitForHall();
            yield return OpenCodex();
            var page = UiHarness.Context.Hall.CodexPage;
            int saves = 0;
            page.SaveWanted += () => saves++;
            page.SetOpen(CodexBook.Rules, true);
            yield return Settle(page);
            var tiles = page.Tiles(CodexBook.Rules);
            Assert.That(tiles[1].Mark, Is.EqualTo(CodexMark.New));
            Assert.That(tiles[2].Mark, Is.EqualTo(CodexMark.New));
            Assert.That(tiles[3].Mark, Is.EqualTo(CodexMark.New));

            // Two new pages read in one sheet: nothing written while it is open, one save when it closes.
            tiles[1].Press();
            yield return null;
            Press(page.Sheet, "Next");
            Assert.That(UiHarness.Context.Progression.Codex.HasRead(tiles[2].Entry.Key), Is.True);
            Assert.That(saves, Is.EqualTo(0), "a page turn saved");
            page.CloseSheet();
            Assert.That(saves, Is.EqualTo(1), "closing the sheet did not save its read marks");

            // Pages read before: closing writes nothing new.
            tiles[1].Press();
            yield return null;
            page.CloseSheet();
            Assert.That(saves, Is.EqualTo(1), "a sheet with nothing new saved again");

            // A new page, then the Codex is left with its sheet still open.
            tiles[3].Press();
            yield return null;
            UiHarness.Context.Hall.Select(HallTab.Descend);
            yield return UiHarness.Wait(0.3f);
            Assert.That(saves, Is.EqualTo(2), "leaving the Codex did not save its read marks");
        }

        [UnityTest]
        public IEnumerator A_creature_page_links_to_its_moves()
        {
            var enemy = EnemyCatalog.All().First(e => !BossCatalog.FromEnemyId(e.Id).HasValue && CodexKnowledge.Moves(e).Count > 0);
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                family.Codex.Meet(enemy.Id);
                family.Codex.AddMeetings(CodexKnowledge.EnemyKey(enemy.Id), CodexKnowledge.CommonMeetings);
            });
            yield return UiHarness.Resolution(390, 844);
            yield return WaitForHall();
            yield return OpenCodex();
            var page = UiHarness.Context.Hall.CodexPage;
            Assert.That(page.OpenEntry(CodexBook.EnemyKey(enemy.Id)), Is.True);
            var sheet = page.Sheet;
            Assert.That(sheet.LivePhoto, Is.Not.Null, "its sheet has no live photo");
            var move = LessonCatalog.Get(LessonCatalog.AttackId(CodexKnowledge.Moves(enemy)[0]));
            string key = CodexBook.LessonKey(move);
            Assert.That(sheet.ChipKeys, Does.Contain(key), "its page does not link to its signature move");
            Assert.That(sheet.PressChip(key), Is.True);
            Assert.That(sheet.Entry.Key, Is.EqualTo(key), "the chip did not open the move's page");
            Assert.That(sheet.LivePhoto, Is.Null, "a lesson page kept the creature's live photo");
            Assert.That(sheet.ChipKeys, Does.Contain(CodexBook.EnemyKey(enemy.Id)), "the move's page does not link back");
            page.CloseSheet();
            Assert.That(page.Photos.LiveTexture, Is.Null, "the live photo outlived its sheet");
        }

        [UnityTest]
        public IEnumerator Locked_tiles_are_silhouettes_that_say_how_they_are_found()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(390, 844);
            yield return WaitForHall();
            yield return OpenCodex();
            var page = UiHarness.Context.Hall.CodexPage;
            yield return Settle(page);
            page.Photos.Flush();
            yield return null;
            var tiles = page.Tiles(CodexBook.Creatures);
            Assert.That(tiles.Count, Is.GreaterThan(10));
            var locked = tiles.Where(t => !t.Entry.Known).ToList();
            Assert.That(locked.Count, Is.GreaterThan(0), "a new family has met every creature");
            foreach (var tile in locked)
            {
                Assert.That(tile.Mark, Is.EqualTo(CodexMark.Sealed));
                Assert.That(tile.HasPicture, Is.True, tile.Entry.Key + " is a blank tile");
                Assert.That(tile.PhotoReady, Is.True, tile.Entry.Key + " has no silhouette");
                Assert.That(tile.Photo.color.r + tile.Photo.color.g + tile.Photo.color.b, Is.LessThan(0.3f), tile.Entry.Key + " shows its colours before it is met");
            }

            var tileToOpen = locked[0];
            var enemy = EnemyCatalog.Find(tileToOpen.Entry.Key.Substring("enemy:".Length)) ?? DenRoster.Find(tileToOpen.Entry.Key.Substring("enemy:".Length));
            tileToOpen.Press();
            var sheet = page.Sheet;
            Assert.That(sheet.Open, Is.True, "a sealed tile is not tappable");
            var texts = string.Join(" ", sheet.Panel.GetComponentsInChildren<TMP_Text>(false).Select(t => t.text));
            Assert.That(texts, Does.Contain("Meet it in the den"), "the sealed page does not say how it is found");
            Assert.That(texts, Does.Not.Contain(enemy.Name), "the sealed page names it");
            Assert.That(sheet.ChipKeys, Is.Empty, "a sealed page links to others");
            Assert.That(page.Photos.Pages, Is.GreaterThan(0));
            Assert.That(page.Photos.Bytes, Is.LessThan(40L * 1024 * 1024), "the photos use too much memory");
            page.CloseSheet();
        }

        [UnityTest]
        public IEnumerator Every_section_hides_nothing_but_the_secret_and_every_entry_has_a_picture()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            yield return WaitForHall();
            yield return OpenCodex();
            var page = UiHarness.Context.Hall.CodexPage;
            var secret = EnemyCatalog.UltimateGalio.Id;
            foreach (var section in CodexBook.Sections)
            {
                foreach (var entry in page.Entries(section.Id))
                {
                    Assert.That(entry.Key, Is.Not.EqualTo(CodexBook.EnemyKey(secret)), "the secret boss has a tile before he is met");
                    Assert.That(entry.Name, Does.Not.Contain("Ultimate"), section.Id + " names him");
                    Assert.That(entry.Facts.Count, Is.GreaterThan(0), entry.Key + " has an empty page");
                    Assert.That(Enum.IsDefined(typeof(CodexPictureKind), entry.Picture.Kind), Is.True, entry.Key + " has no picture");
                    if (entry.Picture.IsPhoto) Assert.That(entry.Picture.PhotoKey, Is.Not.Null.And.Not.Empty);
                }
            }

            int creatures = CodexBook.Bestiary().Count(e => !BossCatalog.FromEnemyId(e.Id).HasValue);
            Assert.That(page.Entries(CodexBook.Creatures).Count, Is.EqualTo(creatures), "a creature is missing or listed twice");
            Assert.That(page.Entries(CodexBook.Bosses).Count, Is.EqualTo(BossCatalog.All.Count(b => !BossCatalog.IsSecret(b.Id))));
            int geneLessons = LessonCatalog.All.Count(l => l.Kind == LessonKind.Gene);
            Assert.That(geneLessons, Is.GreaterThanOrEqualTo(12), "the later genes and the senses lost their lessons");
            Assert.That(page.Entries(CodexBook.Genes).Count, Is.EqualTo(GeneCatalog.All.Count + geneLessons), "a gene or a gene's lesson is missing");
            Assert.That(page.Entries(CodexBook.Genes).Count(e => e.Key.StartsWith("gene:", StringComparison.Ordinal)), Is.EqualTo(GeneCatalog.All.Count));
            Assert.That(page.Entries(CodexBook.Genes).Where(e => e.Key.StartsWith("gene:", StringComparison.Ordinal)).All(e => e.Picture.Kind == CodexPictureKind.Heir), Is.True, "a gene is not a photo of the heir wearing it");
            Assert.That(page.Entries(CodexBook.Events).Count, Is.EqualTo(1 + DenEventCatalog.All.Count), "a den event or its lesson is missing");
            Assert.That(page.Entries(CodexBook.Events).Where(e => e.Key.StartsWith("event:", StringComparison.Ordinal)).All(e => !e.Known), Is.True, "a new family knows a den event");
            Assert.That(page.Entries(CodexBook.Combos).Count, Is.EqualTo(GeneComboCatalog.All.Count));
            Assert.That(page.Entries(CodexBook.Heirlooms).Count, Is.EqualTo(HeirloomCatalog.All.Count));
            Assert.That(page.Entries(CodexBook.GearFound).Count, Is.EqualTo(GearCatalog.All.Count), "a gear base is missing from Gear Found");
            Assert.That(page.Entries(CodexBook.GearFound).All(e => !e.Known), Is.True, "a new family has held gear");
            int pactLessons = page.Entries(CodexBook.PactPages).Count(e => e.Key.StartsWith("lesson:", StringComparison.Ordinal));
            int lessons = page.Entries(CodexBook.Attacks).Count + page.Entries(CodexBook.Traits).Count + page.Entries(CodexBook.Rooms).Count
                + page.Entries(CodexBook.Rules).Count + page.Entries(CodexBook.Modes).Count + page.Entries(CodexBook.GearRules).Count
                + page.Entries(CodexBook.Today).Count + pactLessons + page.Entries(CodexBook.FamilyRules).Count
                + geneLessons + 1;
            Assert.That(lessons, Is.EqualTo(LessonCatalog.All.Count), "a lesson is missing from the Codex");

            // The house's pages, the pact's lessons and pages, every pact condition (sealed for a new family).
            Assert.That(page.Entries(CodexBook.House).Count, Is.EqualTo(6));
            Assert.That(page.Entries(CodexBook.Today).Count, Is.EqualTo(Enum.GetValues(typeof(LiveLesson)).Length));
            Assert.That(pactLessons, Is.EqualTo(Enum.GetValues(typeof(PactLesson)).Length));
            Assert.That(page.Entries(CodexBook.FamilyRules).Count, Is.EqualTo(Enum.GetValues(typeof(FamilyLesson)).Length));
            Assert.That(page.Entries(CodexBook.PactPages).Count, Is.EqualTo(pactLessons + 3), "the sigil, the bounties or the trophies are missing");
            Assert.That(page.Entries(CodexBook.PactConditions).Count, Is.EqualTo(PactCatalog.Count));
            Assert.That(page.Entries(CodexBook.PactConditions).All(e => !e.Known), Is.True, "a new family knows a pact condition");
            Assert.That(page.Entries(CodexBook.House).All(e => e.Known), Is.True, "a house page is sealed");

            // The rooms with a game of their own, the live lessons and the pact pages draw their own pictures.
            foreach (var room in new[] { MinigameId.SkullCups, MinigameId.DartHall, MinigameId.ChainHaul })
            {
                var entry = page.EntryFor(CodexBook.LessonKey(LessonCatalog.Get(LessonCatalog.RoomId(room))));
                Assert.That(entry, Is.Not.Null, room + " has no page");
                Assert.That(entry.Picture.Kind, Is.EqualTo(CodexPictureKind.Demo), room + " shows a gesture, not its game");
            }

            foreach (var id in new[] { CodexBook.Events, CodexBook.GearRules, CodexBook.FamilyRules, CodexBook.House, CodexBook.Today, CodexBook.PactPages, CodexBook.PactConditions })
            {
                foreach (var entry in page.Entries(id)) Assert.That(entry.Picture.Kind, Is.EqualTo(CodexPictureKind.Demo), entry.Key + " has no picture of its own");
            }

            // The genes' lessons and the later elite traits show the pictures their cards show (the marks, the senses' previews).
            foreach (var entry in page.Entries(CodexBook.Genes).Where(e => e.Key.StartsWith("lesson:", StringComparison.Ordinal)))
                Assert.That(entry.Picture.Kind, Is.EqualTo(CodexPictureKind.Demo), entry.Key + " has no picture of its own");
            foreach (var trait in new[] { EliteTrait.Warded, EliteTrait.Frenzied, EliteTrait.Thieving, EliteTrait.Deathless })
            {
                var entry = page.EntryFor(CodexBook.LessonKey(LessonCatalog.For(trait)));
                Assert.That(entry, Is.Not.Null, trait + " has no page in Elite Traits");
                Assert.That(page.Entries(CodexBook.Traits).Contains(entry), Is.True, trait + " is filed elsewhere");
                Assert.That(entry.Picture.Kind, Is.EqualTo(CodexPictureKind.Demo), trait + " shows no mark");
            }
        }

        // ---------- Helpers ----------

        /// <summary>Everything the Codex can hold: every creature met to mastery, every lesson, gene, combo and heirloom.</summary>
        internal static void Fill(Progression family)
        {
            // Every boss has fallen once: the pact is open and every condition unlocked.
            var past = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 3, GoldCarried = 300 };
            foreach (var boss in BossCatalog.All) past.Stats.BossesDefeated.Add(boss.Id);
            family.Record(past);
            family.OfferChildren(new SeededRandom(5));
            family.ChooseHeir(0);
            var codex = family.Codex;
            int heir = family.Bloodline.Current.Id;
            foreach (var enemy in CodexBook.Bestiary())
            {
                codex.Meet(enemy.Id);
                codex.MeetElite(enemy.Id);
                codex.AddMeetings(CodexKnowledge.EnemyKey(enemy.Id), CodexKnowledge.CommonMeetings + 2);
            }

            foreach (var lesson in LessonCatalog.All.Concat(LessonCatalog.Secrets)) family.MarkLearned(lesson);
            foreach (var gene in GeneCatalog.All) codex.See(gene.Id, heir);
            foreach (var combo in GeneComboCatalog.All) codex.See(combo.Id, heir);
            foreach (var heirloom in HeirloomCatalog.All) family.Heirlooms.Grant(heirloom.Id, heir);
            foreach (var scene in Scenes.All) family.MarkSeen(scene);
            foreach (PatternId pattern in Enum.GetValues(typeof(PatternId))) codex.Perfect(pattern);
            foreach (MinigameId room in Enum.GetValues(typeof(MinigameId))) codex.Perfect(room);
            foreach (var info in GearCatalog.All)
            {
                for (int r = 0; r < GearRarities.Count; r++) codex.FindGear(GearItem.KeyOf(info.Id, (GearRarity)r));
            }

            foreach (var page in LedgerPages.All) family.Story.AddPage(page.Number);

            // Every den event met, every choice taken.
            foreach (var info in DenEventCatalog.All)
            {
                codex.AddMeetings(DenEventCatalog.Key(info.Id), 2);
                for (int i = 0; i < info.Choices.Count; i++) codex.AddMeetings(DenEventCatalog.Key(info.Id, i), 1);
            }
        }

        /// <summary>Checks a label: no overflow, its glyphs inside its own box and inside <paramref name="panel"/> (sideways only for a scrolled label).</summary>
        private static void Check(TMP_Text text, RectTransform panel, bool vertical, List<string> problems)
        {
            if (text == null || !text.isActiveAndEnabled || string.IsNullOrEmpty(text.text)) return;
            text.ForceMeshUpdate(true);
            string name = Path(text.transform) + " \"" + text.text + "\"";
            if (text.overflowMode == TextOverflowModes.Overflow && text.isTextOverflowing) problems.Add(name + " overflows");
            if (text.textInfo.characterCount == 0) return;
            var bounds = text.textBounds;
            if (bounds.size.x <= 0f) return;
            var own = text.rectTransform.rect;
            if (bounds.min.x < own.xMin - Slack || bounds.max.x > own.xMax + Slack || bounds.min.y < own.yMin - Slack || bounds.max.y > own.yMax + Slack)
            {
                problems.Add(name + " spills out of its box (" + bounds.min + " to " + bounds.max + " in " + own + ")");
            }

            var min = panel.InverseTransformPoint(text.rectTransform.TransformPoint(bounds.min));
            var max = panel.InverseTransformPoint(text.rectTransform.TransformPoint(bounds.max));
            var r = panel.rect;
            bool outside = min.x < r.xMin - Slack || max.x > r.xMax + Slack || (vertical && (min.y < r.yMin - Slack || max.y > r.yMax + Slack));
            if (outside) problems.Add(name + " leaves " + panel.name + " (" + min + " to " + max + " in " + r + ")");
        }

        private static string Path(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; i < 4 && t != null; i++, t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }

        private static void Press(CodexSheet sheet, string name) =>
            sheet.GetComponentsInChildren<CarvedButton>(true).First(b => b.name == name).Press();

        private static IEnumerator OpenCodex()
        {
            UiHarness.Context.Hall.Select(HallTab.Codex);
            yield return UiHarness.Wait(0.4f);
            var page = UiHarness.Context.Hall.CodexPage;
            Assert.That(page, Is.Not.Null, "no Codex page");
            page.Refresh();
        }

        private static IEnumerator Settle(CodexPage page)
        {
            float until = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < until && !page.Settled) yield return null;
            page.BuildAll();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(page.Settled, Is.True, "the Codex never settled");
        }

        private static IEnumerator WaitForHall()
        {
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
        }
    }
}
