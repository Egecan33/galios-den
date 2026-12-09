using System.Collections.Generic;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Den Curses: harder dens for more gold. Each curse is a row with its
    /// rule, its gold bonus and a switch; the total sits on top. They apply
    /// to Bloodline runs only.
    /// </summary>
    public sealed class CursesPage : HallPage
    {
        private RectTransform _content;
        private TextMeshProUGUI _total;
        private TextMeshProUGUI _note;
        private readonly List<EntryRow> _rows = new List<EntryRow>();
        private readonly List<SwitchView> _switches = new List<SwitchView>();
        private readonly List<CurseId> _ids = new List<CurseId>();
        private bool _syncing;

        protected override void Build()
        {
            _total = Ui.Type.Text(Root, "Total", "", TextStyle.Subheading, new Vector2(0.5f, 1f), new Vector2(0, -26), new Vector2(900, 54));
            _total.fontSize = 40;
            _note = Ui.Type.Text(Root, "Note", "Curses apply to Bloodline runs. More danger, more gold.", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -76), new Vector2(900, 34));
            _note.fontSize = 25;
            _note.color = TypeKit.Parchment;
            UiKit.Scroll(Root, "Curses", new Vector4(0, 0, 0, 110), out _content);

            float y = 4f;
            foreach (var curse in CurseCatalog.All)
            {
                var row = EntryRow.Create(Ui, _content, y, CodexShelves.CurseIcon(curse.Id), Palette.Hex(0x3A1A1E), UiColors.Danger, curse.Name,
                    "+" + curse.GoldBonusPercent + "% GOLD", curse.EffectText, 150f);
                var id = curse.Id;
                var toggle = SwitchView.Create(row.Rect, "Switch", new Vector2(1, 0.5f), new Vector2(-84, 0), on => Toggle(id, on));
                row.Kicker.rectTransform.anchoredPosition = new Vector2(-28 - 150, -30);
                _rows.Add(row);
                _switches.Add(toggle);
                _ids.Add(id);
                y += row.Height + 10f;
            }

            _content.sizeDelta = new Vector2(0, y + 16f);
        }

        private void Toggle(CurseId id, bool on)
        {
            if (_syncing || Family == null) return;
            if (!Family.SetCurse(id, on))
            {
                Ui.Deny("Not now");
                Refresh();
                return;
            }

            Ui.Play(UiCue.Toggle);
            int index = _ids.IndexOf(id);
            if (index >= 0)
            {
                _rows[index].Medallion.SetGlow(UiColors.Danger, on ? 0.35f : 0f);
                Motion.Punch(_rows[index].Rect, 0.03f, 0.2f);
            }

            Hall.Refresh();
            Motion.Punch(_total.rectTransform, 0.12f, 0.22f);
        }

        public override void Refresh()
        {
            if (Family == null) return;
            var curses = Family.Curses;
            int bonus = curses.TotalGoldBonusPercent;
            _total.text = curses.Active.Count == 0 ? "No curses on the den" : $"{curses.Active.Count} {(curses.Active.Count == 1 ? "curse" : "curses")}  ·  {Lexicon.Signed(bonus)} gold";
            if (bonus > 0) Ui.Type.Tinted(_total, UiColors.Danger, glow: false);
            else Ui.Type.Solid(_total, TypeKit.Ivory);

            _syncing = true;
            for (int i = 0; i < _ids.Count; i++)
            {
                bool on = curses.IsActive(_ids[i]);
                if (_switches[i].On != on) _switches[i].Set(on, true);
                _rows[i].Medallion.SetGlow(UiColors.Danger, on ? 0.35f : 0f);
            }

            _syncing = false;
        }

        public override void Shown()
        {
            int n = Mathf.Min(_rows.Count, 9);
            for (int i = 0; i < n; i++) _rows[i].Enter(0.03f + i * 0.035f);
            if (Family != null && Family.Curses.Unlocked) TeachOnce(DiscoveryLesson.Curses, _rows.Count > 0 ? _rows[0].transform as RectTransform : null);
        }
    }
}
