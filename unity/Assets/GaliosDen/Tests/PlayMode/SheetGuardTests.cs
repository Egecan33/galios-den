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

        /// <summary>The pause sheet's ABANDON RUN is one slip below RESUME: it asks, and only a second, other press drops the run.</summary>
        [UnityTest]
        public IEnumerator The_pause_sheet_asks_before_it_abandons_and_back_means_no()
        {
            yield return Hall();
            var pause = UiHarness.Context.Pause;
            int dropped = 0;
            pause.Abandon += () => dropped++;
            pause.HeirName = () => "Maximiliana";
            pause.Show();
            yield return UiHarness.Wait(0.5f);
            yield return UiHarness.Capture("pause");
            var abandon = UiHarness.Find("Pause/Panel/Abandon").GetComponent<CarvedButton>();

            abandon.Press();
            yield return UiHarness.Wait(0.5f);
            Assert.That(pause.Question.Asking, Is.True, "ABANDON RUN did not ask first");
            Assert.That(pause.Question.Body, Does.Contain("Maximiliana"));
            Assert.That(dropped, Is.Zero, "the first press already dropped the run");
            Assert.That(UiHarness.TextProblems(pause.Question.transform), Is.Empty);
            yield return UiHarness.Capture("pause-abandon-question");

            // Back answers no and stays on the pause sheet.
            Assert.That(BackStack.TopName, Is.EqualTo("Abandon descent"));
            Assert.That(BackStack.CloseTop(), Is.True);
            Assert.That(pause.Question.Asking, Is.False, "Back did not answer the question");
            Assert.That(pause.Visible, Is.True, "Back closed the pause sheet with the question");
            Assert.That(dropped, Is.Zero, "Back dropped the run");

            // KEEP IT is a no too, and a new pause never opens on an old question.
            abandon.Press();
            pause.Question.NoButton.Press();
            Assert.That(pause.Question.Asking, Is.False);
            abandon.Press();
            pause.Hide();
            Assert.That(BackStack.TopName, Is.Not.EqualTo("Abandon descent"), "a hidden question still takes Back");
            pause.Show();
            Assert.That(pause.Question.Asking, Is.False, "the pause opened on the last pause's question");
            Assert.That(dropped, Is.Zero);
            pause.Hide();
        }

        /// <summary>One press of Escape or Back answers one sheet: the question or list on top, not Settings under it as well.</summary>
        [UnityTest]
        public IEnumerator Back_closes_only_the_music_list_or_the_reset_question_over_settings()
        {
            yield return Hall();
            var c = UiHarness.Context;
            var settings = c.Settings;
            settings.Show(true, false);
            yield return UiHarness.Wait(0.3f);

            settings.Music.Show(null, string.Empty);
            Assert.That(BackStack.TopName, Is.EqualTo("Music"), "the music list does not take Back itself");
            Assert.That(BackStack.CloseTop(), Is.True);
            Assert.That(settings.Music.Open, Is.False);
            Assert.That(settings.Open, Is.True, "Back closed Settings under the music list");

            settings.AskResetProgress();
            settings.ResetAll.Advance();
            Assert.That(BackStack.TopName, Is.EqualTo("Reset progress"), "the reset question does not take Back itself");
            Assert.That(BackStack.CloseTop(), Is.True);
            Assert.That(settings.ResetAll.Open, Is.False);
            Assert.That(settings.Open, Is.True, "Back closed Settings under the reset question");
            Assert.That(BackStack.TopName, Is.EqualTo("Settings"));
            settings.Close();
            yield return UiHarness.Wait(0.3f);
        }

        /// <summary>The Hall's "ABANDON THE DESCENT?" takes Back as KEEP IT; before, the press fell through to leaving the app.</summary>
        [UnityTest]
        public IEnumerator Back_answers_the_halls_abandon_question_with_keep_it()
        {
            yield return Hall();
            var c = UiHarness.Context;
            var page = c.Hall.DescendPage;
            int dropped = 0;
            page.AbandonRun += () => dropped++;
            page.SetWaiting(new Run(RunSetup.ForFamily(c.Progression, GaliosDen.Core.Modes.GameModeId.Bloodline, 7)).Snapshot(RunPending.Start), c.Progression.Bloodline.Current);
            page.AskAbandon();
            Assert.That(page.AbandonAsking, Is.True);
            Assert.That(BackStack.CloseTop(), Is.True, "no sheet took Back: on Android the app would close");
            Assert.That(page.AbandonAsking, Is.False);
            Assert.That(dropped, Is.Zero, "Back dropped the descent");
            page.SetWaiting(null, null);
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
