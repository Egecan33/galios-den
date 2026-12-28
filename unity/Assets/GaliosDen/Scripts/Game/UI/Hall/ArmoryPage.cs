using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Armory: everything the family does with gear between runs, on three
    /// shelves. Gear shows the six worn slots as cards with the stash under
    /// them (filtered by slot, sorted by rarity or power), with "equip best"
    /// and "repair all"; a tapped item opens its sheet. The Shrine sells one
    /// pull or ten for gold and shows its odds and its pity as plain numbers.
    /// Packs lists every pack with its price, its promise and its odds, locked
    /// ones naming the boss that opens them. Pulls and packs play a reveal.
    /// Every number comes from the core.
    /// </summary>
    public sealed class ArmoryPage : HallPage
    {
        public enum Shelf
        {
            Gear,
            Shrine,
            Packs,
        }

        private const int Columns = 3;
        private const float ColumnPitch = GearCard.Width + 12f;
        private const float RowPitch = GearCard.Height + 12f;
        private const float StashTop = 800f;

        private static readonly string[] ShelfNames = { "GEAR", "SHRINE", "PACKS" };
        private static readonly IconId[] ShelfIcons = { IconId.Armory, IconId.Shrine, IconId.Pack };

        private readonly CarvedButton[] _shelfButtons = new CarvedButton[3];
        private readonly RectTransform[] _shelfRoots = new RectTransform[3];
        private readonly CanvasGroup[] _shelfGroups = new CanvasGroup[3];
        private Shelf _shelf = Shelf.Gear;

        // Gear shelf
        private ScrollRect _gearScroll;
        private RectTransform _gearContent;
        private readonly GearCard[] _worn = new GearCard[GearSlots.Count];
        private readonly List<GearCard> _stash = new List<GearCard>();
        private readonly List<GearItem> _stashItems = new List<GearItem>();
        private readonly CarvedButton[] _filters = new CarvedButton[GearSlots.Count + 1];
        private CarvedButton _equipBest;
        private CarvedButton _repairAll;
        private CarvedButton _sort;
        private TextMeshProUGUI _shards;
        private TextMeshProUGUI _stashTitle;
        private TextMeshProUGUI _stashEmpty;
        private int _filter = -1;
        private bool _byPower;

        // Shrine shelf
        private RectTransform _shrineIcon;
        private Image _shrineGlow;
        private RectTransform _shrineStand;
        private LiveStand _shrineLive;
        private RectTransform _shrineRoot;
        private readonly List<(RectTransform Rect, float Y)> _underShrine = new List<(RectTransform, float)>();
        private float _shrineLaid = -1f;

        /// <summary>The shrine shelf as built: how far down its buttons reach, and how wide the shrine itself is.</summary>
        private const float ShrineShelfHeight = 1014f, ShrineWidth = 256f;
        private readonly TextMeshProUGUI[] _rates = new TextMeshProUGUI[GearRarities.Count];
        private TextMeshProUGUI _epicText;
        private TextMeshProUGUI _legendText;
        private TextMeshProUGUI _pulls;
        private FillBar _epicBar;
        private FillBar _legendBar;
        private bool _pityShown;
        private CarvedButton _pullOne;
        private CarvedButton _pullTen;

        // Packs shelf
        private RectTransform _packContent;
        private readonly List<PackCard> _packs = new List<PackCard>();

        private IRandom _dice;
        private LessonCard _lessonCard;

        /// <summary>The shelf in front.</summary>
        public Shelf Showing => _shelf;

        /// <summary>The sheet a tapped item opens.</summary>
        public GearSheet Sheet { get; private set; }

        /// <summary>The reveal the shrine and the packs play.</summary>
        public GearReveal Reveal { get; private set; }

        /// <summary>Off for the autopilot: no lesson card ever waits for a tap that will not come.</summary>
        public bool LessonsOn { get; set; } = true;

        /// <summary>The lesson card in use, once the first lesson has been shown here.</summary>
        public LessonCard LessonCard => _lessonCard;

        /// <summary>The dice the shrine and the packs roll with (a seeded stream in tests and seeded sessions).</summary>
        public IRandom Dice
        {
            get => _dice ?? (_dice = new SeededRandom((ulong)DateTime.UtcNow.Ticks));
            set => _dice = value;
        }

        public CarvedButton EquipBestButton => _equipBest;

        public CarvedButton RepairAllButton => _repairAll;

        public CarvedButton SortButton => _sort;

        public CarvedButton PullOneButton => _pullOne;

        public CarvedButton PullTenButton => _pullTen;

        /// <summary>The card of a worn slot.</summary>
        public GearCard WornCard(GearSlot slot) => _worn[(int)slot];

        /// <summary>How many stash cards are on the shelf after the filter.</summary>
        public int StashShown => _stashItems.Count;

        /// <summary>A stash card by its place in the list.</summary>
        public GearCard StashCard(int index) => _stash[index];

        /// <summary>The first card on the shelf showing a shiny item (worn first), or null.</summary>
        public GearCard ShinyCard()
        {
            foreach (var card in _worn)
            {
                if (card != null && card.gameObject.activeInHierarchy && card.Item != null && card.Item.IsShiny) return card;
            }

            foreach (var card in _stash)
            {
                if (card != null && card.gameObject.activeInHierarchy && card.Item != null && card.Item.IsShiny) return card;
            }

            return null;
        }

        /// <summary>The slot the stash is filtered to; null shows every slot.</summary>
        public GearSlot? Filter => _filter < 0 ? (GearSlot?)null : (GearSlot)_filter;

        public bool SortedByPower => _byPower;

        public string ShardsText => _shards.text;

        /// <summary>What the shrine shelf says about its price: gold, and only gold.</summary>
        public const string ShrineNote = "The shrine takes gold and nothing else.";

        public string RateText(GearRarity rarity) => _rates[(int)rarity].text;

        public string EpicPityText => _epicText.text;

        public string LegendaryPityText => _legendText.text;

        /// <summary>The buy button of a pack's card.</summary>
        public CarvedButton PackButton(PackId id) => _packs[(int)id].Buy;

        public string PackLockText(PackId id) => _packs[(int)id].LockLine.text;

        public string PackOddsText(PackId id) => _packs[(int)id].Odds.text;

        // ---------- Build ----------

        protected override void Build()
        {
            for (int i = 0; i < _shelfButtons.Length; i++)
            {
                var shelf = (Shelf)i;
                _shelfButtons[i] = Ui.Chrome.Button(Root, ShelfNames[i], ShelfNames[i], new Vector2(0.5f, 1f), new Vector2((i - 1f) * 326f, -52), new Vector2(314, 100),
                    ButtonKind.Secondary, () => Pick(shelf), ShelfIcons[i]);
                var root = UiKit.Stretch(Root, ShelfNames[i] + " Shelf");
                root.offsetMax = new Vector2(0, -118);
                _shelfRoots[i] = root;
                _shelfGroups[i] = root.gameObject.AddComponent<CanvasGroup>();
            }

            CarvedButton.SameSize(_shelfButtons);

            BuildGear(_shelfRoots[(int)Shelf.Gear]);
            BuildShrine(_shelfRoots[(int)Shelf.Shrine]);
            BuildPacks(_shelfRoots[(int)Shelf.Packs]);
            for (int i = 0; i < _shelfRoots.Length; i++) _shelfRoots[i].gameObject.SetActive(i == (int)_shelf);

            Sheet = GearSheet.Create(Ui);
            Sheet.Parted += (item, got, sold) =>
            {
                if (sold) Hall.PunchWallet();
                else Motion.Punch(_shards.rectTransform, 0.2f, 0.26f);
            };
            Reveal = GearReveal.Create(Ui);
        }

        private void BuildGear(RectTransform root)
        {
            _gearScroll = UiKit.Scroll(root, "Gear", Vector4.zero, out _gearContent);
            var top = new Vector2(0.5f, 1f);
            var chrome = Ui.Chrome;

            var worn = Ui.Type.Text(_gearContent, "WornTitle", "WORN", TextStyle.Label, top, new Vector2(-330, -26), new Vector2(300, 34), TextAlignmentOptions.Left);
            worn.color = UiColors.Gold;
            chrome.Icon(_gearContent, "ShardIcon", IconId.Shard, top, new Vector2(232, -26), 36, Color.Lerp(UiColors.Magic, Color.white, 0.3f));
            _shards = Ui.Type.Text(_gearContent, "Shards", "0 shards", TextStyle.Label, top, new Vector2(376, -26), new Vector2(240, 42), TextAlignmentOptions.Left);
            _shards.color = Color.Lerp(UiColors.Magic, Color.white, 0.4f);
            OneLine(_shards, 32f, 26f);

            for (int i = 0; i < _worn.Length; i++)
            {
                float x = (i % Columns - 1) * ColumnPitch;
                float y = -54f - GearCard.Height * 0.5f - (i / Columns) * RowPitch;
                _worn[i] = GearCard.Create(Ui, _gearContent, "Worn " + GearSlots.All[i], top, new Vector2(x, y), TapWorn);
                _worn[i].ShowEmpty(GearSlots.All[i]);
            }

            float buttons = -54f - 2f * RowPitch - 62f;
            _equipBest = chrome.Button(_gearContent, "EquipBest", "EQUIP BEST", top, new Vector2(-247, buttons), new Vector2(482, 104), ButtonKind.Secondary, EquipBest, IconId.Armory);
            _repairAll = chrome.Button(_gearContent, "RepairAll", "REPAIR ALL", top, new Vector2(247, buttons), new Vector2(482, 104), ButtonKind.Secondary, RepairAll, IconId.Forge);
            _equipBest.LockedTap += reason => Ui.Deny(reason);
            _repairAll.LockedTap += reason => Ui.Deny(reason);

            float header = buttons - 52f - 64f;
            _stashTitle = Ui.Type.Text(_gearContent, "StashTitle", "STASH", TextStyle.Label, top, new Vector2(-190, header), new Vector2(580, 34), TextAlignmentOptions.Left);
            _stashTitle.color = UiColors.Gold;
            _stashTitle.textWrappingMode = TextWrappingModes.NoWrap;
            _sort = chrome.Button(_gearContent, "Sort", "BY RARITY", top, new Vector2(330, header), new Vector2(318, 96), ButtonKind.Secondary, ToggleSort, IconId.Reroll);

            float filters = header - 48f - 60f;
            for (int i = 0; i < _filters.Length; i++)
            {
                int slot = i - 1;
                _filters[i] = chrome.Button(_gearContent, slot < 0 ? "Filter All" : "Filter " + GearSlots.All[slot], null, top, new Vector2((i - 3f) * 140f, filters), new Vector2(132, 96),
                    ButtonKind.Secondary, () => SetFilter(slot), slot < 0 ? IconId.Armory : GearUi.SlotIcon(GearSlots.All[slot]));
            }

            _stashEmpty = Ui.Type.Text(_gearContent, "StashEmpty", string.Empty, TextStyle.LoreItalic, top, new Vector2(0, -StashTop - 70f), new Vector2(900, 120));
            _stashEmpty.color = UiColors.Faint;
        }

        private void BuildShrine(RectTransform root)
        {
            var chrome = Ui.Chrome;
            var type = Ui.Type;
            var top = new Vector2(0.5f, 1f);

            _shrineRoot = root;
            _shrineStand = UiKit.Rect(root, "Stand", top, new Vector2(0, -114), new Vector2(ShrineWidth, ShrineWidth));
            _shrineGlow = chrome.Sprite(_shrineStand, "Glow", UiArt.Glow, new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(520, 420), UiColors.Gold.WithAlpha(0.22f));
            _shrineIcon = UiKit.Rect(_shrineStand, "Shrine", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ShrineWidth, ShrineWidth));
            Pictured(chrome, _shrineIcon, IconId.Shrine, 196, UiColors.Gold, PhotoSubject.Shrine());
            _shrineLive = LiveStand.Create(_shrineIcon, PhotoSubject.Shrine(), new Vector2(ShrineWidth, ShrineWidth) * 1.08f);
            var say = type.Text(root, "GoldOnly", ShrineNote, TextStyle.LoreItalic, top, new Vector2(0, -258), new Vector2(920, 48));
            say.color = UiColors.Parchment;
            say.fontSize = 32;

            // The odds, in plain numbers.
            var odds = chrome.Panel(root, "Odds", top, new Vector2(0, -400), new Vector2(960, 210), PanelStyle.Row);
            var oddsTitle = type.Text(odds, "Title", "THE ODDS OF EVERY PULL", TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(900, 42));
            oddsTitle.color = UiColors.Gold;
            oddsTitle.fontSize = 32;
            for (int i = 0; i < GearRarities.Count; i++)
            {
                var rarity = (GearRarity)i;
                float x = (i - 2f) * 184f;
                var colour = Color.Lerp(GearUi.RarityColor(rarity), Color.white, 0.25f);
                var name = type.Text(odds, "Name" + i, GearUi.RarityName(rarity), TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(x, -86), new Vector2(182, 42));
                name.color = colour;
                name.fontStyle &= ~FontStyles.UpperCase;
                name.characterSpacing = 0f; // five words side by side, long ones in German
                OneLine(name, 32f, 26f);
                _rates[i] = type.Text(odds, "Rate" + i, string.Empty, TextStyle.Number, new Vector2(0.5f, 1f), new Vector2(x, -138), new Vector2(180, 60));
                _rates[i].color = colour;
                _rates[i].textWrappingMode = TextWrappingModes.NoWrap;
            }

            // The pity: how far the next sure Epic and Legendary are.
            var pity = chrome.Panel(root, "Pity", top, new Vector2(0, -642), new Vector2(960, 250), PanelStyle.Row);
            var pityTitle = type.Text(pity, "Title", "THE SHRINE'S PROMISES", TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(900, 42));
            pityTitle.color = UiColors.Gold;
            pityTitle.fontSize = 32;
            _epicText = PityLine(pity, "Epic", -82f, GearRarity.Epic, out _epicBar);
            _legendText = PityLine(pity, "Legendary", -154f, GearRarity.Legendary, out _legendBar);
            _pulls = type.Text(pity, "Pulls", string.Empty, TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, 32), new Vector2(900, 42));
            _pulls.fontSize = UiSpace.MinText;
            _pulls.color = UiColors.Faint;

            var ten = type.Text(root, "TenNote", Loc.Format("Ten pulls at once cost less and always hold a {rarity} or better. A copy of what you own breaks into shards.",
                ("rarity", GearUi.Tinted(GearUi.RarityName(ShrineTuning.TenPullFloor), Color.Lerp(GearUi.RarityColor(ShrineTuning.TenPullFloor), Color.white, 0.25f)))),
                TextStyle.Caption, top, new Vector2(0, -826), new Vector2(940, 92));
            ten.fontSize = UiSpace.MinText;
            ten.color = UiColors.Parchment;

            _pullOne = chrome.Button(root, "PullOne", "PULL ONCE", top, new Vector2(-244, -950), new Vector2(468, 128), ButtonKind.Secondary, () => Pull(1), IconId.Coin);
            _pullTen = chrome.Button(root, "PullTen", "PULL TEN", top, new Vector2(244, -950), new Vector2(468, 128), ButtonKind.Primary, () => Pull(ShrineTuning.TenPulls), IconId.Coin);
            _pullOne.LockedTap += reason => Ui.Deny(reason);
            _pullTen.LockedTap += reason => Ui.Deny(reason);

            foreach (RectTransform child in root)
                if (child != _shrineStand) _underShrine.Add((child, child.anchoredPosition.y));
        }

        /// <summary>On a tall phone the shrine takes the room the shelf has left over, and the rest stands under it.</summary>
        private void LayShrine()
        {
            float height = _shrineRoot.rect.height;
            if (Mathf.Approximately(height, _shrineLaid)) return;
            _shrineLaid = height;
            float grow = Mathf.Clamp(height - ShrineShelfHeight - 40f, 0f, 420f);
            _shrineStand.anchoredPosition = new Vector2(0f, -114f - grow * 0.5f);
            _shrineStand.localScale = Vector3.one * ((ShrineWidth + grow) / ShrineWidth);
            _shrineLive.Scale = _shrineStand.localScale.x;
            foreach (var (rect, y) in _underShrine) rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y - grow);
        }

        private void LateUpdate()
        {
            if (_shelf == Shelf.Shrine && _shrineRoot != null) LayShrine();
        }

        /// <summary>Fills <paramref name="rt"/> with a photograph; the drawn icon stands there until it is taken.</summary>
        private static PhotoView Pictured(Chrome chrome, RectTransform rt, IconId standIn, float size, Color colour, PhotoSubject subject)
        {
            var centre = new Vector2(0.5f, 0.5f);
            var icon = chrome.Icon(rt, "Icon", standIn, centre, Vector2.zero, size, colour);
            var photo = PhotoView.Create(rt, "Photo", centre, Vector2.zero, rt.sizeDelta);
            photo.Changed = photographed => PhotoView.Veil(icon, photographed);
            photo.Show(subject);
            PhotoView.Veil(icon, photo.Ready);
            return photo;
        }

        /// <summary>One line that takes the largest size its box allows, between the two.</summary>
        private static void OneLine(TextMeshProUGUI label, float most, float least)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMax = most;
            label.fontSizeMin = least;
        }

        private TextMeshProUGUI PityLine(RectTransform parent, string name, float y, GearRarity rarity, out FillBar bar)
        {
            var colour = Color.Lerp(GearUi.RarityColor(rarity), Color.white, 0.2f);
            var text = Ui.Type.Text(parent, name + "Text", string.Empty, TextStyle.BodyStrong, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(880, 40), TextAlignmentOptions.Left);
            text.fontSize = UiSpace.MinText;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = colour;
            bar = FillBar.Create(Ui.Chrome, parent, name + "Bar", new Vector2(0.5f, 1f), new Vector2(0, y - 34f), new Vector2(880, 14), GearUi.RarityColor(rarity));
            return text;
        }

        private void BuildPacks(RectTransform root)
        {
            UiKit.Scroll(root, "Packs", Vector4.zero, out _packContent);
            float y = 4f;
            foreach (var pack in PackCatalog.All)
            {
                var card = PackCard.Create(Ui, _packContent, pack, y, () => Buy(pack.Id));
                card.Buy.LockedTap += reason => Ui.Deny(reason);
                _packs.Add(card);
                y += PackCard.Height + 12f;
            }

            _packContent.sizeDelta = new Vector2(0, y + 8f);
        }

        // ---------- Shelves ----------

        /// <summary>Brings a shelf to the front (the buttons, the tests, the autopilot).</summary>
        public void Pick(Shelf shelf)
        {
            if (shelf == _shelf) return;
            Ui.Play(UiCue.Tab);
            _shelf = shelf;
            for (int i = 0; i < _shelfRoots.Length; i++) _shelfRoots[i].gameObject.SetActive(i == (int)shelf);
            Motion.Fade(_shelfGroups[(int)shelf], 0f, 1f, 0.2f);
            Refresh();
            Shown();
        }

        public override void Refresh()
        {
            if (Family == null) return;
            for (int i = 0; i < _shelfButtons.Length; i++) _shelfButtons[i].SetSelected(i == (int)_shelf);
            RefreshGear();
            RefreshShrine();
            RefreshPacks();
            if (Sheet.Visible) Sheet.Refresh();
        }

        public override void Bind(Progression family)
        {
            base.Bind(family);
            Sheet.Bind(family);
        }

        public override void Shown()
        {
            switch (_shelf)
            {
                case Shelf.Gear:
                    _gearContent.anchoredPosition = Vector2.zero;
                    for (int i = 0; i < _worn.Length; i++) _worn[i].Enter(0.03f + i * 0.035f);
                    int n = Mathf.Min(_stashItems.Count, 9);
                    for (int i = 0; i < n; i++) _stash[i].Enter(0.22f + i * 0.03f);
                    // One card per visit: wearing first, then the wear that comes of it.
                    if (Family != null && Family.Gear.Stash.Count > 0) Teach(GearLesson.Equipping, EquipBestButton.Rect);
                    if (Family != null && Family.RepairAllCost > 0) Teach(GearLesson.Durability, RepairAllButton.Rect);
                    var shiny = ShinyCard();
                    if (shiny != null) Teach(GearLesson.Shiny, shiny.Rect);
                    break;
                case Shelf.Shrine:
                    LayShrine();
                    Motion.Scale(_shrineIcon, 0.7f, 1f, 0.45f, Ease.OutBack);
                    Motion.Tint(_shrineGlow, UiColors.Gold.WithAlpha(0f), UiColors.Gold.WithAlpha(0.22f), 0.5f);
                    Motion.Scale(_pullOne.Rect, 0.8f, 1f, 0.3f, Ease.OutBack, 0.12f);
                    Motion.Scale(_pullTen.Rect, 0.8f, 1f, 0.3f, Ease.OutBack, 0.18f);
                    Teach(GearLesson.Shrine, _pullTen.Rect);
                    break;
                default:
                    _packContent.anchoredPosition = Vector2.zero;
                    for (int i = 0; i < _packs.Count; i++) _packs[i].Enter(0.03f + i * 0.05f);
                    if (Family != null && Family.UnlockedPacks.Count > 0) Teach(GearLesson.Packs, _packs[(int)Family.UnlockedPacks[0].Id].Rect);
                    break;
            }
        }

        /// <summary>Shows a gear lesson once, with <paramref name="spot"/> in the light. Never for the autopilot.</summary>
        private void Teach(GearLesson which, RectTransform spot)
        {
            var lesson = LessonCatalog.For(which);
            if (!LessonsOn || Family == null || Family.HasLearned(lesson) || !isActiveAndEnabled) return;
            if (_lessonCard != null && _lessonCard.Showing) return;
            if (_lessonCard == null) _lessonCard = LessonCard.Create(Ui);
            Family.MarkLearned(lesson);
            StartCoroutine(_lessonCard.Show(lesson, LessonCard.AroundUi(spot, 14f)));
        }

        // ---------- Gear ----------

        private void RefreshGear()
        {
            var locker = Family.Gear;
            _shards.text = locker.Shards == 1 ? "1 shard" : locker.Shards + " shards";
            bool betterWaits = false;
            for (int i = 0; i < _worn.Length; i++)
            {
                var slot = GearSlots.All[i];
                var item = locker.Equipped(slot);
                if (item != null) _worn[i].Show(item, !Root.gameObject.activeInHierarchy);
                else _worn[i].ShowEmpty(slot);
                var best = locker.BestFor(slot);
                if (best != null && !ReferenceEquals(best, item)) betterWaits = true;
            }

            _equipBest.SetLocked(locker.Stash.Count == 0 ? "No gear yet: find some in the den or at the shrine"
                : betterWaits ? null : "You already wear your best");
            int cost = Family.RepairAllCost;
            _repairAll.SetLabel(cost > 0 ? "REPAIR ALL  " + cost : "REPAIR ALL");
            _repairAll.SetLocked(cost <= 0 ? "Nothing worn needs mending" : CheapestRepair() > Family.Wallet ? "Needs " + CheapestRepair() + " gold" : null);

            _sort.SetLabel(_byPower ? "BY POWER" : "BY RARITY");
            for (int i = 0; i < _filters.Length; i++) _filters[i].SetSelected(i - 1 == _filter);

            // The stash: everything owned that is not worn, filtered and sorted. Cards are pooled.
            _stashItems.Clear();
            int loose = 0;
            foreach (var item in locker.Stash)
            {
                if (locker.IsEquipped(item)) continue;
                loose++;
                if (_filter >= 0 && (int)item.Slot != _filter) continue;
                _stashItems.Add(item);
            }

            var sorted = GearUi.Sorted(_stashItems, _byPower);
            _stashItems.Clear();
            _stashItems.AddRange(sorted);
            while (_stash.Count < _stashItems.Count)
            {
                _stash.Add(GearCard.Create(Ui, _gearContent, "Stash " + _stash.Count, new Vector2(0.5f, 1f), Vector2.zero, TapStash));
            }

            for (int i = 0; i < _stash.Count; i++)
            {
                bool on = i < _stashItems.Count;
                var card = _stash[i];
                if (card.gameObject.activeSelf != on) card.gameObject.SetActive(on);
                if (!on) continue;
                Motion.Kill(card.Rect);
                Motion.Kill(card.Group);
                card.Group.alpha = 1f;
                card.Home = new Vector2((i % Columns - 1) * ColumnPitch, -StashTop - GearCard.Height * 0.5f - (i / Columns) * RowPitch);
                card.Rect.anchoredPosition = card.Home;
                card.Show(_stashItems[i]);
            }

            _stashTitle.text = _filter < 0 ? "STASH  ·  " + GearUi.Count(loose).ToUpperInvariant()
                : "STASH  ·  " + _stashItems.Count + " OF " + loose + "  ·  " + GearUi.SlotName((GearSlot)_filter).ToUpperInvariant();
            bool empty = _stashItems.Count == 0;
            _stashEmpty.gameObject.SetActive(empty);
            if (empty)
            {
                _stashEmpty.text = locker.Stash.Count == 0 ? "No gear yet. Enemies in the den drop it, and the shrine sells it."
                    : loose == 0 ? "Everything you own is worn."
                    : "Nothing for this slot in the stash.";
            }

            int rows = Mathf.CeilToInt(_stashItems.Count / (float)Columns);
            _gearContent.sizeDelta = new Vector2(0, StashTop + Mathf.Max(rows * RowPitch, empty ? 160f : 0f) + 24f);
        }

        private int CheapestRepair()
        {
            int cheapest = int.MaxValue;
            foreach (var item in Family.Gear.Loadout)
            {
                int cost = item.RepairCost;
                if (cost > 0 && cost < cheapest) cheapest = cost;
            }

            return cheapest == int.MaxValue ? 0 : cheapest;
        }

        private void TapWorn(GearCard card)
        {
            if (!card.Empty)
            {
                Sheet.Open(card.Item);
                return;
            }

            // An empty slot: show what could go in it.
            bool any = false;
            foreach (var item in Family.Gear.Stash)
            {
                if (item.Slot == card.Slot) any = true;
            }

            if (!any)
            {
                Ui.Deny("No " + GearUi.SlotName(card.Slot).ToLowerInvariant() + " in the stash yet");
                return;
            }

            SetFilter((int)card.Slot);
        }

        private void TapStash(GearCard card)
        {
            if (!card.Empty) Sheet.Open(card.Item);
        }

        /// <summary>Filters the stash to one slot; -1 shows every slot.</summary>
        public void SetFilter(int slot)
        {
            Ui.Play(UiCue.Toggle);
            _filter = slot == _filter ? -1 : slot;
            RefreshGear();
            int n = Mathf.Min(_stashItems.Count, 9);
            for (int i = 0; i < n; i++) _stash[i].Enter(i * 0.025f);
        }

        private void ToggleSort()
        {
            Ui.Play(UiCue.Toggle);
            _byPower = !_byPower;
            RefreshGear();
        }

        private void EquipBest()
        {
            if (Family.InTheDen)
            {
                Ui.Deny(Progression.InTheDenLine);
                return;
            }

            int changed = Family.EquipBest();
            if (changed <= 0) return;
            Ui.Play(UiCue.Equip);
            Ui.Toast(changed == 1 ? "1 slot now wears your best" : changed + " slots now wear your best", UiColors.Gold);
            for (int i = 0; i < _worn.Length; i++) Motion.Punch(_worn[i].Rect, 0.06f, 0.24f);
        }

        private void RepairAll()
        {
            int owed = Family.RepairAllCost;
            int spent = Family.RepairWorn();
            if (spent <= 0) return;
            Ui.Play(UiCue.Repair);
            Hall.PunchWallet();
            Ui.Toast(spent < owed ? "Mended for " + spent + " gold. The rest needs " + (owed - spent) + " more." : "Mended for " + spent + " gold", UiColors.Gold);
        }

        // ---------- Shrine ----------

        private void RefreshShrine()
        {
            for (int i = 0; i < _rates.Length; i++) _rates[i].text = ShrineTuning.RatePercent[i] + "%";
            var pity = Family.Gear.Pity;
            _epicText.text = "An Epic or better within " + Pulls(pity.PullsToEpic);
            _legendText.text = "A Legendary within " + Pulls(pity.PullsToLegendary);
            // The first reading is set outright: a bar that drains from full on entry would read as a lost promise.
            _epicBar.Set(pity.SinceEpic / (float)ShrineTuning.EpicPity, !_pityShown);
            _legendBar.Set(pity.SinceLegendary / (float)ShrineTuning.LegendaryPity, !_pityShown);
            _pityShown = true;
            _pulls.text = pity.TotalPulls == 0 ? "The family has never pulled." : "The family has made " + Pulls(pity.TotalPulls) + ".";

            int one = Family.ShrineCost(1);
            int ten = Family.ShrineCost(ShrineTuning.TenPulls);
            _pullOne.SetLabel("PULL ONCE  " + one);
            _pullTen.SetLabel("PULL TEN  " + ten);
            _pullOne.SetLocked(Family.CheckShrine(1) == ShrineCheck.Ok ? null : "Needs " + one + " gold");
            _pullTen.SetLocked(Family.CheckShrine(ShrineTuning.TenPulls) == ShrineCheck.Ok ? null : "Needs " + ten + " gold");
        }

        private static string Pulls(int pulls) => pulls == 1 ? "1 pull" : pulls + " pulls";

        /// <summary>Pays for one pull or ten and plays what the shrine gives.</summary>
        public void Pull(int pulls)
        {
            if (Reveal.Showing || Family.CheckShrine(pulls) != ShrineCheck.Ok) return;
            var result = Family.PullShrine(pulls, Dice);
            if (result == null) return;
            Ui.Play(UiCue.Buy);
            Hall.PunchWallet();
            Reveal.Shrine(result, Refresh);
        }

        // ---------- Packs ----------

        private void RefreshPacks()
        {
            foreach (var card in _packs) card.Refresh(Family);
        }

        /// <summary>Buys a pack and tears it open.</summary>
        public void Buy(PackId id)
        {
            if (Reveal.Showing || Family.CheckPack(id) != PackCheck.Ok) return;
            var result = Family.BuyPack(id, Dice);
            if (result == null) return;
            Ui.Play(UiCue.Buy);
            Hall.PunchWallet();
            Reveal.Pack(result, Refresh);
        }

        /// <summary>
        /// A pack on the shelf: what it is, what it costs, what it promises
        /// and the chance of each rarity being the best thing inside. A locked
        /// pack names the boss that opens it.
        /// </summary>
        private sealed class PackCard
        {
            public const float Height = 372f;

            public RectTransform Rect;
            public CanvasGroup Group;
            public CarvedButton Buy;
            public TextMeshProUGUI LockLine;
            public TextMeshProUGUI Odds;
            private PackInfo _pack;
            private PhotoView _picture;
            private Image _glow;
            private Image _lock;
            private float _y;

            public static PackCard Create(UiContext ui, RectTransform content, PackInfo pack, float y, Action buy)
            {
                var chrome = ui.Chrome;
                var type = ui.Type;
                var card = new PackCard { _pack = pack, _y = y };
                var rt = chrome.Panel(content, "Pack " + pack.Id, new Vector2(0.5f, 1f), new Vector2(0, -y), new Vector2(-8, Height), PanelStyle.Row);
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(-8, Height);
                rt.anchoredPosition = new Vector2(0, -y);
                card.Rect = rt;
                card.Group = rt.gameObject.AddComponent<CanvasGroup>();
                var left = new Vector2(0, 1);

                card._glow = chrome.Sprite(rt, "Glow", UiArt.Glow, left, new Vector2(74, -74), new Vector2(210, 210), Color.clear);
                var picture = UiKit.Rect(rt, "Picture", left, new Vector2(74, -74), new Vector2(138, 138));
                card._picture = Pictured(chrome, picture, IconId.Pack, 88, UiColors.Ivory.WithAlpha(0.5f), PhotoSubject.Of(pack));
                card._lock = chrome.Icon(rt, "Lock", IconId.Lock, left, new Vector2(108, -106), 40, UiColors.Ivory);

                var name = type.Text(rt, "Name", pack.Name, TextStyle.Subheading, left, new Vector2(140 + 250, -44), new Vector2(500, 54), TextAlignmentOptions.Left);
                name.fontSize = 40;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                var summary = type.Text(rt, "Summary", pack.Summary, TextStyle.Caption, left, new Vector2(140 + 250, -92), new Vector2(500, 36), TextAlignmentOptions.Left);
                summary.fontSize = 26;
                summary.color = UiColors.Parchment;
                summary.textWrappingMode = TextWrappingModes.NoWrap;

                card.Buy = chrome.Button(rt, "Buy", "OPEN  " + pack.Price, new Vector2(1, 1), new Vector2(-172, -70), new Vector2(304, 108), ButtonKind.Primary, buy, IconId.Coin);

                card.LockLine = type.Text(rt, "Promise", string.Empty, TextStyle.BodyStrong, new Vector2(0.5f, 1f), new Vector2(0, -152), new Vector2(900, 40), TextAlignmentOptions.Left);
                card.LockLine.fontSize = 28;
                card.LockLine.textWrappingMode = TextWrappingModes.NoWrap;

                var title = type.Text(rt, "OddsTitle", "THE BEST ITEM INSIDE", TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(0, -200), new Vector2(900, 30), TextAlignmentOptions.Left);
                title.fontSize = 26;
                title.color = UiColors.Gold;
                var best = pack.BestOdds;
                for (int i = 0; i < GearRarities.Count; i++)
                {
                    var rarity = (GearRarity)i;
                    float x = (i - 2f) * 180f;
                    var colour = Color.Lerp(GearUi.RarityColor(rarity), Color.white, 0.25f);
                    bool possible = best[i] > 0;
                    var label = type.Text(rt, "Rarity" + i, GearUi.RarityName(rarity).ToUpperInvariant(), TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(x, -240), new Vector2(172, 32));
                    label.color = possible ? colour : UiColors.Faint;
                    OneLine(label, 25f, 20f);
                    var chance = type.Text(rt, "Chance" + i, possible ? GearUi.Chance(best[i] / 100.0) : "–", TextStyle.BodyStrong, new Vector2(0.5f, 1f), new Vector2(x, -280), new Vector2(176, 44));
                    chance.fontSize = 36;
                    chance.color = possible ? colour : UiColors.Faint;
                    chance.textWrappingMode = TextWrappingModes.NoWrap;
                }

                var slot = pack.SlotOdds;
                var each = new System.Text.StringBuilder("Each item: ");
                for (int i = 0; i < GearRarities.Count; i++)
                {
                    if (i > 0) each.Append("  ·  ");
                    each.Append(GearUi.RarityName((GearRarity)i)).Append(' ').Append(GearUi.Chance(slot[i] / 100.0));
                }

                card.Odds = type.Text(rt, "Each", each.ToString(), TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -332), new Vector2(900, 32), TextAlignmentOptions.Left);
                card.Odds.color = UiColors.Parchment;
                OneLine(card.Odds, 26f, 20f);
                return card;
            }

            public void Refresh(Progression family)
            {
                var check = family.CheckPack(_pack.Id);
                bool locked = check == PackCheck.Locked;
                string boss = BossCatalog.Get(_pack.RequiredBoss).Name;
                var floor = Color.Lerp(GearUi.RarityColor(_pack.GuaranteeFloor), Color.white, 0.25f);
                _lock.enabled = locked;
                // A locked pack stands in the dark behind its padlock.
                _picture.Image.color = locked ? new Color(0.52f, 0.48f, 0.6f) : Color.white;
                _glow.color = GearUi.RarityColor(_pack.GuaranteeFloor).WithAlpha(locked ? 0.1f : 0.3f);
                LockLine.text = locked
                    ? GearUi.Tinted("Locked: beat " + boss + " to open it", Color.Lerp(UiColors.Danger, Color.white, 0.35f))
                    : Loc.Format(Article(_pack.GuaranteeFloor) == "an" ? "Always holds an {rarity} or better" : "Always holds a {rarity} or better",
                        ("rarity", GearUi.Tinted(GearUi.RarityName(_pack.GuaranteeFloor), floor)));
                Buy.SetLabel(locked ? "LOCKED" : "OPEN  " + _pack.Price);
                Buy.SetIcon(locked ? IconId.Lock : IconId.Coin);
                Buy.SetLocked(check == PackCheck.Ok ? null : locked ? "Beat " + boss + " to unlock the " + _pack.Name : "Needs " + _pack.Price + " gold");
            }

            private static string Article(GearRarity rarity) => rarity == GearRarity.Uncommon || rarity == GearRarity.Epic ? "an" : "a";

            public void Enter(float delay)
            {
                Motion.Fade(Group, 0f, 1f, 0.2f, Ease.OutCubic, delay);
                Motion.Move(Rect, new Vector2(0, -_y - 24f), new Vector2(0, -_y), 0.3f, Ease.OutBackSoft, delay);
            }
        }
    }
}
