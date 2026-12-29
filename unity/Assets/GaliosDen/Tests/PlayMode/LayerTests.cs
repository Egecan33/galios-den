using System.Collections;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The order the full-screen layers are drawn in: a screen never climbs over the overlay (sheets, lesson cards,
    /// toasts) or over the fade to black, whichever screens were opened before.
    /// </summary>
    public sealed class LayerTests
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        private static void AssertUnderOverlayAndFade(string screen, string when)
        {
            var root = UiHarness.Find(screen).transform;
            var overlay = UiHarness.Context.Ui.Overlay;
            var fader = UiHarness.Context.Fader.transform;
            Assert.That(root.parent, Is.SameAs(overlay.parent));
            Assert.That(fader.parent, Is.SameAs(overlay.parent));
            Assert.That(overlay.GetSiblingIndex(), Is.GreaterThan(root.GetSiblingIndex()), when + ": lessons and toasts are drawn under " + screen);
            Assert.That(fader.GetSiblingIndex(), Is.GreaterThan(overlay.GetSiblingIndex()), when + ": the fade to black is drawn under the sheets");
            Assert.That(fader.GetSiblingIndex(), Is.GreaterThan(UiHarness.Find("TipChip").transform.GetSiblingIndex()), when + ": the fade to black is drawn under the tip");
        }

        [UnityTest]
        public IEnumerator A_tap_area_without_a_picture_of_its_own_is_never_seen()
        {
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 3, false));
            yield return UiHarness.Resolution(1080, 1920);
            var chip = UiHarness.Find("TipChip").GetComponent<GaliosDen.Game.UI.TipChip>().Rect.GetComponent<UnityEngine.UI.Image>();
            Assert.That(chip.raycastTarget, Is.True, "the tip can be tapped");
            var white = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Select(b => b.GetComponent<UnityEngine.UI.Image>())
                .Where(i => i != null && i.sprite == null && i.material == i.defaultMaterial && i.color == Color.white)
                .Select(i => i.transform.parent.name + "/" + i.name);
            Assert.That(white, Is.Empty, "a white sheet behind the drawing, seen at its round corners");
        }

        [UnityTest]
        public IEnumerator The_summary_the_picker_and_the_credits_stay_under_lessons_toasts_and_the_fade()
        {
            yield return UiHarness.Load(family => UiHarness.SeedHistory(family, 3, false));
            yield return UiHarness.Resolution(1080, 1920);
            var c = UiHarness.Context;

            c.Summary.Show(new RunEnd { Escaped = false, Floor = 6, GoldCarried = 310, Kills = 21, Killer = "The Hexmother", Mode = GaliosDen.Core.Modes.GameModeId.Bloodline },
                null, c.Progression.Bloodline.Current);
            yield return UiHarness.Wait(0.3f);
            AssertUnderOverlayAndFade("RunSummary", "with the summary up");
            c.Summary.Hide();

            var people = c.Progression.Candidates;
            if (people.Count > 0)
            {
                c.Picker.ShowLiving(c.Progression, people, people[0]);
                yield return UiHarness.Wait(0.3f);
                AssertUnderOverlayAndFade("HeirPicker", "with the picker up");
                c.Picker.Hide();
            }

            c.Credits.Show(c.Progression, CreditsKind.Replay, null);
            yield return UiHarness.Wait(0.3f);
            AssertUnderOverlayAndFade("Credits", "with the credits up");
        }
    }
}
