using System;
using System.Collections.Generic;
using GaliosDen.Game.Art;
using GaliosDen.Game.Gestures;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The menus without a pointer, once for the whole game. It keeps one
    /// control in focus and draws a gold ring round it; the arrows, the D-pad
    /// or the stick move the ring to the nearest control that way, and Enter,
    /// Space or the pad's lower button presses it exactly as a finger would.
    /// <para>
    /// No screen tells it anything. Every button in the scene is a candidate,
    /// and one counts only when a tap in its middle would really reach it, so
    /// a sheet's dark back, a fade or a lesson card shuts out what lies under
    /// it for the ring as it does for a finger. Where the ring was on each
    /// screen is remembered. It shows only while keys or a pad are in use and
    /// goes away when the pointer moves. A fight is not a menu: there the keys
    /// belong to the challenge.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class MenuFocus : MonoBehaviour
    {
        /// <summary>A key kept down moves again after this long, then this often.</summary>
        private const float RepeatAfter = 0.38f;

        private const float RepeatEvery = 0.11f;

        /// <summary>A screen that has just appeared takes no press for this long: the last blow of a fight must not choose for the player.</summary>
        private const float Grace = 0.35f;

        /// <summary>A pressed button is seen going down before it acts.</summary>
        private const float PressSeconds = 0.05f;

        /// <summary>What covers this much of the canvas both ways is a sheet's back, not a control.</summary>
        private const float BackdropShare = 0.9f;

        /// <summary>One push past the last control scrolls this much of the view.</summary>
        private const float ScrollStep = 0.45f;

        private const float PageStep = 0.85f;

        /// <summary>The right stick crosses this many views in a second.</summary>
        private const float StickScroll = 1.6f;

        /// <summary>Room between the control and its ring, and round a control scrolled into view, in canvas units.</summary>
        private const float RingGap = 9f;

        private const float ScrollMargin = 40f;

        private struct Spot
        {
            public Component Target;
            public RectTransform Rect;

            /// <summary>Its whole box and the part a scroll view lets through, in screen pixels.</summary>
            public Rect Box;

            public Rect Seen;
            public ScrollRect Scroll;
            public bool Backdrop;
            public bool Tried;
        }

        private static readonly Vector2[] Probes =
        {
            new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.5f), new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.8f),
            new Vector2(0.08f, 0.5f), new Vector2(0.92f, 0.5f), new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.94f),
        };

        private static readonly Act[] Ways = { Act.Up, Act.Down, Act.Left, Act.Right };

        private readonly List<Spot> _spots = new List<Spot>(128);
        private readonly List<RaycastResult> _hits = new List<RaycastResult>(32);

        /// <summary>The last few places of the ring on each screen, so closing a list that lay over it goes back to the row that opened it.</summary>
        private readonly Dictionary<string, List<Component>> _trails = new Dictionary<string, List<Component>>();
        private readonly Vector3[] _corners = new Vector3[4];
        private Selectable[] _buttons = new Selectable[256];
        private PointerEventData _finger;
        private Canvas _canvas;
        private RectTransform _root;
        private RectTransform _ring;
        private Image _line;
        private Image _glow;
        private Component _current;
        private string _where;

        /// <summary>Where the ring stood on this screen, in screen pixels; null when it has only just come.</summary>
        private Vector2? _stood;
        private float _since;
        private float _checkAt;
        private bool _awake;
        private bool _tabbed;

        /// <summary>The ring was put here by the screen's arrival and may still be put better: a page that slides or fades in shows its controls one after the other.</summary>
        private bool _arriving;
        private float _arrived;
        private int _heldWay = -1;
        private float _repeatAt;
        private bool _repeating;
        private Component _pressed;
        private float _releaseAt;
        private bool _holding;
        private ScrollRect _rolling;
        private ScrollRect _pushed;
        private Vector2 _rollTo;
        private float _shownFor;

        /// <summary>The one in the scene, or null (the lab, tests of single parts).</summary>
        public static MenuFocus Current { get; private set; }

        /// <summary>This frame's Enter (or the pad's button) went to the control in focus: nobody else may act on it.</summary>
        public static bool TookPress { get; private set; }

        /// <summary>True while a fight owns the keys.</summary>
        public Func<bool> Asleep { get; set; }

        /// <summary>The name of the screen in front, for remembering the ring's place on each.</summary>
        public Func<string> Screen { get; set; }

        /// <summary>The fight's own buttons: each has its key, so the ring leaves them alone.</summary>
        public Transform Hud { get; set; }

        /// <summary>The control in focus, or null.</summary>
        public Component Focused => _current;

        /// <summary>The ring is drawn now.</summary>
        public bool RingShown => _ring != null && _ring.gameObject.activeSelf;

        /// <summary>No list is rolling under it (tests).</summary>
        public bool Settled => _rolling == null;

        /// <summary>The ring's box on the canvas (tests and pictures).</summary>
        public RectTransform Ring => _ring;

        /// <param name="root">The interface's canvas; the ring is drawn over everything already on it.</param>
        public static MenuFocus Create(Transform root)
        {
            var holder = UiKit.Stretch(root, "Focus");
            UiKit.SubCanvas(holder, false);
            var focus = holder.gameObject.AddComponent<MenuFocus>();
            focus._root = holder;
            focus._canvas = root.GetComponentInParent<Canvas>().rootCanvas;
            focus._ring = UiKit.Rect(holder, "Ring", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            focus._glow = UiKit.Image(UiKit.Stretch(focus._ring, "Glow"), FocusArt.Glow, UiColors.Gold, true);
            focus._glow.rectTransform.offsetMin = new Vector2(-26f, -26f);
            focus._glow.rectTransform.offsetMax = new Vector2(26f, 26f);
            focus._line = UiKit.Image(UiKit.Stretch(focus._ring, "Line"), FocusArt.Line, Color.white, true);
            focus._ring.gameObject.SetActive(false);
            Current = focus;
            var events = EventSystem.current;
            // The event system would press what was last clicked on Space and Enter by itself; the ring does that work.
            if (events != null) events.sendNavigationEvents = false;
            return focus;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            TookPress = false;
        }

        /// <summary>Puts the ring on a control (a sheet that opens on the control that matters; tests).</summary>
        public void Focus(Component target)
        {
            if (target == null) return;
            _current = target;
            _arriving = false;
            _checkAt = Time.unscaledTime + 0.2f;
            Remember();
            ShowWhole(target);
        }

        // ---------- Frame ----------

        private void Update()
        {
            Controls.Poll();
            TookPress = false;
            LetGo();
            if (Asleep != null && Asleep())
            {
                _where = null;
                _current = null;
                _stood = null;
                _awake = false;
                return;
            }

            Arrive();
            if (!Controls.ByKeys)
            {
                _awake = false;
                _rolling = null;
                return;
            }

            bool woke = !_awake;
            _awake = true;
            if (_arriving && Time.unscaledTime - _arrived >= Grace)
            {
                _arriving = false;
                Remember();
            }

            if (_arriving && Time.unscaledTime >= _checkAt)
            {
                _stood = null;
                Settle();
            }
            else if (Lost())
            {
                Settle();
            }

            Walk(woke);
            Tabs();
            Scroll();
            Press(woke);
        }

        /// <summary>A screen came to the front: the ring goes where it was there last, or to the control that matters.</summary>
        private void Arrive()
        {
            string where = BackStack.TopName ?? (Screen != null ? Screen() : string.Empty);
            if (where == _where) return;
            bool first = _where == null;
            _where = where;
            _since = _arrived = Time.unscaledTime;
            _arriving = true;
            _rolling = null;
            // A tab pressed with the ring keeps the ring; E and Q put it on the new page.
            if (!first && !_tabbed && BackStack.TopName == null && _current is Selectable && InTabs(_current) && Alive(_current))
            {
                _arriving = false;
                return;
            }

            _tabbed = false;
            _current = null;
            _stood = null;
            _checkAt = 0f;
        }

        /// <summary>The ring has no control to stand on. Looked at again now and then while there is none (walking the den), and at once on a key.</summary>
        private bool Lost()
        {
            if (_current != null && Alive(_current)) return Time.unscaledTime >= _checkAt && !StillThere();
            return Time.unscaledTime >= _checkAt || Controls.Down(Act.Confirm) || Controls.Down(Act.Strike)
                || Controls.Down(Act.Left) || Controls.Down(Act.Right) || Controls.Down(Act.Up) || Controls.Down(Act.Down);
        }

        /// <summary>
        /// Finds a place for the ring: the remembered one, else the page's main
        /// button, else the first control. When the control in focus went away
        /// under it, the last one it stood on here that is still there, else the nearest.
        /// </summary>
        private void Settle()
        {
            _checkAt = Time.unscaledTime + 0.1f;
            var before = _current;
            Gather();
            if (_where != null && _trails.TryGetValue(_where, out var trail))
            {
                for (int i = trail.Count - 1; i >= 0; i--)
                {
                    int at = trail[i] != null ? Find(trail[i]) : -1;
                    if (at < 0 || !Visible(_spots[at]) || !Reaches(_spots[at])) continue;
                    _current = trail[i];
                    _stood = _spots[at].Box.center;
                    if (_current != before) _since = Time.unscaledTime;
                    return;
                }
            }

            bool near = _stood.HasValue;
            var stood = _stood ?? Vector2.zero;

            _current = null;
            int best = -1;
            float bestScore = float.MinValue;
            for (int i = 0; i < _spots.Count; i++)
            {
                var spot = _spots[i];
                if (spot.Backdrop || !Visible(spot)) continue;
                float score = near ? -(spot.Box.center - stood).magnitude / Mathf.Max(1f, _canvas.pixelRect.width) + Mathf.Min(0f, Weight(spot)) : Weight(spot);
                if (score <= bestScore || !Reaches(spot)) continue;
                bestScore = score;
                best = i;
            }

            if (best < 0) return;
            _current = _spots[best].Target;
            _stood = _spots[best].Box.center;
            // The grace runs from the moment there was something to press. A card with nothing but itself to tap has its own wait.
            if (_current != before) _since = Time.unscaledTime;
            if (!_arriving) Remember();
        }

        /// <summary>How much a control wants to be the first in focus: the main button before the rest, a dangerous one last.</summary>
        private float Weight(Spot spot)
        {
            float score = spot.Box.center.y / Mathf.Max(1f, _canvas.pixelRect.height) - spot.Box.center.x / Mathf.Max(1f, _canvas.pixelRect.width) * 0.1f;
            if (InTabs(spot.Target)) score -= 6f;
            else if (spot.Target.GetComponentInParent<FocusLast>() != null) score -= 2f;
            if (spot.Target.TryGetComponent<CarvedButton>(out var carved))
            {
                if (carved.Kind == ButtonKind.Danger) score -= 8f;
                else if (carved.Locked) score -= 3f;
                else if (carved.Kind == ButtonKind.Primary) score += 4f + Mathf.Min(1f, carved.Rect.rect.width / 1000f);
                if (carved.Closes) score -= 5f;
            }

            return score;
        }

        private void Remember()
        {
            if (_where == null || _current == null) return;
            if (!_trails.TryGetValue(_where, out var trail)) _trails.Add(_where, trail = new List<Component>(TrailLength));
            trail.Remove(_current);
            if (trail.Count == TrailLength) trail.RemoveAt(0);
            trail.Add(_current);
        }

        private const int TrailLength = 6;

        // ---------- Moving ----------

        private void Walk(bool woke)
        {
            int way = -1;
            int steps = 1;
            for (int i = 0; i < Ways.Length; i++)
            {
                if (Controls.Typing && i > 1) break; // left and right move the caret
                if (Controls.Down(Ways[i]))
                {
                    way = i;
                    _heldWay = i;
                    _repeatAt = Time.unscaledTime + RepeatAfter;
                    _repeating = false;
                }
            }

            if (way < 0 && _heldWay >= 0)
            {
                if (!Controls.Held(Ways[_heldWay])) _heldWay = -1;
                else if (Time.unscaledTime >= _repeatAt)
                {
                    way = _heldWay;
                    // The ring keeps its pace over slow frames: the steps that came due since the last one are all made,
                    // up to three. The first repeat is always one step, so a tap during a hitch does not run away.
                    float late = Time.unscaledTime - _repeatAt;
                    if (_repeating) steps = Mathf.Min(3, 1 + (int)(late / RepeatEvery));
                    _repeating = true;
                    _repeatAt = Mathf.Max(_repeatAt + steps * RepeatEvery, Time.unscaledTime);
                }
            }

            if (way < 0 || woke) return; // the first key only shows where the ring is
            StopTyping();
            var to = way == 0 ? Vector2.up : way == 1 ? Vector2.down : way == 2 ? Vector2.left : Vector2.right;
            while (steps-- > 0 && Move(to))
            {
            }
        }

        /// <summary>Moves the ring one control that way, scrolling the page along. False when nothing lies there.</summary>
        public bool Move(Vector2 way)
        {
            Gather();
            int from = _current != null ? Find(_current) : -1;
            if (from < 0)
            {
                Settle();
                return _current != null || ScrollAny(way);
            }

            var here = _spots[from];
            if (here.Scroll != null && Along(here.Scroll, way))
            {
                // Inside a list its own next item comes first, on screen or not; then the rest of the page, then what is outside.
                int next = Best(from, way, here.Scroll);
                bool can = CanScroll(here.Scroll, way);
                float view = Size(ScreenBox((RectTransform)here.Scroll.viewport), way);
                if (next >= 0 && (!can || Gap(here.Box, _spots[next].Box, way) < view * 0.7f)) return Take(next);
                if (can)
                {
                    Roll(here.Scroll, way, ScrollStep);
                    if (!Visible(here)) _current = here.Target;
                    return true;
                }
            }

            int best = Best(from, way, null);
            return best >= 0 ? Take(best) : ScrollAny(way);
        }

        private bool Take(int index)
        {
            _arriving = false;
            _current = _spots[index].Target;
            _stood = _spots[index].Box.center;
            _checkAt = Time.unscaledTime + 0.2f;
            Remember();
            ShowWhole(_current);
            return true;
        }

        /// <summary>The nearest control that way that a tap would reach; with <paramref name="inside"/>, only that list's, hidden ones too.</summary>
        private int Best(int from, Vector2 way, ScrollRect inside)
        {
            var here = _spots[from];
            var box = Visible(here) ? here.Seen : here.Box;
            for (int i = 0; i < _spots.Count; i++)
            {
                var spot = _spots[i];
                spot.Tried = i == from || spot.Backdrop;
                _spots[i] = spot;
            }

            while (true)
            {
                int best = -1;
                float bestScore = float.MaxValue;
                for (int i = 0; i < _spots.Count; i++)
                {
                    var spot = _spots[i];
                    if (spot.Tried) continue;
                    if (inside != null ? spot.Scroll != inside : !Visible(spot)) continue;
                    float score = Distance(box, inside != null ? spot.Box : spot.Seen, way);
                    if (score >= bestScore) continue;
                    bestScore = score;
                    best = i;
                }

                if (best < 0) return -1;
                var found = _spots[best];
                if (!Visible(found) || Reaches(found)) return best;
                found.Tried = true;
                _spots[best] = found;
            }
        }

        /// <summary>
        /// How far <paramref name="b"/> is from <paramref name="a"/> for a push in one
        /// direction: the gap that way, and twice whatever it lies to the side.
        /// Infinite when it is not that way at all.
        /// </summary>
        private static float Distance(Rect a, Rect b, Vector2 way)
        {
            bool sideways = way.x != 0f;
            float centre = sideways ? (b.center.x - a.center.x) * way.x : (b.center.y - a.center.y) * way.y;
            float gap = Gap(a, b, way);
            float size = sideways ? Mathf.Min(a.width, b.width) : Mathf.Min(a.height, b.height);
            if (centre <= 1f || gap < -0.6f * size) return float.MaxValue;
            float side = sideways
                ? Mathf.Max(0f, Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax))
                : Mathf.Max(0f, Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax));
            // Left and right stay in their row; up and down may lean over to a control that has none above it.
            if (sideways && side > Mathf.Max(0f, gap) * 0.6f + a.height * 0.5f) return float.MaxValue;
            float off = sideways ? Mathf.Abs(b.center.y - a.center.y) : Mathf.Abs(b.center.x - a.center.x);
            return Mathf.Max(0f, gap) + side * 2f + off * 0.2f;
        }

        private static float Gap(Rect a, Rect b, Vector2 way)
        {
            if (way.x > 0f) return b.xMin - a.xMax;
            if (way.x < 0f) return a.xMin - b.xMax;
            return way.y > 0f ? b.yMin - a.yMax : a.yMin - b.yMax;
        }

        private static float Size(Rect box, Vector2 way) => way.x != 0f ? box.width : box.height;

        private void Tabs()
        {
            int step = Controls.Down(Act.TabRight) ? 1 : Controls.Down(Act.TabLeft) ? -1 : 0;
            if (step == 0) return;
            var top = BackStack.TopRoot;
            for (int i = FocusTabs.All.Count - 1; i >= 0; i--)
            {
                var tabs = FocusTabs.All[i];
                if (tabs.Step == null || (top != null && !tabs.transform.IsChildOf(top))) continue;
                _tabbed = true;
                tabs.Step(step);
                return;
            }
        }

        private bool InTabs(Component target)
        {
            for (int i = 0; i < FocusTabs.All.Count; i++)
                if (target.transform.IsChildOf(FocusTabs.All[i].transform)) return true;
            return false;
        }

        // ---------- Scrolling ----------

        private void Scroll()
        {
            int page = Controls.Down(Act.PageDown) ? -1 : Controls.Down(Act.PageUp) ? 1 : 0;
            if (page != 0)
            {
                var list = ListInFront(new Vector2(0f, page));
                if (list != null) Roll(list, new Vector2(0f, page), PageStep);
            }

            if (Controls.Scroll == 0f)
            {
                _pushed = null;
            }
            else
            {
                if (_pushed == null) _pushed = ListInFront(new Vector2(0f, Controls.Scroll));
                var list = _pushed;
                if (list != null)
                {
                    _rolling = null;
                    list.velocity = Vector2.zero;
                    list.normalizedPosition = Stepped(list, list.normalizedPosition, new Vector2(0f, Controls.Scroll), StickScroll * Time.unscaledDeltaTime);
                }
            }

            if (_rolling == null) return;
            if (!_rolling.isActiveAndEnabled)
            {
                _rolling = null;
                return;
            }

            _rolling.velocity = Vector2.zero;
            var at = _rolling.normalizedPosition;
            at = Vector2.Lerp(at, _rollTo, 1f - Mathf.Exp(-Time.unscaledDeltaTime * (Motion.Reduced ? 60f : 16f)));
            if ((at - _rollTo).sqrMagnitude < 0.000001f)
            {
                at = _rollTo;
                _rolling.normalizedPosition = at;
                _rolling = null;
                return;
            }

            _rolling.normalizedPosition = at;
        }

        /// <summary>The list the ring is in, or the biggest one on screen that can still go that way.</summary>
        private ScrollRect ListInFront(Vector2 way)
        {
            Gather();
            int at = _current != null ? Find(_current) : -1;
            if (at >= 0 && _spots[at].Scroll != null && Along(_spots[at].Scroll, way) && CanScroll(_spots[at].Scroll, way)) return _spots[at].Scroll;
            var top = BackStack.TopRoot;
            ScrollRect best = null;
            float size = 0f;
            var lists = _canvas.GetComponentsInChildren<ScrollRect>(false); // on a key, not every frame
            for (int i = 0; i < lists.Length; i++)
            {
                var list = lists[i];
                if (!list.isActiveAndEnabled || !Along(list, way) || !CanScroll(list, way)) continue;
                if (top != null && !list.transform.IsChildOf(top)) continue;
                var box = ScreenBox((RectTransform)list.viewport);
                if (box.width * box.height <= size || !InFront(list, box)) continue;
                size = box.width * box.height;
                best = list;
            }

            return best;
        }

        private bool InFront(ScrollRect list, Rect box)
        {
            var hit = Hit(box.center);
            return hit != null && hit.transform.IsChildOf(list.transform);
        }

        private bool ScrollAny(Vector2 way)
        {
            var list = ListInFront(way);
            if (list == null) return false;
            Roll(list, way, ScrollStep);
            return true;
        }

        private static bool Along(ScrollRect list, Vector2 way) => way.x != 0f ? list.horizontal : list.vertical;

        /// <summary>How far the list's content sticks out of its view, in screen pixels.</summary>
        private float Extent(ScrollRect list, Vector2 way) => Size(ScreenBox(list.content), way) - Size(ScreenBox((RectTransform)list.viewport), way);

        private bool CanScroll(ScrollRect list, Vector2 way)
        {
            if (Extent(list, way) < 4f) return false;
            var at = _rolling == list ? _rollTo : list.normalizedPosition;
            float along = way.x != 0f ? at.x : at.y;
            return way.x + way.y > 0f ? along < 0.995f : along > 0.005f;
        }

        private void Roll(ScrollRect list, Vector2 way, float views)
        {
            var from = _rolling == list ? _rollTo : list.normalizedPosition;
            _rollTo = Stepped(list, from, way, views);
            _rolling = list;
        }

        private Vector2 Stepped(ScrollRect list, Vector2 from, Vector2 way, float views)
        {
            float extent = Extent(list, way);
            if (extent < 1f) return from;
            float share = Size(ScreenBox((RectTransform)list.viewport), way) * views / extent;
            from += way * share;
            return new Vector2(Mathf.Clamp01(from.x), Mathf.Clamp01(from.y));
        }

        /// <summary>Scrolls every list the control is in until the whole of it shows.</summary>
        private void ShowWhole(Component target)
        {
            var list = target.GetComponentInParent<ScrollRect>();
            if (list == null || !list.isActiveAndEnabled || list.content == null) return;
            var box = ScreenBox((RectTransform)target.transform);
            var view = ScreenBox((RectTransform)list.viewport);
            float margin = ScrollMargin * _canvas.scaleFactor;
            var to = list.normalizedPosition;
            if (list.vertical)
            {
                float extent = Extent(list, Vector2.up);
                float by = box.height + margin * 2f > view.height || box.yMax > view.yMax - margin ? box.yMax - (view.yMax - margin)
                    : box.yMin < view.yMin + margin ? box.yMin - (view.yMin + margin) : 0f;
                if (extent > 1f) to.y = Mathf.Clamp01(to.y + by / extent);
            }

            if (list.horizontal)
            {
                float extent = Extent(list, Vector2.right);
                float by = box.width + margin * 2f > view.width || box.xMin < view.xMin + margin ? box.xMin - (view.xMin + margin)
                    : box.xMax > view.xMax - margin ? box.xMax - (view.xMax - margin) : 0f;
                if (extent > 1f) to.x = Mathf.Clamp01(to.x + by / extent);
            }

            if ((to - list.normalizedPosition).sqrMagnitude < 0.0000001f)
            {
                if (_rolling == list) _rolling = null;
                return;
            }

            _rolling = list;
            _rollTo = to;
        }

        // ---------- Pressing ----------

        private void Press(bool woke)
        {
            bool enter = Controls.Down(Act.Confirm);
            bool tap = Controls.Down(Act.Strike);
            if (!enter && !tap) return;
            if (Controls.Typing)
            {
                // Enter ends the typing by itself; the pad's button does the same.
                if (Controls.Last == ControlDevice.Pad)
                {
                    StopTyping();
                    TookPress = true;
                }

                return;
            }

            if (woke)
            {
                // The first key shows the ring. Enter alone keeps doing what it always did on each screen.
                TookPress = tap;
                return;
            }

            var target = _current;
            if (target == null)
            {
                target = Backdrop();
                if (target == null) return;
            }

            TookPress = true;
            if (Time.unscaledTime - _since < Grace || _pressed != null) return;
            PressOn(target);
        }

        /// <summary>Presses a control as a finger would: down now, up and tapped a moment later (or when the key comes up, for one that is held).</summary>
        public void PressOn(Component target)
        {
            if (target == null) return;
            _pressed = target;
            _holding = target.TryGetComponent<FocusMark>(out var mark) && mark.Holds;
            _releaseAt = Time.unscaledTime + PressSeconds;
            Finger(target);
            ExecuteEvents.Execute(target.gameObject, _finger, ExecuteEvents.pointerDownHandler);
        }

        private void LetGo()
        {
            if (_pressed == null)
            {
                _pressed = null; // it was destroyed with its screen
                return;
            }

            if (_holding ? Controls.Held(Act.Confirm) || Controls.Held(Act.Strike) : Time.unscaledTime < _releaseAt) return;
            var target = _pressed;
            _pressed = null;
            Finger(target);
            ExecuteEvents.Execute(target.gameObject, _finger, ExecuteEvents.pointerUpHandler);
            if (!_holding) ExecuteEvents.Execute(target.gameObject, _finger, ExecuteEvents.pointerClickHandler);
        }

        private void Finger(Component target)
        {
            if (_finger == null) _finger = new PointerEventData(EventSystem.current);
            _finger.button = PointerEventData.InputButton.Left;
            _finger.position = ScreenBox((RectTransform)target.transform).center;
            _finger.pointerPress = target.gameObject;
        }

        /// <summary>With no control on screen, what a tap anywhere would press: a lesson card's CONTINUE, a sheet's dark back.</summary>
        private Component Backdrop()
        {
            Gather();
            for (int i = 0; i < _spots.Count; i++)
                if (_spots[i].Backdrop && Reaches(_spots[i])) return _spots[i].Target;
            return null;
        }

        private static void StopTyping()
        {
            var events = EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;
            if (selected != null && selected.TryGetComponent<TMP_InputField>(out var field) && field.isFocused) field.DeactivateInputField();
        }

        // ---------- What can be focused ----------

        /// <summary>Every control on screen now that the ring may stand on, in no order (tests walk them).</summary>
        public void Reachable(List<Component> into)
        {
            into.Clear();
            Gather();
            for (int i = 0; i < _spots.Count; i++)
                if (!_spots[i].Backdrop && Visible(_spots[i]) && Reaches(_spots[i])) into.Add(_spots[i].Target);
        }

        private void Gather()
        {
            _spots.Clear();
            if (_buttons.Length < Selectable.allSelectableCount) _buttons = new Selectable[Selectable.allSelectableCount * 2];
            int count = Selectable.AllSelectablesNoAlloc(_buttons);
            for (int i = 0; i < count; i++)
                if (_buttons[i].IsActive() && _buttons[i].IsInteractable()) Add(_buttons[i]);
            Array.Clear(_buttons, 0, count);
            for (int i = 0; i < FocusMark.All.Count; i++)
                if (!FocusMark.All[i].OnButton) Add(FocusMark.All[i]);
        }

        private void Add(Component target)
        {
            if (!(target.transform is RectTransform rect) || (Hud != null && rect.IsChildOf(Hud))) return;
            var box = ScreenBox(rect);
            if (box.width < 2f || box.height < 2f) return;
            var spot = new Spot { Target = target, Rect = rect, Box = box, Seen = box };
            var screen = _canvas.pixelRect;
            spot.Backdrop = box.width >= screen.width * BackdropShare && box.height >= screen.height * BackdropShare;
            for (var list = target.GetComponentInParent<ScrollRect>(); list != null;)
            {
                if (list.transform != rect)
                {
                    if (spot.Scroll == null) spot.Scroll = list;
                    spot.Seen = Common(spot.Seen, ScreenBox(list.viewport != null ? list.viewport : (RectTransform)list.transform));
                }

                var above = list.transform.parent;
                list = above != null ? above.GetComponentInParent<ScrollRect>() : null;
            }

            spot.Seen = Common(spot.Seen, new Rect(0f, 0f, screen.width, screen.height));
            _spots.Add(spot);
        }

        private int Find(Component target)
        {
            for (int i = 0; i < _spots.Count; i++) if (_spots[i].Target == target) return i;
            return -1;
        }

        /// <summary>Enough of it shows to be tapped.</summary>
        private static bool Visible(Spot spot) =>
            spot.Seen.width >= Mathf.Min(12f, spot.Box.width * 0.5f) && spot.Seen.height >= Mathf.Min(12f, spot.Box.height * 0.3f);

        /// <summary>A tap somewhere on it lands on it and on nothing else.</summary>
        private bool Reaches(Spot spot)
        {
            for (int i = 0; i < Probes.Length; i++)
            {
                var at = new Vector2(Mathf.Lerp(spot.Seen.xMin, spot.Seen.xMax, Probes[i].x), Mathf.Lerp(spot.Seen.yMin, spot.Seen.yMax, Probes[i].y));
                var hit = Hit(at);
                if (hit != null && Owner(hit.transform) == spot.Target) return true;
            }

            return false;
        }

        private GameObject Hit(Vector2 at)
        {
            var events = EventSystem.current;
            if (events == null) return null;
            if (_finger == null) _finger = new PointerEventData(events);
            _finger.position = at;
            _hits.Clear();
            events.RaycastAll(_finger, _hits);
            return _hits.Count > 0 ? _hits[0].gameObject : null;
        }

        /// <summary>The control a tap on this part belongs to.</summary>
        private static Component Owner(Transform part)
        {
            for (var at = part; at != null; at = at.parent)
            {
                if (at.TryGetComponent<FocusMark>(out var mark) && !mark.OnButton) return mark;
                if (at.TryGetComponent<Selectable>(out var button)) return button;
            }

            return null;
        }

        private static bool Alive(Component target)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return false;
            return !(target is Selectable button) || button.IsInteractable();
        }

        /// <summary>The control in focus is still what a tap there would reach (a sheet may have opened over it); a page rolling under it is given its time.</summary>
        private bool StillThere()
        {
            _checkAt = Time.unscaledTime + 0.2f;
            if (!Alive(_current)) return false;
            if (_rolling != null) return true;
            Gather();
            int at = Find(_current);
            if (at < 0) return false;
            return !Visible(_spots[at]) ? _spots[at].Scroll != null && InFront(_spots[at].Scroll, ScreenBox((RectTransform)_spots[at].Scroll.viewport)) : Reaches(_spots[at]);
        }

        private static Rect Common(Rect a, Rect b)
        {
            float x = Mathf.Max(a.xMin, b.xMin), y = Mathf.Max(a.yMin, b.yMin);
            return new Rect(x, y, Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - x), Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - y));
        }

        private Rect ScreenBox(RectTransform rect)
        {
            var camera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            rect.GetWorldCorners(_corners);
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                var at = RectTransformUtility.WorldToScreenPoint(camera, _corners[i]);
                min = Vector2.Min(min, at);
                max = Vector2.Max(max, at);
            }

            return new Rect(min, max - min);
        }

        // ---------- The ring ----------

        private void LateUpdate()
        {
            bool show = _awake && Controls.ByKeys && _current != null && Alive(_current) && Place();
            if (_ring.gameObject.activeSelf != show)
            {
                _ring.gameObject.SetActive(show);
                _shownFor = 0f;
            }

            if (!show) return;
            _shownFor += Time.unscaledDeltaTime;
            float breath = Motion.Reduced ? 0.5f : 0.5f + 0.5f * Mathf.Sin(_shownFor * 4.2f);
            _glow.color = UiColors.Gold.WithAlpha(0.35f + 0.3f * breath);
        }

        /// <summary>Lays the ring round the control's visible part; false when nothing of it shows.</summary>
        private bool Place()
        {
            var box = ScreenBox((RectTransform)_current.transform);
            var list = _current.GetComponentInParent<ScrollRect>();
            if (list != null && list.transform != _current.transform)
            {
                // Its ring may stand a little out of the list's edge, but never far from what it points at.
                var view = ScreenBox(list.viewport != null ? list.viewport : (RectTransform)list.transform);
                box = Common(box, view);
            }

            if (box.width < 4f || box.height < 4f) return false;
            var camera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, box.min, camera, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, box.max, camera, out var max);
            var size = max - min + new Vector2(RingGap, RingGap) * 2f;
            var at = (min + max) * 0.5f;
            if (_ring.anchoredPosition != at) _ring.anchoredPosition = at;
            if (_ring.sizeDelta != size) _ring.sizeDelta = size;
            return true;
        }
    }

    /// <summary>The ring's two pictures: a gold line with a dark edge, and the soft light round it.</summary>
    internal static class FocusArt
    {
        private const int Size = 96;
        private const float Radius = 26f;
        private static Sprite _line;
        private static Sprite _glow;

        public static Sprite Line => _line != null ? _line : _line = Make("focus-line", 40f, (d, y) =>
        {
            // A 5 px line of pale gold, almost white at the top, between two dark hairlines, so it reads on a gold button and on obsidian.
            float gold = Mathf.Clamp01(3f - Mathf.Abs(d + 4f));
            float dark = Mathf.Clamp01(5.5f - Mathf.Abs(d + 4f)) * 0.85f;
            var ink = Color.Lerp(new Color(0.06f, 0.03f, 0.09f), Color.Lerp(new Color(1f, 0.87f, 0.5f), new Color(1f, 0.98f, 0.9f), y), gold);
            ink.a = Mathf.Max(gold, dark);
            return ink;
        }, 46f);

        public static Sprite Glow => _glow != null ? _glow : _glow = Make("focus-glow", 44f, (d, y) =>
        {
            float k = Mathf.Clamp01(1f - Mathf.Abs(d) / 20f);
            return new Color(1f, 1f, 1f, k * k);
        }, 27f);

        private static Sprite Make(string name, float border, Func<float, float, Color> paint, float half)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = name };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2(x + 0.5f - Size * 0.5f, y + 0.5f - Size * 0.5f);
                    float radius = Mathf.Min(Radius, half);
                    pixels[y * Size + x] = paint(Sdf.RoundBox(p, Vector2.zero, new Vector2(half, half), radius), (y + 0.5f) / Size);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = name;
            return sprite;
        }
    }
}
