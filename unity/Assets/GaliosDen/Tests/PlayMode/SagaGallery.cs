using System;
using System.Collections;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>Pictures of the story in the runs, at the phone sizes the game is judged at; also the text-fit rule for each of them.</summary>
    public sealed class SagaGallery
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static void Size(string at, out int width, out int height)
        {
            width = 780;
            height = 1688;
            if (at.EndsWith("664")) height = 1328;
            if (at.EndsWith("1920"))
            {
                width = 1080;
                height = 1920;
            }
        }

        private static void House(Progression family)
        {
            family.TutorialDone = true;
            UiHarness.SeedHistory(family, 6, false);
            // One of the house fell to each of the first two bosses.
            foreach (var (killer, floor) in new[] { (BossId.Hexmother, 6), (BossId.Galio, 3) })
            {
                family.Record(new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = floor, GoldCarried = 90, KillerName = BossCatalog.Get(killer).Name });
                family.OfferChildren(new SeededRandom(9));
                family.ChooseHeir(0);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Speech(
            [Values("galio", "hexmother", "colossus", "knight", "keeper", "ultimate", "shade", "phase", "fall", "beaten")] string who,
            [Values("en-844", "tr-664", "de-664", "tr-1920")] string at)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the pictures.");
            UiHarness.Language = at.Substring(0, 2);
            yield return UiHarness.Load(House);
            Size(at, out int width, out int height);
            yield return UiHarness.Resolution(width, height);
            yield return UiHarness.Wait(0.6f);
            UiHarness.Context.Hall.PressDescend();
            var director = GameDirector.Current;
            yield return GearDenTests.Until(() => director.Run != null && director.Presenter.Enemy != null, 15f);

            var family = UiHarness.Context.Progression;
            Encounter encounter;
            switch (who)
            {
                case "hexmother":
                case "beaten":
                    encounter = SagaTests.BossEncounter(BossId.Hexmother, 6);
                    break;
                case "colossus": encounter = SagaTests.BossEncounter(BossId.Colossus, 9); break;
                case "knight": encounter = SagaTests.BossEncounter(BossId.ShadeKnight, 12); break;
                case "keeper": encounter = SagaTests.BossEncounter(BossId.FirstKeeper, 15); break;
                case "ultimate": encounter = SagaTests.BossEncounter(BossId.UltimateGalio, 18); break;
                case "shade":
                    var fallen = family.Bloodline.All.Last(p => p.Fate == HeirFate.Fell);
                    encounter = new Encounter(4, FourthSlot.Slot, 1, new StandardEnemy(EnemyCatalog.FallenKin(fallen), 4, 1, new SeededRandom(3)), 5);
                    encounter.UseShadeMoves(fallen, 4);
                    break;
                default: encounter = SagaTests.BossEncounter(BossId.Galio, 3); break;
            }

            SagaTests.Meet(encounter);
            var plate = UiHarness.Context.Speech;
            if (who == "phase" || who == "fall" || who == "beaten")
            {
                yield return UiHarness.Wait(1.9f);
                director.Presenter.Speech.Clear();
                // This house has beaten the gatekeeper: they keep their word for the last turn.
                if (who == "phase") SagaTests.Play("OnPhase", encounter.PhaseCount);
                else if (who == "fall") SagaTests.Play("Fall");
                else SagaTests.Play("Defeat");
            }

            yield return GearDenTests.Until(() => plate.Showing, 3f);
            Assert.That(plate.Showing, Is.True, "nobody spoke");
            // The entrance as the player sees it early, then the line in full.
            if (at == "en-844" && who == "galio") yield return UiHarness.Capture("saga/speech-" + who + "-early");
            yield return UiHarness.Wait(1.15f);
            Assert.That(plate.Showing, Is.True, "the line was gone in a second");
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Application.dataPath, "..", "Gallery", "saga"));
            yield return UiHarness.Capture("saga/speech-" + who + "-" + at);
            Assert.That(UiHarness.TextProblems(plate.transform), Is.Empty);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Screens(
            [Values("shelf", "page", "gap", "summary", "leaf", "picker", "chronicle", "gate")] string screen,
            [Values("en-844", "tr-664", "de-664", "tr-1920")] string at)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the pictures.");
            UiHarness.Language = at.Substring(0, 2);
            yield return UiHarness.Load(family =>
            {
                House(family);
                if (screen != "summary" && screen != "leaf")
                    for (int n = 4; n <= 14; n++) if (n != 9) family.Story.AddPage(n);
            });
            Size(at, out int width, out int height);
            yield return UiHarness.Resolution(width, height);
            yield return UiHarness.Wait(0.8f);
            var c = UiHarness.Context;
            var family = c.Progression;
            Transform root = c.Ui.Overlay.root;
            switch (screen)
            {
                case "shelf":
                case "page":
                case "gap":
                    c.Hall.Select(HallTab.Codex);
                    yield return UiHarness.Wait(0.5f);
                    var codex = c.Hall.CodexPage;
                    var entries = codex.Entries(CodexLedgerShelf.Id);
                    Assert.That(codex.OpenEntry(entries.First(e => e.Known == (screen != "gap") && (screen == "gap" || e.Key == "ledger:05")).Key), Is.True);
                    yield return UiHarness.Wait(0.9f);
                    if (screen == "shelf")
                    {
                        codex.Sheet.Close(true);
                        foreach (string id in codex.SectionIds) codex.SetOpen(id, id == CodexLedgerShelf.Id);
                        yield return UiHarness.Wait(0.4f);
                        var view = codex.Scroll.viewport;
                        float above = UiHarness.LocalRect(codex.Scroll.content, (RectTransform)codex.Header(CodexLedgerShelf.Id).transform).yMax;
                        codex.Scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01((codex.Scroll.content.rect.yMax - above) / Mathf.Max(1f, codex.Scroll.content.rect.height - view.rect.height));
                        yield return UiHarness.Wait(0.5f);
                    }

                    break;
                case "gate":
                    c.Hall.Hide();
                    c.Gate.Show(2, 340, 80, 120, BossCatalog.Get(BossId.Galio).Name, 0, 3);
                    var line = FamilyEcho.AtTheDoor(family, BossId.Galio, family.Bloodline.Current);
                    Assert.That(line, Is.Not.Null, "nobody of this house fell at that door");
                    GameDirector.Current.Presenter.Speech.Remember(line);
                    yield return UiHarness.Wait(1.6f);
                    break;
                default:
                    var heir = family.Bloodline.Current;
                    var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 6, GoldCarried = 420, KillerName = BossCatalog.Get(BossId.Hexmother).Name };
                    report.Stats.BossesDefeated.Add(BossId.Galio);
                    report.Stats.EnemiesMet.Add(BossCatalog.Get(BossId.Colossus).EnemyId);
                    report.Stats.Kills = 21;
                    var summary = family.Record(report);
                    c.Hall.Hide();
                    if (screen == "summary" || screen == "leaf")
                    {
                        c.Summary.Show(new RunEnd { Escaped = false, Floor = 6, Killer = BossCatalog.Get(BossId.Hexmother).Name }, summary, heir);
                        yield return UiHarness.Wait(3.2f);
                        Assert.That(c.Summary.PageRow, Is.Not.Null, "no page was found");
                        if (screen == "leaf")
                        {
                            c.Summary.ReadPage(LedgerPages.Find(at.StartsWith("en") ? 19 : 15));
                            yield return UiHarness.Wait(0.6f);
                        }

                        break;
                    }

                    c.Hall.Show(HallTab.Family);
                    c.Hall.ShowGrowth(summary.Chronicle);
                    yield return UiHarness.Wait(1.8f);
                    if (screen == "chronicle") break;
                    c.Hall.Chronicle.Close();
                    yield return UiHarness.Wait(0.5f);
                    UiHarness.Find("Hall/MeetChildren").GetComponent<CarvedButton>().Press();
                    yield return UiHarness.Wait(1.8f);
                    // Somebody who has something to say about the last to fall.
                    for (int i = 0; i < family.Candidates.Count; i++)
                    {
                        c.Picker.Select(i, false);
                        yield return null;
                    }

                    yield return UiHarness.Wait(0.4f);
                    break;
            }

            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Application.dataPath, "..", "Gallery", "saga"));
            yield return UiHarness.Capture("saga/" + screen + "-" + at);
            if (screen == "page" || screen == "gap") root = c.Hall.CodexPage.Sheet.Panel;
            float floor = (UiSpace.MinText - 0.6f) * 1080f / ((RectTransform)c.Ui.Overlay.root).rect.width;
            if (screen == "leaf") root = c.Summary.PageSheet.transform;
            Assert.That(UiHarness.TextProblems(root, screen == "shelf" || screen == "picker" ? 20f : floor), Is.Empty);
        }
    }
}
