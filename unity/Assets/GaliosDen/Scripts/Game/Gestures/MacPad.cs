#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace GaliosDen.Game.Gestures
{
    /// <summary>
    /// A pad on a Mac through Apple's own GameController framework, which
    /// ships with macOS and names the buttons the same for every make. Unity's
    /// old joysticks number them differently for every pad and every driver
    /// there. No plugin: a handful of calls to the Objective-C runtime.
    /// </summary>
    public sealed class MacPad : IPad
    {
        private const string Runtime = "/usr/lib/libobjc.A.dylib";
        private const string Framework = "/System/Library/Frameworks/GameController.framework/GameController";

        private static bool _looked;
        private static bool _available;

        private static IntPtr _controllers, _count, _at, _extended, _pressed, _value, _axisX, _axisY, _vendor, _utf8;
        private static IntPtr _poolNew, _poolDrain, _responds;
        private static readonly IntPtr[] Buttons = new IntPtr[12];
        private static IntPtr _dpad, _up, _down, _left, _right, _leftStick, _rightStick;

        private IntPtr _pad;
        private PadBrand _brand;

        /// <summary>The framework is there to ask.</summary>
        public static bool Available
        {
            get
            {
                if (_looked) return _available;
                _looked = true;
                try
                {
                    _available = dlopen(Framework, 1) != IntPtr.Zero && Class("GCController") != IntPtr.Zero;
                    if (_available) Names();
                }
                catch (Exception)
                {
                    _available = false; // no runtime to call: the joystick axes do it
                }

                return _available;
            }
        }

        public void Read(ref PadState state)
        {
            if (!Available) return;
            var pool = Send(Class("NSAutoreleasePool"), _poolNew);
            try
            {
                // Asked for afresh every frame: a pad that was switched off is gone from the list, and its object with it.
                var pad = First();
                if (pad == IntPtr.Zero)
                {
                    _pad = IntPtr.Zero;
                    return;
                }

                if (pad != _pad)
                {
                    _pad = pad;
                    _brand = PadDevices.BrandOf(NameOf(pad));
                }

                ReadPad(pad, _brand, ref state);
            }
            finally
            {
                Send(pool, _poolDrain);
            }
        }

        /// <summary>The first pad with the standard buttons, or none.</summary>
        private static IntPtr First()
        {
            var list = Send(Class("GCController"), _controllers);
            long count = SendCount(list, _count);
            for (long i = 0; i < count; i++)
            {
                var pad = SendAt(list, _at, i);
                if (Send(pad, _extended) != IntPtr.Zero) return pad;
            }

            return IntPtr.Zero;
        }

        private static string NameOf(IntPtr pad)
        {
            var name = Send(pad, _vendor);
            return name == IntPtr.Zero ? null : Marshal.PtrToStringAnsi(Send(name, _utf8));
        }

        /// <summary>Reads one controller object (a GCController); tests hand it one made in memory.</summary>
        public static void ReadPad(IntPtr pad, PadBrand brand, ref PadState state)
        {
            var gamepad = Send(pad, _extended);
            if (gamepad == IntPtr.Zero) return;
            state.Connected = true;
            state.Brand = brand;
            for (int i = 0; i < Buttons.Length; i++) state.Set((PadButton)i, Pressed(gamepad, Buttons[i]));
            var dpad = Send(gamepad, _dpad);
            state.Set(PadButton.DpadUp, Pressed(dpad, _up));
            state.Set(PadButton.DpadDown, Pressed(dpad, _down));
            state.Set(PadButton.DpadLeft, Pressed(dpad, _left));
            state.Set(PadButton.DpadRight, Pressed(dpad, _right));
            state.Left = Stick(Send(gamepad, _leftStick));
            state.Right = Stick(Send(gamepad, _rightStick));
        }

        private static Vector2 Stick(IntPtr stick) =>
            stick == IntPtr.Zero ? Vector2.zero : new Vector2(SendFloat(Send(stick, _axisX), _value), SendFloat(Send(stick, _axisY), _value));

        private static bool Pressed(IntPtr owner, IntPtr name)
        {
            if (owner == IntPtr.Zero || SendAsk(owner, _responds, name) == 0) return false;
            var button = Send(owner, name);
            return button != IntPtr.Zero && SendBool(button, _pressed) != 0;
        }

        private static void Names()
        {
            _controllers = Name("controllers");
            _count = Name("count");
            _at = Name("objectAtIndex:");
            _extended = Name("extendedGamepad");
            _pressed = Name("isPressed");
            _value = Name("value");
            _axisX = Name("xAxis");
            _axisY = Name("yAxis");
            _vendor = Name("vendorName");
            _utf8 = Name("UTF8String");
            _poolNew = Name("new");
            _poolDrain = Name("drain");
            _responds = Name("respondsToSelector:");
            Buttons[(int)PadButton.South] = Name("buttonA");
            Buttons[(int)PadButton.East] = Name("buttonB");
            Buttons[(int)PadButton.West] = Name("buttonX");
            Buttons[(int)PadButton.North] = Name("buttonY");
            Buttons[(int)PadButton.LeftShoulder] = Name("leftShoulder");
            Buttons[(int)PadButton.RightShoulder] = Name("rightShoulder");
            Buttons[(int)PadButton.LeftTrigger] = Name("leftTrigger");
            Buttons[(int)PadButton.RightTrigger] = Name("rightTrigger");
            Buttons[(int)PadButton.Select] = Name("buttonOptions");
            Buttons[(int)PadButton.Start] = Name("buttonMenu");
            Buttons[(int)PadButton.LeftStick] = Name("leftThumbstickButton");
            Buttons[(int)PadButton.RightStick] = Name("rightThumbstickButton");
            _dpad = Name("dpad");
            _up = Name("up");
            _down = Name("down");
            _left = Name("left");
            _right = Name("right");
            _leftStick = Name("leftThumbstick");
            _rightStick = Name("rightThumbstick");
        }

        [DllImport("/usr/lib/libSystem.B.dylib")] private static extern IntPtr dlopen(string path, int mode);

        [DllImport(Runtime, EntryPoint = "objc_getClass")] private static extern IntPtr Class(string name);

        [DllImport(Runtime, EntryPoint = "sel_registerName")] private static extern IntPtr Name(string name);

        [DllImport(Runtime, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr self, IntPtr name);

        [DllImport(Runtime, EntryPoint = "objc_msgSend")] private static extern long SendCount(IntPtr self, IntPtr name);

        [DllImport(Runtime, EntryPoint = "objc_msgSend")] private static extern IntPtr SendAt(IntPtr self, IntPtr name, long index);

        [DllImport(Runtime, EntryPoint = "objc_msgSend")] private static extern byte SendBool(IntPtr self, IntPtr name);

        [DllImport(Runtime, EntryPoint = "objc_msgSend")] private static extern byte SendAsk(IntPtr self, IntPtr name, IntPtr about);

        [DllImport(Runtime, EntryPoint = "objc_msgSend")] private static extern float SendFloat(IntPtr self, IntPtr name);
    }
}
#endif
