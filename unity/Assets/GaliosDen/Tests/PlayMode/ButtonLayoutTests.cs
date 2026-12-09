using System.Collections;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// A button's icon stands left of its words, never on them. Most screens are
    /// built while hidden, where a label cannot measure itself yet: the pause panel
    /// and the floor-end choice used to show the icon in the middle of the text.
    /// </summary>
    public sealed class ButtonLayoutTests
    {
        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator An_icon_never_sits_on_its_buttons_words()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var c = UiHarness.Context;
            Assert.That(c, Is.Not.Null, "the game did not start");

            // Both are built hidden; the floor-end choice also rewrites its labels before it shows.
            c.Gate.Show(1, 6, 100, 100, null, 0);
            c.Pause.Show();
            yield return null;
            yield return null;

            int seen = 0;
            var corners = new Vector3[4];
            foreach (var button in Object.FindObjectsByType<CarvedButton>(FindObjectsSortMode.InstanceID))
            {
                var icon = button.IconRect;
                var label = button.Label;
                if (icon == null || label == null || string.IsNullOrEmpty(label.text)) continue;
                label.ForceMeshUpdate();
                icon.GetWorldCorners(corners);
                float iconRight = corners[2].x;
                float textLeft = label.transform.TransformPoint(label.textBounds.min).x;
                float pixel = Mathf.Abs(label.transform.lossyScale.x);
                Assert.That(iconRight, Is.LessThanOrEqualTo(textLeft - 4f * pixel),
                    $"the icon of '{button.name}' ({label.text}) overlaps its text");
                button.GetComponent<RectTransform>().GetWorldCorners(corners);
                icon.GetWorldCorners(_iconCorners);
                Assert.That(_iconCorners[0].x, Is.GreaterThanOrEqualTo(corners[0].x), $"the icon of '{button.name}' leaves the button");
                seen++;
            }

            Assert.That(seen, Is.GreaterThanOrEqualTo(4), "pause and floor-end buttons were not checked");
        }

        private readonly Vector3[] _iconCorners = new Vector3[4];
    }
}
