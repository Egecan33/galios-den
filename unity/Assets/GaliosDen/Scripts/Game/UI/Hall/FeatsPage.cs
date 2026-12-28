using System.Collections.Generic;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The feats as medals on a board, three to a row: bronze, silver or gold by
    /// what they pay, grey iron until they are earned. The plate over the board
    /// shows the one that was tapped: its name, what it asks, what it pays.
    /// </summary>
    public sealed class FeatsPage : HallPage
    {
        private const int Columns = 3;
        private const float CellHeight = 300f, MedalSize = 176f, PlateTop = 96f, PlateHeight = 236f;

        private sealed class Cell
        {
            public FeatInfo Feat;
            public RectTransform Rect;
            public Medal Medal;
            public TextMeshProUGUI Name;
            public Image Pick;
        }

        private RectTransform _content;
        private TextMeshProUGUI _count;
        private Image _bar;
        private Medal _shown;
        private TextMeshProUGUI _name, _what, _pays;
        private readonly List<Cell> _cells = new List<Cell>();
        private int _earned = -1;
        private FeatId? _picked;

        /// <summary>The feat on the plate (tests read it).</summary>
        public FeatId? Picked => _picked;

        /// <summary>The medal on the board for a feat, to tap (tests use it).</summary>
        public Button ButtonOf(FeatId id) => _cells.Find(cell => cell.Feat.Id == id).Rect.GetComponent<Button>();

        /// <summary>The metal a feat's medal shows now: iron until it is earned.</summary>
        public MedalMetal MetalOn(FeatId id)
        {
            foreach (var cell in _cells) if (cell.Feat.Id == id) return cell.Medal.Metal;
            return MedalMetal.Iron;
        }

        protected override void Build()
        {
            var top = new Vector2(0.5f, 1f);
            _count = Ui.Type.Text(Root, "Count", "", TextStyle.BodyStrong, top, new Vector2(0, -24), new Vector2(900, 44));
            _count.fontSize = 34;
            var track = Ui.Chrome.Sprite(Root, "Track", UiArt.Pill, top, new Vector2(0, -70), new Vector2(760, 18), new Color(1, 1, 1, 0.12f), true);
            track.pixelsPerUnitMultiplier = 4f;
            _bar = Ui.Chrome.Sprite(track.rectTransform, "Bar", UiArt.Pill, new Vector2(0, 0.5f), Vector2.zero, new Vector2(760, 18), UiColors.Gold, true);
            _bar.rectTransform.pivot = new Vector2(0, 0.5f);
            _bar.pixelsPerUnitMultiplier = 4f;

            var plate = Ui.Chrome.Panel(Root, "Plate", top, new Vector2(0, -(PlateTop + PlateHeight * 0.5f)), new Vector2(0, PlateHeight), PanelStyle.Row);
            plate.anchorMin = new Vector2(0f, 1f);
            plate.anchorMax = new Vector2(1f, 1f);
            plate.sizeDelta = new Vector2(-8f, PlateHeight);
            _shown = Medal.Create(Ui, plate, "Medal", new Vector2(0f, 0.5f), new Vector2(136f, -14f), 178f);
            var left = new Vector2(0f, 1f);
            _name = Ui.Type.Text(plate, "Name", "", TextStyle.Subheading, left, new Vector2(264f, -20f), new Vector2(690f, 56f), TextAlignmentOptions.Left);
            _name.rectTransform.pivot = left;
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 32f;
            _name.fontSizeMax = 44f;
            _name.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Type.Gold(_name, glow: false);
            _what = Ui.Type.Text(plate, "What", "", TextStyle.Caption, left, new Vector2(264f, -80f), new Vector2(690f, 82f), TextAlignmentOptions.TopLeft);
            _what.rectTransform.pivot = left;
            _what.fontSize = 32f;
            _what.lineSpacing = -6f;
            _pays = Ui.Type.Text(plate, "Pays", "", TextStyle.Label, left, new Vector2(264f, -172f), new Vector2(690f, 44f), TextAlignmentOptions.Left);
            _pays.rectTransform.pivot = left;
            _pays.fontSize = UiSpace.MinText;
            _pays.characterSpacing = 1f;
            _pays.textWrappingMode = TextWrappingModes.NoWrap;

            ManorPage.SoftEdges(UiKit.Scroll(Root, "Feats", new Vector4(0, 0, 0, PlateTop + PlateHeight + 10f), out _content));
        }

        public override void Refresh()
        {
            if (Family == null) return;
            var book = Family.Feats;
            int earned = book.Earned.Count;
            int total = FeatCatalog.All.Count;
            _count.text = $"{earned} of {total} feats earned";
            _bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(16f, 760f * earned / Mathf.Max(1, total)), 18f);
            if (earned != _earned)
            {
                _earned = earned;
                HangAll(book);
            }

            Pick(_picked ?? _cells[0].Feat.Id, false);
        }

        /// <summary>Earned first, then the rest, both in catalog order.</summary>
        private void HangAll(FeatBook book)
        {
            foreach (var cell in _cells) Destroy(cell.Rect.gameObject);
            _cells.Clear();
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var feat in FeatCatalog.All)
                {
                    bool has = book.Has(feat.Id);
                    if (has == (pass == 0)) _cells.Add(Hang(feat, has, _cells.Count));
                }
            }

            int rows = (_cells.Count + Columns - 1) / Columns;
            _content.sizeDelta = new Vector2(0, ManorPage.FadeEdge * 2f + rows * CellHeight);
        }

        private Cell Hang(FeatInfo feat, bool has, int index)
        {
            var cell = new Cell { Feat = feat };
            int column = index % Columns, row = index / Columns;
            cell.Rect = UiKit.Rect(_content, feat.Name, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, CellHeight - 12f));
            cell.Rect.anchorMin = new Vector2(column / (float)Columns, 1f);
            cell.Rect.anchorMax = new Vector2((column + 1f) / Columns, 1f);
            cell.Rect.sizeDelta = new Vector2(-12f, CellHeight - 12f);
            cell.Rect.anchoredPosition = new Vector2(0f, -(ManorPage.FadeEdge + (row + 0.5f) * CellHeight));

            cell.Pick = Ui.Chrome.Sprite(cell.Rect, "Pick", UiArt.TrimSmall, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiColors.Gold.WithAlpha(0.75f), true);
            Chrome.Stretch(cell.Pick.rectTransform, -4f);
            cell.Pick.enabled = false;
            var hit = cell.Rect.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = cell.Rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() => Pick(feat.Id, true));

            cell.Medal = Medal.Create(Ui, cell.Rect, "Medal", new Vector2(0.5f, 1f), new Vector2(0f, -(MedalSize * 0.5f + 34f)), MedalSize);
            cell.Medal.Set(CodexShelves.FeatIcon(feat.Id), has ? Medal.MetalOf(feat) : MedalMetal.Iron, Ui.Chrome.Crest);
            cell.Name = Ui.Type.Text(cell.Rect, "Name", feat.Name, TextStyle.BodyStrong, new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(0f, 72f), TextAlignmentOptions.Center);
            cell.Name.rectTransform.anchorMin = new Vector2(0f, 0f);
            cell.Name.rectTransform.anchorMax = new Vector2(1f, 0f);
            cell.Name.rectTransform.sizeDelta = new Vector2(-12f, 72f);
            cell.Name.fontSize = UiSpace.MinText;
            cell.Name.lineSpacing = -16f;
            cell.Name.color = has ? TypeKit.Ivory : TypeKit.Parchment;
            return cell;
        }

        /// <summary>Puts a feat on the plate.</summary>
        public void Pick(FeatId id, bool touched)
        {
            _picked = id;
            foreach (var cell in _cells)
            {
                bool on = cell.Feat.Id == id;
                cell.Pick.enabled = on;
                if (!on) continue;
                bool has = Family.Feats.Has(id);
                _shown.Set(CodexShelves.FeatIcon(id), cell.Medal.Metal, Ui.Chrome.Crest);
                _name.text = cell.Feat.Name;
                _what.text = cell.Feat.Description;
                _what.color = TypeKit.Ivory;
                _pays.text = (has ? "EARNED  ·  " : "") + "+" + cell.Feat.RewardGold + " GOLD";
                _pays.color = has ? UiColors.Gold : TypeKit.Parchment;
            }

            if (!touched) return;
            Ui.Play(UiCue.Click);
            _shown.Turn();
        }

        public override void Shown()
        {
            _content.anchoredPosition = Vector2.zero;
            if (!Motion.Reduced)
            {
                for (int i = 0; i < Mathf.Min(_cells.Count, 12); i++) Motion.Scale(_cells[i].Medal.Rect, 0.6f, 1f, 0.26f, Ease.OutBack, 0.03f + i * 0.025f);
            }

            float width = _bar.rectTransform.sizeDelta.x;
            Motion.Width(_bar.rectTransform, 16f, width, 0.6f, Ease.OutCubic, 0.1f);
            TeachOnce(DiscoveryLesson.Feats, _bar.rectTransform);
        }
    }
}
