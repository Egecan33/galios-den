using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>"SHARE" on the run summary: the picture, the sheet that shows it first, and what each device does with it.</summary>
    public sealed class ShareTests
    {
        [TearDown]
        public void TearDown()
        {
            DeviceFiles.Override = null;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static IEnumerator Summary(bool escaped, string language, string house = "Hartwell")
        {
            UiHarness.Language = language;
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 6, false, 11);
                UiShot.SendSomebody(family);
                family.RenameHouse(house);
                ArmoryTests.Stock(family, 20000);
                family.Receive(GearItem.Create("bone-handled-axe", GearRarity.Legendary, 0, true));
                family.EquipBest();
            });
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var c = UiHarness.Context;
            var family2 = c.Progression;
            UiShot.SendSomebody(family2);
            var heir = family2.Bloodline.Current;
            c.Hero.Rebuild(heir.Class, heir.Genes, heir.Look);
            c.Hero.Wear(family2.Gear.Loadout);
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = escaped ? RunOutcome.Escaped : RunOutcome.Fallen, Floor = 11, GoldCarried = 640, KillerName = escaped ? null : "The Hexmother" };
            report.Stats.Kills = 23;
            var summary = family2.Record(report);
            c.Hall.Hide();
            c.Summary.Show(new RunEnd { Escaped = escaped, Floor = 11, GoldCarried = 640, Kills = 23, Killer = escaped ? null : "The Hexmother", Mode = GameModeId.Bloodline }, summary, heir);
        }

        [UnityTest]
        public IEnumerator The_picture_shows_the_heir_and_goes_out_only_after_a_second_tap([Values(true, false)] bool escaped)
        {
            var device = new BackupTests.FakeDevice();
            DeviceFiles.Override = device;
            yield return Summary(escaped, "en");
            var c = UiHarness.Context;
            int lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
            int cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Assert.That(c.Share.Open, Is.False, "never by itself");
            c.Summary.ShareButton.Press();
            yield return null;
            Assert.That(c.Share.Open, Is.True);
            Assert.That(device.Picture, Is.Null, "the player sees it first");
            var picture = c.Share.Picture;
            Assert.That((picture.width, picture.height), Is.EqualTo((RunPicture.Width, RunPicture.Height)));
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery")));

            // The heir is really there: the middle is lit in many colours, not one flat dusk.
            var middle = picture.GetPixels(390, 700, 300, 300);
            var tones = new HashSet<int>(middle.Select(p => (int)(p.r * 15) * 256 + (int)(p.g * 15) * 16 + (int)(p.b * 15)));
            Assert.That(tones.Count, Is.GreaterThan(40), "no heir in the picture");

            c.Share.Send();
            Assert.That(device.Picture, Is.Not.Null.And.Length.LessThan(900 * 1024));
            Assert.That((device.Picture[0], device.Picture[1]), Is.EqualTo(((byte)0xFF, (byte)0xD8)), "a JPEG");
            Assert.That(device.FileName, Is.EqualTo("gabalios-den-hartwell-floor-11-year-" + (c.Progression.Year - c.Summary.YearsSince) + ".jpg"));
            c.Share.Close();
            yield return null;
            yield return null;
            Assert.That(c.Share.Picture, Is.Null, "the picture is not kept");
            Assert.That(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length, Is.EqualTo(lights), "a light was left behind");
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(cameras), "a camera was left behind");
            Assert.That(c.Summary.Visible, Is.True);
        }

        [UnityTest]
        public IEnumerator Without_a_share_sheet_the_picture_is_saved_and_the_place_is_named()
        {
            DeviceFiles.Override = new BackupTests.FakeDevice { SharesPictures = false, PictureResult = DeviceResult.Done, PictureAt = "/somewhere/Pictures/den.jpg" };
            yield return Summary(false, "en");
            var c = UiHarness.Context;
            c.Summary.ShareButton.Press();
            yield return null;
            Assert.That(c.Share.SendButton.Label.text, Is.EqualTo("SAVE PICTURE"));
            c.Share.Send();
            Assert.That(c.Share.Status, Does.Contain("/somewhere/Pictures/den.jpg"));
        }

        [UnityTest]
        public IEnumerator Where_a_picture_can_go_nowhere_there_is_no_button()
        {
            DeviceFiles.Override = new BackupTests.FakeDevice { TakesPictures = false };
            yield return Summary(true, "en");
            Assert.That(UiHarness.Context.Summary.ShareButton, Is.Null);
            Assert.That(UiHarness.Context.Summary.ContinueButton.Rect.sizeDelta.x, Is.EqualTo(860f));
        }

        [UnityTest]
        public IEnumerator The_summary_and_the_picture_fit_every_screen([Values("en", "tr", "de", "es")] string language)
        {
            DeviceFiles.Override = new BackupTests.FakeDevice();
            yield return Summary(language == "tr", language, "Yıldırımoğulları");
            var c = UiHarness.Context;
            var problems = new List<string>();
            foreach (var (width, height) in new[] { (780, 1328), (780, 1688), (1080, 1920) })
            {
                yield return UiHarness.Resolution(width, height);
                yield return UiHarness.Wait(2.2f);
                c.Summary.Skip();
                yield return UiHarness.Wait(0.3f);
                yield return UiHarness.Capture($"keep-summary-{language}-{width}x{height}");
                problems.AddRange(UiHarness.Problems("RunSummary", new[] { "Continue", "Share", "Numbers" }).Select(p => $"summary {width}x{height}: {p}"));
                problems.AddRange(UiHarness.TextProblems(c.Summary.transform, 23f).Where(p => p.StartsWith("Continue") || p.StartsWith("Share")));
                c.Summary.ShareButton.Press();
                yield return UiHarness.Wait(0.4f);
                yield return UiHarness.Capture($"keep-share-{language}-{width}x{height}");
                problems.AddRange(UiHarness.Problems("Share run/Card", new[] { "Picture", "Status", "Send", "Close" }).Select(p => $"sheet {width}x{height}: {p}"));
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", $"keep-picture-{language}.png")), c.Share.Picture.EncodeToPNG());
                c.Share.Close();
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }
    }
}
