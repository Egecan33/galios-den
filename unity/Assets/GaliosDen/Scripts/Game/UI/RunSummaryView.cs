using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Live;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>What the summary shows about a finished run, filled by the director from the run.</summary>
    public struct RunEnd
    {
        public bool Escaped;
        public int Floor;
        public int GoldCarried;
        public int Kills;
        public string Killer;
        public GameModeId Mode;

        /// <summary>Den events the run met.</summary>
        public int Events;

        /// <summary>The gold those events gave (or, below zero, took).</summary>
        public int EventGold;

        /// <summary>Times the descent was continued after the game closed (unity/DESIGN.md, "Continuing a descent").</summary>
        public int Resumes;
    }

    /// <summary>
    /// The end of a run: ESCAPED or FALLEN written in, the heir's story line,
    /// the numbers rolling up (floor, gold carried, banked, kills), then what
    /// the run earned the family: feats, heirlooms, records, unlocks.
    /// </summary>
    public sealed class RunSummaryView : MonoBehaviour
    {
        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _panel;
        private TextMeshProUGUI _banner;
        private TextMeshProUGUI _heir;
        private TextMeshProUGUI _story;
        private readonly RollingNumber[] _numbers = new RollingNumber[4];
        private readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[4];
        private readonly RectTransform[] _cells = new RectTransform[4];
        private RectTransform _extras;
        private readonly List<GameObject> _extraRows = new List<GameObject>();
        private readonly List<string> _extraTexts = new List<string>();

        /// <summary>Most lines under the numbers: what fits between them and the live strip above the button at 1080x1920.</summary>
        private const int MaxExtras = 7;

        /// <summary>The lines under the numbers, top to bottom, as shown (rich text).</summary>
        public IReadOnlyList<string> Lines => _extraTexts;

        /// <summary>The line that says what stayed on the body, when a fall left gear there: the Body lesson points at it.</summary>
        public RectTransform BodyRow { get; private set; }

        /// <summary>The line that names the gear that broke, when some did: the Durability lesson points at it.</summary>
        public RectTransform BrokeRow { get; private set; }
        private CarvedButton _continue;
        private Image _glow;

        // The live strip: Renown and House Rank, deeds moved, a board climbed.
        private RectTransform _live;
        private CanvasGroup _liveGroup;
        private TextMeshProUGUI _renown, _rank, _deeds, _boardLine;
        private FillBar _rankBar;
        private Coroutine _boardWork;
        private Progression _family;

        /// <summary>The board line of the live strip ("Knight, today: 3rd, up from 7th").</summary>
        public string BoardLine => _boardLine != null ? _boardLine.text : string.Empty;

        /// <summary>The Renown line of the live strip.</summary>
        public string RenownLine => _renown != null ? _renown.text : string.Empty;

        /// <summary>The family the live strip reads its boards from (set by the director).</summary>
        public void Bind(Progression family) => _family = family;

        public event Action Continue;

        public bool Visible => _root.gameObject.activeSelf;
        public CarvedButton ContinueButton => _continue;

        /// <summary>The row listing the bounties this run paid, when it paid any (the bounty lesson spotlights it).</summary>
        public RectTransform BountyRow { get; private set; }

        /// <summary>The row that says how many years passed at home with this descent; null when none did.</summary>
        public RectTransform YearsRow { get; private set; }

        public static RunSummaryView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "RunSummary");
            SafeAreaFitter.Fit(root);
            UiKit.SubCanvas(root, true);
            var view = root.gameObject.AddComponent<RunSummaryView>();
            view._ui = ui;
            view._root = root;
            view.Build();
            root.gameObject.SetActive(false);
            return view;
        }

        private void Build()
        {
            var chrome = _ui.Chrome;
            var type = _ui.Type;
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            chrome.Scrim(_root, "Scrim", 0.7f);
            _glow = chrome.Sprite(_root, "Glow", UiArt.Glow, new Vector2(0.5f, 1f), new Vector2(0, -300), new Vector2(1500, 700), new Color(1f, 0.75f, 0.3f, 0.25f));

            var top = new Vector2(0.5f, 1f);
            _banner = type.Text(_root, "Banner", "ESCAPED", TextStyle.Title, top, new Vector2(0, -230), new Vector2(1040, 160));
            _banner.textWrappingMode = TextWrappingModes.NoWrap;
            _banner.enableAutoSizing = true;
            _banner.fontSizeMin = 60;
            _banner.fontSizeMax = 132;
            _heir = type.Text(_root, "Heir", "", TextStyle.Subheading, top, new Vector2(0, -350), new Vector2(980, 60));
            _heir.textWrappingMode = TextWrappingModes.NoWrap;
            _heir.enableAutoSizing = true;
            _heir.fontSizeMin = 28;
            _heir.fontSizeMax = 46;
            _heir.color = TypeKit.Ivory;
            _story = type.Text(_root, "Story", "", TextStyle.LoreItalic, top, new Vector2(0, -440), new Vector2(940, 110));
            _story.color = TypeKit.Parchment;

            _panel = chrome.Panel(_root, "Numbers", top, new Vector2(0, -700), new Vector2(1000, 330));
            string[] names = { "FLOOR", "GOLD CARRIED", "GOLD BANKED", "KILLS" };
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 245f;
                float y = i < 2 ? 70f : -86f;
                var cell = UiKit.Rect(_panel, "Cell", new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(470, 140));
                _cells[i] = cell;
                var number = type.Text(cell, "Value", "0", TextStyle.Number, new Vector2(0.5f, 0.5f), new Vector2(0, 18), new Vector2(460, 84));
                number.fontSize = 72;
                number.textWrappingMode = TextWrappingModes.NoWrap;
                _ui.Type.Gold(number, glow: false);
                _numbers[i] = RollingNumber.On(number);
                _labels[i] = type.Text(cell, "Label", names[i], TextStyle.Label, new Vector2(0.5f, 0.5f), new Vector2(0, -48), new Vector2(460, 34));
                _labels[i].color = TypeKit.Parchment;
                _labels[i].fontSize = 22;
            }

            _extras = UiKit.Rect(_root, "Extras", top, new Vector2(0, -900), new Vector2(1000, 600), new Vector2(0.5f, 1f));
            BuildLive();
            _continue = chrome.Button(_root, "Continue", "CONTINUE", new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(860, 140), ButtonKind.Primary, () =>
            {
                _ui.Play(UiCue.Click);
                Continue?.Invoke();
            }, IconId.ChevronRight);
        }

        public void Show(RunEnd end, RunSummary summary, Heir heir)
        {
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            _ui.Play(UiCue.Reveal);

            _banner.text = end.Escaped ? "ESCAPED" : "FALLEN";
            if (end.Escaped) _ui.Type.Gold(_banner);
            else _ui.Type.Tinted(_banner, UiColors.Danger);
            _glow.color = end.Escaped ? new Color(1f, 0.75f, 0.3f, 0.28f) : new Color(0.9f, 0.15f, 0.2f, 0.22f);
            MagicText.On(_banner).SpellIn(0.07f, true, 10f, 0.4f);

            var info = ModeCatalog.Get(end.Mode);
            _heir.text = heir != null ? heir.Title : info.Name;
            string story = summary != null && !string.IsNullOrEmpty(summary.Story) ? summary.Story
                : end.Escaped ? $"Climbed out of floor {end.Floor} with {end.GoldCarried} gold."
                : $"Fell to {(string.IsNullOrEmpty(end.Killer) ? "the den" : end.Killer)} on floor {end.Floor}.";
            _story.text = story;
            MagicText.On(_story).SpellIn(0.012f, false, 0f, 0.2f);

            int banked = summary != null ? summary.GoldBanked : end.Escaped ? end.GoldCarried : 0;
            _numbers[0].Roll(0, end.Floor, 0.5f);
            _numbers[1].Roll(0, end.GoldCarried, 0.65f);
            _numbers[2].Roll(0, banked, 0.8f);
            _numbers[3].Roll(0, end.Kills, 0.95f);
            _labels[2].text = summary != null && summary.VaultKept > 0 ? "SENT HOME" : "GOLD BANKED";
            for (int i = 0; i < 4; i++) Motion.Scale(_cells[i], 0.6f, 1f, 0.4f, Ease.OutBack, 0.45f + i * 0.12f);

            BuildExtras(end, summary, heir);
            ShowLive(summary);

            _continue.SetLabel(summary != null && summary.ChildrenAwait ? "THE FAMILY GROWS" : "BACK TO THE HALL");
            _continue.SetIcon(summary != null && summary.ChildrenAwait ? IconId.Family : IconId.Manor);
            Motion.Fade(_group, 0f, 1f, 0.3f);
            Motion.Scale(_continue.Rect, 0.5f, 1f, 0.4f, Ease.OutBack, 1.3f);
            Motion.Move(_panel, new Vector2(0, -760), new Vector2(0, -700), 0.45f, Ease.OutBackSoft, 0.35f);
        }

        private void BuildLive()
        {
            _live = _ui.Chrome.Panel(_root, "Live", new Vector2(0.5f, 0f), new Vector2(0, 236 + 118), new Vector2(1000, 220), PanelStyle.Row);

            _liveGroup = _live.gameObject.AddComponent<CanvasGroup>();
            _liveGroup.blocksRaycasts = false;
            var left = new Vector2(0, 1);
            _ui.Chrome.Medallion(_live, "Laurel", left, new Vector2(74, -74), 96, IconId.Laurel, Palette.Hex(0x4A3A22), UiColors.Gold);
            _renown = _ui.Type.Text(_live, "Renown", "", TextStyle.Number, left, new Vector2(74, -150), new Vector2(140, 40));
            _renown.fontSize = 28;
            _renown.color = UiColors.Gold;
            _rank = _ui.Type.Text(_live, "Rank", "", TextStyle.BodyStrong, left, new Vector2(150 + 200, -40), new Vector2(400, 44), TextAlignmentOptions.Left);
            _rank.fontSize = 30;
            _rank.color = TypeKit.Ivory;
            _rankBar = FillBar.Create(_ui.Chrome, _live, "RankBar", left, new Vector2(560 + 200, -40), new Vector2(380, 20), UiColors.Gold);
            _deeds = _ui.Type.Text(_live, "Deeds", "", TextStyle.Caption, left, new Vector2(150 + 400, -100), new Vector2(800, 40), TextAlignmentOptions.Left);
            _deeds.fontSize = 26;
            _deeds.color = TypeKit.Parchment;
            _deeds.textWrappingMode = TextWrappingModes.NoWrap;
            _deeds.overflowMode = TextOverflowModes.Ellipsis;
            _boardLine = _ui.Type.Text(_live, "Board", "", TextStyle.Caption, left, new Vector2(150 + 400, -154), new Vector2(800, 40), TextAlignmentOptions.Left);
            _boardLine.fontSize = 26;
            _boardLine.color = TypeKit.Parchment;
            _boardLine.textWrappingMode = TextWrappingModes.NoWrap;
            _boardLine.overflowMode = TextOverflowModes.Ellipsis;
            _live.gameObject.SetActive(false);
        }

        private void ShowLive(RunSummary summary)
        {
            if (_boardWork != null) StopCoroutine(_boardWork);
            _boardWork = null;
            var live = summary?.Live;
            bool show = live != null && live != LiveRunResult.Empty && (live.Renown > 0 || live.Deeds.Count > 0 || live.Boards.Count > 0);
            _live.gameObject.SetActive(show);
            if (!show) return;

            _renown.text = "+" + live.Renown;
            int gained = live.RankAfter - live.RankBefore;
            _rank.text = gained > 0 ? $"HOUSE RANK {live.RankAfter}  ·  UP {gained}!" : "House Rank " + live.RankAfter;
            _rank.color = gained > 0 ? UiColors.Gold : TypeKit.Ivory;
            float share = 1f;
            if (_family != null)
            {
                var (into, need) = _family.Live.RankProgress;
                share = into / (float)Mathf.Max(1, need);
            }

            _rankBar.Set(gained > 0 ? 0f : Mathf.Max(0f, share - 0.15f), true);
            _rankBar.Set(share);
            if (gained > 0) _ui.Play(UiCue.RankUp);

            int done = 0, moved = 0;
            string doneText = null;
            foreach (var d in live.Deeds)
            {
                if (d.Completed)
                {
                    done++;
                    doneText ??= d.Deed.Text;
                }
                else if (d.After > d.Before) moved++;
            }

            _deeds.text = done > 0 ? (done == 1 ? "Deed done: " + doneText + ". Claim it in Today." : done + " deeds done. Claim them in Today.")
                : moved > 0 ? (moved == 1 ? "A deed moved forward" : moved + " deeds moved forward")
                : "No deed moved this run";
            _deeds.color = done > 0 ? UiColors.Gold : TypeKit.Parchment;
            if (done > 0) _ui.Play(UiCue.Deed);

            _boardLine.text = string.Empty;
            BoardMove best = null;
            foreach (var move in live.Boards)
            {
                if (!move.NewBest) continue;
                if (best == null || move.Board.Kind == BoardKind.ClassDaily) best = move;
            }

            if (best != null && _family != null && best.Board.Kind != BoardKind.DailyDen) _boardWork = StartCoroutine(Climb(best));
            else if (live.Boards.Count > 0 && best == null) _boardLine.text = "No new best on the boards this time";

            Motion.Fade(_liveGroup, 0f, 1f, 0.3f, Ease.OutCubic, 1.1f);
            Motion.Move(_live, new Vector2(0, 236 + 118 - 30), new Vector2(0, 236 + 118), 0.35f, Ease.OutBackSoft, 1.1f);
        }

        /// <summary>Works out where the run put the house on its board, a rival a frame, then says it.</summary>
        private IEnumerator Climb(BoardMove move)
        {
            _boardLine.text = "Counting the rival houses...";
            var local = LiveBoards.Local(_family);
            while (!local.WarmOne(move.Board)) yield return null;
            var field = local.Field(move.Board);
            var ranked = local.Board(move.Board);
            int after = BoardRanking.RankOf(ranked, _family.Live.PlayerId);
            int before = 0;
            if (move.Before > 0)
            {
                before = 1;
                foreach (var e in field) if (e.Score > move.Before) before++;
            }

            string passed = null;
            int count = 0;
            foreach (var e in field)
            {
                if (e.Score >= move.Before && e.Score < move.Entry.Score)
                {
                    count++;
                    passed ??= e.House;
                }
            }

            string news = before > after ? ", up from " + LiveBoards.Ordinal(before) : before == 0 ? ", a new place" : string.Empty;
            if (count > 0) news += count == 1 ? ", passed " + passed : $", passed {count} houses";

            // "Weekly: 3rd" alone has no fixed words for the sink to match, so its two parts are joined for it.
            string where = news.Length > 0 ? move.Board.Title + ": " + LiveBoards.Ordinal(after) + news : Loc.Join(": ", new[] { move.Board.Title, LiveBoards.Ordinal(after) });
            _boardLine.text = where;
            _boardLine.color = UiColors.Gold;
            if (count > 0) _ui.Play(UiCue.Overtaken);
            _boardWork = null;
        }

        public void Hide()
        {
            if (!_root.gameObject.activeSelf) return;
            _root.gameObject.SetActive(false);
        }

        private void BuildExtras(RunEnd end, RunSummary summary, Heir heir)
        {
            foreach (var go in _extraRows) Destroy(go);
            _extraRows.Clear();
            _extraTexts.Clear();
            BountyRow = null;
            YearsRow = null;
            BodyRow = null;
            BrokeRow = null;
            float y = 0f;
            int n = 0;
            if (!end.Escaped && !string.IsNullOrEmpty(end.Killer)) Extra(ref y, ref n, IconId.Skull, UiColors.Danger, "Felled by " + end.Killer);
            EventsLine = EventsText(end);
            if (EventsLine != null) Extra(ref y, ref n, IconId.Book, end.EventGold < 0 ? UiColors.Danger : UiColors.Gold, EventsLine);
            if (end.Resumes > 0) Extra(ref y, ref n, IconId.Descend, UiColors.Parchment, ResumedText(end.Resumes));
            if (summary != null)
            {
                // The years of the descent: the Hall's year jumps by this much, and the chronicle tells the rest.
                YearsRow = summary.YearsLine != null ? Extra(ref y, ref n, IconId.Family, UiColors.Parchment, summary.YearsLine) : null;
                if (summary.GoldLost > 0 && !end.Escaped) Extra(ref y, ref n, IconId.Coin, UiColors.Danger, $"{summary.GoldLost} gold lost in the den" + (summary.VaultKept > 0 ? $", {summary.VaultKept} still came home" : ""));
                PactExtras(ref y, ref n, end, summary);
                GearLines(ref y, ref n, summary, heir);
                if (summary.SagaEnded) Extra(ref y, ref n, IconId.Crown, UiColors.Gold, "The First Keeper falls. The saga is ended.");
                if (summary.NewBestScore) Extra(ref y, ref n, IconId.Star, UiColors.Gold, $"New best score: {summary.Score}");
                if (summary.NewDeepestFloor) Extra(ref y, ref n, IconId.Descend, UiColors.Gold, $"Deepest floor yet: {end.Floor}");
                if (summary.NewDailyBest) Extra(ref y, ref n, IconId.Daily, UiColors.Gold, "Best run of today's den");
                if (summary.Mode == GameModeId.DailyDen) DailyPlace(ref y, ref n, summary.Score);
                foreach (var feat in summary.NewFeats)
                {
                    var info = FeatCatalog.Get(feat);
                    Extra(ref y, ref n, IconId.Feats, UiColors.Gold, $"Feat: {info.Name}  +{info.RewardGold} gold");
                }

                foreach (var heirloom in summary.NewHeirlooms) Extra(ref y, ref n, IconId.Heirloom, UiColors.Magic, "Heirloom found: " + HeirloomCatalog.Get(heirloom).Name);
                foreach (var shade in summary.ShadesLaidToRest) Extra(ref y, ref n, IconId.Candle, UiColors.Parchment, $"{shade.Title} is laid to rest");
                foreach (var mode in summary.ModesUnlocked) Extra(ref y, ref n, Lexicon.ModeIcon(mode), UiColors.Magic, "Unlocked: " + ModeCatalog.Get(mode).Name);
                if (summary.CursesUnlocked) Extra(ref y, ref n, IconId.Curses, UiColors.Danger, "Den Curses unlocked");
            }
        }

        /// <summary>
        /// The pact's part of the summary: the Blight and its score multiplier,
        /// what the pact paid (bounties, its share of the gold) or cost (the
        /// gate's toll), titles and records earned, and what opened.
        /// </summary>
        private void PactExtras(ref float y, ref int n, RunEnd end, RunSummary summary)
        {
            if (summary.PactOpened) Extra(ref y, ref n, IconId.Blight, PactArt.Blight, "The Bone Colossus falls: the Pact of Damnation is open");
            else if (summary.ConditionsUnlocked.Count > 0)
            {
                int count = summary.ConditionsUnlocked.Count;
                Extra(ref y, ref n, IconId.Blight, PactArt.Blight, count == 1 ? "A new pact condition unlocked" : $"{count} new pact conditions unlocked");
            }

            if (summary.Blight <= 0) return;
            var blightColor = PactArt.BlightColor(summary.Blight);
            Extra(ref y, ref n, IconId.Blight, blightColor, $"Sworn at Blight {summary.Blight}: score ×{summary.ScoreMultiplier:0.0}");
            if (summary.Bounties.Count > 0)
            {
                int gold = 0, shards = 0;
                var names = new List<string>();
                foreach (var bounty in summary.Bounties)
                {
                    gold += bounty.Gold;
                    shards += bounty.Shards;
                    names.Add(PactArt.BossName(bounty.Boss));
                }

                BountyRow = Extra(ref y, ref n, IconId.Vault, UiColors.Gold, Loc.Format("Bounty paid for {bosses}: +{0} gold, +{1} shards", ("bosses", Loc.Join(", ", names)), ("0", gold), ("1", shards)));
                _ui.Play(UiCue.Bounty);
            }

            double bonus = PactRules.GoldBonus(summary.Blight);
            if (end.Escaped && bonus > 0 && end.GoldCarried > 0)
            {
                int share = Mathf.RoundToInt((float)(end.GoldCarried * bonus / (1 + bonus)));
                if (share > 0) Extra(ref y, ref n, IconId.Coin, PactArt.Blight, $"The pact paid about {share} of the gold carried (+{Mathf.RoundToInt((float)bonus * 100f)}%)");
            }

            if (summary.GateToll > 0) Extra(ref y, ref n, IconId.Coin, UiColors.Danger, $"The gate's toll took {summary.GateToll} gold");
            foreach (var milestone in summary.NewMilestones) Extra(ref y, ref n, IconId.Feats, UiColors.Gold, $"Title earned: {milestone.Title} (Blight {milestone.Blight})");
            foreach (var boss in summary.NewRecords) Extra(ref y, ref n, IconId.Crown, blightColor, $"Record: {PactArt.BossName(boss)} felled at Blight {summary.Blight}");
        }

        /// <summary>
        /// What the run did to the family's gear: what an escape banked and
        /// the shards its copies gave, what came back from a body, and after
        /// a fall what was lost, what stayed on the body and where, and
        /// anything worn that broke.
        /// </summary>
        private void GearLines(ref float y, ref int n, RunSummary summary, Heir heir)
        {
            var kept = new List<GearItem>();
            foreach (var grant in summary.GearBanked)
            {
                if (grant.IsNew) kept.Add(grant.Item);
            }

            string bankedLine = summary.FirstFindKept != null ? "First find, sent home: " : "Gear banked: ";
            if (kept.Count > 0) Extra(ref y, ref n, IconId.Satchel, UiColors.Gold, bankedLine + GearUi.List(GearUi.Sorted(kept, false), 2));
            if (summary.GearShards > 0)
            {
                int copies = summary.GearBanked.Count - kept.Count;
                Extra(ref y, ref n, IconId.Shard, UiColors.Magic, "+" + summary.GearShards + " shards from " + (copies == 1 ? "a copy" : copies + " copies") + " of gear you own");
            }

            foreach (var recovery in summary.GearRecovered)
            {
                string items = GearUi.List(GearUi.Sorted(recovery.Items, false), 1);
                Extra(ref y, ref n, IconId.Candle, UiColors.Parchment, recovery.LeftBehind > 0
                    ? Loc.Format("From {heir}'s body: {items}, {0} left behind", ("heir", recovery.Fallen.Name), ("items", items), ("0", recovery.LeftBehind))
                    : Loc.Format("From {heir}'s body: {items}", ("heir", recovery.Fallen.Name), ("items", items)));
            }

            if (summary.GearLost.Count > 0) Extra(ref y, ref n, IconId.Satchel, UiColors.Danger, "Gear lost in the den: " + GearUi.List(GearUi.Sorted(summary.GearLost, false), 2));
            if (summary.GearLeftEquipped.Count > 0)
            {
                Extra(ref y, ref n, IconId.Armory, UiColors.Danger, "Worn gear that fell too: " + GearUi.List(GearUi.Sorted(summary.GearLeftEquipped, false), summary.GearLeftEquipped.Count > 2 ? 1 : 2));
            }

            if (summary.GearBody != null && summary.GearBody.Count > 0)
            {
                var body = summary.GearBody;
                var fallen = heir != null && heir.Id == body.HeirId ? heir : summary.Heir;
                BodyRow = Extra(ref y, ref n, IconId.Skull, UiColors.Magic, Loc.Format("{items} left on {place}", ("items", GearUi.BestAndMore(body.Items)), ("place", GearUi.BodyPlace(fallen, body.Floor))));
            }

            if (summary.GearBroke.Count > 0)
            {
                int broke = summary.GearBroke.Count;
                BrokeRow = Extra(ref y, ref n, IconId.GearHammer, UiColors.Danger,
                    Loc.Format(broke == 1 ? "Broke: {items}. Mend it in the Armory" : "Broke: {items}. Mend them in the Armory",
                        ("items", GearUi.List(GearUi.Sorted(summary.GearBroke, false), broke > 2 ? 1 : 2))));
            }
        }

        /// <summary>The den events line of the last summary shown, or null when the run met none.</summary>
        public string EventsLine { get; private set; }

        /// <summary>"3 den events: +45 gold", "1 den event: 20 gold lost", or null for a run that met none.</summary>
        /// <summary>The summary's line for a continued descent: "Resumed once", "Resumed 3 times".</summary>
        public static string ResumedText(int resumes) => resumes == 1 ? "Resumed once" : $"Resumed {resumes} times";

        public static string EventsText(RunEnd end)
        {
            if (end.Events <= 0) return null;
            string met = end.Events == 1 ? "1 den event" : end.Events + " den events";
            if (end.EventGold > 0) return met + ": +" + end.EventGold + " gold";
            if (end.EventGold < 0) return met + ": " + -end.EventGold + " gold lost";
            return met + ", no gold either way";
        }

        /// <summary>Where this Daily Den run lands among today's rival houses.</summary>
        private void DailyPlace(ref float y, ref int n, int score)
        {
            var rivals = DailyBoardView.Rivals(DailyDen.Today(_family?.Clock));
            var board = DailyBoard.With(rivals, "You", score, true);
            int place = DailyBoard.PlaceOfPlayer(board);
            Extra(ref y, ref n, IconId.Feats, place <= 3 ? UiColors.Gold : UiColors.Ivory,
                place == 1 ? "First on today's board: no rival house banked more" : $"Place {place} of {board.Count} on today's board");
        }

        private RectTransform Extra(ref float y, ref int n, IconId icon, Color tint, string text)
        {
            if (n >= MaxExtras) return null;
            var row = UiKit.Rect(_extras, "Extra", new Vector2(0.5f, 1f), new Vector2(0, -y - 36f), new Vector2(940, 68));
            var group = row.gameObject.AddComponent<CanvasGroup>();
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(34, 0), 60, icon, Color.Lerp(tint, Color.black, 0.65f), tint);
            var label = _ui.Type.Text(row, "Text", text, TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(84 + 420, 0), new Vector2(840, 60), TextAlignmentOptions.Left);
            label.fontSize = 30;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            // A long line (three gear names) shrinks a little before it is cut.
            label.enableAutoSizing = true;
            label.fontSizeMax = 30;
            label.fontSizeMin = 23;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = Color.Lerp(tint, Color.white, 0.5f);
            Motion.Fade(group, 0f, 1f, 0.25f, Ease.OutCubic, 1.0f + n * 0.12f);
            Motion.Move(row, new Vector2(-40, -y - 36f), new Vector2(0, -y - 36f), 0.35f, Ease.OutBackSoft, 1.0f + n * 0.12f);
            _extraRows.Add(row.gameObject);
            _extraTexts.Add(text);
            y += 76f;
            n++;
            return row;
        }
    }
}
