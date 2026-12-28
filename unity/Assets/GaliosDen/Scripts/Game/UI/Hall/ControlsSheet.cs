using GaliosDen.Game.Challenges;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Every key and every controller button with what it does, opened from
    /// Settings. One row each: what it does, the key, the button. The buttons
    /// are drawn as the pad last connected has them.
    /// </summary>
    public sealed class ControlsSheet : MonoBehaviour
    {
        public const float CardHeight = 1720f;
        private const float RowStep = 88f;
        private const float FirstRow = -322f;
        private const float CapHeight = 62f;
        private const float KeyX = 120f;
        private const float PadX = 338f;

        private static readonly (string does, KeySign[] signs)[] Rows =
        {
            ("Strike, parry and hold", new[] { KeySign.Tap }),
            ("Dodge, slash and aim", new[] { KeySign.Arrows }),
            ("Move the gold ring in menus", new[] { KeySign.Arrows }),
            ("Press what the ring is on", new[] { KeySign.Confirm }),
            ("Go back or close", new[] { KeySign.Back }),
            ("Change the tab", new[] { KeySign.TabLeft, KeySign.TabRight }),
            ("Scroll the page", new[] { KeySign.Scroll }),
            ("Health potion", new[] { KeySign.Health }),
            ("Rage potion", new[] { KeySign.Rage }),
            ("Class ability", new[] { KeySign.Ability }),
            ("Gatekey or bargain", new[] { KeySign.Trick }),
            ("Open the satchel", new[] { KeySign.Satchel }),
            ("Read the pact you swore", new[] { KeySign.Pact }),
            ("Pause", new[] { KeySign.Pause }),
        };

        private UiContext _ui;
        private RectTransform _root;
        private RectTransform _card;
        private CanvasGroup _group;
        private readonly KeyRow[] _pads = new KeyRow[Rows.Length];

        public bool Open => _root.gameObject.activeSelf;

        public RectTransform Card => _card;

        public static ControlsSheet Create(UiContext ui, RectTransform parent)
        {
            var root = UiKit.Stretch(parent, "Controls");
            var sheet = root.gameObject.AddComponent<ControlsSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            root.gameObject.SetActive(false);
            return sheet;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.72f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1000, CardHeight));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);
            var title = _ui.Type.Text(_card, "Title", "CONTROLS", TextStyle.Subheading, top, new Vector2(0, -66), new Vector2(800, 64));
            _ui.Type.Gold(title, glow: false);
            title.characterSpacing = 6f;
            _ui.Chrome.Divider(_card, top, new Vector2(0, -116), 600f, 0.6f);
            var finger = _ui.Type.Text(_card, "Finger", "Tap to parry, swipe to dodge, then slash on your turn", TextStyle.Caption, top, new Vector2(0, -172), new Vector2(880, 84));
            finger.fontSize = UiSpace.MinText;
            finger.color = TypeKit.Parchment;
            Head("KeyboardHead", "KEYBOARD", KeyX);
            Head("ControllerHead", "CONTROLLER", PadX);

            for (int i = 0; i < Rows.Length; i++)
            {
                float y = FirstRow - i * RowStep;
                if (i % 2 == 0)
                {
                    var band = UiKit.Image(UiKit.Rect(_card, "Band" + i, top, new Vector2(0, y), new Vector2(900, RowStep)), null, new Color(1f, 1f, 1f, 0.035f));
                    band.raycastTarget = false;
                }

                var does = _ui.Type.Text(_card, "Does" + i, Rows[i].does, TextStyle.BodyStrong, top, new Vector2(-232f, y), new Vector2(410, 84), TMPro.TextAlignmentOptions.Left);
                does.fontSize = 32f;
                does.enableAutoSizing = true;
                does.fontSizeMin = UiSpace.MinText;
                does.fontSizeMax = 32f;
                Caps("Key" + i, ControlDevice.Keyboard, i, new Vector2(KeyX, y));
                _pads[i] = Caps("Pad" + i, ControlDevice.Pad, i, new Vector2(PadX, y));
            }

            _ui.Chrome.Button(_card, "Close", "DONE", new Vector2(0.5f, 0f), new Vector2(0, 88), new Vector2(520, 112), ButtonKind.Secondary, Close, IconId.Check);
        }

        private void Head(string name, string text, float x)
        {
            var head = _ui.Type.Text(_card, name, text, TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(x, -248f), new Vector2(230, 40));
            head.color = UiColors.Gold;
            head.fontSize = UiSpace.MinText;
            head.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        }

        /// <summary>The caps of one row for one device, centred in their column.</summary>
        private KeyRow Caps(string name, ControlDevice device, int row, Vector2 at)
        {
            KeyRow caps = null;
            caps = KeyRow.Create(_card, name, CapHeight, () =>
            {
                if (caps != null) caps.Rect.anchoredPosition = new Vector2(at.x - caps.Width * 0.5f, at.y);
            });
            caps.Rect.anchorMin = caps.Rect.anchorMax = new Vector2(0.5f, 1f);
            caps.Always = device;
            caps.Show(Rows[row].signs);
            return caps;
        }

        public void Show()
        {
            // The pad may have been plugged in since: its own letters or shapes.
            for (int i = 0; i < _pads.Length; i++) _pads[i].Show(Rows[i].signs);
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            float room = ((RectTransform)_root.parent).rect.height - 60f;
            float scale = room > 0f ? Mathf.Min(1f, room / (CardHeight + 60f)) : 1f;
            _card.localScale = new Vector3(scale, scale, 1f);
            Motion.Fade(_group, 0f, 1f, 0.2f);
            Motion.Scale(_card, 0.92f * scale, scale, 0.28f, Ease.OutBack);
        }

        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Click);
            _root.gameObject.SetActive(false);
        }
    }
}
