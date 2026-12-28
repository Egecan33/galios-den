// ---------------------------------------------------------------------------
// The Codex section API (for features that add pages to the Codex)
//
// The Codex is a list of sections (CodexBook.Sections). A section is an id, a
// title, an icon, a tint and a function from the family to its entries:
//
//     CodexBook.Register(new CodexSection("pacts", "Pacts", IconId.Curses, UiColors.Danger,
//         family => PactEntries(family)), after: CodexBook.Heirlooms);
//
// Each CodexEntry has a stable Key ("pact:Hunger"), a short Name for the tile,
// Known (false draws a sealed tile, and its Facts should say how it is found),
// and a CodexPicture: CodexPicture.Medallion(icon, face, ink) for an icon,
// CodexPicture.Of(gestureKind, ink, badge) for a gesture, CodexPicture.Of(enemy,
// ink) for an enemy's rendered model, CodexPicture.Heir(genes, badge, ink) for
// an heir wearing genes. Every entry needs one: the tests fail on an entry
// without a picture. Then fill the sheet: Kicker (small capitals), Verb (the
// gesture plate, lessons only), Fact(label, text) lines in order (long text is
// fine: the sheet scrolls) and Link(key) for related pages (shown as chips).
// Mastered = true draws the mastered mark; NEW is worked out from the pages the
// player has opened (Codex.ReadPages), keyed by Key. A section with no entries
// for a family is hidden, header and all (that is how a secret stays secret).
// Sections are built when first opened and their tiles are pooled, so a new
// section costs nothing until the player looks at it.
// ---------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Codex: what the family has learned, as a picture book. A scroll of
    /// collapsible sections (creatures, bosses, attacks, elite traits, rooms,
    /// the rules, ways to play, gear, genes, combos, heirlooms, the house and
    /// its daily side, the pact and its conditions), each a grid
    /// of picture tiles; every tile opens a sheet that tells everything the
    /// Codex knows about it. Sealed entries stay as dark tiles that say how
    /// they are found, so there is always something left to find. The secret
    /// boss is the exception: he has no tile at all until he has been met.
    /// The first section starts open; what the player opens or closes is
    /// remembered for the session.
    /// </summary>
    public sealed class CodexPage : HallPage
    {
        private const float CountHeight = 52f;
        private const float HeaderHeight = 122f;
        private const float SectionGap = 12f;
        private const float GridPad = 10f;
        private const float TileGap = 12f;
        private const float NameRoom = 92f;
        private const float OpenSeconds = 0.24f;
        private const int TilesPerFrame = 12;

        /// <summary>Small capitals for each lesson kind (kept for the screens and tests that name them).</summary>
        public static IReadOnlyList<string> KindNames => CodexBook.KindNames;

        // What is open survives the page being rebuilt (a new Hall after a run) for the whole session.
        private static readonly HashSet<string> Opened = new HashSet<string>();
        private static bool _rememberedFirst;

        private readonly List<Shelf> _shelves = new List<Shelf>();
        private readonly Dictionary<string, CodexEntry> _byKey = new Dictionary<string, CodexEntry>();
        private readonly Dictionary<string, Shelf> _shelfOfKey = new Dictionary<string, Shelf>();
        private readonly List<string> _keys = new List<string>();
        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _count;
        private CodexSheet _sheet;
        private CodexPhotos _photos;
        private int _signature = int.MinValue;
        private float _width;
        private bool _animating;
        private bool _growing;
        private int _known;
        private int _total;
        private int _new;

        private sealed class Shelf
        {
            public CodexSection Section;
            public readonly List<CodexEntry> Entries = new List<CodexEntry>();
            public readonly List<CodexTile> Tiles = new List<CodexTile>();
            public RectTransform Header;
            public CanvasGroup HeaderGroup;
            public Button Button;
            public Medallion Icon;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Progress;
            public RectTransform NewMark;
            public TextMeshProUGUI NewLabel;
            public Image Bar;
            public RectTransform Chevron;
            public RectTransform Body;
            public bool Open;
            public float Shown;
            public int Columns = 4;
            public Vector2 TileSize;
            public int Known;
            public int New;
            public bool Visible => Entries.Count > 0;

            public float FullHeight
            {
                get
                {
                    int rows = (Entries.Count + Columns - 1) / Columns;
                    return rows == 0 ? 0f : GridPad * 2f + rows * TileSize.y + (rows - 1) * TileGap;
                }
            }
        }

        // ---------- Public surface (tests, the Hall, the director) ----------

        /// <summary>Ids of the sections shown now, in order (empty sections are hidden).</summary>
        public IReadOnlyList<string> SectionIds
        {
            get
            {
                var ids = new List<string>();
                foreach (var shelf in _shelves)
                    if (shelf.Visible) ids.Add(shelf.Section.Id);
                return ids;
            }
        }

        public bool IsOpen(string sectionId)
        {
            var shelf = Find(sectionId);
            return shelf != null && shelf.Open;
        }

        /// <summary>The section's entries for the family, in order.</summary>
        public IReadOnlyList<CodexEntry> Entries(string sectionId)
        {
            var shelf = Find(sectionId);
            return shelf != null ? shelf.Entries : (IReadOnlyList<CodexEntry>)Array.Empty<CodexEntry>();
        }

        /// <summary>The tiles built for a section so far (all of them a few frames after it opens).</summary>
        public IReadOnlyList<CodexTile> Tiles(string sectionId)
        {
            var shelf = Find(sectionId);
            return shelf != null ? shelf.Tiles : (IReadOnlyList<CodexTile>)Array.Empty<CodexTile>();
        }

        /// <summary>The header of a section: the whole bar is its button.</summary>
        public Button Header(string sectionId) => Find(sectionId)?.Button;

        /// <summary>True when every open section has built all its tiles and none is still opening or closing.</summary>
        public bool Settled
        {
            get
            {
                if (_animating) return false;
                foreach (var shelf in _shelves)
                    if (shelf.Open && shelf.Tiles.Count < shelf.Entries.Count) return false;
                return true;
            }
        }

        public CodexSheet Sheet => _sheet;

        /// <summary>Raised when a scene's page is asked to play it.</summary>
        public event System.Action<SceneId> WatchScene;

        public bool SheetOpen => _sheet != null && _sheet.Open;

        public CodexPhotos Photos => _photos;

        public ScrollRect Scroll => _scroll;

        /// <summary>Known entries whose page has not been opened.</summary>
        public int NewCount => _new;

        public int KnownCount => _known;

        public int ListedCount => _total;

        /// <summary>Forgets which sections were opened this session: the next Codex starts with only the first open (tests).</summary>
        public static void ForgetSession()
        {
            Opened.Clear();
            _rememberedFirst = false;
        }

        public void CloseSheet()
        {
            if (_sheet != null) _sheet.Close();
        }

        /// <summary>Opens or closes a section, with its short animation.</summary>
        public void Toggle(string sectionId)
        {
            var shelf = Find(sectionId);
            if (shelf == null) return;
            SetOpen(shelf, !shelf.Open, true);
        }

        public void SetOpen(string sectionId, bool open)
        {
            var shelf = Find(sectionId);
            if (shelf != null) SetOpen(shelf, open, false);
        }

        /// <summary>Opens the sheet of the entry with <paramref name="key"/>; false if the Codex does not list it.</summary>
        public bool OpenEntry(string key)
        {
            if (key == null || !_shelfOfKey.TryGetValue(key, out var shelf)) return false;
            int index = shelf.Entries.FindIndex(e => e.Key == key);
            if (index < 0) return false;
            OpenSheet(shelf, index);
            return true;
        }

        /// <summary>The entry with <paramref name="key"/> as the family knows it now, or null.</summary>
        public CodexEntry EntryFor(string key) => key != null && _byKey.TryGetValue(key, out var entry) ? entry : null;

        // ---------- Building ----------

        protected override void Build()
        {
            _count = Ui.Type.Text(Root, "Count", string.Empty, TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -CountHeight * 0.5f + 4f), new Vector2(900, 42));
            _count.fontSize = 30;
            _count.color = TypeKit.Parchment;
            _count.textWrappingMode = TextWrappingModes.NoWrap;
            _count.enableAutoSizing = true;
            _count.fontSizeMin = 22;
            _count.fontSizeMax = 30;
            _count.overflowMode = TextOverflowModes.Ellipsis;
            _scroll = UiKit.Scroll(Root, "Entries", new Vector4(0, 0, 0, CountHeight), out _content);

            if (!_rememberedFirst && CodexBook.Sections.Count > 0)
            {
                Opened.Add(CodexBook.Sections[0].Id);
                _rememberedFirst = true;
            }
        }

        private Shelf Find(string sectionId)
        {
            foreach (var shelf in _shelves)
                if (shelf.Section.Id == sectionId) return shelf;
            return null;
        }

        /// <summary>Adds headers for sections registered since the page was built, in the book's order.</summary>
        private void SyncSections()
        {
            var sections = CodexBook.Sections;
            bool same = sections.Count == _shelves.Count;
            for (int i = 0; same && i < sections.Count; i++) same = sections[i] == _shelves[i].Section;
            if (same) return;

            var old = new Dictionary<CodexSection, Shelf>();
            foreach (var shelf in _shelves) old[shelf.Section] = shelf;
            _shelves.Clear();
            foreach (var section in sections)
            {
                if (!old.TryGetValue(section, out var shelf))
                {
                    shelf = BuildShelf(section);
                    shelf.Open = Opened.Contains(section.Id);
                    shelf.Shown = shelf.Open ? 1f : 0f;
                }
                else
                {
                    old.Remove(section);
                }

                _shelves.Add(shelf);
            }

            foreach (var gone in old.Values)
            {
                Destroy(gone.Header.gameObject);
                Destroy(gone.Body.gameObject);
            }
        }

        private Shelf BuildShelf(CodexSection section)
        {
            var shelf = new Shelf { Section = section };
            var header = UiKit.Rect(_content, "Section_" + section.Id, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, HeaderHeight), new Vector2(0.5f, 1f));
            header.anchorMin = new Vector2(0, 1);
            header.anchorMax = new Vector2(1, 1);
            header.sizeDelta = new Vector2(-8f, HeaderHeight);
            shelf.Header = header;
            shelf.HeaderGroup = header.gameObject.AddComponent<CanvasGroup>();
            Ui.Chrome.Dress(header, PanelStyle.Row);

            // The whole bar is the button.
            var hit = UiKit.Image(header, null, new Color(0f, 0f, 0f, 0f), false, true);
            var button = header.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(() =>
            {
                Toggle(section.Id);
                Motion.Punch(shelf.Icon.transform as RectTransform, 0.1f, 0.2f);
            });
            shelf.Button = button;

            var left = new Vector2(0f, 0.5f);
            var right = new Vector2(1f, 0.5f);
            shelf.Icon = Ui.Chrome.Medallion(header, "Icon", left, new Vector2(62f, 0f), 80f, section.Icon, Color.Lerp(section.Tint, Color.black, 0.7f), section.Tint);
            shelf.Title = Ui.Type.Text(header, "Title", section.Title, TextStyle.Subheading, left, new Vector2(120f, 6f), new Vector2(520f, 56f), TextAlignmentOptions.Left);
            shelf.Title.rectTransform.pivot = new Vector2(0f, 0.5f);
            shelf.Title.textWrappingMode = TextWrappingModes.NoWrap;
            shelf.Title.enableAutoSizing = true;
            shelf.Title.fontSizeMin = 28f;
            shelf.Title.fontSizeMax = 40f;
            shelf.Title.overflowMode = TextOverflowModes.Ellipsis;
            shelf.Title.color = TypeKit.Ivory;

            // Progress: "12 / 40" over a thin gold bar.
            var track = Ui.Chrome.Sprite(header, "Track", UiArt.Pill, left, new Vector2(120f + 160f, -36f), new Vector2(320f, 8f), new Color(1f, 1f, 1f, 0.08f), true);
            track.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            shelf.Bar = Ui.Chrome.Sprite(header, "Bar", UiArt.Pill, left, new Vector2(120f, -36f), new Vector2(320f, 8f), section.Tint.WithAlpha(0.85f), true);
            shelf.Bar.rectTransform.pivot = new Vector2(0f, 0.5f);
            shelf.Bar.rectTransform.anchoredPosition = new Vector2(120f, -36f);

            shelf.Progress = Ui.Type.Text(header, "Progress", string.Empty, TextStyle.Number, right, new Vector2(-96f, 0f), new Vector2(190f, 48f), TextAlignmentOptions.Right);
            shelf.Progress.rectTransform.pivot = new Vector2(1f, 0.5f);
            shelf.Progress.fontSize = 32f;
            shelf.Progress.textWrappingMode = TextWrappingModes.NoWrap;
            shelf.Progress.enableAutoSizing = true;
            shelf.Progress.fontSizeMin = 22f;
            shelf.Progress.fontSizeMax = 32f;
            shelf.Progress.overflowMode = TextOverflowModes.Ellipsis;
            shelf.Progress.color = UiColors.Gold;

            shelf.NewMark = Ui.Chrome.Sprite(header, "New", UiArt.Pill, right, new Vector2(-352f, 0f), new Vector2(136f, 44f), UiColors.Gold, true).rectTransform;
            shelf.NewLabel = Ui.Type.Text(shelf.NewMark, "Label", string.Empty, TextStyle.Label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, 42f));
            shelf.NewLabel.fontSize = UiSpace.MinText;
            shelf.NewLabel.textWrappingMode = TextWrappingModes.NoWrap;
            shelf.NewLabel.overflowMode = TextOverflowModes.Ellipsis;
            shelf.NewLabel.color = UiColors.InkDark;
            shelf.NewMark.gameObject.SetActive(false);

            shelf.Chevron = Ui.Chrome.Icon(header, "Chevron", IconId.ChevronRight, right, new Vector2(-46f, 0f), 40f, UiColors.Gold).rectTransform;

            var body = UiKit.Rect(_content, "Grid_" + section.Id, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 0), new Vector2(0.5f, 1f));
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = new Vector2(1, 1);
            body.sizeDelta = new Vector2(0f, 0f);
            body.gameObject.AddComponent<RectMask2D>();
            body.gameObject.SetActive(false);
            shelf.Body = body;
            return shelf;
        }

        // ---------- Refresh ----------

        public override void Refresh()
        {
            if (Family == null) return;
            SyncSections();
            var codex = Family.Codex;
            int meetings = 0;
            foreach (var pair in codex.AllMeetings) meetings += pair.Value;
            int signature = codex.Genes.Count * 1000 + codex.Combos.Count * 100 + Family.Heirlooms.Found.Count * 10 + codex.Enemies.Count
                + codex.Lessons.Count * 7919 + meetings * 104729 + codex.ReadPages.Count * 31 + codex.Elites.Count * 613
                + codex.PerfectedPatterns.Count * 2203 + codex.PerfectedMinigames.Count * 3301 + codex.LessonsToShowAgain.Count * 17
                + _shelves.Count * 7 + (_photos != null ? _photos.Generation * 1299709 : 0)
                + (Family.Tips ? 0 : 15485863); // tips off: every lesson opens, so the lesson pages change
            // The house's and the pact's pages change with the day, the rank, the looks and the Blight.
            var house = Family.Live;
            signature += house.Renown * 37 + house.Sigils * 19 + house.Day * 11 + house.Wardrobe.Owned.Count * 3 + house.Hearth.BestStreak * 5
                + Family.MaxBlight * 13 + Family.Pact.HighestBlight * 23 + Family.Pact.MilestoneIds.Count * 29 + Family.Pact.ClaimedKeys.Count * 41
                + (Family.PactOpen ? 97 : 0) + codex.FoundGear.Count * 53 + codex.ShinyFound * 1009 + Family.Story.Pages.Count * 4447;
            if (signature == _signature) return;
            _signature = signature;

            _byKey.Clear();
            _shelfOfKey.Clear();
            foreach (var shelf in _shelves)
            {
                shelf.Entries.Clear();
                foreach (var entry in shelf.Section.Entries(Family))
                {
                    if (entry == null || _byKey.ContainsKey(entry.Key)) continue;
                    shelf.Entries.Add(entry);
                    _byKey[entry.Key] = entry;
                    _shelfOfKey[entry.Key] = shelf;
                }
            }

            // An old family's known pages count as read the first time its Codex is opened.
            if (codex.PagesPredateTracking)
            {
                _keys.Clear();
                foreach (var pair in _byKey)
                    if (pair.Value.Known) _keys.Add(pair.Key);
                codex.ReadAll(_keys);
            }

            Recount();
            foreach (var shelf in _shelves)
            {
                for (int i = 0; i < shelf.Tiles.Count; i++)
                {
                    bool live = i < shelf.Entries.Count;
                    shelf.Tiles[i].gameObject.SetActive(live);
                    if (live) BindTile(shelf, i);
                }

                if (shelf.Open && shelf.Tiles.Count < shelf.Entries.Count) _growing = true;
            }

            Layout();
        }

        private void Recount()
        {
            var codex = Family.Codex;
            _known = 0;
            _total = 0;
            _new = 0;
            foreach (var shelf in _shelves)
            {
                shelf.Known = 0;
                shelf.New = 0;
                foreach (var entry in shelf.Entries)
                {
                    if (!entry.Known) continue;
                    shelf.Known++;
                    if (!codex.HasRead(entry.Key)) shelf.New++;
                }

                _known += shelf.Known;
                _total += shelf.Entries.Count;
                _new += shelf.New;
                PaintHeader(shelf);
            }

            _count.text = _known + " of " + _total + " pages known" + (_new > 0 ? "  ·  " + _new + " new" : string.Empty);
        }

        private void PaintHeader(Shelf shelf)
        {
            shelf.Progress.text = shelf.Known + " / " + shelf.Entries.Count;
            float fill = shelf.Entries.Count > 0 ? shelf.Known / (float)shelf.Entries.Count : 0f;
            shelf.Bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(8f, 320f * fill), 8f);
            shelf.Bar.enabled = shelf.Known > 0;
            shelf.NewMark.gameObject.SetActive(shelf.New > 0);
            shelf.NewLabel.text = shelf.New + " NEW";
            // As wide as its words in this language (counted: a hidden page's label cannot be measured); its right end stays put.
            float wide = Mathf.Clamp(TextPipe.On(shelf.NewLabel).Shown(shelf.New + " NEW").Length * 20f + 32f, 110f, 220f);
            shelf.NewMark.sizeDelta = new Vector2(wide, 44f);
            shelf.NewMark.anchoredPosition = new Vector2(-284f - wide * 0.5f, 0f);
            shelf.NewLabel.rectTransform.sizeDelta = new Vector2(wide - 12f, 42f);
        }

        private void BindTile(Shelf shelf, int index)
        {
            var tile = shelf.Tiles[index];
            tile.Index = index;
            var entry = shelf.Entries[index];
            tile.Bind(entry, entry.MarkFor(Family.Codex), shelf.Section.Tint, EnsurePhotos());
        }

        private CodexPhotos EnsurePhotos()
        {
            if (_photos == null)
            {
                _photos = CodexPhotos.Create();
                _photos.InUse = () => this != null && Hall != null && Hall.Visible;
            }

            return _photos;
        }

        // ---------- Opening and closing ----------

        private void SetOpen(Shelf shelf, bool open, bool animate)
        {
            if (shelf.Open == open) return;
            shelf.Open = open;
            if (open) Opened.Add(shelf.Section.Id);
            else Opened.Remove(shelf.Section.Id);
            if (animate) Ui.Play(UiCue.Tab);
            if (open)
            {
                PlaceTiles(shelf);
                if (shelf.Tiles.Count < shelf.Entries.Count) _growing = true;
            }

            if (!animate || Motion.Reduced) shelf.Shown = open ? 1f : 0f;
            else _animating = true;
            Layout();
        }

        /// <summary>Works out the grid for the content's width: four tiles a row on a phone, five on a wide screen.</summary>
        private void PlaceTiles(Shelf shelf)
        {
            float width = _content.rect.width;
            if (width < 100f) width = 980f;
            shelf.Columns = width >= 1240f ? 5 : 4;
            float tileWidth = Mathf.Floor((width - 8f - GridPad * 2f - (shelf.Columns - 1) * TileGap) / shelf.Columns);
            var size = new Vector2(tileWidth, tileWidth - 20f + NameRoom);
            if (size == shelf.TileSize) return;
            shelf.TileSize = size;
            foreach (var tile in shelf.Tiles) Destroy(tile.gameObject);
            shelf.Tiles.Clear();
        }

        private void Update()
        {
            // A new screen width re-cuts the grids (a rotated tablet, a resized browser window).
            float width = _content.rect.width;
            if (width > 100f && Mathf.Abs(width - _width) > 1f)
            {
                _width = width;
                foreach (var shelf in _shelves)
                {
                    if (shelf.Tiles.Count == 0 && !shelf.Open) continue;
                    PlaceTiles(shelf);
                    if (shelf.Open) _growing = true;
                }

                Layout();
            }

            if (_growing) Grow();
            if (!_animating) return;
            bool moving = false;
            float step = Time.unscaledDeltaTime / OpenSeconds;
            foreach (var shelf in _shelves)
            {
                float target = shelf.Open ? 1f : 0f;
                if (Mathf.Approximately(shelf.Shown, target)) continue;
                shelf.Shown = Mathf.MoveTowards(shelf.Shown, target, step);
                moving = true;
            }

            _animating = moving;
            Layout();
        }

        /// <summary>Builds the tiles of open sections a few at a time, so opening the Codex never hitches.</summary>
        private void Grow()
        {
            int budget = TilesPerFrame;
            bool more = false;
            foreach (var shelf in _shelves)
            {
                if (!shelf.Open) continue;
                if (shelf.TileSize.x <= 0f) PlaceTiles(shelf);
                while (shelf.Tiles.Count < shelf.Entries.Count && budget > 0)
                {
                    int i = shelf.Tiles.Count;
                    var tile = CodexTile.Create(Ui, shelf.Body, shelf.TileSize, Tapped);
                    int column = i % shelf.Columns;
                    int row = i / shelf.Columns;
                    tile.Rect.anchoredPosition = new Vector2(4f + GridPad + column * (shelf.TileSize.x + TileGap), -GridPad - row * (shelf.TileSize.y + TileGap));
                    shelf.Tiles.Add(tile);
                    BindTile(shelf, i);
                    budget--;
                }

                if (shelf.Tiles.Count < shelf.Entries.Count) more = true;
            }

            _growing = more;
        }

        /// <summary>Builds every tile of the open sections now (tests and gallery captures).</summary>
        public void BuildAll()
        {
            while (_growing) Grow();
        }

        private void Layout()
        {
            float y = 0f;
            foreach (var shelf in _shelves)
            {
                bool visible = shelf.Visible;
                if (shelf.Header.gameObject.activeSelf != visible) shelf.Header.gameObject.SetActive(visible);
                if (!visible)
                {
                    if (shelf.Body.gameObject.activeSelf) shelf.Body.gameObject.SetActive(false);
                    continue;
                }

                shelf.Header.anchoredPosition = new Vector2(0f, -y);
                y += HeaderHeight;
                if (shelf.TileSize.x <= 0f && shelf.Shown > 0f) PlaceTiles(shelf);
                float eased = Eases.Apply(Ease.OutCubic, shelf.Shown);
                float height = shelf.FullHeight * eased;
                bool showBody = shelf.Shown > 0.001f;
                if (shelf.Body.gameObject.activeSelf != showBody) shelf.Body.gameObject.SetActive(showBody);
                shelf.Body.anchoredPosition = new Vector2(0f, -y);
                shelf.Body.sizeDelta = new Vector2(0f, height);
                shelf.Chevron.localEulerAngles = new Vector3(0f, 0f, -90f * eased);
                y += height + SectionGap;
            }

            _content.sizeDelta = new Vector2(0f, y + 24f);
        }

        // ---------- Sheets ----------

        private void Tapped(CodexTile tile)
        {
            var shelf = _shelfOfKey.TryGetValue(tile.Entry.Key, out var s) ? s : null;
            if (shelf == null) return;
            Ui.Play(UiCue.Click);
            OpenSheet(shelf, tile.Index);
        }

        private void OpenSheet(Shelf shelf, int index)
        {
            if (_sheet == null)
            {
                var parent = Hall != null ? (RectTransform)Hall.transform : Root;
                _sheet = CodexSheet.Create(Ui, parent, EnsurePhotos(), EntryFor);
                _sheet.Showing += Read;
                _sheet.Showing += entry => EntryShown?.Invoke(entry);
                _sheet.Closed += () => EntryShown?.Invoke(null);
                _sheet.Closed += SaveReadMarks;
                _sheet.Follow += key => OpenEntry(key);
                _sheet.Watch += scene => WatchScene?.Invoke(scene);
            }

            _sheet.Show(shelf.Entries, index, shelf.Section.Tint);
        }

        /// <summary>The player opened a page: its NEW mark goes, here and on the tile.</summary>
        private void Read(CodexEntry entry)
        {
            if (Family == null || !entry.Known || !Family.Codex.Read(entry.Key)) return;
            _unsavedReads = true;
            if (_shelfOfKey.TryGetValue(entry.Key, out var shelf))
            {
                int index = shelf.Entries.IndexOf(entry);
                if (index >= 0 && index < shelf.Tiles.Count) shelf.Tiles[index].SetMark(entry.MarkFor(Family.Codex));
            }

            Recount();
            _signature += 31;
            if (Hall != null) Hall.RefreshCodexBadge();
        }

        public override void Shown()
        {
            int n = 0;
            foreach (var shelf in _shelves)
            {
                if (!shelf.Visible || n >= 8) continue;
                var group = shelf.HeaderGroup;
                Motion.Fade(group, 0f, 1f, 0.2f, Ease.OutCubic, 0.03f + n * 0.03f);
                n++;
            }
        }

        /// <summary>
        /// Pages read since the last save go to disk when their sheet closes or the Codex is left,
        /// not with every page turned: a few writes a visit, and an app closed from the Codex keeps
        /// its read marks.
        /// </summary>
        public event Action SaveWanted;

        /// <summary>A page is up, or none any more (null): the director reads the ledger's pages aloud.</summary>
        public event Action<CodexEntry> EntryShown;

        private bool _unsavedReads;

        private void SaveReadMarks()
        {
            if (!_unsavedReads) return;
            _unsavedReads = false;
            SaveWanted?.Invoke();
        }

        private void OnDisable()
        {
            if (_sheet != null && _sheet.Open) _sheet.Close(true);
            SaveReadMarks();
            // Leaving the Hall for a run frees the photos; switching tabs keeps them.
            if (_photos != null && (Hall == null || !Hall.Visible))
            {
                _photos.Release();
                _signature = int.MinValue;
            }
        }

        private void OnDestroy()
        {
            if (_photos != null) Destroy(_photos.gameObject);
        }
    }
}
