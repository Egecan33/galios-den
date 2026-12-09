using System;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// One line low on the stage when a game that speaks by sound starts while
    /// the game's own sound is off: "Sound is off. Follow the pulses." and a
    /// SOUND ON button. Each such game also shows every cue on screen, so the
    /// line is a hint, not a gate; it leaves when the game ends or after a few
    /// seconds. The button sits on its own canvas with a raycaster, so a tap
    /// on it never reaches the game's gestures.
    /// </summary>
    public sealed class SoundNotice : MonoBehaviour
    {
        public const float Seconds = 6f;
        private const float Width = 900f;
        private const float Height = 112f;

        private RectTransform _root;
        private CanvasGroup _group;
        private Button _button;
        private float _age = -1f;
        private Action _turnOn;

        /// <summary>True while the line is up.</summary>
        public bool Visible => _age >= 0f;

        /// <summary>Taps the SOUND ON button (tests, the autopilot's notes).</summary>
        public void Press() => OnPress();

        public static SoundNotice Create(UiKit ui, RectTransform parent)
        {
            var root = Draw.Group(parent, "Sound Notice");
            root.anchoredPosition = new Vector2(0f, -ActionSpace.HalfHeight + 250f);
            var notice = root.gameObject.AddComponent<SoundNotice>();
            notice._root = root;
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = false;
            root.gameObject.AddComponent<GraphicRaycaster>();
            notice._group = root.gameObject.AddComponent<CanvasGroup>();

            Draw.Sliced(root, "Trim", new Color(1f, 0.8f, 0.3f, 0.9f), Vector2.zero, new Vector2(Width + 8f, Height + 8f));
            Draw.Sliced(root, "Fill", ChallengeTheme.Obsidian, Vector2.zero, new Vector2(Width, Height));
            var line = Draw.Text(ui, root, "Line", "Sound is off. Follow the pulses.", 36f, new Color(0.95f, 0.92f, 0.86f),
                new Vector2(-150f, 0f), new Vector2(560f, Height));
            line.alignment = TextAlignmentOptions.Center;
            notice._button = ui.Button(root, "SoundOn", "SOUND ON", new Vector2(0.5f, 0.5f), new Vector2(Width * 0.5f - 170f, 0f), new Vector2(300f, 86f),
                new Color(1f, 0.78f, 0.28f), new Color(0.12f, 0.08f, 0.16f), notice.OnPress, fontSize: 40);
            notice.HideNow();
            return notice;
        }

        /// <summary>Puts the line up; <paramref name="turnOn"/> runs when SOUND ON is tapped.</summary>
        public void Show(Action turnOn)
        {
            _turnOn = turnOn;
            _age = 0f;
            _root.gameObject.SetActive(true);
            _group.alpha = 0f;
            _group.interactable = true;
            _group.blocksRaycasts = true;
        }

        public void HideNow()
        {
            _age = -1f;
            _turnOn = null;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void OnPress()
        {
            var turnOn = _turnOn;
            HideNow();
            turnOn?.Invoke();
        }

        private void Update()
        {
            if (_age < 0f) return;
            _age += Time.unscaledDeltaTime;
            if (_age >= Seconds)
            {
                HideNow();
                return;
            }

            float fadeIn = Mathf.Clamp01(_age / 0.2f);
            float fadeOut = Mathf.Clamp01((Seconds - _age) / 0.4f);
            _group.alpha = Mathf.Min(fadeIn, fadeOut);
        }
    }
}
