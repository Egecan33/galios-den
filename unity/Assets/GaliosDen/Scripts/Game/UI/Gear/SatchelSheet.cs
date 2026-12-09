using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// What the heir carries out of the den so far: opened from the satchel
    /// on the HUD while the fight waits. It lists the found gear and says the
    /// one thing that matters about it: it is only kept by escaping.
    /// </summary>
    public sealed class SatchelSheet : MonoBehaviour
    {
        private const float CardWidth = 1040f;
        private const float CardHeight = 1320f;
        private const int Columns = 3;
        private const float ColumnPitch = GearCard.Width + 12f;
        private const float RowPitch = GearCard.Height + 12f;

        /// <summary>The reminder under the title.</summary>
        public const string Reminder = "Found gear is yours only if this heir escapes. Fall, and the den keeps all of it.";

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private RectTransform _content;
        private TextMeshProUGUI _count;
        private TextMeshProUGUI _empty;
        private readonly List<GearCard> _cards = new List<GearCard>();

        /// <summary>Raised when the sheet closes, so the fight can go on.</summary>
        public event Action Closed;

        public bool Visible => _root.gameObject.activeSelf;

        /// <summary>How many items the list shows.</summary>
        public int Shown { get; private set; }

        public CarvedButton CloseButton { get; private set; }

        public GearCard Card(int index) => _cards[index];

        /// <summary>The line that counts the carried items.</summary>
        public string CountText => _count.text;

        public static SatchelSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "Satchel");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<SatchelSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet._group = root.gameObject.AddComponent<CanvasGroup>();
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Visible, () => sheet.Close());
            return sheet;
        }

        private void Build()
        {
            var chrome = _ui.Chrome;
            var type = _ui.Type;
            var scrim = chrome.Scrim(_root, "Scrim", 0.8f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _card = chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(CardWidth, CardHeight));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);

            chrome.Icon(_card, "Icon", IconId.Satchel, top, new Vector2(-264, -88), 84, UiColors.Gold);
            var title = type.Text(_card, "Title", "CARRIED GEAR", TextStyle.Heading, top, new Vector2(54, -88), new Vector2(520, 72), TextAlignmentOptions.Left);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            type.Gold(title);
            _count = type.Text(_card, "Count", string.Empty, TextStyle.Label, top, new Vector2(0, -158), new Vector2(900, 36));
            _count.color = TypeKit.Parchment;
            var note = type.Text(_card, "Reminder", Reminder, TextStyle.LoreItalic, top, new Vector2(0, -222), new Vector2(900, 84));
            note.fontSize = 32;
            note.color = UiColors.Danger;
            chrome.Divider(_card, top, new Vector2(0, -282), 820);

            // Insets: left, bottom, right, top.
            UiKit.Scroll(_card, "List", new Vector4(16, 176, 16, 300), out _content);
            _empty = type.Text(_card, "Empty", "Nothing yet. Bosses always drop gear; elites often do.", TextStyle.Body, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(820, 120));
            _empty.color = TypeKit.Parchment;

            CloseButton = chrome.Button(_card, "Close", "BACK TO THE FIGHT", new Vector2(0.5f, 0f), new Vector2(0, 96), new Vector2(620, 112), ButtonKind.Primary, Close);
        }

        /// <summary>Opens the list on <paramref name="carried"/>, the gear found in this run so far.</summary>
        public void Open(IReadOnlyList<GearItem> carried)
        {
            int count = carried != null ? carried.Count : 0;
            Shown = count;
            _count.text = count == 0 ? "THE SATCHEL IS EMPTY" : (GearUi.Count(count) + " carried").ToUpperInvariant();
            _empty.gameObject.SetActive(count == 0);

            var top = new Vector2(0.5f, 1f);
            while (_cards.Count < count) _cards.Add(GearCard.Create(_ui, _content, "Carried " + _cards.Count, top, Vector2.zero, null));
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                bool on = i < count;
                card.gameObject.SetActive(on);
                if (!on) continue;
                card.Home = new Vector2((i % Columns - 1) * ColumnPitch, -10f - GearCard.Height * 0.5f - (i / Columns) * RowPitch);
                card.Rect.anchoredPosition = card.Home;
                card.Show(carried[i]);
            }

            int rows = (count + Columns - 1) / Columns;
            _content.sizeDelta = new Vector2(_content.sizeDelta.x, 20f + rows * RowPitch);
            _content.anchoredPosition = Vector2.zero;

            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            Motion.Fade(_group, 0f, 1f, 0.18f);
            Motion.Scale(_card, 0.94f, 1f, 0.28f, Ease.OutBack);
            for (int i = 0; i < count && i < 12; i++) _cards[i].Enter(0.08f + i * 0.04f);
            _ui.Play(UiCue.Click);
        }

        public void Close()
        {
            if (!_root.gameObject.activeSelf) return;
            _root.gameObject.SetActive(false);
            _ui.Play(UiCue.Click);
            Closed?.Invoke();
        }
    }
}
