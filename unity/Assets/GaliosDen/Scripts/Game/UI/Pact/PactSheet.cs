using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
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
        public const float Step = 122f;
        private const float RowHeight = 280f;

        /// <summary>The row's text column: from the picture to the steppers.</summary>
        private const float TextLeft = 176f, TextWidth = 540f, TextMid = TextLeft + TextWidth * 0.5f;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _panel;
        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _title, _total, _pays, _bounties, _rank;
        private PactVisual _sigil;
        private Image _heat;
        private RollingNumber _number;
        private CarvedButton _clear, _done;
        private Progression _family;
        private GameModeId _mode = GameModeId.Bloodline;
        private readonly List<Row> _rows = new List<Row>();

        /// <summary>The sheet changed the sworn pact (the Hall repaints its control).</summary>
        public event Action Changed;

        public event Action Closed;

        public bool Open => SheetMotion.Up(_root);

        public IReadOnlyList<Row> Rows => _rows;

        public CarvedButton ClearButton => _clear;

        public CarvedButton DoneButton => _done;

        public string TotalText => _total.text;

        /// <summary>How hot the great seal burns: 0 at no Blight, 1 at 20 and up.</summary>
        public float Burn => _sigil.Burn;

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
            _ui.Chrome.Scrim(_root, "Scrim", 0.975f);
            _panel = UiKit.Stretch(_root, "Panel");
            // The heat of what is sworn, coming up behind the list: nothing at Blight 0.
            _heat = _ui.Chrome.Sprite(_panel, "Heat", UiArt.Glow, new Vector2(0.5f, 1f), new Vector2(0, -180f), new Vector2(1900, 1100), Color.clear);

            var top = new Vector2(0.5f, 1f);
            _title = _ui.Type.Text(_panel, "Title", "PACT OF DAMNATION", TextStyle.Subheading, top, new Vector2(0, -78), new Vector2(980, 64));
            _ui.Type.Gold(_title, glow: false);
            _title.characterSpacing = 6f;
            _sigil = PactVisual.Create(_ui, _panel, top, new Vector2(-336, -200), PactVisual.Extra.Sigil, 168f);
            _total = _ui.Type.Text(_panel, "Total", "BLIGHT 0", TextStyle.Heading, top, new Vector2(150, -166), new Vector2(740, 70), TextAlignmentOptions.Left);
            _total.textWrappingMode = TextWrappingModes.NoWrap;
            _number = RollingNumber.On(_total, "BLIGHT {0}");
            _pays = _ui.Type.Text(_panel, "Pays", "", TextStyle.Caption, top, new Vector2(150, -224), new Vector2(740, 42), TextAlignmentOptions.Left);
            _pays.color = TypeKit.Parchment;
            _pays.textWrappingMode = TextWrappingModes.NoWrap;
            _pays.enableAutoSizing = true; // three-digit bonuses in a long language give up a little size, not their end
            _pays.fontSizeMin = 26f;
            _pays.fontSizeMax = _pays.fontSize;
            _rank = _ui.Type.Text(_panel, "Rank", "", TextStyle.Caption, top, new Vector2(150, -266), new Vector2(740, 42), TextAlignmentOptions.Left);
            _rank.color = UiColors.Gold;
            _rank.textWrappingMode = TextWrappingModes.NoWrap;
            _bounties = _ui.Type.Text(_panel, "Bounties", "", TextStyle.Caption, top, new Vector2(0, -344), new Vector2(980, 84));
            _bounties.color = TypeKit.Ivory;
            _ui.Chrome.Divider(_panel, top, new Vector2(0, -398), 860f, 0.5f);

            // The list fills the middle; the buttons sit in the thumb's reach at the foot.
            _scroll = UiKit.Scroll(_panel, "Conditions", new Vector4(0, 196, 0, 412), out _content);

            var bottom = new Vector2(0.5f, 0f);
            _clear = _ui.Chrome.Button(_panel, "Clear", "CLEAR ALL", bottom, new Vector2(-250, 98), new Vector2(440, 120), ButtonKind.Secondary, ClearAll, IconId.Close);
            _clear.LockedTap += _ui.Deny;
            _done = _ui.Chrome.Button(_panel, "Done", "DONE", bottom, new Vector2(250, 98), new Vector2(440, 120), ButtonKind.Primary, Close, IconId.Check);
        }

        /// <summary>Opens the sheet for a descent in <paramref name="mode"/>: the Blight and what it pays are that mode's.</summary>
        public void Show(Progression family, GameModeId mode = GameModeId.Bloodline)
        {
            _family = family;
            _mode = ModeCatalog.RulesFor(mode).PactApplies ? mode : GameModeId.Bloodline;
            if (family == null) return;
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            BuildRows();
            Refresh(false);
            _content.anchoredPosition = Vector2.zero;
            SheetMotion.Arrive(_root, _group, _panel);
            MagicText.On(_title).SpellIn(0.03f, !Motion.Reduced);
            int n = Mathf.Min(_rows.Count, 8);
            for (int i = 0; i < n; i++) Motion.PopIn(_rows[i].Rect, _rows[i].Group, 0.05f + i * 0.03f);
        }

        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Tab);
            SheetMotion.Leave(_root, _group, _panel);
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
                // The secret boss seals nothing, and its name is not given away here.
                var chapter = PactCatalog.UnlockedBy(boss);
                if (chapter.Count == 0) continue;
                bool open = _family.IsPactUnlocked(chapter[0].Id);
                var header = _ui.Type.Text(_content, "Chapter", (open ? "SWORN BEFORE " : "SEALED UNTIL ") + PactArt.BossName(boss).ToUpperInvariant() + " FALLS",
                    TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(0, -y - 26f), new Vector2(980, 44));
                header.color = PactArt.BossInk(boss).WithAlpha(open ? 1f : 0.7f);
                header.fontSize = 30;
                y += 64f;
                foreach (var condition in chapter)
                {
                    _rows.Add(Row.Create(_ui, this, _content, y, condition));
                    y += RowHeight + 16f;
                }

                y += 16f;
            }

            _content.sizeDelta = new Vector2(0, y + 20f);
        }

        private void Refresh(bool animate)
        {
            var pact = _family.SwornPact;
            var rules = ModeCatalog.RulesFor(_mode);
            int blight = PactRules.InMode(pact, rules).Blight;
            _number.Set(blight, animate);
            _total.color = PactArt.BlightColor(blight);
            float burn = Mathf.Clamp01(blight / 20f);
            _sigil.Press(_ui, blight > 0 ? PactArt.BlightColor(blight) : PactArt.Blight, blight > 0 ? 0.25f + 0.75f * burn : 0f);
            _heat.color = Color.Lerp(PactArt.BlightColor(blight), new Color(1f, 0.4f, 0.15f), 0.5f).WithAlpha(blight > 0 ? 0.08f + 0.2f * burn : 0f);
            int gold = Mathf.RoundToInt((float)PactRules.GoldBonus(blight) * 100f);
            int loot = Mathf.RoundToInt((float)PactRules.LootShift(blight) * 100f);
            string score = System.FormattableString.Invariant($"score ×{PactRules.ScoreMultiplier(blight):0.0}");
            _pays.text = blight <= 0 ? $"Swear conditions to raise the Blight (up to {MaxBlight(rules)} now)"
                // Only what this mode pays: the Gauntlet banks no gold, and gear drops in the den alone.
                : rules.GearDrops ? $"+{gold}% gold  ·  loot {loot}% rarer  ·  {score}"
                : rules.PaysWallet ? $"+{gold}% gold  ·  {score}"
                : score;
            var title = _family.Pact.Title;
            _rank.text = title != null
                ? $"{title.ToUpperInvariant()}  ·  HIGHEST BLIGHT {_family.Pact.HighestBlight}  ·  {_family.Pact.MilestoneIds.Count} TROPHIES"
                : _family.Pact.HighestBlight > 0 ? $"HIGHEST BLIGHT {_family.Pact.HighestBlight}" : "Kept for the next descent";
            var open = new List<PactBounty>();
            foreach (var bounty in _family.Pact.OpenBounties(blight))
            {
                // The secret boss's bounty is a surprise until the family has met him.
                if (!BossCatalog.IsSecret(bounty.Boss) || _family.Codex.HasMet(BossCatalog.Get(bounty.Boss).EnemyId)) open.Add(bounty);
            }

            int threshold = PactRules.ThresholdFor(blight);
            if (!PactRules.PaysBounties(_mode))
            {
                _bounties.text = "Fell a boss in a Bloodline run at Blight 2, 4, 6 and on: it pays gold and shards once for each threshold.";
            }
            else if (blight <= 1 || threshold == 0)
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
            foreach (var row in _rows) row.Refresh(_family, pact, PactRules.Acts(row.Id, rules));
        }

        /// <summary>The most Blight the family's open conditions reach in a mode.</summary>
        private int MaxBlight(ModeRules rules)
        {
            int total = 0;
            foreach (var condition in PactCatalog.All)
            {
                if (_family.IsPactUnlocked(condition.Id) && PactRules.Acts(condition.Id, rules)) total += condition.MaxPoints;
            }

            return total;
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

            /// <summary>How hot the condition's seal burns, 0 (cold) to 1 (sworn to the full).</summary>
            public float Burn => _visual.Burn;

            public static Row Create(UiContext ui, PactSheet sheet, RectTransform parent, float y, PactCondition condition)
            {
                var rt = ui.Chrome.Panel(parent, condition.Name, new Vector2(0.5f, 1f), new Vector2(0, -y - RowHeight * 0.5f), new Vector2(1000, RowHeight), PanelStyle.Row);
                var row = rt.gameObject.AddComponent<Row>();
                row._sheet = sheet;
                row._condition = condition;
                row.Rect = rt;
                row.Group = rt.gameObject.AddComponent<CanvasGroup>();
                var left = new Vector2(0, 0.5f);
                row._visual = PactVisual.Create(ui, rt, left, new Vector2(94, 0), condition.Id, 132f);
                row._lock = ui.Chrome.Icon(rt, "Lock", IconId.Lock, left, new Vector2(92, 0), 72, TypeKit.Faint);
                var top = new Vector2(0, 1);
                row._name = ui.Type.Text(rt, "Name", condition.Name, TextStyle.BodyStrong, top, new Vector2(TextMid, -42), new Vector2(TextWidth, 48), TextAlignmentOptions.Left);
                row._name.textWrappingMode = TextWrappingModes.NoWrap;
                row._points = ui.Type.Text(rt, "Points", "", TextStyle.Label, top, new Vector2(TextMid, -84), new Vector2(TextWidth, 36), TextAlignmentOptions.Left);
                row._points.textWrappingMode = TextWrappingModes.NoWrap;
                row._rule = ui.Type.Text(rt, "Rule", "", TextStyle.Caption, top, new Vector2(TextMid, -146), new Vector2(TextWidth, 80), TextAlignmentOptions.TopLeft);
                row._rule.color = TypeKit.Ivory;
                row._next = ui.Type.Text(rt, "Next", "", TextStyle.Caption, top, new Vector2(TextMid, -228), new Vector2(TextWidth, 80), TextAlignmentOptions.TopLeft);
                row._next.color = TypeKit.Faint;
                row._next.overflowMode = TextOverflowModes.Ellipsis;
                var right = new Vector2(1, 0.5f);
                row.Minus = ui.Chrome.Button(rt, "Minus", "-", right, new Vector2(-206, 18), new Vector2(Step, Step), ButtonKind.Secondary, () => sheet.Nudge(condition.Id, -1));
                row.PlusButton = ui.Chrome.Button(rt, "Plus", null, right, new Vector2(-76, 18), new Vector2(Step, Step), ButtonKind.Secondary, () => sheet.Nudge(condition.Id, +1), IconId.Plus);
                row.Minus.LockedTap += ui.Deny;
                row.PlusButton.LockedTap += reason =>
                {
                    if (!sheet._family.IsPactUnlocked(condition.Id)) sheet.Nudge(condition.Id, +1);
                    else ui.Deny(reason);
                };
                for (int i = 0; i < condition.MaxRank; i++)
                {
                    var pip = ui.Chrome.Sprite(rt, "Pip", UiArt.Diamond, right, new Vector2(-141 + (i - (condition.MaxRank - 1) * 0.5f) * 36f, -76), new Vector2(24, 24), Color.white);
                    pip.raycastTarget = false;
                    row._pips.Add(pip);
                }

                return row;
            }

            /// <summary>Redraws the row; <paramref name="acts"/> is false for a condition the chosen mode has no use for.</summary>
            public void Refresh(Progression family, Pact pact, bool acts = true)
            {
                bool open = family.IsPactUnlocked(Id);
                int rank = pact.Rank(Id);
                var ink = PactArt.Ink(Id);
                _visual.gameObject.SetActive(open);
                _lock.enabled = !open;
                Group.alpha = open && acts ? 1f : 0.7f;
                _visual.Press(_sheet._ui, ink, rank > 0 ? 0.3f + 0.7f * rank / _condition.MaxRank : 0f);
                _name.text = open ? _condition.Name : "Sealed condition";
                _name.color = open ? (rank > 0 ? ink : TypeKit.Ivory) : TypeKit.Faint;
                string pts = _condition.MaxRank == 1 ? $"{_condition.PointsAt(1)} BLIGHT" : $"{_condition.MaxPoints} BLIGHT IN {_condition.MaxRank} RANKS";
                _points.text = open ? (rank > 0 ? $"RANK {Lexicon.Roman(rank)} OF {Lexicon.Roman(_condition.MaxRank)}  ·  {pact.Blight - pact.With(Id, 0).Blight} BLIGHT" : pts) : pts;
                if (open && !acts) _points.text = "NO EFFECT IN THIS MODE";
                _points.color = rank > 0 && acts ? ink : TypeKit.Parchment;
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
