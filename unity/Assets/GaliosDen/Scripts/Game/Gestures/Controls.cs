using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GaliosDen.Game.Gestures
{
    /// <summary>What the player touched last: it decides whether keys and the focus ring show.</summary>
    public enum ControlDevice
    {
        /// <summary>A finger or a mouse. Nothing on screen talks about keys.</summary>
        Pointer,
        Keyboard,
        Pad,
    }

    /// <summary>What a key or a pad button means. One key may mean two things on two screens (Q: the ability in a fight, the tab before in the Hall).</summary>
    public enum Act
    {
        /// <summary>The tap: Space, J, the pad's lower face button.</summary>
        Strike,
        Left,
        Right,
        Up,
        Down,
        Health,
        Rage,
        Ability,
        Trick,
        Satchel,
        Pact,
        Pause,
        Back,
        Confirm,
        TabLeft,
        TabRight,
        PageUp,
        PageDown,
        Count,
    }

    /// <summary>The keys as they are this frame. The device, or a test's own.</summary>
    public interface IKeys
    {
        /// <summary>Called once at the start of a frame, before anything is asked.</summary>
        void NextFrame();

        bool Down(KeyCode key);

        bool Held(KeyCode key);

        bool Up(KeyCode key);
    }

    /// <summary>
    /// The one place the game reads keys and pads. Once a frame, before
    /// anything else, the keyboard and the pad are turned into <see cref="Act"/>s,
    /// so a fight, a menu and a test all see the same thing. The pointer keeps
    /// its own path (<see cref="GestureInput"/> and the event system); this
    /// class only notes that it moved, because the focus ring and the key
    /// names step aside for it.
    /// </summary>
    public static class Controls
    {
        /// <summary>The stick counts as pushed from here on...</summary>
        public const float StickOn = 0.55f;

        /// <summary>...until it falls back under this, so a stick resting near the line does not chatter.</summary>
        public const float StickOff = 0.35f;

        /// <summary>A stick that leans a little by itself (old pads do) says nothing.</summary>
        public const float DeadZone = 0.22f;

        /// <summary>The mouse has to travel this many pixels after a key before it takes over again.</summary>
        private const float PointerWakes = 12f;

        private const int Digits = 9;

        private static readonly KeyCode[][] KeyMap = Map();
        private static readonly PadButton[] PadMap = PadMapping();

        private static readonly bool[] DownNow = new bool[(int)Act.Count];
        private static readonly bool[] HeldNow = new bool[(int)Act.Count];
        private static readonly bool[] UpNow = new bool[(int)Act.Count];

        private static IKeys _keys = new DeviceKeys();
        private static IPad _pad;
        private static PadState _now;
        private static PadState _before;
        private static Act? _stick;
        private static int _frame = -1;
        private static Vector2 _mouse;
        private static bool _mouseKnown;

        /// <summary>The keyboard; tests put their own here. Null puts the device back.</summary>
        public static IKeys Keys
        {
            get => _keys;
            set => _keys = value ?? new DeviceKeys();
        }

        /// <summary>The pad; tests put their own here. Null puts the device back.</summary>
        public static IPad Pad
        {
            get => _pad ?? (_pad = PadDevices.ForThisDevice());
            set => _pad = value;
        }

        /// <summary>What the player used last.</summary>
        public static ControlDevice Last { get; private set; } = ControlDevice.Pointer;

        /// <summary>A key or a pad was used last: key names and the focus ring may show.</summary>
        public static bool ByKeys => Last != ControlDevice.Pointer;

        public static bool PadConnected => _now.Connected;

        /// <summary>Whose names and shapes the pad's buttons carry.</summary>
        public static PadBrand Brand { get; private set; }

        /// <summary>Raised when <see cref="Last"/> changes, so what names a key can be written again.</summary>
        public static event Action DeviceChanged;

        /// <summary>The pad the player was holding went away.</summary>
        public static event Action PadLost;

        /// <summary>The number key pressed this frame (1 to 9), or 0.</summary>
        public static int Digit { get; private set; }

        /// <summary>Where the arrows, the D-pad or the stick point, at most 1 long; the stick is analog. As the player sees the screen.</summary>
        public static Vector2 Aim { get; private set; }

        /// <summary>The stick alone, after the dead zone, as the player sees the screen.</summary>
        public static Vector2 Stick { get; private set; }

        /// <summary>The direction the stick was pushed in this frame, or null: what tells a stick's push from an arrow key's.</summary>
        public static Act? StickPush { get; private set; }

        /// <summary>The right stick, up and down, for scrolling a page.</summary>
        public static float Scroll { get; private set; }

        /// <summary>A name is being typed: the letters belong to it.</summary>
        public static bool Typing { get; private set; }

        public static bool Down(Act act) => DownNow[(int)act];

        public static bool Held(Act act) => HeldNow[(int)act];

        public static bool Up(Act act) => UpNow[(int)act];

        /// <summary>The keys of an act, the one worth naming first.</summary>
        public static KeyCode KeyOf(Act act) => KeyMap[(int)act][0];

        /// <summary>The pad's button for an act.</summary>
        public static PadButton ButtonOf(Act act) => PadMap[(int)act];

        /// <summary>The clock presses are timed by; tests that run faster than real time put their own here.</summary>
        public static Func<float> Clock { get; set; }

        /// <summary>Seconds on that clock.</summary>
        public static float Now => Clock != null ? Clock() : Time.unscaledTime;

        /// <summary>Reads the devices, once a frame however often it is asked. Everything that asks about a key calls it first.</summary>
        public static void Poll()
        {
            if (Time.frameCount == _frame) return;
            _frame = Time.frameCount;
            Read();
        }

        /// <summary>Forgets every device and what was held (a test's end).</summary>
        public static void Reset()
        {
            _keys = new DeviceKeys();
            _pad = null;
            Clock = null;
            _now = default;
            _before = default;
            _stick = StickPush = null;
            _mouseKnown = false;
            _frame = -1;
            Digit = 0;
            Aim = Stick = Vector2.zero;
            Scroll = 0f;
            Array.Clear(DownNow, 0, DownNow.Length);
            Array.Clear(HeldNow, 0, HeldNow.Length);
            Array.Clear(UpNow, 0, UpNow.Length);
            Use(ControlDevice.Pointer);
        }

        private static void Read()
        {
            _keys.NextFrame();
            Typing = IsTyping();
            _before = _now;
            _now = default;
            Pad.Read(ref _now);
            if (_now.Connected) Brand = _now.Brand;
            var stick = Lean(_now.Left);
            var wasStick = _stick;
            _stick = StickAct(_now.Left, _stick);

            bool key = false;
            bool pad = false;
            for (int i = 0; i < (int)Act.Count; i++)
            {
                bool keyDown = false, keyHeld = false, keyUp = false;
                var codes = KeyMap[i];
                for (int k = 0; k < codes.Length; k++)
                {
                    if (Typing && TypesInto(codes[k])) continue;
                    keyDown |= _keys.Down(codes[k]);
                    keyHeld |= _keys.Held(codes[k]);
                    keyUp |= _keys.Up(codes[k]);
                }

                var button = PadMap[i];
                bool padHeld = _now.Has(button) || _stick == (Act)i;
                bool padWas = _before.Has(button) || wasStick == (Act)i;
                DownNow[i] = keyDown || (padHeld && !padWas);
                HeldNow[i] = keyHeld || padHeld;
                UpNow[i] = (keyUp && !HeldNow[i]) || (padWas && !padHeld && !keyHeld);
                key |= keyDown;
                pad |= padHeld && !padWas;
            }

            Digit = 0;
            if (!Typing)
            {
                for (int i = 1; i <= Digits; i++)
                {
                    if (!_keys.Down(KeyCode.Alpha0 + i) && !_keys.Down(KeyCode.Keypad0 + i)) continue;
                    Digit = i;
                    key = true;
                    break;
                }
            }

            StickPush = _stick != wasStick ? _stick : null;

            // A Topsy-Turvy heir's picture is shown upside down: the arrow that points where the
            // player sees left is the picture's right, exactly as a swipe there would be.
            float turn = Challenges.ScreenTurn.On ? -1f : 1f;
            if (turn < 0f) TurnArrows();
            var keys = new Vector2((HeldNow[(int)Act.Right] ? 1f : 0f) - (HeldNow[(int)Act.Left] ? 1f : 0f),
                (HeldNow[(int)Act.Up] ? 1f : 0f) - (HeldNow[(int)Act.Down] ? 1f : 0f));
            Stick = stick * turn;
            Aim = Stick.sqrMagnitude > 0f ? Stick : keys.sqrMagnitude > 1f ? keys.normalized : keys;
            Scroll = Mathf.Abs(_now.Right.y) > DeadZone ? _now.Right.y * turn : 0f;
            pad |= Scroll != 0f;

            bool pointer = PointerMoved();
            if (_before.Connected && !_now.Connected && Last == ControlDevice.Pad)
            {
                Use(ControlDevice.Pointer);
                PadLost?.Invoke();
            }

            if (pad) Use(ControlDevice.Pad);
            else if (key) Use(ControlDevice.Keyboard);
            else if (pointer) Use(ControlDevice.Pointer);
        }

        private static void Use(ControlDevice device)
        {
            if (device != ControlDevice.Pointer) _mouseKnown = false; // the mouse is measured from where it rests now
            if (Last == device) return;
            Last = device;
            DeviceChanged?.Invoke();
        }

        private static void TurnArrows()
        {
            Swap(DownNow, Act.Left, Act.Right);
            Swap(HeldNow, Act.Left, Act.Right);
            Swap(UpNow, Act.Left, Act.Right);
            Swap(DownNow, Act.Up, Act.Down);
            Swap(HeldNow, Act.Up, Act.Down);
            Swap(UpNow, Act.Up, Act.Down);
            if (StickPush == Act.Left) StickPush = Act.Right;
            else if (StickPush == Act.Right) StickPush = Act.Left;
            else if (StickPush == Act.Up) StickPush = Act.Down;
            else if (StickPush == Act.Down) StickPush = Act.Up;
        }

        private static void Swap(bool[] state, Act a, Act b) => (state[(int)a], state[(int)b]) = (state[(int)b], state[(int)a]);

        /// <summary>The stick after a round dead zone: nothing inside it, and a smooth start at its edge.</summary>
        public static Vector2 Lean(Vector2 stick)
        {
            float length = stick.magnitude;
            if (length <= DeadZone) return Vector2.zero;
            return stick / length * Mathf.Clamp01((length - DeadZone) / (0.95f - DeadZone));
        }

        /// <summary>The one direction a stick is pushed in, or null. It takes a clear push to start or to change, and a clear return to stop.</summary>
        public static Act? StickAct(Vector2 stick, Act? held)
        {
            float x = Mathf.Abs(stick.x), y = Mathf.Abs(stick.y);
            float most = Mathf.Max(x, y);
            if (most < (held.HasValue ? StickOff : StickOn)) return null;
            bool sideways = x > y;
            if (held.HasValue && most < StickOn) return held;
            if (held.HasValue)
            {
                // Between two directions the one already held keeps it until the other is clearly longer.
                bool wasSideways = held == Act.Left || held == Act.Right;
                if (wasSideways != sideways && Mathf.Max(x, y) < Mathf.Min(x, y) * 1.25f) sideways = wasSideways;
                if ((sideways ? x : y) < StickOff) return held;
            }

            return sideways ? (stick.x < 0f ? Act.Left : Act.Right) : stick.y < 0f ? Act.Down : Act.Up;
        }

        private static bool PointerMoved()
        {
            if (Input.touchCount > 0 || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) return true;
            if (!Input.mousePresent) return false;
            Vector2 at = Input.mousePosition;
            if (!_mouseKnown)
            {
                _mouse = at;
                _mouseKnown = true;
                return false;
            }

            if (Last != ControlDevice.Pointer && (at - _mouse).sqrMagnitude < PointerWakes * PointerWakes) return false;
            bool moved = at != _mouse;
            _mouse = at;
            return moved;
        }

        private static bool IsTyping()
        {
            var events = EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;
            return selected != null && selected.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
        }

        /// <summary>The keys a text field needs for itself: letters, digits, Space and the arrows that move its caret.</summary>
        private static bool TypesInto(KeyCode key) =>
            key == KeyCode.Space || key == KeyCode.LeftArrow || key == KeyCode.RightArrow || (key >= KeyCode.A && key <= KeyCode.Z);

        private static KeyCode[][] Map()
        {
            var map = new KeyCode[(int)Act.Count][];
            map[(int)Act.Strike] = new[] { KeyCode.Space, KeyCode.J };
            map[(int)Act.Left] = new[] { KeyCode.LeftArrow, KeyCode.A };
            map[(int)Act.Right] = new[] { KeyCode.RightArrow, KeyCode.D };
            map[(int)Act.Up] = new[] { KeyCode.UpArrow, KeyCode.W };
            map[(int)Act.Down] = new[] { KeyCode.DownArrow, KeyCode.S };
            map[(int)Act.Health] = new[] { KeyCode.H };
            map[(int)Act.Rage] = new[] { KeyCode.R };
            map[(int)Act.Ability] = new[] { KeyCode.Q };
            map[(int)Act.Trick] = new[] { KeyCode.G };
            map[(int)Act.Satchel] = new[] { KeyCode.I };
            map[(int)Act.Pact] = new[] { KeyCode.T };
            map[(int)Act.Pause] = new[] { KeyCode.P };
            map[(int)Act.Back] = new[] { KeyCode.Escape };
            map[(int)Act.Confirm] = new[] { KeyCode.Return, KeyCode.KeypadEnter };
            map[(int)Act.TabLeft] = new[] { KeyCode.Q };
            map[(int)Act.TabRight] = new[] { KeyCode.E };
            map[(int)Act.PageUp] = new[] { KeyCode.PageUp };
            map[(int)Act.PageDown] = new[] { KeyCode.PageDown };
            return map;
        }

        private static PadButton[] PadMapping()
        {
            var map = new PadButton[(int)Act.Count];
            map[(int)Act.Strike] = PadButton.South;
            map[(int)Act.Left] = PadButton.DpadLeft;
            map[(int)Act.Right] = PadButton.DpadRight;
            map[(int)Act.Up] = PadButton.DpadUp;
            map[(int)Act.Down] = PadButton.DpadDown;
            map[(int)Act.Health] = PadButton.West;
            map[(int)Act.Rage] = PadButton.North;
            map[(int)Act.Ability] = PadButton.RightShoulder;
            map[(int)Act.Trick] = PadButton.LeftShoulder;
            map[(int)Act.Satchel] = PadButton.Select;
            map[(int)Act.Pact] = PadButton.LeftStick;
            map[(int)Act.Pause] = PadButton.Start;
            map[(int)Act.Back] = PadButton.East;
            map[(int)Act.Confirm] = PadButton.South;
            map[(int)Act.TabLeft] = PadButton.LeftShoulder;
            map[(int)Act.TabRight] = PadButton.RightShoulder;
            map[(int)Act.PageUp] = PadButton.LeftTrigger;
            map[(int)Act.PageDown] = PadButton.RightTrigger;
            return map;
        }

        /// <summary>The keyboard itself.</summary>
        private sealed class DeviceKeys : IKeys
        {
            public void NextFrame()
            {
            }

            public bool Down(KeyCode key) => Input.GetKeyDown(key);

            public bool Held(KeyCode key) => Input.GetKey(key);

            public bool Up(KeyCode key) => Input.GetKeyUp(key);
        }
    }
}
