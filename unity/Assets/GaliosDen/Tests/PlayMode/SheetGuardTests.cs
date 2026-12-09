using System.Collections;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The second polish pass's guards: Escape and Android back close the top
    /// sheet, first-launch sheets are never under a lesson card, the lore
    /// face's digits are lining, and a fast tap cannot choose on an event
    /// card that is still being written in.
    /// </summary>
    public sealed class SheetGuardTests
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        private static IEnumerator Hall()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(390, 844);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
        }

        [UnityTest]
        public IEnumerator Back_closes_the_top_sheet_first_and_then_nothing()
        {
            yield return Hall();
            var overlay = UiHarness.Context.Ui.Overlay;
            bool lowerOpen = true, upperOpen = true;
            var lower = new GameObject("LowerSheet", typeof(RectTransform)).transform;
            var upper = new GameObject("UpperSheet", typeof(RectTransform)).transform;
            lower.SetParent(overlay, false);
            upper.SetParent(overlay, false);
            BackStack.Register(lower, () => lowerOpen, () => lowerOpen = false);
            BackStack.Register(upper, () => upperOpen, () => upperOpen = false);
            SheetOrder.Front(lower, SheetOrder.Layer.Sheet);
            SheetOrder.Front(upper, SheetOrder.Layer.Sheet);
            try
            {
                Assert.That(BackStack.TopName, Is.EqualTo("UpperSheet"));
                Assert.That(BackStack.CloseTop(), Is.True);
                Assert.That(upperOpen, Is.False, "back did not close the sheet on top");
                Assert.That(lowerOpen, Is.True, "back closed the sheet underneath first");
                Assert.That(BackStack.CloseTop(), Is.True);
                Assert.That(lowerOpen, Is.False);
                Assert.That(BackStack.CloseTop(), Is.False, "back found a sheet with none open");
            }
            finally
            {
                Object.Destroy(lower.gameObject);
                Object.Destroy(upper.gameObject);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator A_lesson_card_never_covers_the_first_launch_naming_sheet()
        {
            yield return Hall();
            var ui = UiHarness.Context.Ui;
            var naming = HouseNameSheet.Create(ui);
            naming.Show(UiHarness.Context.Progression, new GaliosDen.Core.Randomness.SeededRandom(3), true);
            yield return UiHarness.Wait(0.3f);
            var card = LessonCard.Create(ui);
            var lesson = LessonCatalog.For(DiscoveryLesson.Manor);
            GameDirector.Current.StartCoroutine(card.Show(lesson, null));
            yield return UiHarness.Wait(0.6f);

            var namingRoot = FindRoot(naming.transform, ui.Overlay);
            var cardRoot = FindRoot(card.transform, ui.Overlay);
            Assert.That(namingRoot, Is.Not.Null);
            Assert.That(cardRoot, Is.Not.Null);
            Assert.That(card.Showing && cardRoot.gameObject.activeInHierarchy && cardRoot.GetSiblingIndex() > namingRoot.GetSiblingIndex(), Is.False,
                "the lesson card came up over the naming sheet");
        }

        [UnityTest]
        public IEnumerator Lore_text_draws_its_digits_in_lining_figures()
        {
            yield return Hall();
            var ui = UiHarness.Context.Ui;
            var go = new GameObject("LoreDigits", typeof(RectTransform));
            go.transform.SetParent(ui.Overlay, false);
            var label = go.AddComponent<TextMeshProUGUI>();
            ui.Type.Apply(label, TextStyle.Lore);
            label.rectTransform.sizeDelta = new Vector2(800, 120);
            label.text = "You carried 120 gold";
            yield return null;
            label.ForceMeshUpdate(true);
            int digits = 0;
            for (int i = 0; i < label.textInfo.characterCount; i++)
            {
                var info = label.textInfo.characterInfo[i];
                if (!char.IsDigit(info.character)) continue;
                digits++;
                Assert.That(info.fontAsset, Is.SameAs(ui.Type.Ui), "the digit " + info.character + " is drawn in the old-style lore face");
            }

            Assert.That(digits, Is.EqualTo(3));
            Assert.That(label.GetParsedText(), Does.Contain("120"), "the digits were lost on the way");
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator A_fast_tap_does_not_choose_on_a_card_still_being_written()
        {
            yield return Hall();
            var view = UiHarness.Context.Events;
            var run = new Run(new RunSetup(SimFamilies.Profile(HeroClassId.Knight), 11) { StartFloor = 3 });
            var card = run.Preview(DenEventCatalog.All[0].Id);
            int chosen = -1;
            view.Chosen += c => chosen = c;
            view.Show(card);
            var row = view.transform.Find("Panel/Choice0").GetComponent<Button>();
            row.onClick.Invoke();
            Assert.That(chosen, Is.EqualTo(-1), "a tap in the first frame chose a row the player had not seen");
            Assert.That(view.ChoicesReady, Is.False);
            float until = Time.realtimeSinceStartup + 5f;
            while (!view.ChoicesReady && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(view.ChoicesReady, Is.True, "the choices never became ready");
            row.onClick.Invoke();
            Assert.That(chosen, Is.EqualTo(0), "a tap on a written-in card did not choose");
            view.Close();
        }

        private static Transform FindRoot(Transform node, Transform overlay)
        {
            while (node != null && node.parent != overlay) node = node.parent;
            return node;
        }
    }
}
