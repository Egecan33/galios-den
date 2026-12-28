using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GaliosDen.Game.Tests.Keys
{
    /// <summary>
    /// Tests that press keys with no game on screen. The game an earlier test
    /// class left loaded would hear them too: it goes down, pauses, and stops the clock.
    /// </summary>
    public static class NoGame
    {
        public static IEnumerator Left()
        {
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.name != "Main" || !scene.isLoaded) continue;
                if (SceneManager.sceneCount == 1) SceneManager.SetActiveScene(SceneManager.CreateScene("Nothing " + Time.frameCount));
                yield return SceneManager.UnloadSceneAsync(scene);
            }

            Time.timeScale = 1f;
        }
    }

    /// <summary>A keyboard made of memory: tests press its keys, the game reads it as the real one.</summary>
    internal sealed class FakeKeys : IKeys
    {
        private readonly HashSet<KeyCode> _held = new HashSet<KeyCode>();
        private readonly HashSet<KeyCode> _down = new HashSet<KeyCode>();
        private readonly HashSet<KeyCode> _up = new HashSet<KeyCode>();
        private readonly Dictionary<KeyCode, float> _letGoAt = new Dictionary<KeyCode, float>();
        private readonly List<KeyCode> _next = new List<KeyCode>();
        private readonly List<KeyCode> _nextUp = new List<KeyCode>();
        private readonly List<KeyCode> _due = new List<KeyCode>();

        public void NextFrame()
        {
            _down.Clear();
            _up.Clear();
            _due.Clear();
            foreach (var pair in _letGoAt) if (Controls.Now >= pair.Value && _held.Contains(pair.Key)) _due.Add(pair.Key);
            _due.AddRange(_nextUp);
            _nextUp.Clear();
            foreach (var key in _due)
            {
                _letGoAt.Remove(key);
                if (_held.Remove(key)) _up.Add(key);
            }

            foreach (var key in _next)
            {
                if (_held.Add(key)) _down.Add(key);
            }

            _next.Clear();
        }

        public bool Down(KeyCode key) => _down.Contains(key);

        public bool Held(KeyCode key) => _held.Contains(key);

        public bool Up(KeyCode key) => _up.Contains(key);

        public void Hold(KeyCode key)
        {
            _letGoAt.Remove(key);
            _next.Add(key);
        }

        public void LetGo(KeyCode key) => _nextUp.Add(key);

        /// <summary>One press as a person's finger makes it: down on the next frame, up a moment later.</summary>
        public void Tap(KeyCode key, float seconds = 0.05f)
        {
            _next.Add(key);
            _letGoAt[key] = Controls.Now + seconds;
        }
    }

    /// <summary>A pad made of memory, with a stick or a D-pad for the directions.</summary>
    internal sealed class FakePad : IPad
    {
        public PadState State = new PadState { Connected = true };
        private readonly Dictionary<PadButton, float> _letGoAt = new Dictionary<PadButton, float>();
        private readonly List<PadButton> _due = new List<PadButton>();
        private float _stickBack = -1f;

        public void Read(ref PadState state)
        {
            _due.Clear();
            foreach (var pair in _letGoAt) if (Controls.Now >= pair.Value) _due.Add(pair.Key);
            foreach (var button in _due)
            {
                _letGoAt.Remove(button);
                LetGo(button);
            }

            if (_stickBack >= 0f && Controls.Now >= _stickBack)
            {
                _stickBack = -1f;
                State.Left = Vector2.zero;
            }

            state = State;
        }

        public void Hold(PadButton button) => State.Buttons |= 1 << (int)button;

        public void LetGo(PadButton button) => State.Buttons &= ~(1 << (int)button);

        public void Tap(PadButton button, float seconds = 0.05f)
        {
            Hold(button);
            _letGoAt[button] = Controls.Now + seconds;
        }

        public void Flick(Vector2 way, float seconds = 0.06f)
        {
            State.Left = way;
            _stickBack = Controls.Now + seconds;
        }
    }

    /// <summary>What the bot's hands are on.</summary>
    public enum Hands
    {
        Keyboard,
        Dpad,
        Stick,
    }

    /// <summary>
    /// A person at the keys: it looks at the challenge on screen, takes a
    /// moment to see and another for every key, and presses keys. It never
    /// touches a pointer and never hands the game an action.
    /// </summary>
    internal sealed class KeyPlayer
    {
        /// <summary>Seeing something new and starting to act on it.</summary>
        private const float Sees = 0.3f;

        /// <summary>Between two presses of one hand that knows where it is going.</summary>
        private const float Beat = 0.13f;

        private static readonly Vector2[] Four = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };

        private readonly Hands _hands;
        private readonly FakeKeys _keys;
        private readonly FakePad _pad;
        private readonly IRandom _random;
        private Challenge _challenge;
        private IKeyTargets _targets;
        private Func<int> _spot;
        private Func<Vector2> _cursor;
        private IReadOnlyList<ScheduledAction> _plan;
        private int _at;
        private float _nextAt;
        private int _lane;
        private int _lastSeen;
        private int _lastRune;
        private bool _left;

        public KeyPlayer(Hands hands, FakeKeys keys, FakePad pad, ulong seed)
        {
            _hands = hands;
            _keys = keys;
            _pad = pad;
            _random = new SeededRandom(seed);
        }

        /// <summary>Hands that do not slip but are never exact: 30 ms of error either way, six and a half presses a second.</summary>
        private static readonly PilotSkill Skill = new PilotSkill(0.03, 0, 6.5);

        /// <summary>
        /// Whether these same hands would have answered it with a finger. Timing
        /// is human, so now and then they miss a beat whatever they press; those
        /// misses say nothing about the keys. A frame late must land too.
        /// </summary>
        public static bool AFingerLandsIt(Func<Challenge> make, ulong seed)
        {
            for (int late = 0; late <= 1; late++)
            {
                var challenge = make();
                foreach (var step in challenge.PlanSolution(Skill, new SeededRandom(seed)))
                {
                    double at = step.At + late / 60.0;
                    if (at > challenge.Elapsed) challenge.Advance(at - challenge.Elapsed);
                    if (challenge.IsDone) break;
                    challenge.Handle(step.Action);
                }

                while (!challenge.IsDone && challenge.Elapsed < 60) challenge.Advance(1 / 60.0);
                foreach (var verdict in challenge.Verdicts) if (!verdict.Landed) return false;
            }

            return true;
        }

        public void Meet(Challenge challenge, IKeyTargets targets, Func<int> spot, Func<Vector2> cursor)
        {
            _challenge = challenge;
            _targets = targets;
            _spot = spot;
            _cursor = cursor;
            _plan = challenge.PlanSolution(Skill, _random);
            _at = 0;
            _nextAt = Sees;
            _lane = Lanes.Middle;
            _lastSeen = -1;
            _lastRune = 0;
            _left = true;
            Steer(Vector2.zero);
        }

        /// <summary>Off the keys, as after an attack.</summary>
        public void LetGo()
        {
            Steer(Vector2.zero);
            _keys.LetGo(KeyCode.Space);
            _pad.LetGo(PadButton.South);
        }

        /// <summary>One frame of looking and pressing.</summary>
        public void Play()
        {
            float now = (float)_challenge.Elapsed;
            switch (_targets.Keyboard)
            {
                case KeyboardStyle.Lanes:
                    Dodge(now);
                    return;
                case KeyboardStyle.Trace:
                    Trace(now);
                    return;
                case KeyboardStyle.Cursor:
                    Aim(now);
                    return;
                case KeyboardStyle.Spots:
                    Pick(now);
                    return;
                case KeyboardStyle.Sides:
                    if (now < _nextAt) return;
                    Arrow(_left ? Vector2.left : Vector2.right, 0.04f);
                    _left = !_left;
                    _nextAt = now + 0.15f;
                    return;
                default:
                    Answer(now);
                    return;
            }
        }

        /// <summary>Taps, holds and swipes at the moments a person would aim for.</summary>
        private void Answer(float now)
        {
            while (_at < _plan.Count && _plan[_at].At <= now + 0.008)
            {
                var action = _plan[_at].Action;
                switch (action.Kind)
                {
                    case ActionKind.Press:
                        // A swipe's own press is part of the arrow key.
                        if (_at + 1 < _plan.Count && _plan[_at + 1].Action.Kind == ActionKind.Swipe) break;
                        if (_hands == Hands.Keyboard) _keys.Hold(KeyCode.Space);
                        else _pad.Hold(PadButton.South);
                        break;
                    case ActionKind.Release:
                        if (_hands == Hands.Keyboard) _keys.LetGo(KeyCode.Space);
                        else _pad.LetGo(PadButton.South);
                        break;
                    case ActionKind.Swipe:
                        Arrow(GestureInput.Heading(action.Direction));
                        break;
                }

                _at++;
            }
        }

        private void Dodge(float now)
        {
            while (_at + 1 < _plan.Count && _plan[_at + 1].At <= now + 0.05) _at++;
            if (now < _nextAt || _plan[_at].At > now + 0.05) return;
            int want = Lanes.LaneOf(_plan[_at].Action.X);
            if (want == _lane) return;
            int step = want > _lane ? 1 : -1;
            Arrow(new Vector2(step, 0f));
            _lane += step;
            _nextAt = now + Beat;
        }

        private void Trace(float now)
        {
            var path = _targets.KeyPath;
            if (path == null || now < _nextAt) return;
            if (_challenge is RuneDoor door && door.CurrentRune != _lastRune)
            {
                _lastRune = door.CurrentRune;
                _nextAt = now + Sees;
                return;
            }

            int from = Mathf.Max(0, _targets.KeyPathReached - 1);
            if (from + 1 >= path.Count) return;
            var way = ActionSpace.ToStage(path[from + 1]) - ActionSpace.ToStage(path[from]);
            var best = Four[0];
            foreach (var one in Four) if (Vector2.Dot(one, way) > Vector2.Dot(best, way)) best = one;
            Arrow(best);
            _nextAt = now + 0.2f;
        }

        private void Aim(float now)
        {
            if (now < _nextAt) return;
            var spot = (WeakSpotAttack)_challenge;
            var to = ActionSpace.ToStage(spot.CurrentPosition) - _cursor();
            if (Mathf.Abs(to.x) < 30f && Mathf.Abs(to.y) < 40f)
            {
                Steer(Vector2.zero);
                Tap();
                _nextAt = now + 1f;
                return;
            }

            // Arrow keys know eight ways; a stick knows them all.
            Steer(_hands == Hands.Stick ? to.normalized : new Vector2(Mathf.Abs(to.x) < 24f ? 0f : Mathf.Sign(to.x), Mathf.Abs(to.y) < 32f ? 0f : Mathf.Sign(to.y)));
        }

        private void Pick(float now)
        {
            int want = Wanted(now, out int seen);
            if (seen != _lastSeen)
            {
                _lastSeen = seen;
                _nextAt = now + (_challenge is Brew && seen > 0 ? Beat : Sees);
                return;
            }

            if (want < 0 || now < _nextAt || _spot() < 0) return;
            if (_spot() == want)
            {
                Tap();
                _nextAt = now + (_challenge is Brew ? Beat : 5f);
                return;
            }

            var way = _targets.KeySpot(want) - _targets.KeySpot(_spot());
            bool rows = _challenge is RatChase;
            if (rows && _hands == Hands.Stick)
            {
                var middle = (_targets.KeySpot(1) + _targets.KeySpot(4)) * 0.5f;
                var off = _targets.KeySpot(want) - middle;
                _pad.Flick(new Vector2(Mathf.Abs(off.x) < 60f ? 0f : Mathf.Sign(off.x), Mathf.Sign(off.y)).normalized, 0.06f);
            }
            else if (rows && Mathf.Abs(way.y) > 60f)
            {
                Arrow(way.y > 0f ? Vector2.up : Vector2.down);
            }
            else
            {
                Arrow(way.x > 0f ? Vector2.right : Vector2.left);
            }

            _nextAt = now + Beat;
        }

        /// <summary>What a person watching would tap now, or -1; <paramref name="seen"/> changes whenever there is something new to see.</summary>
        private int Wanted(float now, out int seen)
        {
            switch (_challenge)
            {
                case Brew brew:
                    seen = brew.IsShowing ? -2 : brew.Progress;
                    return brew.IsShowing || brew.Progress >= brew.Sequence.Count ? -1 : brew.Sequence[brew.Progress];
                case RatChase chase:
                    int? visit = chase.VisitAt(now);
                    seen = visit ?? -2;
                    return visit.HasValue && chase.IsRatUp(now) ? chase.Visits[visit.Value].Hole : -1;
                default:
                    var cups = (SkullCups)_challenge;
                    seen = cups.IsPicking ? cups.RoundIndex : -2;
                    return cups.IsPicking ? cups.Round.CoinEndSlot : -1;
            }
        }

        private void Tap()
        {
            if (_hands == Hands.Keyboard) _keys.Tap(KeyCode.Space);
            else _pad.Tap(PadButton.South);
        }

        private void Arrow(Vector2 way, float seconds = 0.05f)
        {
            if (_hands == Hands.Stick)
            {
                _pad.Flick(way, seconds);
                return;
            }

            int i = Array.IndexOf(Four, way);
            if (_hands == Hands.Keyboard) _keys.Tap(Keys[i], seconds);
            else _pad.Tap(Pads[i], seconds);
        }

        private static readonly KeyCode[] Keys = { KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.DownArrow };
        private static readonly PadButton[] Pads = { PadButton.DpadLeft, PadButton.DpadRight, PadButton.DpadUp, PadButton.DpadDown };

        /// <summary>Holds the directions that point that way, and lets go of the rest.</summary>
        private void Steer(Vector2 way)
        {
            if (_hands == Hands.Stick)
            {
                _pad.State.Left = way;
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                bool on = Vector2.Dot(way, Four[i]) > 0.5f;
                if (_hands == Hands.Keyboard)
                {
                    if (on && !_keys.Held(Keys[i])) _keys.Hold(Keys[i]);
                    if (!on && _keys.Held(Keys[i])) _keys.LetGo(Keys[i]);
                }
                else if (on) _pad.Hold(Pads[i]);
                else _pad.LetGo(Pads[i]);
            }
        }
    }
}
