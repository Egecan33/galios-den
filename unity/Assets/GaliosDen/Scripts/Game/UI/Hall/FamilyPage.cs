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
    /// The family tree: one row per generation, the founder at the top and
    /// the newest at the bottom. The chosen line runs down a gold spine;
    /// siblings who stayed home sit beside it as small faces. Rows are pooled
    /// so a hundred generations scroll as smoothly as three.
    /// </summary>
    public sealed class FamilyPage : HallPage
    {
        private const float RowHeight = 292f;
        private const float TopPad = 64f;
        private const float SpineX = 168f;

        private struct RowData
        {
            public Heir Heir;
            public List<Heir> Siblings;
            public bool Awaiting;
            public int Waiting;
        }

        private ScrollRect _scroll;
        private RectTransform _content;
        private RectTransform _viewport;
        private Image _spine;
        private Image _spineTail;
        private TextMeshProUGUI _summary;
        private readonly List<TreeRow> _pool = new List<TreeRow>();
        private readonly List<RowData> _rows = new List<RowData>();
        private readonly List<List<Heir>> _siblingLists = new List<List<Heir>>();
        private HeirCard _card;
        private int _first = -1;
        private bool _built;

        public int RowCount => _rows.Count;

        protected override void Build()
        {
            _summary = Ui.Type.Text(Root, "Summary", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(940, 40));
            _summary.color = TypeKit.Parchment;
            _summary.fontSize = 27;
            _summary.enableWordWrapping = false;

            _scroll = UiKit.Scroll(Root, "Tree", new Vector4(0, 0, 0, 50), out _content);
            _viewport = (RectTransform)_scroll.transform;
            _scroll.onValueChanged.AddListener(OnScrolled);

            _spine = Ui.Chrome.Sprite(_content, "Spine", UiArt.Pill, new Vector2(0, 1), new Vector2(SpineX, 0), new Vector2(6, 10), UiColors.Gold.WithAlpha(0.55f), true);
            _spine.rectTransform.pivot = new Vector2(0.5f, 1f);
            _spine.pixelsPerUnitMultiplier = 10f;
            _spineTail = Ui.Chrome.Sprite(_content, "SpineTail", UiArt.Pill, new Vector2(0, 1), new Vector2(SpineX, 0), new Vector2(4, 10), UiColors.Gold.WithAlpha(0.22f), true);
            _spineTail.rectTransform.pivot = new Vector2(0.5f, 1f);
            _spineTail.pixelsPerUnitMultiplier = 10f;

            _card = HeirCard.Create(Ui);
            _built = true;
        }

        public override void Refresh()
        {
            if (Family == null || !_built) return;
            Collect();
            var bloodline = Family.Bloodline;
            int fell = 0, escaped = 0;
            foreach (var heir in bloodline.All)
            {
                if (heir.Fate == HeirFate.Fell) fell++;
                else if (heir.Fate == HeirFate.Escaped) escaped++;
            }

            _summary.text = $"{bloodline.All.Count} heirs over {bloodline.Generation} generations  ·  {fell} fell  ·  {escaped} escaped";

            float height = TopPad + _rows.Count * RowHeight + 40f;
            _content.sizeDelta = new Vector2(0, height);
            int line = _rows.Count - (_rows.Count > 0 && _rows[_rows.Count - 1].Awaiting ? 1 : 0);
            float spineTop = TopPad + RowHeight * 0.5f;
            float spineLength = Mathf.Max(0, (line - 1) * RowHeight);
            _spine.rectTransform.anchoredPosition = new Vector2(SpineX, -spineTop);
            _spine.rectTransform.sizeDelta = new Vector2(6, Mathf.Max(1, spineLength));
            _spine.enabled = spineLength > 0;
            bool awaiting = line < _rows.Count;
            _spineTail.enabled = awaiting;
            _spineTail.rectTransform.anchoredPosition = new Vector2(SpineX, -(spineTop + spineLength));
            _spineTail.rectTransform.sizeDelta = new Vector2(4, RowHeight);

            EnsurePool();
            _first = -1;
            for (int i = 0; i < _pool.Count; i++) _pool[i].Index = -1;
            Layout(true);
        }

        private void Collect()
        {
            _rows.Clear();
            var bloodline = Family.Bloodline;
            var line = bloodline.MainLine();
            for (int i = 0; i < line.Count; i++)
            {
                if (_siblingLists.Count <= i) _siblingLists.Add(new List<Heir>(4));
                var siblings = _siblingLists[i];
                siblings.Clear();
                var heir = line[i];
                if (heir.HasParent)
                {
                    foreach (var child in bloodline.Children(heir.ParentId))
                    {
                        if (child != heir) siblings.Add(child);
                    }
                }

                _rows.Add(new RowData { Heir = heir, Siblings = siblings });
            }

            if (Family.NeedsHeir)
            {
                int waiting = bloodline.PendingOffer.Count > 0 ? bloodline.PendingOffer.Count : Family.Manor.ChildrenPerGeneration;
                _rows.Add(new RowData { Heir = bloodline.Current, Awaiting = true, Waiting = waiting });
            }
        }

        private void EnsurePool()
        {
            float viewport = Mathf.Max(800f, _viewport.rect.height);
            int needed = Mathf.CeilToInt(viewport / RowHeight) + 2;
            while (_pool.Count < needed)
            {
                var row = TreeRow.Create(Ui, _content, RowHeight, SpineX, OpenCard);
                _pool.Add(row);
            }
        }

        private void OnScrolled(Vector2 _) => Layout(false);

        private void Layout(bool force)
        {
            if (_pool.Count == 0) return;
            float top = _content.anchoredPosition.y - TopPad;
            int first = Mathf.Clamp(Mathf.FloorToInt(top / RowHeight), 0, Mathf.Max(0, _rows.Count - 1));
            if (!force && first == _first) return;
            _first = first;
            int count = _pool.Count;
            for (int index = first; index < first + count; index++)
            {
                var row = _pool[index % count];
                if (index >= _rows.Count)
                {
                    row.Hide();
                    continue;
                }

                if (row.Index == index && !force) continue;
                var data = _rows[index];
                bool newest = index == _rows.Count - 1 || (index == _rows.Count - 2 && _rows[_rows.Count - 1].Awaiting);
                float y = -(TopPad + index * RowHeight);
                if (data.Awaiting) row.BindAwaiting(index, y, data.Heir, data.Waiting);
                else row.Bind(index, y, data.Heir, data.Siblings, newest, Family.Bloodline);
            }
        }

        public override void Shown()
        {
            ScrollToNewest(false);
            int count = _pool.Count;
            for (int i = 0; i < count; i++)
            {
                var row = _pool[i];
                if (row.Index < 0) continue;
                int order = row.Index - _first;
                row.Enter(0.04f + order * 0.05f);
            }
        }

        private void ScrollToNewest(bool animate)
        {
            float max = Mathf.Max(0f, _content.sizeDelta.y - _viewport.rect.height);
            _scroll.velocity = Vector2.zero;
            if (animate)
            {
                Motion.Move(_content, _content.anchoredPosition, new Vector2(0, max), 0.6f, Ease.OutCubic);
            }
            else
            {
                _content.anchoredPosition = new Vector2(0, max);
            }

            Layout(true);
        }

        /// <summary>The lineage moment: the newest fate writes itself and the waiting children pop in.</summary>
        public void Celebrate()
        {
            ScrollToNewest(false);
            int last = _rows.Count - 1;
            foreach (var row in _pool)
            {
                if (row.Index == last && _rows[last].Awaiting) row.PopWaiting(0.9f);
                else if (row.Index == last || (row.Index == last - 1 && _rows[last].Awaiting)) row.WriteFate(0.25f);
            }
        }

        /// <summary>Opens the story card of the heir in a given row (tests and the Descend card).</summary>
        public void OpenCard(Heir heir)
        {
            if (heir == null || Family == null) return;
            _card.Show(heir, Family.Bloodline);
        }

        public bool CardOpen => _card != null && _card.Open;

        public void CloseCard() => _card.Close();

        // ---------- A pooled generation row ----------

        private sealed class TreeRow : MonoBehaviour
        {
            private const int MaxChips = 3;
            private const int MaxSiblings = 4;

            private UiContext _ui;
            private RectTransform _rt;
            private CanvasGroup _group;
            private RectTransform _plate;
            private TextMeshProUGUI _gen;
            private Portrait _portrait;
            private Medallion _fateMark;
            private Medallion _waiting;
            private TextMeshProUGUI _name;
            private TextMeshProUGUI _class;
            private TextMeshProUGUI _fate;
            private TextMeshProUGUI _siblingLabel;
            private readonly RectTransform[] _chips = new RectTransform[MaxChips];
            private readonly Portrait[] _siblings = new Portrait[MaxSiblings];
            private readonly Button[] _siblingButtons = new Button[MaxSiblings];
            private readonly Heir[] _siblingHeirs = new Heir[MaxSiblings];
            private readonly Medallion[] _children = new Medallion[5];
            private Heir _heir;
            private Action<Heir> _open;
            private float _textX;
            private float _textWidth;

            public int Index { get; set; } = -1;

            public static TreeRow Create(UiContext ui, RectTransform content, float height, float spineX, Action<Heir> open)
            {
                var rt = UiKit.Rect(content, "Row", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, height), new Vector2(0.5f, 1f));
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.sizeDelta = new Vector2(0, height);
                var row = rt.gameObject.AddComponent<TreeRow>();
                row._ui = ui;
                row._rt = rt;
                row._open = open;
                row.Build(height, spineX);
                rt.gameObject.SetActive(false);
                return row;
            }

            private void Build(float height, float spineX)
            {
                _group = gameObject.AddComponent<CanvasGroup>();
                var hit = gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var tap = gameObject.AddComponent<Button>();
                tap.transition = Selectable.Transition.None;
                tap.targetGraphic = hit;
                tap.onClick.AddListener(() =>
                {
                    if (_heir == null || _waiting.gameObject.activeSelf) return;
                    _ui.Play(UiCue.Click);
                    Motion.Punch((RectTransform)_portrait.transform, 0.08f, 0.2f);
                    _open?.Invoke(_heir);
                });

                _plate = _ui.Chrome.Panel(_rt, "Plate", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, PanelStyle.Row);
                _plate.anchorMin = Vector2.zero;
                _plate.anchorMax = Vector2.one;
                _plate.offsetMin = new Vector2(4, 10);
                _plate.offsetMax = new Vector2(-4, -10);

                var left = new Vector2(0, 1);
                _gen = _ui.Type.Text(_rt, "Gen", "I", TextStyle.Subheading, left, new Vector2(48, -height * 0.5f), new Vector2(90, 60));
                _gen.fontSize = 36;
                _gen.color = UiColors.Gold.WithAlpha(0.8f);
                _gen.enableWordWrapping = false;
                _gen.enableAutoSizing = true;
                _gen.fontSizeMin = 20;
                _gen.fontSizeMax = 36;

                _portrait = _ui.Chrome.Portrait(_rt, "Portrait", left, new Vector2(spineX, -height * 0.5f), 150);
                _waiting = _ui.Chrome.Medallion(_rt, "Waiting", left, new Vector2(spineX, -height * 0.5f), 130, IconId.Nursery, Palette.Hex(0x2C2337), UiColors.Gold);
                _fateMark = _ui.Chrome.Medallion(_rt, "Fate", left, new Vector2(spineX - 52, -height * 0.5f - 52), 56, IconId.Skull, Palette.Hex(0x1A1422), UiColors.Danger);

                _textX = spineX + 100f;
                _textWidth = 960f - _textX;
                _name = _ui.Type.Text(_rt, "Name", "", TextStyle.Subheading, left, new Vector2(_textX, -30), new Vector2(_textWidth, 52), TextAlignmentOptions.Left);
                _name.rectTransform.pivot = new Vector2(0, 1);
                _name.fontSize = 40;
                _name.enableWordWrapping = false;
                _name.enableAutoSizing = true;
                _name.fontSizeMin = 28;
                _name.fontSizeMax = 40;

                _class = _ui.Type.Text(_rt, "Class", "", TextStyle.Caption, left, new Vector2(_textX, -84), new Vector2(_textWidth, 34), TextAlignmentOptions.Left);
                _class.rectTransform.pivot = new Vector2(0, 1);
                _class.fontSize = 26;
                _class.color = TypeKit.Parchment;
                _class.enableWordWrapping = false;
                _class.overflowMode = TextOverflowModes.Ellipsis;

                for (int i = 0; i < MaxChips; i++)
                {
                    _chips[i] = _ui.Chrome.Chip(_rt, "Chip", "Gene", IconId.Gift, UiColors.Gift, left, new Vector2(_textX, -146), 42f);
                    _chips[i].pivot = new Vector2(0, 0.5f);
                }

                _fate = _ui.Type.Text(_rt, "Fate", "", TextStyle.LoreItalic, left, new Vector2(_textX, -176), new Vector2(_textWidth, 70), TextAlignmentOptions.TopLeft);
                _fate.rectTransform.pivot = new Vector2(0, 1);
                _fate.fontSize = 30;
                _fate.lineSpacing = -8f;

                _siblingLabel = _ui.Type.Text(_rt, "Siblings", "STAYED HOME", TextStyle.Label, left, new Vector2(_textX, -252), new Vector2(220, 30), TextAlignmentOptions.Left);
                _siblingLabel.rectTransform.pivot = new Vector2(0, 0.5f);
                _siblingLabel.fontSize = 20;
                _siblingLabel.color = TypeKit.Faint;
                for (int i = 0; i < MaxSiblings; i++)
                {
                    _siblings[i] = _ui.Chrome.Portrait(_rt, "Sibling", left, new Vector2(_textX + 230 + i * 66, -252), 58);
                    _siblings[i].SetBadge(false);
                    var srt = (RectTransform)_siblings[i].transform;
                    var shit = srt.gameObject.AddComponent<Image>();
                    shit.color = new Color(0, 0, 0, 0);
                    _siblingButtons[i] = srt.gameObject.AddComponent<Button>();
                    _siblingButtons[i].transition = Selectable.Transition.None;
                    _siblingButtons[i].targetGraphic = shit;
                    int slot = i;
                    _siblingButtons[i].onClick.AddListener(() =>
                    {
                        if (_siblingHeirs[slot] == null) return;
                        _ui.Play(UiCue.Click);
                        _open?.Invoke(_siblingHeirs[slot]);
                    });
                }

                for (int i = 0; i < _children.Length; i++)
                {
                    _children[i] = _ui.Chrome.Medallion(_rt, "Child", left, new Vector2(_textX + 40 + i * 92, -196), 78, IconId.Plus, Palette.Hex(0x2C2337), UiColors.Gold);
                }
            }

            public void Hide()
            {
                Index = -1;
                if (gameObject.activeSelf) gameObject.SetActive(false);
            }

            public void Bind(int index, float y, Heir heir, List<Heir> siblings, bool newest, Bloodline bloodline)
            {
                Index = index;
                _heir = heir;
                gameObject.SetActive(true);
                _rt.anchoredPosition = new Vector2(0, y);
                _group.alpha = 1f;
                _rt.localScale = Vector3.one;

                bool current = heir == bloodline.Current;
                bool alive = heir.Fate == HeirFate.Alive;
                _plate.gameObject.SetActive(newest);
                _gen.text = Lexicon.Roman(heir.Generation);

                _waiting.gameObject.SetActive(false);
                _portrait.gameObject.SetActive(true);
                Lexicon.Paint(_portrait, heir);
                _portrait.SetGlow(HeroLooks.Crest(heir.Look), current && alive ? 0.55f : newest ? 0.3f : 0f);
                _portrait.SetDim(heir.Fate == HeirFate.Fell && heir.IsLaidToRest ? 0.8f : 1f);

                bool marked = heir.Fate != HeirFate.Alive || bloodline.SagaEndedById == heir.Id;
                _fateMark.gameObject.SetActive(marked);
                if (marked)
                {
                    var icon = bloodline.SagaEndedById == heir.Id ? IconId.Crown : Lexicon.FateIcon(heir);
                    _fateMark.Set(icon, Palette.Hex(0x1A1422), bloodline.SagaEndedById == heir.Id ? UiColors.Gold : Lexicon.FateColor(heir));
                }

                _name.text = heir.Title;
                if (current && alive) _ui.Type.Gold(_name, glow: false);
                else _ui.Type.Solid(_name, TypeKit.Ivory);

                string role = heir.HasParent ? heir.ClassInfo.Name : heir.ClassInfo.Name + "  ·  Founder";
                if (bloodline.SagaEndedById == heir.Id) role += "  ·  Ended the saga";
                else if (current && alive) role += "  ·  " + heir.ClassInfo.AbilityName;
                _class.text = role;

                float x = _textX;
                var genes = heir.Genes;
                int shown = 0;
                for (int i = 0; i < MaxChips; i++)
                {
                    var chip = _chips[i];
                    if (i >= genes.Count)
                    {
                        chip.gameObject.SetActive(false);
                        continue;
                    }

                    var gene = GeneCatalog.Get(genes[i]);
                    _ui.Chrome.SetChip(chip, gene.Name, Lexicon.KindIcon(gene.Kind), Lexicon.KindColor(gene.Kind));
                    if (x + chip.sizeDelta.x > 960f && shown > 0)
                    {
                        chip.gameObject.SetActive(false);
                        continue;
                    }

                    chip.gameObject.SetActive(true);
                    chip.anchoredPosition = new Vector2(x, -146);
                    x += chip.sizeDelta.x + 10f;
                    shown++;
                }

                if (genes.Count == 0)
                {
                    var chip = _chips[0];
                    _ui.Chrome.SetChip(chip, "No genes", IconId.Star, TypeKit.Parchment);
                    chip.gameObject.SetActive(true);
                    chip.anchoredPosition = new Vector2(_textX, -146);
                }

                _fate.text = Lexicon.FateLine(heir, current);
                _fate.rectTransform.anchoredPosition = new Vector2(_textX, -176);
                _fate.color = heir.Fate == HeirFate.Alive ? TypeKit.Parchment : Lexicon.FateColor(heir);

                int count = Mathf.Min(MaxSiblings, siblings.Count);
                _siblingLabel.gameObject.SetActive(count > 0);
                for (int i = 0; i < MaxSiblings; i++)
                {
                    bool on = i < count;
                    _siblings[i].gameObject.SetActive(on);
                    _siblingHeirs[i] = on ? siblings[i] : null;
                    if (!on) continue;
                    Lexicon.Paint(_siblings[i], siblings[i]);
                    _siblings[i].SetBadge(false);
                    _siblings[i].SetDim(0.85f);
                }

                for (int i = 0; i < _children.Length; i++) _children[i].gameObject.SetActive(false);
            }

            public void BindAwaiting(int index, float y, Heir parent, int waiting)
            {
                Index = index;
                _heir = parent;
                gameObject.SetActive(true);
                _rt.anchoredPosition = new Vector2(0, y);
                _group.alpha = 1f;
                _rt.localScale = Vector3.one;
                _plate.gameObject.SetActive(true);
                _gen.text = Lexicon.Roman(parent.Generation + 1);
                _portrait.gameObject.SetActive(false);
                _fateMark.gameObject.SetActive(false);
                _waiting.gameObject.SetActive(true);
                _waiting.SetGlow(UiColors.Gold, 0.3f);
                _name.text = waiting == 1 ? "A child waits" : $"{waiting} children wait";
                _ui.Type.Gold(_name, glow: false);
                _class.text = "Children of " + parent.Name;
                foreach (var chip in _chips) chip.gameObject.SetActive(false);
                _fate.text = string.Empty;
                _siblingLabel.gameObject.SetActive(false);
                for (int i = 0; i < MaxSiblings; i++)
                {
                    _siblings[i].gameObject.SetActive(false);
                    _siblingHeirs[i] = null;
                }

                for (int i = 0; i < _children.Length; i++)
                {
                    bool on = i < waiting;
                    _children[i].gameObject.SetActive(on);
                    if (on) _children[i].Set(IconId.Plus, Palette.Hex(0x2C2337), UiColors.Gold);
                }

                _fate.text = "Choose who carries the name next";
                _fate.color = TypeKit.Parchment;
                _fate.rectTransform.anchoredPosition = new Vector2(_textX, -238);
            }

            public void Enter(float delay)
            {
                if (!gameObject.activeSelf) return;
                _fate.rectTransform.anchoredPosition = new Vector2(_textX, _waiting.gameObject.activeSelf ? -238 : -176);
                Motion.Fade(_group, 0f, 1f, 0.22f, Ease.OutCubic, delay);
                Motion.Move(_rt, _rt.anchoredPosition + new Vector2(0, -24), _rt.anchoredPosition, 0.32f, Ease.OutBackSoft, delay);
            }

            public void WriteFate(float delay)
            {
                if (!gameObject.activeSelf) return;
                MagicText.On(_fate).SpellIn(0.022f, true, 4f, 0.24f);
                Motion.Scale((RectTransform)_portrait.transform, 1.2f, 1f, 0.5f, Ease.OutBack, delay);
                if (_fateMark.gameObject.activeSelf) Motion.Scale((RectTransform)_fateMark.transform, 0f, 1f, 0.4f, Ease.OutBack, delay + 0.3f);
            }

            public void PopWaiting(float delay)
            {
                if (!gameObject.activeSelf) return;
                Motion.Fade(_group, 0f, 1f, 0.25f, Ease.OutCubic, delay);
                Motion.Scale((RectTransform)_waiting.transform, 0.3f, 1f, 0.45f, Ease.OutBack, delay);
                for (int i = 0; i < _children.Length; i++)
                {
                    if (!_children[i].gameObject.activeSelf) continue;
                    Motion.Scale((RectTransform)_children[i].transform, 0f, 1f, 0.4f, Ease.OutBack, delay + 0.25f + i * 0.09f);
                }
            }
        }
    }
}
