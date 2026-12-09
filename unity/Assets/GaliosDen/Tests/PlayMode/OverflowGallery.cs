using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using GaliosDen.Game.UI;
using GaliosDen.Game.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The overflow and sentence-placement pass: every menu and sheet at the
    /// phone sizes the game is played at, written to unity/Gallery/overflow
    /// (gitignored) with a list of every line that is cut, runs past its box
    /// or is drawn too small. Only runs when GALIOS_OVERFLOW is set; the
    /// layout tests are the guard.
    /// </summary>
    public sealed class OverflowGallery
    {
        private static readonly (int W, int H)[] Sizes =
        {
            (390, 664), (390, 750), (390, 844), (360, 640), (412, 780), (430, 800), (1080, 1920),
        };

        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture_every_screen_at_every_size()
        {
            string only = Environment.GetEnvironmentVariable("GALIOS_OVERFLOW");
            if (string.IsNullOrEmpty(only)) Assert.Ignore("Set GALIOS_OVERFLOW=1 to render the overflow pass.");
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "overflow"));
            Directory.CreateDirectory(folder);
            var report = new List<string>();
            foreach (var (w, h) in Sizes)
            {
                // Rendered at twice a phone's points (the canvas is laid out by aspect), the 1080 size as it is.
                int scale = w >= 1000 ? 1 : 2;
                yield return Size(w * scale, h * scale, w + "x" + h, report);
                UiHarness.Teardown();
                yield return null;
            }

            File.WriteAllLines(Path.Combine(folder, "problems.txt"), report);
            Assert.Pass(report.Count + " lines in unity/Gallery/overflow/problems.txt");
        }

        private static IEnumerator Size(int width, int height, string tag, List<string> report)
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                UiHarness.SeedHistory(family, 6, false);
                ArmoryTests.Stock(family);
                family.Receive(GearItem.Create("bone-handled-axe", GearRarity.Legendary, 0, true));
                family.EquipBest();
            });
            yield return UiHarness.Resolution(width, height);
            yield return UiHarness.Wait(1.4f);
            var c = UiHarness.Context;
            var hall = c.Hall;
            var canvas = c.Ui.Overlay.root;

            IEnumerator Shot(string name)
            {
                yield return UiHarness.Wait(0.05f);
                Canvas.ForceUpdateCanvases();
                foreach (var p in UiHarness.TextProblems(canvas, 20f)) report.Add(tag + "\t" + name + "\t" + p);
                LocCapture.Write();
                File.WriteAllLines(Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "overflow")), "problems.txt"), report);
                yield return UiHarness.Capture("overflow/" + name + "-" + tag);
            }

            foreach (var tab in new[] { HallTab.Descend, HallTab.Family, HallTab.Armory, HallTab.Manor, HallTab.Codex, HallTab.Feats, HallTab.Curses })
            {
                hall.Select(tab);
                yield return UiHarness.Wait(1.0f);
                yield return Shot("hall-" + tab.ToString().ToLowerInvariant());
            }

            hall.Select(HallTab.Armory);
            yield return UiHarness.Wait(0.4f);
            hall.ArmoryPage.Pick(ArmoryPage.Shelf.Shrine);
            yield return UiHarness.Wait(0.8f);
            yield return Shot("armory-shrine");
            hall.ArmoryPage.Pick(ArmoryPage.Shelf.Gear);
            yield return UiHarness.Wait(0.5f);
            var shiny = c.Progression.Gear.Find(GearItem.KeyOf("bone-handled-axe", GearRarity.Legendary, true));
            if (shiny != null)
            {
                hall.ArmoryPage.Sheet.Open(shiny);
                yield return UiHarness.Wait(0.6f);
                yield return Shot("gear-sheet");
                hall.ArmoryPage.Sheet.Close();
                yield return UiHarness.Wait(0.3f);
            }

            hall.Select(HallTab.Codex);
            yield return UiHarness.Wait(0.6f);
            var codex = hall.CodexPage;
            string section = codex.SectionIds.FirstOrDefault(id => codex.Entries(id).Count > 0);
            if (section != null && codex.OpenEntry(codex.Entries(section)[0].Key))
            {
                yield return UiHarness.Wait(0.8f);
                yield return Shot("codex-sheet");
                codex.CloseSheet();
                yield return UiHarness.Wait(0.3f);
            }

            hall.Select(HallTab.Family);
            yield return UiHarness.Wait(0.5f);
            hall.FamilyPage.OpenCard(c.Progression.Bloodline.Current);
            yield return UiHarness.Wait(0.9f);
            yield return Shot("heir-card");
            hall.FamilyPage.CloseCard();
            yield return UiHarness.Wait(0.3f);

            hall.Select(HallTab.Descend);
            yield return UiHarness.Wait(0.5f);
            hall.DescendPage.OpenToday();
            yield return UiHarness.Wait(0.9f);
            yield return Shot("today");
            hall.DescendPage.TodaySheet.Hide();
            yield return UiHarness.Wait(0.3f);
            c.Progression.Pact.Opened = true;
            hall.DescendPage.Refresh();
            hall.DescendPage.OpenPact();
            yield return UiHarness.Wait(0.9f);
            yield return Shot("pact");
            hall.DescendPage.PactSheet.Close();
            yield return UiHarness.Wait(0.3f);

            c.Settings.Show(true, false, true, true, false);
            yield return UiHarness.Wait(0.6f);
            yield return Shot("settings");
            c.Settings.Music.Show(c.Sound.Music, string.Empty);
            yield return UiHarness.Wait(0.6f);
            yield return Shot("music");
            c.Settings.Music.Close();
            c.Settings.Close();
            yield return UiHarness.Wait(0.3f);

            c.HouseName.Show(c.Progression, new GaliosDen.Core.Randomness.SeededRandom(3), false);
            yield return UiHarness.Wait(0.8f);
            yield return Shot("house-name");
            c.HouseName.Close();
            yield return UiHarness.Wait(0.3f);

            // A fall: the summary, the chronicle, the picker.
            var heir = c.Progression.Bloodline.Current;
            var fall = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 11, GoldCarried = 640, KillerName = "The Hexmother" };
            fall.Stats.Kills = 23;
            if (c.Progression.NeedsHeir)
            {
                if (c.Progression.Bloodline.PendingOffer == null || c.Progression.Bloodline.PendingOffer.Count == 0) c.Progression.OfferChildren(new GaliosDen.Core.Randomness.SeededRandom(5));
                c.Progression.ChooseHeir(0);
            }

            heir = c.Progression.Bloodline.Current;
            var summary = c.Progression.Record(fall);

            hall.Hide();
            c.Summary.Show(new RunEnd { Escaped = false, Floor = 11, GoldCarried = 640, Kills = 23, Killer = "The Hexmother", Mode = GameModeId.Bloodline }, summary, heir);
            yield return UiHarness.Wait(3.2f);
            yield return Shot("run-summary");
            c.Summary.Hide();
            hall.ShowGrowth(summary.Chronicle);
            yield return UiHarness.Wait(2.4f);
            yield return Shot("chronicle");
            hall.Chronicle.Close();
            yield return UiHarness.Wait(0.6f);
            UiHarness.Find("Hall/MeetChildren").GetComponent<CarvedButton>().Press();
            yield return UiHarness.Wait(2.2f);
            yield return Shot("picker");
            c.Picker.Choose();
            yield return UiHarness.Wait(1.6f);

            // Below: the HUD, the gate, an event card, the pause.
            hall.PressDescend();
            yield return UiHarness.Wait(3.0f);
            c.Hud.SetFocus(3, 5);
            yield return Shot("hud");
            c.Gate.Show(4, 1260, 64, 120, "The Bone Colossus", 2, 3);
            yield return UiHarness.Wait(0.9f);
            yield return Shot("gate");
            c.Gate.Hide();
            var run = new Run(new RunSetup(SimFamilies.Profile(HeroClassId.Knight), 11) { StartFloor = 14 });
            c.Events.Show(run.Preview(DenEventCatalog.All[0].Id));
            yield return UiHarness.Wait(0.9f);
            yield return Shot("event");
            c.Events.Close();
            yield return UiHarness.Wait(0.3f);

            c.Credits.Show(c.Progression, CreditsKind.Replay);
            yield return UiHarness.Wait(6f);
            yield return Shot("credits");
        }
    }
}
