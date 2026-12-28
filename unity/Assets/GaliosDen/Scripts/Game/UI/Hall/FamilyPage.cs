using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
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
    /// The family tree: one row a generation, labelled with its number and
    /// the years its people were born (the label stays at the left edge while
    /// the tree scrolls). A couple is one line between two faces; their
    /// children hang from its middle on square elbows. Every person shows a
    /// mark for their state, their name on at most two lines and one short
    /// line; people who married in are drawn smaller and dimmer than the
    /// blood, a cousin of a cadet branch carries a small shield, everyone of
    /// the blood their class. The heir stands on a framed plate at the end of
    /// a thicker gold line, their own descent. A header sums the house up, a
    /// legend names the marks. Where there is more tree than view it fades
    /// out at the edges.
    ///
    /// Three views (unity/DESIGN.md, "The family at scale"): LIVING (the
    /// default: the living, the line down to the heir and whoever joins
    /// them), LINE (the heir's own line) and ALL. In LIVING and LINE the
    /// children who left no one the view keeps fold into one stub ("+7")
    /// that opens on a tap, and the generations above the eldest living fold
    /// into a short strip at the top (one row a generation, the forebears
    /// who carried the house in gold) that opens on a tap. FIND lists
    /// everyone alive; a tap goes to them. It pans, pinches and zooms
    /// (buttons too), fits the current view (FIT ALL), finds the heir and
    /// opens on the heir at life size, where nothing is smaller than the
    /// game's reading size. The layout comes from <see cref="FamilyTreeLayout"/>;
    /// only the nodes and lines inside the view are built (a small pool).
    /// Tap anyone for their story card.
    /// </summary>
    public sealed class FamilyPage : HallPage
    {
        /// <summary>Width of one slot of the layout, in canvas units.</summary>
        public const float SlotWidth = 212f;

        /// <summary>Height of one generation row.</summary>
        public const float RowHeight = 352f;

        public const float MinZoom = 0.2f;
        public const float MaxZoom = 1.3f;
        private const float ZoomStep = 1.3f;

        private const float PadX = 128f;
        private const float PadTop = 30f;

        /// <summary>Room under the last row, clear of the view's soft edge.</summary>
        private const float PadBottom = 44f;
        public const float FaceSize = 120f;

        /// <summary>A face of someone who married in: smaller than the blood's.</summary>
        public const float SpouseFace = 98f;

        /// <summary>The smallest name and line drawn at life size, in canvas units: the kit's reading size.</summary>
        public const float NameFloor = UiSpace.MinText;

        public const float LineFloor = UiSpace.MinText;

        /// <summary>A face's centre below its row's top.</summary>
        private const float FaceY = 118f;

        /// <summary>Where the bar over a couple's children runs, below the parents' row top.</summary>
        private const float BarY = 324f;

        private const float Line = 6f;

        /// <summary>The line of descent down to the heir: thicker than the others, and gold.</summary>
        private const float SpineLine = 10f;

        // Under a face: a gap, the name on one line (two for a name of two words), then the short line,
        // which wraps to a second one in the languages that need it.
        private const float NameTop = FaceSize + 8f;
        private const float NameLine = 40f;
        private const float LineLine = 35f;
        public const float NodeHeight = NameTop + NameLine + LineLine * 2f + 8f;

        /// <summary>How far the tree fades out at the view's edges instead of being cut.</summary>
        private const int SoftX = 44;
        private const int SoftY = 72;

        /// <summary>A pinned tag stays this far under the view's top, clear of its soft edge.</summary>
        private const float LabelInset = 26f;

        /// <summary>The tag with a generation's number and years.</summary>
        private const float LabelHeight = 46f;

        /// <summary>One line of the folded old generations at the top of the tree.</summary>
        private const float StripLine = 62f;

        /// <summary>Old generations shown one by one in the strip; older ones share one line.</summary>
        private const int StripRows = 4;

        /// <summary>One row of the legend: three marks a row, two rows.</summary>
        private const float LegendRow = 44f;

        /// <summary>Where the view chips' row sits under the legend (its middle).</summary>
        private const float ChipsTop = 250f;

        /// <summary>The view chips' height: 44 pt on a 390-wide phone.</summary>
        // 130 units: 44 pt even at 390x664, where a unit is about 0.344 pt.
        private const float ChipHeight = 130f;
        private const float ChipGap = UiSpace.Gap;

        /// <summary>LIVING, LINE, ALL and FIND: 948 across with their gaps. LIVING is the long word in every language.</summary>
        private static readonly float[] ChipWidths = { 246f, 196f, 196f, 262f };

        /// <summary>The buttons under the tree, as wide together as the chips over it.</summary>
        private const float FootHeight = 112f;
        private const float FootMiddle = 72f;

        /// <summary>The strip is one tap target, never shorter than 44 pt.</summary>
        private const float StripMin = 124f;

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
        private CarvedButton _findLiving;
        private readonly CarvedButton[] _viewChips = new CarvedButton[3];
        private HeirCard _card;
        private LivingSheet _living;
        private bool _built;
        private FamilyTreeLayout _layout;
        private float _scale = 1f;
        private float _originX = PadX;
        private float _pinch;
        private TreeView _view = TreeView.Living;
        private readonly HashSet<int> _opened = new HashSet<int>();
        private bool _oldOpen;
        private float _stripUnits;
        private float _stripHeight;
        private float _tagRoom;
        private RectTransform _strip;
        private readonly List<StripLineView> _stripLines = new List<StripLineView>();
        private readonly Dictionary<int, int> _indexOfPerson = new Dictionary<int, int>();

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

        /// <summary>Second-rank words on obsidian (the dead, who married in): quieter than parchment, still easy to read.</summary>
        private static readonly Color Quiet = Palette.Hex(0xB0A48F);
        private static readonly Color FellInk = Palette.Hex(0xF07A78);
        private static readonly Color LiveLine = Palette.Hex(0x8C6A32);
        private static readonly Color DeadLine = Palette.Hex(0x54463A);
        private static readonly Color SpineGold = Palette.Hex(0xE0A93E);

        private readonly HashSet<int> _forebears = new HashSet<int>();
        private RectTransform _heirPlate;
        private RectMask2D _soft;
        private TextMeshProUGUI _measure;

        private struct Segment
        {
            public Rect Box;
            public bool Alive;

            /// <summary>A couple wed within the house: drawn gold (unity/DESIGN.md, "Family choices").</summary>
            public bool House;

            /// <summary>Part of the line of descent down to the heir, laid over the plain lines.</summary>
            public bool Spine;
        }

        private sealed class RowLabel
        {
            public RectTransform Rect;
            public Image Back;
            public Image Trim;
            public TextMeshProUGUI Text;
        }

        private sealed class StripLineView
        {
            public RectTransform Rect;
            public Image Back;
            public TextMeshProUGUI Gen;
            public TextMeshProUGUI Names;
            public TextMeshProUGUI Count;
        }

        /// <summary>Generation rows drawn.</summary>
        public int RowCount => _layout?.Rows ?? 0;

        /// <summary>Nodes in the current view (people and folded branches).</summary>
        public int NodeCount => _layout?.Nodes.Count ?? 0;

        /// <summary>How many nodes are built right now (only those in view).</summary>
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

        /// <summary>The view shown: LIVING, LINE or ALL.</summary>
        public TreeView View => _view;

        /// <summary>Whether the old generations' strip is open (drawn as rows).</summary>
        public bool OldRowsOpen => _oldOpen;

        /// <summary>The strip of folded old generations, or null when nothing is folded (tests).</summary>
        public RectTransform Strip => _strip != null && _strip.gameObject.activeSelf ? _strip : null;

        /// <summary>The header's two lines (tests read them).</summary>
        public string SummaryText => _summary.text + "\n" + _heirLine.text;

        /// <summary>The legend (layout tests).</summary>
        public RectTransform Legend => _legend;

        /// <summary>FIND's list of the living (tests).</summary>
        public LivingSheet Living => _living;

        /// <summary>The view chips and FIND (layout tests).</summary>
        public IEnumerable<CarvedButton> Chips
        {
            get
            {
                foreach (var chip in _viewChips) yield return chip;
                yield return _findLiving;
            }
        }

        /// <summary>The tree's lines, as boxes in content units (tests check the elbows).</summary>
        public IEnumerable<Rect> Segments
        {
            get
            {
                foreach (var segment in _segments)
                {
                    if (!segment.Spine) yield return segment.Box;
                }
            }
        }

        /// <summary>The chronicle button in the corner opens the sheet.</summary>
        public event Action ChronicleRequested;

        protected override void Build()
        {
            var top = new Vector2(0.5f, 1f);
            _summary = Ui.Type.Text(Root, "Summary", "", TextStyle.Caption, top, new Vector2(0, -20), new Vector2(960, 40));
            _summary.color = TypeKit.Parchment;
            _summary.fontSize = 30;
            _summary.textWrappingMode = TextWrappingModes.NoWrap;
            // Only a very old house in a long language shrinks at all.
            _summary.enableAutoSizing = true;
            _summary.fontSizeMin = 26;
            _summary.fontSizeMax = 30;
            _heirLine = Ui.Type.Text(Root, "HeirLine", "", TextStyle.BodyStrong, top, new Vector2(0, -61), new Vector2(960, 40));
            _heirLine.color = UiColors.Gold;
            _heirLine.fontSize = 32;
            _heirLine.textWrappingMode = TextWrappingModes.NoWrap;
            _heirLine.enableAutoSizing = true;
            _heirLine.fontSizeMin = 28;
            _heirLine.fontSizeMax = 32;
            BuildLegend();
            BuildChips();

            _scroll = UiKit.Scroll(Root, "Tree", new Vector4(0, FootMiddle + FootHeight * 0.5f + UiSpace.S, 0, ChipsTop + ChipHeight * 0.5f + UiSpace.Xs), out _content);
            _scroll.horizontal = true;
            _scroll.vertical = true;
            _viewport = (RectTransform)_scroll.transform;
            _content.anchorMin = _content.anchorMax = new Vector2(0, 1);
            _content.pivot = new Vector2(0, 1);
            _scroll.onValueChanged.AddListener(_ => Cull());
            // The tree goes on past the view: it fades out at the edges rather than being cut through a face.
            _soft = _viewport.GetComponent<RectMask2D>();
            BuildHeirPlate();
            BuildStrip();
            _measure = Ui.Type.Text(Root, "Measure", "", TextStyle.Caption, top, Vector2.zero, new Vector2(10, 10));
            _measure.fontSize = LineFloor;
            _measure.gameObject.SetActive(false);

            // One row, as wide as the chips: the family record, the zoom, the way back to the heir.
            var bottom = new Vector2(0.5f, 0f);
            const float chronicle = 260f, step = 100f, fit = 204f, find = 220f;
            float left = -(chronicle + step * 2f + fit + find + UiSpace.Gap * 4f) * 0.5f;
            Vector2 At(float width)
            {
                var at = new Vector2(left + width * 0.5f, FootMiddle);
                left += width + UiSpace.Gap;
                return at;
            }

            _chronicleButton = Ui.Chrome.Button(Root, "Chronicle", "CHRONICLE", bottom, At(chronicle), new Vector2(chronicle, FootHeight), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                ChronicleRequested?.Invoke();
            });
            _zoomOut = Ui.Chrome.Button(Root, "ZoomOut", "–", bottom, At(step), new Vector2(step, FootHeight), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                ZoomBy(1f / ZoomStep);
            });
            _zoomIn = Ui.Chrome.Button(Root, "ZoomIn", "+", bottom, At(step), new Vector2(step, FootHeight), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                ZoomBy(ZoomStep);
            });
            _zoom = Ui.Chrome.Button(Root, "Zoom", "FIT ALL", bottom, At(fit), new Vector2(fit, FootHeight), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                SetZoom(!ZoomedOut);
            });
            _find = Ui.Chrome.Button(Root, "FindHeir", "HEIR", bottom, At(find), new Vector2(find, FootHeight), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                FocusOn(Family?.Bloodline.Current, true);
            }, IconId.Crown);
            CarvedButton.SameSize(_chronicleButton, _zoom, _find);
            _card = HeirCard.Create(Ui);
            _living = LivingSheet.Create(Ui);
            _built = true;
        }

        /// <summary>The framed plate behind the heir's face and name: the one person the page is about.</summary>
        private void BuildHeirPlate()
        {
            _heirPlate = UiKit.Rect(_content, "HeirPlate", new Vector2(0, 1), Vector2.zero, new Vector2(SlotWidth - 8f, NodeHeight), new Vector2(0.5f, 1f));
            var mid = new Vector2(0.5f, 0.5f);
            var fill = Ui.Chrome.Sprite(_heirPlate, "Fill", UiArt.FillSmall, mid, Vector2.zero, Vector2.zero, Palette.Hex(0x4A3A22).WithAlpha(0.55f), true);
            fill.raycastTarget = false;
            Chrome.Stretch(fill.rectTransform, 0f);
            var trim = Ui.Chrome.Sprite(_heirPlate, "Trim", UiArt.TrimSmall, mid, Vector2.zero, Vector2.zero, UiColors.Gold.WithAlpha(0.8f), true);
            trim.raycastTarget = false;
            Chrome.Stretch(trim.rectTransform, 4f);
            _heirPlate.gameObject.SetActive(false);
        }

        /// <summary>LIVING · LINE · ALL on the left, FIND on the right, one row under the legend.</summary>
        private void BuildChips()
        {
            var top = new Vector2(0.5f, 1f);
            var views = new[] { TreeView.Living, TreeView.Line, TreeView.All };
            float left = -ChipGap * 1.5f;
            foreach (float width in ChipWidths) left -= width * 0.5f;
            for (int i = 0; i < views.Length; i++)
            {
                var view = views[i];
                _viewChips[i] = Ui.Chrome.Button(Root, "View" + view, ViewWord(view), top, new Vector2(left + ChipWidths[i] * 0.5f, -ChipsTop), new Vector2(ChipWidths[i], ChipHeight), ButtonKind.Secondary, () =>
                {
                    Ui.Play(UiCue.Tab);
                    SetView(view);
                });
                left += ChipWidths[i] + ChipGap;
            }

            float find = ChipWidths[views.Length];
            _findLiving = Ui.Chrome.Button(Root, "FindLiving", "FIND", top, new Vector2(left + find * 0.5f, -ChipsTop), new Vector2(find, ChipHeight), ButtonKind.Secondary, () =>
            {
                Ui.Play(UiCue.Click);
                OpenFind();
            }, IconId.Eye);
            CarvedButton.SameSize(_viewChips[0], _viewChips[1], _viewChips[2], _findLiving);
        }

        public static string ViewWord(TreeView view)
        {
            switch (view)
            {
                case TreeView.Living: return "LIVING";
                case TreeView.Line: return "LINEAGE"; // not "LINE": that is the straight sigil, another word in most languages
                default: return "ALL";
            }
        }

        /// <summary>The marks and their words, three to a row in even columns, centred under the header; scaled down if a narrow screen needs it.</summary>
        private void BuildLegend()
        {
            const int columns = 3;
            const float medal = 38f, word = medal + 12f, gap = 48f;
            _legend = UiKit.Rect(Root, "Legend", new Vector2(0.5f, 1f), new Vector2(0, -132), new Vector2(960, LegendRow * 2f));
            var marks = new[] { TreeMark.Heir, TreeMark.CanGoDown, TreeMark.TooYoung, TreeMark.MarriedIn, TreeMark.Fell, TreeMark.Died };
            var items = new List<RectTransform>();
            var widths = new float[columns];
            for (int i = 0; i < marks.Length; i++)
            {
                var item = UiKit.Rect(_legend, "Key " + marks[i], new Vector2(0, 1), Vector2.zero, new Vector2(10, LegendRow), new Vector2(0, 1));
                var (icon, ink) = MarkLook(marks[i]);
                var disc = Ui.Chrome.Medallion(item, "Mark", new Vector2(0, 0.5f), new Vector2(medal * 0.5f, 0), medal, icon, Palette.Hex(0x1A1422), ink);
                foreach (var graphic in disc.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
                var text = Ui.Type.Text(item, "Word", MarkWord(marks[i]), TextStyle.Caption, new Vector2(0, 0.5f), Vector2.zero, new Vector2(200, 40), TextAlignmentOptions.Left);
                text.fontSize = LineFloor;
                text.color = TypeKit.Parchment;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.raycastTarget = false;
                float w = TextPipe.Preferred(text, text.text).x + 4f;
                text.rectTransform.sizeDelta = new Vector2(w, 40);
                text.rectTransform.anchoredPosition = new Vector2(word + w * 0.5f, 0);
                item.sizeDelta = new Vector2(word + w, LegendRow);
                widths[i % columns] = Mathf.Max(widths[i % columns], word + w);
                items.Add(item);
            }

            for (int i = 0; i < items.Count; i++)
            {
                float x = 0f;
                for (int c = 0; c < i % columns; c++) x += widths[c] + gap;
                items[i].anchoredPosition = new Vector2(x, -(i / columns) * LegendRow);
            }

            float sum = gap * (columns - 1);
            foreach (float w in widths) sum += w;
            _legend.sizeDelta = new Vector2(sum, LegendRow * 2f);
            float fit = 960f / sum;
            if (fit < 1f) _legend.localScale = new Vector3(fit, fit, 1f);
        }

        public override void Refresh()
        {
            if (Family == null || !_built) return;
            var bloodline = Family.Bloodline;
            _layout = FamilyTreeLayout.Of(bloodline, _view, _opened, _oldOpen);
            int fell = 0, died = 0, living = 0;
            foreach (var person in bloodline.All)
            {
                if (person.Fate == HeirFate.Fell) fell++;
                else if (!person.IsAlive) died++;
                if (person.IsAlive) living++;
            }

            int rows = bloodline.Generations - LineageTuning.FirstGeneration + 1;
            string generations = rows == 1 ? "1 generation" : rows + " generations";
            string dead = fell > 0 && died > 0 ? $"{fell} fell, {died} died" : fell > 0 ? $"{fell} fell" : died > 0 ? $"{died} died" : "no one lost yet";
            _summary.text = $"Year {bloodline.Year}  ·  {generations}  ·  {living} living  ·  {dead}";
            var heir = bloodline.Current;
            int ready = bloodline.Candidates().Count;
            string heirText = heir != null && heir.IsAlive ? $"Heir: {heir.Name}, {bloodline.AgeOf(heir)}" : "No heir chosen";
            _heirLine.text = heirText + "  ·  " + (ready == 0 ? "no one can go down" : ready == 1 ? "1 can go down" : ready + " can go down");
            for (int i = 0; i < _viewChips.Length; i++) _viewChips[i].SetSelected((TreeView)i == _view);

            Relayout();
            if (_layout.FoldedRows.Count > 0 || _layout.PeopleInStubs > 0) TeachOnce(LessonCatalog.For(FamilyLesson.TreeViews), _viewChips[0].Rect);
            else if (AnyMark(bloodline)) TeachOnce(LessonCatalog.For(FamilyLesson.Marks), null);
            else if (AnyLessonPair(bloodline)) TeachOnce(LessonCatalog.For(FamilyLesson.Training), null);
        }

        private static bool AnyMark(Bloodline bloodline)
        {
            foreach (var person in bloodline.Living)
            {
                if (bloodline.MarksOf(person).Count > 0) return true;
            }

            return false;
        }

        /// <summary>Someone could teach someone now (the Training lesson's moment).</summary>
        private static bool AnyLessonPair(Bloodline bloodline)
        {
            bool teacher = false, pupil = false;
            foreach (var person in bloodline.Living)
            {
                teacher |= bloodline.CanTeach(person) && bloodline.PupilOf(person) == null;
                pupil |= bloodline.CanLearn(person);
            }

            return teacher && pupil;
        }

        /// <summary>Content size, centring, strip, lines and row labels for the current zoom; rebinds what is shown.</summary>
        private void Relayout()
        {
            if (_layout == null) return;
            var view = ViewSize();
            _indexOfPerson.Clear();
            for (int i = 0; i < _layout.Nodes.Count; i++)
            {
                if (!_layout.Nodes[i].IsStub) _indexOfPerson[_layout.Nodes[i].Person.Id] = i;
            }

            int lines = Mathf.Min(_layout.FoldedRows.Count, StripRows + 1);
            // The strip and the tags are drawn larger as the tree shrinks, so they stay readable: the rows make room for them.
            _stripUnits = lines == 0 ? 0f : Mathf.Max(lines * StripLine + 20f, StripMin) + 10f;
            _tagRoom = Mathf.Clamp(LabelHeight * TagScale - 50f, 0f, MostTagRoom);
            _stripHeight = _stripUnits * StripScale + _tagRoom;
            float treeWidth = TreeWidth();
            float roomWidth = view.x / _scale;
            _originX = PadX + Mathf.Max(0f, (roomWidth - treeWidth) * 0.5f);
            float width = Mathf.Max(treeWidth, roomWidth);
            float height = TreeHeight();
            _content.sizeDelta = new Vector2(width, Mathf.Max(height, view.y / _scale));
            _content.localScale = new Vector3(_scale, _scale, 1f);
            // Soft edges only where there is more tree past them.
            bool wide = _content.sizeDelta.x * _scale > view.x + 1f, tall = _content.sizeDelta.y * _scale > view.y + 1f;
            _soft.softness = new Vector2Int(wide ? SoftX : 0, tall ? SoftY : 0);
            BuildSegments();
            BuildRowMarks();
            PlaceHeirPlate();
            FillStrip();
            ReleaseAll();
            Cull();
        }

        private const float PlatePad = 16f;

        private void PlaceHeirPlate()
        {
            var heir = Family?.Bloodline.Current;
            var node = heir != null && heir.IsAlive ? _layout.NodeOf(heir.Id) : null;
            _heirPlate.gameObject.SetActive(node != null);
            if (node == null) return;
            _heirPlate.anchoredPosition = NodePosition(node.X, node.Row) + new Vector2(0, FaceSize * 0.5f + PlatePad);
            _heirPlate.sizeDelta = new Vector2(SlotWidth - 8f, PlatePad + FaceSize * 0.5f + UnderWords(node) + PlatePad * 0.5f);
        }

        private float TreeWidth() => PadX * 2f + (float)Math.Max(0, _layout.Width - 1) * SlotWidth;

        private const float MostStripScale = 1.6f;
        private const float MostTagRoom = 62f;

        /// <summary>How much the strip of old generations is enlarged against the zoom.</summary>
        private float StripScale => Mathf.Min(1f / Mathf.Max(0.01f, _scale), MostStripScale);

        /// <summary>How much the generations' tags are enlarged against the zoom.</summary>
        private float TagScale => Mathf.Min(1f / Mathf.Max(0.01f, _scale), 2.4f);

        /// <summary>Where a generation's tag rests: over its row, in the gap under the row above when it is enlarged.</summary>
        private float TagTop(int row) => RowTop(row) - 2f + _tagRoom;

        private float TreeHeight() => PadTop + _stripHeight + _layout.Rows * RowHeight + PadBottom;

        // ---------- Views and folds ----------

        /// <summary>Shows LIVING, LINE or ALL, every fold closed again, on the heir.</summary>
        public void SetView(TreeView view)
        {
            _view = view;
            _opened.Clear();
            _oldOpen = false;
            Refresh();
            FocusOn(Family?.Bloodline.Current, false);
        }

        /// <summary>Opens the folded children of <paramref name="parentId"/> (a stub's tap), keeping the stub's place in view.</summary>
        public void OpenStub(int parentId)
        {
            if (_layout == null) return;
            var stub = _layout.StubOf(parentId);
            if (stub == null) return;
            var before = NodePosition(stub.X, stub.Row) * _scale + (Vector2)_content.anchoredPosition;
            _opened.Add(parentId);
            Refresh();
            // The eldest folded child now stands where the stub was.
            var node = _layout.NodeOf(stub.Person.Id);
            if (node == null) return;
            var after = NodePosition(node.X, node.Row) * _scale;
            _scroll.velocity = Vector2.zero;
            _content.anchoredPosition = Clamp(before - after);
            Cull();
            if (_shownNodes.TryGetValue(_indexOfPerson[node.Person.Id], out var view)) view.Pop(0.05f);
        }

        /// <summary>Opens the old generations folded in the strip: the whole house above the living, from the top.</summary>
        public void OpenOldRows()
        {
            if (_layout == null || _layout.FoldedRows.Count == 0) return;
            _oldOpen = true;
            Refresh();
            _scroll.velocity = Vector2.zero;
            _content.anchoredPosition = Clamp(new Vector2(_content.anchoredPosition.x, 0f));
            Cull();
        }

        /// <summary>FIND: the living in one list; a tap goes to them.</summary>
        public void OpenFind()
        {
            if (Family == null) return;
            _living.Show(Family.Bloodline, LivingInOrder(Family.Bloodline), GoTo);
        }

        /// <summary>The living, eldest of the blood first, each spouse after their partner.</summary>
        public static List<Heir> LivingInOrder(Bloodline bloodline)
        {
            var blood = new List<Heir>();
            foreach (var person in bloodline.All)
            {
                if (person.IsAlive && person.IsBlood) blood.Add(person);
            }

            blood.Sort((a, b) => a.BirthYear != b.BirthYear ? a.BirthYear.CompareTo(b.BirthYear) : a.Id.CompareTo(b.Id));
            var list = new List<Heir>();
            var listed = new HashSet<int>();
            foreach (var person in blood)
            {
                list.Add(person);
                listed.Add(person.Id);
                var spouse = bloodline.SpouseOf(person);
                if (spouse != null && spouse.IsAlive && !spouse.IsBlood && listed.Add(spouse.Id)) list.Add(spouse);
            }

            // A widow or widower who married in, their partner gone.
            foreach (var person in bloodline.All)
            {
                if (person.IsAlive && !person.IsBlood && listed.Add(person.Id)) list.Add(person);
            }

            return list;
        }

        /// <summary>Takes the tree to a person: shown at once if the view folds them, centred, popped.</summary>
        public void GoTo(Heir person)
        {
            if (person == null || _layout == null) return;
            if (_layout.NodeOf(person.Id) == null)
            {
                _view = TreeView.Living;
                _opened.Clear();
                _oldOpen = false;
                Refresh();
                if (_layout.NodeOf(person.Id) == null)
                {
                    _view = TreeView.All;
                    Refresh();
                }
            }

            if (ZoomedOut)
            {
                _scale = 1f;
                Relayout();
                UpdateZoomButtons();
            }

            FocusOn(person, false);
            if (_indexOfPerson.TryGetValue(person.Id, out int index) && _shownNodes.TryGetValue(index, out var view)) view.Pop(0.05f);
        }

        // ---------- Geometry ----------

        private float RowTop(int row) => -(PadTop + _stripHeight + row * RowHeight);

        /// <summary>A face's centre in content units (y down is negative).</summary>
        public Vector2 NodePosition(double x, int row) => new Vector2(_originX + (float)x * SlotWidth, RowTop(row) - FaceY);

        /// <summary>A node's whole box (face, name and line) in content units (tests check overlaps).</summary>
        public Rect NodeBox(TreeNode node)
        {
            var p = NodePosition(node.X, node.Row);
            float w = SlotWidth - 12f;
            return new Rect(p.x - w * 0.5f, p.y + FaceSize * 0.5f - NodeHeight, w, NodeHeight);
        }

        /// <summary>A node's face (or a stub's disc) in content units (tests check no line runs through it).</summary>
        public Rect FaceBox(TreeNode node)
        {
            var p = NodePosition(node.X, node.Row);
            float size = node.IsStub ? StubSize : node.MarriedIn ? SpouseFace : FaceSize;
            return new Rect(p.x - size * 0.5f, p.y - size * 0.5f, size, size);
        }

        private const float StubSize = 96f;

        /// <summary>
        /// One couple line per marriage, from face to face. Each family's
        /// children hang from one stem (the couple line's middle, or under a
        /// lone parent's face) on one bar over them, with a drop to each face.
        /// </summary>
        private void BuildSegments()
        {
            _segments.Clear();
            _forebears.Clear();
            var heir = Family?.Bloodline.Current;
            for (var at = heir; at != null && _forebears.Add(at.Id);) at = Family.Bloodline.ParentOf(at);
            var families = new Dictionary<(double, int), (float min, float max, bool alive, bool couple)>();
            var spine = new Dictionary<(double, int), float>();
            foreach (var link in _layout.Links)
            {
                var from = NodePosition(link.FromX, link.FromRow);
                var to = NodePosition(link.ToX, link.ToRow);
                if (link.Kind == TreeLinkKind.Couple)
                {
                    var partner = ChildAt(link.FromX, link.FromRow);
                    bool house = partner != null && !partner.IsStub && partner.Person != null && partner.Person.Match == MatchKind.House;
                    AddSegment(from.x + FaceSize * 0.5f, from.y, to.x - SpouseFace * 0.5f, to.y, link.Alive, house);
                    continue;
                }

                float bar = RowTop(link.FromRow) - BarY;
                // Down to the top of the child's face (a stub's disc is smaller).
                var child = ChildAt(link.ToX, link.ToRow);
                float half = child != null && child.IsStub ? StubSize * 0.5f : FaceSize * 0.5f;
                AddSegment(to.x, bar, to.x, to.y + half, link.Alive);
                var key = (link.FromX, link.FromRow);
                if (child != null && !child.IsStub && child.Person != null && _forebears.Contains(child.Person.Id)) spine[key] = to.x;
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
                float stemTop = couple ? from.y : from.y - UnderWords(ChildAt(pair.Key.Item1, pair.Key.Item2));
                AddSegment(from.x, stemTop, from.x, bar, alive);
                AddSegment(Mathf.Min(min, from.x), bar, Mathf.Max(max, from.x), bar, alive);
            }

            // The heir's own descent, gold over the plain lines: stem, along the bar, down to the face.
            foreach (var pair in spine)
            {
                var from = NodePosition(pair.Key.Item1, pair.Key.Item2);
                float bar = RowTop(pair.Key.Item2) - BarY;
                float childTop = RowTop(pair.Key.Item2 + 1) - FaceY + FaceSize * 0.5f;
                float stemTop = families[pair.Key].couple ? from.y : from.y - UnderWords(ChildAt(pair.Key.Item1, pair.Key.Item2));
                AddSpine(from.x, stemTop, from.x, bar);
                AddSpine(from.x, bar, pair.Value, bar);
                AddSpine(pair.Value, bar, pair.Value, childTop);
            }
        }

        /// <summary>From a lone parent's face down to clear under their name and line (one line or two).</summary>
        private float UnderWords(TreeNode node)
        {
            float under = FaceSize * 0.5f + NameTop - FaceSize + NameLine + LineLine + 8f;
            if (node == null || node.IsStub || node.Person == null) return under;
            string line = LineOf(node.Person, node.MarriedIn, Family.Bloodline);
            return TextPipe.Preferred(_measure, line).x > SlotWidth - 10f ? under + LineLine : under;
        }

        private void AddSpine(float x0, float y0, float x1, float y1)
        {
            float w = Mathf.Abs(x1 - x0);
            float h = Mathf.Abs(y1 - y0);
            if (w < 0.5f && h < 0.5f) return;
            var box = new Rect(Mathf.Min(x0, x1) - SpineLine * 0.5f, Mathf.Min(y0, y1) - SpineLine * 0.5f, w + SpineLine, h + SpineLine);
            _segments.Add(new Segment { Box = box, Alive = true, Spine = true });
        }

        private TreeNode ChildAt(double x, int row)
        {
            foreach (var node in _layout.Nodes)
            {
                if (node.Row == row && Math.Abs(node.X - x) < 1e-6) return node;
            }

            return null;
        }

        private void AddSegment(float x0, float y0, float x1, float y1, bool alive, bool house = false)
        {
            float xMin = Mathf.Min(x0, x1) - Line * 0.5f;
            float yMin = Mathf.Min(y0, y1) - Line * 0.5f;
            float w = Mathf.Abs(x1 - x0) + Line;
            float h = Mathf.Abs(y1 - y0) + Line;
            if (w <= Line && h <= Line) return;
            _segments.Add(new Segment { Box = new Rect(xMin, yMin, w, h), Alive = alive, House = house });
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
                if (node.IsStub) continue;
                first[node.Row] = Math.Min(first[node.Row], node.Person.BirthYear);
                last[node.Row] = Math.Max(last[node.Row], node.Person.BirthYear);
            }

            for (int row = 0; row < Mathf.Max(_layout.Rows, _rowLabels.Count); row++)
            {
                if (row >= _rowLabels.Count)
                {
                    var mark = Ui.Chrome.Sprite(_content, "RowLine", UiArt.Pill, new Vector2(0, 1), Vector2.zero, new Vector2(10, 2), UiColors.Gold.WithAlpha(0.2f), true);
                    mark.raycastTarget = false;
                    _rowMarks.Add(mark);
                    var rt = UiKit.Rect(_content, "Gen", new Vector2(0, 1), Vector2.zero, new Vector2(300, LabelHeight), new Vector2(0, 1));
                    var back = Ui.Chrome.Sprite(rt, "Back", UiArt.Pill, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, LabelHeight), Palette.Hex(0x1A1422), true);
                    back.raycastTarget = false;
                    var trim = Ui.Chrome.Sprite(rt, "Trim", UiArt.TrimPill, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, LabelHeight), UiColors.Gold.WithAlpha(0.4f), true);
                    trim.raycastTarget = false;
                    var text = Ui.Type.Text(rt, "Text", "", TextStyle.Label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 36));
                    text.color = UiColors.Gold;
                    text.fontSize = LineFloor;
                    text.characterSpacing = 2f;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.raycastTarget = false;
                    _rowLabels.Add(new RowLabel { Rect = rt, Back = back, Trim = trim, Text = text });
                }

                bool on = row < _layout.Rows;
                _rowLabels[row].Rect.gameObject.SetActive(on);
                _rowMarks[row].gameObject.SetActive(on);
                if (!on) continue;
                var label = _rowLabels[row];
                string born = first[row] == int.MaxValue ? string.Empty : "  ·  " + Born(first[row], last[row]);
                label.Text.text = $"GEN {Lexicon.Roman(_layout.FirstRow + row + 1)}{born}";
                float w = TextPipe.Preferred(label.Text, label.Text.text).x + 44f;
                label.Rect.sizeDelta = new Vector2(w, LabelHeight);
                label.Back.rectTransform.sizeDelta = new Vector2(w, LabelHeight);
                label.Trim.rectTransform.sizeDelta = new Vector2(w, LabelHeight);
                label.Text.rectTransform.sizeDelta = new Vector2(w, 36);
                _rowMarks[row].rectTransform.pivot = new Vector2(0, 0.5f);
                _rowMarks[row].rectTransform.anchoredPosition = new Vector2(20f, TagTop(row) - LabelHeight * TagScale * 0.5f);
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

        /// <summary>Keeps each generation's label (and the strip) at the view's left edge (a label also at the view's top while its row is half scrolled away), readable at any zoom.</summary>
        private void PinRowLabels()
        {
            if (_layout == null) return;
            float scale = Mathf.Max(0.01f, _scale);
            float left = -_content.anchoredPosition.x / scale;
            float top = -_content.anchoredPosition.y / scale - LabelInset / scale;
            float counter = TagScale;
            for (int row = 0; row < _layout.Rows && row < _rowLabels.Count; row++)
            {
                var rt = _rowLabels[row].Rect;
                rt.localScale = new Vector3(counter, counter, 1f);
                float y = Mathf.Max(Mathf.Min(TagTop(row), top), TagTop(row) - RowHeight + (LabelHeight + 8f) * counter);
                rt.anchoredPosition = new Vector2(left + 20f / scale, y);
                // Pushed up by the next row's tag it would only smear in the soft edge: it steps aside.
                bool gone = y > top + LabelHeight * 0.3f * counter && row < _layout.Rows - 1;
                if (rt.gameObject.activeSelf == gone) rt.gameObject.SetActive(!gone);
                rt.SetAsLastSibling();
            }

            if (_strip != null && _strip.gameObject.activeSelf)
            {
                float stripCounter = StripScale;
                _strip.localScale = new Vector3(stripCounter, stripCounter, 1f);
                // On screen the strip is width × counter × zoom: keep that to the window less its margins.
                float view = ((RectTransform)_scroll.transform).rect.width;
                float onScreen = Mathf.Max(400f, (view > 0f ? view : 980f) - 24f);
                _strip.sizeDelta = new Vector2(onScreen / Mathf.Max(0.01f, stripCounter * scale), _strip.sizeDelta.y);
                _strip.anchoredPosition = new Vector2(left + 12f / scale, -PadTop);
                _strip.SetAsLastSibling();
            }
        }

        // ---------- The strip of old generations ----------

        private void BuildStrip()
        {
            _strip = UiKit.Rect(_content, "Elders", new Vector2(0, 1), Vector2.zero, new Vector2(1040, 100), new Vector2(0, 1));
            var hit = UiKit.Image(_strip, null, new Color(0, 0, 0, 0), raycast: true);
            var button = _strip.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() =>
            {
                Ui.Play(UiCue.Click);
                OpenOldRows();
            });
            _strip.gameObject.SetActive(false);
        }

        /// <summary>
        /// The folded old generations, one short line each: "GEN IX", the
        /// forebears who carried the house in gold, and "+N" people. More than
        /// <see cref="StripRows"/> share one first line ("GEN I–VIII").
        /// </summary>
        private void FillStrip()
        {
            var rows = _layout.FoldedRows;
            bool on = rows.Count > 0;
            _strip.gameObject.SetActive(on);
            if (!on) return;
            var lines = new List<(string gen, string names, int people)>();
            int grouped = Mathf.Max(0, rows.Count - StripRows);
            if (grouped > 0)
            {
                int people = 0;
                for (int i = 0; i < grouped; i++) people += rows[i].People;
                string gen = grouped == 1 ? $"GEN {Lexicon.Roman(rows[0].Generation + 1)}" : Loc.Format("GEN {from}–{to}", ("from", Lexicon.Roman(rows[0].Generation + 1)), ("to", Lexicon.Roman(rows[grouped - 1].Generation + 1)));
                lines.Add((gen, string.Empty, people));
            }

            for (int i = grouped; i < rows.Count; i++)
            {
                var row = rows[i];
                var names = new List<string>();
                for (int n = 0; n < row.Carriers.Count && n < 2; n++) names.Add(row.Carriers[n].Name);
                string text = string.Join(", ", names);
                if (row.Carriers.Count > 2) text += " …";
                lines.Add(($"GEN {Lexicon.Roman(row.Generation + 1)}", text, row.People));
            }

            while (_stripLines.Count < lines.Count) _stripLines.Add(MakeStripLine(_stripLines.Count));
            // As wide as the tree's window less its margins, so the "+N" on the right stays on screen.
            float view = ((RectTransform)_scroll.transform).rect.width;
            float width = Mathf.Max(600f, (view > 0f ? view : 980f) - 24f);
            for (int i = 0; i < _stripLines.Count; i++)
            {
                var line = _stripLines[i];
                bool shown = i < lines.Count;
                line.Rect.gameObject.SetActive(shown);
                if (!shown) continue;
                var (gen, names, people) = lines[i];
                line.Rect.anchoredPosition = new Vector2(0, -12f - i * StripLine);
                line.Gen.text = gen;
                line.Names.text = names;
                line.Count.text = "+" + people;
            }

            _strip.sizeDelta = new Vector2(width, Mathf.Max(lines.Count * StripLine + 20f, StripMin));
        }

        private StripLineView MakeStripLine(int index)
        {
            var left = new Vector2(0, 1);
            // Each line spans the strip, whose width follows the tree's window (PinRowLabels).
            var rt = UiKit.Rect(_strip, "Line" + index, left, Vector2.zero, new Vector2(1000, StripLine - 8f), new Vector2(0, 1));
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.sizeDelta = new Vector2(0, StripLine - 8f);
            var back = Ui.Chrome.Sprite(rt, "Back", UiArt.Pill, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, StripLine - 8f), Palette.Hex(0x1A1422), true);
            back.rectTransform.anchorMin = new Vector2(0, 0.5f);
            back.rectTransform.anchorMax = new Vector2(1, 0.5f);
            back.rectTransform.sizeDelta = new Vector2(0, StripLine - 8f);
            back.raycastTarget = false;
            var mid = new Vector2(0, 0.5f);
            var gen = Ui.Type.Text(rt, "Gen", "", TextStyle.Label, mid, new Vector2(20, 0), new Vector2(250, 44), TextAlignmentOptions.Left);
            gen.rectTransform.pivot = new Vector2(0, 0.5f);
            gen.fontSize = LineFloor;
            gen.characterSpacing = 2f;
            gen.color = UiColors.Gold;
            gen.textWrappingMode = TextWrappingModes.NoWrap;
            gen.overflowMode = TextOverflowModes.Ellipsis;
            gen.raycastTarget = false;
            var names = Ui.Type.Text(rt, "Names", "", TextStyle.BodyStrong, mid, new Vector2(280, 0), new Vector2(500, 44), TextAlignmentOptions.Left);
            names.rectTransform.pivot = new Vector2(0, 0.5f);
            names.fontSize = 32;
            names.textWrappingMode = TextWrappingModes.NoWrap;
            names.overflowMode = TextOverflowModes.Ellipsis;
            names.raycastTarget = false;
            Ui.Type.Gold(names, glow: false);
            TextPipe.Keep(names);
            var count = Ui.Type.Text(rt, "Count", "", TextStyle.Caption, new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(130, 40), TextAlignmentOptions.Right);
            count.rectTransform.pivot = new Vector2(1, 0.5f);
            count.fontSize = LineFloor;
            count.color = TypeKit.Parchment;
            count.textWrappingMode = TextWrappingModes.NoWrap;
            count.raycastTarget = false;
            return new StripLineView { Rect = rt, Back = back, Gen = gen, Names = names, Count = count };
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
                _visible.Add(i);
            }

            _drop.Clear();
            foreach (var pair in _shownNodes)
            {
                if (!_visible.Contains(pair.Key)) _drop.Add(pair.Key);
            }

            foreach (int index in _drop)
            {
                var view0 = _shownNodes[index];
                _shownNodes.Remove(index);
                view0.Hide();
                _freeNodes.Add(view0);
            }

            var bloodline = Family.Bloodline;
            foreach (int index in _visible)
            {
                if (_shownNodes.ContainsKey(index)) continue;
                var node = nodes[index];
                var nodeView = TakeNode();
                nodeView.Bind(node, NodePosition(node.X, node.Row), bloodline);
                if (!node.IsStub && _fresh.Remove(node.Person.Id)) nodeView.Pop(0.5f);
                _shownNodes[index] = nodeView;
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

            bool fresh = false;
            foreach (int index in _visible)
            {
                if (_shownLines.ContainsKey(index)) continue;
                fresh = true;
                var line = TakeLine();
                var box = _segments[index].Box;
                line.rectTransform.anchoredPosition = new Vector2(box.xMin, box.yMax);
                line.rectTransform.sizeDelta = box.size;
                var segment = _segments[index];
                line.color = segment.Spine ? SpineGold : segment.House ? UiColors.Gold.WithAlpha(segment.Alive ? 1f : 0.5f)
                    : segment.Alive ? LiveLine : DeadLine;
                line.gameObject.SetActive(true);
                line.transform.SetAsFirstSibling();
                _shownLines[index] = line;
            }

            if (fresh)
            {
                // From the back: the generations' hairlines, the heir's plate, the lines with the heir's descent on top, the people.
                foreach (var pair in _shownLines)
                {
                    if (!_segments[pair.Key].Spine) pair.Value.transform.SetAsFirstSibling();
                }

                _heirPlate.SetAsFirstSibling();
                foreach (var mark in _rowMarks) mark.transform.SetAsFirstSibling();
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

            return TreeNodeView.Create(Ui, _content, OpenCard, OpenStub);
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

        /// <summary>The zoom at which the current view (folds and all) fits the screen (never above life size, never below <see cref="MinZoom"/>).</summary>
        public float FitScale
        {
            get
            {
                if (_layout == null) return 1f;
                var size = ViewSize();
                // Life size when it all fits; else room for the enlarged strip and tags (see Relayout).
                float rows = PadTop + _layout.Rows * RowHeight + PadBottom;
                if (size.x >= TreeWidth() && size.y >= rows + _stripUnits) return 1f;
                float tall = (size.y - _stripUnits) / (rows + MostTagRoom);
                if (tall < 1f / MostStripScale) tall = size.y / (rows + MostTagRoom + _stripUnits * MostStripScale);
                return Mathf.Clamp(Mathf.Min(size.x / TreeWidth(), tall), MinZoom, 1f);
            }
        }

        /// <summary>Fits the current view in the screen, or goes back to life size on the heir.</summary>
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
            float treeY = (pivot.y + position.y) / oldScale - _stripHeight;
            _scale = scale;
            Relayout();
            var next = new Vector2(pivot.x - (treeX + _originX) * _scale, (treeY + _stripHeight) * _scale - pivot.y);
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
            if (_layout == null || !Root.gameObject.activeInHierarchy || CardOpen || (_living != null && _living.Open)) return;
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
            var current = Family.Bloodline.Current;
            if (current != null && _indexOfPerson.TryGetValue(current.Id, out int index) && _shownNodes.TryGetValue(index, out var heir)) heir.Pop(0.25f);
        }

        /// <summary>Opens the story card of a person (tests and the Descend card).</summary>
        public void OpenCard(Heir heir)
        {
            if (heir == null || Family == null) return;
            _card.Show(heir, Family.Bloodline, Family);
        }

        public bool CardOpen => _card != null && _card.Open;

        public void CloseCard() => _card.Close();

        /// <summary>Whether a person's node is built (in view) right now.</summary>
        public bool IsBuilt(int personId) => _indexOfPerson.TryGetValue(personId, out int index) && _shownNodes.ContainsKey(index);

        /// <summary>The built node of a person (layout tests), or null.</summary>
        public RectTransform NodeOf(int personId) => _indexOfPerson.TryGetValue(personId, out int index) && _shownNodes.TryGetValue(index, out var view) ? (RectTransform)view.transform : null;

        /// <summary>The built node of a folded branch under <paramref name="parentId"/> (tests), or null.</summary>
        public RectTransform StubNode(int parentId)
        {
            if (_layout == null) return null;
            var stub = _layout.StubOf(parentId);
            if (stub == null) return null;
            int index = IndexOfNode(stub);
            return index >= 0 && _shownNodes.TryGetValue(index, out var view) ? (RectTransform)view.transform : null;
        }

        private int IndexOfNode(TreeNode node)
        {
            for (int i = 0; i < _layout.Nodes.Count; i++)
            {
                if (_layout.Nodes[i] == node) return i;
            }

            return -1;
        }

        /// <summary>The views the scale gallery pictures beyond the one the page opens on.</summary>
        public IEnumerable<(string name, string shot, Action go)> GalleryViews()
        {
            yield return ("line", "3-line", () => SetView(TreeView.Line));
            yield return ("all", "4-all", () => SetView(TreeView.All));
            yield return ("living", "1b-living", () => SetView(TreeView.Living));
            yield return ("old", "3b-old", OpenOldRows);
            yield return ("find", "6-find", OpenFind);
            yield return ("found", "6b-found", () =>
            {
                var people = _living.People;
                if (people.Count > 0) _living.Pick(people[people.Count - 1]);
            });
            yield return ("reset", "1c-reset", () => SetView(TreeView.Living));
        }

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
            private Medallion _kin;
            private TextMeshProUGUI _name;
            private TextMeshProUGUI _line;
            private Image _disc;
            private TextMeshProUGUI _count;
            private TreeNode _node;
            private Action<Heir> _open;
            private Action<int> _unfold;

            public static TreeNodeView Create(UiContext ui, RectTransform content, Action<Heir> open, Action<int> unfold)
            {
                var rt = UiKit.Rect(content, "Person", new Vector2(0, 1), Vector2.zero, new Vector2(SlotWidth - 12f, NodeHeight), new Vector2(0.5f, 1f));
                var view = rt.gameObject.AddComponent<TreeNodeView>();
                view._ui = ui;
                view._rt = rt;
                view._open = open;
                view._unfold = unfold;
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
                    if (_node == null) return;
                    _ui.Play(UiCue.Click);
                    if (_node.IsStub)
                    {
                        _unfold?.Invoke(_node.FoldedBy);
                        return;
                    }

                    Motion.Punch((RectTransform)_portrait.transform, 0.08f, 0.2f);
                    _open?.Invoke(_node.Person);
                });

                var top = new Vector2(0.5f, 1f);
                _portrait = _ui.Chrome.Portrait(_rt, "Portrait", top, new Vector2(0, -FaceSize * 0.5f), FaceSize);
                _mark = _ui.Chrome.Medallion(_rt, "Mark", top, new Vector2(-44, -FaceSize + 16f), 52, IconId.Skull, Palette.Hex(0x1A1422), UiColors.Danger);
                // How the person joined the house: a cousin of a cadet branch carries a shield (room for more ways to join).
                _kin = _ui.Chrome.Medallion(_rt, "Kin", top, new Vector2(48, -16f), 46, IconId.Shield, Palette.Hex(0x1A1422), UiColors.Parchment);
                _disc = _ui.Chrome.Sprite(_rt, "Folded", UiArt.Disc, top, new Vector2(0, -FaceSize * 0.5f), new Vector2(StubSize, StubSize), Palette.Hex(0x2C2337));
                _disc.raycastTarget = false;
                _count = _ui.Type.Text(_disc.rectTransform, "Count", "", TextStyle.BodyStrong, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(StubSize, 50));
                _count.fontSize = 36;
                _count.textWrappingMode = TextWrappingModes.NoWrap;
                _count.color = TypeKit.Parchment;
                _count.raycastTarget = false;
                var ring = _ui.Chrome.Sprite(_disc.rectTransform, "Ring", UiArt.RingThick, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(StubSize, StubSize), Palette.Hex(0x8C6A32));
                ring.raycastTarget = false;
                _name = _ui.Type.Text(_rt, "Name", "", TextStyle.Subheading, top, new Vector2(0, -NameTop - NameLine * 0.5f), new Vector2(SlotWidth - 6f, NameLine), TextAlignmentOptions.Center);
                _name.characterSpacing = 0f;
                _name.textWrappingMode = TextWrappingModes.Normal;
                _name.overflowMode = TextOverflowModes.Overflow;
                _name.enableAutoSizing = true;
                _name.fontSizeMin = NameFloor;
                _name.fontSizeMax = NameSize;
                _name.lineSpacing = -16f;
                _name.raycastTarget = false;
                _line = _ui.Type.Text(_rt, "Line", "", TextStyle.Caption, top, Vector2.zero, new Vector2(SlotWidth - 8f, LineLine * 2f + 8f), TextAlignmentOptions.Top);
                _line.rectTransform.pivot = new Vector2(0.5f, 1f);
                _line.fontSize = LineFloor;
                _line.lineSpacing = -14f;
                _line.textWrappingMode = TextWrappingModes.Normal;
                _line.overflowMode = TextOverflowModes.Ellipsis;
                _line.raycastTarget = false;
            }

            private const float NameSize = 34f;

            public void Bind(TreeNode node, Vector2 centre, Bloodline bloodline)
            {
                _node = node;
                gameObject.SetActive(true);
                // The portrait's centre sits on the layout point; the name and the line hang below it.
                _rt.anchoredPosition = centre + new Vector2(0, FaceSize * 0.5f);
                _rt.localScale = Vector3.one;
                bool stub = node.IsStub;
                _portrait.gameObject.SetActive(!stub);
                _mark.gameObject.SetActive(!stub);
                _disc.gameObject.SetActive(stub);
                _name.gameObject.SetActive(!stub);
                if (stub)
                {
                    _kin.gameObject.SetActive(false);
                    _count.text = "+" + node.Folded;
                    _line.text = node.Folded == 1 ? "1 more" : $"{node.Folded} more";
                    _line.color = Quiet;
                    _line.rectTransform.anchoredPosition = new Vector2(0, -FaceSize * 0.5f - StubSize * 0.5f - 10f);
                    return;
                }

                var person = node.Person;
                Lexicon.Paint(_portrait, person);
                var mark = MarkOf(person, node.MarriedIn, bloodline);
                bool heir = mark == TreeMark.Heir;
                bool quiet = node.MarriedIn || !person.IsBlood;
                // Who married in is drawn smaller and dimmer than the blood.
                _portrait.transform.localScale = Vector3.one * (quiet ? SpouseFace / FaceSize : 1f);
                _portrait.SetGlow(heir ? UiColors.Gold : HeroLooks.Crest(person.Look), heir ? 0.75f : person.IsAlive && !quiet ? 0.16f : 0f);
                _portrait.SetDim(person.IsAlive ? (quiet ? 0.8f : 1f) : 0.55f);
                _portrait.SetBadge(!quiet);
                _mark.transform.localScale = Vector3.one * (quiet ? 0.85f : 1f);

                var (icon, ink) = MarkLook(mark);
                _mark.Set(icon, Palette.Hex(0x1A1422), ink);
                ShowJoined(person, mark, bloodline);

                // At most two lines (a name of two words); a single long word shrinks rather than breaks.
                float nameHeight = person.Name.IndexOf(' ') > 0 ? NameLine * 2f - 8f : NameLine;
                _name.rectTransform.sizeDelta = new Vector2(SlotWidth - 6f, nameHeight);
                _name.rectTransform.anchoredPosition = new Vector2(0, -NameTop - nameHeight * 0.5f);
                _line.rectTransform.anchoredPosition = new Vector2(0, -NameTop - nameHeight);
                _name.text = person.Name;
                _name.fontSizeMax = quiet ? NameFloor : NameSize;
                if (heir) _ui.Type.Gold(_name, glow: false);
                else _ui.Type.Solid(_name, quiet || !person.IsAlive ? TypeKit.Parchment : TypeKit.Ivory);

                _line.text = LineOf(person, node.MarriedIn, bloodline);
                _line.color = heir ? UiColors.Gold : mark == TreeMark.Fell ? FellInk : person.IsAlive && !quiet ? TypeKit.Parchment : Quiet;
            }

            /// <summary>
            /// The corner mark for how someone came to the house (unity/DESIGN.md, "Family choices"): rings for one
            /// who married in (gold for a cousin of the house), the shield for a cadet cousin, a book for a pupil.
            /// Born of the blood and untaught: no mark.
            /// </summary>
            private void ShowJoined(Heir person, TreeMark mark, Bloodline bloodline)
            {
                IconId? icon = null;
                Color ink = UiColors.Parchment;
                if (!person.IsBlood)
                {
                    // A living outsider's own mark is the rings already; a cousin of the house wears them in gold.
                    if (person.Match != MatchKind.Unknown && (mark != TreeMark.MarriedIn || person.Match == MatchKind.House))
                    {
                        icon = IconId.Rings;
                        ink = person.Match == MatchKind.House ? UiColors.Gold : UiColors.Parchment;
                    }
                }
                else if (person.Kin == Kin.Cadet)
                {
                    icon = IconId.Shield;
                }
                else if (bloodline != null && bloodline.TeacherOf(person) != null)
                {
                    icon = IconId.Book;
                    ink = UiColors.Gold;
                }

                _kin.gameObject.SetActive(icon.HasValue);
                if (icon.HasValue) _kin.Set(icon.Value, Palette.Hex(0x1A1422), ink);
            }

            public void Pop(float delay)
            {
                Motion.Scale(_rt, 0.2f, 1f, 0.45f, Ease.OutBack, delay);
            }

            public void Hide()
            {
                _node = null;
                gameObject.SetActive(false);
            }
        }
    }
}
