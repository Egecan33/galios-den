using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GaliosDen.Game.Gestures
{
    /// <summary>How keys and a pad stand in for a finger during the current challenge.</summary>
    public enum KeyboardStyle
    {
        /// <summary>Arrows are swipes, the tap key is a press held while the key is down.</summary>
        Default,

        /// <summary>Lane challenges: Left and Right move a held finger one lane over.</summary>
        Lanes,

        /// <summary>Two halves to tap: Left taps the left one, Right the right one.</summary>
        Sides,

        /// <summary>A shape to draw: each arrow draws to the next dot, a wrong one lifts the pen.</summary>
        Trace,

        /// <summary>Something to hit anywhere: the arrows move a crosshair, the tap key taps there.</summary>
        Cursor,

        /// <summary>A few things to pick from: the arrows move a ring from one to the next, the tap key taps it, a number taps that one.</summary>
        Spots,
    }

    /// <summary>
    /// What keys and pads need to know of the challenge on screen. A finger
    /// sees where things are and goes there; a key has to be told. All places
    /// are in stage units, as drawn.
    /// </summary>
    public interface IKeyTargets
    {
        KeyboardStyle Keyboard { get; }

        /// <summary>The dots to draw through, in order, in action space; null when there is nothing to draw.</summary>
        IReadOnlyList<ActionPoint> KeyPath { get; }

        /// <summary>How many of them the pen has reached.</summary>
        int KeyPathReached { get; }

        /// <summary>Where the crosshair waits when the challenge starts.</summary>
        Vector2 KeyCursorStart { get; }

        /// <summary>The crosshair is over what it hunts: it slows down there, as a finger does.</summary>
        bool KeyCursorOver(Vector2 at);

        /// <summary>How many things can be picked now; 0 while none can.</summary>
        int KeySpots { get; }

        /// <summary>The one the ring starts on.</summary>
        int KeySpotStart { get; }

        Vector2 KeySpot(int index);

        float KeySpotRadius { get; }
    }

    /// <summary>
    /// Touch, mouse and keyboard to <see cref="PlayerAction"/>s for the active
    /// challenge, in action space. Every action, a person's or the
    /// autopilot's (<see cref="Inject"/>), leaves through <see cref="Emitted"/>,
    /// so the views animate the same either way. Runs early in the frame, so
    /// the presenter judges this frame's input before it moves the clock.
    /// Taps that start on a UI button (potions, pause) are left to the button.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public sealed class GestureInput : MonoBehaviour
    {
        private const int MouseId = -1;
        private const int SpaceId = -100;
        private const int LaneId = -101;
        private const int KeyId = -110;
        private const int InjectedId = -200;
        private const int ForgottenId = -300;

        /// <summary>How fast the crosshair crosses the stage, and how much of that is left over its target.</summary>
        private const float CursorSpeed = 760f;

        private const float CursorOver = 0.5f;

        /// <summary>The crosshair stays this far inside the stage.</summary>
        private const float CursorEdge = 40f;

        /// <summary>An arrow within 60 degrees of the way to the next dot draws there...</summary>
        private const float TraceAccepts = 0.5f;

        /// <summary>...one more than 80 degrees off is a slip and lifts the pen; between the two it does nothing.</summary>
        private const float TraceSlips = 0.17f;

        /// <summary>A slanted stroke pressed as two arrows is one stroke: the second one may come this much later.</summary>
        private const float TraceTogether = 0.12f;

        /// <summary>After a touch, the simulated mouse events of the same finger are ignored this long.</summary>
        private const float TouchShadowSeconds = 0.6f;

        private readonly List<GestureEvent> _pending = new List<GestureEvent>(16);
        private GestureRecognizer _recognizer;
        private Func<int, bool> _stillDown;
        private RectTransform _stage;
        private Camera _stageCamera;
        private float _lastTouch = -10f;
        private bool _mouseDown;
        private bool _laneDown;
        private int _lane;
        private Vector2 _cursor;
        private int _spot;
        private int _spots;
        private bool _penDown;
        private Vector2 _penWay;
        private float _penAt = -10f;
        private Vector2 _injectedAt;
        private bool _injectedDown;

        /// <summary>Every recognised action, real or injected, in the order it happened.</summary>
        public event Action<GestureEvent> Emitted;

        public GestureSettings Settings => _recognizer.Settings;

        /// <summary>
        /// Real input is read and passed on; off while the autopilot plays, no
        /// challenge listens or the game is paused. A finger that was down when
        /// it went off is kept: if it is gone when listening starts again, its
        /// release is reported then, before the clock moves on.
        /// </summary>
        public bool Listening { get; set; } = true;

        /// <summary>What the arrows and the tap key act on now; null between challenges.</summary>
        public IKeyTargets Targets { get; private set; }

        private KeyboardStyle Style => Targets != null ? Targets.Keyboard : KeyboardStyle.Default;

        /// <summary>A new challenge: the crosshair and the ring go to their starting places.</summary>
        public void Aim(IKeyTargets targets)
        {
            Targets = targets;
            _cursor = targets != null ? targets.KeyCursorStart : Vector2.zero;
            _spots = 0;
            _spot = 0;
            _penDown = false;
        }

        /// <summary>Where the crosshair is; false when this challenge has none.</summary>
        public bool KeyCursor(out Vector2 stage)
        {
            stage = _cursor;
            return Style == KeyboardStyle.Cursor;
        }

        /// <summary>Which of the things to pick the ring is on, or -1 while nothing can be picked.</summary>
        public int KeySpot => Style == KeyboardStyle.Spots && Targets.KeySpots > 0 && _spots == Targets.KeySpots ? _spot : -1;

        /// <summary>Where keyboard presses land, in action space; the thumb point when null. A bomb view aims it at the bomb.</summary>
        public Func<Vector2> KeyboardAim { get; set; }

        public bool SingleFinger
        {
            get => _recognizer.SingleFinger;
            set => _recognizer.SingleFinger = value;
        }

        /// <summary>The stage the screen is mapped through; <paramref name="camera"/> is null for an overlay canvas.</summary>
        public void Bind(RectTransform stage, Camera camera)
        {
            _stage = stage;
            _stageCamera = camera;
        }

        private void Awake()
        {
            _recognizer = new GestureRecognizer(_pending);
            _stillDown = StillDown;
        }

        /// <summary>
        /// Plays an action as if a finger did it: the autopilot's path. It goes
        /// out through <see cref="Emitted"/> at once, exactly like real input.
        /// </summary>
        public void Inject(PlayerAction action)
        {
            var at = ActionSpace.ToStage(action.X, action.Y);
            var from = at;
            switch (action.Kind)
            {
                case ActionKind.Press:
                    _injectedDown = true;
                    _injectedAt = at;
                    break;
                case ActionKind.Move:
                    _injectedAt = at;
                    break;
                case ActionKind.Release:
                    _injectedDown = false;
                    break;
                case ActionKind.Swipe:
                    // A swipe reports where it started; the finger is already a stroke away.
                    from = at;
                    at = from + Heading(action.Direction) * 160f;
                    _injectedAt = at;
                    break;
            }

            Raise(new GestureEvent(action, at, from, InjectedId, true));
        }

        /// <summary>Forgets every finger; call when a challenge ends under them.</summary>
        public void ResetPointers()
        {
            _recognizer.Reset();
            _mouseDown = false;
            _laneDown = false;
            _injectedDown = false;
            _penDown = false;
            _pending.Clear();
        }

        /// <summary>The autopilot's finger, for the ghost cursor: down and where.</summary>
        public bool InjectedFinger(out Vector2 stage)
        {
            stage = _injectedAt;
            return _injectedDown;
        }

        public static Vector2 Heading(SwipeDirection direction)
        {
            switch (direction)
            {
                case SwipeDirection.Left: return Vector2.left;
                case SwipeDirection.Right: return Vector2.right;
                case SwipeDirection.Up: return Vector2.up;
                case SwipeDirection.Down: return Vector2.down;
                default: return Vector2.zero;
            }
        }

        private void Update()
        {
            Controls.Poll();
            if (_stage == null || !Listening) return;

            float now = Controls.Now;
            _step = Mathf.Clamp(now - _read, 0f, 0.05f);
            _read = now;
            ReadTouches(now);
            ReadMouse(now);
            ReadKeyboard(now);
            LetGoOfLostFingers();
            Flush();
        }

        /// <summary>
        /// The device's word on every finger held here. Its up can go by unread
        /// while the game is paused, or never come at all (a call, the app
        /// switcher, a mouse let go outside the window); without this the chain
        /// of a Chain Haul stays pulled with no finger on it.
        /// </summary>
        private void LetGoOfLostFingers()
        {
            if (!_recognizer.AnyDown) return;
            _recognizer.ReleaseLost(_stillDown);
            if (_mouseDown && !UnityEngine.Input.GetMouseButton(0)) _mouseDown = false;
        }

        private bool StillDown(int id)
        {
            switch (id)
            {
                case MouseId: return UnityEngine.Input.GetMouseButton(0);
                case SpaceId: return Controls.Held(Act.Strike);
                case LaneId: return true; // the arrow keys' own finger: it stays in its lane until the challenge ends
                case ForgottenId: return false;
            }

            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                var touch = UnityEngine.Input.GetTouch(i);
                if (touch.fingerId == id) return touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
            }

            return false;
        }

        /// <summary>Test hook: a finger goes down that the device will not remember when asked, as after a call.</summary>
        public void SimulateForgottenFinger(Vector2 stage)
        {
            _recognizer.Down(ForgottenId, stage, Controls.Now);
            Flush();
        }

        /// <summary>Test hook: a real finger's tap, down and up at once.</summary>
        public void SimulateTap(Vector2 stage)
        {
            if (!Listening) return;
            _recognizer.Down(ForgottenId, stage, Time.unscaledTime);
            _recognizer.Up(ForgottenId, stage, Time.unscaledTime);
            Flush();
        }

        private void ReadTouches(float now)
        {
            int count = UnityEngine.Input.touchCount;
            if (count == 0) return;
            _lastTouch = now;
            var events = EventSystem.current;
            for (int i = 0; i < count; i++)
            {
                var touch = UnityEngine.Input.GetTouch(i);
                var stage = ToStage(touch.position);
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        if (events != null && events.IsPointerOverGameObject(touch.fingerId)) continue;
                        _recognizer.Down(touch.fingerId, stage, now);
                        break;
                    case TouchPhase.Moved:
                    case TouchPhase.Stationary:
                        _recognizer.Move(touch.fingerId, stage, now);
                        break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        _recognizer.Up(touch.fingerId, stage, now);
                        break;
                }
            }
        }

        private void ReadMouse(float now)
        {
            if (now - _lastTouch < TouchShadowSeconds || UnityEngine.Input.touchCount > 0) return;
            var stage = ToStage(UnityEngine.Input.mousePosition);
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                var events = EventSystem.current;
                if (events == null || !events.IsPointerOverGameObject())
                {
                    _recognizer.Down(MouseId, stage, now);
                    _mouseDown = true;
                }
            }
            else if (_mouseDown && UnityEngine.Input.GetMouseButton(0))
            {
                _recognizer.Move(MouseId, stage, now);
            }

            if (_mouseDown && UnityEngine.Input.GetMouseButtonUp(0))
            {
                _recognizer.Up(MouseId, stage, now);
                _mouseDown = false;
            }
        }

        private void ReadKeyboard(float now)
        {
            switch (Style)
            {
                case KeyboardStyle.Lanes:
                    if (Controls.Down(Act.Left)) StepLane(-1, now);
                    if (Controls.Down(Act.Right)) StepLane(1, now);
                    return;
                case KeyboardStyle.Trace:
                    for (int i = 0; i < Arrows.Length; i++)
                        if (Controls.Down(Arrows[i])) DrawOn(Heading(Swipes[i]), now);
                    return;
                case KeyboardStyle.Cursor:
                    MoveCursor();
                    if (Controls.Down(Act.Strike)) KeyTap(_cursor);
                    return;
                case KeyboardStyle.Spots:
                    PickSpot();
                    return;
                case KeyboardStyle.Sides:
                    if (Controls.Down(Act.Left)) KeyTap(new Vector2(-0.5f * ActionSpace.HalfWidth, ActionSpace.Thumb.y));
                    if (Controls.Down(Act.Right)) KeyTap(new Vector2(0.5f * ActionSpace.HalfWidth, ActionSpace.Thumb.y));
                    return;
            }

            var aim = KeyboardAim != null ? ActionSpace.ToStage(KeyboardAim().x, KeyboardAim().y) : ActionSpace.Thumb;
            if (Controls.Down(Act.Strike)) _recognizer.Down(SpaceId, aim, now);
            if (Controls.Up(Act.Strike)) _recognizer.Up(SpaceId, aim, now);
            for (int i = 0; i < Arrows.Length; i++)
                if (Controls.Down(Arrows[i])) KeySwipe(Swipes[i], aim);
        }

        private static readonly Act[] Arrows = { Act.Left, Act.Right, Act.Up, Act.Down };
        private static readonly SwipeDirection[] Swipes = { SwipeDirection.Left, SwipeDirection.Right, SwipeDirection.Up, SwipeDirection.Down };

        /// <summary>
        /// One arrow of a trace. The pen goes down on the first dot with the
        /// first right arrow and draws from dot to dot; the way to the next dot
        /// is judged as drawn, and a slanted one takes either of its two
        /// arrows. A wrong arrow is a finger lifted: the shape starts over.
        /// </summary>
        private void DrawOn(Vector2 way, float now)
        {
            var dots = Targets.KeyPath;
            if (dots == null || dots.Count < 2) return;
            int reached = Mathf.Min(Targets.KeyPathReached, dots.Count);
            int from = _penDown && reached > 0 ? reached - 1 : 0;
            if (from + 1 >= dots.Count) return;
            float along = Vector2.Dot(way, WayTo(dots, from + 1));
            if (along >= TraceAccepts)
            {
                if (!_penDown || reached == 0)
                {
                    LiftPen(dots);
                    Key(PlayerAction.Press(dots[0].X, dots[0].Y), dots[0]);
                    _penDown = true;
                }

                Key(PlayerAction.Move(dots[from + 1].X, dots[from + 1].Y), dots[from + 1]);
                _penWay = way;
                _penAt = now;
            }
            else if (along < TraceSlips)
            {
                bool other = now - _penAt < TraceTogether && way != _penWay && reached > 1 && Vector2.Dot(way, WayTo(dots, reached - 1)) > TraceSlips;
                if (!other) LiftPen(dots); // else: the second arrow of the slanted stroke just drawn
            }
        }

        /// <summary>The way from the dot before <paramref name="dot"/> to it, as drawn, 1 long.</summary>
        private static Vector2 WayTo(IReadOnlyList<ActionPoint> dots, int dot) =>
            (ActionSpace.ToStage(dots[dot]) - ActionSpace.ToStage(dots[dot - 1])).normalized;

        private void LiftPen(IReadOnlyList<ActionPoint> dots)
        {
            if (!_penDown) return;
            _penDown = false;
            var at = dots[Mathf.Clamp(Targets.KeyPathReached - 1, 0, dots.Count - 1)];
            Key(PlayerAction.Release(at.X, at.Y), at);
        }

        private void Key(PlayerAction action, ActionPoint at)
        {
            var stage = ActionSpace.ToStage(at);
            _pending.Add(new GestureEvent(action, stage, stage, KeyId, false));
            // Said at once: whether the pen reached a dot decides what the next arrow means.
            Flush();
        }

        /// <summary>When the devices were last read, and how long ago that was (a pause counts as one short frame).</summary>
        private float _read, _step;

        private void MoveCursor()
        {
            var aim = Controls.Aim;
            if (aim == Vector2.zero) return;
            float speed = CursorSpeed * (Targets.KeyCursorOver(_cursor) ? CursorOver : 1f);
            _cursor += aim * (speed * _step);
            _cursor.x = Mathf.Clamp(_cursor.x, CursorEdge - ActionSpace.HalfWidth, ActionSpace.HalfWidth - CursorEdge);
            _cursor.y = Mathf.Clamp(_cursor.y, CursorEdge - ActionSpace.HalfHeight, ActionSpace.HalfHeight - CursorEdge);
        }

        private void PickSpot()
        {
            int count = Targets.KeySpots;
            if (count != _spots)
            {
                _spots = count;
                _spot = count > 0 ? Mathf.Clamp(Targets.KeySpotStart, 0, count - 1) : 0;
            }

            if (count == 0) return;
            var push = Controls.StickPush;
            bool rows = Mathf.Abs(Targets.KeySpot(0).y - Targets.KeySpot(count - 1).y) > Targets.KeySpotRadius;
            if (rows && Controls.Stick.sqrMagnitude > 0.2f)
            {
                // Holes in two rows: the stick points straight at one, corners included.
                _spot = SpotBy(Controls.Stick, count);
                push = null;
            }

            for (int i = 0; i < Arrows.Length; i++)
            {
                if (!Controls.Down(Arrows[i])) continue;
                if (rows && push == null && Controls.Stick != Vector2.zero) continue; // that was the stick, already read
                _spot = NextSpot(_spot, Heading(Swipes[i]), count);
            }

            int digit = Controls.Digit;
            if (digit > 0 && digit <= count) _spot = digit - 1;
            else digit = 0;
            if (digit > 0 || Controls.Down(Act.Strike)) KeyTap(Targets.KeySpot(_spot));
        }

        /// <summary>The spot the stick points at from the middle of them all; with no push up or down the row stays.</summary>
        private int SpotBy(Vector2 stick, int count)
        {
            var middle = Vector2.zero;
            float wide = 0f, tall = 0f;
            for (int i = 0; i < count; i++) middle += Targets.KeySpot(i) / count;
            for (int i = 0; i < count; i++)
            {
                var off = Targets.KeySpot(i) - middle;
                wide = Mathf.Max(wide, Mathf.Abs(off.x));
                tall = Mathf.Max(tall, Mathf.Abs(off.y));
            }

            float row = Mathf.Abs(stick.y) > 0.38f ? Mathf.Sign(stick.y) : Mathf.Sign(Targets.KeySpot(_spot).y - middle.y);
            float column = Mathf.Abs(stick.x) > 0.38f ? Mathf.Sign(stick.x) : 0f;
            int best = _spot;
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var off = Targets.KeySpot(i) - middle;
                float d = (new Vector2(off.x / Mathf.Max(1f, wide), off.y / Mathf.Max(1f, tall)) - new Vector2(column, row)).sqrMagnitude;
                if (d >= nearest) continue;
                nearest = d;
                best = i;
            }

            return best;
        }

        /// <summary>The nearest spot that way; past the end of a row it comes round to the other end.</summary>
        private int NextSpot(int from, Vector2 way, int count)
        {
            var at = Targets.KeySpot(from);
            int best = -1, round = from;
            float nearest = float.MaxValue, farthest = 0f;
            for (int i = 0; i < count; i++)
            {
                if (i == from) continue;
                var off = Targets.KeySpot(i) - at;
                float along = Vector2.Dot(off, way);
                float across = Mathf.Abs(off.x * way.y - off.y * way.x);
                if (along > Targets.KeySpotRadius * 0.5f && across <= along * 1.2f)
                {
                    float d = along + across * 2f;
                    if (d < nearest)
                    {
                        nearest = d;
                        best = i;
                    }
                }
                else if (way.x != 0f && -along > farthest && across < Targets.KeySpotRadius)
                {
                    farthest = -along;
                    round = i;
                }
            }

            return best >= 0 ? best : round;
        }

        /// <summary>A whole tap in one key press.</summary>
        private void KeyTap(Vector2 at)
        {
            var a = ActionSpace.FromStage(at);
            _pending.Add(new GestureEvent(PlayerAction.Press(a.x, a.y), at, at, KeyId, false));
            _pending.Add(new GestureEvent(PlayerAction.Release(a.x, a.y), at, at, KeyId, false));
        }

        /// <summary>A whole swipe in one key press: down, the stroke, up.</summary>
        private void KeySwipe(SwipeDirection direction, Vector2 aim)
        {
            var a = ActionSpace.FromStage(aim);
            var end = aim + Heading(direction) * 160f;
            _pending.Add(new GestureEvent(PlayerAction.Press(a.x, a.y), aim, aim, KeyId, false));
            _pending.Add(new GestureEvent(PlayerAction.Swipe(direction, a.x, a.y), end, aim, KeyId, false));
            _pending.Add(new GestureEvent(PlayerAction.Release(a.x, a.y), end, end, KeyId, false));
        }

        private void StepLane(int step, float now)
        {
            if (!_laneDown)
            {
                _lane = Lanes.Middle;
                _laneDown = true;
                _recognizer.Down(LaneId, LaneStage(_lane), now);
            }

            _lane = Mathf.Clamp(_lane + step, Lanes.Left, Lanes.Right);
            _recognizer.Move(LaneId, LaneStage(_lane), now);
        }

        private static Vector2 LaneStage(int lane) => ActionSpace.ToStage(Lanes.CenterOf(lane), Lanes.HeroY);

        /// <summary>
        /// Where a pointer on the screen lies on the stage. A Topsy-Turvy heir's
        /// picture is shown upside down, so the pointer is turned back first: a
        /// swipe drawn to the left of the picture is that picture's left.
        /// </summary>
        public Vector2 ToStage(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_stage, Challenges.ScreenTurn.Point(screen), _stageCamera, out var local);
            return local;
        }

        private void Flush()
        {
            for (int i = 0; i < _pending.Count; i++) Raise(_pending[i]);
            _pending.Clear();
        }

        private void Raise(GestureEvent e) => Emitted?.Invoke(e);
    }
}
