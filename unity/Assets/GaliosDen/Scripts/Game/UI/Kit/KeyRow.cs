using System;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Gestures;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A few keys side by side, beside the word that asks for them ("TAP" and
    /// the SPACE key). There only while keys or a pad are in use: a finger
    /// never sees it. It redraws itself when the player changes hands.
    /// </summary>
    public sealed class KeyRow : MonoBehaviour
    {
        private const float Gap = 10f;

        private RectTransform _root;
        private float _height;
        private KeySign[] _signs = Array.Empty<KeySign>();
        private KeyCap[] _caps = Array.Empty<KeyCap>();
        private Action _laid;

        /// <summary>The room the keys take; 0 while none show.</summary>
        public float Width { get; private set; }

        /// <summary>Its left middle is where it is put.</summary>
        public RectTransform Rect => _root;

        /// <summary>The keys it stands for, drawn or not.</summary>
        public KeySign[] Signs => _signs;

        /// <summary>Drawn for one device whatever is in use (the Controls sheet lists both).</summary>
        public ControlDevice? Always { get; set; }

        /// <param name="laid">Told whenever the row was drawn anew, so what stands beside it can make room.</param>
        public static KeyRow Create(Transform parent, string name, float height, Action laid = null)
        {
            var rect = UiKit.Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, height));
            rect.pivot = new Vector2(0f, 0.5f);
            var row = rect.gameObject.AddComponent<KeyRow>();
            row._root = rect;
            row._height = height;
            row._laid = laid;
            Controls.DeviceChanged += row.Draw;
            return row;
        }

        private void OnDestroy() => Controls.DeviceChanged -= Draw;

        /// <summary>Letters measure themselves only once they are awake: a row built on a hidden sheet is laid when it first shows.</summary>
        private void OnEnable()
        {
            if (_signs.Length > 0) Draw();
        }

        public void Show(KeySign[] signs)
        {
            _signs = signs ?? Array.Empty<KeySign>();
            Draw();
        }

        private void Draw()
        {
            if (this == null)
            {
                Controls.DeviceChanged -= Draw; // it went with a sheet that never opened
                return;
            }

            var device = Always ?? Controls.Last;
            bool on = device != ControlDevice.Pointer && _signs.Length > 0;
            if (on && _caps.Length < _signs.Length) Array.Resize(ref _caps, _signs.Length);
            float x = 0f;
            for (int i = 0; i < _caps.Length; i++)
            {
                bool shown = on && i < _signs.Length;
                if (shown && _caps[i] == null) _caps[i] = KeyCap.Create(_root, "Key" + i, _height);
                if (_caps[i] == null) continue;
                if (!shown)
                {
                    _caps[i].gameObject.SetActive(false);
                    continue;
                }

                _caps[i].Show(_signs[i], device == ControlDevice.Pad, Controls.Brand);
                if (_caps[i].Width <= 0f) continue;
                var cap = _caps[i].Rect;
                cap.anchorMin = cap.anchorMax = new Vector2(0f, 0.5f);
                cap.anchoredPosition = new Vector2(x + _caps[i].Width * 0.5f, 0f);
                x += _caps[i].Width + Gap;
            }

            Width = Mathf.Max(0f, x - Gap);
            _root.sizeDelta = new Vector2(Width, _height);
            _laid?.Invoke();
        }
    }

    /// <summary>
    /// A line of keys with a word each ("SPACE Hurry   ESC Leave"), centred on
    /// where it is put. Shown only while keys or a pad are in use; what a
    /// finger reads there steps aside for it.
    /// </summary>
    public sealed class KeyLine : MonoBehaviour
    {
        private const float WordGap = 14f;
        private const float PairGap = 44f;

        private KeyRow[] _rows;
        private TMPro.TextMeshProUGUI[] _words;
        private RectTransform _line;
        private GameObject _instead;

        /// <param name="instead">The line for a finger, hidden while this one shows.</param>
        public static KeyLine Create(UiContext ui, Transform parent, string name, Vector2 anchor, Vector2 at, float height, GameObject instead, params (KeySign sign, string does)[] pairs)
        {
            var root = UiKit.Rect(parent, name, anchor, at, new Vector2(960f, height));
            var line = root.gameObject.AddComponent<KeyLine>();
            line._instead = instead;
            line._line = UiKit.Stretch(root, "Line");
            line._rows = new KeyRow[pairs.Length];
            line._words = new TMPro.TextMeshProUGUI[pairs.Length];
            for (int i = 0; i < pairs.Length; i++)
            {
                line._words[i] = ui.Type.Text(line._line, "Does" + i, pairs[i].does, TextStyle.Caption, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, height), TMPro.TextAlignmentOptions.Left);
                line._words[i].fontSize = UiSpace.MinText;
                line._words[i].textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                line._words[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                line._rows[i] = KeyRow.Create(line._line, "Key" + i, height);
                line._rows[i].Show(new[] { pairs[i].sign });
            }

            Controls.DeviceChanged += line.Lay;
            line.Lay();
            return line;
        }

        private void OnDestroy() => Controls.DeviceChanged -= Lay;

        private void OnEnable()
        {
            if (_line != null) Lay();
        }

        private void Lay()
        {
            if (this == null)
            {
                Controls.DeviceChanged -= Lay;
                return;
            }

            bool on = Controls.ByKeys;
            if (_instead != null) _instead.SetActive(!on);
            _line.gameObject.SetActive(on);
            if (!on) return;
            float whole = -PairGap;
            for (int i = 0; i < _rows.Length; i++) whole += _rows[i].Width + WordGap + TextPipe.Preferred(_words[i], _words[i].text).x + PairGap;
            float x = -whole * 0.5f;
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].Rect.anchoredPosition = new Vector2(x, 0f);
                x += _rows[i].Width + WordGap;
                float words = TextPipe.Preferred(_words[i], _words[i].text).x;
                _words[i].rectTransform.sizeDelta = new Vector2(words + 4f, _words[i].rectTransform.sizeDelta.y);
                _words[i].rectTransform.anchoredPosition = new Vector2(x, 0f);
                x += words + PairGap;
            }
        }
    }

    /// <summary>
    /// Which keys answer what, for the places that teach: lesson cards and the
    /// Codex. The verb pill in a fight asks its view; a test holds the two together.
    /// </summary>
    public static class KeyGuide
    {
        private static readonly KeySign[] None = Array.Empty<KeySign>();
        private static readonly KeySign[] TapOrArrows = { KeySign.Tap, KeySign.Arrows };
        private static readonly KeySign[] Arrows = { KeySign.Arrows };
        private static readonly KeySign[] Ability = { KeySign.Ability };
        private static readonly KeySign[] Potions = { KeySign.Health, KeySign.Rage };

        public static KeySign[] For(PatternId pattern) => KeyCap.Answering(StyleOf(pattern), PatternCatalog.Info(pattern).Input);

        private static KeyboardStyle StyleOf(PatternId pattern)
        {
            switch (pattern)
            {
                case PatternId.Volley: return KeyboardStyle.Lanes;
                case PatternId.Grapple: return KeyboardStyle.Sides;
                case PatternId.Sigil: return KeyboardStyle.Trace;
                case PatternId.WeakSpot: return KeyboardStyle.Cursor;
                default: return KeyboardStyle.Default;
            }
        }

        public static KeySign[] For(MinigameId room)
        {
            switch (room)
            {
                case MinigameId.SpikeRun: return KeyCap.Answering(KeyboardStyle.Lanes, InputKind.Drag);
                case MinigameId.RuneDoor: return KeyCap.Answering(KeyboardStyle.Trace, InputKind.Trace);
                case MinigameId.Brew:
                case MinigameId.SkullCups: return KeyCap.Answering(KeyboardStyle.Spots, InputKind.Target);
                case MinigameId.RatChase: return KeyCap.Answering(KeyboardStyle.Spots, InputKind.Target, rows: true);
                case MinigameId.DartHall: return KeyCap.Answering(KeyboardStyle.Default, InputKind.Swipe);
                default: return KeyCap.Answering(KeyboardStyle.Default, InputKind.Tap);
            }
        }

        /// <summary>The keys a lesson's own words ask for; none when it asks for nothing with a key of its own.</summary>
        public static KeySign[] For(Lesson lesson)
        {
            if (lesson == null) return None;
            string id = lesson.Id.Substring(lesson.Id.IndexOf(':') + 1);
            switch (lesson.Kind)
            {
                case LessonKind.Attack:
                    // Its card says both: a tap parries, a swipe dodges.
                    if (id == nameof(PatternId.Strike)) return TapOrArrows;
                    return Enum.TryParse(id, out PatternId pattern) ? For(pattern) : None;
                case LessonKind.Room:
                    return Enum.TryParse(id, out MinigameId room) ? For(room) : None;
                case LessonKind.Basics:
                    switch (Enum.TryParse(id, out BasicLesson basic) ? basic : BasicLesson.Boss)
                    {
                        case BasicLesson.YourTurn:
                        case BasicLesson.Stagger: return Arrows;
                        case BasicLesson.Potions: return Potions;
                        case BasicLesson.Focus:
                        case BasicLesson.Bulwark:
                        case BasicLesson.Riposte:
                        case BasicLesson.Quake:
                        case BasicLesson.Transmute:
                        case BasicLesson.Lullaby: return Ability;
                        default: return None;
                    }

                default:
                    return None;
            }
        }
    }
}
