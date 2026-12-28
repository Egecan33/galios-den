using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// One screen at a time, at phone size, in English and in the longer languages (longer
    /// words), with an heir whose eyes are fine so the colours show. Written to
    /// unity/Gallery/ui (gitignored). Run one with a filter such as
    /// <c>UiShot.*summary</c> or <c>UiShot.*summary.*tr-664</c>. A shot fails when a
    /// line is cut, runs out of its box or is smaller than the type floor, and
    /// names every such line. Only runs when GALIOS_GALLERY is set.
    /// </summary>
    public sealed class UiShot
    {
        /// <summary>The smallest text on a screen, in canvas units (UiSpace.MinText less a rounding).</summary>
        private const float Floor = UiSpace.MinText - 0.6f;

        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest, Timeout(120000)]
        public IEnumerator Shot(
            [Values("descend", "family", "armory", "shrine", "manor", "codex", "feats", "curses", "gearsheet", "reveal", "codexentry",
                "heircard", "today", "pact", "sworn", "settings", "language", "music", "housename", "summary", "escaped", "chronicle", "picker", "match",
                "pause", "gate", "event", "hud", "lesson", "blind")] string screen,
            [Values("en-844", "en-664", "tr-664", "de-664", "es-664", "tr-844", "de-844", "en-1920", "tr-1920", "de-1920")] string at)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the screens.");
            UiHarness.Language = at.Substring(0, 2);
            bool blind = screen == "blind";
            ulong seed = blind ? 11UL : SeedWithGoodEyes();
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                UiHarness.SeedHistory(family, 6, false, seed);
                SendSomebody(family);
                ArmoryTests.Stock(family, 20000);
                family.Receive(GearItem.Create("bone-handled-axe", GearRarity.Legendary, 0, true));
                family.EquipBest();
            });
            // A phone's height in CSS pixels at 390 wide, or 1920: the plain 1080x1920 screen.
            int tall = int.Parse(at.Substring(3));
            yield return tall == 1920 ? UiHarness.Resolution(1080, 1920) : UiHarness.Resolution(780, tall * 2);
            yield return UiHarness.Wait(1.0f);
            yield return Open(screen);

            var root = UiHarness.Context.Ui.Overlay.root;
            Canvas.ForceUpdateCanvases();
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "ui")));
            yield return UiHarness.Capture("ui/" + screen + "-" + at);
            // The harness measures at 1080 wide; a short phone's canvas is a little wider, so the floor is scaled to canvas units.
            float floor = Floor * 1080f / ((RectTransform)root).rect.width;
            var problems = UiHarness.TextProblems(root, floor).Distinct().ToList();
            problems.AddRange(SmallTargets(root));
            if (problems.Count > 0) Assert.Fail(problems.Count + " to fix | " + string.Join(" | ", problems.Take(14)));
        }

        /// <summary>Opens one of the screens above on the loaded game (the focus tests walk the same ones).</summary>
        internal static IEnumerator Open(string screen)
        {
            var c = UiHarness.Context;
            var hall = c.Hall;
            var family = c.Progression;
            switch (screen)
            {
                case "descend":
                case "blind":
                    yield return Tab(HallTab.Descend);
                    break;
                case "family":
                    yield return Tab(HallTab.Family);
                    break;
                case "armory":
                    yield return Tab(HallTab.Armory);
                    break;
                case "manor":
                    yield return Tab(HallTab.Manor);
                    break;
                case "codex":
                    yield return Tab(HallTab.Codex);
                    break;
                case "feats":
                    yield return Tab(HallTab.Feats);
                    break;
                case "curses":
                    yield return Tab(HallTab.Curses);
                    break;
                case "shrine":
                    yield return Tab(HallTab.Armory);
                    hall.ArmoryPage.Pick(ArmoryPage.Shelf.Shrine);
                    yield return UiHarness.Wait(0.8f);
                    break;
                case "gearsheet":
                    yield return Tab(HallTab.Armory);
                    hall.ArmoryPage.Sheet.Open(family.Gear.Find(GearItem.KeyOf("bone-handled-axe", GearRarity.Legendary, true)));
                    yield return UiHarness.Wait(0.8f);
                    break;
                case "reveal":
                    yield return Tab(HallTab.Armory);
                    var pulls = family.PullShrine(ShrineTuning.TenPulls, new SeededRandom(5));
                    Assert.That(pulls, Is.Not.Null, "the shrine gave nothing");
                    hall.ArmoryPage.Reveal.Shrine(pulls, () => { });
                    yield return UiHarness.Wait(1.0f);
                    hall.ArmoryPage.Reveal.SkipButton.Press();
                    yield return UiHarness.Wait(1.6f);
                    break;
                case "codexentry":
                    yield return Tab(HallTab.Codex);
                    var codex = hall.CodexPage;
                    string section = codex.SectionIds.FirstOrDefault(id => codex.Entries(id).Count > 0);
                    Assert.That(section != null && codex.OpenEntry(codex.Entries(section)[0].Key), Is.True, "no page to open");
                    yield return UiHarness.Wait(0.9f);
                    break;
                case "heircard":
                    yield return Tab(HallTab.Family);
                    hall.FamilyPage.OpenCard(family.Bloodline.Current);
                    yield return UiHarness.Wait(0.9f);
                    break;
                case "today":
                    yield return Tab(HallTab.Descend);
                    hall.DescendPage.OpenToday();
                    yield return UiHarness.Wait(0.9f);
                    break;
                case "pact":
                case "sworn":
                    yield return Tab(HallTab.Descend);
                    family.Pact.Opened = true;
                    hall.DescendPage.Refresh();
                    hall.DescendPage.OpenPact();
                    if (screen == "sworn")
                    {
                        foreach (var id in new[] { PactConditionId.WhettedFangs, PactConditionId.WhettedFangs, PactConditionId.WhettedFangs, PactConditionId.BloatedFlesh, PactConditionId.WitheredHeir, PactConditionId.GateToll, PactConditionId.GateToll })
                        {
                            hall.DescendPage.PactSheet.Nudge(id, +1);
                        }
                    }

                    yield return UiHarness.Wait(0.9f);
                    break;
                case "settings":
                case "language":
                case "music":
                    c.Settings.Show(true, false, true, true, false);
                    yield return UiHarness.Wait(0.6f);
                    if (screen == "language") c.Settings.OpenLanguages();
                    if (screen == "music") c.Settings.Music.Show(c.Sound.Music, string.Empty);
                    yield return UiHarness.Wait(0.6f);
                    break;
                case "housename":
                    c.HouseName.Show(family, new SeededRandom(3), false);
                    yield return UiHarness.Wait(0.8f);
                    break;
                case "summary":
                    Record(false);
                    yield return UiHarness.Wait(3.2f);
                    break;
                case "escaped":
                    Record(true);
                    yield return UiHarness.Wait(3.2f);
                    break;
                case "chronicle":
                case "picker":
                case "match":
                    var story = Record(false);
                    c.Summary.Hide();
                    hall.ShowGrowth(story.Chronicle);
                    yield return UiHarness.Wait(1.6f);
                    if (screen == "chronicle") break;
                    hall.Chronicle.Close();
                    yield return UiHarness.Wait(0.5f);
                    UiHarness.Find("Hall/MeetChildren").GetComponent<CarvedButton>().Press();
                    yield return UiHarness.Wait(1.8f);
                    if (screen == "picker") break;
                    var sheet = c.Picker.Match ?? MatchSheet.Create(c.Ui);
                    sheet.Show(family, family.Bloodline.Unwed().First());
                    yield return UiHarness.Wait(0.8f);
                    break;
                case "lesson":
                    yield return Tab(HallTab.Descend);
                    var card = LessonCard.Create(c.Ui);
                    hall.StartCoroutine(card.Read(LessonCatalog.For(FamilyLesson.WhoGoesDown), null));
                    yield return UiHarness.Wait(1.2f);
                    break;
                default:
                    hall.PressDescend();
                    yield return UiHarness.Wait(1.8f);
                    // Between two heirs the family asks who goes down first.
                    if (c.Picker.Visible)
                    {
                        c.Picker.Choose();
                        yield return UiHarness.Wait(1.8f);
                        if (!c.Hud.gameObject.activeInHierarchy) hall.PressDescend();
                    }

                    for (float t = 0f; t < 8f && !c.Hud.gameObject.activeInHierarchy; t += 0.2f) yield return UiHarness.Wait(0.2f);
                    yield return UiHarness.Wait(2.0f);
                    c.Hud.SetFocus(3, 5);
                    if (screen == "pause") c.Hud.GetComponentsInChildren<CarvedButton>(true).First(b => b.name == "Pause").Press();
                    if (screen == "gate") c.Gate.Show(4, 1260, 64, 120, "The Bone Colossus", 2, 3);
                    if (screen == "event")
                    {
                        var run = new Run(new RunSetup(SimFamilies.Profile(HeroClassId.Knight), 11) { StartFloor = 14 });
                        c.Events.Show(run.Preview(DenEventCatalog.All[0].Id));
                    }

                    yield return UiHarness.Wait(0.9f);
                    break;
            }

            IEnumerator Tab(HallTab tab)
            {
                hall.Select(tab);
                yield return UiHarness.Wait(0.9f);
            }

            RunSummary Record(bool escaped)
            {
                SendSomebody(family);
                var heir = family.Bloodline.Current;
                var report = new RunReport
                {
                    Mode = GameModeId.Bloodline, Outcome = escaped ? RunOutcome.Escaped : RunOutcome.Fallen, Floor = 11, GoldCarried = 640,
                    KillerName = escaped ? null : "The Hexmother",
                };
                report.Stats.Kills = 23;
                var summary = family.Record(report);
                hall.Hide();
                c.Summary.Show(new RunEnd { Escaped = escaped, Floor = 11, GoldCarried = 640, Kills = 23, Killer = escaped ? null : "The Hexmother", Mode = GameModeId.Bloodline }, summary, heir);
                return summary;
            }
        }

        /// <summary>A house between two heirs picks one, so the Hall shows its everyday face.</summary>
        internal static void SendSomebody(Progression family)
        {
            if (!family.NeedsHeir) return;
            if (family.Bloodline.PendingOffer == null || family.Bloodline.PendingOffer.Count == 0) family.OfferChildren(new SeededRandom(5));
            family.ChooseHeir(0);
        }

        /// <summary>The first history whose living heir sees the world as it is.</summary>
        internal static ulong SeedWithGoodEyes()
        {
            for (ulong seed = 12; seed < 60; seed++)
            {
                var family = new Progression();
                UiHarness.SeedHistory(family, 6, false, seed);
                SendSomebody(family);
                if (family.Bloodline.Current.Genes.All(g => GeneCatalog.Get(g).Effects.Perception == Perception.None)) return seed;
            }

            return 12;
        }

        /// <summary>Buttons on show whose tap area is under 122 units (a little slack for rounding) on a side.</summary>
        private static IEnumerable<string> SmallTargets(Transform root)
        {
            var canvas = (RectTransform)root;
            foreach (var button in root.GetComponentsInChildren<Button>(false))
            {
                if (!button.isActiveAndEnabled || button.targetGraphic == null || !button.targetGraphic.raycastTarget) continue;
                if (button.GetComponentsInParent<CanvasGroup>().Any(g => g.alpha < 0.05f || !g.blocksRaycasts)) continue;
                var hit = button.targetGraphic;
                var size = UiHarness.LocalRect(canvas, hit.rectTransform);
                var pad = hit.raycastPadding;
                float w = size.width - pad.x - pad.z, h = size.height - pad.y - pad.w;
                if (w < 118f || h < 118f) yield return "tap " + button.name + " " + w.ToString("0") + "x" + h.ToString("0");
            }
        }
    }
}
