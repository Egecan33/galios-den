using System;
using System.Collections;
using System.IO;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The faces of the Hall's front page at phone size: a new family with its
    /// modes still locked, a mode that states its rules, the Daily Den, the
    /// pact's bar, and a descent that waits. Written to unity/Gallery/ui
    /// (gitignored). Only runs when GALIOS_GALLERY is set.
    /// </summary>
    public sealed class HallFrontGallery
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest, Timeout(120000)]
        public IEnumerator Front([Values("fresh", "rush", "daily", "pact", "waiting")] string face, [Values("en-664", "tr-664", "de-844")] string at)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the screens.");
            UiHarness.Language = at.Substring(0, 2);
            ulong seed = UiShot.SeedWithGoodEyes();
            yield return UiHarness.Load(family =>
            {
                if (face == "fresh") return;
                UiHarness.SeedHistory(family, 6, false, seed);
                family.Pact.Opened = face == "pact";
            });
            yield return UiHarness.Resolution(780, int.Parse(at.Substring(3)) * 2);
            yield return UiHarness.Wait(0.8f);
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            if (face == "rush") page.Choose(GameModeId.BossRush);
            if (face == "daily") page.Choose(GameModeId.DailyDen);
            if (face == "waiting")
            {
                var snapshot = new Run(RunSetup.ForFamily(c.Progression, GameModeId.Bloodline, 7)).Snapshot(RunPending.Start);
                snapshot.resumes = 2;
                page.SetWaiting(snapshot, c.Progression.Bloodline.Current);
            }

            yield return UiHarness.Wait(0.8f);
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "ui")));
            yield return UiHarness.Capture("ui/front-" + face + "-" + at);
            Assert.That(UiHarness.TextProblems(UiHarness.Find("Hall").transform, UiSpace.MinText - 4f), Is.Empty);
        }
    }
}
