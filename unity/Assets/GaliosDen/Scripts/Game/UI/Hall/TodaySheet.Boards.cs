using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>The Today sheet's boards and wardrobe pages.</summary>
    public sealed partial class TodaySheet
    {
        private const int BoardRows = 11;
        private const float BoardRowHeight = 92f;

        private static readonly string[] LookNames = { "CREST", "DEVICE", "CLOAK", "TRAIL", "HALL", "TITLE" };
        private static readonly CosmeticKind[] LookKinds =
        {
            CosmeticKind.CrestColor, CosmeticKind.CrestShape, CosmeticKind.Cloak, CosmeticKind.Trail, CosmeticKind.HallDecor, CosmeticKind.Title,
        };

        private BoardKind _boardKind = BoardKind.DailyDen;
        private HeroClassId? _boardClass;
        private Coroutine _warming;
        private BoardPage _shownPage;
        private int _shownKey = -1;
        private RectTransform _boardBlock;
        private readonly List<BoardRow> _boardRows = new List<BoardRow>();
        private TextMeshProUGUI _boardFooter;
        private TextMeshProUGUI _boardStatus;
        private bool _noticeShowing;

        private CosmeticKind _lookKind = CosmeticKind.CrestColor;
        private CosmeticInfo _picked;

        /// <summary>The board on show.</summary>
        public BoardId ShownBoard => CurrentBoard();

        /// <summary>The page of the board on show once it has arrived; null while the rivals are still in the den.</summary>
        public BoardPage ShownPage => _shownPage;

        /// <summary>The line under the board: the one-time notice, "unavailable" or "off"; empty when all is well.</summary>
        public string BoardStatus => _boardStatus != null ? _boardStatus.text : string.Empty;

        /// <summary>The footer under the board ("Your house is 3rd of 40").</summary>
        public string BoardFooter => _boardFooter != null ? _boardFooter.text : string.Empty;

        /// <summary>True while the board is still waiting for the online answer.</summary>
        public bool BoardWaiting => _warming != null;

        private int PageSignature()
        {
            switch (_page)
            {
                case Page.Boards: return ((int)_boardKind * 97) ^ ((_boardClass.HasValue ? (int)_boardClass.Value + 1 : 0) * 389);
                case Page.Looks: return ((int)_lookKind * 53) ^ (_picked != null ? _picked.Id.GetHashCode() : 0) ^ _family.Live.Wardrobe.Owned.Count * 7;
                default: return 0;
            }
        }

        // ---------- Boards ----------

        private BoardId CurrentBoard()
        {
            var live = _family.Live;
            var cls = _boardClass ?? _family.Bloodline.Current.Class;
            switch (_boardKind)
            {
                case BoardKind.ClassDaily: return BoardId.ClassToday(cls, live.Day);
                case BoardKind.ClassAllTime: return BoardId.ClassEver(cls);
                case BoardKind.Weekly: return BoardId.Week(live.Week);
                case BoardKind.Season: return BoardId.SeasonBoard(LiveCalendar.SeasonOf(live.Day));
                default: return BoardId.Daily(live.Day);
            }
        }

        /// <summary>Shows a board from code (tests).</summary>
        public void ShowBoard(BoardKind kind, HeroClassId? heroClass = null)
        {
            _boardKind = kind;
            if (heroClass.HasValue) _boardClass = heroClass;
            if (_page != Page.Boards) Select(Page.Boards, true);
            else
            {
                _signature = -1;
                Refresh();
            }
        }

        private float BuildBoards(float y)
        {
            var board = CurrentBoard();
            bool classBoard = _boardKind == BoardKind.ClassDaily || _boardKind == BoardKind.ClassAllTime;
            var kinds = Card(ref y, 120f, "Kinds");
            string[] names = { "DAILY DEN", "CLASS", "WEEK", "SEASON" };
            BoardKind[] values = { BoardKind.DailyDen, BoardKind.ClassDaily, BoardKind.Weekly, BoardKind.Season };
            var kindButtons = new CarvedButton[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var kind = values[i];
                bool on = kind == _boardKind || (kind == BoardKind.ClassDaily && classBoard);
                var b = Action(kinds, "Board" + names[i], names[i], new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 238f, 0), new Vector2(230, 100), ButtonKind.Secondary,
                    () => { _boardKind = kind == BoardKind.ClassDaily && classBoard ? _boardKind : kind; _signature = -1; _ui.Play(UiCue.Tab); Refresh(); });
                b.SetSelected(on);
                kindButtons[i] = b;
            }

            CarvedButton.SameSize(kindButtons);

            if (classBoard)
            {
                var classes = Card(ref y, 230f, "Classes");
                var mine = _boardClass ?? _family.Bloodline.Current.Class;
                int i = 0;
                var classButtons = new CarvedButton[HeroClassCatalog.All.Count];
                foreach (var info in HeroClassCatalog.All)
                {
                    var id = info.Id;
                    var b = Action(classes, "Class" + info.Name, info.Name.ToUpperInvariant(), new Vector2(0.5f, 1f), new Vector2((i - 2f) * 190f, -60), new Vector2(184, 100),
                        ButtonKind.Secondary, () => { _boardClass = id; _signature = -1; _ui.Play(UiCue.Tab); Refresh(); }, Lexicon.ClassIcon(id));
                    b.StackIcon();
                    b.SetSelected(id == mine);
                    classButtons[i++] = b;
                }

                CarvedButton.SameSize(classButtons);

                var today = Action(classes, "ClassToday", "TODAY", new Vector2(0.5f, 1f), new Vector2(-160, -170), new Vector2(300, 96), ButtonKind.Secondary,
                    () => { _boardKind = BoardKind.ClassDaily; _signature = -1; _ui.Play(UiCue.Tab); Refresh(); });
                var ever = Action(classes, "ClassEver", "ALL TIME", new Vector2(0.5f, 1f), new Vector2(160, -170), new Vector2(300, 96), ButtonKind.Secondary,
                    () => { _boardKind = BoardKind.ClassAllTime; _signature = -1; _ui.Play(UiCue.Tab); Refresh(); });
                today.SetSelected(_boardKind == BoardKind.ClassDaily);
                ever.SetSelected(_boardKind == BoardKind.ClassAllTime);
            }

            // Fair or open, said plainly.
            bool fair = board.Family == BoardFamily.Fair;
            var family = Card(ref y, 150f, "Family");
            var chip = _ui.Chrome.Chip(family, "Chip", fair ? "FAIR" : "OPEN", fair ? IconId.Daily : IconId.Bloodline, fair ? UiColors.Gold : UiColors.Magic, new Vector2(0, 0.5f), new Vector2(110, 0), 64f);
            foreach (var word in chip.GetComponentsInChildren<TMPro.TMP_Text>(true))
                TextPipe.On(word).Context = "board";  // OPEN here is the kind of board, not the verb on a pack
            var what = _ui.Type.Text(family, "What", fair
                    ? "The same heir, den and rule for everyone. No manor, gear or perks: only skill counts."
                    : "Real Bloodline runs, with your manor, gear and heirlooms. Score: floors, depth, bosses and banked gold.",
                TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(230 + 360, 0), new Vector2(720, 130), TextAlignmentOptions.Left);
            what.fontSize = 25;
            what.color = TypeKit.Ivory;

            Heading(ref y, board.Title.ToUpperInvariant(), Window(board));
            LayoutBoard(ref y);
            WarmAndShow(board);
            return y;
        }

        private string Window(BoardId board)
        {
            var live = _family.Live;
            switch (board.Kind)
            {
                case BoardKind.ClassAllTime: return "Best run ever";
                case BoardKind.Weekly: return DaysLeft(LiveCalendar.FirstDayOfWeek(live.Week + 1) - live.Day) + $"  ·  theme class x{WeeklyThemes.FeaturedClassBonus:0.00}";
                case BoardKind.Season: return DaysLeft(live.Season.LastDay - live.Day + 1);
                default: return $"New board in {LiveCalendar.HoursToNextDay(_family.Clock.UtcNow)} h";
            }
        }

        private static string DaysLeft(int days) => days == 1 ? "1 day left" : days + " days left";

        /// <summary>Places the pooled rows under the page's other cards.</summary>
        private void LayoutBoard(ref float y)
        {
            if (_boardBlock == null)
            {
                _boardBlock = UiKit.Rect(_content, "Board", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(Width, BoardRows * BoardRowHeight + 140f), new Vector2(0.5f, 1f));
                for (int i = 0; i < BoardRows; i++) _boardRows.Add(BoardRow.Create(_ui, _boardBlock, i * BoardRowHeight, Width - 16f, BoardRowHeight));
                _boardFooter = _ui.Type.Text(_boardBlock, "Footer", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -BoardRows * BoardRowHeight - 30f), new Vector2(Width, 44));
                _boardFooter.fontSize = 26;
                TextPipe.On(_boardFooter).Tied = true;
                _boardFooter.color = TypeKit.Parchment;
                _boardStatus = _ui.Type.Text(_boardBlock, "Status", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -BoardRows * BoardRowHeight - 96f), new Vector2(Width - 40f, 76));
                _boardStatus.fontSize = 25;
                _boardStatus.color = TypeKit.Parchment;
            }

            _boardBlock.gameObject.SetActive(true);
            _boardBlock.SetAsLastSibling();
            _boardBlock.anchoredPosition = new Vector2(0, -y);
            y += BoardRows * BoardRowHeight + 150f;
        }

        /// <summary>
        /// Shows a board at once and never waits on the network: the last
        /// online page of this board if there is one, else this device's own
        /// board once its rivals are warm (one a frame). When an online
        /// service is on, the board then asks it and updates when it answers
        /// (or, after the timeout, says in one line that it shows this device).
        /// </summary>
        private void WarmAndShow(BoardId board)
        {
            if (_warming != null) StopCoroutine(_warming);
            _shownPage = null;
            _shownKey = -1;
            foreach (var row in _boardRows) row.Hide();
            var boards = LiveBoards.For(_family);
            if (boards.HasRemote && !_family.OnlineNoticeSeen) _noticeShowing = true;
            _boardStatus.text = StatusLine(boards, null);
            var cached = boards.HasRemote ? boards.Cache.Get(board) : null;
            if (cached != null)
            {
                _boardStatus.text = StatusLine(boards, cached);
                Fill(board, cached);
            }
            else _boardFooter.text = "The rival houses are still in the den...";
            _warming = StartCoroutine(Warm(board, cached != null));
        }

        private IEnumerator Warm(BoardId board, bool shown)
        {
            var local = LiveBoards.Local(_family);
            // One rival a frame, so opening a board never stalls the game.
            while (!local.WarmOne(board)) yield return null;
            var boards = LiveBoards.For(_family);
            if (!shown)
            {
                BoardPage mine = null;
                local.Top(board, BoardRows - 1, page => mine = page);
                Fill(board, mine);
            }

            if (!boards.HasRemote)
            {
                _warming = null;
                yield break;
            }

            boards.Flush();
            BoardPage online = null;
            boards.Top(board, BoardRows - 1, page => online = page);
            while (online == null) yield return null;
            _boardStatus.text = StatusLine(boards, online);
            Fill(board, online);
            _warming = null;
        }

        /// <summary>The lines under the board: the notice the first time it goes online, then only "unavailable", "off" or whose the marked houses are.</summary>
        private string StatusLine(FallbackLeaderboards boards, BoardPage answer)
        {
            if (!LiveBoards.Available) return string.Empty;
            if (!boards.HasRemote) return OnlineRules.SwitchedOff;
            string notice = _noticeShowing ? OnlineRules.Notice : string.Empty;
            string line = answer == null ? string.Empty : answer.Offline ? OnlineRules.Unavailable : HasRivals(answer) ? OnlineRules.DenHouses : string.Empty;
            return notice.Length > 0 && line.Length > 0 ? notice + "\n" + line : notice + line;
        }

        private static bool HasRivals(BoardPage page)
        {
            foreach (var entry in page.Entries)
                if (entry.IsRival) return true;
            return false;
        }

        private void Fill(BoardId board, BoardPage top)
        {
            _shownPage = top;
            _shownKey = board.Key.GetHashCode();
            string me = _family.Live.PlayerId;
            int n = 0;
            for (int i = 0; i < top.Entries.Count && n < BoardRows; i++, n++) _boardRows[n].Show(top.Entries[i], top.FirstRank + i, top.Entries[i].PlayerId == me ? _family.Bloodline.Current : null);
            if (n < BoardRows && top.Player != null)
            {
                _boardRows[n].Show(top.Player, top.PlayerRank, _family.Bloodline.Current);
                n++;
            }
            else if (n < BoardRows && top.Offline && top.PlayerRank > top.Entries.Count)
            {
                BoardPage around = null;
                LiveBoards.Local(_family).Around(board, me, 0, page => around = page);
                if (around != null && around.Entries.Count > 0)
                {
                    _boardRows[n].Show(around.Entries[0], around.FirstRank, _family.Bloodline.Current);
                    n++;
                }
            }

            // The footer and the line under it stand right below the last row, also on a short board.
            _boardFooter.rectTransform.anchoredPosition = new Vector2(0, -n * BoardRowHeight - 30f);
            _boardStatus.rectTransform.anchoredPosition = new Vector2(0, -n * BoardRowHeight - 96f);
            for (; n < BoardRows; n++) _boardRows[n].Hide();
            string where = !LiveBoards.Available ? "  ·  offline: rival houses of Gabalio's Den" : top.Offline ? string.Empty : "  ·  online";
            _boardFooter.text = top.PlayerRank > 0
                ? $"Your house is {LiveBoards.Ordinal(top.PlayerRank)} of {top.Total}{where}"
                : (board.Family == BoardFamily.Fair ? "Escape today's Daily Den with gold to take a place" : "A Bloodline run puts your house on this board") + where;
        }

        private void StopBoards()
        {
            if (_warming != null) StopCoroutine(_warming);
            _warming = null;
            if (_noticeShowing)
            {
                // The notice has been read: it does not come back.
                _noticeShowing = false;
                _family.OnlineNoticeSeen = true;
            }

            if (_boardBlock != null) _boardBlock.gameObject.SetActive(false);
        }

        /// <summary>One pooled board row: place, house and title, how the run ended, score.</summary>
        private sealed class BoardRow : MonoBehaviour
        {
            private RectTransform _rt;
            private UnityEngine.UI.Image _plate;
            private TextMeshProUGUI _place, _house, _detail, _score;
            private Portrait _face;

            public static BoardRow Create(UiContext ui, RectTransform parent, float y, float width, float height)
            {
                var rt = UiKit.Rect(parent, "Row", new Vector2(0.5f, 1f), new Vector2(0, -y - height * 0.5f), new Vector2(width, height - 8f));
                var row = rt.gameObject.AddComponent<BoardRow>();
                row._rt = rt;
                row._plate = UiKit.Image(rt, null, new Color(1, 1, 1, 0.04f));
                var left = new Vector2(0, 0.5f);
                row._place = ui.Type.Text(rt, "Place", "", TextStyle.Number, left, new Vector2(48, 0), new Vector2(90, 60));
                row._place.fontSize = 38;
                row._face = ui.Chrome.Portrait(rt, "Face", left, new Vector2(130, 0), 74);
                row._house = ui.Type.Text(rt, "House", "", TextStyle.BodyStrong, left, new Vector2(182 + 270, 14), new Vector2(540, 44), TextAlignmentOptions.Left);
                row._house.fontSize = 31;
                row._house.textWrappingMode = TextWrappingModes.NoWrap;
                row._house.overflowMode = TextOverflowModes.Ellipsis;
                row._detail = ui.Type.Text(rt, "Detail", "", TextStyle.Caption, left, new Vector2(182 + 270, -22), new Vector2(540, 34), TextAlignmentOptions.Left);
                row._detail.fontSize = 23;
                row._detail.color = TypeKit.Parchment;
                row._detail.textWrappingMode = TextWrappingModes.NoWrap;
                row._score = ui.Type.Text(rt, "Score", "", TextStyle.Number, new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(200, 60), TextAlignmentOptions.Right);
                row._score.fontSize = 38;
                rt.gameObject.SetActive(false);
                return row;
            }

            public void Show(LeaderboardEntry entry, int place, Heir mine)
            {
                gameObject.SetActive(true);
                Lexicon.Paint(_face, mine ?? RivalFace.Of(entry.House, entry.Class));
                Fill(entry, place, mine != null);
            }

            private void Fill(LeaderboardEntry entry, int place, bool mine)
            {
                _plate.color = mine ? UiColors.Gold.WithAlpha(0.18f) : new Color(1f, 1f, 1f, place % 2 == 1 ? 0.04f : 0f);
                _place.text = place.ToString();
                _place.color = place <= 3 ? UiColors.Gold : TypeKit.Parchment;
                _house.text = mine ? entry.Display + "  (you)" : entry.Display;
                // Where players' houses can stand, the den's own say so and step back a little.
                bool den = entry.IsRival && LiveBoards.Available;
                _house.color = mine ? UiColors.Gold : den ? TypeKit.Parchment : TypeKit.Ivory;
                string cls = entry.Class.HasValue ? HeroClassCatalog.Get(entry.Class.Value).Name + "  ·  " : string.Empty;
                string style = den ? OnlineRules.DenMark + "  ·  " : !mine && !string.IsNullOrEmpty(entry.Style) ? entry.Style + "  ·  " : string.Empty;
                _detail.text = style + cls + entry.Detail;
                _score.text = entry.Score.ToString();
                _score.color = mine ? UiColors.Gold : TypeKit.Ivory;
            }

            public void Hide() => gameObject.SetActive(false);
        }

        // ---------- Looks: Sigils and the wardrobe ----------

        private float BuildLooks(float y)
        {
            var live = _family.Live;
            var wardrobe = live.Wardrobe;
            var heir = _family.Bloodline.Current;

            // The live preview: the heir's portrait and the house's marks, with the picked item laid over them.
            var preview = Card(ref y, 330f, "Preview");
            var left = new Vector2(0, 1);
            var portrait = _ui.Chrome.Portrait(preview, "Portrait", left, new Vector2(120, -130), 190);
            Lexicon.Paint(portrait, heir);
            portrait.SetGlow(HeroLooks.Crest(heir.Look), 0.5f);
            var crest = HeroLooks.Crest(heir.Look);
            var crestMedallion = _ui.Chrome.Medallion(preview, "Crest", left, new Vector2(300, -80), 110, HouseStyle.Device, Color.Lerp(crest, Color.black, 0.25f), UiColors.Ivory);
            crestMedallion.SetGlow(crest, 0.35f);
            var cloth = HeroLooks.CrestClothFor(heir.Look);
            _ui.Chrome.Medallion(preview, "Cloak", left, new Vector2(300, -200), 90, IconId.Cloak, Color.Lerp(cloth, Color.black, 0.2f), HouseStyle.CloakTrim ?? UiColors.Gold);
            var trail = HouseStyle.TrailColor;
            _ui.Chrome.Medallion(preview, "Trail", left, new Vector2(400, -200), 90, IconId.Trail, Palette.Hex(0x2A2240), trail ?? UiColors.Ivory.WithAlpha(0.6f));

            string title = live.Wardrobe.Title;
            var name = Line(preview, "House " + _family.Bloodline.FamilyName + (string.IsNullOrEmpty(title) ? string.Empty : " " + title), left, new Vector2(470 + 230, -56), 460, 32, UiColors.Gold, TextStyle.BodyStrong);
            if (_picked != null && _picked.Kind == CosmeticKind.Title && _picked.Tier > 0) name.text = "House " + _family.Bloodline.FamilyName + " " + _picked.Name;
            var decor = CosmeticCatalog.Get(_picked != null && _picked.Kind == CosmeticKind.HallDecor ? _picked.Id : wardrobe.Worn(CosmeticKind.HallDecor).Id);
            var lines = _ui.Type.Text(preview, "Worn",
                $"Crest: {Shown(CosmeticKind.CrestColor).Name}\nDevice: {Shown(CosmeticKind.CrestShape).Name}\nCloak: {Shown(CosmeticKind.Cloak).Name}\nTrail: {Shown(CosmeticKind.Trail).Name}\nHall: {decor.Name}",
                TextStyle.Caption, left, new Vector2(470 + 230, -170), new Vector2(460, 170), TextAlignmentOptions.TopLeft);
            lines.fontSize = 24;
            lines.color = TypeKit.Parchment;

            if (_picked != null) PickedAction(preview, _picked);

            var sigils = Card(ref y, 110f, "Sigils");
            _ui.Chrome.Medallion(sigils, "Sigil", new Vector2(0, 0.5f), new Vector2(60, 0), 76, IconId.Sigil, Palette.Hex(0x4A3A22), UiColors.Gold);
            Line(sigils, live.Sigils + " Sigils", new Vector2(0, 0.5f), new Vector2(120 + 130, 16), 260, 32, UiColors.Gold, TextStyle.BodyStrong);
            Line(sigils, "Earned in play, never sold. Looks only: nothing here makes a run easier.", new Vector2(0, 0.5f), new Vector2(120 + 400, -22), 800, 23, TypeKit.Parchment);

            var tabs = Card(ref y, 120f, "Kinds");
            var lookButtons = new CarvedButton[LookKinds.Length];
            for (int i = 0; i < LookKinds.Length; i++)
            {
                var kind = LookKinds[i];
                var b = Action(tabs, "Look" + LookNames[i], LookNames[i], new Vector2(0.5f, 0.5f), new Vector2((i - 2.5f) * 158f, 0), new Vector2(152, 100), ButtonKind.Secondary,
                    () => { _lookKind = kind; _picked = null; HouseStyle.EndPreview(); _signature = -1; _ui.Play(UiCue.Tab); Refresh(); });
                b.SetSelected(kind == _lookKind);
                lookButtons[i] = b;
            }

            CarvedButton.SameSize(lookButtons);

            // The items of the kind, three to a row.
            int col = 0;
            float rowY = y;
            const float cellW = 318f, cellH = 232f;
            foreach (var item in CosmeticCatalog.OfKind(_lookKind))
            {
                var cell = _ui.Chrome.Panel(_content, "Item " + item.Id, new Vector2(0.5f, 1f), new Vector2((col - 1) * (cellW + 10f), -rowY - cellH * 0.5f), new Vector2(cellW, cellH), PanelStyle.Row);
                _rows.Add(cell.gameObject);
                LookCell(cell, item, wardrobe, heir);
                col++;
                if (col == 3)
                {
                    col = 0;
                    rowY += cellH + 10f;
                }
            }

            if (col > 0) rowY += cellH + 10f;
            return rowY + 10f;
        }

        private CosmeticInfo Shown(CosmeticKind kind) =>
            _picked != null && _picked.Kind == kind ? _picked : _family.Live.Wardrobe.Worn(kind);

        private void LookCell(RectTransform cell, CosmeticInfo item, Wardrobe wardrobe, Heir heir)
        {
            bool owned = wardrobe.Owns(item.Id);
            bool worn = wardrobe.Worn(item.Kind).Id == item.Id;
            bool picked = _picked != null && _picked.Id == item.Id;
            var family = item.Kind == CosmeticKind.Cloak ? HeroLooks.CrestCloth[0] : HeroLooks.CrestColors[0];
            var swatch = HouseStyle.Swatch(item, family);
            var ink = item.Kind == CosmeticKind.CrestShape || item.Kind == CosmeticKind.Title ? UiColors.Gold : swatch;
            _ui.Chrome.Medallion(cell, "Icon", new Vector2(0.5f, 1f), new Vector2(0, -62), 92, HouseStyle.IconOf(item), Color.Lerp(swatch, Color.black, item.Kind == CosmeticKind.CrestColor || item.Kind == CosmeticKind.Cloak ? 0.35f : 0.75f), ink);
            var label = _ui.Type.Text(cell, "Name", item.Name, TextStyle.BodyStrong, new Vector2(0.5f, 0f), new Vector2(0, 92), new Vector2(300, 40));
            label.enableAutoSizing = true;
            label.fontSizeMin = 24f;
            label.fontSizeMax = UiSpace.MinText;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = owned ? TypeKit.Ivory : TypeKit.Parchment;
            string status = worn ? "WORN" : owned ? "OWNED" : item.CanBuy ? item.Price + " SIGILS" : item.Line;
            var line = _ui.Type.Text(cell, "Status", status, worn || owned || item.CanBuy ? TextStyle.Label : TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, 42), new Vector2(292, 62));
            line.enableAutoSizing = true; // how a look is earned takes two lines
            line.fontSizeMin = 22f;
            line.fontSizeMax = 26f;
            line.lineSpacing = -14f;
            TextPipe.On(line).Tied = true;
            line.overflowMode = TextOverflowModes.Ellipsis;
            line.color = worn ? UiColors.Heal : owned ? UiColors.Gold : item.CanBuy ? UiColors.Gold.WithAlpha(0.8f) : TypeKit.Faint;
            if (!owned && !item.CanBuy) _ui.Chrome.Icon(cell, "Lock", IconId.Lock, new Vector2(1, 1), new Vector2(-28, -28), 30, TypeKit.Parchment);
            var trim = cell.Find("Trim");
            if (trim != null && picked) trim.GetComponent<UnityEngine.UI.Image>().color = UiColors.Gold;

            var hit = cell.gameObject.AddComponent<UnityEngine.UI.Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = cell.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() => Pick(item));
        }

        /// <summary>Picks an item to look at: the preview shows it at once; WEAR or BUY makes it stay.</summary>
        public void Pick(CosmeticInfo item)
        {
            _ui.Play(UiCue.Click);
            _picked = item;
            if (item.Kind == CosmeticKind.Title) HouseStyle.EndPreview();
            else HouseStyle.Preview(item);
            _signature = -1;
            Refresh();
        }

        private void PickedAction(RectTransform preview, CosmeticInfo item)
        {
            var live = _family.Live;
            bool owned = live.Wardrobe.Owns(item.Id);
            bool worn = live.Wardrobe.Worn(item.Kind).Id == item.Id;
            var at = new Vector2(-170, 60);
            var anchor = new Vector2(1, 0);
            if (worn)
            {
                Action(preview, "Wear", "WORN", anchor, at, new Vector2(300, 100), ButtonKind.Secondary, () => { }, IconId.Check).SetLocked("Already worn");
            }
            else if (owned)
            {
                Action(preview, "Wear", "WEAR", anchor, at, new Vector2(300, 100), ButtonKind.Primary, () => Wear(item), IconId.Check);
            }
            else if (item.CanBuy)
            {
                var buy = Action(preview, "Buy", "BUY  " + item.Price, anchor, at, new Vector2(300, 100), ButtonKind.Primary, () => Buy(item), IconId.Sigil);
                if (!live.CanBuy(item.Id)) buy.SetLocked($"Needs {item.Price} Sigils: deeds, the Hearth and House Rank pay them");
            }
            else
            {
                Action(preview, "Locked", "LOCKED", anchor, at, new Vector2(300, 100), ButtonKind.Secondary, () => { }, IconId.Lock).SetLocked(item.Line);
            }
        }

        private void Wear(CosmeticInfo item)
        {
            if (!_family.Live.Wear(item.Id)) return;
            _ui.Play(UiCue.Toggle);
            HouseStyle.EndPreview();
            HouseStyle.Apply();
            _signature = -1;
            Refresh();
        }

        private void Buy(CosmeticInfo item)
        {
            if (!_family.Live.Buy(item.Id)) return;
            _ui.Play(UiCue.Buy);
            _ui.Toast(item.Name + " is yours", UiColors.Gold, true);
            HouseStyle.EndPreview();
            HouseStyle.Apply();
            _signature = -1;
            Refresh();
        }
    }
}
