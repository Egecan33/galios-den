using System.Collections;
using System.Linq;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Art;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The live side in the real scene: the Today banner at the top of the
    /// Descend page, the sheet's claims, the wardrobe changing what is drawn,
    /// the summary's live strip, the lessons, and the autopilot never held up.
    /// </summary>
    public sealed class TodayTests
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            HouseStyle.Use(null);
            Time.timeScale = 1f;
        }

        private static IEnumerator Hall(System.Action<Progression> prepare = null)
        {
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 2, false);
                prepare?.Invoke(family);
            });
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
            yield return UiHarness.Wait(0.4f);
        }

        [UnityTest]
        public IEnumerator The_banner_sits_at_the_top_and_opens_the_sheet_where_the_gift_is_claimed_once()
        {
            yield return Hall();
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            var banner = page.TodayBanner;
            Assert.That(banner, Is.Not.Null);
            Assert.That(banner.Waiting, Is.True, "a new day's gift should be waiting");

            var space = UiHarness.Find("Hall").GetComponent<RectTransform>();
            var bannerRect = UiHarness.LocalRect(space, banner.Rect);
            var card = UiHarness.LocalRect(space, UiHarness.Find("Hall/Content/Descend/HeirCard").GetComponent<RectTransform>());
            var header = UiHarness.LocalRect(space, UiHarness.Find("Hall/Header/Wallet").GetComponent<RectTransform>());
            Assert.That(bannerRect.yMin, Is.GreaterThan(card.yMax + 400f), "the banner belongs at the top of the page, far from DESCEND");
            Assert.That(bannerRect.yMax, Is.LessThanOrEqualTo(header.yMin + 1f), "the banner sits under the header");
            Assert.That(bannerRect.height, Is.GreaterThanOrEqualTo(96f), "touch target");

            banner.Press();
            yield return null;
            var sheet = page.TodaySheet;
            Assert.That(sheet != null && sheet.Showing, Is.True, "the banner did not open Today");
            int wallet = c.Progression.Wallet;
            int claimed = c.Progression.Live.Hearth.Claimed;
            sheet.Buttons["ClaimGift"].Press();
            yield return null;
            Assert.That(c.Progression.Live.Hearth.Claimed, Is.EqualTo(claimed + 1));
            Assert.That(sheet.Buttons["ClaimGift"].Locked, Is.True, "the gift can be claimed twice");
            sheet.Buttons["ClaimGift"].Press();
            yield return null;
            Assert.That(c.Progression.Live.Hearth.Claimed, Is.EqualTo(claimed + 1));
            Assert.That(c.Progression.Wallet, Is.GreaterThanOrEqualTo(wallet));

            foreach (TodaySheet.Page p in System.Enum.GetValues(typeof(TodaySheet.Page)))
            {
                sheet.Select(p);
                yield return UiHarness.Wait(0.2f);
                foreach (var b in sheet.GetComponentsInChildren<CarvedButton>())
                {
                    var size = b.Rect.rect.size;
                    Assert.That(Mathf.Min(size.x, size.y), Is.GreaterThanOrEqualTo(96f), $"{b.name} on {p} is under the 96 px touch target");
                }
            }

            sheet.Buttons["Close"].Press();
            yield return null;
            Assert.That(sheet.Showing, Is.False);
        }

        [UnityTest]
        public IEnumerator A_swap_is_free_once_a_day_and_the_boards_fill_with_rivals()
        {
            yield return Hall();
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            page.OpenToday(TodaySheet.Page.Deeds);
            yield return null;
            var sheet = page.TodaySheet;
            var live = c.Progression.Live;
            int slot = Enumerable.Range(0, live.Deeds.Daily.Count).First(i => !live.Deeds.Daily[i].Done);
            string before = live.Deeds.Daily[slot].Info.Id;
            sheet.Buttons["Swap" + slot].Press();
            yield return null;
            Assert.That(live.Deeds.RerollsUsed, Is.EqualTo(1));
            Assert.That(live.Deeds.Daily[slot].Info.Id, Is.Not.EqualTo(before));
            foreach (var key in sheet.Buttons.Keys.Where(k => k.StartsWith("Swap"))) Assert.That(sheet.Buttons[key].Locked, Is.True, "a second swap is free");

            sheet.ShowBoard(BoardKind.ClassDaily, c.Progression.Bloodline.Current.Class);
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && sheet.ShownPage == null) yield return null;
            Assert.That(sheet.ShownPage, Is.Not.Null, "the class board never filled");
            Assert.That(sheet.ShownPage.Entries.Count, Is.GreaterThanOrEqualTo(RivalFields.ClassDailyCount));
            Assert.That(sheet.ShownBoard.Family, Is.EqualTo(BoardFamily.Open));

            sheet.ShowBoard(BoardKind.DailyDen);
            until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && sheet.ShownPage == null) yield return null;
            Assert.That(sheet.ShownPage, Is.Not.Null, "the Daily Den board never filled");
            Assert.That(sheet.ShownBoard.Family, Is.EqualTo(BoardFamily.Fair));
            sheet.Hide();
        }

        [UnityTest]
        public IEnumerator The_wardrobe_previews_then_buys_and_the_house_is_drawn_in_it()
        {
            yield return Hall(family => Rewards.Grant(family, Reward.Sigils(400), RewardSource.Pact));
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            page.OpenToday(TodaySheet.Page.Looks);
            yield return null;
            var sheet = page.TodaySheet;
            var look = c.Progression.Bloodline.Current.Look;
            var family = HeroLooks.Crest(look);

            var ivory = CosmeticCatalog.Get("crest:ivory");
            sheet.Pick(ivory);
            yield return null;
            Assert.That(HouseStyle.Previewing, Is.SameAs(ivory));
            Assert.That(HeroLooks.Crest(look), Is.EqualTo(HouseStyle.Hex(ivory.Color)), "the preview does not reach the drawn crest");
            Assert.That(c.Progression.Live.Wardrobe.Owns(ivory.Id), Is.False, "a preview bought it");
            sheet.Buttons["Buy"].Press();
            yield return null;
            Assert.That(c.Progression.Live.Wardrobe.Worn(CosmeticKind.CrestColor).Id, Is.EqualTo(ivory.Id));
            Assert.That(HouseStyle.Previewing, Is.Null);
            Assert.That(HeroLooks.Crest(look), Is.EqualTo(HouseStyle.Hex(ivory.Color)));
            Assert.That(HeroLooks.Crest(look), Is.Not.EqualTo(family));

            var shield = CosmeticCatalog.Get("device:shield");
            sheet.Pick(shield);
            yield return null;
            sheet.Buttons["Buy"].Press();
            yield return null;
            var crestIcon = UiHarness.Find("Hall/Header/Crest").GetComponent<Medallion>().Icon;
            Assert.That(crestIcon.sprite, Is.SameAs(UiArt.Icon(IconId.Shield)), "the header crest does not show the device");

            var lanterns = CosmeticCatalog.Get("decor:lanterns");
            sheet.Pick(lanterns);
            yield return null;
            sheet.Buttons["Buy"].Press();
            yield return null;
            Assert.That(c.Dungeon.Hall.DecorShown, Is.EqualTo(CosmeticCatalog.DecorLanterns), "the Hall does not show its ornament");

            var midnight = CosmeticCatalog.Get("cloak:midnight");
            sheet.Pick(midnight);
            yield return null;
            Assert.That(HeroLooks.CrestClothFor(look), Is.EqualTo(HouseStyle.Hex(midnight.Color)), "the cloak preview does not reach the heir's cloth");
            sheet.Hide();
            yield return null;
            Assert.That(HouseStyle.Previewing, Is.Null, "closing Today left a preview on");
            Assert.That(HeroLooks.CrestClothFor(look), Is.Not.EqualTo(HouseStyle.Hex(midnight.Color)));
        }

        [UnityTest]
        public IEnumerator The_summary_shows_renown_rank_and_a_board_climb()
        {
            yield return Hall();
            var c = UiHarness.Context;
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 6, GoldCarried = 1400 };
            report.Stats.Kills = 14;
            report.Stats.FloorsCleared = 5;
            var summary = c.Progression.Record(report);
            Assert.That(summary.Live.Renown, Is.GreaterThan(0));
            c.Summary.Show(new RunEnd { Escaped = true, Floor = 6, GoldCarried = 1400, Kills = 14, Mode = GameModeId.Bloodline }, summary, c.Progression.Bloodline.Current);
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && (c.Summary.BoardLine.Length == 0 || c.Summary.BoardLine.StartsWith("Counting"))) yield return null;
            Assert.That(c.Summary.RenownLine, Is.EqualTo("+" + summary.Live.Renown));
            StringAssert.Contains(", today: ", c.Summary.BoardLine);
            c.Summary.Hide();
        }

        [UnityTest]
        public IEnumerator Each_live_lesson_shows_once_with_its_picture()
        {
            UiHarness.Lessons = true;
            yield return Hall(family =>
            {
                family.TutorialDone = true;
                foreach (var lesson in LessonCatalog.All.Where(l => l.Kind != LessonKind.Live)) family.MarkLearned(lesson);
            });
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            page.OpenToday();
            var sheet = page.TodaySheet;
            // Good to know: Today, then the Hearth, each as a tip (the second queued behind the first), tapped open here.
            LessonCard card = null;
            int shown = 0;
            foreach (var kind in new[] { LiveLesson.Today, LiveLesson.Hearth })
            {
                yield return UiHarness.ReadTip(LessonCatalog.For(kind), x => card = x);
                Assert.That(card != null && card.Showing, Is.True, kind + " was not explained");
                Assert.That(card.LastTitle, Is.EqualTo(LessonCatalog.For(kind).Title));
                Assert.That(card.Picture.gameObject.activeSelf && card.Picture.GetComponentInChildren<LivePicture>() != null, Is.True, kind + " has no picture");
                shown++;
                yield return new WaitForSecondsRealtime(LessonCard.MinRead + 0.3f);
                card.GetComponentsInChildren<Button>(true).First(b => b.name == "Tap").onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.6f);
            }

            Assert.That(shown, Is.EqualTo(2), "opening Today should explain Today, then the Hearth");
            Assert.That(c.Progression.HasLearned(LessonCatalog.For(LiveLesson.Hearth)), Is.True);
            var chip = GameDirector.Current.Tips;
            sheet.Hide();
            page.OpenToday();
            yield return UiHarness.Wait(0.5f);
            Assert.That(card.Showing, Is.False, "a lesson showed twice");
            Assert.That(chip.Current == null || (chip.Current.Id != LessonCatalog.LiveId(LiveLesson.Today) && chip.Current.Id != LessonCatalog.LiveId(LiveLesson.Hearth)), Is.True, "a tip showed twice");
            sheet.Hide();

            c.Hall.Select(HallTab.Codex, true);
            yield return UiHarness.Wait(0.3f);
            var codex = c.Hall.CodexPage;
            codex.SetOpen(CodexBook.Today, true);
            codex.SetOpen(CodexBook.House, true);
            float until = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < until && !codex.Settled) yield return null;
            codex.BuildAll();
            yield return null;
            Assert.That(codex.Tiles(CodexBook.Today).Count(t => t.Demo is LivePicture), Is.GreaterThanOrEqualTo(2), "the Codex shows the live lessons without their pictures");
            Assert.That(codex.Tiles(CodexBook.House).Count(t => t.Demo is LivePicture), Is.EqualTo(codex.Entries(CodexBook.House).Count), "a house page has no picture");
        }

        [UnityTest]
        public IEnumerator Descend_closes_Today_so_nothing_holds_the_run_up()
        {
            yield return Hall();
            var c = UiHarness.Context;
            c.Hall.DescendPage.OpenToday();
            yield return null;
            Assert.That(c.Hall.DescendPage.TodaySheet.Showing, Is.True);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < until && GameDirector.Current.ScreenName == "Hall") yield return null;
            Assert.That(c.Hall.DescendPage.TodaySheet.Showing, Is.False);
            Assert.That(GameDirector.Current.ScreenName, Is.Not.EqualTo("Hall"), "the run did not start");
        }
    }
}
