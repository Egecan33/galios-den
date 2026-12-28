#if UNITY_EDITOR_OSX
using System;
using System.Runtime.InteropServices;
using GaliosDen.Game.Gestures;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Game.Tests.Keys
{
    /// <summary>
    /// The Mac's own controller framework, asked about a controller made in
    /// memory (Apple gives one for tests), so every button and both sticks are
    /// checked without a pad on the desk.
    /// </summary>
    public sealed class MacPadTests
    {
        private const string Runtime = "/usr/lib/libobjc.A.dylib";

        [Test]
        public void Every_button_and_both_sticks_of_a_Mac_controller_are_read()
        {
            if (!MacPad.Available) Assert.Ignore("No GameController framework here.");
            var pad = Send(Class("GCController"), Name("controllerWithExtendedGamepad"));
            Assert.That(pad, Is.Not.EqualTo(IntPtr.Zero));
            var gamepad = Send(pad, Name("extendedGamepad"));

            var resting = default(PadState);
            MacPad.ReadPad(pad, PadBrand.Letters, ref resting);
            Assert.That(resting.Connected, Is.True);
            Assert.That(resting.Buttons, Is.EqualTo(0));

            var buttons = new (PadButton button, string name)[]
            {
                (PadButton.South, "buttonA"), (PadButton.East, "buttonB"), (PadButton.West, "buttonX"), (PadButton.North, "buttonY"),
                (PadButton.LeftShoulder, "leftShoulder"), (PadButton.RightShoulder, "rightShoulder"),
                (PadButton.LeftTrigger, "leftTrigger"), (PadButton.RightTrigger, "rightTrigger"), (PadButton.Start, "buttonMenu"),
            };
            foreach (var (button, name) in buttons)
            {
                var part = Send(gamepad, Name(name));
                Set(part, Name("setValue:"), 1f);
                var state = default(PadState);
                MacPad.ReadPad(pad, PadBrand.Letters, ref state);
                Assert.That(state.Buttons, Is.EqualTo(1 << (int)button), name);
                Set(part, Name("setValue:"), 0f);
            }

            var way = Name("setValueForXAxis:yAxis:");
            foreach (var (button, x, y) in new[] { (PadButton.DpadLeft, -1f, 0f), (PadButton.DpadRight, 1f, 0f), (PadButton.DpadUp, 0f, 1f), (PadButton.DpadDown, 0f, -1f) })
            {
                Set(Send(gamepad, Name("dpad")), way, x, y);
                var state = default(PadState);
                MacPad.ReadPad(pad, PadBrand.Letters, ref state);
                Assert.That(state.Has(button), Is.True, button.ToString());
                Set(Send(gamepad, Name("dpad")), way, 0f, 0f);
            }

            Set(Send(gamepad, Name("leftThumbstick")), way, -0.5f, 0.75f);
            Set(Send(gamepad, Name("rightThumbstick")), way, 0.25f, -1f);
            var sticks = default(PadState);
            MacPad.ReadPad(pad, PadBrand.Letters, ref sticks);
            Assert.That(Vector2.Distance(sticks.Left, new Vector2(-0.5f, 0.75f)), Is.LessThan(0.02f), sticks.Left.ToString());
            Assert.That(Vector2.Distance(sticks.Right, new Vector2(0.25f, -1f)), Is.LessThan(0.02f), sticks.Right.ToString());
        }

        [DllImport(Runtime, EntryPoint = "objc_getClass")] private static extern IntPtr Class(string name);

        [DllImport(Runtime, EntryPoint = "sel_registerName")] private static extern IntPtr Name(string name);

        [DllImport(Runtime, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr self, IntPtr name);

        [DllImport(Runtime, EntryPoint = "objc_msgSend")] private static extern void Set(IntPtr self, IntPtr name, float value);

        [DllImport(Runtime, EntryPoint = "objc_msgSend")] private static extern void Set(IntPtr self, IntPtr name, float x, float y);
    }
}
#endif
