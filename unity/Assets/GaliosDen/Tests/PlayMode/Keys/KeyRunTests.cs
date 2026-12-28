using System.Collections;
using System.Linq;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests.Keys
{
    /// <summary>
    /// The real game from the Hall to the Hall again without a pointer: the
    /// descent is started, a floor is fought through, the gate's ESCAPE is
    /// found with the arrows, and the summary is left, on keys and on a pad.
    /// </summary>
    public sealed class KeyRunTests
    {
        private FakeKeys _keys;
        private FakePad _pad;
        private Hands _hands;

        [SetUp]
        public void SetUp()
        {
            Controls.Reset();
            Controls.Keys = _keys = new FakeKeys();
            Controls.Pad = _pad = new FakePad();
        }

        [TearDown]
        public void TearDown()
        {
            Controls.Reset();
            Time.timeScale = 1f;
            UiHarness.Teardown();
        }

        private static MenuFocus Focus => MenuFocus.Current;

        private IEnumerator Press(KeyCode key, PadButton button)
        {
            if (_hands == Hands.Keyboard) _keys.Tap(key);
            else _pad.Tap(button);
            yield return UiHarness.Wait(0.16f);
        }

        private IEnumerator Enter() => Press(KeyCode.Return, PadButton.South);

        /// <summary>Walks the ring to a control as a person would: up or down, then left or right, towards it.</summary>
        private IEnumerator WalkTo(Component target)
        {
            for (int i = 0; i < 30 && Focus.Focused != target; i++)
            {
                Vector2 to = Focus.Focused != null ? Centre(target) - Centre(Focus.Focused) : Vector2.down;
                if (Mathf.Abs(to.y) > Mathf.Abs(to.x)) yield return to.y > 0f ? Press(KeyCode.UpArrow, PadButton.DpadUp) : Press(KeyCode.DownArrow, PadButton.DpadDown);
                else yield return to.x > 0f ? Press(KeyCode.RightArrow, PadButton.DpadRight) : Press(KeyCode.LeftArrow, PadButton.DpadLeft);
            }

            Assert.That(Focus.Focused, Is.EqualTo(target), "the ring never got to " + target.name);
            Assert.That(Focus.RingShown, Is.True);
        }

        private static Vector2 Centre(Component target)
        {
            var rect = (RectTransform)target.transform;
            return rect.TransformPoint(rect.rect.center);
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator A_floor_is_fought_and_left_without_a_pointer([Values(Hands.Keyboard, Hands.Dpad)] Hands hands)
        {
            _hands = hands;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                UiHarness.SeedHistory(family, 3, false, UiShot.SeedWithGoodEyes());
                UiShot.SendSomebody(family);
            }, 3);
            yield return UiHarness.Resolution(780, 1688);
            yield return UiHarness.Wait(1.2f);
            var director = GameDirector.Current;
            var game = UiHarness.Context;

            yield return Press(KeyCode.DownArrow, PadButton.DpadDown);
            Assert.That(Focus.RingShown, Is.True, "a key shows the ring in the Hall");
            Assert.That(director.ScreenName, Is.EqualTo("Hall"));
            yield return WalkTo(game.Hall.GetComponentsInChildren<CarvedButton>().First(b => b.name == "Descend").GetComponent<UnityEngine.UI.Button>());
            yield return Enter();

            var player = new KeyPlayer(hands, _keys, _pad, 5);
            object met = null;
            int fought = 0;
            int kills = 0;
            float until = Time.realtimeSinceStartup + 300f;
            while (Time.realtimeSinceStartup < until && director.ScreenName != "Gate" && director.ScreenName != "Result")
            {
                if (director.ScreenName == "Hall" || director.ScreenName == "Picker")
                {
                    yield return Enter(); // who goes down: the one the ring is on
                    yield return UiHarness.Wait(0.8f);
                    continue;
                }

                var challenges = director.Challenges;
                if (challenges.IsPlaying && challenges.Current != null && !challenges.Current.IsDone)
                {
                    if (challenges.Current != met)
                    {
                        if (met != null) player.LetGo();
                        met = challenges.Current;
                        fought++;
                        player.Meet(challenges.Current, challenges.CurrentView, () => challenges.Gestures.KeySpot,
                            () => challenges.Gestures.KeyCursor(out var at) ? at : Vector2.zero);
                    }

                    Assert.That(Focus.RingShown, Is.False, "no ring over a fight");
                    player.Play();
                }
                else if (met != null)
                {
                    player.LetGo();
                    met = null;
                }

                if (director.Run != null) kills = Mathf.Max(kills, director.Run.Kills);
                yield return null;
            }

            Assert.That(director.ScreenName, Is.EqualTo("Gate"), $"the floor was not cleared ({fought} challenges, {kills} kills)");
            yield return UiHarness.Wait(1.2f);
            yield return Press(KeyCode.DownArrow, PadButton.DpadDown);
            yield return UiHarness.Capture("focus/run-gate-" + hands);
            yield return WalkTo(game.Gate.EscapeButton.GetComponent<UnityEngine.UI.Button>());
            yield return Enter();
            for (float t = 0f; t < 12f && director.ScreenName != "Result"; t += 0.2f) yield return UiHarness.Wait(0.2f);
            Assert.That(director.ScreenName, Is.EqualTo("Result"), "ESCAPE was pressed");
            for (float t = 0f; t < 40f && director.ScreenName == "Result"; t += 1f)
            {
                yield return UiHarness.Wait(0.8f);
                yield return Enter();
            }

            Assert.That(director.ScreenName, Is.Not.EqualTo("Result"), "the summary was left");
            Debug.Log($"KeyRun {hands}: {fought} challenges, {kills} kills, now {director.ScreenName}");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator The_satchel_key_works_when_the_satchel_is_there_and_Escape_closes_it()
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                UiHarness.SeedHistory(family, 3, false, UiShot.SeedWithGoodEyes());
                UiShot.SendSomebody(family);
            }, 3);
            yield return UiHarness.Resolution(780, 1688);
            yield return UiShot.Open("hud");
            var director = GameDirector.Current;
            var hud = UiHarness.Context.Hud;
            Assert.That(hud.SatchelShown, Is.False);
            _keys.Tap(KeyCode.I);
            yield return UiHarness.Wait(0.4f);
            Assert.That(director.Satchel == null || !BackStack.AnyOpen, Is.True, "nothing is carried: there is nothing to open");

            hud.SetSatchel(1, false);
            _keys.Tap(KeyCode.I);
            yield return UiHarness.Wait(0.6f);
            Assert.That(director.Satchel, Is.Not.Null);
            Assert.That(BackStack.AnyOpen, Is.True, "the I key opened the satchel");
            _keys.Tap(KeyCode.DownArrow);
            yield return UiHarness.Wait(0.3f);
            Assert.That(Focus.RingShown && Focus.Focused != null, Is.True, "and the ring is on it");
            yield return UiHarness.Capture("focus/satchel");
            _keys.Tap(KeyCode.Escape);
            yield return UiHarness.Wait(0.5f);
            Assert.That(BackStack.AnyOpen, Is.False);
            Assert.That(UiHarness.Context.Pause.gameObject.activeInHierarchy, Is.False, "the same Escape did not pause the fight");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator A_pad_that_goes_away_in_a_fight_pauses_it()
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                UiHarness.SeedHistory(family, 3, false, UiShot.SeedWithGoodEyes());
                UiShot.SendSomebody(family);
            }, 3);
            yield return UiHarness.Resolution(780, 1688);
            yield return UiShot.Open("hud");
            _pad.Tap(PadButton.DpadUp);
            yield return UiHarness.Wait(0.3f);
            var pause = UiHarness.Context.Pause;
            Assert.That(pause.gameObject.activeInHierarchy, Is.False);
            _pad.State.Connected = false;
            yield return UiHarness.Wait(0.5f);
            Assert.That(pause.gameObject.activeInHierarchy, Is.True, "the fight waits");
            yield return UiHarness.Capture("focus/pad-lost");

            // The pad comes back: its B button lets the fight go on.
            _pad.State.Connected = true;
            yield return UiHarness.Wait(0.3f);
            _pad.Tap(PadButton.East);
            yield return UiHarness.Wait(0.6f);
            Assert.That(pause.gameObject.activeInHierarchy, Is.False, "B resumes");
        }
    }
}
