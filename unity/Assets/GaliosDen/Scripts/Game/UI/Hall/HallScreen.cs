using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    public enum HallTab
    {
        Descend,
        Family,
        Manor,
        Codex,
        Feats,
        Curses,

        /// <summary>Gear: worn slots, the stash, the shrine and the packs. Added last so the numbers of the older tabs hold; on screen it stands third.</summary>
        Armory,
    }

    /// <summary>A page of the Hall: built once, refreshed from the family whenever it changes.</summary>
    public abstract class HallPage : MonoBehaviour
    {
        protected UiContext Ui;
        protected HallScreen Hall;
        protected Progression Family;

        public RectTransform Root { get; private set; }
        public CanvasGroup Group { get; private set; }

        internal void Init(UiContext ui, HallScreen hall, RectTransform root)
        {
            Ui = ui;
            Hall = hall;
            Root = root;
            Group = root.gameObject.AddComponent<CanvasGroup>();
            Build();
        }

        protected abstract void Build();

        public virtual void Bind(Progression family)
        {
            Family = family;
        }

        public abstract void Refresh();

        /// <summary>Called each time the page comes to the front (staggered entrances go here).</summary>
        public virtual void Shown()
        {
        }

        /// <summary>What the page builds only when it is first seen, built ahead (the page is awake, and nobody sees it).</summary>
        public virtual void Warm()
        {
        }

        private LessonCard _pageLesson;

        /// <summary>The card a page's own lesson is shown on, or null before the page first teaches.</summary>
        public LessonCard PageLesson => _pageLesson;

        /// <summary>
        /// Shows <paramref name="which"/> once, the first time its page opens,
        /// with <paramref name="spot"/> in the light. Never for the autopilot,
        /// never over another lesson, and never during a fight (pages are
        /// only shown in the Hall).
        /// </summary>
        protected void TeachOnce(DiscoveryLesson which, RectTransform spot) => TeachOnce(LessonCatalog.For(which), spot);

        /// <summary>Shows <paramref name="lesson"/> once, as <see cref="TeachOnce(DiscoveryLesson, RectTransform)"/> does.</summary>
        protected void TeachOnce(Lesson lesson, RectTransform spot)
        {
            if (Hall == null || !Hall.LessonsOn || Family == null || Family.HasLearned(lesson) || !isActiveAndEnabled) return;
            if (Hall.Teaching) return;
            if (_pageLesson == null) _pageLesson = LessonCard.Create(Ui);
            Family.MarkLearned(lesson);
            StartCoroutine(_pageLesson.Show(lesson, spot != null ? LessonCard.AroundUi(spot, 14f) : null));
        }
    }

    /// <summary>
    /// The Hall: the main menu over the den's mouth at dusk. The heir stands by
    /// the fire in 3D behind it. Title and the family's name at the top,
    /// wallet and generation under them, seven tabs at the bottom (Descend,
    /// Family, Armory, Manor, Codex, Feats, Curses) and a cog for settings.
    /// </summary>
    public sealed class HallScreen : MonoBehaviour
    {
        private const float HeaderHeight = 300f;
        public const float TabBarHeight = 196f;

        /// <summary>The strip at the top of a page's sheet that holds its heading and divider, above the page's body.</summary>
        private const float TitleStrip = 128f;

        /// <summary>Height of the tap area over the house line: a full thumb target though the line is thin.</summary>
        private const float RenameTapHeight = 96f;

        /// <summary>Room the quill takes to the right of the house name.</summary>
        private const float QuillSpace = 48f;
        private const float TabWidth = 152f;
        private const int TabCount = 7;

        private static readonly string[] TabNames = { "Descend", "Family", "Manor", "Codex", "Feats", "Curses", "Armory" };
        private static readonly IconId[] TabIcons = { IconId.Descend, IconId.Family, IconId.Manor, IconId.Codex, IconId.Feats, IconId.Curses, IconId.Armory };

        /// <summary>The tabs from left to right.</summary>
        private static readonly HallTab[] TabOrder = { HallTab.Descend, HallTab.Family, HallTab.Armory, HallTab.Manor, HallTab.Codex, HallTab.Feats, HallTab.Curses };

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private Progression _family;
        private HallTab _tab = HallTab.Descend;

        // Header
        private RectTransform _header;
        private Medallion _crest;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _house;
        private Image _quill;
        private Button _renameButton;
        private RollingNumber _wallet;
        private TextMeshProUGUI _walletText;
        private RectTransform _walletPill;
        private RectTransform _generationPill;
        private RectTransform _coin;
        private TextMeshProUGUI _generation;
        private CarvedButton _settings;

        // Tabs
        private RectTransform _tabBar;
        private readonly TabButton[] _tabs = new TabButton[TabCount];
        private RectTransform _underline;
        private RectTransform _lit;
        private Spring _underlineX;
        private readonly HallPage[] _pages = new HallPage[TabCount];
        private readonly RectTransform[] _sheets = new RectTransform[TabCount];
        private readonly Vector2[] _rest = new Vector2[TabCount];
        private readonly RectTransform[] _lanes = new RectTransform[TabCount];
        private Image _scrim;

        // Lineage moment
        private CarvedButton _growthButton;
        private bool _growth;

        public event Action<GameModeId> Descend;
        public event Action ChooseHeir;
        public event Action OpenSettings;
        public event Action GrowthContinue;

        /// <summary>The house line in the header was tapped: the player wants to rename the house.</summary>
        public event Action RenameHouse;

        /// <summary>The house line as shown in the header ("The House of Bayrak").</summary>
        public string HouseLine => _house.text;

        /// <summary>Taps the house line, for tests.</summary>
        public void PressRenameHouse() => _renameButton.onClick.Invoke();

        public HallTab Tab => _tab;
        public bool Visible => _root != null && _root.gameObject.activeSelf;

        /// <summary>
        /// Where a tip chip may sit over the Hall: the open page's heading strip, which holds no card and no control
        /// (every page below it is cards and buttons to its edges). Null on the Descend page, which keeps the chip's
        /// own spot over the scene, and while the Hall is away.
        /// </summary>
        public RectTransform TipLane
        {
            get
            {
                if (!Visible) return null;
                var lane = _lanes[(int)_tab];
                return lane != null && lane.gameObject.activeInHierarchy ? lane : null;
            }
        }
        public RectTransform WalletTarget => _coin;
        public UiContext Ui => _ui;
        public DescendPage DescendPage => (DescendPage)_pages[(int)HallTab.Descend];
        public FamilyPage FamilyPage => (FamilyPage)_pages[(int)HallTab.Family];
        public ManorPage ManorPage => (ManorPage)_pages[(int)HallTab.Manor];

        public FeatsPage FeatsPage => (FeatsPage)_pages[(int)HallTab.Feats];
        public CursesPage CursesPage => (CursesPage)_pages[(int)HallTab.Curses];
        public ArmoryPage ArmoryPage => (ArmoryPage)_pages[(int)HallTab.Armory];
        public CodexPage CodexPage => (CodexPage)_pages[(int)HallTab.Codex];

        /// <summary>The Armory's tab button, for the lessons that point at it.</summary>
        public RectTransform ArmoryTab => (RectTransform)_tabs[(int)HallTab.Armory].transform;
        public GameModeId SelectedMode => DescendPage.Selected;

        public static HallScreen Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Hall");
            SafeAreaFitter.FitAside(root);
            var hall = root.gameObject.AddComponent<HallScreen>();
            hall._ui = ui;
            hall._root = root;
            hall._group = root.gameObject.AddComponent<CanvasGroup>();
            hall.Build();
            root.gameObject.SetActive(false);
            return hall;
        }

        private void Build()
        {
            _scrim = _ui.Chrome.Scrim(_root, "Scrim", 0f, blocks: false);

            // Soft darkening at the top and bottom so chrome reads over the dusk sky and fire.
            var topShade = _ui.Chrome.Sprite(_root, "TopShade", UiArt.Fade, new Vector2(0.5f, 1f), new Vector2(0, -210), new Vector2(SafeArea.Across, 420), new Color(0.02f, 0.01f, 0.04f, 0.78f));
            topShade.rectTransform.localScale = new Vector3(1, -1, 1);
            var bottomShade = _ui.Chrome.Sprite(_root, "BottomShade", UiArt.Fade, new Vector2(0.5f, 0f), new Vector2(0, 420), new Vector2(SafeArea.Across, 840), new Color(0.02f, 0.01f, 0.04f, 0.82f));
            // Under a notch and a home indicator the shades carry on to the glass's edge.
            SafeArea.EdgeCap(_root, "TopCap", true, topShade.color);
            SafeArea.EdgeCap(_root, "BottomCap", false, bottomShade.color);

            var content = UiKit.Stretch(_root, "Content");
            content.offsetMin = new Vector2(0, TabBarHeight);
            content.offsetMax = new Vector2(0, -HeaderHeight);

            BuildPage<DescendPage>(content, HallTab.Descend, null);
            BuildPage<FamilyPage>(content, HallTab.Family, "The Family Tree");
            BuildPage<ManorPage>(content, HallTab.Manor, "The Manor");
            BuildPage<CodexPage>(content, HallTab.Codex, "The Codex");
            BuildPage<FeatsPage>(content, HallTab.Feats, "Feats");
            BuildPage<CursesPage>(content, HallTab.Curses, "Den Curses");
            BuildPage<ArmoryPage>(content, HallTab.Armory, "The Armory");

            BuildHeader();
            BuildTabBar();

            _growthButton = _ui.Chrome.Button(_root, "MeetChildren", "WHO GOES DOWN?", new Vector2(0.5f, 0f), new Vector2(0, 104), new Vector2(900, 140),
                ButtonKind.Primary, () =>
                {
                    Chronicle.Dismiss();
                    GrowthContinue?.Invoke();
                }, IconId.Descend);
            _growthButton.gameObject.SetActive(false);

            Chronicle = ChronicleSheet.Create(_ui);
            FamilyPage.ChronicleRequested += () => Chronicle.Show(_family?.ChronicleKept, "CLOSE");
        }

        private void BuildPage<T>(RectTransform content, HallTab tab, string title) where T : HallPage
        {
            RectTransform body;
            RectTransform holder;
            if (title == null)
            {
                holder = UiKit.Stretch(content, tab.ToString());
                body = holder;
            }
            else
            {
                holder = UiKit.Stretch(content, tab.ToString());
                holder.offsetMin = new Vector2(24, 16);
                holder.offsetMax = new Vector2(-24, -6);
                UiKit.SubCanvas(holder, true);
                var sheet = UiKit.Stretch(holder, "Sheet");
                _ui.Chrome.Dress(sheet, PanelStyle.Card);
                Chrome.Warm(sheet, LightOf(tab));
                // The heading's strip holds no card and no control: a tip chip shown over the page sits there (see TipLane).
                var lane = UiKit.Rect(sheet, "TipLane", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, TitleStrip), new Vector2(0.5f, 1f));
                lane.anchorMin = new Vector2(0, 1);
                lane.anchorMax = new Vector2(1, 1);
                lane.offsetMin = new Vector2(0, -TitleStrip);
                lane.offsetMax = Vector2.zero;
                lane.gameObject.AddComponent<CanvasGroup>();
                _lanes[(int)tab] = lane;
                var heading = _ui.Type.Text(lane, "Title", title.ToUpperInvariant(), TextStyle.Subheading, new Vector2(0.5f, 1f), new Vector2(0, -58), new Vector2(860, 64));
                _ui.Type.Gold(heading, glow: false);
                heading.characterSpacing = 6f;
                _ui.Chrome.Divider(lane, new Vector2(0.5f, 1f), new Vector2(0, -104), 720f, 0.7f);
                body = UiKit.Stretch(sheet, "Body");
                body.offsetMin = new Vector2(26, 26);
                body.offsetMax = new Vector2(-26, -TitleStrip);
            }

            _sheets[(int)tab] = holder;
            _rest[(int)tab] = holder.anchoredPosition;
            var page = holder.gameObject.AddComponent<T>();
            page.Init(_ui, this, body);
            _pages[(int)tab] = page;
            holder.gameObject.SetActive(false);
        }

        /// <summary>The one warm light each page stands in, so the pages can be told apart before a word is read.</summary>
        private static Color LightOf(HallTab tab)
        {
            switch (tab)
            {
                case HallTab.Family: return Palette.Hex(0xE8876A).WithAlpha(0.24f); // the hearth the family sits round
                case HallTab.Manor: return Palette.Hex(0xFF9A48).WithAlpha(0.24f); // lamplight in its windows
                case HallTab.Armory: return Palette.Hex(0xFF7A3A).WithAlpha(0.22f); // the smith's coals
                case HallTab.Codex: return Palette.Hex(0xF2D9A0).WithAlpha(0.2f); // a reading candle
                case HallTab.Feats: return Palette.Hex(0xFFC94A).WithAlpha(0.24f); // struck gold
                case HallTab.Curses: return Palette.Hex(0xE0443C).WithAlpha(0.26f); // embers
                default: return UiColors.Sheen;
            }
        }

        private void BuildHeader()
        {
            _header = UiKit.Rect(_root, "Header", new Vector2(0.5f, 1f), new Vector2(0, -HeaderHeight * 0.5f), new Vector2(1080, HeaderHeight));
            UiKit.SubCanvas(_header, true);
            _header.gameObject.AddComponent<FocusLast>();
            var top = new Vector2(0.5f, 1f);

            _crest = _ui.Chrome.Medallion(_header, "Crest", new Vector2(0, 1), new Vector2(UiSpace.Edge + UiSpace.Row * 0.5f, -96), UiSpace.Row, IconId.Bloodline, Palette.Cape, UiColors.Ivory);
            _settings = _ui.Chrome.Button(_header, "Settings", null, new Vector2(1, 1), new Vector2(-UiSpace.Edge - UiSpace.Row * 0.5f, -96), new Vector2(UiSpace.Row, UiSpace.Row), ButtonKind.Secondary,
                () =>
                {
                    _ui.Play(UiCue.Click);
                    OpenSettings?.Invoke();
                }, IconId.Settings);

            _title = _ui.Type.Text(_header, "Title", "GABALIO'S DEN", TextStyle.Title, top, new Vector2(0, -88), new Vector2(724, 124));
            // The longer name must stay between the crest and the settings cog: it shrinks to its box.
            _title.enableAutoSizing = true;
            _title.fontSizeMax = 98;
            _title.fontSizeMin = 56;
            _title.margin = new Vector4(10, 0, 10, 0); // glyphs overhang their advance a little
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            MagicText.On(_title).Shimmer(true, 4.2f, 1.2f);

            // The house line is a button: a tap opens the sheet that renames the house. The quill says so.
            var rename = UiKit.Rect(_header, "RenameHouse", top, new Vector2(0, -170), new Vector2(760, RenameTapHeight));
            // The tap reaches past the line to a thumb's 122 units; nothing else here takes a tap.
            UiKit.Image(rename, null, new Color(0, 0, 0, 0), false, true).raycastPadding = new Vector4(0, -14, 0, -14);
            _renameButton = rename.gameObject.AddComponent<Button>();
            _renameButton.transition = Selectable.Transition.None;
            var navigation = _renameButton.navigation;
            navigation.mode = Navigation.Mode.None;
            _renameButton.navigation = navigation;
            _renameButton.onClick.AddListener(() =>
            {
                _ui.Play(UiCue.Click);
                Motion.Punch(_house.rectTransform, 0.06f, 0.2f);
                RenameHouse?.Invoke();
            });

            _house = _ui.Type.Text(_header, "House", "The House of ...", TextStyle.LoreItalic, top, new Vector2(0, -164), new Vector2(760, 54));
            _house.fontSize = 42;
            _house.color = TypeKit.Parchment;
            _house.textWrappingMode = TextWrappingModes.NoWrap;
            _house.enableAutoSizing = true;
            _house.fontSizeMax = 42;
            _house.fontSizeMin = UiSpace.MinText;
            _quill = _ui.Chrome.Icon(_header, "Quill", IconId.Quill, top, new Vector2(300, -164), 34, UiColors.Gold.WithAlpha(0.85f));

            // Two pills, each as wide as its words need, centred together under the name (see LayoutPills).
            _walletPill = _ui.Chrome.Panel(_header, "Wallet", top, new Vector2(-176, PillY), new Vector2(316, PillHeight), PanelStyle.Row);
            _coin = UiKit.Rect(_walletPill, "Coin", new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(54, 54));
            UiKit.Image(_coin, SpriteFactory.Coin, Color.white);
            _walletText = _ui.Type.Text(_walletPill, "Gold", "0", TextStyle.Number, new Vector2(0, 0.5f), new Vector2(PillTextX, 1), new Vector2(190, 70), TextAlignmentOptions.Left);
            _walletText.rectTransform.pivot = new Vector2(0, 0.5f);
            _walletText.color = UiColors.Gold;
            _walletText.textWrappingMode = TextWrappingModes.NoWrap;
            _wallet = RollingNumber.On(_walletText);

            _generationPill = _ui.Chrome.Panel(_header, "Generation", top, new Vector2(176, PillY), new Vector2(316, PillHeight), PanelStyle.Row);
            _ui.Chrome.Icon(_generationPill, "Icon", IconId.Family, new Vector2(0, 0.5f), new Vector2(50, 0), 50, UiColors.Gold);
            _generation = _ui.Type.Text(_generationPill, "Text", "GENERATION I", TextStyle.Label, new Vector2(0, 0.5f), new Vector2(PillTextX, 0), new Vector2(220, 60), TextAlignmentOptions.Left);
            _generation.rectTransform.pivot = new Vector2(0, 0.5f);
            _generation.textWrappingMode = TextWrappingModes.NoWrap;
            _generation.color = TypeKit.Ivory;
            _generation.characterSpacing = 3f;
            _generation.fontSize = UiSpace.MinText;
        }

        private const float PillY = -246f;
        private const float PillHeight = 84f;

        /// <summary>Where a pill's words start (after its icon), and the room left after them.</summary>
        private const float PillTextX = 90f;
        private const float PillPad = 30f;

        /// <summary>Sizes the two pills to their words, whatever the language, and centres the pair.</summary>
        private void LayoutPills()
        {
            float gold = Mathf.Ceil(TextPipe.Preferred(_walletText, _family.Wallet.ToString()).x) + 6f;
            float years = Mathf.Ceil(TextPipe.Preferred(_generation, _generation.text).x) + 6f;
            float wallet = Mathf.Max(260f, PillTextX + gold + PillPad);
            float generation = Mathf.Max(260f, PillTextX + years + PillPad);
            float left = -(wallet + UiSpace.Gap + generation) * 0.5f;
            _walletPill.sizeDelta = new Vector2(wallet, PillHeight);
            _walletPill.anchoredPosition = new Vector2(left + wallet * 0.5f, PillY);
            _walletText.rectTransform.sizeDelta = new Vector2(wallet - PillTextX - 12f, 70f);
            _generationPill.sizeDelta = new Vector2(generation, PillHeight);
            _generationPill.anchoredPosition = new Vector2(left + wallet + UiSpace.Gap + generation * 0.5f, PillY);
            _generation.rectTransform.sizeDelta = new Vector2(generation - PillTextX - 12f, 60f);
        }

        private void BuildTabBar()
        {
            _tabBar = UiKit.Rect(_root, "TabBar", new Vector2(0.5f, 0f), new Vector2(0, TabBarHeight * 0.5f), new Vector2(0, TabBarHeight));
            _tabBar.anchorMin = new Vector2(0, 0);
            _tabBar.anchorMax = new Vector2(1, 0);
            _tabBar.sizeDelta = new Vector2(0, TabBarHeight);
            UiKit.SubCanvas(_tabBar, true);
            var plate = UiKit.Stretch(_tabBar, "Plate");
            // Down past the home indicator to the screen's edge, and across a window wider than the interface's column.
            plate.offsetMin = new Vector2(-SafeArea.SideBleed, -SafeArea.Bleed);
            plate.offsetMax = new Vector2(SafeArea.SideBleed, 0);
            _ui.Chrome.Dress(plate, PanelStyle.Glass);

            // The open tab stands on a lit plate that slides with the gold bar: a shape, not only a colour, says which one it is.
            var lit = _ui.Chrome.Sprite(_tabBar, "Lit", UiArt.FillSmall, new Vector2(0.5f, 0.5f), new Vector2(TabX(HallTab.Descend), LitY), new Vector2(TabWidth, TabBarHeight - 28f), Color.white, true);
            lit.gameObject.AddComponent<VerticalGradient>().Set(UiColors.Gold.WithAlpha(0.3f), UiColors.Gold.WithAlpha(0.04f));
            _lit = lit.rectTransform;
            var row = UiKit.Rect(_tabBar, "Tabs", new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(TabWidth * TabCount, TabBarHeight));
            for (int i = 0; i < TabOrder.Length; i++)
            {
                var tab = TabOrder[i];
                int index = (int)tab;
                _tabs[index] = TabButton.Create(_ui, row, TabNames[index], TabIcons[index], new Vector2(TabX(tab), 0), new Vector2(TabWidth, TabBarHeight - 20), () => Select(tab));
            }

            row.gameObject.AddComponent<FocusTabs>().Step = StepTab;
            _underline = _ui.Chrome.Sprite(row, "Underline", UiArt.Pill, new Vector2(0.5f, 1f), new Vector2(0, -8), new Vector2(116, 8), UiColors.Gold, true).rectTransform;
            _underline.GetComponent<Image>().pixelsPerUnitMultiplier = 8f;
            _underlineX = new Spring(TabX(HallTab.Descend));
            // A spring born at its target never steps, so the pill is put under DESCEND now, not left in the middle (Manor).
            _underline.anchoredPosition = new Vector2(_underlineX.Value, -8f);
        }

        private const float LitY = -10f;

        private static float TabX(HallTab tab) => (Array.IndexOf(TabOrder, tab) - (TabCount - 1) * 0.5f) * TabWidth;

        // ---------- Public ----------

        public void Bind(Progression family)
        {
            _family = family;
            Chronicle.Family = family;
            foreach (var page in _pages) page.Bind(family);
        }

        public void Refresh()
        {
            if (_family == null) return;
            var bloodline = _family.Bloodline;
            _house.text = "The House of " + bloodline.FamilyName;
            // The quill sits just after the last letter, and the two stay centred together.
            _house.ForceMeshUpdate(true);
            float nameWidth = _house.textBounds.size.x;
            if (!(nameWidth > 0f) || nameWidth > 760f) nameWidth = Mathf.Min(760f, _house.preferredWidth);
            _house.rectTransform.anchoredPosition = new Vector2(-QuillSpace * 0.5f, -164f);
            _quill.rectTransform.anchoredPosition = new Vector2(nameWidth * 0.5f + QuillSpace * 0.5f - 6f, -160f);
            _generation.text = "YEAR " + bloodline.Year + "  \u00B7  GEN " + Lexicon.Roman(bloodline.Generation);
            _wallet.Set(_family.Wallet, Visible);
            LayoutPills();
            var crest = HeroLooks.Crest(bloodline.Current.Look);
            _crest.Set(HouseStyle.Device, Color.Lerp(crest, Color.black, 0.25f), UiColors.Ivory);
            _ui.Chrome.SetCrest(crest);

            bool cursesOpen = _family.Curses.Unlocked;
            _tabs[(int)HallTab.Curses].SetLocked(!cursesOpen);
            _tabs[(int)HallTab.Manor].SetBadge(AnyAffordable());
            _tabs[(int)HallTab.Armory].SetBadge(GearWaits());
            if (_tab == HallTab.Family && _sheets[(int)HallTab.Family].gameObject.activeSelf) SeeUnwed();
            else _tabs[(int)HallTab.Family].SetBadge(UnwedWaits());

            foreach (var page in _pages) page.Refresh();
            RefreshCodexBadge();
        }

        /// <summary>The Codex tab wears a dot while some known entry's page has not been opened.</summary>
        public void RefreshCodexBadge() => _tabs[(int)HallTab.Codex].SetBadge(CodexPage.NewCount > 0);

        private bool AnyAffordable()
        {
            foreach (BuildingId id in Enum.GetValues(typeof(BuildingId)))
            {
                if (id != BuildingId.Barracks && _family.CheckBuild(id) == BuildCheck.Ok) return true;
            }

            foreach (var info in HeroClassCatalog.All)
            {
                if (_family.CheckUnlock(info.Id) == BuildCheck.Ok) return true;
            }

            return false;
        }

        /// <summary>True when the stash holds something better than what is worn, or something worn is broken.</summary>
        private bool GearWaits()
        {
            var locker = _family.Gear;
            foreach (var slot in GearSlots.All)
            {
                var worn = locker.Equipped(slot);
                if (worn != null && worn.IsBroken) return true;
                var best = locker.BestFor(slot);
                if (best != null && !ReferenceEquals(best, worn)) return true;
            }

            return false;
        }

        // Unwed adults the Family tab has already shown: the dot is for someone new to match, not for everyone unwed.
        private readonly HashSet<int> _unwedSeen = new HashSet<int>();

        /// <summary>True when an unwed adult of the blood could be matched now and the Family page has not been opened since they came of age.</summary>
        public bool UnwedWaits()
        {
            if (_family == null) return false;
            foreach (var heir in _family.Bloodline.Unwed())
            {
                if (!_unwedSeen.Contains(heir.Id)) return true;
            }

            return false;
        }

        private void SeeUnwed()
        {
            if (_family == null) return;
            foreach (var heir in _family.Bloodline.Unwed()) _unwedSeen.Add(heir.Id);
            _tabs[(int)HallTab.Family].SetBadge(false);
        }

        public void Show(HallTab tab = HallTab.Descend)
        {
            _root.gameObject.SetActive(true);
            _growth = false;
            _growthButton.gameObject.SetActive(false);
            _tabBar.gameObject.SetActive(true);
            Refresh();
            Motion.Fade(_group, 0f, 1f, 0.3f);
            Motion.Move(_header, new Vector2(0, -HeaderHeight * 0.5f + 40), new Vector2(0, -HeaderHeight * 0.5f), 0.38f, Ease.OutBackSoft);
            Motion.Move(_tabBar, new Vector2(0, TabBarHeight * 0.5f - 60), new Vector2(0, TabBarHeight * 0.5f), 0.38f, Ease.OutBackSoft, 0.05f);
            Select(tab, true);
            TeachGear();
        }

        // ---------- Gear lessons ----------

        /// <summary>First-meeting lesson cards of the Hall itself (off while the autopilot plays).</summary>
        public bool LessonsOn { get; set; } = true;

        private LessonCard _lessonCard;
        private Coroutine _teaching;

        /// <summary>The Hall's lesson card, once one has been shown (tests read it).</summary>
        public LessonCard LessonCard => _lessonCard;

        /// <summary>True while a lesson card of the Hall or one of its pages is up: nothing else should start under it.</summary>
        public bool Teaching => Up(_lessonCard) || Up(DescendPage.LessonCard) || Up(ArmoryPage.LessonCard)
            || Up(_pages[(int)HallTab.Manor].PageLesson) || Up(_pages[(int)HallTab.Curses].PageLesson) || Up(_pages[(int)HallTab.Feats].PageLesson)
            || Up(_pages[(int)HallTab.Family].PageLesson);

        /// <summary>
        /// Back (Escape, Android's back) on the family tree shown after a run:
        /// the tree's only way on is WHO GOES DOWN?, so Back takes it instead
        /// of leaving the app. False when the tree is not that screen.
        /// </summary>
        public bool BackFromGrowth()
        {
            if (!_growth || _growthButton == null || !_growthButton.gameObject.activeInHierarchy) return false;
            _growthButton.Press();
            return true;
        }

        private static bool Up(LessonCard card) => card != null && card.Showing;

        /// <summary>
        /// Coming home is when gear is first talked about: something to wear
        /// came back from the den, what was worn came back worn down, a boss
        /// opened a pack. Each is taught once, with the Armory's tab in the light.
        /// </summary>
        private void TeachGear()
        {
            if (_teaching != null) StopCoroutine(_teaching);
            _teaching = null;
            if (!LessonsOn || _family == null || NextGearLesson() == null) return;
            _teaching = StartCoroutine(TeachGearRoutine());
        }

        private Lesson NextGearLesson()
        {
            if (_growth || _tab == HallTab.Armory) return null;
            if (_family.Gear.Stash.Count > 0 && Unread(GearLesson.Equipping, out var equipping)) return equipping;
            if (_family.RepairAllCost > 0 && Unread(GearLesson.Durability, out var durability)) return durability;
            if (_family.UnlockedPacks.Count > 0 && Unread(GearLesson.Packs, out var packs)) return packs;
            return null;
        }

        private bool Unread(GearLesson which, out Lesson lesson)
        {
            lesson = LessonCatalog.For(which);
            return lesson != null && !_family.HasLearned(lesson);
        }

        private IEnumerator TeachGearRoutine()
        {
            // The Hall settles first (its header and tabs slide in), and another page's card goes first.
            yield return new WaitForSecondsRealtime(0.7f);
            while (LessonsOn && _root.gameObject.activeInHierarchy)
            {
                var descend = DescendPage.LessonCard;
                if (descend != null && descend.Showing)
                {
                    yield return null;
                    continue;
                }

                var lesson = NextGearLesson();
                if (lesson == null) break;
                if (_lessonCard == null) _lessonCard = LessonCard.Create(_ui);
                // The card lights the Armory tab: tapping it there closes the card and opens the Armory.
                _lessonCard.TapThrough = true;
                _family.MarkLearned(lesson);
                yield return _lessonCard.Show(lesson, LessonCard.AroundUi(ArmoryTab, 6f));
            }

            _teaching = null;
        }

        public void Hide()
        {
            Chronicle?.Dismiss();
            if (!_root.gameObject.activeSelf) return;
            _root.gameObject.SetActive(false);
        }

        /// <summary>
        /// Builds a page's words and picture before its first opening, behind the black the game starts with:
        /// on a phone the first tap on the tree or the Manor would stand still for a third of a second.
        /// </summary>
        public void Warm(HallTab tab)
        {
            var sheet = _sheets[(int)tab];
            if (_family == null || sheet.gameObject.activeSelf) return;
            bool up = _root.gameObject.activeSelf;
            _pages[(int)tab].Refresh(); // asleep: nothing is taught and nothing sounds
            _root.gameObject.SetActive(true);
            sheet.gameObject.SetActive(true);
            _pages[(int)tab].Warm();
            Canvas.ForceUpdateCanvases();
            sheet.gameObject.SetActive(false);
            _root.gameObject.SetActive(up);
        }

        public void Select(HallTab tab, bool force = false)
        {
            if (!force && tab == _tab && _sheets[(int)tab].gameObject.activeSelf) return;
            if (tab == HallTab.Curses && _family != null && !_family.Curses.Unlocked && !force)
            {
                _tabs[(int)tab].Shake();
                _ui.Deny("Beat the Shade Knight once to unlock Den Curses");
                return;
            }

            if (!force) _ui.Play(UiCue.Tab);
            var previous = _tab;
            int way = force ? 0 : Math.Sign(Array.IndexOf(TabOrder, tab) - Array.IndexOf(TabOrder, previous));
            _tab = tab;
            if (tab == HallTab.Family) SeeUnwed();
            for (int i = 0; i < _sheets.Length; i++)
            {
                bool on = i == (int)tab;
                _tabs[i].SetActive(on);
                if (!on && _sheets[i].gameObject.activeSelf && i != (int)previous) _sheets[i].gameObject.SetActive(false);
            }

            if (previous != tab && _sheets[(int)previous].gameObject.activeSelf)
            {
                var old = Holder(previous);
                Motion.Fade(old, old.alpha, 0f, 0.12f, Ease.InCubic, 0f, true);
                Motion.MoveTo(_sheets[(int)previous], _rest[(int)previous] - new Vector2(way * PageLeave, 0f), 0.14f, Ease.InCubic);
            }

            var sheet = _sheets[(int)tab];
            sheet.gameObject.SetActive(true);
            sheet.SetAsLastSibling();
            var group = Holder(tab);
            Motion.Fade(group, 0f, 1f, 0.16f, Ease.OutCubic, 0.03f);
            var rest = _rest[(int)tab];
            Motion.Move(sheet, rest + (way == 0 ? new Vector2(0, -26f) : new Vector2(way * PageArrive, 0f)), rest, 0.22f, Ease.OutBackSoft, 0.03f);
            float scrim = tab == HallTab.Descend ? 0f : 0.5f;
            Motion.Tint(_scrim, _scrim.color, new Color(0.02f, 0.01f, 0.04f, scrim), 0.25f);
            _underlineX.Target = TabX(tab);
            _pages[(int)tab].Refresh();
            _pages[(int)tab].Shown();
        }

        /// <summary>The next tab along the bar (or the one before), round the ends; Curses is stepped over while it is locked.</summary>
        private void StepTab(int step)
        {
            if (_growth) return;
            int at = Array.IndexOf(TabOrder, _tab);
            for (int i = 0; i < TabOrder.Length; i++)
            {
                at = (at + step + TabOrder.Length) % TabOrder.Length;
                if (TabOrder[at] == HallTab.Curses && _family != null && !_family.Curses.Unlocked) continue;
                Select(TabOrder[at]);
                return;
            }
        }

        private static readonly string[] TabKeys = Array.ConvertAll((HallTab[])Enum.GetValues(typeof(HallTab)), t => "Hall " + t);

        /// <summary>The page in front, by name, for the focus ring's memory.</summary>
        public string PageKey => _growth ? "Hall growth" : TabKeys[(int)_tab];

        /// <summary>
        /// A page comes in from the side its tab is on and the old one goes out the other way,
        /// so the bar and the pages read as one strip. Short moves: the new page is up in a quarter of a second.
        /// </summary>
        private const float PageArrive = 150f;

        private const float PageLeave = 90f;

        private CanvasGroup Holder(HallTab tab)
        {
            var holder = _sheets[(int)tab];
            var group = holder.GetComponent<CanvasGroup>();
            if (group == null) group = holder.gameObject.AddComponent<CanvasGroup>();
            return group;
        }

        /// <summary>
        /// The lineage moment after a run: the tree opens on the newest
        /// generation, the fallen heir's fate writes itself, the children who
        /// wait pop in, and one button leads to them.
        /// </summary>
        public void ShowGrowth() => ShowGrowth(null);

        /// <summary>
        /// The lineage moment with what the years brought: the tree opens on
        /// the heir, the newcomers pop in, and "Meanwhile at the manor" lists
        /// the step's weddings, births, deaths and comings of age over it.
        /// </summary>
        public void ShowGrowth(IReadOnlyList<ChronicleEvent> chronicle)
        {
            Show(HallTab.Family);
            _growth = true;
            _tabBar.gameObject.SetActive(false);
            _growthButton.gameObject.SetActive(true);
            Motion.Scale(_growthButton.Rect, 0.6f, 1f, 0.4f, Ease.OutBack, 0.9f);
            FamilyPage.Celebrate(chronicle);
            if (chronicle != null && chronicle.Count > 0) Chronicle.Show(chronicle);
        }

        /// <summary>"Meanwhile at the manor": the chronicle sheet.</summary>
        public ChronicleSheet Chronicle { get; private set; }

        public bool InGrowth => _growth;

        /// <summary>How many founding banners have played, and the house name on the last one (tests read them).</summary>
        public int Foundings { get; private set; }

        public string LastFounding { get; private set; }

        /// <summary>The founding banner of a brand-new family: the house name writes itself over the Hall.</summary>
        public void Founding(string familyName, string founder)
        {
            Foundings++;
            LastFounding = familyName;
            var banner = UiKit.Rect(_ui.Overlay, "Founding", new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1080, 360));
            banner.SetAsFirstSibling(); // over the Hall, under any sheet that is opened meanwhile
            var group = banner.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            _ui.Chrome.Sprite(banner, "Glow", UiArt.Glow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 520), new Color(0.05f, 0.02f, 0.08f, 0.85f));
            var kicker = _ui.Type.Text(banner, "Kicker", "A NEW BLOODLINE", TextStyle.Label, new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(900, 40));
            kicker.color = UiColors.Gold;
            string language = _family != null ? _family.Language : null;
            var title = _ui.Type.Text(banner, "Title", "THE HOUSE OF " + Names.Upper(familyName, language), TextStyle.Banner, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1040, 120));
            title.fontSize = 76;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = 40;
            title.fontSizeMax = 76;
            var sub = _ui.Type.Text(banner, "Founder", founder + " founds the family and walks to the den.", TextStyle.LoreItalic, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(940, 60));
            sub.color = TypeKit.Ivory;
            _ui.Chrome.Divider(banner, new Vector2(0.5f, 0.5f), new Vector2(0, -116), 600f);
            MagicText.On(title).SpellIn(0.05f, true);
            MagicText.On(sub).SpellIn(0.018f, false, 0f, 0.2f);
            Motion.Fade(group, 0f, 1f, 0.3f);
            Motion.Fade(group, 1f, 0f, 0.6f, Ease.InCubic, 4.2f, true);
            _ui.Play(UiCue.Reveal);
        }

        public void PunchWallet() => Motion.Punch(_coin, 0.3f, 0.25f);

        internal void RaiseDescend(GameModeId mode) => Descend?.Invoke(mode);

        internal void RaiseChooseHeir() => ChooseHeir?.Invoke();

        /// <summary>The DESCEND button, for the autopilot and tests.</summary>
        public void PressDescend() => DescendPage.DescendButton.Press();

        private void Update()
        {
            if (!_underlineX.Settled)
            {
                _underlineX.Step(Time.unscaledDeltaTime, 520f, 34f);
                _underline.anchoredPosition = new Vector2(_underlineX.Value, -8f);
                _lit.anchoredPosition = new Vector2(_underlineX.Value, LitY);
            }
        }

        // ---------- Tab button ----------

        private sealed class TabButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            /// <summary>Label size in canvas units (the canvas is 1080 wide); HomeLayoutTests holds a floor under it.</summary>
            private const float LabelSize = 32f;

            private Image _icon;
            private Image _glow;
            private Image _lock;
            private Image _badge;
            private TextMeshProUGUI _label;
            private RectTransform _iconRt;
            private Action _onClick;
            private bool _active;
            private bool _locked;
            private Spring _press = new Spring(0f);

            public static TabButton Create(UiContext ui, RectTransform parent, string name, IconId icon, Vector2 at, Vector2 size, Action onClick)
            {
                var rt = UiKit.Rect(parent, "Tab " + name, new Vector2(0.5f, 0.5f), at, size);
                var tab = rt.gameObject.AddComponent<TabButton>();
                tab._onClick = onClick;
                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var button = rt.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                var nav = button.navigation;
                nav.mode = Navigation.Mode.None;
                button.navigation = nav;
                button.onClick.AddListener(() => tab._onClick?.Invoke());
                tab._glow = ui.Chrome.Sprite(rt, "Glow", UiArt.Glow, new Vector2(0.5f, 0.5f), new Vector2(0, 24), new Vector2(170, 150), new Color(1f, 0.78f, 0.36f, 0f));
                tab._icon = ui.Chrome.Icon(rt, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0, 28), 58, TypeKit.Parchment);
                tab._iconRt = tab._icon.rectTransform;
                // Semi-bold and LabelSize units tall (12 px on a 390-wide phone): seven tabs side by side
                // left the old 25-unit labels at 9 px, too small to read.
                tab._label = ui.Type.Text(rt, "Label", name, TextStyle.BodyStrong, new Vector2(0.5f, 0.5f), new Vector2(0, -38), new Vector2(size.x - 4, 44));
                tab._label.enableAutoSizing = true;
                tab._label.fontSizeMax = LabelSize;
                tab._label.fontSizeMin = LabelSize - 0.5f; // on a 390x664 phone the canvas is wider than 1080, so 31.5 units are 30 px
                tab._label.fontSize = LabelSize;
                tab._label.textWrappingMode = TextWrappingModes.NoWrap;
                tab._lock = ui.Chrome.Icon(rt, "Lock", IconId.Lock, new Vector2(0.5f, 0.5f), new Vector2(30, 54), 30, TypeKit.Parchment);
                tab._lock.enabled = false;
                tab._badge = ui.Chrome.Sprite(rt, "Badge", UiArt.Disc, new Vector2(0.5f, 0.5f), new Vector2(36, 54), new Vector2(22, 22), UiColors.Gold);
                tab._badge.enabled = false;
                tab.SetActive(false);
                return tab;
            }

            public void SetActive(bool active)
            {
                _active = active;
                // A locked tab is still plainly a tab: dimmer than the others, with its lock, but readable.
                var ink = _active ? UiColors.Gold : TypeKit.Parchment.WithAlpha(_locked ? 0.6f : 0.9f);
                Motion.TintTo(_icon, ink, 0.18f);
                _label.color = _active ? UiColors.Gold : TypeKit.Parchment.WithAlpha(_locked ? 0.7f : 1f);
                Motion.TintTo(_glow, new Color(1f, 0.78f, 0.36f, _active ? 0.28f : 0f), 0.22f);
                if (_active) Motion.Scale(_iconRt, 0.82f, 1f, 0.3f, Ease.OutBack);
            }

            public void SetLocked(bool locked)
            {
                _locked = locked;
                _lock.enabled = locked;
                SetActive(_active);
            }

            public void SetBadge(bool on)
            {
                if (_badge.enabled == on) return;
                _badge.enabled = on;
                if (on) Motion.Scale(_badge.rectTransform, 0f, 1f, 0.3f, Ease.OutBack);
            }

            public void Shake() => Motion.Shake(_iconRt, 10f, 0.32f);

            public void OnPointerDown(PointerEventData eventData) => _press.Target = 1f;

            public void OnPointerUp(PointerEventData eventData) => _press.Target = 0f;

            public void OnPointerExit(PointerEventData eventData) => _press.Target = 0f;

            private void Update()
            {
                if (_press.Settled) return;
                _press.Step(Time.unscaledDeltaTime, 900f, 30f);
                float s = 1f - 0.08f * _press.Value;
                transform.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
