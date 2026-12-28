using System;
using System.Collections;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Renders every menu to unity/Gallery (gitignored) for review: the Hall
    /// tabs over a family with six generations behind it, the story card,
    /// settings, the run summary, the lineage moment, the picker and the HUD.
    /// Only runs when GALIOS_GALLERY is set, so CI stays fast.
    /// </summary>
    public sealed class GalleryCapture
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest]
        public IEnumerator Capture_the_menus()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the gallery.");

            // An heir who sees colours: a Colorblind one turns every Hall page grey (UiShot has that picture as "blind").
            ulong seed = UiShot.SeedWithGoodEyes();
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 6, false, seed);
                UiShot.SendSomebody(family);
            });
            yield return UiHarness.Resolution(1080, 1920);
            yield return UiHarness.Wait(1.4f);
            var c = UiHarness.Context;
            var hall = c.Hall;

            yield return UiHarness.Capture("hall-descend");
            hall.DescendPage.Choose(GameModeId.DailyDen);
            yield return UiHarness.Wait(0.5f);
            yield return UiHarness.Capture("hall-descend-daily");
            hall.DescendPage.Choose(GameModeId.Bloodline);

            foreach (var tab in new[] { HallTab.Family, HallTab.Manor, HallTab.Codex, HallTab.Feats, HallTab.Curses })
            {
                hall.Select(tab);
                yield return UiHarness.Wait(0.9f);
                yield return UiHarness.Capture("hall-" + tab.ToString().ToLowerInvariant());
            }

            hall.Select(HallTab.Family);
            yield return UiHarness.Wait(0.5f);
            hall.FamilyPage.OpenCard(c.Progression.Bloodline.Current);
            yield return UiHarness.Wait(0.9f);
            yield return UiHarness.Capture("heir-card");
            hall.FamilyPage.CloseCard();

            c.Settings.Show(true, false);
            yield return UiHarness.Wait(0.6f);
            yield return UiHarness.Capture("settings");
            c.Settings.Close();
            yield return UiHarness.Wait(0.3f);

            // A fall: the summary, the lineage moment, the picker.
            var heir = c.Progression.Bloodline.Current;
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 11, GoldCarried = 640, KillerName = "The Hexmother" };
            report.Stats.Kills = 23;
            var summary = c.Progression.Record(report);
            hall.Hide();
            c.Summary.Show(new RunEnd { Escaped = false, Floor = 11, GoldCarried = 640, Kills = 23, Killer = "The Hexmother", Mode = GameModeId.Bloodline }, summary, heir);
            yield return UiHarness.Wait(3.2f);
            yield return UiHarness.Capture("run-summary");
            c.Summary.Hide();

            hall.ShowGrowth(summary.Chronicle);
            yield return UiHarness.Wait(2.4f);
            yield return UiHarness.Capture("family-chronicle");
            hall.Chronicle.Close();
            yield return UiHarness.Wait(0.6f);
            yield return UiHarness.Capture("family-growth");

            UiHarness.Find("Hall/MeetChildren").GetComponent<CarvedButton>().Press();
            yield return UiHarness.Wait(2.2f);
            yield return UiHarness.Capture("heir-picker");
            c.Picker.Select(0, false);
            yield return UiHarness.Wait(0.8f);
            yield return UiHarness.Capture("heir-picker-first");

            // Choose, then descend for the HUD.
            c.Picker.Choose();
            yield return UiHarness.Wait(1.6f);
            yield return UiHarness.Capture("hall-new-heir");
            hall.PressDescend();
            yield return UiHarness.Wait(3.0f);
            c.Hud.SetFocus(3, 5);
            var cls = c.Progression.Bloodline.Current.ClassInfo;
            c.Hud.SetAbility(cls.Id, cls.AbilityName, 1f);
            yield return UiHarness.Wait(0.5f);
            yield return UiHarness.Capture("hud");

            // A tall phone.
            yield return UiHarness.Resolution(1080, 2340);
            yield return UiHarness.Wait(0.4f);
            yield return UiHarness.Capture("hud-tall");
            Assert.Pass("Gallery written to unity/Gallery");
        }
    }
}
