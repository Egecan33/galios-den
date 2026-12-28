using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Game.Art;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Challenges.Lab;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests.Keys
{
    /// <summary>What keys and pads are turned into: directions, dead zone, whose buttons, and who was used last.</summary>
    public sealed class ControlDeviceTests
    {
        private FakeKeys _keys;
        private FakePad _pad;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return NoGame.Left();
            Controls.Reset();
            Controls.Keys = _keys = new FakeKeys();
            Controls.Pad = _pad = new FakePad();
        }

        [TearDown]
        public void TearDown() => Controls.Reset();

        private static IEnumerator Frame()
        {
            yield return null;
            Controls.Poll();
        }

        [UnityTest]
        public IEnumerator A_stick_that_leans_by_itself_says_nothing_and_never_takes_over()
        {
            yield return Frame();
            for (int i = 0; i < 30; i++)
            {
                _pad.State.Left = new Vector2(0.14f + 0.05f * Mathf.Sin(i), -0.11f);
                _pad.State.Right = new Vector2(0f, 0.15f);
                yield return Frame();
                Assert.That(Controls.Aim, Is.EqualTo(Vector2.zero));
                Assert.That(Controls.Scroll, Is.EqualTo(0f));
                Assert.That(Controls.Last, Is.EqualTo(ControlDevice.Pointer), "a resting pad does not bring the ring up");
            }
        }

        [UnityTest]
        public IEnumerator A_stick_near_the_line_pushes_once()
        {
            yield return Frame();
            int pushes = 0;
            for (int i = 0; i < 40; i++)
            {
                _pad.State.Left = new Vector2(i % 2 == 0 ? 0.58f : 0.5f, 0f);
                yield return Frame();
                if (Controls.Down(Act.Right)) pushes++;
            }

            Assert.That(pushes, Is.EqualTo(1));
            Assert.That(Controls.Held(Act.Right), Is.True);
            _pad.State.Left = Vector2.zero;
            yield return Frame();
            Assert.That(Controls.Held(Act.Right), Is.False);
        }

        [UnityTest]
        public IEnumerator Every_pad_button_and_key_does_its_act_and_names_who_was_used()
        {
            yield return Frame();
            for (var act = Act.Strike; act < Act.Count; act++)
            {
                _keys.Tap(Controls.KeyOf(act), 0f);
                yield return Frame();
                Assert.That(Controls.Down(act), Is.True, act + " by " + Controls.KeyOf(act));
                Assert.That(Controls.Last, Is.EqualTo(ControlDevice.Keyboard));
                yield return Frame();
                Assert.That(Controls.Down(act), Is.False);
                yield return Frame();

                _pad.Hold(Controls.ButtonOf(act));
                yield return Frame();
                Assert.That(Controls.Down(act), Is.True, act + " by " + Controls.ButtonOf(act));
                Assert.That(Controls.Last, Is.EqualTo(ControlDevice.Pad));
                _pad.LetGo(Controls.ButtonOf(act));
                yield return Frame();
                Assert.That(Controls.Held(act), Is.False);
            }
        }

        [UnityTest]
        public IEnumerator Losing_a_pad_is_told_once_and_only_to_a_player_who_was_using_it()
        {
            int lost = 0;
            Action count = () => lost++;
            Controls.PadLost += count;
            try
            {
                yield return Frame();
                _pad.State.Connected = false;
                yield return Frame();
                Assert.That(lost, Is.EqualTo(0), "it lay on the table");
                _pad.State.Connected = true;
                _pad.Hold(PadButton.South);
                yield return Frame();
                Assert.That(Controls.Last, Is.EqualTo(ControlDevice.Pad));
                _pad.State = default;
                yield return Frame();
                yield return Frame();
                Assert.That(lost, Is.EqualTo(1));
            }
            finally
            {
                Controls.PadLost -= count;
            }
        }

        [Test]
        public void Pads_are_known_by_their_names()
        {
            Assert.That(PadDevices.BrandOf("Xbox Wireless Controller"), Is.EqualTo(PadBrand.Letters));
            Assert.That(PadDevices.BrandOf("DualSense Wireless Controller"), Is.EqualTo(PadBrand.Shapes));
            Assert.That(PadDevices.BrandOf("Wireless Controller (STANDARD GAMEPAD Vendor: 054c Product: 09cc)"), Is.EqualTo(PadBrand.Shapes));
            Assert.That(PadDevices.BrandOf("Pro Controller (STANDARD GAMEPAD Vendor: 057e Product: 2009)"), Is.EqualTo(PadBrand.Swapped));
            Assert.That(PadDevices.BrandOf("Some USB Gamepad"), Is.EqualTo(PadBrand.Letters));
            Assert.That(PadDevices.BrandOf(null), Is.EqualTo(PadBrand.Letters));
        }

        /// <summary>The lesson cards and the Codex name the keys the fight itself shows.</summary>
        [UnityTest]
        public IEnumerator The_lessons_and_the_verb_pill_name_the_same_keys()
        {
            var camera = new GameObject("TestCamera").AddComponent<Camera>();
            var presenter = ChallengePresenter.Create(Resources.Load<GameArt>("GameArt"), camera);
            var wrong = new List<string>();
            foreach (var entry in LabCatalog.All.Where(e => e.Kind != LabKind.Chain && e.Kind != LabKind.Stagger))
            {
                presenter.Begin(LabCatalog.Create(entry, 3, TimingProfile.Default, 1, new SeededRandom(4)), new ChallengeViewContext { RuleLine = entry.Rule });
                var pill = presenter.CurrentView.KeySigns;
                var taught = entry.Kind == LabKind.Pattern ? KeyGuide.For(entry.Pattern) : KeyGuide.For(entry.Minigame);
                if (!pill.SequenceEqual(taught)) wrong.Add($"{entry.Name}: pill {string.Join("+", pill)}, lesson {string.Join("+", taught)}");
                presenter.Stop();
                yield return null;
            }

            UnityEngine.Object.Destroy(presenter.gameObject);
            UnityEngine.Object.Destroy(camera.gameObject);
            Assert.That(wrong, Is.Empty);
        }
    }
}
