using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GaliosDen.Game.Gestures
{
    /// <summary>How the keyboard stands in for a finger during the current challenge.</summary>
    public enum KeyboardStyle
    {
        /// <summary>Arrows are swipes, Space is a press held while the key is down, A and D tap the left and right halves.</summary>
        Default,

        /// <summary>Lane challenges: Left and Right move a held finger one lane over.</summary>
        Lanes,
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
        private const int SideTapId = -102;
        private const int InjectedId = -200;
        private const int ForgottenId = -300;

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

        public KeyboardStyle Keyboard { get; set; }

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
            if (_stage == null || !Listening) return;

            float now = Time.unscaledTime;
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
                case SpaceId: return UnityEngine.Input.GetKey(KeyCode.Space) || UnityEngine.Input.GetKey(KeyCode.J);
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
            _recognizer.Down(ForgottenId, stage, Time.unscaledTime);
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
            var aim = KeyboardAim != null ? ActionSpace.ToStage(KeyboardAim().x, KeyboardAim().y) : ActionSpace.Thumb;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Space) || UnityEngine.Input.GetKeyDown(KeyCode.J)) _recognizer.Down(SpaceId, aim, now);
            if (UnityEngine.Input.GetKeyUp(KeyCode.Space) || UnityEngine.Input.GetKeyUp(KeyCode.J)) _recognizer.Up(SpaceId, aim, now);
            if (UnityEngine.Input.GetKeyDown(KeyCode.A)) SideTap(-0.5f, now);
            if (UnityEngine.Input.GetKeyDown(KeyCode.D)) SideTap(0.5f, now);

            if (Keyboard == KeyboardStyle.Lanes)
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow)) StepLane(-1, now);
                if (UnityEngine.Input.GetKeyDown(KeyCode.RightArrow)) StepLane(1, now);
                return;
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow)) KeySwipe(SwipeDirection.Left, aim);
            if (UnityEngine.Input.GetKeyDown(KeyCode.RightArrow)) KeySwipe(SwipeDirection.Right, aim);
            if (UnityEngine.Input.GetKeyDown(KeyCode.UpArrow)) KeySwipe(SwipeDirection.Up, aim);
            if (UnityEngine.Input.GetKeyDown(KeyCode.DownArrow)) KeySwipe(SwipeDirection.Down, aim);
        }

        private void SideTap(float x, float now)
        {
            var at = new Vector2(x * ActionSpace.HalfWidth, ActionSpace.Thumb.y);
            _recognizer.Down(SideTapId, at, now);
            _recognizer.Up(SideTapId, at, now);
        }

        /// <summary>A whole swipe in one key press: down, the stroke, up.</summary>
        private void KeySwipe(SwipeDirection direction, Vector2 aim)
        {
            var a = ActionSpace.FromStage(aim);
            var end = aim + Heading(direction) * 160f;
            _pending.Add(new GestureEvent(PlayerAction.Press(a.x, a.y), aim, aim, SpaceId - 10, false));
            _pending.Add(new GestureEvent(PlayerAction.Swipe(direction, a.x, a.y), end, aim, SpaceId - 10, false));
            _pending.Add(new GestureEvent(PlayerAction.Release(a.x, a.y), end, end, SpaceId - 10, false));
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
