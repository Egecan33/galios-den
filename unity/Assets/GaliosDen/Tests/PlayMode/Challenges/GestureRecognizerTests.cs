using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Game.Gestures;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Game.Tests.Challenges
{
    /// <summary>The recognizer on its own: taps stay taps, flicks become swipes, slow drags stay drags.</summary>
    public sealed class GestureRecognizerTests
    {
        private readonly List<GestureEvent> _events = new List<GestureEvent>();
        private GestureRecognizer _recognizer;

        [SetUp]
        public void SetUp()
        {
            _events.Clear();
            _recognizer = new GestureRecognizer(_events);
        }

        private int Count(ActionKind kind)
        {
            int n = 0;
            foreach (var e in _events) if (e.Action.Kind == kind) n++;
            return n;
        }

        private GestureEvent First(ActionKind kind)
        {
            foreach (var e in _events) if (e.Action.Kind == kind) return e;
            Assert.Fail("No " + kind + " event.");
            return default;
        }

        /// <summary>Drags pointer 0 from a to b over the given seconds in 1/120 s samples, then lifts it.</summary>
        private void Stroke(Vector2 a, Vector2 b, float seconds, int id = 0, float start = 0f, bool lift = true)
        {
            _recognizer.Down(id, a, start);
            int steps = Mathf.Max(1, Mathf.RoundToInt(seconds * 120f));
            for (int i = 1; i <= steps; i++) _recognizer.Move(id, Vector2.Lerp(a, b, i / (float)steps), start + seconds * i / steps);
            if (lift) _recognizer.Up(id, b, start + seconds + 0.01f);
        }

        [Test]
        public void A_tap_is_a_press_and_a_release_and_never_a_swipe()
        {
            _recognizer.Down(0, new Vector2(10f, -200f), 0f);
            _recognizer.Move(0, new Vector2(14f, -197f), 0.03f);
            _recognizer.Up(0, new Vector2(14f, -197f), 0.08f);

            Assert.That(Count(ActionKind.Press), Is.EqualTo(1));
            Assert.That(Count(ActionKind.Release), Is.EqualTo(1));
            Assert.That(Count(ActionKind.Swipe), Is.EqualTo(0));
        }

        [TestCase(1f, 0f, SwipeDirection.Right)]
        [TestCase(-1f, 0f, SwipeDirection.Left)]
        [TestCase(0f, 1f, SwipeDirection.Up)]
        [TestCase(0f, -1f, SwipeDirection.Down)]
        [TestCase(0.9f, 0.4f, SwipeDirection.Right)]
        public void A_quick_flick_swipes_its_way_once(float x, float y, SwipeDirection expected)
        {
            var from = new Vector2(0f, -300f);
            Stroke(from, from + new Vector2(x, y).normalized * 260f, 0.08f);

            Assert.That(Count(ActionKind.Swipe), Is.EqualTo(1));
            var swipe = First(ActionKind.Swipe);
            Assert.That(swipe.Action.Direction, Is.EqualTo(expected));
            var start = ActionSpace.FromStage(from);
            Assert.That(swipe.Action.X, Is.EqualTo(start.x).Within(1e-3), "A swipe reports where it started.");
            Assert.That(swipe.Action.Y, Is.EqualTo(start.y).Within(1e-3));
        }

        [Test]
        public void A_slow_drag_is_moves_not_a_swipe()
        {
            Stroke(new Vector2(-300f, -500f), new Vector2(300f, -500f), 1.5f);

            Assert.That(Count(ActionKind.Swipe), Is.EqualTo(0));
            Assert.That(Count(ActionKind.Move), Is.GreaterThan(20));
        }

        [Test]
        public void A_short_fast_twitch_is_not_a_swipe()
        {
            Stroke(new Vector2(0f, -300f), new Vector2(60f, -300f), 0.03f);

            Assert.That(Count(ActionKind.Swipe), Is.EqualTo(0));
        }

        [Test]
        public void A_flick_released_before_the_next_sample_still_swipes()
        {
            _recognizer.Down(0, new Vector2(0f, -300f), 0f);
            _recognizer.Up(0, new Vector2(0f, -120f), 0.07f);

            Assert.That(Count(ActionKind.Swipe), Is.EqualTo(1));
            Assert.That(First(ActionKind.Swipe).Action.Direction, Is.EqualTo(SwipeDirection.Up));
        }

        [Test]
        public void Moves_carry_the_finger_in_action_space()
        {
            Stroke(new Vector2(0f, 0f), new Vector2(270f, -480f), 1f, lift: false);

            var last = _events[_events.Count - 1];
            Assert.That(last.Action.Kind, Is.EqualTo(ActionKind.Move));
            Assert.That(last.Action.X, Is.EqualTo(0.5).Within(1e-3));
            Assert.That(last.Action.Y, Is.EqualTo(-0.5).Within(1e-3));
        }

        [Test]
        public void In_single_finger_mode_a_second_finger_is_ignored()
        {
            _recognizer.SingleFinger = true;
            _recognizer.Down(0, new Vector2(0f, 0f), 0f);
            _recognizer.Down(1, new Vector2(200f, 0f), 0.05f);
            _recognizer.Up(1, new Vector2(200f, 0f), 0.1f);
            _recognizer.Up(0, new Vector2(0f, 0f), 0.2f);

            Assert.That(Count(ActionKind.Press), Is.EqualTo(1));
            Assert.That(Count(ActionKind.Release), Is.EqualTo(1));
        }

        [Test]
        public void Two_fingers_mash_as_two_presses()
        {
            _recognizer.Down(0, new Vector2(-300f, 0f), 0f);
            _recognizer.Down(1, new Vector2(300f, 0f), 0.05f);
            _recognizer.Up(0, new Vector2(-300f, 0f), 0.1f);
            _recognizer.Up(1, new Vector2(300f, 0f), 0.12f);

            Assert.That(Count(ActionKind.Press), Is.EqualTo(2));
            Assert.That(Count(ActionKind.Release), Is.EqualTo(2));
        }

        [Test]
        public void A_finger_that_left_unseen_is_released_where_it_was_and_the_others_stay()
        {
            Stroke(new Vector2(0f, 0f), new Vector2(270f, -480f), 1f, id: 7, lift: false);
            _recognizer.Down(8, new Vector2(-300f, 0f), 1.1f);
            _events.Clear();

            _recognizer.ReleaseLost(id => id == 8);

            Assert.That(_events.Count, Is.EqualTo(1), "A release and nothing else: no move, no swipe.");
            Assert.That(_events[0].Action.Kind, Is.EqualTo(ActionKind.Release));
            Assert.That(_events[0].Action.X, Is.EqualTo(0.5).Within(1e-3));
            Assert.That(_events[0].Lost, Is.True);
            Assert.That(_recognizer.AnyDown, Is.True);

            _recognizer.ReleaseLost(id => false);
            Assert.That(_events.Count, Is.EqualTo(2));
            Assert.That(_recognizer.AnyDown, Is.False);
        }

        [Test]
        public void Directions_follow_the_dominant_axis()
        {
            Assert.That(GestureRecognizer.Direction(new Vector2(3f, 1f)), Is.EqualTo(SwipeDirection.Right));
            Assert.That(GestureRecognizer.Direction(new Vector2(-1f, -3f)), Is.EqualTo(SwipeDirection.Down));
            Assert.That(GestureRecognizer.Direction(new Vector2(-3f, 1f)), Is.EqualTo(SwipeDirection.Left));
            Assert.That(GestureRecognizer.Direction(new Vector2(1f, 3f)), Is.EqualTo(SwipeDirection.Up));
        }
    }
}
