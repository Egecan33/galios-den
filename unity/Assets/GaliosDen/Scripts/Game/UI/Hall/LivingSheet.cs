using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// FIND on the family tree: everyone alive in one short list, the eldest
    /// of the blood first, each spouse (quieter) under their partner. A tap
    /// on a row closes the list and takes the tree to that person, so anyone
    /// alive is two taps away however big the house.
    /// </summary>
    public sealed class LivingSheet : MonoBehaviour
    {
        private const float Width = 1000f;
        private const float Height = 1400f;
        // 136 units of tap target per row: 45 pt even at 390x664, where the sheet shrinks to fit (a unit is about 0.333 pt).
        private const float RowHeight = 144f;

        /// <summary>Room over the first row and under the last, clear of the list's soft edges.</summary>
        private const float SoftPad = 26f;

        /// <summary>Second-rank words (who married in): quieter than parchment, still easy to read.</summary>
        private static readonly Color Quiet = Palette.Hex(0xB0A48F);

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private TextMeshProUGUI _title;
        private RectTransform _content;
        private ScrollRect _scroll;
        private readonly List<Row> _rows = new List<Row>();
        private readonly List<Heir> _people = new List<Heir>();
        private Action<Heir> _picked;

        private sealed class Row
        {
            public RectTransform Rect;
            public Portrait Face;
            public Medallion Mark;
            public Image Back;
            public Image Trim;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Line;
            public Heir Person;
        }

        public bool Open => _root.gameObject.activeSelf;

        /// <summary>The people listed, in order (tests).</summary>
        public IReadOnlyList<Heir> People => _people;

        /// <summary>A row's rect (layout tests), or null.</summary>
        public RectTransform RowOf(Heir person)
        {
            foreach (var row in _rows)
            {
                if (row.Person == person && row.Rect.gameObject.activeSelf) return row.Rect;
            }

            return null;
        }

        public RectTransform Card => _card;

        public static LivingSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "LivingSheet");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<LivingSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, () => sheet.Close());
            return sheet;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.7f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(Width, Height));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);
            _title = _ui.Type.Text(_card, "Title", "", TextStyle.Heading, top, new Vector2(0, -74), new Vector2(700, 70));
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 34;
            _title.fontSizeMax = 52;
            _ui.Type.Gold(_title, glow: false);
            _ui.Chrome.Button(_card, "Close", null, new Vector2(1, 1), new Vector2(-UiSpace.S - UiSpace.Row * 0.5f, -UiSpace.S - UiSpace.Row * 0.5f), new Vector2(UiSpace.Row, UiSpace.Row), ButtonKind.Quiet, Close, IconId.Close);
            _ui.Chrome.Divider(_card, top, new Vector2(0, -136), 820f, 0.5f);
            var list = UiKit.Stretch(_card, "List");
            list.offsetMin = new Vector2(UiSpace.L, UiSpace.M);
            list.offsetMax = new Vector2(-UiSpace.L, -146);
            _scroll = UiKit.Scroll(list, "People", Vector4.zero, out _content);
            // Rows fade out at both ends of a long list instead of being cut.
            _scroll.viewport.GetComponent<RectMask2D>().softness = new Vector2Int(0, 48);
        }

        /// <summary>Lists <paramref name="people"/>; <paramref name="picked"/> gets the one tapped.</summary>
        public void Show(Bloodline bloodline, IReadOnlyList<Heir> people, Action<Heir> picked)
        {
            _picked = picked;
            _people.Clear();
            _people.AddRange(people);
            _title.text = $"{people.Count} living";
            while (_rows.Count < people.Count) _rows.Add(MakeRow(_rows.Count));
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                bool on = i < people.Count;
                row.Rect.gameObject.SetActive(on);
                if (!on)
                {
                    row.Person = null;
                    continue;
                }

                var person = people[i];
                row.Person = person;
                bool marriedIn = !person.IsBlood;
                row.Rect.anchoredPosition = new Vector2(0, -SoftPad - i * RowHeight);
                Lexicon.Paint(row.Face, person);
                var mark = FamilyPage.MarkOf(person, marriedIn, bloodline);
                bool heir = mark == TreeMark.Heir;
                row.Face.SetGlow(heir ? UiColors.Gold : HeroLooks.Crest(person.Look), heir ? 0.7f : 0.14f);
                row.Face.SetDim(marriedIn ? 0.8f : 1f);
                row.Face.SetBadge(!marriedIn);
                row.Face.transform.localScale = Vector3.one * (marriedIn ? 0.8f : 1f);
                var (icon, ink) = FamilyPage.MarkLook(mark);
                row.Mark.Set(icon, Palette.Hex(0x1A1422), ink);
                row.Name.text = person.Name;
                if (heir) _ui.Type.Gold(row.Name, glow: false);
                else _ui.Type.Solid(row.Name, marriedIn ? TypeKit.Parchment : TypeKit.Ivory);
                row.Name.rectTransform.anchoredPosition = new Vector2(marriedIn ? 196 : 164, 22);
                row.Line.text = FamilyPage.LineOf(person, marriedIn, bloodline);
                row.Line.color = heir ? UiColors.Gold : marriedIn ? Quiet : TypeKit.Parchment;
                // The heir's row is framed, as their place in the tree is.
                row.Back.color = heir ? Palette.Hex(0x4A3A22).WithAlpha(0.7f) : Palette.Hex(0x1A1422).WithAlpha(0.75f);
                row.Trim.color = UiColors.Gold.WithAlpha(heir ? 0.85f : 0.18f);
                row.Line.rectTransform.anchoredPosition = new Vector2(marriedIn ? 196 : 164, -24);
                ((RectTransform)row.Face.transform).anchoredPosition = new Vector2(marriedIn ? 106 : 76, 0);
            }

            _content.sizeDelta = new Vector2(0, people.Count * RowHeight + SoftPad * 2f);
            _content.anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Motion.Fade(_group, 0f, 1f, 0.2f);
            Motion.Scale(_card, 0.94f, 1f, 0.28f, Ease.OutBack);
        }

        public void Close()
        {
            if (!Open) return;
            _root.gameObject.SetActive(false);
        }

        /// <summary>Picks a person as a tap on their row would (tests).</summary>
        public void Pick(Heir person)
        {
            if (!Open || person == null) return;
            _ui.Play(UiCue.Click);
            Close();
            _picked?.Invoke(person);
        }

        private Row MakeRow(int index)
        {
            var rt = UiKit.Rect(_content, "Row" + index, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(Width - 60f, RowHeight - 8f), new Vector2(0.5f, 1f));
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.sizeDelta = new Vector2(0, RowHeight - 8f);
            var back = _ui.Chrome.Sprite(rt, "Back", UiArt.FillSmall, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Palette.Hex(0x1A1422), true);
            Chrome.Stretch(back.rectTransform, 0f);
            var trim = _ui.Chrome.Sprite(rt, "Trim", UiArt.TrimSmall, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiColors.Gold.WithAlpha(0.18f), true);
            Chrome.Stretch(trim.rectTransform, 4f);
            trim.raycastTarget = false;
            back.raycastTarget = true;
            var row = new Row { Rect = rt, Back = back, Trim = trim };
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = back;
            button.onClick.AddListener(() => Pick(row.Person));
            var left = new Vector2(0f, 0.5f);
            var inner = UiKit.Rect(rt, "Inner", left, Vector2.zero, new Vector2(10, RowHeight - 8f), new Vector2(0, 0.5f));
            row.Face = _ui.Chrome.Portrait(inner, "Portrait", left, new Vector2(76, 0), 100);
            row.Name = _ui.Type.Text(inner, "Name", "", TextStyle.Subheading, left, new Vector2(164, 22), new Vector2(600, 60), TextAlignmentOptions.Left);
            row.Name.rectTransform.pivot = new Vector2(0, 0.5f);
            row.Name.fontSize = 38;
            row.Name.textWrappingMode = TextWrappingModes.NoWrap;
            row.Name.overflowMode = TextOverflowModes.Ellipsis;
            row.Name.raycastTarget = false;
            row.Line = _ui.Type.Text(inner, "Line", "", TextStyle.Caption, left, new Vector2(164, -24), new Vector2(600, 40), TextAlignmentOptions.Left);
            row.Line.rectTransform.pivot = new Vector2(0, 0.5f);
            row.Line.fontSize = UiSpace.MinText;
            row.Line.textWrappingMode = TextWrappingModes.NoWrap;
            row.Line.overflowMode = TextOverflowModes.Ellipsis;
            row.Line.raycastTarget = false;
            row.Mark = _ui.Chrome.Medallion(rt, "Mark", new Vector2(1f, 0.5f), new Vector2(-64, 0), 60, IconId.Crown, Palette.Hex(0x1A1422), UiColors.Gold);
            foreach (var graphic in row.Mark.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
            foreach (var graphic in row.Face.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
            return row;
        }
    }
}
