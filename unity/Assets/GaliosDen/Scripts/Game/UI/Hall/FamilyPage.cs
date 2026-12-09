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
    /// The whole family tree: generations as rows, each person of the blood
    /// beside their spouse, children under the couple, cadet branches to the
    /// right. It scrolls both ways and zooms out to see the whole house. The
    /// layout comes from <see cref="FamilyTreeLayout"/>; only the people and
    /// lines inside the view are built (a small pool), so a tree of hundreds
    /// scrolls as smoothly as one of five. Tap anyone for their story card.
    /// </summary>
    public sealed class FamilyPage : HallPage
    {
        /// <summary>Width of one slot of the layout, in canvas units.</summary>
        public const float SlotWidth = 178f;

        /// <summary>Height of one generation row.</summary>
        public const float RowHeight = 300f;

        private const float Pad = 70f;
        private const float FaceSize = 112f;
        private const float FaceY = 92f;
        private const float Line = 6f;
        private const float FarZoom = 0.42f;

        private ScrollRect _scroll;
        private RectTransform _content;
        private RectTransform _viewport;
        private TextMeshProUGUI _summary;
        private CarvedButton _zoom;
        private CarvedButton _find;
        private CarvedButton _chronicleButton;
        private HeirCard _card;
        private bool _built;
        private FamilyTreeLayout _layout;
        private float _scale = 1f;

        private readonly List<TreeNodeView> _freeNodes = new List<TreeNodeView>();
        private readonly Dictionary<int, TreeNodeView> _shownNodes = new Dictionary<int, TreeNodeView>();
        private readonly List<Image> _freeLines = new List<Image>();
        private readonly Dictionary<int, Image> _shownLines = new Dictionary<int, Image>();
        private readonly List<Segment> _segments = new List<Segment>();
        private readonly HashSet<int> _visible = new HashSet<int>();
        private readonly List<int> _drop = new List<int>();
        private readonly HashSet<int> _fresh = new HashSet<int>();
        private readonly List<Image> _rowMarks = new List<Image>();
        private readonly List<TextMeshProUGUI> _rowLabels = new List<TextMeshProUGUI>();

        private struct Segment
        {
            public Rect Box;
            public bool Alive;
        }

        /// <summary>Generation rows in the tree.</summary>
        public int RowCount => _layout?.Rows ?? 0;

        /// <summary>Everyone in the tree.</summary>
        public int NodeCount => _layout?.Nodes.Count ?? 0;

        /// <summary>How many people are built right now (only those in view).</summary>
        public int BuiltNodes => _shownNodes.Count;

        /// <summary>How many node objects exist, shown or pooled.</summary>
        public int PooledNodes => _shownNodes.Count + _freeNodes.Count;

        /// <summary>Whether the whole-tree zoom is on.</summary>
        public bool ZoomedOut => _scale < 1f;

        /// <summary>The tree's scroll view (tests move it).</summary>
        public ScrollRect Scroll => _scroll;

        /// <summary>The layout behind the screen (tests read it).</summary>
        public FamilyTreeLayout Layout => _layout;

        /// <summary>The chronicle button in the corner opens the sheet.</summary>
        public event Action ChronicleRequested;

        protected override void Build()
        {
            _summary = Ui.Type.Text(Root, "Summary", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(940, 40));
            _summary.color = TypeKit.Parchment;
            _summary.fontSize = 27;
            _summary.textWrappingMode = TextWrappingModes.NoWrap;
            _summary.enableAutoSizing = true;
            _summary.fontSizeMin = 18;
            _summary.fontSizeMax = 27;

            _scroll = UiKit.Scroll(Root, "Tree", new Vector4(0, 150, 0, 50), out _content);
            _scroll.horizontal = true;
            _scroll.vertical = true;
            _viewport = (RectTransform)_scroll.transform;
            _content.anchorMin = _content.anchorMax = new Vector2(0, 1);
            _content.pivot = new Vector2(0, 1);
            _scroll.onValueChanged.AddListener(_ => Cull());

            var bottom = new Vector2(1f, 0f);
            _find = Ui.Chrome.Button(Root, "FindHeir", "HEIR", bottom, new Vector2(-150, 82), new Vector2(240, 104), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                FocusOn(Family?.Bloodline.Current, true);
            }, IconId.Crown);
            _zoom = Ui.Chrome.Button(Root, "Zoom", "WHOLE TREE", bottom, new Vector2(-430, 82), new Vector2(300, 104), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                SetZoom(!ZoomedOut);
            }, IconId.Bloodline);
            _chronicleButton = Ui.Chrome.Button(Root, "Chronicle", "CHRONICLE", new Vector2(0f, 0f), new Vector2(170, 82), new Vector2(300, 104), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                ChronicleRequested?.Invoke();
            }, IconId.Quill);

            _card = HeirCard.Create(Ui);
            _built = true;
        }

        public override void Refresh()
        {
            if (Family == null || !_built) return;
            var bloodline = Family.Bloodline;
            _layout = FamilyTreeLayout.Of(bloodline);
            int fell = 0, living = 0;
            foreach (var person in bloodline.All)
            {
                if (person.Fate == HeirFate.Fell) fell++;
                if (person.IsAlive) living++;
            }

            _summary.text = $"{bloodline.All.Count} people over {_layout.Rows} generations  ·  {living} living  ·  {fell} fell  ·  Year {bloodline.Year}";

            float width = Pad * 2f + (float)_layout.Width * SlotWidth;
            float height = Pad + _layout.Rows * RowHeight + 40f;
            _content.sizeDelta = new Vector2(Mathf.Max(width, 1080f), height);
            BuildSegments();
            BuildRowMarks();
            ReleaseAll();
            Cull();
        }

        // ---------- Geometry ----------

        /// <summary>A node's centre in content units (y down is negative).</summary>
        public static Vector2 NodePosition(double x, int row) => new Vector2(Pad + (float)x * SlotWidth, -(Pad + row * RowHeight + FaceY));

        private void BuildSegments()
        {
            _segments.Clear();
            foreach (var link in _layout.Links)
            {
                var from = NodePosition(link.FromX, link.FromRow);
                var to = NodePosition(link.ToX, link.ToRow);
                if (link.Kind == TreeLinkKind.Couple)
                {
                    AddSegment(from.x, from.y, to.x, to.y, link.Alive);
                    continue;
                }

                float bus = from.y - RowHeight * 0.62f;
                float stemTop = link.FromCouple ? from.y : from.y - FaceSize * 0.5f;
                AddSegment(from.x, stemTop, from.x, bus, link.Alive);
                AddSegment(from.x, bus, to.x, bus, link.Alive);
                AddSegment(to.x, bus, to.x, to.y + FaceSize * 0.5f, link.Alive);
            }
        }

        private void AddSegment(float x0, float y0, float x1, float y1, bool alive)
        {
            float xMin = Mathf.Min(x0, x1) - Line * 0.5f;
            float yMin = Mathf.Min(y0, y1) - Line * 0.5f;
            float w = Mathf.Abs(x1 - x0) + Line;
            float h = Mathf.Abs(y1 - y0) + Line;
            if (w <= Line && h <= Line) return;
            _segments.Add(new Segment { Box = new Rect(xMin, yMin, w, h), Alive = alive });
        }

        private void BuildRowMarks()
        {
            for (int row = 0; row < Mathf.Max(_layout.Rows, _rowLabels.Count); row++)
            {
                if (row >= _rowLabels.Count)
                {
                    var label = Ui.Type.Text(_content, "Gen", "", TextStyle.Subheading, new Vector2(0, 1), Vector2.zero, new Vector2(90, 50));
                    label.color = UiColors.Gold.WithAlpha(0.6f);
                    label.fontSize = 30;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.raycastTarget = false;
                    _rowLabels.Add(label);
                    var mark = Ui.Chrome.Sprite(_content, "RowLine", UiArt.Pill, new Vector2(0, 1), Vector2.zero, new Vector2(10, 2), UiColors.Gold.WithAlpha(0.12f), true);
                    mark.raycastTarget = false;
                    _rowMarks.Add(mark);
                }

                bool on = row < _layout.Rows;
                _rowLabels[row].gameObject.SetActive(on);
                _rowMarks[row].gameObject.SetActive(on);
                if (!on) continue;
                float y = -(Pad + row * RowHeight) + 18f;
                _rowLabels[row].text = Lexicon.Roman(row + 1);
                _rowLabels[row].rectTransform.anchoredPosition = new Vector2(40, y - 6f);
                _rowMarks[row].rectTransform.pivot = new Vector2(0, 0.5f);
                _rowMarks[row].rectTransform.anchoredPosition = new Vector2(84, y - 6f);
                _rowMarks[row].rectTransform.sizeDelta = new Vector2(_content.sizeDelta.x - 100f, 2f);
            }
        }

        // ---------- Culling ----------

        private Rect ViewRect()
        {
            float scale = Mathf.Max(0.01f, _scale);
            var size = _viewport.rect.size;
            if (size.x <= 0f || size.y <= 0f) size = new Vector2(1080f, 1600f);
            float left = -_content.anchoredPosition.x / scale;
            float top = _content.anchoredPosition.y / scale;
            float margin = SlotWidth;
            // Content y runs downward from 0; the rect is in content units with y negative.
            return new Rect(left - margin, -(top + size.y / scale) - margin, size.x / scale + margin * 2f, size.y / scale + margin * 2f);
        }

        private void Cull()
        {
            if (_layout == null) return;
            var view = ViewRect();

            _visible.Clear();
            var nodes = _layout.Nodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                var p = NodePosition(nodes[i].X, nodes[i].Row);
                if (p.x + SlotWidth < view.xMin || p.x - SlotWidth > view.xMax || p.y + RowHeight < view.yMin || p.y - RowHeight > view.yMax) continue;
                _visible.Add(nodes[i].Person.Id);
            }

            _drop.Clear();
            foreach (var pair in _shownNodes)
            {
                if (!_visible.Contains(pair.Key)) _drop.Add(pair.Key);
            }

            foreach (int id in _drop)
            {
                var view0 = _shownNodes[id];
                _shownNodes.Remove(id);
                view0.Hide();
                _freeNodes.Add(view0);
            }

            var bloodline = Family.Bloodline;
            foreach (int id in _visible)
            {
                if (_shownNodes.ContainsKey(id)) continue;
                var node = _layout.NodeOf(id);
                var nodeView = TakeNode();
                nodeView.Bind(node, NodePosition(node.X, node.Row), bloodline, Family.Might(node.Person));
                if (_fresh.Remove(id)) nodeView.Pop(0.5f);
                _shownNodes[id] = nodeView;
            }

            _visible.Clear();
            for (int i = 0; i < _segments.Count; i++)
            {
                if (_segments[i].Box.Overlaps(view)) _visible.Add(i);
            }

            _drop.Clear();
            foreach (var pair in _shownLines)
            {
                if (!_visible.Contains(pair.Key)) _drop.Add(pair.Key);
            }

            foreach (int index in _drop)
            {
                var line = _shownLines[index];
                _shownLines.Remove(index);
                line.gameObject.SetActive(false);
                _freeLines.Add(line);
            }

            foreach (int index in _visible)
            {
                if (_shownLines.ContainsKey(index)) continue;
                var line = TakeLine();
                var box = _segments[index].Box;
                line.rectTransform.anchoredPosition = new Vector2(box.xMin, box.yMax);
                line.rectTransform.sizeDelta = box.size;
                line.color = _segments[index].Alive ? Palette.Hex(0x8C6A32) : Palette.Hex(0x4A3B2C);
                line.gameObject.SetActive(true);
                line.transform.SetAsFirstSibling();
                _shownLines[index] = line;
            }
        }

        private TreeNodeView TakeNode()
        {
            if (_freeNodes.Count > 0)
            {
                var node = _freeNodes[_freeNodes.Count - 1];
                _freeNodes.RemoveAt(_freeNodes.Count - 1);
                return node;
            }

            return TreeNodeView.Create(Ui, _content, OpenCard);
        }

        private Image TakeLine()
        {
            if (_freeLines.Count > 0)
            {
                var line = _freeLines[_freeLines.Count - 1];
                _freeLines.RemoveAt(_freeLines.Count - 1);
                return line;
            }

            var rt = UiKit.Rect(_content, "Link", new Vector2(0, 1), Vector2.zero, new Vector2(Line, Line), new Vector2(0, 1));
            var image = UiKit.Image(rt, null, Color.white);
            return image;
        }

        private void ReleaseAll()
        {
            foreach (var pair in _shownNodes)
            {
                pair.Value.Hide();
                _freeNodes.Add(pair.Value);
            }

            _shownNodes.Clear();
            foreach (var pair in _shownLines)
            {
                pair.Value.gameObject.SetActive(false);
                _freeLines.Add(pair.Value);
            }

            _shownLines.Clear();
        }

        // ---------- Moving around ----------

        public override void Shown()
        {
            FocusOn(Family?.Bloodline.Current, false);
        }

        /// <summary>Centres the view on a person (the heir by default).</summary>
        public void FocusOn(Heir person, bool animate)
        {
            if (_layout == null || person == null) return;
            var node = _layout.NodeOf(person.Id);
            if (node == null) return;
            var p = NodePosition(node.X, node.Row) * _scale;
            var size = _viewport.rect.size;
            if (size.x <= 0f || size.y <= 0f) size = new Vector2(1080f, 1600f);
            var extent = _content.sizeDelta * _scale;
            float x = Mathf.Clamp(p.x - size.x * 0.5f, 0f, Mathf.Max(0f, extent.x - size.x));
            float y = Mathf.Clamp(-p.y - size.y * 0.5f, 0f, Mathf.Max(0f, extent.y - size.y));
            var target = new Vector2(-x, y);
            _scroll.velocity = Vector2.zero;
            if (animate) Motion.Move(_content, _content.anchoredPosition, target, 0.5f, Ease.OutCubic);
            else _content.anchoredPosition = target;
            Cull();
        }

        /// <summary>Zooms out to see the whole house, or back in.</summary>
        public void SetZoom(bool whole)
        {
            var focus = Family?.Bloodline.Current;
            _scale = whole ? FarZoom : 1f;
            _content.localScale = new Vector3(_scale, _scale, 1f);
            _zoom.SetLabel(whole ? "CLOSE UP" : "WHOLE TREE");
            FocusOn(focus, false);
        }

        /// <summary>
        /// The lineage moment after a run: the tree opens on the heir who just
        /// came back (or fell), and everyone the years brought pops in.
        /// </summary>
        public void Celebrate(IReadOnlyList<ChronicleEvent> events = null)
        {
            _fresh.Clear();
            if (events != null)
            {
                foreach (var e in events)
                {
                    if (e.Kind == ChronicleKind.Birth || e.Kind == ChronicleKind.Wedding || e.Kind == ChronicleKind.CadetSummoned) _fresh.Add(e.Kind == ChronicleKind.Wedding ? e.OtherId : e.PersonId);
                }
            }

            ReleaseAll();
            FocusOn(Family?.Bloodline.Current, false);
            if (_shownNodes.TryGetValue(Family.Bloodline.Current.Id, out var heir)) heir.Pop(0.25f);
        }

        /// <summary>Opens the story card of a person (tests and the Descend card).</summary>
        public void OpenCard(Heir heir)
        {
            if (heir == null || Family == null) return;
            _card.Show(heir, Family.Bloodline, Family);
        }

        public bool CardOpen => _card != null && _card.Open;

        public void CloseCard() => _card.Close();

        /// <summary>The person shown in a built node, by id (tests tap it).</summary>
        public bool IsBuilt(int personId) => _shownNodes.ContainsKey(personId);

        // ---------- One person in the tree ----------

        private sealed class TreeNodeView : MonoBehaviour
        {
            private UiContext _ui;
            private RectTransform _rt;
            private Portrait _portrait;
            private Medallion _mark;
            private TextMeshProUGUI _name;
            private TextMeshProUGUI _line;
            private Heir _person;
            private Action<Heir> _open;

            public static TreeNodeView Create(UiContext ui, RectTransform content, Action<Heir> open)
            {
                var rt = UiKit.Rect(content, "Person", new Vector2(0, 1), Vector2.zero, new Vector2(SlotWidth - 8f, 250f), new Vector2(0.5f, 0.5f));
                var view = rt.gameObject.AddComponent<TreeNodeView>();
                view._ui = ui;
                view._rt = rt;
                view._open = open;
                view.Build();
                return view;
            }

            private void Build()
            {
                var hit = UiKit.Image(_rt, null, new Color(0, 0, 0, 0), raycast: true);
                var button = gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hit;
                button.onClick.AddListener(() =>
                {
                    if (_person == null) return;
                    _ui.Play(UiCue.Click);
                    Motion.Punch((RectTransform)_portrait.transform, 0.08f, 0.2f);
                    _open?.Invoke(_person);
                });

                var top = new Vector2(0.5f, 1f);
                _portrait = _ui.Chrome.Portrait(_rt, "Portrait", top, new Vector2(0, -FaceSize * 0.5f - 12f), FaceSize);
                _mark = _ui.Chrome.Medallion(_rt, "Mark", top, new Vector2(42, -FaceSize - 4f), 44, IconId.Skull, Palette.Hex(0x1A1422), UiColors.Danger);
                _name = _ui.Type.Text(_rt, "Name", "", TextStyle.BodyStrong, top, new Vector2(0, -FaceSize - 36f), new Vector2(SlotWidth - 6f, 34));
                _name.fontSize = 25;
                _name.textWrappingMode = TextWrappingModes.NoWrap;
                _name.enableAutoSizing = true;
                _name.fontSizeMin = 16;
                _name.fontSizeMax = 25;
                _name.raycastTarget = false;
                _ui.Type.Shaded(_name);
                _line = _ui.Type.Text(_rt, "Line", "", TextStyle.Caption, top, new Vector2(0, -FaceSize - 68f), new Vector2(SlotWidth - 6f, 30));
                _line.fontSize = 20;
                _line.textWrappingMode = TextWrappingModes.NoWrap;
                _line.enableAutoSizing = true;
                _line.fontSizeMin = 14;
                _line.fontSizeMax = 20;
                _line.raycastTarget = false;
            }

            public void Bind(TreeNode node, Vector2 centre, Bloodline bloodline, int might)
            {
                var person = node.Person;
                _person = person;
                gameObject.SetActive(true);
                // The portrait's centre sits on the layout point; the name and the line hang below it.
                _rt.anchoredPosition = centre - new Vector2(0, 125f - 12f - FaceSize * 0.5f);
                _rt.localScale = Vector3.one;
                Lexicon.Paint(_portrait, person);
                bool current = person == bloodline.Current && person.IsAlive;
                _portrait.SetGlow(current ? UiColors.Gold : HeroLooks.Crest(person.Look), current ? 0.7f : person.IsAlive ? 0.18f : 0f);
                _portrait.SetDim(person.IsAlive ? (node.MarriedIn ? 0.8f : 1f) : 0.45f);
                _portrait.SetBadge(person.IsBlood && person.IsAlive);

                bool marked = !person.IsAlive || person.Fate == HeirFate.Escaped || bloodline.SagaEndedById == person.Id;
                _mark.gameObject.SetActive(marked);
                if (marked)
                {
                    if (bloodline.SagaEndedById == person.Id) _mark.Set(IconId.Crown, Palette.Hex(0x1A1422), UiColors.Gold);
                    else if (person.DiedOfAge) _mark.Set(IconId.Candle, Palette.Hex(0x1A1422), UiColors.Parchment);
                    else _mark.Set(Lexicon.FateIcon(person), Palette.Hex(0x1A1422), Lexicon.FateColor(person));
                }

                _name.text = person.Name;
                if (current) _ui.Type.Gold(_name, glow: false);
                else _ui.Type.Solid(_name, node.MarriedIn ? TypeKit.Parchment : TypeKit.Ivory);

                string line;
                if (node.MarriedIn) line = person.IsAlive ? "married in" : "married in  †" + bloodline.AgeOf(person);
                else if (!person.IsAlive) line = (person.Fate == HeirFate.Fell ? "fell at " : "†") + bloodline.AgeOf(person);
                else line = bloodline.AgeOf(person) + (might != 0 ? "  ·  " + (might > 0 ? "+" : "") + might + "%" : string.Empty);
                _line.text = line;
                _line.color = person.IsAlive ? (node.MarriedIn ? TypeKit.Faint : TypeKit.Parchment) : TypeKit.Faint;
            }

            public void Pop(float delay)
            {
                Motion.Scale(_rt, 0.2f, 1f, 0.45f, Ease.OutBack, delay);
            }

            public void Hide()
            {
                _person = null;
                gameObject.SetActive(false);
            }
        }
    }
}
