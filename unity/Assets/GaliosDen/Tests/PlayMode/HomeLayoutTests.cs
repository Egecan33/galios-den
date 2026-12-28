using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Layout checks for the Hall (the home screen) and the heir picker at
    /// 1080x1920 and on a tall phone (1080x2340): no control overlaps
    /// another or leaves the screen, and the vignette frames the whole screen.
    /// </summary>
    public sealed class HomeLayoutTests
    {
        /// <summary>
        /// Text here must not be cut or spill out of its box. Small captions (the Hall's kickers, chips and tree
        /// labels sit at 16 to 24 units on purpose) are listed by the overflow gallery instead of failing here.
        /// </summary>
        private const float OverflowOnly = 0f;

        private static readonly string[] HallControls =
        {
            "Header/Crest", "Header/Settings", "Header/Title", "Header/Wallet", "Header/Generation",
            "Content/Descend/HeirCard", "Content/Descend/Modes", "Content/Descend/TodayBanner", "TabBar",
        };

        /// <summary>The smallest tab label, in pixels on a screen 1080 wide (11 CSS px at 390).</summary>
        private const float MinTabLabelPx = 30f;

        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest]
        public IEnumerator Vignette_covers_the_whole_screen()
        {
            yield return UiHarness.Load(null);
            var vignette = UiHarness.Find("Vignette").GetComponent<Image>();
            Assert.That(vignette.preserveAspect, Is.False,
                "A square vignette with preserved aspect draws as a dark square in the middle of a portrait screen.");
        }

        [UnityTest]
        public IEnumerator Hall_controls_do_not_overlap_at_1080x1920() => HallAt(1080, 1920);

        [UnityTest]
        public IEnumerator Hall_controls_do_not_overlap_on_a_tall_phone() => HallAt(1080, 2340);

        [UnityTest]
        public IEnumerator Picker_controls_do_not_overlap_at_1080x1920() => PickerAt(1080, 1920);

        [UnityTest]
        public IEnumerator Picker_controls_do_not_overlap_on_a_tall_phone() => PickerAt(1080, 2340);

        [UnityTest]
        public IEnumerator Hud_stays_at_the_edges_at_1080x1920() => HudAt(1080, 1920);

        [UnityTest]
        public IEnumerator Hud_stays_at_the_edges_on_a_tall_phone() => HudAt(1080, 2340);

        [UnityTest]
        public IEnumerator Hall_controls_do_not_overlap_at_390x664() => HallAt(780, 1328);

        [UnityTest]
        public IEnumerator Hall_controls_do_not_overlap_at_360x640() => HallAt(720, 1280);

        [UnityTest]
        public IEnumerator Picker_controls_do_not_overlap_at_390x664() => PickerAt(780, 1328);

        [UnityTest]
        public IEnumerator Picker_controls_do_not_overlap_at_360x640() => PickerAt(720, 1280);

        [UnityTest]
        public IEnumerator Hud_stays_at_the_edges_at_390x664() => HudAt(780, 1328);

        [UnityTest]
        public IEnumerator Hud_stays_at_the_edges_at_360x640() => HudAt(720, 1280);

        // ---------- The same screens in every translated language ----------

        private static readonly string[] Translated = { "tr", "de", "es", "it", "pt", "fr" };

        private static readonly int[][] PhoneSizes = { new[] { 780, 1688 }, new[] { 780, 1328 }, new[] { 720, 1280 }, new[] { 1080, 1920 } };

        /// <summary>Sizes: 0 = 390x844, 1 = 390x664, 2 = 360x640, 3 = 1080x1920.</summary>
        [UnityTest]
        public IEnumerator Hall_fits_in_every_language([ValueSource(nameof(Translated))] string language, [Values(0, 1, 2, 3)] int size)
        {
            UiHarness.Language = language;
            yield return HallAt(PhoneSizes[size][0], PhoneSizes[size][1]);
        }

        /// <summary>Sizes: 0 = 390x844, 1 = 390x664, 2 = 360x640, 3 = 1080x1920.</summary>
        [UnityTest]
        public IEnumerator Picker_fits_in_every_language([ValueSource(nameof(Translated))] string language, [Values(0, 1, 2, 3)] int size)
        {
            UiHarness.Language = language;
            yield return PickerAt(PhoneSizes[size][0], PhoneSizes[size][1]);
        }

        /// <summary>Sizes: 0 = 390x844, 1 = 390x664, 2 = 360x640, 3 = 1080x1920.</summary>
        [UnityTest]
        public IEnumerator Hud_fits_in_every_language([ValueSource(nameof(Translated))] string language, [Values(0, 1, 2, 3)] int size)
        {
            UiHarness.Language = language;
            yield return HudAt(PhoneSizes[size][0], PhoneSizes[size][1]);
        }

        private static readonly string[] HudControls =
        {
            "Pause", "Floor", "Biome", "Pips", "Gold", "Enemy",
            "Crest", "Heir", "HeroBar", "Focus", "HealthPotion", "RagePotion", "Ability",
        };

        /// <summary>
        /// The HUD keeps to a top band and a bottom band: nothing overlaps and
        /// the middle of the screen, where the hero meets the enemy, stays clear.
        /// </summary>
        private static IEnumerator HudAt(int width, int height)
        {
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 2, false));
            yield return UiHarness.Resolution(width, height);
            yield return UiHarness.Wait(0.4f);
            UiHarness.Context.Hall.PressDescend();
            yield return UiHarness.Wait(2.5f);
            var hud = UiHarness.Context.Hud;
            hud.SetFocus(3, 5);
            hud.SetAbility(HeroClassId.Knight, "Bulwark", 1f);
            yield return UiHarness.Wait(0.5f);

            var problems = UiHarness.Problems("HUD", HudControls);
            var space = UiHarness.Find("HUD").GetComponent<RectTransform>();
            var screen = space.rect;
            float clearBottom = screen.yMin + 520f, clearTop = screen.yMax - 480f;
            foreach (var name in HudControls)
            {
                var rect = UiHarness.LocalRect(space, UiHarness.Find("HUD/" + name).GetComponent<RectTransform>());
                if (rect.yMax > clearBottom && rect.yMin < clearTop) problems.Add($"{name} reaches into the middle of the screen ({rect})");
            }

            Assert.That(problems, Is.Empty);
        }

        private static IEnumerator HallAt(int width, int height)
        {
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 4, false);
                // The Pact opens after the Bone Colossus, deeper than the seeded history goes: open it here so the
                // tallest heir card (with its pact bar) is the one measured.
                family.Pact.Opened = true;
            });
            yield return UiHarness.Resolution(width, height);
            yield return UiHarness.Wait(0.6f);

            var problems = UiHarness.Problems("Hall", HallControls);

            // The title's letters, not only its box, must stay between the crest and the settings cog.
            var title = UiHarness.Find("Hall/Header/Title").GetComponent<TMPro.TextMeshProUGUI>();
            title.ForceMeshUpdate();
            if (title.textBounds.size.x > title.rectTransform.rect.width + 1f)
                problems.Add($"the Hall title is {title.textBounds.size.x:0} wide in a {title.rectTransform.rect.width:0} box");

            // The pact is open: its bar sits in the heir card above DESCEND,
            // and the taller card must still clear the mode strip and the Today banner (checked above).
            Assert.That(UiHarness.Context.Hall.DescendPage.PactShown, Is.True, "the seeded family should have the pact open");
            problems.AddRange(UiHarness.Problems("Hall", new[]
            {
                "Content/Descend/HeirCard/Pact", "Content/Descend/HeirCard/Descend", "Content/Descend/HeirCard/Portrait", "Content/Descend/HeirCard/Chips",
            }));
            var tabs = Enumerable.Range(0, 7).Select(i => "TabBar/Tabs/" + UiHarness.Find("Hall/TabBar/Tabs").transform.GetChild(i).name).ToList();
            problems.AddRange(UiHarness.Problems("Hall", tabs));

            // Seven tabs fit: every label whole inside its tab, and every tab a thumb's height (96 px or more on a 1080-wide screen).
            var bar = UiHarness.Find("Hall/TabBar/Tabs").transform;
            var tabRects = new List<RectTransform>();
            for (int i = 0; i < bar.childCount; i++)
            {
                if (bar.GetChild(i).GetComponent<Button>() != null) tabRects.Add((RectTransform)bar.GetChild(i));
            }

            Assert.That(tabRects.Count, Is.EqualTo(System.Enum.GetValues(typeof(HallTab)).Length), "a tab for every page");

            // The gold pill marks the open tab from the first frame: DESCEND, not the middle tab.
            var underline = (RectTransform)bar.Find("Underline");
            var open = tabRects.OrderBy(r => Mathf.Abs(r.anchoredPosition.x - underline.anchoredPosition.x)).First();
            Assert.That(Mathf.Abs(open.anchoredPosition.x - tabRects.Min(r => r.anchoredPosition.x)), Is.LessThan(1f), "the tab pill sits under " + open.name + ", not DESCEND");
            var canvas = (RectTransform)bar.GetComponentInParent<Canvas>().rootCanvas.transform;
            foreach (var tabRect in tabRects)
            {
                // Canvas units, then pixels on a screen 1080 wide.
                float tall = tabRect.rect.height * tabRect.lossyScale.y / canvas.lossyScale.y * 1080f / canvas.rect.width;
                if (tall < 96f) problems.Add($"tab {tabRect.name} is {tall:0} px tall at 1080 wide");
                foreach (var text in tabRect.GetComponentsInChildren<TMPro.TMP_Text>(false))
                {
                    text.ForceMeshUpdate();
                    if (string.IsNullOrEmpty(text.text)) continue;
                    if (text.isTextOverflowing || text.textBounds.size.x > text.rectTransform.rect.width + 1f)
                        problems.Add($"tab {tabRect.name}: \"{text.text}\" is {text.textBounds.size.x:0} wide in a {text.rectTransform.rect.width:0} box");

                    // Readable on a 390-wide phone: at least 30 px on a 1080-wide screen (about 11 CSS px),
                    // and strong enough against the dark bar (the locked Curses tab included).
                    float size = text.fontSize * text.rectTransform.lossyScale.y / canvas.lossyScale.y * 1080f / canvas.rect.width;
                    if (size < MinTabLabelPx) problems.Add($"tab {tabRect.name}: \"{text.text}\" is {size:0.#} px at 1080 wide, under {MinTabLabelPx}");
                    if (text.color.a < 0.65f) problems.Add($"tab {tabRect.name}: \"{text.text}\" is drawn at alpha {text.color.a:0.##}");
                }
            }

            var hall = UiHarness.Context.Hall;
            problems.AddRange(UiHarness.TextProblems(UiHarness.Find("Hall/Header").transform, OverflowOnly));
            problems.AddRange(UiHarness.TextProblems(UiHarness.Find("Hall/Content/Descend").transform, OverflowOnly));
            foreach (var tab in new[] { HallTab.Family, HallTab.Armory, HallTab.Manor, HallTab.Codex, HallTab.Feats, HallTab.Curses })
            {
                hall.Select(tab, true);
                yield return UiHarness.Wait(0.4f);
                problems.AddRange(UiHarness.Problems("Hall", new[] { "Header/Wallet", "Header/Generation", "Content/" + tab, "TabBar" }));
                problems.AddRange(UiHarness.TextProblems(UiHarness.Find("Hall/Content/" + tab).transform, OverflowOnly).Select(p => tab + ": " + p));
            }

            Assert.That(problems, Is.Empty);
        }

        private static IEnumerator PickerAt(int width, int height)
        {
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 3, true));
            yield return UiHarness.Resolution(width, height);
            yield return UiHarness.Wait(0.4f);
            UiHarness.Context.Hall.PressDescend();
            yield return UiHarness.Wait(1.4f); // let the faces finish their pop-in overshoot
            Assert.That(UiHarness.Context.Picker.Visible, Is.True, "A fallen heir's family should open the picker from the Descend button.");

            // The faces scroll sideways in their own strip, however large the family.
            var names = new List<string> { "Kicker", "Title", "Subtitle", "Faces", "Card" };
            var problems = UiHarness.Problems("HeirPicker", names);
            problems.AddRange(UiHarness.Problems("HeirPicker", new[] { "Card/Match", "Card/Choose" }));
            Assert.That(problems, Is.Empty);
        }
    }
}
