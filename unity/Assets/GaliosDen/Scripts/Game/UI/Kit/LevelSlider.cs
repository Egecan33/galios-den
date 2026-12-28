using System;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A level from 0 to 100: a carved track with a gold fill, a knob and the
    /// number beside it. A press anywhere on it takes the knob there and a drag
    /// moves it, in steps of <see cref="Grain"/>. While it moves,
    /// <see cref="Moving"/> lets the player hear the level;
    /// <see cref="Changed"/> comes once, when the finger lifts, so a drag is
    /// saved once.
    /// </summary>
    public sealed class LevelSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerClickHandler
    {
        /// <summary>The levels a finger can choose are this far apart.</summary>
        public const int Grain = 5;

        /// <summary>One <see cref="Step"/>: a key or a gamepad's stick crosses the whole track in ten.</summary>
        public const int StepSize = 10;

        private const float Knob = 60f;
        private const float Bar = 26f;

        private RectTransform _rt;
        private RectTransform _fill;
        private RectTransform _knob;
        private Image _fillImage;
        private TextMeshProUGUI _number;
        private float _track;
        private bool _off;
        private bool _held;

        /// <summary>The level while a finger is still on it.</summary>
        public event Action<int> Moving;

        /// <summary>The level the player chose.</summary>
        public event Action<int> Changed;

        public int Value { get; private set; } = 100;

        /// <summary>The number beside the track; "Off" at zero.</summary>
        public TextMeshProUGUI Number => _number;

        /// <summary><paramref name="size"/> holds the track and, at its right end, the number.</summary>
        public static LevelSlider Create(UiContext ui, Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, float numberWidth)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, size);
            var slider = rt.gameObject.AddComponent<LevelSlider>();
            slider._rt = rt;
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            float track = size.x - numberWidth - Knob;
            slider._track = track;
            var left = new Vector2(0, 0.5f);
            var back = ui.Chrome.Sprite(rt, "Track", UiArt.Pill, left, new Vector2(Knob * 0.5f + track * 0.5f, 0), new Vector2(track + Bar, Bar), new Color(0.06f, 0.04f, 0.09f, 0.92f), true);
            back.pixelsPerUnitMultiplier = 64f / Bar;
            slider._fillImage = ui.Chrome.Sprite(rt, "Fill", UiArt.Pill, left, new Vector2(Knob * 0.5f - Bar * 0.5f, 0), new Vector2(track, Bar), UiColors.Gold, true);
            slider._fillImage.pixelsPerUnitMultiplier = 64f / Bar;
            slider._fill = slider._fillImage.rectTransform;
            slider._fill.pivot = left;
            var knob = ui.Chrome.Sprite(rt, "Knob", UiArt.MedallionFace, left, Vector2.zero, new Vector2(Knob, Knob), UiColors.Ivory);
            slider._knob = knob.rectTransform;
            back.raycastTarget = slider._fillImage.raycastTarget = knob.raycastTarget = false;
            slider._number = ui.Type.Text(rt, "Number", "100", TextStyle.BodyStrong, new Vector2(1, 0.5f), new Vector2(-numberWidth * 0.5f, 0), new Vector2(numberWidth, 46), TextAlignmentOptions.Right);
            slider._number.textWrappingMode = TextWrappingModes.NoWrap; // "Spento" is one word
            slider._number.enableAutoSizing = true;
            slider._number.fontSizeMin = 20f;
            slider._number.fontSizeMax = 32f;
            slider._number.raycastTarget = false;
            slider.Place();
            return slider;
        }

        /// <summary>Shows a level; <paramref name="off"/> dims it (muted: the level waits where it is). Raises nothing.</summary>
        public void Set(int value, bool off = false)
        {
            Value = Mathf.Clamp(value, 0, 100);
            _off = off;
            Place();
        }

        /// <summary>One step up or down, as a key or a gamepad gives it: chosen at once.</summary>
        public void Step(int direction)
        {
            Take(Value + Math.Sign(direction) * StepSize);
            Changed?.Invoke(Value);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _held = true;
            Follow(eventData);
        }

        public void OnDrag(PointerEventData eventData) => Follow(eventData);

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_held) return;
            _held = false;
            Changed?.Invoke(Value);
        }

        /// <summary>Taken here, so a tap on the slider is not also a tap on the row it lies in.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
        }

        private void OnDisable()
        {
            // The sheet closed under the finger: what was heard last is what was chosen.
            if (!_held) return;
            _held = false;
            Changed?.Invoke(Value);
        }

        private void Follow(PointerEventData eventData)
        {
            if (!_held || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, eventData.position, eventData.pressEventCamera, out var at)) return;
            float along = (at.x - _rt.rect.xMin - Knob * 0.5f) / _track;
            Take(Mathf.RoundToInt(Mathf.Clamp01(along) * 100f / Grain) * Grain);
        }

        private void Take(int value)
        {
            value = Mathf.Clamp(value, 0, 100);
            if (value == Value && !_off) return;
            Value = value;
            _off = false;
            Place();
            Moving?.Invoke(value);
        }

        private void Place()
        {
            float x = _track * Value / 100f;
            _knob.anchoredPosition = new Vector2(Knob * 0.5f + x, 0);
            _fill.sizeDelta = new Vector2(x + Bar, Bar);
            _fillImage.enabled = Value > 0;
            _fillImage.color = _off ? UiColors.GoldFaint : UiColors.Gold;
            _knob.GetComponent<Image>().color = _off ? new Color(0.55f, 0.52f, 0.56f) : UiColors.Ivory;
            if (_off || Value == 0) _number.text = "Off";
            else _number.SetText("{0}", Value);
            _number.color = _off || Value == 0 ? TypeKit.Faint : UiColors.Ivory;
        }
    }
}
