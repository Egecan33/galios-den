using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Every den event's card, on a phone (390x844) and a tall 1080x1920 screen:
    /// every choice is on the card, the card is on the screen, each row is in
    /// the card, and no label leaves its row.
    /// </summary>
    public sealed class EventCardLayoutTests
    {
        private const float Slack = 3f;

        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest]
        public IEnumerator Every_event_card_shows_all_its_choices_on_a_phone() => EveryCard(390, 844);

        [UnityTest]
        public IEnumerator Every_event_card_shows_all_its_choices_on_a_tall_screen() => EveryCard(1080, 1920);

        [UnityTest]
        public IEnumerator Every_event_card_shows_all_its_choices_at_390x664() => EveryCard(390, 664);

        [UnityTest]
        public IEnumerator Every_event_card_shows_all_its_choices_at_360x640() => EveryCard(360, 640);

        private static IEnumerator EveryCard(int width, int height)
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(width, height);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;

            var view = UiHarness.Context.Events;
            var canvas = (RectTransform)view.GetComponentInParent<Canvas>().rootCanvas.transform;
            var problems = new List<string>();
            Assert.That(DenEventCatalog.All.Count, Is.EqualTo(10));

            foreach (var info in DenEventCatalog.All)
            {
                // A run on a deep floor writes the longest stakes ("45 * floor" gold and the like).
                var run = new Run(new RunSetup(SimFamilies.Profile(HeroClassId.Knight), 11) { StartFloor = 14 });
                var card = run.Preview(info.Id);
                Assert.That(card.Options.Count, Is.EqualTo(info.Choices.Count), info.Title + " deals fewer choices than it has");

                view.Show(card);
                yield return UiHarness.Wait(0.9f);
                Canvas.ForceUpdateCanvases();

                string name = info.Title + " at " + width + "x" + height;
                Assert.That(view.ChoiceCount, Is.EqualTo(info.Choices.Count), name + " shows " + view.ChoiceCount + " of its " + info.Choices.Count + " choices");
                var panel = (RectTransform)view.transform.Find("Panel");
                Inside(panel, canvas, name + ": the card", problems);
                for (int i = 0; i < info.Choices.Count; i++)
                {
                    Assert.That(view.ChoiceLabel(i), Is.EqualTo(info.Choices[i].Label), name);
                    var row = (RectTransform)panel.Find("Choice" + i);
                    Assert.That(row != null && row.gameObject.activeInHierarchy, Is.True, name + ": \"" + info.Choices[i].Label + "\" is not on the card");
                    Assert.That(row.GetComponent<CanvasGroup>().alpha, Is.GreaterThan(0.4f), name + ": \"" + info.Choices[i].Label + "\" is invisible");
                    Inside(row, panel, name + ": \"" + info.Choices[i].Label + "\"", problems);
                    Inside(row, canvas, name + ": \"" + info.Choices[i].Label + "\" on the screen", problems);
                    foreach (var text in row.GetComponentsInChildren<TMP_Text>(false))
                    {
                        if (string.IsNullOrEmpty(text.text)) continue;
                        text.ForceMeshUpdate(true);
                        if (text.overflowMode == TextOverflowModes.Overflow && text.isTextOverflowing) problems.Add(name + ": " + text.name + " \"" + text.text + "\" overflows");
                        if (text.textInfo.characterCount > 0) TextInside(text, row, name, problems);
                    }
                }

                view.Close();
                yield return UiHarness.Wait(0.3f);
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems.Take(30)));
        }

        /// <summary>Notes when <paramref name="rect"/>'s corners leave <paramref name="frame"/>.</summary>
        private static void Inside(RectTransform rect, RectTransform frame, string what, List<string> problems)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var box = frame.rect;
            foreach (var corner in corners)
            {
                var p = frame.InverseTransformPoint(corner);
                if (p.x < box.xMin - Slack || p.x > box.xMax + Slack || p.y < box.yMin - Slack || p.y > box.yMax + Slack)
                {
                    problems.Add(what + " leaves " + frame.name + " (" + p + " outside " + box + ")");
                    return;
                }
            }
        }

        private static void TextInside(TMP_Text text, RectTransform row, string what, List<string> problems)
        {
            var bounds = text.textBounds;
            var min = row.InverseTransformPoint(text.rectTransform.TransformPoint(bounds.min));
            var max = row.InverseTransformPoint(text.rectTransform.TransformPoint(bounds.max));
            var r = row.rect;
            if (min.x < r.xMin - Slack || max.x > r.xMax + Slack || min.y < r.yMin - Slack || max.y > r.yMax + Slack)
                problems.Add(what + ": " + text.name + " \"" + text.text + "\" leaves its row (" + min + " to " + max + " in " + r + ")");
        }
    }
}
