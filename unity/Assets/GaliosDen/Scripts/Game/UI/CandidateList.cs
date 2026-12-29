using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// ALL in the "Who goes down?" picker of a crowded house: the whole
    /// living family in compact rows over the card, those who may go down
    /// first, sorted by POWER (the default), POTENTIAL, AGE or CLASS. Each row:
    /// face, name, class, age, Power and Potential, a lock for those who cannot go. A tap
    /// selects the person and closes the list; the card below shows them.
    /// Who may go is the picker's rule, untouched.
    /// </summary>
    public sealed class CandidateList : MonoBehaviour
    {
        /// <summary>One row; its tap area (8 less) is over 44 pt on a 390-wide phone.</summary>
        // 130 units of tap target per row: 44 pt even at 390x664 (132 gave 43).
        public const float RowHeight = 138f;

        /// <summary>Gene marks shown on a row (nobody carries more).</summary>
        private const int MaxGenes = LineageTuning.MaxGenes;

        private UiContext _ui;
        private RectTransform _root;
        private RectTransform _panel;
        private CanvasGroup _group;
        private TextMeshProUGUI _title;
        private RectTransform _content;
        private ScrollRect _scroll;
        private readonly CarvedButton[] _sorts = new CarvedButton[4];
        private readonly List<Row> _rows = new List<Row>();
        private List<Heir> _people = new List<Heir>();
        private IReadOnlyList<Heir> _all;
        private Progression _family;
        private CandidateSort _sort = CandidateSort.Power;
        private Heir _selected;


        private sealed class Row
        {
            public RectTransform Rect;
            public Portrait Face;
            public Image Back;
            public Image Edge;
            public Image Lock;
            public Image Arrow;
            public readonly Image[] Genes = new Image[MaxGenes];
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Line;
            public TextMeshProUGUI Power;
            public TextMeshProUGUI Potential;
            public Heir Person;
        }

        /// <summary>The person tapped.</summary>
        public event Action<Heir> Picked;

        public bool Open => SheetMotion.Up(_root);

        /// <summary>The people listed, in the order shown (tests).</summary>
        public IReadOnlyList<Heir> People => _people;

        public CandidateSort SortedBy => _sort;

        /// <summary>The panel (layout tests).</summary>
        public RectTransform Panel => _panel;

        /// <summary>A row's rect, or null (layout tests).</summary>
        public RectTransform RowOf(Heir person)
        {
            foreach (var row in _rows)
            {
                if (row.Person == person && row.Rect.gameObject.activeSelf) return row.Rect;
            }

            return null;
        }

        public static CandidateList Create(UiContext ui, RectTransform parent)
        {
            var root = UiKit.Stretch(parent, "CandidateList");
            var list = root.gameObject.AddComponent<CandidateList>();
            list._ui = ui;
            list._root = root;
            list.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => list.Open, () => list.Close());
            return list;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _panel = _ui.Chrome.Panel(_root, "Panel", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1032, 1000));
            var block = _panel.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);
            _title = _ui.Type.Text(_panel, "Title", "", TextStyle.Label, new Vector2(0, 1), new Vector2(UiSpace.L, -70), new Vector2(800, 48), TextAlignmentOptions.Left);
            _title.rectTransform.pivot = new Vector2(0, 0.5f);
            _title.fontSize = 36;
            _title.color = UiColors.Gold;
            _title.characterSpacing = 4f;
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.overflowMode = TextOverflowModes.Ellipsis;
            _ui.Chrome.Button(_panel, "Close", null, new Vector2(1, 1), new Vector2(-74, -70), new Vector2(124, 124), ButtonKind.Quiet, Close, IconId.Close);
            for (int i = 0; i < _sorts.Length; i++)
            {
                var sort = (CandidateSort)i;
                _sorts[i] = _ui.Chrome.Button(_panel, "Sort" + sort, HeirChoice.SortWord(sort), top, new Vector2((i - 1.5f) * 243, -198), new Vector2(233, 124), ButtonKind.Secondary, () =>
                {
                    _ui.Play(UiCue.Tab);
                    Sort(sort);
                });
            }

            var list = UiKit.Stretch(_panel, "List");
            list.offsetMin = new Vector2(24, 24);
            list.offsetMax = new Vector2(-24, -270);
            _scroll = UiKit.Scroll(list, "People", Vector4.zero, out _content);
            HeirCard.SoftEnds(_scroll);
        }

        /// <summary>Lists <paramref name="people"/> over <paramref name="cover"/> (the picker's card); <paramref name="selected"/> is marked.</summary>
        public void Show(Progression family, IReadOnlyList<Heir> people, RectTransform cover, Heir selected = null)
        {
            _selected = selected;
            _family = family;
            _all = people;
            if (cover != null)
            {
                _panel.anchorMin = cover.anchorMin;
                _panel.anchorMax = cover.anchorMax;
                _panel.pivot = cover.pivot;
                _panel.sizeDelta = cover.sizeDelta;
                _panel.anchoredPosition = cover.anchoredPosition;
            }

            int ready = family.Candidates.Count;
            _title.text = ready == 1 ? "1 can go down" : ready + " can go down";
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Fill();
            SheetMotion.Arrive(_root, _group, _panel);
        }

        public void Close()
        {
            if (!Open) return;
            SheetMotion.Leave(_root, _group, _panel);
        }

        public void Sort(CandidateSort sort)
        {
            _sort = sort;
            if (Open) Fill();
        }

        /// <summary>Picks a person as a tap on their row would (tests).</summary>
        public void Pick(Heir person)
        {
            if (person == null) return;
            Close();
            Picked?.Invoke(person);
        }

        public IEnumerable<string> Measures(float pt)
        {
            yield return $"listRows={_people.Count}";
            yield return $"listRow={RowHeight * pt:0}pt";
            yield return $"listHeight={_people.Count * RowHeight * pt:0}pt";
            var view = (RectTransform)_scroll.transform;
            yield return $"listView={view.rect.height * pt:0}pt";
        }

        private void Fill()
        {
            for (int i = 0; i < _sorts.Length; i++) _sorts[i].SetSelected(i == (int)_sort);
            _people = HeirChoice.Sorted(_family, _all, _sort, false);
            var bloodline = _family.Bloodline;
            while (_rows.Count < _people.Count) _rows.Add(MakeRow(_rows.Count));
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                bool on = i < _people.Count;
                row.Rect.gameObject.SetActive(on);
                if (!on)
                {
                    row.Person = null;
                    continue;
                }

                var person = _people[i];
                row.Person = person;
                row.Rect.anchoredPosition = new Vector2(0, -i * RowHeight);
                bool free = _family.CheckSend(person) == SendCheck.Ok;
                Lexicon.Paint(row.Face, person);
                row.Face.SetGlow(HeroLooks.Crest(person.Look), free ? 0.18f : 0f);
                row.Face.SetDim(free ? 1f : 0.5f);
                row.Face.SetBadge(free);
                row.Lock.gameObject.SetActive(!free);
                bool picked = person == _selected;
                row.Back.color = picked ? UiColors.ObsidianTop : UiColors.ObsidianRow.WithAlpha(0.6f);
                row.Edge.enabled = picked;
                row.Name.text = person.Name;
                _ui.Type.Solid(row.Name, free ? TypeKit.Ivory : TypeKit.Parchment);
                row.Line.text = Words(bloodline, person);
                row.Line.color = free ? TypeKit.Parchment : TypeKit.Faint;
                // Power and Potential, in the colours of the card; the one the list is sorted by stands out.
                bool scored = person.IsBlood;
                bool ahead = _sort == CandidateSort.Potential;
                row.Power.text = scored ? PersonScore.Power(bloodline, person).ToString() : string.Empty;
                row.Potential.text = scored ? PersonScore.Potential(bloodline, person).ToString() : string.Empty;
                row.Arrow.enabled = scored;
                row.Power.color = UiColors.Gold.WithAlpha((ahead ? 0.65f : 1f) * (free ? 1f : 0.7f));
                row.Potential.color = UiColors.Magic.WithAlpha((ahead ? 1f : 0.75f) * (free ? 1f : 0.7f));
                // Alone on their side of the row the numbers stand in the middle, over the gene marks they move up.
                int genes = Mathf.Min(MaxGenes, person.Genes.Count);
                float up = genes > 0 ? 22 : 0;
                row.Power.rectTransform.anchoredPosition = new Vector2(-122, up);
                row.Arrow.rectTransform.anchoredPosition = new Vector2(-98, up);
                row.Potential.rectTransform.anchoredPosition = new Vector2(-30, up);
                for (int g = 0; g < MaxGenes; g++)
                {
                    row.Genes[g].enabled = g < genes;
                    if (g >= genes) continue;
                    var kind = GeneCatalog.Get(person.Genes[genes - 1 - g]).Kind;
                    row.Genes[g].sprite = UiArt.Icon(Lexicon.KindIcon(kind));
                    row.Genes[g].color = Lexicon.KindColor(kind).WithAlpha(free ? 1f : 0.55f);
                    row.Genes[g].rectTransform.anchoredPosition = new Vector2(-48 - g * 44, scored ? -24 : 0);
                }
            }

            _content.sizeDelta = new Vector2(0, _people.Count * RowHeight + 10f);
            _content.anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;
        }

        /// <summary>"Knight · 24", "married in", "12, too young".</summary>
        private static string Words(Bloodline bloodline, Heir person)
        {
            int age = bloodline.AgeOf(person);
            if (!person.IsBlood) return "married in";
            if (bloodline.CheckSend(person) == SendCheck.TooYoung) return age == 0 ? "newborn" : $"{age}, too young";
            string note = HeirChoice.Note(bloodline, person);
            return person.ClassInfo.Name + "  ·  " + age + (note != null ? "  ·  " + note : string.Empty);
        }

        private Row MakeRow(int index)
        {
            var rt = UiKit.Rect(_content, "Row" + index, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(10, RowHeight - 8f), new Vector2(0.5f, 1f));
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.sizeDelta = new Vector2(0, RowHeight - 8f);
            var back = _ui.Chrome.Sprite(rt, "Back", UiArt.Pill, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, RowHeight - 14f), UiColors.ObsidianRow.WithAlpha(0.6f), true);
            back.raycastTarget = true;
            var edge = _ui.Chrome.Sprite(rt, "Edge", UiArt.TrimPill, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, RowHeight - 14f), UiColors.Gold.WithAlpha(0.9f), true);
            edge.enabled = false;
            var row = new Row { Rect = rt, Back = back, Edge = edge };
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = back;
            button.onClick.AddListener(() =>
            {
                _ui.Play(UiCue.Click);
                Pick(row.Person);
            });
            var left = new Vector2(0f, 0.5f);
            row.Face = _ui.Chrome.Portrait(rt, "Portrait", left, new Vector2(70, 0), 90);
            foreach (var graphic in row.Face.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
            // The lock stands where the others wear their class.
            row.Lock = _ui.Chrome.Sprite(rt, "Lock", UiArt.Disc, left, new Vector2(102, -32), new Vector2(42, 42), UiColors.ObsidianBottom);
            var middle = new Vector2(0.5f, 0.5f);
            _ui.Chrome.Sprite(row.Lock.rectTransform, "Ring", UiArt.Ring, middle, Vector2.zero, new Vector2(42, 42), TypeKit.Parchment);
            _ui.Chrome.Sprite(row.Lock.rectTransform, "Icon", UiArt.Icon(IconId.Lock), middle, Vector2.zero, new Vector2(26, 26), TypeKit.Ivory);
            for (int g = 0; g < MaxGenes; g++)
            {
                row.Genes[g] = _ui.Chrome.Sprite(rt, "Gene" + g, UiArt.Icon(IconId.Gift), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(34, 34), Color.white);
            }

            row.Name = _ui.Type.Text(rt, "Name", "", TextStyle.BodyStrong, left, new Vector2(140, 21), new Vector2(560, 46), TextAlignmentOptions.Left);
            row.Name.rectTransform.pivot = new Vector2(0, 0.5f);
            row.Name.fontSize = 34;
            row.Name.textWrappingMode = TextWrappingModes.NoWrap;
            row.Name.overflowMode = TextOverflowModes.Ellipsis;
            row.Name.raycastTarget = false;
            row.Line = _ui.Type.Text(rt, "Line", "", TextStyle.Caption, left, new Vector2(140, -23), new Vector2(560, 40), TextAlignmentOptions.Left);
            row.Line.rectTransform.pivot = new Vector2(0, 0.5f);
            row.Line.fontSize = UiSpace.MinText;
            row.Line.textWrappingMode = TextWrappingModes.NoWrap;
            row.Line.overflowMode = TextOverflowModes.Ellipsis;
            row.Line.raycastTarget = false;
            row.Power = Number(rt, "Power");
            row.Potential = Number(rt, "Potential");
            row.Arrow = _ui.Chrome.Sprite(rt, "Arrow", UiArt.Icon(IconId.ChevronRight), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(26, 26), TypeKit.Parchment);
            row.Arrow.raycastTarget = false;
            return row;
        }

        private TextMeshProUGUI Number(RectTransform row, string name)
        {
            var number = _ui.Type.Text(row, name, "", TextStyle.BodyStrong, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(70, 48), TextAlignmentOptions.Right);
            number.rectTransform.pivot = new Vector2(1, 0.5f);
            number.fontSize = 38;
            number.textWrappingMode = TextWrappingModes.NoWrap;
            number.raycastTarget = false;
            return number;
        }
    }
}
