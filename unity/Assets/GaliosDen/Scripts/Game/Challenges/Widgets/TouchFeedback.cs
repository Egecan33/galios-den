using GaliosDen.Core.Combat;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// What the finger leaves on the glass, for a person and the autopilot
    /// alike: a ripple on every press, a streak on every swipe, a soft trail
    /// under a drag (DESIGN: "drag patterns leave a soft trail"), a ring that
    /// fills while a press is held, and a ghost fingertip for the autopilot.
    /// Everything is pooled.
    /// </summary>
    public sealed class TouchFeedback : MonoBehaviour
    {
        private const int Ripples = 8;
        private const int Streaks = 4;
        private const int TrailPoints = 26;
        private const float TrailLife = 0.28f;

        private readonly ArcGraphic[] _ripples = new ArcGraphic[Ripples];
        private readonly float[] _rippleAge = new float[Ripples];
        private readonly LineGraphic[] _streaks = new LineGraphic[Streaks];
        private readonly float[] _streakAge = new float[Streaks];
        private readonly float[] _trailTimes = new float[TrailPoints];
        private LineGraphic _trail;
        private ArcGraphic _hold;
        private Image _ghost;
        private ChallengeTheme _theme = new ChallengeTheme();
        private int _nextRipple;
        private int _nextStreak;
        private bool _down;
        private int _downPointer;
        private float _downTime;
        private Vector2 _finger;
        private bool _ghostDown;
        private float _ghostAlpha;

        /// <summary>Off for traces, whose view draws its own ink.</summary>
        public bool TrailEnabled { get; set; } = true;

        /// <summary>The hold ring: on for Charge, where holding is the point.</summary>
        public bool HoldRing { get; set; }

        public static TouchFeedback Create(RectTransform parent)
        {
            var root = Draw.Group(parent, "Touch Feedback");
            var touch = root.gameObject.AddComponent<TouchFeedback>();
            touch._trail = Draw.Line(root, "Trail", 22f, new Color(1f, 1f, 1f, 0.35f), TrailPoints);
            touch._trail.TailAlpha = 0f;
            for (int i = 0; i < Streaks; i++)
            {
                touch._streaks[i] = Draw.Line(root, "Streak", 30f, Color.clear, 2);
                touch._streaks[i].TailAlpha = 0f;
                touch._streakAge[i] = -1f;
            }

            for (int i = 0; i < Ripples; i++)
            {
                touch._ripples[i] = Draw.Arc(root, "Ripple", 40f, 6f, Color.clear);
                touch._rippleAge[i] = -1f;
                touch._ripples[i].gameObject.SetActive(false);
            }

            touch._hold = Draw.Arc(root, "Hold", 70f, 10f, Color.clear);
            touch._hold.gameObject.SetActive(false);
            touch._ghost = Draw.Image(root, "Ghost Finger", ChallengeSprites.SoftDot, Color.clear, Vector2.zero, new Vector2(120, 120));
            return touch;
        }

        public void SetTheme(ChallengeTheme theme) => _theme = theme ?? new ChallengeTheme();

        public void Clear()
        {
            _down = false;
            _ghostDown = false;
            _trail.Clear();
            _hold.gameObject.SetActive(false);
            for (int i = 0; i < Ripples; i++)
            {
                _rippleAge[i] = -1f;
                _ripples[i].gameObject.SetActive(false);
            }

            for (int i = 0; i < Streaks; i++)
            {
                _streakAge[i] = -1f;
                _streaks[i].Clear();
            }
        }

        public void OnGesture(in GestureEvent e)
        {
            float now = Time.unscaledTime;
            switch (e.Action.Kind)
            {
                case ActionKind.Press:
                    Ripple(e.Stage, _theme.Ivory, 1f);
                    if (!_down || e.Injected)
                    {
                        _down = true;
                        _downPointer = e.Pointer;
                        _downTime = now;
                        _finger = e.Stage;
                        _trail.Clear();
                        AddTrail(e.Stage, now);
                    }

                    if (e.Injected) _ghostDown = true;
                    break;
                case ActionKind.Move:
                    if (_down && e.Pointer == _downPointer)
                    {
                        _finger = e.Stage;
                        AddTrail(e.Stage, now);
                    }

                    break;
                case ActionKind.Swipe:
                    Streak(e.From, e.Stage);
                    if (e.Injected) _finger = e.Stage;
                    break;
                case ActionKind.Release:
                    if (e.Pointer == _downPointer) _down = false;
                    if (e.Injected) _ghostDown = false;
                    break;
            }

            if (e.Injected) _finger = e.Stage;
        }

        private void Ripple(Vector2 at, Color color, float size)
        {
            int i = _nextRipple;
            _nextRipple = (_nextRipple + 1) % Ripples;
            _rippleAge[i] = 0f;
            var ring = _ripples[i];
            ring.gameObject.SetActive(true);
            ring.rectTransform.anchoredPosition = at;
            ring.rectTransform.localScale = Vector3.one * size;
            ring.color = color;
        }

        private void Streak(Vector2 from, Vector2 to)
        {
            int i = _nextStreak;
            _nextStreak = (_nextStreak + 1) % Streaks;
            _streakAge[i] = 0f;
            var line = _streaks[i];
            line.Clear();
            var dir = (to - from).normalized;
            line.Add(from - dir * 20f);
            line.Add(from + dir * 220f);
            line.color = _theme.GoldPale;
        }

        private void AddTrail(Vector2 at, float now)
        {
            if (!TrailEnabled) return;
            if (_trail.Count == _trail.Capacity) System.Array.Copy(_trailTimes, 1, _trailTimes, 0, TrailPoints - 1);
            _trail.Add(at);
            _trailTimes[_trail.Count - 1] = now;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float now = Time.unscaledTime;

            for (int i = 0; i < Ripples; i++)
            {
                if (_rippleAge[i] < 0f) continue;
                _rippleAge[i] += dt;
                float k = _rippleAge[i] / 0.32f;
                var ring = _ripples[i];
                if (k >= 1f)
                {
                    _rippleAge[i] = -1f;
                    ring.gameObject.SetActive(false);
                    continue;
                }

                ring.Radius = Mathf.Lerp(26f, 86f, Draw.EaseOutCubic(k));
                ring.Thickness = Mathf.Lerp(9f, 2f, k);
                var c = ring.color;
                c.a = 0.85f * (1f - k);
                ring.color = c;
            }

            for (int i = 0; i < Streaks; i++)
            {
                if (_streakAge[i] < 0f) continue;
                _streakAge[i] += dt;
                float k = _streakAge[i] / 0.24f;
                var line = _streaks[i];
                if (k >= 1f)
                {
                    _streakAge[i] = -1f;
                    line.Clear();
                    continue;
                }

                line.Width = Mathf.Lerp(34f, 6f, k);
                var c = line.color;
                c.a = 0.9f * (1f - k);
                line.color = c;
            }

            // The trail's tail ages away behind the finger.
            int stale = 0;
            while (stale < _trail.Count && now - _trailTimes[stale] > TrailLife) stale++;
            if (stale > 0)
            {
                _trail.TrimTail(stale);
                System.Array.Copy(_trailTimes, stale, _trailTimes, 0, TrailPoints - stale);
            }

            bool holding = HoldRing && _down && now - _downTime > 0.1f;
            Draw.Show(_hold, holding);
            if (holding)
            {
                float k = Mathf.Clamp01((now - _downTime - 0.1f) / 0.5f);
                _hold.rectTransform.anchoredPosition = _finger;
                _hold.Radius = 64f;
                _hold.Sweep = 360f * k;
                _hold.color = new Color(_theme.Gold.r, _theme.Gold.g, _theme.Gold.b, 0.85f);
            }

            _ghostAlpha = Mathf.MoveTowards(_ghostAlpha, _ghostDown ? 0.55f : 0f, dt * 6f);
            if (_ghostAlpha > 0f || _ghost.color.a > 0f)
            {
                _ghost.rectTransform.anchoredPosition = _finger;
                _ghost.color = new Color(1f, 1f, 1f, _ghostAlpha);
            }
        }
    }
}
