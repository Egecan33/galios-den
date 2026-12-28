using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Today sheet, opened from the banner at the top of the Descend
    /// page: a full-screen card with five pages (the day: the Hearth and the
    /// rotations; deeds; House Rank and the season track; the boards; the
    /// wardrobe). Rows are built when a page opens or the family changes,
    /// never per frame; the board rows are pooled. Each page teaches its
    /// lesson the first time it opens (off for the autopilot).
    /// </summary>
    public sealed partial class TodaySheet : MonoBehaviour
    {
        public enum Page
        {
            Today,
            Deeds,
            Rank,
            Boards,
            Looks,
        }

        private const float Width = 980f;
        private const float Gap = 14f;

        private static readonly string[] PageNames = { "TODAY", "DEEDS", "RANK", "BOARDS", "LOOKS" };
        private static readonly IconId[] PageIcons = { IconId.Flame, IconId.Scroll, IconId.Laurel, IconId.Podium, IconId.Shield };
        private static readonly LiveLesson[] PageLessons = { LiveLesson.Hearth, LiveLesson.Deeds, LiveLesson.Rank, LiveLesson.Boards, LiveLesson.Wardrobe };

        private UiContext _ui;
        private Progression _family;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _panel;
        private TextMeshProUGUI _date;
        private readonly CarvedButton[] _tabs = new CarvedButton[5];
        private ScrollRect _scroll;
        private RectTransform _content;
        private RectTransform _hearthFrame;
        private SceneStage _hearth;
        private string _hearthOf;

        /// <summary>The hearth over the first page (tests read it).</summary>
        public SceneStage Hearth => _hearth;

        private readonly List<GameObject> _rows = new List<GameObject>();
        private Page _page = Page.Today;
        private LessonCard _lessonCard;
        private readonly Queue<LiveLesson> _toTeach = new Queue<LiveLesson>();
        private Coroutine _teaching;
        private int _signature = -1;

        public bool Showing => SheetMotion.Up(_root);

        public Page Current => _page;

        /// <summary>Teach each page the first time it opens (off for the autopilot).</summary>
        public bool LessonsOn { get; set; } = true;

        public LessonCard LessonCard => _lessonCard;

        /// <summary>The claim and action buttons on show, by name (tests).</summary>
        public readonly Dictionary<string, CarvedButton> Buttons = new Dictionary<string, CarvedButton>();

        public static TodaySheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "TodaySheet");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<TodaySheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet._group = root.gameObject.AddComponent<CanvasGroup>();
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Showing, () => sheet.Hide());
            return sheet;
        }

        private void Build()
        {
            UiKit.Image(SafeArea.BleedOut(UiKit.Stretch(_root, "Dim")), null, new Color(0.02f, 0.01f, 0.04f, 0.86f), false, true);
            _panel = UiKit.Stretch(_root, "Panel");
            _panel.offsetMin = new Vector2(20, 30);
            _panel.offsetMax = new Vector2(-20, -60);
            _ui.Chrome.Dress(_panel, PanelStyle.Card);

            var top = new Vector2(0.5f, 1f);
            var kicker = _ui.Type.Text(_panel, "Kicker", "GABALIO'S DEN", TextStyle.Label, top, new Vector2(0, -52), new Vector2(700, 36));
            kicker.color = UiColors.Gold;
            var title = _ui.Type.Text(_panel, "Title", "TODAY", TextStyle.Heading, top, new Vector2(0, -108), new Vector2(700, 76));
            _ui.Type.Gold(title, glow: false);
            _date = _ui.Type.Text(_panel, "Date", "", TextStyle.Caption, top, new Vector2(0, -164), new Vector2(900, 40));
            _date.color = TypeKit.Parchment;
            _date.fontSize = UiSpace.MinText;
            var close = _ui.Chrome.Button(_panel, "Close", string.Empty, new Vector2(1f, 1f), new Vector2(-76, -76), new Vector2(112, 112), ButtonKind.Quiet, Hide, IconId.Close);
            Buttons["Close"] = close;

            // Five tabs across the sheet, inside its frame: the icon stands over its word, so every word keeps its size.
            const float tabWidth = 192f;
            for (int i = 0; i < _tabs.Length; i++)
            {
                var page = (Page)i;
                _tabs[i] = _ui.Chrome.Button(_panel, "Tab " + PageNames[i], PageNames[i], top, new Vector2((i - 2f) * (tabWidth + UiSpace.Xs), -250), new Vector2(tabWidth, 112),
                    ButtonKind.Secondary, () => Select(page), PageIcons[i]);
                _tabs[i].StackIcon();
            }

            CarvedButton.SameSize(_tabs);

            _scroll = UiKit.Scroll(_panel, "Body", new Vector4(26, 26, 26, 322), out _content);
            Chrome.Warm(_panel, Palette.Flame.WithAlpha(0.2f));

            // The hearth stands at the head of the day; it scrolls away with the page and is not drawn while it is out of sight.
            var art = _hearth = SceneStage.Create(_content, "HearthPicture", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 320f));
            _hearthFrame = art.Rect;
            _hearthFrame.anchorMin = new Vector2(0f, 1f);
            _hearthFrame.anchorMax = new Vector2(1f, 1f);
            _hearthFrame.pivot = new Vector2(0.5f, 1f);
            Chrome.SetIn(_hearthFrame, UiColors.ObsidianTop);
            _hearthFrame.gameObject.SetActive(false);
        }

        // ---------- Showing ----------

        public void Show(Progression family, Page page = Page.Today)
        {
            _family = family;
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            _family.Live.Refresh();
            SheetMotion.Arrive(_root, _group, _panel);
            Teach(LiveLesson.Today);
            Select(page, true);
        }

        public void Hide()
        {
            if (!Showing) return;
            _ui.Play(UiCue.Tab);
            HouseStyle.EndPreview();
            StopBoards();
            SheetMotion.Leave(_root, _group, _panel);
        }

        public void Select(Page page, bool force = false)
        {
            if (!force && page == _page) return;
            if (!force) _ui.Play(UiCue.Tab);
            if (_page == Page.Looks && page != Page.Looks) HouseStyle.EndPreview();
            if (_page == Page.Boards && page != Page.Boards) StopBoards();
            _page = page;
            for (int i = 0; i < _tabs.Length; i++) _tabs[i].SetSelected(i == (int)page);
            _signature = -1;
            _content.anchoredPosition = Vector2.zero;
            Refresh();
            Teach(PageLessons[(int)page]);
        }

        /// <summary>Rebuilds the page when the family changed (a claim, a run, a purchase).</summary>
        public void Refresh()
        {
            if (!Showing || _family == null) return;
            var live = _family.Live;
            int hours = LiveCalendar.HoursToNextDay(_family.Clock.UtcNow);
            var season = live.Season;
            _date.text = Loc.Format("{season}, day {day} of {days}  ·  new day in {hours} h",
                ("season", season.Name), ("day", LiveCalendar.DayOfSeason(live.Day) + 1), ("days", LiveCalendar.DaysPerSeason), ("hours", hours));

            int signature = Signature();
            if (signature == _signature) return;
            _signature = signature;
            Clear();
            _hearthFrame.gameObject.SetActive(_page == Page.Today);
            float y = 6f;
            switch (_page)
            {
                case Page.Today: y = BuildToday(y); break;
                case Page.Deeds: y = BuildDeeds(y); break;
                case Page.Rank: y = BuildRank(y); break;
                case Page.Boards: y = BuildBoards(y); break;
                default: y = BuildLooks(y); break;
            }

            _content.sizeDelta = new Vector2(0, y + 24f);
        }

        private int Signature()
        {
            var live = _family.Live;
            int deeds = 0;
            foreach (var d in live.Deeds.Daily) deeds = deeds * 31 + d.Progress * 2 + (d.Claimed ? 1 : 0) + d.Info.Id.GetHashCode();
            foreach (var d in live.Deeds.Weekly) deeds = deeds * 31 + d.Progress * 2 + (d.Claimed ? 1 : 0);
            return ((int)_page * 7919) ^ (live.Renown * 31) ^ (live.Sigils * 131) ^ (live.Hearth.Claimed * 1009) ^ deeds ^ (live.Day * 17)
                ^ (_family.Wallet * 3) ^ PageSignature();
        }

        private void Clear()
        {
            foreach (var go in _rows) Destroy(go);
            _rows.Clear();
            Buttons.Clear();
            Buttons["Close"] = _panel.Find("Close").GetComponent<CarvedButton>();
        }

        // ---------- Lessons ----------

        private void Teach(LiveLesson kind)
        {
            if (!LessonsOn || _family == null) return;
            var lesson = LessonCatalog.For(kind);
            if (_family.HasLearned(lesson) || _toTeach.Contains(kind)) return;
            _toTeach.Enqueue(kind);
            if (_teaching == null) _teaching = StartCoroutine(Teaching());
        }

        private IEnumerator Teaching()
        {
            yield return null;
            while (_toTeach.Count > 0 && Showing)
            {
                var kind = _toTeach.Dequeue();
                var lesson = LessonCatalog.For(kind);
                if (_family.HasLearned(lesson)) continue;
                if (_lessonCard == null) _lessonCard = LessonCard.Create(_ui);
                _family.MarkLearned(lesson);
                Rect? spot = null;
                int page = Array.IndexOf(PageLessons, kind);
                if (page >= 0) spot = LessonCard.AroundUi(_tabs[page].Rect, 10f);
                yield return _lessonCard.Show(lesson, spot);
            }

            _toTeach.Clear();
            _teaching = null;
        }

        // ---------- Building blocks ----------

        private RectTransform Card(ref float y, float height, string name)
        {
            var rt = _ui.Chrome.Panel(_content, name, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, height), PanelStyle.Row);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(-8, height);
            rt.anchoredPosition = new Vector2(0, -y);
            _rows.Add(rt.gameObject);
            y += height + Gap;
            return rt;
        }

        private TextMeshProUGUI Heading(ref float y, string text, string right = null)
        {
            var rt = UiKit.Rect(_content, "Heading", new Vector2(0.5f, 1f), new Vector2(0, -y - 26f), new Vector2(Width - 20, 52));
            _rows.Add(rt.gameObject);
            var label = _ui.Type.Text(rt, "Text", text, TextStyle.Label, new Vector2(0, 0.5f), new Vector2(240, 0), new Vector2(480, 44), TextAlignmentOptions.Left);
            label.color = UiColors.Gold;
            label.fontSize = UiSpace.MinText;
            if (!string.IsNullOrEmpty(right))
            {
                var r = _ui.Type.Text(rt, "Right", right, TextStyle.Caption, new Vector2(1, 0.5f), new Vector2(-240, 0), new Vector2(480, 44), TextAlignmentOptions.Right);
                r.color = TypeKit.Parchment;
                r.textWrappingMode = TextWrappingModes.NoWrap;
                r.enableAutoSizing = true;
                r.fontSizeMin = 24f;
                r.fontSizeMax = UiSpace.MinText;
            }

            y += 60f;
            return label;
        }

        private TextMeshProUGUI Line(RectTransform parent, string text, Vector2 anchor, Vector2 at, float width, float size, Color color, TextStyle style = TextStyle.Caption,
            TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var label = _ui.Type.Text(parent, "Line", text, style, anchor, at, new Vector2(width, size * 1.5f), align);
            label.fontSize = size;
            label.color = color;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        private FillBar Bar(RectTransform parent, Vector2 anchor, Vector2 at, float width, float share, Color color)
        {
            var bar = FillBar.Create(_ui.Chrome, parent, "Bar", anchor, at, new Vector2(width, 22), color);
            bar.Set(share, true);
            return bar;
        }

        private CarvedButton Action(RectTransform parent, string name, string label, Vector2 anchor, Vector2 at, Vector2 size, ButtonKind kind, Action click, IconId? icon = null)
        {
            var button = _ui.Chrome.Button(parent, name, label, anchor, at, size, kind, click, icon);
            button.LockedTap += _ui.Deny;
            Buttons[name] = button;
            return button;
        }

        /// <summary>A toast for what a claim gave, a sting, and a cheer if House Rank went up.</summary>
        private void Paid(List<RewardResult> results, int rankBefore, UiCue cue, string what)
        {
            _ui.Play(cue);
            string text = LiveBoards.Describe(results);
            _ui.Toast(string.IsNullOrEmpty(text) ? what : Loc.Join(": ", new[] { what, text }), UiColors.Gold, true);
            int rank = _family.Live.Rank;
            if (rank > rankBefore)
            {
                _ui.Play(UiCue.RankUp);
                _ui.Toast("House Rank " + rank + "!", UiColors.Gold, true);
            }
        }

        // ---------- Today: the Hearth and the rotations ----------

        private float BuildToday(float y)
        {
            var live = _family.Live;
            var hearth = live.Hearth;
            int day = live.Day;
            bool canClaim = live.CanClaimHearth;
            PaintHearth(ref y, canClaim);

            var card = Card(ref y, 384f, "Hearth");
            var left = new Vector2(0, 1);
            var medallion = _ui.Chrome.Medallion(card, "Flame", left, new Vector2(96, -100), 132, IconId.Flame, Palette.Hex(0x4A2A1A), canClaim ? Palette.Flame : UiColors.Gold);
            medallion.SetGlow(Palette.Flame, canClaim ? 0.45f : 0.12f);
            if (canClaim && !Motion.Reduced) Motion.Punch((RectTransform)medallion.transform, 0.08f, 0.4f);
            Line(card, "The Hearth", left, new Vector2(190 + 230, -52), 460, 38, TypeKit.Ivory, TextStyle.BodyStrong);
            int streak = hearth.ShownStreak(day);
            var streakLine = Line(card, streak > 0 ? $"{(streak == 1 ? "Streak 1 day" : $"Streak {streak} days")}  ·  best {hearth.BestStreak}" : "Light it today to start a streak", left, new Vector2(190 + 243, -100), 486, 30, TypeKit.Parchment);
            streakLine.enableAutoSizing = true; // the German line is a hair longer than its room
            streakLine.fontSizeMin = 28f;
            streakLine.fontSizeMax = 30f;

            // This week's seven days: lit where a gift was taken, ringed for today.
            int first = LiveCalendar.FirstDayOfWeek(live.Week);
            for (int i = 0; i < 7; i++)
            {
                int d = first + i;
                bool lit = Claimed(hearth, d);
                _ui.Chrome.Sprite(card, "Day", UiArt.Disc, left, new Vector2(212 + i * 52, -150), new Vector2(34, 34),
                    lit ? Palette.Flame : UiColors.Ivory.WithAlpha(d < day ? 0.12f : 0.25f));
                if (d == day) _ui.Chrome.Sprite(card, "Today", UiArt.RingThick, left, new Vector2(212 + i * 52, -150), new Vector2(48, 48), UiColors.Gold);
            }

            var gift = hearth.NextGift;
            string giftLine = canClaim ? "Today's gift: " + gift.Text : "Gift taken. Tomorrow: " + gift.Text;
            int toBonus = HearthCalendar.StreakStep - (streak % HearthCalendar.StreakStep);
            Line(card, giftLine, left, new Vector2(30 + 440, -214), 880, 30, canClaim ? UiColors.Gold : TypeKit.Parchment, TextStyle.BodyStrong);
            // Two lines on purpose: on one line the rule was cut to "One missed day a week is..." at 390 wide.
            var streakRule = Line(card, $"Every {HearthCalendar.StreakStep}th day of a streak adds {HearthCalendar.StreakSigils} Sigils ({toBonus} to go). One missed day a week is forgiven.", left, new Vector2(30 + 440, -278), 880, 30, TypeKit.Parchment);
            streakRule.textWrappingMode = TextWrappingModes.Normal;
            streakRule.overflowMode = TextOverflowModes.Overflow;
            streakRule.rectTransform.sizeDelta = new Vector2(880, 82);
            streakRule.enableAutoSizing = true;
            streakRule.fontSizeMax = 30;
            streakRule.fontSizeMin = 26;

            // The round of 28 gifts.
            for (int i = 0; i < HearthCalendar.Days; i++)
            {
                bool taken = i < hearth.Slot;
                bool next = i == hearth.Slot;
                _ui.Chrome.Sprite(card, "Gift", UiArt.Pill, left, new Vector2(44 + i * 32.5f, -346), new Vector2(26, next ? 22 : 14),
                    taken ? Palette.Flame.WithAlpha(0.9f) : next ? UiColors.Gold : UiColors.Ivory.WithAlpha(0.16f), true);
            }

            var claim = Action(card, "ClaimGift", canClaim ? "CLAIM" : "TAKEN", new Vector2(1, 1), new Vector2(-164, -96), new Vector2(276, 110),
                canClaim ? ButtonKind.Primary : ButtonKind.Secondary, ClaimGift, canClaim ? IconId.Flame : IconId.Check);
            if (!canClaim) claim.SetLocked($"Come back in {LiveCalendar.HoursToNextDay(_family.Clock.UtcNow)} h for the next gift");

            Heading(ref y, "THE RULE OF THE DAY", "Daily Den only");
            var rule = live.Mutator;
            var ruleRow = EntryRow.Create(_ui, _content, y, IconId.Twist, Palette.Hex(0x163C3A), UiColors.Magic, rule.Name, "TODAY", rule.Rule + " The rival houses play under it too.", 132f);
            LivePicture.Create(_ui, ruleRow.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), LiveLesson.Mutator, 110f);
            Keep(ruleRow, ref y);
            var tomorrow = Mutators.ForDay(live.Day + 1);
            Keep(EntryRow.Create(_ui, _content, y, IconId.ChevronRight, Palette.Hex(0x1A1422), TypeKit.Faint, tomorrow.Name, "TOMORROW", tomorrow.Rule), ref y);

            Heading(ref y, "THIS WEEK", DaysLeft(7 - LiveCalendar.DayOfWeek(day)));
            var theme = live.Theme;
            IconId themeIcon = theme.Class.HasValue ? Lexicon.ClassIcon(theme.Class.Value) : theme.Kind == ThemeKind.Boss ? IconId.Crown : IconId.Descend;
            Keep(EntryRow.Create(_ui, _content, y, themeIcon, Palette.Hex(0x4A3A22), UiColors.Gold, theme.Name, "WEEKLY THEME", theme.Line), ref y);

            Heading(ref y, "THE SEASON", DaysLeft(live.Season.LastDay - day + 1));
            Keep(EntryRow.Create(_ui, _content, y, IconId.Star, Palette.Hex(0x2A2240), UiColors.Gold, live.Season.Name, "SEASON BOARD",
                "28 days with its own board and reward track. Every Renown you earn this season counts; the track pays the moment a tier is reached. See RANK."), ref y);
            return y;
        }

        /// <summary>The hearth itself: the fire by the streak, the week on the mantel, the gift on the bench.</summary>
        private void PaintHearth(ref float y, bool gift)
        {
            var live = _family.Live;
            float height = _scroll.viewport.rect.height > 1500f ? 330f : 250f; // a short phone keeps CLAIM in sight
            _hearthFrame.sizeDelta = new Vector2(-8f, height);
            _hearthFrame.anchoredPosition = new Vector2(0f, -y);
            y += height + Gap;

            var week = new bool[7];
            int first = LiveCalendar.FirstDayOfWeek(live.Week);
            for (int i = 0; i < 7; i++) week[i] = Claimed(live.Hearth, first + i);
            int streak = live.Hearth.ShownStreak(live.Day), today = live.Day - first;
            string of = streak + "|" + string.Join(",", week) + "|" + today + "|" + gift + "|" + UiColors.HexOf(_ui.Chrome.Crest);
            if (of == _hearthOf && _hearth.Built) return;
            _hearthOf = of;
            HearthScene.Build(_hearth, streak, week, today, gift, _ui.Chrome.Crest);
        }

        /// <summary>The sheet is off the screen: its picture goes with it.</summary>
        private void OnDisable()
        {
            if (_hearth != null) _hearth.Clear();
        }

        private static bool Claimed(Hearth hearth, int day)
        {
            foreach (int d in hearth.ClaimedDays) if (d == day) return true;
            return false;
        }

        private void Keep(EntryRow row, ref float y)
        {
            _rows.Add(row.gameObject);
            y += row.Height + Gap;
        }

        private void ClaimGift()
        {
            int rank = _family.Live.Rank;
            var claim = _family.Live.ClaimHearth(out var results);
            if (claim == null) return;
            string what = claim.Forgiven ? "Gift claimed, a missed day forgiven" : claim.Cooled ? "Gift claimed, the streak starts warm again" : "Gift claimed";
            Paid(results, rank, UiCue.Gift, what);
            Refresh();
            Motion.Punch(_hearthFrame, 0.035f, 0.3f);
        }

        // ---------- Deeds ----------

        private float BuildDeeds(float y)
        {
            var book = _family.Live.Deeds;
            Heading(ref y, "TODAY'S DEEDS", book.CanReroll ? "1 free swap today" : "Swap used");
            for (int i = 0; i < book.Daily.Count; i++) DeedRow(ref y, book.Daily[i], i, book.CanReroll);
            int week = _family.Live.Week;
            int daysLeft = LiveCalendar.FirstDayOfWeek(week + 1) - _family.Live.Day;
            Heading(ref y, "THIS WEEK'S DEEDS", DaysLeft(daysLeft));
            for (int i = 0; i < book.Weekly.Count; i++) DeedRow(ref y, book.Weekly[i], i, false);
            var note = UiKit.Rect(_content, "Note", new Vector2(0.5f, 1f), new Vector2(0, -y - 40f), new Vector2(Width - 40, 80));
            _rows.Add(note.gameObject);
            var text = _ui.Type.Text(note, "Text", "Deeds fill from real runs only: the Training Yard never counts. Everyone gets the same deeds on the same day.", TextStyle.Caption,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width - 40, 80));
            text.fontSize = 24;
            text.color = TypeKit.Faint;
            return y + 90f;
        }

        private void DeedRow(ref float y, DeedState deed, int slot, bool canSwap)
        {
            var card = Card(ref y, 200f, deed.Weekly ? "Weekly" : "Deed");
            var left = new Vector2(0, 1);
            Color ink = deed.Claimed ? UiColors.Heal : deed.Done ? UiColors.Gold : UiColors.Ivory;
            _ui.Chrome.Medallion(card, "Icon", left, new Vector2(66, -66), 86, deed.Claimed ? IconId.Check : IconId.Scroll,
                deed.Claimed ? Palette.Hex(0x1E3A2A) : Palette.Hex(0x2A2240), ink);
            var text = _ui.Type.Text(card, "Text", deed.Text, TextStyle.BodyStrong, left, new Vector2(128 + 270, -54), new Vector2(540, 76), TextAlignmentOptions.Left);
            text.fontSize = 29;
            text.color = deed.Claimed ? TypeKit.Faint : TypeKit.Ivory;
            text.enableAutoSizing = true;
            text.fontSizeMin = 22;
            text.fontSizeMax = 29;
            int shown = Math.Min(deed.Progress, deed.Info.Target);
            Bar(card, left, new Vector2(128 + 210, -118), 420, deed.Share, deed.Done ? UiColors.Heal : UiColors.Gold);
            Line(card, $"{shown} / {deed.Info.Target}", left, new Vector2(128 + 440 + 60, -118), 120, 24, TypeKit.Parchment);
            Line(card, LiveBoards.Describe(deed.Rewards), left, new Vector2(128 + 270, -164), 540, 24, UiColors.Gold.WithAlpha(0.85f));

            var right = new Vector2(1, 0.5f);
            if (deed.CanClaim)
            {
                Action(card, (deed.Weekly ? "ClaimWeekly" : "ClaimDeed") + slot, "CLAIM", right, new Vector2(-124, 0), new Vector2(210, 110), ButtonKind.Primary, () => ClaimDeed(deed), IconId.Check);
            }
            else if (deed.Claimed)
            {
                Line(card, "CLAIMED", right, new Vector2(-124, 0), 200, 26, UiColors.Heal, TextStyle.Label, TextAlignmentOptions.Center);
            }
            else if (!deed.Weekly)
            {
                var swap = Action(card, "Swap" + slot, "SWAP", right, new Vector2(-124, 0), new Vector2(210, 100), ButtonKind.Secondary, () => Swap(slot), IconId.Reroll);
                if (!canSwap) swap.SetLocked("One free swap a day: it comes back tomorrow");
            }
        }

        private void ClaimDeed(DeedState deed)
        {
            int rank = _family.Live.Rank;
            var results = _family.Live.Claim(deed);
            if (results == null) return;
            Paid(results, rank, UiCue.Deed, "Deed done");
            Refresh();
        }

        private void Swap(int slot)
        {
            if (_family.Live.Reroll(slot) == null)
            {
                _ui.Deny("No other deed fits today");
                return;
            }

            _ui.Play(UiCue.Toggle);
            Refresh();
        }

        // ---------- House Rank and the season track ----------

        private float BuildRank(float y)
        {
            var live = _family.Live;
            int rank = live.Rank;
            var (into, need) = live.RankProgress;
            var card = Card(ref y, 250f, "Rank");
            var left = new Vector2(0, 1);
            _ui.Chrome.Medallion(card, "Laurel", left, new Vector2(100, -110), 150, IconId.Laurel, Palette.Hex(0x4A3A22), UiColors.Gold);
            var number = Line(card, rank.ToString(), left, new Vector2(100, -210), 150, 34, UiColors.Gold, TextStyle.Number, TextAlignmentOptions.Center);
            number.textWrappingMode = TextWrappingModes.NoWrap;
            Line(card, "House Rank " + rank, left, new Vector2(200 + 300, -56), 600, 40, TypeKit.Ivory, TextStyle.BodyStrong);
            bool top = rank >= RankCurve.MaxRank;
            Bar(card, left, new Vector2(200 + 300, -112), 600, top ? 1f : into / (float)Math.Max(1, need), UiColors.Gold);
            Line(card, top ? $"Top rank. Every {RankCurve.LaurelRenown} Renown more is a laurel worth {RankCurve.LaurelSigils} Sigils." : $"{into} / {need} Renown to rank {rank + 1}",
                left, new Vector2(200 + 360, -156), 720, 25, TypeKit.Parchment);
            Line(card, $"{live.Renown} Renown in all  ·  {live.Sigils} Sigils", left, new Vector2(200 + 300, -198), 600, 25, TypeKit.Parchment);

            // At the top rank nothing is left on the track, so its heading would stand over nothing.
            if (!top) Heading(ref y, "NEXT ON THE TRACK", "Paid the moment you reach it");
            int shown = 0;
            for (int r = rank + 1; r <= RankCurve.MaxRank && shown < 6; r++, shown++)
            {
                var step = RankTrack.At(r);
                string perk = RankPerks.PerkAt(r);
                var row = Card(ref y, 104f, "Step");
                _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(60, 0), 76, LiveBoards.IconOf(step.Reward), Palette.Hex(0x2A2240), UiColors.Gold);
                Line(row, "Rank " + r, new Vector2(0, 0.5f), new Vector2(120 + 90, 18), 180, 28, UiColors.Gold, TextStyle.BodyStrong);
                Line(row, step.Reward.Text + (perk != null ? "  ·  " + perk : string.Empty), new Vector2(0, 0.5f), new Vector2(120 + 380, -20), 760, 25, TypeKit.Ivory);
            }

            Heading(ref y, "PERKS", "Open modes only, never the Daily Den");
            var perks = Card(ref y, 200f, "Perks");
            int line = 0;
            foreach (int r in new[] { RankPerks.FirstHeartRank, RankPerks.FocusRank, RankPerks.SecondHeartRank, RankPerks.FlaskRank })
            {
                bool has = rank >= r;
                Line(perks, $"Rank {r}: {RankPerks.PerkAt(r)}", new Vector2(0, 1), new Vector2(40 + 440, -38 - line * 42), 880, 26, has ? UiColors.Gold : TypeKit.Faint, TextStyle.BodyStrong);
                line++;
            }

            var season = live.Season;
            Heading(ref y, season.Name.ToUpperInvariant(), $"{live.SeasonRenown} season Renown");
            foreach (var tier in Seasons.Track(season))
            {
                bool reached = live.SeasonRenown >= tier.Renown;
                var row = Card(ref y, 96f, "Tier");
                _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(56, 0), 70, reached ? IconId.Check : LiveBoards.IconOf(tier.Reward),
                    reached ? Palette.Hex(0x1E3A2A) : Palette.Hex(0x2A2240), reached ? UiColors.Heal : UiColors.Gold);
                Line(row, tier.Reward.Text, new Vector2(0, 0.5f), new Vector2(110 + 260, 0), 520, 28, reached ? TypeKit.Faint : TypeKit.Ivory, TextStyle.BodyStrong);
                Line(row, tier.Renown + " Renown", new Vector2(1, 0.5f), new Vector2(-150, 0), 260, 24, TypeKit.Parchment, TextStyle.Caption, TextAlignmentOptions.Right);
            }

            return y;
        }
    }
}
