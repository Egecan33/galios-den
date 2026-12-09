using System.Collections.Generic;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Manor page's last section: the family's legacy (unity/DESIGN.md, "The family's legacy").
    /// A heading with the points to spend, then a carved row per boon with its steps, what it does,
    /// what it gives every heir now, and one button with the price in legacy.
    /// </summary>
    public sealed partial class ManorPage
    {
        private const float LegacyHeadHeight = 150f;

        private readonly List<LegacyRow> _legacy = new List<LegacyRow>();
        private TextMeshProUGUI _legacyPoints;
        private RectTransform _legacyHead;

        /// <summary>The legacy heading, for the lesson's light.</summary>
        internal RectTransform LegacyHead => _legacyHead;

        /// <summary>The boon rows, top to bottom (layout tests read them).</summary>
        internal IReadOnlyList<LegacyRow> LegacyRows => _legacy;

        private float BuildLegacy(float y)
        {
            _legacyHead = UiKit.Rect(_content, "Legacy", new Vector2(0.5f, 1f), new Vector2(0, -y), new Vector2(0, LegacyHeadHeight));
            _legacyHead.anchorMin = new Vector2(0, 1);
            _legacyHead.anchorMax = new Vector2(1, 1);
            _legacyHead.pivot = new Vector2(0.5f, 1f);
            _legacyHead.sizeDelta = new Vector2(0, LegacyHeadHeight);
            var left = new Vector2(0, 1);
            Ui.Chrome.Medallion(_legacyHead, "Icon", left, new Vector2(82, -76), 96, IconId.Legacy, Palette.Hex(0x2C2337), UiColors.Gold);
            var title = Ui.Type.Text(_legacyHead, "Title", "The Legacy", TextStyle.Subheading, left, new Vector2(150, -30), new Vector2(560, 50), TextAlignmentOptions.Left);
            title.rectTransform.pivot = new Vector2(0, 1);
            title.fontSize = 40;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Type.Gold(title, glow: false);
            _legacyPoints = Ui.Type.Text(_legacyHead, "Points", "", TextStyle.Caption, left, new Vector2(150, -84), new Vector2(760, 56), TextAlignmentOptions.TopLeft);
            _legacyPoints.rectTransform.pivot = new Vector2(0, 1);
            _legacyPoints.fontSize = 25;
            _legacyPoints.color = TypeKit.Parchment;
            y += LegacyHeadHeight + Gap;

            foreach (var info in LegacyCatalog.All)
            {
                _legacy.Add(LegacyRow.Create(this, _content, info, y));
                y += RowHeight + Gap;
            }

            return y;
        }

        private void RefreshLegacy()
        {
            if (_legacyPoints != null)
            {
                _legacyPoints.text = Loc.Format("{0} legacy to spend. Deeper floors, bosses, feats and descents earn more.", ("0", Family.LegacyPoints));
            }

            foreach (var row in _legacy) row.Refresh(Family);
        }

        internal void BuyLegacy(LegacyBoonId id, LegacyRow row)
        {
            var check = Family.CheckLegacy(id);
            if (check != LegacyCheck.Ok)
            {
                row.Shake();
                Ui.Deny(check == LegacyCheck.Maxed ? "Every step is the family's" : Loc.Format("Needs {0} legacy", ("0", Family.Legacy.NextCost(id) ?? 0)));
                return;
            }

            if (!Family.TryLegacy(id)) return;
            Ui.Play(UiCue.Buy);
            Ui.Toast($"{LegacyCatalog.Get(id).Name} {Lexicon.Roman(Family.Legacy.Steps(id))}: {row.EffectNow(Family)}", UiColors.Gold);
            Hall.Refresh();
            row.Celebrate();
        }

        internal sealed class LegacyRow : MonoBehaviour
        {
            private ManorPage _page;
            private LegacyBoonInfo _info;
            private RectTransform _rt;
            private Medallion _medallion;
            private TextMeshProUGUI _now;
            private readonly List<Image> _pips = new List<Image>();
            private CarvedButton _buy;

            public RectTransform Rect => _rt;

            public CarvedButton BuyButton => _buy;

            public static LegacyRow Create(ManorPage page, RectTransform content, LegacyBoonInfo info, float y)
            {
                var ui = page.Ui;
                var rt = ui.Chrome.Panel(content, info.Name, new Vector2(0.5f, 1f), new Vector2(0, -y), new Vector2(0, RowHeight), PanelStyle.Row);
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(-8, RowHeight);
                rt.anchoredPosition = new Vector2(0, -y);
                var row = rt.gameObject.AddComponent<LegacyRow>();
                row._page = page;
                row._info = info;
                row._rt = rt;
                row.Build(ui);
                return row;
            }

            private void Build(UiContext ui)
            {
                var left = new Vector2(0, 1);
                _medallion = ui.Chrome.Medallion(_rt, "Icon", left, new Vector2(82, -96), 112, CodexLegacyShelf.BoonIcon(_info.Id), Palette.Hex(0x2C2337), UiColors.Gold);
                var name = ui.Type.Text(_rt, "Name", _info.Name, TextStyle.Subheading, left, new Vector2(160, -26), new Vector2(480, 50), TextAlignmentOptions.Left);
                name.rectTransform.pivot = new Vector2(0, 1);
                name.fontSize = 38;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                ui.Type.Gold(name, glow: false);

                for (int i = 0; i < _info.MaxSteps; i++)
                {
                    _pips.Add(ui.Chrome.Sprite(_rt, "Pip", UiArt.Diamond, left, new Vector2(170 + i * PipStep(_info.MaxSteps), -96), Vector2.one * PipSize(_info.MaxSteps), UiColors.Gold));
                }

                var summary = ui.Type.Text(_rt, "Summary", _info.Summary, TextStyle.Caption, left, new Vector2(160, -122), new Vector2(520, 60), TextAlignmentOptions.TopLeft);
                summary.rectTransform.pivot = new Vector2(0, 1);
                summary.fontSize = 25;
                summary.color = TypeKit.Parchment;
                summary.lineSpacing = -6f;

                _now = ui.Type.Text(_rt, "Now", "", TextStyle.Label, left, new Vector2(170 + _info.MaxSteps * PipStep(_info.MaxSteps) + 6, -96), new Vector2(300, 30), TextAlignmentOptions.Left);
                _now.rectTransform.pivot = new Vector2(0, 0.5f);
                _now.fontSize = 21;
                _now.color = UiColors.Heal;
                _now.textWrappingMode = TextWrappingModes.NoWrap;

                _buy = ui.Chrome.Button(_rt, "Buy", "INHERIT", new Vector2(1, 1), new Vector2(-150, -RowHeight * 0.5f), new Vector2(256, 104), ButtonKind.Secondary,
                    () => _page.BuyLegacy(_info.Id, this), IconId.Legacy);
                _buy.LockedTap += _ => _page.BuyLegacy(_info.Id, this);
            }

            public void Refresh(Progression family)
            {
                int steps = family.Legacy.Steps(_info.Id);
                for (int i = 0; i < _pips.Count; i++) _pips[i].color = i < steps ? UiColors.Gold : UiColors.Gold.WithAlpha(0.18f);
                _now.text = steps > 0 ? "NOW " + EffectNow(family).ToUpperInvariant() : string.Empty;

                var check = family.CheckLegacy(_info.Id);
                if (check == LegacyCheck.Maxed)
                {
                    _buy.SetLabel("INHERITED");
                    _buy.SetIcon(IconId.Check);
                    _buy.SetLocked("Every step is the family's");
                }
                else
                {
                    int cost = family.Legacy.NextCost(_info.Id) ?? 0;
                    _buy.SetLabel(cost.ToString());
                    _buy.SetIcon(IconId.Legacy);
                    _buy.SetLocked(check == LegacyCheck.Ok ? null : Loc.Format("Needs {0} legacy", ("0", cost)));
                }

                _medallion.SetGlow(UiColors.Gold, check == LegacyCheck.Ok ? 0.28f : 0f);
            }

            /// <summary>What the boon gives every heir at its current step, in a few words.</summary>
            public string EffectNow(Progression family)
            {
                int steps = family.Legacy.Steps(_info.Id);
                switch (_info.Id)
                {
                    case LegacyBoonId.Vigor: return $"+{steps * LegacyCatalog.VigorHpPerStep} max HP";
                    case LegacyBoonId.Edge: return $"+{steps * LegacyCatalog.EdgeAttackPerStep} attack";
                    case LegacyBoonId.ClearMind: return $"+{Mathf.RoundToInt((float)(steps * LegacyCatalog.ClearMindPerfectFocusPerStep * 100))}% Focus";
                    case LegacyBoonId.Brew: return $"+{Mathf.RoundToInt((float)(steps * LegacyCatalog.BrewHealPerStep * 100))}% potions";
                    case LegacyBoonId.SecondWind: return steps > 0 ? "once a descent" : string.Empty;
                    default: return string.Empty;
                }
            }

            public void Enter(float delay)
            {
                var group = gameObject.GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
                Motion.Fade(group, 0f, 1f, 0.2f, Ease.OutCubic, delay);
            }

            public void Shake() => Motion.Shake(_rt, 10f, 0.3f);

            public void Celebrate()
            {
                Motion.Punch(_rt, 0.04f, 0.24f);
                Motion.Scale((RectTransform)_medallion.transform, 1.35f, 1f, 0.45f, Ease.OutBack);
                int steps = _page.Family.Legacy.Steps(_info.Id);
                if (steps > 0 && steps <= _pips.Count) Motion.Scale(_pips[steps - 1].rectTransform, 2.2f, 1f, 0.4f, Ease.OutBack, 0.1f);
            }
        }
    }
}
