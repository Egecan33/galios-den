using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Pact of Damnation, full screen: the Blight sigil and its total at
    /// the top with what it pays (gold, rarer loot, score, open bounties),
    /// then every condition in five chapters by the boss that unlocks it, each
    /// with its moving picture, its rule at the sworn rank and the next, rank
    /// pips and a pair of 96-unit steppers. Locked conditions show the boss
    /// that opens them. CLEAR ALL and DONE stay at the foot. The family keeps
    /// the pact between descents, so the sheet opens on the last one sworn.
    /// </summary>
    public sealed class PactSheet : MonoBehaviour
    {
        public const float Step = 96f;
        private const float RowHeight = 196f;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _panel;
        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _title, _total, _pays, _bounties, _rank;
        private PactVisual _sigil;
        private RollingNumber _number;
        private CarvedButton _clear, _done;
        private Progression _family;
        private readonly List<Row> _rows = new List<Row>();

        /// <summary>The sheet changed the sworn pact (the Hall repaints its control).</summary>
        public event Action Changed;

        public event Action Closed;

        public bool Open => _root != null && _root.gameObject.activeSelf;

        public IReadOnlyList<Row> Rows => _rows;

        public CarvedButton ClearButton => _clear;

        public CarvedButton DoneButton => _done;

        public string TotalText => _total.text;

        public string BountyText => _bounties.text;

        public static PactSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "PactSheet");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<PactSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, () => sheet.Close());
            return sheet;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _ui.Chrome.Scrim(_root, "Scrim", 0.86f);
            _panel = UiKit.Stretch(_root, "Panel");

            var top = new Vector2(0.5f, 1f);
            _title = _ui.Type.Text(_panel, "Title", "PACT OF DAMNATION", TextStyle.Subheading, top, new Vector2(0, -78), new Vector2(980, 64));
            _ui.Type.Gold(_title, glow: false);
            _title.characterSpacing = 6f;
            _sigil = PactVisual.Create(_ui, _panel, top, new Vector2(-330, -196), PactVisual.Extra.Sigil, 150f);
            _total = _ui.Type.Text(_panel, "Total", "BLIGHT 0", TextStyle.Heading, top, new Vector2(90, -168), new Vector2(620, 70), TextAlignmentOptions.Left);
            _total.textWrappingMode = TextWrappingModes.NoWrap;
            _number = RollingNumber.On(_total, "BLIGHT {0}");
            _pays = _ui.Type.Text(_panel, "Pays", "", TextStyle.Caption, top, new Vector2(90, -226), new Vector2(620, 40), TextAlignmentOptions.Left);
            _pays.fontSize = 26;
            _pays.color = TypeKit.Parchment;
            _pays.textWrappingMode = TextWrappingModes.NoWrap;
            _rank = _ui.Type.Text(_panel, "Rank", "", TextStyle.Caption, top, new Vector2(90, -264), new Vector2(620, 36), TextAlignmentOptions.Left);
            _rank.fontSize = 24;
            _rank.color = UiColors.Gold;
            _rank.textWrappingMode = TextWrappingModes.NoWrap;
            _bounties = _ui.Type.Text(_panel, "Bounties", "", TextStyle.Caption, top, new Vector2(0, -330), new Vector2(980, 70));
            _bounties.fontSize = 25;
            _bounties.color = TypeKit.Ivory;
            _ui.Chrome.Divider(_panel, top, new Vector2(0, -376), 860f, 0.5f);

            // The list fills the middle; the buttons sit in the thumb's reach at the foot.
            _scroll = UiKit.Scroll(_panel, "Conditions", new Vector4(0, 196, 0, 390), out _content);

            var bottom = new Vector2(0.5f, 0f);
            _clear = _ui.Chrome.Button(_panel, "Clear", "CLEAR ALL", bottom, new Vector2(-250, 98), new Vector2(440, 120), ButtonKind.Secondary, ClearAll, IconId.Close);
            _clear.LockedTap += _ui.Deny;
            _done = _ui.Chrome.Button(_panel, "Done", "DONE", bottom, new Vector2(250, 98), new Vector2(440, 120), ButtonKind.Primary, Close, IconId.Check);
        }

        public void Show(Progression family)
        {
            _family = family;
            if (family == null) return;
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            BuildRows();
            Refresh(false);
            _content.anchoredPosition = Vector2.zero;
            Motion.Fade(_group, 0f, 1f, 0.22f);
            Motion.Move(_panel, new Vector2(0, -80), Vector2.zero, 0.36f, Ease.OutBackSoft);
            MagicText.On(_title).SpellIn(0.03f, !Motion.Reduced);
            int n = Mathf.Min(_rows.Count, 8);
            for (int i = 0; i < n; i++) Motion.PopIn(_rows[i].Rect, _rows[i].Group, 0.05f + i * 0.03f);
        }

        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Tab);
            _root.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        /// <summary>Lifts every condition.</summary>
        public void ClearAll()
        {
            if (_family == null) return;
            if (_family.SwornPact.IsEmpty)
            {
                _ui.Deny(null);
                return;
            }

            _family.ClearPact();
            _ui.Play(UiCue.Toggle);
            Motion.Shake(_total.rectTransform, 10f, 0.3f);
            Refresh(true);
            Changed?.Invoke();
        }

        /// <summary>One rank up (+1) or down (-1) on a condition; false when locked or already at the end.</summary>
        public bool Nudge(PactConditionId id, int by)
        {
            if (_family == null) return false;
            var row = _rows.Find(r => r.Id == id);
            if (!_family.IsPactUnlocked(id))
            {
                if (row != null) Motion.Shake(row.Rect, 12f, 0.3f);
                _ui.Deny("Fell " + PactArt.BossName(PactCatalog.Get(id).UnlockedBy) + " to unlock it.");
                return false;
            }

            int rank = _family.SwornPact.Rank(id);
            int next = Mathf.Clamp(rank + by, 0, PactCatalog.Get(id).MaxRank);
            if (next == rank)
            {
                _ui.Play(UiCue.Deny);
                if (row != null) Motion.Shake(row.Rect, 8f, 0.25f);
                return false;
            }

            _family.SetPactRank(id, next);
            _ui.Play(by > 0 ? UiCue.Swear : UiCue.Click);
            if (row != null) Motion.Punch(row.Rect, by > 0 ? 0.04f : 0.02f, 0.2f);
            Refresh(true);
            Changed?.Invoke();
            return true;
        }

        private void BuildRows()
        {
            foreach (var row in _rows) Destroy(row.gameObject);
            _rows.Clear();
            foreach (Transform child in _content) Destroy(child.gameObject);

            float y = 10f;
            foreach (BossId boss in Enum.GetValues(typeof(BossId)))
            {
                bool open = _family.Stats.HasBeaten(boss);
                var header = _ui.Type.Text(_content, "Chapter", (open ? "SWORN BEFORE " : "SEALED UNTIL ") + PactArt.BossName(boss).ToUpperInvariant() + " FALLS",
                    TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(0, -y - 26f), new Vector2(980, 40));
                header.color = PactArt.BossInk(boss).WithAlpha(open ? 1f : 0.55f);
                header.fontSize = 24;
                y += 58f;
                foreach (var condition in PactCatalog.UnlockedBy(boss))
                {
                    _rows.Add(Row.Create(_ui, this, _content, y, condition));
                    y += RowHeight + 12f;
                }

                y += 10f;
            }

            _content.sizeDelta = new Vector2(0, y + 20f);
        }

        private void Refresh(bool animate)
        {
            var pact = _family.SwornPact;
            int blight = pact.Blight;
            _number.Set(blight, animate);
            _total.color = PactArt.BlightColor(blight);
            int gold = Mathf.RoundToInt((float)PactRules.GoldBonus(blight) * 100f);
            int loot = Mathf.RoundToInt((float)PactRules.LootShift(blight) * 100f);
            _pays.text = blight > 0
                ? $"+{gold}% gold  ·  loot {loot}% rarer  ·  score ×{PactRules.ScoreMultiplier(blight):0.0}"
                : $"Swear conditions to raise the Blight (up to {_family.MaxBlight} now)";
            var title = _family.Pact.Title;
            _rank.text = title != null
                ? $"{title.ToUpperInvariant()}  ·  HIGHEST BLIGHT {_family.Pact.HighestBlight}  ·  {_family.Pact.MilestoneIds.Count} TROPHIES"
                : _family.Pact.HighestBlight > 0 ? $"HIGHEST BLIGHT {_family.Pact.HighestBlight}" : "Kept for the next descent";
            var open = _family.Pact.OpenBounties(blight);
            int threshold = PactRules.ThresholdFor(blight);
            if (blight <= 1 || threshold == 0)
            {
                _bounties.text = "Bounties start at Blight 2: each boss pays once per threshold.";
            }
            else
            {
                int openGold = 0;
                var names = new List<string>();
                foreach (var bounty in open)
                {
                    openGold += bounty.Gold;
                    names.Add(PactArt.BossName(bounty.Boss));
                }

                string gold2 = UiColors.HexOf(UiColors.Gold);
                string bosses = Loc.Join(", ", names);
                _bounties.text = open.Count == 1
                    ? Loc.Format("<color=#{ink}>1 bounty open at Blight {1}</color> ({2} gold): {bosses}", ("ink", gold2), ("1", threshold), ("2", openGold), ("bosses", bosses))
                    : open.Count > 0
                    ? Loc.Format("<color=#{ink}>{0} bounties open at Blight {1}</color> ({2} gold): {bosses}", ("ink", gold2), ("0", open.Count), ("1", threshold), ("2", openGold), ("bosses", bosses))
                    : $"Every bounty at Blight {threshold} is claimed. Raise the Blight for new ones.";
            }

            _clear.SetLocked(pact.IsEmpty ? "No pact to clear." : null);
            foreach (var row in _rows) row.Refresh(_family, pact);
        }

        /// <summary>One condition: picture, name, rule, rank pips, and the steppers.</summary>
        public sealed class Row : MonoBehaviour
        {
            private PactSheet _sheet;
            private PactCondition _condition;
            private TextMeshProUGUI _name, _rule, _next, _points;
            private readonly List<Image> _pips = new List<Image>();
            private Image _lock;
            private PactVisual _visual;

            public PactConditionId Id => _condition.Id;

            public RectTransform Rect { get; private set; }

            public CanvasGroup Group { get; private set; }

            public CarvedButton Minus { get; private set; }

            public CarvedButton PlusButton { get; private set; }

            public string RuleText => _rule.text;

            public static Row Create(UiContext ui, PactSheet sheet, RectTransform parent, float y, PactCondition condition)
            {
                var rt = ui.Chrome.Panel(parent, condition.Name, new Vector2(0.5f, 1f), new Vector2(0, -y - RowHeight * 0.5f), new Vector2(1000, RowHeight), PanelStyle.Row);
                var row = rt.gameObject.AddComponent<Row>();
                row._sheet = sheet;
                row._condition = condition;
                row.Rect = rt;
                row.Group = rt.gameObject.AddComponent<CanvasGroup>();
                var left = new Vector2(0, 0.5f);
                row._visual = PactVisual.Create(ui, rt, left, new Vector2(84, 6), condition.Id, 124f);
                row._lock = ui.Chrome.Icon(rt, "Lock", IconId.Lock, left, new Vector2(84, 6), 64, TypeKit.Faint);
                row._name = ui.Type.Text(rt, "Name", condition.Name, TextStyle.BodyStrong, new Vector2(0, 1), new Vector2(166 + 260, -40), new Vector2(520, 44), TextAlignmentOptions.Left);
                row._name.fontSize = 33;
                row._name.textWrappingMode = TextWrappingModes.NoWrap;
                row._points = ui.Type.Text(rt, "Points", "", TextStyle.Label, new Vector2(0, 1), new Vector2(166 + 260, -78), new Vector2(520, 30), TextAlignmentOptions.Left);
                row._points.fontSize = 21;
                row._rule = ui.Type.Text(rt, "Rule", "", TextStyle.Caption, new Vector2(0, 1), new Vector2(166 + 260, -122), new Vector2(520, 56), TextAlignmentOptions.TopLeft);
                row._rule.fontSize = 24;
                row._rule.color = TypeKit.Ivory;
                row._next = ui.Type.Text(rt, "Next", "", TextStyle.Caption, new Vector2(0, 0), new Vector2(166 + 260, 26), new Vector2(520, 30), TextAlignmentOptions.Left);
                row._next.fontSize = 21;
                row._next.color = TypeKit.Faint;
                row._next.textWrappingMode = TextWrappingModes.NoWrap;
                row._next.overflowMode = TextOverflowModes.Ellipsis;
                var right = new Vector2(1, 0.5f);
                row.Minus = ui.Chrome.Button(rt, "Minus", "-", right, new Vector2(-170, 14), new Vector2(Step, Step), ButtonKind.Secondary, () => sheet.Nudge(condition.Id, -1));
                row.PlusButton = ui.Chrome.Button(rt, "Plus", null, right, new Vector2(-62, 14), new Vector2(Step, Step), ButtonKind.Primary, () => sheet.Nudge(condition.Id, +1), IconId.Plus);
                row.Minus.LockedTap += ui.Deny;
                row.PlusButton.LockedTap += reason =>
                {
                    if (!sheet._family.IsPactUnlocked(condition.Id)) sheet.Nudge(condition.Id, +1);
                    else ui.Deny(reason);
                };
                for (int i = 0; i < condition.MaxRank; i++)
                {
                    var pip = ui.Chrome.Sprite(rt, "Pip", UiArt.Diamond, right, new Vector2(-116 + (i - (condition.MaxRank - 1) * 0.5f) * 30f, -64), new Vector2(20, 20), Color.white);
                    pip.raycastTarget = false;
                    row._pips.Add(pip);
                }

                return row;
            }

            public void Refresh(Progression family, Pact pact)
            {
                bool open = family.IsPactUnlocked(Id);
                int rank = pact.Rank(Id);
                var ink = PactArt.Ink(Id);
                _visual.gameObject.SetActive(open);
                _lock.enabled = !open;
                Group.alpha = open ? 1f : 0.6f;
                _name.text = open ? _condition.Name : "Sealed condition";
                _name.color = open ? (rank > 0 ? ink : TypeKit.Ivory) : TypeKit.Faint;
                string pts = _condition.MaxRank == 1 ? $"{_condition.PointsAt(1)} BLIGHT" : $"{_condition.MaxPoints} BLIGHT IN {_condition.MaxRank} RANKS";
                _points.text = open ? (rank > 0 ? $"RANK {Lexicon.Roman(rank)} OF {Lexicon.Roman(_condition.MaxRank)}  ·  {pact.Blight - pact.With(Id, 0).Blight} BLIGHT" : pts) : pts;
                _points.color = rank > 0 ? ink : TypeKit.Parchment;
                if (!open)
                {
                    _rule.text = "Fell " + PactArt.BossName(_condition.UnlockedBy) + " to unlock it.";
                    _next.text = string.Empty;
                }
                else if (rank > 0)
                {
                    _rule.text = _condition.RuleAt(rank);
                    _next.text = rank < _condition.MaxRank ? "Next: " + _condition.RuleAt(rank + 1) : "Sworn to the full.";
                }
                else
                {
                    _rule.text = _condition.RuleAt(1);
                    _next.text = _condition.Flavor;
                }

                for (int i = 0; i < _pips.Count; i++) _pips[i].color = i < rank ? ink : UiColors.Faint.WithAlpha(0.4f);
                Minus.SetLocked(rank > 0 ? null : "Not sworn.");
                PlusButton.SetLocked(open && rank < _condition.MaxRank ? null : open ? "Sworn to the full." : "Locked.");
            }
        }
    }
}
