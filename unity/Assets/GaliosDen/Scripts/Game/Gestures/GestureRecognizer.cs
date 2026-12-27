using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using UnityEngine;

namespace GaliosDen.Game.Gestures
{
    /// <summary>One recognised input, with where it happened on the stage for the views' touch feedback.</summary>
    public readonly struct GestureEvent
    {
        public GestureEvent(PlayerAction action, Vector2 stage, Vector2 from, int pointer, bool injected, bool lost = false)
        {
            Action = action;
            Stage = stage;
            From = from;
            Pointer = pointer;
            Injected = injected;
            Lost = lost;
        }

        public PlayerAction Action { get; }

        /// <summary>Where the finger is now, in stage units.</summary>
        public Vector2 Stage { get; }

        /// <summary>For a swipe, where the stroke started; otherwise the same as <see cref="Stage"/>.</summary>
        public Vector2 From { get; }

        public int Pointer { get; }

        /// <summary>Played by the autopilot rather than a person.</summary>
        public bool Injected { get; }

        /// <summary>A release nobody made on purpose: the finger left while the game was paused or the app was away.</summary>
        public bool Lost { get; }
    }

    /// <summary>
    /// Thresholds for telling a tap from a swipe, in stage units (the stage is
    /// 1080 wide, so on a phone one unit is about 0.06 mm). A swipe needs
    /// both distance and speed: a rolling thumb on a tap never travels far
    /// enough, and a slow drag or trace never moves fast enough.
    /// </summary>
    public sealed class GestureSettings
    {
        /// <summary>About 6 mm on a phone: further than any tap wobbles.</summary>
        public float SwipeMinDistance = 100f;

        /// <summary>About 85 mm/s on a phone, over the last <see cref="VelocityWindow"/>: a flick, not a drag.</summary>
        public float SwipeMinSpeed = 1400f;

        /// <summary>The window the speed is measured over, so a flick after a hold still counts.</summary>
        public float VelocityWindow = 0.09f;

        /// <summary>Moves shorter than this are not reported.</summary>
        public float MoveEpsilon = 1.5f;
    }

    /// <summary>
    /// Turns raw pointer samples into the core's gesture grammar: Press, any
    /// number of Moves, at most one Swipe once the finger has travelled far
    /// and fast enough, then Release. Pure logic with no Unity input calls,
    /// so tests can feed it samples. Every finger presses and releases; only
    /// the first finger down moves and swipes, and in single-finger mode the
    /// others are ignored entirely (a second thumb must not restart a trace).
    /// </summary>
    public sealed class GestureRecognizer
    {
        private const int MaxPointers = 6;
        private const int Samples = 12;

        private readonly Pointer[] _pointers = new Pointer[MaxPointers];
        private readonly List<GestureEvent> _output;
        private int _primary = int.MinValue;

        public GestureRecognizer(List<GestureEvent> output, GestureSettings settings = null)
        {
            _output = output;
            Settings = settings ?? new GestureSettings();
            for (int i = 0; i < MaxPointers; i++) _pointers[i] = new Pointer();
        }

        public GestureSettings Settings { get; }

        /// <summary>Ignore every finger but the first: for traces and lane drags.</summary>
        public bool SingleFinger { get; set; }

        /// <summary>True while any finger is down.</summary>
        public bool AnyDown
        {
            get
            {
                for (int i = 0; i < MaxPointers; i++) if (_pointers[i].Active) return true;
                return false;
            }
        }

        public void Down(int id, Vector2 stage, float time)
        {
            if (Find(id) != null) return;
            bool primary = !HasPrimary();
            if (!primary && SingleFinger) return;
            var p = Free();
            if (p == null) return;
            p.Begin(id, stage, time);
            if (primary) _primary = id;
            Emit(PlayerAction.Press(Ax(stage).x, Ax(stage).y), stage, stage, id);
        }

        public void Move(int id, Vector2 stage, float time)
        {
            var p = Find(id);
            if (p == null || id != _primary) return;
            p.Sample(stage, time);
            if ((stage - p.Last).sqrMagnitude < Settings.MoveEpsilon * Settings.MoveEpsilon) return;
            p.Last = stage;
            var a = Ax(stage);
            Emit(PlayerAction.Move(a.x, a.y), stage, stage, id);
            TrySwipe(p, stage, time);
        }

        public void Up(int id, Vector2 stage, float time)
        {
            var p = Find(id);
            if (p == null) return;
            if (id == _primary)
            {
                // A fast flick can start and end between two frames: judge the last stretch before letting go.
                p.Sample(stage, time);
                if ((stage - p.Last).sqrMagnitude >= Settings.MoveEpsilon * Settings.MoveEpsilon)
                {
                    var m = Ax(stage);
                    Emit(PlayerAction.Move(m.x, m.y), stage, stage, id);
                    p.Last = stage;
                }

                TrySwipe(p, stage, time);
                _primary = int.MinValue;
            }

            p.Active = false;
            var a = Ax(stage);
            Emit(PlayerAction.Release(a.x, a.y), stage, stage, id);
        }

        /// <summary>
        /// Releases, where they were last seen, the fingers that
        /// <paramref name="stillDown"/> no longer knows: they left while nobody
        /// was reading (a pause, a call), and whatever they were holding must
        /// hear of it. No move and no swipe comes with it.
        /// </summary>
        public void ReleaseLost(Func<int, bool> stillDown)
        {
            for (int i = 0; i < MaxPointers; i++)
            {
                var p = _pointers[i];
                if (!p.Active || stillDown(p.Id)) continue;
                p.Active = false;
                if (p.Id == _primary) _primary = int.MinValue;
                var a = Ax(p.Last);
                _output.Add(new GestureEvent(PlayerAction.Release(a.x, a.y), p.Last, p.Last, p.Id, false, true));
            }
        }

        /// <summary>Lets go of every finger without reporting anything: a challenge ended under them.</summary>
        public void Reset()
        {
            for (int i = 0; i < MaxPointers; i++) _pointers[i].Active = false;
            _primary = int.MinValue;
        }

        private void TrySwipe(Pointer p, Vector2 stage, float time)
        {
            if (p.Swiped) return;
            var travel = stage - p.Start;
            if (travel.magnitude < Settings.SwipeMinDistance) return;

            var recent = p.Recent(time, Settings.VelocityWindow, out float span);
            float recentSpeed = span > 1e-4f ? recent.magnitude / span : 0f;
            float meanSpeed = travel.magnitude / Mathf.Max(1e-4f, time - p.StartTime);
            if (recentSpeed < Settings.SwipeMinSpeed && meanSpeed < Settings.SwipeMinSpeed) return;

            // The flick's own direction wins over a slow drag that came before it.
            var heading = recentSpeed >= Settings.SwipeMinSpeed && recent.magnitude > Settings.SwipeMinDistance * 0.3f ? recent : travel;
            p.Swiped = true;
            var start = Ax(p.Start);
            Emit(PlayerAction.Swipe(Direction(heading), start.x, start.y), stage, p.Start, p.Id);
        }

        public static SwipeDirection Direction(Vector2 heading)
        {
            if (Mathf.Abs(heading.x) >= Mathf.Abs(heading.y)) return heading.x < 0 ? SwipeDirection.Left : SwipeDirection.Right;
            return heading.y < 0 ? SwipeDirection.Down : SwipeDirection.Up;
        }

        private void Emit(PlayerAction action, Vector2 stage, Vector2 from, int id) =>
            _output.Add(new GestureEvent(action, stage, from, id, false));

        private static Vector2 Ax(Vector2 stage) => ActionSpace.FromStage(stage);

        private bool HasPrimary()
        {
            if (_primary == int.MinValue) return false;
            return Find(_primary) != null;
        }

        private Pointer Find(int id)
        {
            for (int i = 0; i < MaxPointers; i++)
            {
                if (_pointers[i].Active && _pointers[i].Id == id) return _pointers[i];
            }

            return null;
        }

        private Pointer Free()
        {
            for (int i = 0; i < MaxPointers; i++)
            {
                if (!_pointers[i].Active) return _pointers[i];
            }

            return null;
        }

        private sealed class Pointer
        {
            private readonly Vector2[] _positions = new Vector2[Samples];
            private readonly float[] _times = new float[Samples];
            private int _count;
            private int _head;

            public int Id;
            public bool Active;
            public bool Swiped;
            public Vector2 Start;
            public Vector2 Last;
            public float StartTime;

            public void Begin(int id, Vector2 stage, float time)
            {
                Id = id;
                Active = true;
                Swiped = false;
                Start = stage;
                Last = stage;
                StartTime = time;
                _count = 0;
                _head = 0;
                Sample(stage, time);
            }

            public void Sample(Vector2 stage, float time)
            {
                _positions[_head] = stage;
                _times[_head] = time;
                _head = (_head + 1) % Samples;
                if (_count < Samples) _count++;
            }

            /// <summary>How far the finger went over roughly the last <paramref name="window"/> seconds.</summary>
            public Vector2 Recent(float now, float window, out float span)
            {
                int newest = (_head - 1 + Samples) % Samples;
                int oldest = newest;
                for (int i = 1; i < _count; i++)
                {
                    int index = (newest - i + Samples) % Samples;
                    if (now - _times[index] > window)
                    {
                        // Keep one sample past the window so a single long frame still measures something.
                        oldest = index;
                        break;
                    }

                    oldest = index;
                }

                span = _times[newest] - _times[oldest];
                return _positions[newest] - _positions[oldest];
            }
        }
    }
}
