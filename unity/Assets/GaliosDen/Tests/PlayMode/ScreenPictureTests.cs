using System;
using System.Collections;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The pictures in the screens do their work: a building is bought from the
    /// picture for the price in the list, the stone says who fell where, a medal
    /// is dull until it is earned, a seal burns as it is sworn, and none of them
    /// costs anything while it is not looked at.
    /// </summary>
    public sealed class ScreenPictureTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Motion.Reduced = false;
            UiHarness.Teardown();
            yield return null;
        }

        private static IEnumerator Home(int height = 1688)
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                UiHarness.SeedHistory(family, 6, false);
                UiShot.SendSomebody(family);
                family.AddLiveGold(5000);
            });
            yield return UiHarness.Resolution(780, height);
            yield return UiHarness.Wait(0.8f);
        }

        // ---------- Sheets ----------

        [UnityTest]
        public IEnumerator A_sheet_comes_and_goes_inside_a_quarter_second_and_ends_on_its_place()
        {
            Assert.That(SheetMotion.ArriveSeconds, Is.LessThanOrEqualTo(0.22f));
            Assert.That(SheetMotion.LeaveSeconds, Is.LessThanOrEqualTo(0.22f));
            yield return Home();
            foreach (bool reduced in new[] { false, true })
            {
                Motion.Reduced = reduced;
                var root = UiKit.Stretch(UiHarness.Context.Ui.Overlay, "Sheet");
                var group = root.gameObject.AddComponent<CanvasGroup>();
                var body = UiKit.Rect(root, "Body", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(600f, 400f));
                root.gameObject.SetActive(false);

                SheetMotion.Arrive(root, group, body);
                Assert.That(SheetMotion.Up(root), Is.True);
                if (reduced) Assert.That(body.anchoredPosition.y, Is.EqualTo(40f), "the sheet moves with Reduced motion on");
                else Assert.That(body.anchoredPosition.y, Is.LessThan(40f), "the sheet does not rise");
                yield return UiHarness.Wait(0.1f);
                SheetMotion.Leave(root, group, body);
                Assert.That(SheetMotion.Up(root), Is.False, "a sheet on its way out still counts as open");
                Assert.That(group.blocksRaycasts, Is.False, "a sheet on its way out still takes taps");
                yield return null;

                // Opened again halfway out: it must land where it started, at its own size.
                SheetMotion.Arrive(root, group, body);
                yield return UiHarness.Wait(0.5f);
                Assert.That(body.anchoredPosition, Is.EqualTo(new Vector2(0f, 40f)));
                Assert.That(body.localScale, Is.EqualTo(Vector3.one));
                Assert.That(group.alpha, Is.EqualTo(1f).Within(0.001f));
                SheetMotion.Leave(root, group, body);
                yield return UiHarness.Wait(0.4f);
                Assert.That(root.gameObject.activeSelf, Is.False, "the sheet is still switched on after it left");
                UnityEngine.Object.Destroy(root.gameObject);
            }
        }

        // ---------- Manor ----------

        [UnityTest]
        public IEnumerator Every_building_can_be_tapped_in_the_picture_and_bought_for_the_list_s_price()
        {
            foreach (int height in new[] { 1688, 1328 })
            {
                yield return Home(height);
                var c = UiHarness.Context;
                c.Hall.Select(HallTab.Manor);
                yield return UiHarness.Wait(0.8f);
                var page = c.Hall.ManorPage;
                var picture = page.Picture.Rect.rect;
                foreach (var info in ManorCatalog.All)
                {
                    var tap = (RectTransform)page.TapOf(info.Id).transform;
                    Assert.That(tap.gameObject.activeSelf, Is.True, $"{info.Id} cannot be tapped at {height}");
                    Assert.That(Mathf.Min(tap.rect.width, tap.rect.height), Is.GreaterThanOrEqualTo(120f), $"{info.Id} is too small to tap");
                    Assert.That(Mathf.Abs(tap.anchoredPosition.x) + tap.rect.width * 0.5f, Is.LessThanOrEqualTo(picture.width * 0.5f + 1f), $"{info.Id} sticks out of the picture");
                    Assert.That(Mathf.Abs(tap.anchoredPosition.y) + tap.rect.height * 0.5f, Is.LessThanOrEqualTo(picture.height * 0.5f + 1f), $"{info.Id} sticks out of the picture");
                }

                var family = c.Progression;
                var id = ManorCatalog.All.First(b => b.Id != BuildingId.Barracks && family.CheckBuild(b.Id) == BuildCheck.Ok).Id;
                int level = family.Manor.Level(id), wallet = family.Wallet, cost = family.Manor.NextCost(id).Value;
                page.TapOf(id).onClick.Invoke();
                yield return UiHarness.Wait(0.4f);
                Assert.That(page.Chosen, Is.EqualTo(id), "a tap on a building does not choose it");
                Assert.That(page.PlateButton.LabelText, Is.EqualTo(cost.ToString()), "the plate asks another price than the rules");
                page.PlateButton.Press();
                Assert.That(family.Manor.Level(id), Is.EqualTo(level + 1), "the plate's button builds nothing");
                Assert.That(family.Wallet, Is.EqualTo(wallet - cost));
                yield return UiHarness.Wait(0.4f);
                UiHarness.Teardown();
            }
        }

        [UnityTest]
        public IEnumerator Building_a_page_ahead_teaches_nothing_and_leaves_the_Hall_as_it_was()
        {
            yield return Home();
            var c = UiHarness.Context;
            c.Hall.LessonsOn = true;
            foreach (var tab in new[] { HallTab.Family, HallTab.Manor })
            {
                c.Hall.Warm(tab);
                Assert.That(c.Hall.Teaching, Is.False, $"{tab}: a lesson started on a page nobody opened");
            }

            Assert.That(c.Hall.GetComponentInChildren<FamilyPage>(true).isActiveAndEnabled, Is.False, "the family tree built ahead stays open");
            Assert.That(c.Hall.ManorPage.isActiveAndEnabled, Is.False, "the page built ahead stays open");
            c.Hall.LessonsOn = false;
            c.Hall.Select(HallTab.Manor);
            yield return UiHarness.Wait(0.8f);
            Assert.That(c.Hall.ManorPage.Picture.Built, Is.True, "the picture built ahead is missing");
            Assert.That(c.Hall.ManorPage.TapOf(BuildingId.Forge).gameObject.activeSelf, Is.True);
        }

        // ---------- Pictures and their cost ----------

        [UnityTest]
        public IEnumerator A_picture_draws_once_with_reduced_motion_and_keeps_nothing_once_its_screen_is_gone()
        {
            Motion.Reduced = true;
            yield return Home();
            Motion.Reduced = true;
            var c = UiHarness.Context;
            c.Hall.Select(HallTab.Manor);
            yield return UiHarness.Wait(0.8f);
            var picture = c.Hall.ManorPage.Picture;
            Assert.That(picture.Built && picture.Drawn > 0, Is.True, "the manor has no picture");
            Assert.That(picture.Bytes, Is.LessThan(24L * 1024 * 1024), "the picture is too big for a phone");
            int drawn = picture.Drawn;
            yield return UiHarness.Wait(0.5f);
            Assert.That(picture.Drawn, Is.EqualTo(drawn), "the picture keeps being drawn with Reduced motion on");

            Motion.Reduced = false;
            yield return UiHarness.Wait(0.3f);
            Assert.That(picture.Drawn, Is.GreaterThan(drawn), "the picture stands still");
            c.Hall.Select(HallTab.Descend);
            yield return UiHarness.Wait(0.5f);
            drawn = picture.Drawn;
            yield return UiHarness.Wait(0.4f);
            Assert.That(picture.Drawn, Is.EqualTo(drawn), "the manor is drawn while another tab is open");
        }

        [UnityTest]
        public IEnumerator The_gate_has_a_picture_for_every_boss_and_none_open_or_shut()
        {
            yield return Home();
            var c = UiHarness.Context;
            c.Hall.Hide();
            foreach (string boss in new[] { null, "The Bone Colossus", "Gatekeeper Gabalio", "Somebody nobody knows" })
            {
                foreach (bool shut in new[] { false, true })
                {
                    c.Gate.Show(4, 1260, 64, 120, boss, 2, 3, shut);
                    yield return UiHarness.Wait(0.2f);
                    Assert.That(c.Gate.Picture.Built && c.Gate.Picture.Drawn > 0, Is.True, $"no picture for {boss ?? "no boss"}, shut {shut}");
                    Assert.That(c.Gate.EscapeShut, Is.EqualTo(shut));
                }
            }
        }

        [UnityTest]
        public IEnumerator The_hearth_stands_on_the_first_page_only_and_goes_with_the_sheet()
        {
            yield return Home();
            var c = UiHarness.Context;
            c.Hall.Select(HallTab.Descend);
            c.Hall.DescendPage.OpenToday();
            yield return UiHarness.Wait(0.5f);
            var sheet = c.Hall.DescendPage.TodaySheet;
            Assert.That(sheet.Hearth.Built && sheet.Hearth.Drawn > 0, Is.True, "Today has no hearth");
            sheet.Select(TodaySheet.Page.Deeds);
            yield return null;
            Assert.That(sheet.Hearth.gameObject.activeInHierarchy, Is.False, "the hearth stands on another page too");
            sheet.Select(TodaySheet.Page.Today);
            yield return UiHarness.Wait(0.2f);
            Assert.That(sheet.Hearth.gameObject.activeInHierarchy, Is.True);
            sheet.Hide();
            yield return UiHarness.Wait(0.5f);
            Assert.That(sheet.Hearth.Bytes, Is.Zero, "the hearth's texture is kept after the sheet has closed");
        }

        // ---------- Fallen and Escaped ----------

        private static void End(GameContext c, bool escaped)
        {
            var family = c.Progression;
            var heir = family.Bloodline.Current;
            var report = new RunReport
            {
                Mode = GameModeId.Bloodline, Outcome = escaped ? RunOutcome.Escaped : RunOutcome.Fallen, Floor = 11, GoldCarried = 640,
                KillerName = escaped ? null : "The Hexmother",
            };
            report.Stats.Kills = 23;
            var summary = family.Record(report);
            c.Hall.Hide();
            c.Summary.Show(new RunEnd { Escaped = escaped, Floor = 11, GoldCarried = 640, Kills = 23, Killer = escaped ? null : "The Hexmother", Mode = GameModeId.Bloodline }, summary, heir);
        }

        [UnityTest]
        public IEnumerator The_grave_names_the_floor_and_the_killer_and_a_tap_lands_every_number()
        {
            yield return Home();
            var c = UiHarness.Context;
            End(c, false);
            Assert.That(c.Summary.Picture.Built, Is.True, "no picture of the grave");
            Assert.That(c.Summary.Carving, Does.Contain("11"), "the floor is not on the stone");
            Assert.That(c.Summary.Carving.ToUpperInvariant(), Does.Contain("HEXMOTHER"), "the killer is not on the stone");
            yield return UiHarness.Wait(0.4f);
            c.Summary.Skip();
            yield return null;
            var texts = c.Summary.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Select(t => t.text).ToList();
            foreach (string number in new[] { "11", "23" }) Assert.That(texts, Does.Contain(number), "a tap does not land " + number);
            c.Summary.Hide();
            Assert.That(c.Summary.Picture.Built, Is.False, "the grave is kept after the screen is gone");
            Assert.That(c.Summary.Picture.Bytes, Is.Zero, "the picture's memory is kept after the screen is gone");
        }

        [UnityTest]
        public IEnumerator No_word_under_a_number_is_cut_in_two([Values("en", "tr", "de", "es", "it")] string language)
        {
            UiHarness.Language = language;
            yield return Home();
            var c = UiHarness.Context;
            foreach (bool escaped in new[] { false, true })
            {
                End(c, escaped);
                yield return UiHarness.Wait(0.3f);
                foreach (var label in c.Summary.NumberLabels)
                {
                    label.ForceMeshUpdate();
                    var info = label.textInfo;
                    for (int i = 0; i < info.lineCount - 1; i++)
                    {
                        char last = info.characterInfo[info.lineInfo[i].lastCharacterIndex].character;
                        Assert.That(char.IsLetter(last), Is.False, $"{language}: \"{label.GetParsedText()}\" breaks inside a word");
                    }
                }

                c.Summary.Hide();
                UiShot.SendSomebody(c.Progression);
            }
        }

        [UnityTest]
        public IEnumerator An_escape_shows_the_morning_and_no_stone()
        {
            yield return Home();
            var c = UiHarness.Context;
            End(c, true);
            Assert.That(c.Summary.Picture.Built, Is.True, "no picture of the morning");
            Assert.That(c.Summary.Carving, Is.Empty);
            yield return UiHarness.Wait(0.4f);
        }

        // ---------- Feats ----------

        [UnityTest]
        public IEnumerator A_medal_is_iron_until_its_feat_is_earned_and_a_tap_puts_it_on_the_plate()
        {
            yield return Home();
            var c = UiHarness.Context;
            c.Hall.Select(HallTab.Feats);
            yield return UiHarness.Wait(0.6f);
            var page = c.Hall.FeatsPage;
            var book = c.Progression.Feats;
            Assert.That(book.Earned.Count, Is.GreaterThan(0), "the seeded family has earned nothing to look at");
            foreach (var feat in FeatCatalog.All)
            {
                Assert.That(page.MetalOn(feat.Id), Is.EqualTo(book.Has(feat.Id) ? Medal.MetalOf(feat) : MedalMetal.Iron), feat.Name);
            }

            var last = FeatCatalog.All.Last(f => !book.Has(f.Id));
            page.ButtonOf(last.Id).onClick.Invoke();
            Assert.That(page.Picked, Is.EqualTo(last.Id));
            Assert.That(page.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t => t.text == last.Description), Is.True, "the plate does not say what the feat asks");
        }

        [Test]
        public void Feats_are_struck_in_all_three_metals()
        {
            foreach (var metal in new[] { MedalMetal.Bronze, MedalMetal.Silver, MedalMetal.Gold })
            {
                Assert.That(FeatCatalog.All.Count(f => Medal.MetalOf(f) == metal), Is.GreaterThanOrEqualTo(4), metal + " is hardly used");
            }
        }

        // ---------- Pact ----------

        [UnityTest]
        public IEnumerator A_seal_is_cold_until_sworn_and_burns_hotter_with_every_rank()
        {
            yield return Home();
            var c = UiHarness.Context;
            c.Progression.Pact.Opened = true;
            c.Hall.Select(HallTab.Descend);
            c.Hall.DescendPage.Refresh();
            c.Hall.DescendPage.OpenPact();
            yield return UiHarness.Wait(0.4f);
            var sheet = c.Hall.DescendPage.PactSheet;
            sheet.ClearAll();
            var row = sheet.Rows.First(r => PactCatalog.Get(r.Id).MaxRank > 1 && c.Progression.IsPactUnlocked(r.Id));
            Assert.That(sheet.Burn, Is.Zero);
            Assert.That(row.Burn, Is.Zero, "a seal burns before it is sworn");
            sheet.Nudge(row.Id, +1);
            float one = row.Burn, all = sheet.Burn;
            Assert.That(one, Is.GreaterThan(0f));
            Assert.That(all, Is.GreaterThan(0f));
            sheet.Nudge(row.Id, +1);
            Assert.That(row.Burn, Is.GreaterThan(one));
            Assert.That(sheet.Burn, Is.GreaterThan(all));
            sheet.ClearAll();
            Assert.That(row.Burn, Is.Zero, "a lifted seal still burns");
        }
    }
}
