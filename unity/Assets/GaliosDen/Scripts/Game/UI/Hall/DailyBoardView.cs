using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Today's board: the family's best Daily Den run against nine rival houses
    /// that ran the same den. The rivals are simulated from the date, so every
    /// player sees the same field; they are worked out once a day, one house a
    /// frame, and kept for the session.
    /// </summary>
    public sealed class DailyBoardView : MonoBehaviour
    {
        private const float RowHeight = 92f;
        private const float Width = 960f;

        private static int _cachedDay;
        private static readonly List<BoardEntry> Cached = new List<BoardEntry>();

        private UiContext _ui;
        private RectTransform _root;
        private RectTransform _panel;
        private RectTransform _rows;
        private TextMeshProUGUI _footer;
        private readonly List<GameObject> _rowObjects = new List<GameObject>();
        private Coroutine _filling;

        public bool Showing => _root != null && _root.gameObject.activeSelf;

        /// <summary>Today's rivals if they are already worked out; null otherwise.</summary>
        public static IReadOnlyList<BoardEntry> RivalsIfReady(int dateKey) =>
            _cachedDay == dateKey && Cached.Count == DailyRivals.Count ? Cached : null;

        /// <summary>Today's rivals, worked out now if need be (a few milliseconds a house).</summary>
        public static IReadOnlyList<BoardEntry> Rivals(DateTime day)
        {
            int key = DailyDen.DateKey(day.Year, day.Month, day.Day);
            if (_cachedDay != key) { Cached.Clear(); _cachedDay = key; }
            for (int i = Cached.Count; i < DailyRivals.Count; i++) Cached.Add(DailyRivals.Play(day.Year, day.Month, day.Day, i));
            return Cached;
        }

        public static DailyBoardView Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "DailyBoard");
            var view = root.gameObject.AddComponent<DailyBoardView>();
            view._ui = ui;
            view._root = root;
            view.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => view.Visible, () => view.Hide());
            return view;
        }

        private void Build()
        {
            var dim = UiKit.Image(SafeArea.BleedOut(UiKit.Stretch(_root, "Dim")), null, new Color(0.02f, 0.01f, 0.04f, 0.82f), false, true);
            var close = dim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Hide);

            _panel = _ui.Chrome.Panel(_root, "Board", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, 1200));
            var top = new Vector2(0.5f, 1f);
            var kicker = _ui.Type.Text(_panel, "Kicker", "THE SAME DEN FOR EVERYONE", TextStyle.Label, top, new Vector2(0, -56), new Vector2(880, 36));
            kicker.color = UiColors.Gold;
            _ui.Type.Text(_panel, "Title", "TODAY'S BOARD", TextStyle.Heading, top, new Vector2(0, -118), new Vector2(880, 76));
            var sub = _ui.Type.Text(_panel, "Sub", "Nine rival houses ran today's den with the same heir. Bank more gold than they did.", TextStyle.Caption, top, new Vector2(0, -190), new Vector2(860, 80));
            sub.color = UiColors.Ivory.WithAlpha(0.75f);
            _rows = UiKit.Rect(_panel, "Rows", top, new Vector2(0, -246), new Vector2(Width - 60f, 10f), new Vector2(0.5f, 1f));
            _footer = _ui.Type.Text(_panel, "Footer", "", TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(880, 44));
            _footer.color = UiColors.Ivory.WithAlpha(0.7f);
        }

        public void Show(Progression family, string house)
        {
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            if (_filling != null) StopCoroutine(_filling);
            _filling = StartCoroutine(Fill(family, house));
        }

        public bool Visible => _root.gameObject.activeSelf;

        public void Hide()
        {
            if (_filling != null) StopCoroutine(_filling);
            _filling = null;
            _root.gameObject.SetActive(false);
        }

        private IEnumerator Fill(Progression family, string house)
        {
            var today = family.Live.Today;
            int key = DailyDen.DateKey(today.Year, today.Month, today.Day);
            if (_cachedDay != key) { Cached.Clear(); _cachedDay = key; }
            while (Cached.Count < DailyRivals.Count)
            {
                Draw(Cached, family, house, key, false);
                yield return null;
                Cached.Add(DailyRivals.Play(today.Year, today.Month, today.Day, Cached.Count));
            }

            Draw(Cached, family, house, key, true);
            _filling = null;
        }

        private void Draw(IReadOnlyList<BoardEntry> rivals, Progression family, string house, int key, bool done)
        {
            foreach (var go in _rowObjects) Destroy(go);
            _rowObjects.Clear();
            bool played = family != null && family.PlayedDaily(key);
            // Every house plays the day's heir, so every face wears the day's class.
            var today = family != null ? family.Live.Today : default;
            var day = DailyDen.HeirFor(family != null ? DailyDen.SeedFor(today.Year, today.Month, today.Day) : 0UL);
            var board = DailyBoard.With(rivals, house, family != null ? family.DailyBest(key) : 0, played);
            for (int i = 0; i < board.Count; i++) _rowObjects.Add(Row(board[i], i, board[i].IsPlayer && family != null ? family.Bloodline.Current : RivalFace.Of(board[i].House, day.Class)));

            float rowsHeight = DailyRivals.Count + 1;
            _panel.sizeDelta = new Vector2(Width, 246f + rowsHeight * RowHeight + 120f);
            int place = DailyBoard.PlaceOfPlayer(board);
            if (!done) _footer.text = "The rival houses are still in the den...";
            else if (!played) _footer.text = "Escape today's den with gold to take a place. Tap to close.";
            else _footer.text = "Place " + place + " of " + board.Count + ". Tap to close.";
        }

        private GameObject Row(BoardEntry entry, int index, Heir face)
        {
            var row = UiKit.Rect(_rows, "Row", new Vector2(0.5f, 1f), new Vector2(0, -RowHeight * (index + 0.5f)), new Vector2(Width - 60f, RowHeight - 8f));
            var plate = UiKit.Image(row, null, entry.IsPlayer ? UiColors.Gold.WithAlpha(0.18f) : new Color(1f, 1f, 1f, index % 2 == 0 ? 0.04f : 0f));
            plate.raycastTarget = false;
            // The player's own house is framed as well as lit.
            if (entry.IsPlayer) _ui.Chrome.Sprite(row, "Own", UiArt.TrimSmall, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width - 60f, RowHeight - 8f), UiColors.Gold, true);
            var left = new Vector2(0f, 0.5f);
            var place = _ui.Type.Text(row, "Place", (index + 1).ToString(), TextStyle.Number, left, new Vector2(44, 0), new Vector2(80, 60));
            place.fontSize = 40;
            place.color = index < 3 ? UiColors.Gold : UiColors.Ivory.WithAlpha(0.7f);
            Lexicon.Paint(_ui.Chrome.Portrait(row, "Face", left, new Vector2(122, 0), 74), face);
            var name = _ui.Type.Text(row, "House", entry.IsPlayer ? entry.House + "  (you)" : entry.House, TextStyle.BodyStrong, left, new Vector2(172 + 245, 18), new Vector2(490, 44), TextAlignmentOptions.Left);
            name.fontSize = 34;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.color = entry.IsPlayer ? UiColors.Gold : UiColors.Ivory;
            string detail = entry.IsPlayer ? entry.Detail : entry.Style + "  ·  " + entry.Detail;
            var line = _ui.Type.Text(row, "Detail", detail, TextStyle.Caption, left, new Vector2(172 + 245, -22), new Vector2(490, 40), TextAlignmentOptions.Left);
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.enableAutoSizing = true;
            line.fontSizeMin = 26f;
            line.fontSizeMax = UiSpace.MinText;
            line.color = TypeKit.Parchment;
            var right = new Vector2(1f, 0.5f);
            var score = _ui.Type.Text(row, "Score", entry.Score > 0 ? entry.Score.ToString() : "0", TextStyle.Number, right, new Vector2(-150, 0), new Vector2(160, 60), TextAlignmentOptions.Right);
            score.fontSize = 40;
            score.color = entry.Score > 0 ? UiColors.Gold : UiColors.Ivory.WithAlpha(0.45f);
            _ui.Chrome.Icon(row, "Coin", IconId.Coin, right, new Vector2(-38, 0), 40, entry.Score > 0 ? UiColors.Gold : UiColors.Ivory.WithAlpha(0.35f));
            return row.gameObject;
        }
    }
}
