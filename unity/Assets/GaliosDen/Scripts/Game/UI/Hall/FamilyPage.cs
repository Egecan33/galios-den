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
    /// <summary>What the tree marks on a person, in the legend's order.</summary>
    public enum TreeMark
    {
        /// <summary>The heir: the one who goes down next.</summary>
        Heir,

        /// <summary>Alive, of the blood and of age: may be sent down.</summary>
        CanGoDown,

        /// <summary>Of the blood, alive, not yet of age.</summary>
        TooYoung,

        /// <summary>Married in from another house: never goes down.</summary>
        MarriedIn,

        /// <summary>Fell in the den.</summary>
        Fell,

        /// <summary>Died at home, of old age.</summary>
        Died,

        /// <summary>Beat the First Keeper and ended the saga.</summary>
        EndedSaga,
    }

    /// <summary>
    /// The whole family tree: one row a generation, labelled with its number
    /// and the years its people were born (the label stays at the left edge
    /// while the tree scrolls). A couple is one line between two faces; their
    /// children hang from its middle on square elbows: one stem, one bar over
    /// the children, one drop to each. Every person shows a mark for their
    /// state (heir, can go down, too young, married in, fell, died), their
    /// name on at most two lines and one short line (age and word). A header
    /// sums the house up, a legend names the marks. It pans, pinches and
    /// zooms (buttons too), fits the whole tree, and finds the heir; it opens
    /// on the heir. The layout comes from <see cref="FamilyTreeLayout"/>; only
    /// the people and lines inside the view are built (a small pool), so a
    /// tree of hundreds scrolls as smoothly as one of five. Tap anyone for
    /// their story card.
    /// </summary>
    public sealed class FamilyPage : HallPage
    {
        /// <summary>Width of one slot of the layout, in canvas units.</summary>
        public const float SlotWidth = 184f;

        /// <summary>Height of one generation row.</summary>
        public const float RowHeight = 344f;

        public const float MinZoom = 0.2f;
        public const float MaxZoom = 1.3f;
        private const float ZoomStep = 1.3f;

        private const float PadX = 120f;
        private const float PadTop = 16f;
        private const float FaceSize = 112f;

        /// <summary>A face's centre below its row's top.</summary>
        private const float FaceY = 108f;

        /// <summary>Where the bar over a couple's children runs, below the parents' row top.</summary>
        private const float BarY = 306f;

        private const float Line = 6f;
        private const float NodeHeight = 240f;

        private ScrollRect _scroll;
        private RectTransform _content;
        private RectTransform _viewport;
        private TextMeshProUGUI _summary;
        private TextMeshProUGUI _heirLine;
        private RectTransform _legend;
        private CarvedButton _zoom;
        private CarvedButton _zoomIn;
        private CarvedButton _zoomOut;
        private CarvedButton _find;
        private CarvedButton _chronicleButton;
        private HeirCard _card;
        private bool _built;
        private FamilyTreeLayout _layout;
        private float _scale = 1f;
        private float _originX = PadX;
        private float _pinch;

        private readonly List<TreeNodeView> _freeNodes = new List<TreeNodeView>();
        private readonly Dictionary<int, TreeNodeView> _shownNodes = new Dictionary<int, TreeNodeView>();
        private readonly List<Image> _freeLines = new List<Image>();
        private readonly Dictionary<int, Image> _shownLines = new Dictionary<int, Image>();
        private readonly List<Segment> _segments = new List<Segment>();
        private readonly HashSet<int> _visible = new HashSet<int>();
        private readonly List<int> _drop = new List<int>();
        private readonly HashSet<int> _fresh = new HashSet<int>();
        private readonly List<Image> _rowMarks = new List<Image>();
        private readonly List<RowLabel> _rowLabels = new List<RowLabel>();

        private struct Segment
        {
            public Rect Box;
            public bool Alive;
        }

        private sealed class RowLabel
        {
            public RectTransform Rect;
            public Image Back;
            public TextMeshProUGUI Text;
        }

        /// <summary>Generation rows in the tree.</summary>
        public int RowCount => _layout?.Rows ?? 0;

        /// <summary>Everyone in the tree.</summary>
        public int NodeCount => _layout?.Nodes.Count ?? 0;

        /// <summary>How many people are built right now (only those in view).</summary>
        public int BuiltNodes => _shownNodes.Count;

        /// <summary>How many node objects exist, shown or pooled.</summary>
        public int PooledNodes => _shownNodes.Count + _freeNodes.Count;

        /// <summary>Whether the view is zoomed out from life size.</summary>
        public bool ZoomedOut => _scale < 0.999f;

        /// <summary>The zoom: 1 is life size.</summary>
        public float Zoom => _scale;

        /// <summary>The tree's scroll view (tests move it).</summary>
        public ScrollRect Scroll => _scroll;

        /// <summary>The layout behind the screen (tests read it).</summary>
        public FamilyTreeLayout Layout => _layout;

        /// <summary>The header's two lines (tests read them).</summary>
        public string SummaryText => _summary.text + "\n" + _heirLine.text;

        /// <summary>The legend (layout tests).</summary>
        public RectTransform Legend => _legend;

        /// <summary>The tree's lines, as boxes in content units (tests check the elbows).</summary>
        public IEnumerable<Rect> Segments
        {
            get
            {
                foreach (var segment in _segments) yield return segment.Box;
            }
        }

        /// <summary>The chronicle button in the corner opens the sheet.</summary>
        public event Action ChronicleRequested;

        protected override void Build()
        {
            var top = new Vector2(0.5f, 1f);
            _summary = Ui.Type.Text(Root, "Summary", "", TextStyle.Caption, top, new Vector2(0, -22), new Vector2(960, 38));
            _summary.color = TypeKit.Parchment;
            _summary.fontSize = 27;
            _summary.textWrappingMode = TextWrappingModes.NoWrap;
            _summary.enableAutoSizing = true;
            _summary.fontSizeMin = 18;
            _summary.fontSizeMax = 27;
            _heirLine = Ui.Type.Text(Root, "HeirLine", "", TextStyle.Caption, top, new Vector2(0, -60), new Vector2(960, 36));
            _heirLine.color = UiColors.Gold;
            _heirLine.fontSize = 26;
            _heirLine.textWrappingMode = TextWrappingModes.NoWrap;
            _heirLine.enableAutoSizing = true;
            _heirLine.fontSizeMin = 18;
            _heirLine.fontSizeMax = 26;
            BuildLegend();

            _scroll = UiKit.Scroll(Root, "Tree", new Vector4(0, 150, 0, 138), out _content);
            _scroll.horizontal = true;
            _scroll.vertical = true;
            _viewport = (RectTransform)_scroll.transform;
            _content.anchorMin = _content.anchorMax = new Vector2(0, 1);
            _content.pivot = new Vector2(0, 1);
            _scroll.onValueChanged.AddListener(_ => Cull());

            var bottom = new Vector2(1f, 0f);
            _find = Ui.Chrome.Button(Root, "FindHeir", "HEIR", bottom, new Vector2(-112, 76), new Vector2(196, 100), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                FocusOn(Family?.Bloodline.Current, true);
            }, IconId.Crown);
            _zoom = Ui.Chrome.Button(Root, "Zoom", "FIT ALL", bottom, new Vector2(-334, 76), new Vector2(232, 100), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                SetZoom(!ZoomedOut);
            }, IconId.Bloodline);
            _zoomIn = Ui.Chrome.Button(Root, "ZoomIn", "+", bottom, new Vector2(-510, 76), new Vector2(100, 100), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                ZoomBy(ZoomStep);
            });
            _zoomOut = Ui.Chrome.Button(Root, "ZoomOut", "–", bottom, new Vector2(-616, 76), new Vector2(100, 100), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                ZoomBy(1f / ZoomStep);
            });
            _chronicleButton = Ui.Chrome.Button(Root, "Chronicle", "CHRONICLE", new Vector2(0f, 0f), new Vector2(146, 76), new Vector2(252, 100), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                ChronicleRequested?.Invoke();
            }, IconId.Quill);

            _card = HeirCard.Create(Ui);
            _built = true;
        }

        /// <summary>One row of the marks and their words, centred under the header; scaled down if a narrow screen needs it.</summary>
        private void BuildLegend()
        {
            _legend = UiKit.Rect(Root, "Legend", new Vector2(0.5f, 1f), new Vector2(0, -104), new Vector2(960, 40));
            var marks = new[] { TreeMark.Heir, TreeMark.CanGoDown, TreeMark.TooYoung, TreeMark.MarriedIn, TreeMark.Fell, TreeMark.Died };
            var items = new List<(RectTransform rt, float width)>();
            foreach (var mark in marks)
            {
                var item = UiKit.Rect(_legend, "Key " + mark, new Vector2(0, 0.5f), Vector2.zero, new Vector2(10, 40));
                var (icon, ink) = MarkLook(mark);
                var medal = Ui.Chrome.Medallion(item, "Mark", new Vector2(0, 0.5f), new Vector2(17, 0), 34, icon, Palette.Hex(0x1A1422), ink);
                foreach (var graphic in medal.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
                var word = Ui.Type.Text(item, "Word", MarkWord(mark), TextStyle.Caption, new Vector2(0, 0.5f), Vector2.zero, new Vector2(200, 34), TextAlignmentOptions.Left);
                word.fontSize = 21;
                word.color = TypeKit.Parchment;
                word.textWrappingMode = TextWrappingModes.NoWrap;
                word.raycastTarget = false;
                float w = TextPipe.Preferred(word, word.text).x + 2f;
                word.rectTransform.sizeDelta = new Vector2(w, 34);
                word.rectTransform.anchoredPosition = new Vector2(40 + w * 0.5f, 0);
                float total = 40 + w;
                item.sizeDelta = new Vector2(total, 40);
                items.Add((item, total));
            }

            const float gap = 22f;
            float sum = -gap;
            foreach (var item in items) sum += item.width + gap;
            float x = 0f;
            foreach (var item in items)
            {
                item.rt.pivot = new Vector2(0, 0.5f);
                item.rt.anchoredPosition = new Vector2(x, 0);
                x += item.width + gap;
            }

            _legend.sizeDelta = new Vector2(sum, 40);
            float fit = 960f / sum;
            if (fit < 1f) _legend.localScale = new Vector3(fit, fit, 1f);
        }

        public override void Refresh()
        {
            if (Family == null || !_built) return;
            var bloodline = Family.Bloodline;
            _layout = FamilyTreeLayout.Of(bloodline);
            int fell = 0, died = 0, living = 0;
            foreach (var person in bloodline.All)
            {
                if (person.Fate == HeirFate.Fell) fell++;
                else if (!person.IsAlive) died++;
                if (person.IsAlive) living++;
            }

            string generations = _layout.Rows == 1 ? "1 generation" : _layout.Rows + " generations";
            string dead = fell > 0 && died > 0 ? $"{fell} fell, {died} died" : fell > 0 ? $"{fell} fell" : died > 0 ? $"{died} died" : "no one lost yet";
            _summary.text = $"Year {bloodline.Year}  ·  {generations}  ·  {living} living  ·  {dead}";
            var heir = bloodline.Current;
            int ready = bloodline.Candidates().Count;
            string heirText = heir != null && heir.IsAlive ? $"Heir: {heir.Name}, {bloodline.AgeOf(heir)}" : "No heir chosen";
            _heirLine.text = heirText + "  ·  " + (ready == 0 ? "no one can go down" : ready == 1 ? "1 can go down" : ready + " can go down");

            Relayout();
        }

        /// <summary>Content size, centring, lines and row labels for the current zoom; rebinds what is shown.</summary>
        private void Relayout()
        {
            if (_layout == null) return;
            var view = ViewSize();
            float treeWidth = PadX * 2f + (float)Math.Max(0, _layout.Width - 1) * SlotWidth;
            float roomWidth = view.x / _scale;
            _originX = PadX + Mathf.Max(0f, (roomWidth - treeWidth) * 0.5f);
            float width = Mathf.Max(treeWidth, roomWidth);
            float height = PadTop + _layout.Rows * RowHeight + 24f;
            _content.sizeDelta = new Vector2(width, Mathf.Max(height, view.y / _scale));
            _content.localScale = new Vector3(_scale, _scale, 1f);
            BuildSegments();
            BuildRowMarks();
            ReleaseAll();
            Cull();
        }

        // ---------- Geometry ----------

        private static float RowTop(int row) => -(PadTop + row * RowHeight);

        /// <summary>A face's centre in content units (y down is negative).</summary>
        public Vector2 NodePosition(double x, int row) => new Vector2(_originX + (float)x * SlotWidth, RowTop(row) - FaceY);

        /// <summary>
        /// One couple line per marriage, from face to face. Each family's
        /// children hang from one stem (the couple line's middle, or under a
        /// lone parent's face) on one bar over them, with a drop to each face.
        /// </summary>
        private void BuildSegments()
        {
            _segments.Clear();
            var families = new Dictionary<(double, int), (float min, float max, bool alive, bool couple)>();
            foreach (var link in _layout.Links)
            {
                var from = NodePosition(link.FromX, link.FromRow);
                var to = NodePosition(link.ToX, link.ToRow);
                if (link.Kind == TreeLinkKind.Couple)
                {
                    AddSegment(from.x + FaceSize * 0.5f, from.y, to.x - FaceSize * 0.5f, to.y, link.Alive);
                    continue;
                }

                float bar = RowTop(link.FromRow) - BarY;
                AddSegment(to.x, bar, to.x, to.y + FaceSize * 0.5f, link.Alive);
                var key = (link.FromX, link.FromRow);
                if (families.TryGetValue(key, out var family))
                {
                    families[key] = (Mathf.Min(family.min, to.x), Mathf.Max(family.max, to.x), family.alive || link.Alive, family.couple || link.FromCouple);
                }
                else
                {
                    families[key] = (Mathf.Min(from.x, to.x), Mathf.Max(from.x, to.x), link.Alive, link.FromCouple);
                }
            }

            foreach (var pair in families)
            {
                var from = NodePosition(pair.Key.Item1, pair.Key.Item2);
                float bar = RowTop(pair.Key.Item2) - BarY;
                var (min, max, alive, couple) = pair.Value;
                float stemTop = couple ? from.y : from.y - FaceSize * 0.5f - 96f;
                AddSegment(from.x, stemTop, from.x, bar, alive);
                AddSegment(Mathf.Min(min, from.x), bar, Mathf.Max(max, from.x), bar, alive);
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

        /// <summary>"II · BORN 23–41": the generation and the years its people were born, one label a row.</summary>
        private void BuildRowMarks()
        {
            var first = new int[_layout.Rows];
            var last = new int[_layout.Rows];
            for (int i = 0; i < _layout.Rows; i++)
            {
                first[i] = int.MaxValue;
                last[i] = int.MinValue;
            }

            foreach (var node in _layout.Nodes)
            {
                first[node.Row] = Math.Min(first[node.Row], node.Person.BirthYear);
                last[node.Row] = Math.Max(last[node.Row], node.Person.BirthYear);
            }

            for (int row = 0; row < Mathf.Max(_layout.Rows, _rowLabels.Count); row++)
            {
                if (row >= _rowLabels.Count)
                {
                    var mark = Ui.Chrome.Sprite(_content, "RowLine", UiArt.Pill, new Vector2(0, 1), Vector2.zero, new Vector2(10, 2), UiColors.Gold.WithAlpha(0.12f), true);
                    mark.raycastTarget = false;
                    _rowMarks.Add(mark);
                    var rt = UiKit.Rect(_content, "Gen", new Vector2(0, 1), Vector2.zero, new Vector2(300, 40), new Vector2(0, 1));
                    var back = Ui.Chrome.Sprite(rt, "Back", UiArt.Pill, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 40), Palette.Hex(0x1A1422).WithAlpha(0.88f), true);
                    back.raycastTarget = false;
                    var text = Ui.Type.Text(rt, "Text", "", TextStyle.Label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 36));
                    text.color = UiColors.Gold.WithAlpha(0.85f);
                    text.fontSize = 22;
                    text.characterSpacing = 3f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.raycastTarget = false;
                    _rowLabels.Add(new RowLabel { Rect = rt, Back = back, Text = text });
                }

                bool on = row < _layout.Rows;
                _rowLabels[row].Rect.gameObject.SetActive(on);
                _rowMarks[row].gameObject.SetActive(on);
                if (!on) continue;
                var label = _rowLabels[row];
                label.Text.text = $"GEN {Lexicon.Roman(row + 1)}  ·  {Born(first[row], last[row])}";
                float w = TextPipe.Preferred(label.Text, label.Text.text).x + 36f;
                label.Rect.sizeDelta = new Vector2(w, 40);
                label.Back.rectTransform.sizeDelta = new Vector2(w, 40);
                label.Text.rectTransform.sizeDelta = new Vector2(w, 36);
                _rowMarks[row].rectTransform.pivot = new Vector2(0, 0.5f);
                _rowMarks[row].rectTransform.anchoredPosition = new Vector2(20f, RowTop(row) - 22f);
                _rowMarks[row].rectTransform.sizeDelta = new Vector2(_content.sizeDelta.x - 40f, 2f);
            }
        }

        /// <summary>"BORN 48–52"; the founders' generation was born before Year 1 of the house.</summary>
        public static string Born(int first, int last)
        {
            if (last < FamilyTuning.FoundingYear) return "BORN BEFORE THE HOUSE";
            if (first < FamilyTuning.FoundingYear) return $"BORN BY {last}";
            return first == last ? $"BORN {first}" : $"BORN {first}–{last}";
        }

        /// <summary>Keeps each generation's label at the view's left edge (and, for a row half scrolled away, at the view's top), readable at any zoom.</summary>
        private void PinRowLabels()
        {
            if (_layout == null) return;
            float scale = Mathf.Max(0.01f, _scale);
            float left = -_content.anchoredPosition.x / scale;
            float top = -_content.anchoredPosition.y / scale - 4f / scale;
            float counter = Mathf.Min(1f / scale, 2.4f);
            for (int row = 0; row < _layout.Rows && row < _rowLabels.Count; row++)
            {
                var rt = _rowLabels[row].Rect;
                rt.localScale = new Vector3(counter, counter, 1f);
                float y = Mathf.Max(Mathf.Min(RowTop(row) - 2f, top), RowTop(row) - RowHeight + 48f * counter);
                rt.anchoredPosition = new Vector2(left + 16f / scale, y);
                rt.SetAsLastSibling();
            }
        }

        // ---------- Culling ----------

        private Vector2 ViewSize()
        {
            var size = _viewport.rect.size;
            if (size.x <= 0f || size.y <= 0f) size = new Vector2(1000f, 1100f);
            return size;
        }

        private Rect ViewRect()
        {
            float scale = Mathf.Max(0.01f, _scale);
            var size = ViewSize();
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
                nodeView.Bind(node, NodePosition(node.X, node.Row), bloodline);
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

            PinRowLabels();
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
            if (Math.Abs(_scale - 1f) > 0.001f)
            {
                _scale = 1f;
                Relayout();
            }

            FocusOn(Family?.Bloodline.Current, false);
            UpdateZoomButtons();
        }

        /// <summary>Centres the view on a person (the heir by default).</summary>
        public void FocusOn(Heir person, bool animate)
        {
            if (_layout == null || person == null) return;
            var node = _layout.NodeOf(person.Id);
            if (node == null) return;
            var p = NodePosition(node.X, node.Row) * _scale;
            var target = Clamp(new Vector2(-(p.x - ViewSize().x * 0.5f), -p.y - ViewSize().y * 0.5f + 40f * _scale));
            _scroll.velocity = Vector2.zero;
            if (animate) Motion.Move(_content, _content.anchoredPosition, target, 0.5f, Ease.OutCubic);
            else _content.anchoredPosition = target;
            Cull();
        }

        private Vector2 Clamp(Vector2 position)
        {
            var size = ViewSize();
            var extent = _content.sizeDelta * _scale;
            float x = Mathf.Clamp(position.x, -Mathf.Max(0f, extent.x - size.x), 0f);
            float y = Mathf.Clamp(position.y, 0f, Mathf.Max(0f, extent.y - size.y));
            return new Vector2(x, y);
        }

        /// <summary>The zoom at which the whole tree fits the view (never above life size, never below <see cref="MinZoom"/>).</summary>
        public float FitScale
        {
            get
            {
                if (_layout == null) return 1f;
                var size = ViewSize();
                float width = PadX * 2f + (float)Math.Max(0, _layout.Width - 1) * SlotWidth;
                float height = PadTop + _layout.Rows * RowHeight + 24f;
                return Mathf.Clamp(Mathf.Min(size.x / width, size.y / height), MinZoom, 1f);
            }
        }

        /// <summary>Fits the whole house in the view, or goes back to life size on the heir.</summary>
        public void SetZoom(bool whole)
        {
            if (whole)
            {
                ZoomTo(FitScale, ViewSize() * 0.5f);
                _content.anchoredPosition = Clamp(Vector2.zero);
                Cull();
            }
            else
            {
                ZoomTo(1f, ViewSize() * 0.5f);
                FocusOn(Family?.Bloodline.Current, false);
            }
        }

        /// <summary>Zooms in or out by a factor, around the view's middle.</summary>
        public void ZoomBy(float factor) => ZoomTo(_scale * factor, ViewSize() * 0.5f);

        /// <summary>
        /// Sets the zoom, keeping the point of the tree under <paramref name="pivot"/>
        /// (in view units from the view's top-left, y down) where it is.
        /// </summary>
        public void ZoomTo(float scale, Vector2 pivot)
        {
            if (_layout == null) return;
            scale = Mathf.Clamp(scale, Mathf.Min(MinZoom, FitScale), MaxZoom);
            var position = _content.anchoredPosition;
            float oldScale = Mathf.Max(0.01f, _scale);
            float treeX = (pivot.x - position.x) / oldScale - _originX;
            float treeY = (pivot.y + position.y) / oldScale;
            _scale = scale;
            Relayout();
            var next = new Vector2(pivot.x - (treeX + _originX) * _scale, treeY * _scale - pivot.y);
            _scroll.velocity = Vector2.zero;
            _content.anchoredPosition = Clamp(next);
            Cull();
            UpdateZoomButtons();
        }

        private void UpdateZoomButtons()
        {
            if (_zoom == null) return;
            _zoom.SetLabel(ZoomedOut ? "CLOSE UP" : "FIT ALL");
            _zoomIn.SetLocked(_scale >= MaxZoom - 0.001f ? "As close as it goes." : null);
            _zoomOut.SetLocked(_scale <= Mathf.Min(MinZoom, FitScale) + 0.001f ? "The whole house is in view." : null);
        }

        private void Update()
        {
            if (_layout == null || !Root.gameObject.activeInHierarchy || CardOpen) return;
            // Two fingers pinch; the scroll view keeps panning with one.
            if (Input.touchCount == 2)
            {
                var a = Input.GetTouch(0);
                var b = Input.GetTouch(1);
                float distance = Vector2.Distance(a.position, b.position);
                var mid = (a.position + b.position) * 0.5f;
                if (_pinch > 0f && distance > 1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_viewport, mid, null, out var local))
                {
                    var rect = _viewport.rect;
                    ZoomTo(_scale * distance / _pinch, new Vector2(local.x - rect.xMin, rect.yMax - local.y));
                }

                _pinch = distance;
                _scroll.enabled = false;
                return;
            }

            if (_pinch > 0f)
            {
                _pinch = 0f;
                _scroll.enabled = true;
            }

            // On a computer, Ctrl (or Cmd) and the wheel zoom.
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.LeftCommand)))
            {
                ZoomBy(wheel > 0f ? 1.1f : 1f / 1.1f);
            }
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

        /// <summary>The built node of a person (layout tests), or null.</summary>
        public RectTransform NodeOf(int personId) => _shownNodes.TryGetValue(personId, out var view) ? (RectTransform)view.transform : null;

        // ---------- Marks and words ----------

        /// <summary>The mark a person carries in the tree.</summary>
        public static TreeMark MarkOf(Heir person, bool marriedIn, Bloodline bloodline)
        {
            if (bloodline.SagaEndedById == person.Id) return TreeMark.EndedSaga;
            if (person.Fate == HeirFate.Fell) return TreeMark.Fell;
            if (!person.IsAlive) return TreeMark.Died;
            if (marriedIn || !person.IsBlood) return TreeMark.MarriedIn;
            if (person == bloodline.Current) return TreeMark.Heir;
            return bloodline.CheckSend(person) == SendCheck.TooYoung ? TreeMark.TooYoung : TreeMark.CanGoDown;
        }

        /// <summary>The short line under a name: the age and one word.</summary>
        public static string LineOf(Heir person, bool marriedIn, Bloodline bloodline)
        {
            int age = bloodline.AgeOf(person);
            switch (MarkOf(person, marriedIn, bloodline))
            {
                case TreeMark.Fell: return $"fell at {age}";
                case TreeMark.Died: return marriedIn ? $"married in, †{age}" : $"died at {age}";
                case TreeMark.MarriedIn: return $"married in, {age}";
                case TreeMark.Heir: return $"heir, {age}";
                case TreeMark.TooYoung: return age == 0 ? "newborn" : $"{age}, too young";
                case TreeMark.EndedSaga: return person.IsAlive ? $"{age}, ended the saga" : "ended the saga";
                default: return person.IsWed ? age.ToString() : $"{age}, unwed";
            }
        }

        public static string MarkWord(TreeMark mark)
        {
            switch (mark)
            {
                case TreeMark.Heir: return "Heir";
                case TreeMark.CanGoDown: return "Can go down";
                case TreeMark.TooYoung: return "Too young";
                case TreeMark.MarriedIn: return "Married in";
                case TreeMark.Fell: return "Fell";
                case TreeMark.Died: return "Died";
                default: return "Ended the saga";
            }
        }

        public static (IconId icon, Color ink) MarkLook(TreeMark mark)
        {
            switch (mark)
            {
                case TreeMark.Heir: return (IconId.Crown, UiColors.Gold);
                case TreeMark.CanGoDown: return (IconId.Descend, UiColors.Gold);
                case TreeMark.TooYoung: return (IconId.Hourglass, UiColors.Parchment);
                case TreeMark.MarriedIn: return (IconId.Rings, UiColors.Parchment);
                case TreeMark.Fell: return (IconId.Skull, UiColors.Danger);
                case TreeMark.Died: return (IconId.Candle, UiColors.Parchment);
                default: return (IconId.Star, UiColors.Gold);
            }
        }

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
                var rt = UiKit.Rect(content, "Person", new Vector2(0, 1), Vector2.zero, new Vector2(SlotWidth - 8f, NodeHeight), new Vector2(0.5f, 1f));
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
                _portrait = _ui.Chrome.Portrait(_rt, "Portrait", top, new Vector2(0, -FaceSize * 0.5f), FaceSize);
                _mark = _ui.Chrome.Medallion(_rt, "Mark", top, new Vector2(-46, -FaceSize + 10f), 46, IconId.Skull, Palette.Hex(0x1A1422), UiColors.Danger);
                _name = _ui.Type.Text(_rt, "Name", "", TextStyle.BodyStrong, top, new Vector2(0, -FaceSize - 8f - 30f), new Vector2(SlotWidth - 12f, 60), TextAlignmentOptions.Bottom);
                _name.fontSize = 25;
                _name.textWrappingMode = TextWrappingModes.Normal;
                _name.overflowMode = TextOverflowModes.Overflow;
                _name.enableAutoSizing = true;
                _name.fontSizeMin = 15;
                _name.fontSizeMax = 25;
                _name.lineSpacing = -14f;
                _name.raycastTarget = false;
                _ui.Type.Shaded(_name);
                _line = _ui.Type.Text(_rt, "Line", "", TextStyle.Caption, top, new Vector2(0, -FaceSize - 8f - 60f - 16f), new Vector2(SlotWidth - 6f, 30));
                _line.fontSize = 20;
                _line.textWrappingMode = TextWrappingModes.NoWrap;
                _line.enableAutoSizing = true;
                _line.fontSizeMin = 13;
                _line.fontSizeMax = 20;
                _line.raycastTarget = false;
            }

            public void Bind(TreeNode node, Vector2 centre, Bloodline bloodline)
            {
                var person = node.Person;
                _person = person;
                gameObject.SetActive(true);
                // The portrait's centre sits on the layout point; the name and the line hang below it.
                _rt.anchoredPosition = centre + new Vector2(0, FaceSize * 0.5f);
                _rt.localScale = Vector3.one;
                Lexicon.Paint(_portrait, person);
                var mark = MarkOf(person, node.MarriedIn, bloodline);
                bool heir = mark == TreeMark.Heir;
                _portrait.SetGlow(heir ? UiColors.Gold : HeroLooks.Crest(person.Look), heir ? 0.75f : person.IsAlive ? 0.16f : 0f);
                _portrait.SetDim(person.IsAlive ? (mark == TreeMark.MarriedIn ? 0.78f : 1f) : 0.45f);
                _portrait.SetBadge(false);

                var (icon, ink) = MarkLook(mark);
                _mark.Set(icon, Palette.Hex(0x1A1422), ink);

                // At most two lines; a single long word shrinks rather than breaks.
                _name.text = person.Name;
                if (heir) _ui.Type.Gold(_name, glow: false);
                else _ui.Type.Solid(_name, mark == TreeMark.MarriedIn || !person.IsAlive ? TypeKit.Parchment : TypeKit.Ivory);

                _line.text = LineOf(person, node.MarriedIn, bloodline);
                _line.color = heir ? UiColors.Gold : mark == TreeMark.Fell ? UiColors.Danger.WithAlpha(0.9f) : person.IsAlive && mark != TreeMark.MarriedIn ? TypeKit.Parchment : TypeKit.Faint;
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
