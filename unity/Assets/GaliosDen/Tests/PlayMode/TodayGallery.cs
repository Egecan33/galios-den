using System;
using System.Collections;
using System.IO;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The Today sheet's five pages and the Armory's tabs at phone size, in two
    /// languages. Written to unity/Gallery/ui (gitignored). Only runs when
    /// GALIOS_GALLERY is set.
    /// </summary>
    public sealed class TodayGallery
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest, Timeout(180000)]
        public IEnumerator Sheets([Values("en-844", "tr-664")] string at)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the screens.");
            UiHarness.Language = at.Substring(0, 2);
            ulong seed = UiShot.SeedWithGoodEyes();
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 6, false, seed);
                ArmoryTests.Stock(family);
            });
            yield return UiHarness.Resolution(780, int.Parse(at.Substring(3)) * 2);
            yield return UiHarness.Wait(0.8f);
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "ui")));
            var hall = UiHarness.Context.Hall;
            hall.DescendPage.OpenToday();
            var sheet = hall.DescendPage.TodaySheet;
            sheet.LessonsOn = false;
            foreach (TodaySheet.Page page in Enum.GetValues(typeof(TodaySheet.Page)))
            {
                sheet.Select(page, true);
                if (page == TodaySheet.Page.Boards) sheet.Buttons["BoardCLASS"].Press();
                yield return UiHarness.Wait(1f);
                yield return UiHarness.Capture("ui/today-" + page.ToString().ToLowerInvariant() + "-" + at);
            }

            sheet.Hide();
            hall.Select(HallTab.Armory);
            yield return UiHarness.Wait(0.8f);
            yield return UiHarness.Capture("ui/today-armory-" + at);
        }
    }
}
