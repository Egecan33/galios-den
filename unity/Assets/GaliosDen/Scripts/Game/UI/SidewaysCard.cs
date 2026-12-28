using System;
using GaliosDen.Game.Art;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A phone lying on its side in a browser is a few hundred pixels high:
    /// the portrait column would be a stamp in the middle. This card covers
    /// the game until the phone stands up again, and raises
    /// <see cref="Turned"/> so a fight can stop first. A tablet, a computer
    /// and the store apps (locked to portrait) never see it.
    /// </summary>
    public sealed class SidewaysCard : MonoBehaviour
    {
        /// <summary>A touch screen lying down and lower than this, in the page's own pixels, is a phone on its side: the largest phones are about 480, the smallest tablets 600.</summary>
        public const float LowestTablet = 500f;

        public const string Title = "Turn your phone upright";
        public const string Reason = "Gabalio's Den is played upright.";
        public const string Waiting = "The game is paused.";

        /// <summary>Above every sheet and the challenge stage, under the developer mark.</summary>
        private const int Order = 29000;

        private const float Cycle = 3.6f;
        private const float TextLeft = -330f, TextWidth = 1620f, TitleSize = 172f;

        /// <summary>Test hook: stands in for the page. Returns whether fingers are the main pointer and the page's height in its own pixels.</summary>
        public static Func<Vector2, (bool touch, float height)> Probe { get; set; }

        private Canvas _root;
        private CanvasGroup _group;
        private RectTransform _content;
        private RectTransform _phone;
        private TextMeshProUGUI _title, _line;
        private GameObject _sheet;
        private Vector2 _screen;
        private float _time;
        private int _laid;

        /// <summary>Raised once each time the phone is laid on its side, before the card is drawn.</summary>
        public event Action Turned;

        public bool Showing => _sheet != null && _sheet.activeSelf;

        /// <summary>The picture of the phone: 90 degrees lying, 0 upright.</summary>
        public float PhoneAngle => _phone.localEulerAngles.z;

        /// <summary>Whether a window of this shape is a phone on its side.</summary>
        public static bool IsSideways(bool touchFirst, Vector2 screen, float pageHeight) =>
            touchFirst && screen.x > screen.y && pageHeight > 0f && pageHeight < LowestTablet;

        public static SidewaysCard Create(UiContext ui, Transform canvas)
        {
            var holder = UiKit.Stretch(canvas, "Sideways");
            var card = holder.gameObject.AddComponent<SidewaysCard>();
            card._root = canvas.GetComponent<Canvas>();
            card.Build(ui);
            return card;
        }

        private void Build(UiContext ui)
        {
            var sheet = UiKit.Stretch(transform, "Sheet");
            _sheet = sheet.gameObject;
            var canvas = _sheet.AddComponent<Canvas>();
            _sheet.AddComponent<GraphicRaycaster>();
            _group = _sheet.AddComponent<CanvasGroup>();
            var dark = _sheet.AddComponent<Image>();
            dark.color = new Color(0.05f, 0.033f, 0.075f, 1f);
            dark.raycastTarget = true;

            _content = UiKit.Rect(sheet, "Content", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2800f, 1200f));
            var glow = UiKit.Rect(_content, "Glow", new Vector2(0.5f, 0.5f), new Vector2(-900f, 0f), new Vector2(1700f, 1700f));
            UiKit.Image(glow, UiArt.Glow, UiColors.Gold.WithAlpha(0.1f));
            _phone = UiKit.Rect(_content, "Phone", new Vector2(0.5f, 0.5f), new Vector2(-900f, 0f), new Vector2(480f, 900f));
            UiKit.Image(_phone, UiArt.Fill, UiColors.Gold, sliced: true).pixelsPerUnitMultiplier = 0.4f;
            var glass = UiKit.Rect(_phone, "Glass", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(436f, 856f));
            UiKit.Image(glass, UiArt.Fill, UiColors.ObsidianTop, sliced: true).pixelsPerUnitMultiplier = 0.46f;
            var down = UiKit.Rect(glass, "Down", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(240f, 240f));
            UiKit.Image(down, UiArt.Icon(IconId.Descend), UiColors.Gold);

            var title = _title = ui.Type.Text(_content, "Title", Title, TextStyle.Heading, new Vector2(0.5f, 0.5f), new Vector2(TextLeft + TextWidth * 0.5f, 130f), new Vector2(TextWidth, 460f), TextAlignmentOptions.BottomLeft);
            title.enableAutoSizing = false;
            title.fontSize = TitleSize;
            _line = ui.Type.Text(_content, "Line", Reason, TextStyle.Body, new Vector2(0.5f, 0.5f), new Vector2(TextLeft + TextWidth * 0.5f, -250f), new Vector2(TextWidth, 240f), TextAlignmentOptions.TopLeft);
            _line.enableAutoSizing = true;
            _line.fontSizeMin = 66f;
            _line.fontSizeMax = 88f;
            _sheet.SetActive(false);
            canvas.additionalShaderChannels = _root.additionalShaderChannels;
        }

        /// <summary>The line under the title: that the fight waits, or why the phone should stand.</summary>
        public void SetPaused(bool paused) => _line.text = paused ? Waiting : Reason;

        private void Update()
        {
            SafeArea.Read(_root, out var screen);
            if (screen != _screen)
            {
                _screen = screen;
                var page = Probe != null ? Probe(screen) : (WebBridge.TouchFirst, WebBridge.PageHeight);
                Show(IsSideways(page.Item1, screen, page.Item2));
            }

            if (!Showing) return;
            if (_laid > 0 && --_laid >= 0) Lay();
            if (Motion.Reduced) return;
            _time += Time.unscaledDeltaTime;
            _group.alpha = Mathf.Clamp01(_time / 0.25f);
            _phone.localRotation = Quaternion.Euler(0f, 0f, AngleAt(_time % Cycle));
        }

        /// <summary>Lies for a moment, stands up in one slow turn, and stays standing before it starts again.</summary>
        private static float AngleAt(float time)
        {
            if (time > Cycle - 0.35f) return Mathf.SmoothStep(0f, 90f, (time - (Cycle - 0.35f)) / 0.35f);
            return 90f - Mathf.SmoothStep(0f, 90f, (time - 0.7f) / 0.9f);
        }

        private void Show(bool on)
        {
            if (on && !Showing)
            {
                SetPaused(false);
                Turned?.Invoke();
                transform.SetAsLastSibling();
                _sheet.SetActive(true);
                var canvas = _sheet.GetComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = Order;
                _time = 0f;
                _group.alpha = Motion.Reduced ? 1f : 0f;
                _phone.localRotation = Quaternion.identity;
            }
            else if (!on && Showing)
            {
                _sheet.SetActive(false);
            }

            if (on) _laid = 3; // the canvas takes its new size a frame or two after the window does
        }

        private void Lay()
        {
            float width = ((RectTransform)transform).rect.width;
            _content.localScale = Vector3.one * Mathf.Min(1f, width / 2900f);
            BalanceTitle();
        }

        /// <summary>Breaks the title where its two lines come out most even, in whatever language it is read: no word stands alone under a long line.</summary>
        private void BalanceTitle()
        {
            string shown = _title.textPreprocessor is TextPipe pipe ? pipe.Shown(Title) : Title;
            _title.fontSize = TitleSize;
            float best = float.MaxValue;
            for (int i = shown.IndexOf(' '); i > 0; i = shown.IndexOf(' ', i + 1))
            {
                float longer = Mathf.Max(_title.GetPreferredValues(shown.Substring(0, i)).x, _title.GetPreferredValues(shown.Substring(i + 1)).x);
                best = Mathf.Min(best, longer * 1.03f);
            }

            if (best > TextWidth)
            {
                _title.fontSize = TitleSize * TextWidth / best;
                best = TextWidth;
            }

            _title.rectTransform.sizeDelta = new Vector2(best, _title.rectTransform.sizeDelta.y);
            _title.rectTransform.anchoredPosition = new Vector2(TextLeft + best * 0.5f, _title.rectTransform.anchoredPosition.y);
        }
    }
}
