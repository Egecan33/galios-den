using System;
using UnityEngine;

namespace GaliosDen.Game.Gestures
{
    /// <summary>A pad's buttons by where they sit, numbered as the browser's standard gamepad numbers them.</summary>
    public enum PadButton
    {
        South,
        East,
        West,
        North,
        LeftShoulder,
        RightShoulder,
        LeftTrigger,
        RightTrigger,
        Select,
        Start,
        LeftStick,
        RightStick,
        DpadUp,
        DpadDown,
        DpadLeft,
        DpadRight,
    }

    /// <summary>Whose names and shapes the buttons carry.</summary>
    public enum PadBrand
    {
        /// <summary>A B X Y, as on most pads.</summary>
        Letters,

        /// <summary>Cross, circle, square and triangle.</summary>
        Shapes,

        /// <summary>A B X Y with A on the right: the button that presses is still the lower one, which says B.</summary>
        Swapped,
    }

    /// <summary>One look at a pad: which buttons are down and where the sticks are (up is positive).</summary>
    public struct PadState
    {
        public bool Connected;
        public int Buttons;
        public Vector2 Left;
        public Vector2 Right;
        public PadBrand Brand;

        public bool Has(PadButton button) => (Buttons & (1 << (int)button)) != 0;

        public void Set(PadButton button, bool down)
        {
            if (down) Buttons |= 1 << (int)button;
        }
    }

    /// <summary>Where pads come from on this device, or a test's own.</summary>
    public interface IPad
    {
        /// <summary>Fills in the state of the pad in use; leaves it alone when there is none.</summary>
        void Read(ref PadState state);
    }

    /// <summary>
    /// Picks the way to read a pad: the browser's Gamepad API on the web, Apple's
    /// GameController on a Mac, and Unity's joystick axes elsewhere (Android,
    /// Windows, Linux). The first two name the buttons for us, whatever the pad's
    /// make; Unity's old joysticks number them by driver, so that list is ours.
    /// </summary>
    public static class PadDevices
    {
        public static IPad ForThisDevice()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebPad();
#elif UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
            return MacPad.Available ? new MacPad() : (IPad)new JoystickPad();
#else
            return new JoystickPad();
#endif
        }

        /// <summary>The names on a pad's buttons, from what the pad calls itself.</summary>
        public static PadBrand BrandOf(string name)
        {
            if (string.IsNullOrEmpty(name)) return PadBrand.Letters;
            string id = name.ToLowerInvariant();
            if (id.Contains("054c") || id.Contains("dualshock") || id.Contains("dualsense") || id.Contains("playstation") || id.Contains("sony") || id.Contains("wireless controller"))
                return id.Contains("xbox") ? PadBrand.Letters : PadBrand.Shapes;
            if (id.Contains("057e") || id.Contains("nintendo") || id.Contains("pro controller") || id.Contains("joy-con")) return PadBrand.Swapped;
            return PadBrand.Letters;
        }
    }

    /// <summary>
    /// Unity's old joysticks, for the devices without a better way: button
    /// numbers and axes as Android and Windows (XInput) drivers give them. The
    /// axes are the <c>Pad 1</c> to <c>Pad 7</c> entries of the Input Manager.
    /// </summary>
    public sealed class JoystickPad : IPad
    {
        /// <summary>Asking for the joysticks' names makes a new list each time, so it is asked this often.</summary>
        private const float LookEvery = 1f;

        private float _lookAt;
        private bool _there;
        private PadBrand _brand;

        public void Read(ref PadState state)
        {
            if (Time.unscaledTime >= _lookAt)
            {
                _lookAt = Time.unscaledTime + LookEvery;
                _there = false;
                foreach (string name in Input.GetJoystickNames())
                {
                    if (string.IsNullOrEmpty(name)) continue;
                    _there = true;
                    _brand = PadDevices.BrandOf(name);
                    break;
                }
            }

            if (!_there) return;
            state.Connected = true;
            state.Brand = _brand;
            state.Set(PadButton.South, Input.GetKey(KeyCode.JoystickButton0));
            state.Set(PadButton.East, Input.GetKey(KeyCode.JoystickButton1));
            state.Set(PadButton.West, Input.GetKey(KeyCode.JoystickButton2));
            state.Set(PadButton.North, Input.GetKey(KeyCode.JoystickButton3));
            state.Set(PadButton.LeftShoulder, Input.GetKey(KeyCode.JoystickButton4));
            state.Set(PadButton.RightShoulder, Input.GetKey(KeyCode.JoystickButton5));
            bool android = Application.platform == RuntimePlatform.Android;
            state.Set(PadButton.Select, Input.GetKey(android ? KeyCode.JoystickButton11 : KeyCode.JoystickButton6));
            state.Set(PadButton.Start, Input.GetKey(android ? KeyCode.JoystickButton10 : KeyCode.JoystickButton7));
            state.Left = new Vector2(Input.GetAxisRaw("Pad 1"), -Input.GetAxisRaw("Pad 2"));
            state.Right = new Vector2(0f, -Input.GetAxisRaw(android ? "Pad 4" : "Pad 5"));
            float x = Input.GetAxisRaw(android ? "Pad 5" : "Pad 6");
            float y = Input.GetAxisRaw(android ? "Pad 6" : "Pad 7") * (android ? -1f : 1f);
            state.Set(PadButton.DpadLeft, x < -0.5f);
            state.Set(PadButton.DpadRight, x > 0.5f);
            state.Set(PadButton.DpadUp, y > 0.5f);
            state.Set(PadButton.DpadDown, y < -0.5f);
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>The browser's Gamepad API, read through the page (<c>GaliosDenPad.jslib</c>).</summary>
    public sealed class WebPad : IPad
    {
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int GaliosDen_ReadPad(float[] into);

        /// <summary>Buttons as a bit mask, the left stick, the right stick, the make.</summary>
        private readonly float[] _from = new float[6];

        public void Read(ref PadState state)
        {
            if (GaliosDen_ReadPad(_from) == 0) return;
            state.Connected = true;
            state.Buttons = (int)_from[0];
            state.Left = new Vector2(_from[1], -_from[2]);
            state.Right = new Vector2(_from[3], -_from[4]);
            state.Brand = (PadBrand)(int)_from[5];
        }
    }
#endif
}
