using System;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The one place where somebody speaks (unity/DESIGN.md, "Wardens talk"):
    /// a dark plate low on the screen, over the heir's back and under the
    /// enemy, with the speaker's name in their colour and one line. It keeps
    /// its own clock, which stands still while the game does; it never takes a
    /// tap away from anything. A second line replaces the first.
    /// </summary>
    public sealed class SpeechPlate : MonoBehaviour
    {
        /// <summary>Canvas units from the bottom of the screen to the plate: just over the names under the two round buttons.</summary>
        public const float Low = 536f;

        /// <summary>The same at the gate, whose card takes the bottom of the screen.</summary>
        public const float OverTheGate = 984f;

        public const float Width = 944f;

        private const float FadeIn = 0.16f, FadeOut = 0.18f;
        private const float SideRoom = 46f, NameRoom = 66f, FootRoom = 26f;

        /// <summary>Letters that appear in a second: faster than anyone reads, slow enough to see that it is being said.</summary>
        private const float LettersPerSecond = 52f;

        private RectTransform _plate;
        private CanvasGroup _group;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _line;
        private Image _rule;
        private TypeKit _type;

        private float _clock, _from, _wanted, _latest, _gone;
        private bool _up, _shown;
        private int _letters;
        private Action _begins;

        /// <summary>True while the game stands still (a pause, a lesson card): the plate waits with it.</summary>
        public Func<bool> Frozen { get; set; }

        public bool ReducedMotion { get; set; }

        /// <summary>A line is due or on the plate.</summary>
        public bool Busy => _up;

        /// <summary>The plate can be seen.</summary>
        public bool Showing => _shown;

        /// <summary>Who spoke last, as written on the plate; empty for a line nobody says. For tests.</summary>
        public string Speaker { get; private set; } = string.Empty;

        /// <summary>The last line, for tests.</summary>
        public string Line { get; private set; } = string.Empty;

        /// <summary>Lines shown so far, for tests.</summary>
        public int Count { get; private set; }

        /// <summary>The plate itself (layout tests read it).</summary>
        public RectTransform Plate => _plate;

        public TextMeshProUGUI LineLabel => _line;

        public TextMeshProUGUI NameLabel => _name;

        public static SpeechPlate Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Speech");
            UiKit.SubCanvas(root, false);
            var plate = root.gameObject.AddComponent<SpeechPlate>();
            plate.Build(ui, root);
            return plate;
        }

        private void Build(UiContext ui, RectTransform root)
        {
            _type = ui.Type;
            _plate = UiKit.Rect(root, "Plate", new Vector2(0.5f, 0f), new Vector2(0f, Low), new Vector2(Width, 190f), new Vector2(0.5f, 0f));
            ui.Chrome.Dress(_plate, PanelStyle.Glass);
            _group = _plate.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            _name = _type.Text(_plate, "Name", "", TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(Width - 2f * SideRoom, 44f));
            _name.textWrappingMode = TextWrappingModes.NoWrap;
            _rule = UiKit.Image(UiKit.Rect(_plate, "Rule", new Vector2(0.5f, 1f), new Vector2(0f, -61f), new Vector2(150f, 3f)), null, Color.white);
            _line = _type.Text(_plate, "Line", "", TextStyle.Lore, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(Width - 2f * SideRoom, 120f));
            _line.color = UiColors.Ivory;
            _line.fontSize = LineSize;
            _plate.gameObject.SetActive(false);
        }

        /// <summary>The line's size on the 1080-wide canvas: read at arm's length in two seconds.</summary>
        private const float LineSize = 48f;

        /// <summary>
        /// Puts a line on the plate. <paramref name="speaker"/> null: a line
        /// nobody says. It appears after <paramref name="delay"/> seconds, stays
        /// <paramref name="life"/> of them and is gone at the latest
        /// <paramref name="latest"/> seconds from now, fade and all.
        /// <paramref name="begins"/> runs as it appears (the voice).
        /// </summary>
        public void Say(string speaker, string line, Color color, float delay, float life, float latest = float.MaxValue, float at = Low, Action begins = null)
        {
            Hide();
            if (string.IsNullOrEmpty(line)) return;
            Speaker = speaker ?? string.Empty;
            Line = line;
            _begins = begins;
            _from = _clock + Mathf.Max(0f, delay);
            _wanted = _from + life;
            _latest = latest >= float.MaxValue ? float.MaxValue : _clock + latest;
            _gone = float.MaxValue;
            _up = true;
            _name.text = Speaker;
            _name.color = Color.Lerp(color, Color.white, 0.25f);
            _rule.color = new Color(color.r, color.g, color.b, 0.7f);
            _line.text = line;
            Lay(at);
        }

        /// <summary>Moves the latest moment the plate may still be up to <paramref name="seconds"/> from now.</summary>
        public void GoneWithin(float seconds)
        {
            if (_up) _latest = _clock + Mathf.Max(0f, seconds);
        }

        /// <summary>The line has been read: it fades now.</summary>
        public void Leave()
        {
            if (!_up) return;
            if (!_shown) Hide();
            else _gone = Mathf.Min(_gone, _clock + FadeOut);
        }

        /// <summary>Gone at once.</summary>
        public void Hide()
        {
            _up = false;
            _begins = null;
            if (!_shown) return;
            _shown = false;
            _plate.gameObject.SetActive(false);
        }

        /// <summary>The plate is as high as its line needs: one or two rows, never cut.</summary>
        private void Lay(float at)
        {
            bool named = Speaker.Length > 0;
            _name.gameObject.SetActive(named);
            _rule.gameObject.SetActive(named);
            float room = Width - 2f * SideRoom;
            _line.fontSize = LineSize;
            float height = Measure(room);
            if (height > 2.4f * LineSize)
            {
                // A long name in a long language: a little smaller before a third row.
                _line.fontSize = 42f;
                height = Measure(room);
            }

            // Two rows of about the same length read better than one and a last word.
            if (height > 1.4f * _line.fontSize)
            {
                float tight = room * 0.5f, wide = room;
                for (int i = 0; i < 5; i++)
                {
                    float middle = (tight + wide) * 0.5f;
                    if (Measure(middle) > height + 1f) tight = middle;
                    else wide = middle;
                }

                room = Mathf.Ceil(wide) + 2f;
            }

            float top = named ? NameRoom + 6f : FootRoom;
            _line.rectTransform.sizeDelta = new Vector2(room, height);
            _line.rectTransform.anchoredPosition = new Vector2(0f, -(top + height * 0.5f));
            _plate.sizeDelta = new Vector2(Width, top + height + FootRoom);
            _plate.anchoredPosition = new Vector2(0f, at);
        }

        private float Measure(float room)
        {
            _line.maxVisibleCharacters = int.MaxValue;
            return Mathf.Ceil(TextPipe.Preferred(_line, Line, room, 0f).y);
        }

        private void Update()
        {
            if (!_up || (Frozen != null && Frozen())) return;
            _clock += Time.unscaledDeltaTime;
            if (_clock < _from) return;
            if (!_shown)
            {
                _shown = true;
                Count++;
                _letters = -1;
                _plate.gameObject.SetActive(true);
                _line.maxVisibleCharacters = ReducedMotion ? int.MaxValue : 0;
                var begins = _begins;
                _begins = null;
                begins?.Invoke();
            }

            float age = _clock - _from;
            float end = Mathf.Min(_gone, Mathf.Min(_wanted, _latest));
            if (_clock >= end)
            {
                Hide();
                return;
            }

            _group.alpha = Mathf.Min(Mathf.Clamp01(age / FadeIn), Mathf.Clamp01((end - _clock) / FadeOut));
            if (ReducedMotion) return;
            float grow = Mathf.Clamp01(age / FadeIn);
            _plate.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, 1f - (1f - grow) * (1f - grow));
            int letters = Mathf.FloorToInt(age * LettersPerSecond) + 1;
            if (letters == _letters || _letters >= _line.textInfo.characterCount) return;
            _letters = letters;
            _line.maxVisibleCharacters = letters;
        }
    }
}
