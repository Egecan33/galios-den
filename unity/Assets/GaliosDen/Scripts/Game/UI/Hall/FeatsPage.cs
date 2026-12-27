using System.Collections.Generic;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>The 24 feats: earned ones lit in gold with their reward, the rest waiting with what to do.</summary>
    public sealed class FeatsPage : HallPage
    {
        private RectTransform _content;
        private TextMeshProUGUI _count;
        private Image _bar;
        private readonly List<EntryRow> _rows = new List<EntryRow>();
        private int _earned = -1;

        protected override void Build()
        {
            _count = Ui.Type.Text(Root, "Count", "", TextStyle.BodyStrong, new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(900, 44));
            _count.fontSize = 34;
            var track = Ui.Chrome.Sprite(Root, "Track", UiArt.Pill, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(760, 18), new Color(1, 1, 1, 0.12f), true);
            track.pixelsPerUnitMultiplier = 4f;
            _bar = Ui.Chrome.Sprite(track.rectTransform, "Bar", UiArt.Pill, new Vector2(0, 0.5f), Vector2.zero, new Vector2(760, 18), UiColors.Gold, true);
            _bar.rectTransform.pivot = new Vector2(0, 0.5f);
            _bar.pixelsPerUnitMultiplier = 4f;
            ManorPage.SoftEdges(UiKit.Scroll(Root, "Feats", new Vector4(0, 0, 0, 92), out _content));
        }

        public override void Refresh()
        {
            if (Family == null) return;
            var book = Family.Feats;
            int earned = book.Earned.Count;
            int total = FeatCatalog.All.Count;
            _count.text = $"{earned} of {total} feats earned";
            _bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(16f, 760f * earned / Mathf.Max(1, total)), 18f);
            if (earned == _earned) return;
            _earned = earned;

            foreach (var row in _rows) Destroy(row.gameObject);
            _rows.Clear();
            float y = ManorPage.FadeEdge;
            // Earned first, then the rest in catalog order.
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var feat in FeatCatalog.All)
                {
                    bool has = book.Has(feat.Id);
                    if (has != (pass == 0)) continue;
                    var row = EntryRow.Create(Ui, _content, y, has ? CodexShelves.FeatIcon(feat.Id) : IconId.Lock, has ? Palette.Hex(0x4A3A22) : Palette.Hex(0x1A1422),
                        has ? UiColors.Gold : TypeKit.Faint, feat.Name, (has ? "EARNED  ·  " : "") + "+" + feat.RewardGold + " GOLD", feat.Description);
                    row.Title.color = has ? TypeKit.Ivory : TypeKit.Parchment;
                    row.Kicker.color = has ? UiColors.Gold : TypeKit.Parchment;
                    // Earned: a bright gold line round the row. Waiting: the line barely shows.
                    CursesPage.Frame(row, UiColors.Gold.WithAlpha(has ? 0.85f : 0.2f));
                    if (has) row.Medallion.SetGlow(UiColors.Gold, 0.2f);
                    _rows.Add(row);
                    y += row.Height + UiSpace.Gap * 0.75f;
                }
            }

            _content.sizeDelta = new Vector2(0, y + ManorPage.FadeEdge);
        }

        public override void Shown()
        {
            _content.anchoredPosition = Vector2.zero;
            int n = Mathf.Min(_rows.Count, 9);
            for (int i = 0; i < n; i++) _rows[i].Enter(0.03f + i * 0.03f);
            float width = _bar.rectTransform.sizeDelta.x;
            Motion.Width(_bar.rectTransform, 16f, width, 0.6f, Ease.OutCubic, 0.1f);
            TeachOnce(DiscoveryLesson.Feats, _bar.rectTransform);
        }
    }
}
