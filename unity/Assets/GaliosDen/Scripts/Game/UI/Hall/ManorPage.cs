using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Manor: eight buildings as carved rows. Each shows its level pips,
    /// what it does in one line, what it gives the family right now, and one
    /// button with the price. The Barracks row holds the five classes.
    /// </summary>
    public sealed partial class ManorPage : HallPage
    {
        private const float RowHeight = 238f;
        private const float BarracksHeight = 396f;
        private const float Gap = UiSpace.Gap;

        /// <summary>A row's words start here and leave the right-hand column to the steps and the price.</summary>
        private const float TextX = 160f;
        private const float TextWidth = 520f;

        /// <summary>The right-hand column: the steps on top, the price button under them, both on one centre line.</summary>
        private const float SideX = -154f;
        private const float SideWidth = 260f;
        private const float StepsY = -44f;
        private const float PriceY = -142f;
        private const float PriceHeight = 116f;

        private RectTransform _content;
        private ScrollRect _scroll;
        private readonly List<BuildingRow> _rows = new List<BuildingRow>();
        private readonly List<ClassSlot> _classes = new List<ClassSlot>();

        protected override void Build()
        {
            _scroll = UiKit.Scroll(Root, "Buildings", Vector4.zero, out _content);
            SoftEdges(_scroll);
            float y = FadeEdge;
            foreach (var info in ManorCatalog.All)
            {
                float height = info.Id == BuildingId.Barracks ? BarracksHeight : RowHeight;
                var row = BuildingRow.Create(this, _content, info, y, height);
                _rows.Add(row);
                if (info.Id == BuildingId.Barracks) BuildClasses(row.Rect);
                y += height + Gap;
            }

            y = BuildLegacy(y);
            _content.sizeDelta = new Vector2(0, y + FadeEdge);
        }

        /// <summary>The band at a list's upper and lower edge where its rows fade out instead of being cut.</summary>
        internal const float FadeEdge = 22f;

        internal static void SoftEdges(ScrollRect scroll) => scroll.viewport.GetComponent<RectMask2D>().softness = new Vector2Int(0, (int)FadeEdge);

        /// <summary>The steps of a row, centred over its price: gold when built, an empty socket when not.</summary>
        private static void BuildSteps(UiContext ui, RectTransform row, int count, List<Image> pips)
        {
            float step = PipStep(count);
            for (int i = 0; i < count; i++)
            {
                pips.Add(ui.Chrome.Sprite(row, "Pip", UiArt.Diamond, new Vector2(1, 1), new Vector2(SideX + (i - (count - 1) * 0.5f) * step, StepsY), Vector2.one * PipSize(count), UiColors.Gold));
            }
        }

        private static void PaintSteps(List<Image> pips, int filled)
        {
            for (int i = 0; i < pips.Count; i++) pips[i].color = i < filled ? UiColors.Gold : UiColors.Gold.WithAlpha(0.2f);
        }

        /// <summary>What a row does (two lines) and, under it, what it gives now.</summary>
        private static void BuildWords(UiContext ui, RectTransform row, string summary, float top, float width, out TextMeshProUGUI words, out TextMeshProUGUI now)
        {
            var left = new Vector2(0, 1);
            words = ui.Type.Text(row, "Summary", summary, TextStyle.Caption, left, new Vector2(TextX, top), new Vector2(width, width > TextWidth ? 76 : 106), TextAlignmentOptions.TopLeft); // three lines beside a price, two across the row
            words.rectTransform.pivot = new Vector2(0, 1);
            words.lineSpacing = -8f;
            now = ui.Type.Text(row, "Now", "", TextStyle.Label, left, new Vector2(TextX, -RowHeight + 32f), new Vector2(width, 40), TextAlignmentOptions.Left);
            now.rectTransform.pivot = new Vector2(0, 0.5f);
            now.fontSize = UiSpace.MinText;
            now.characterSpacing = 1f;
            now.color = UiColors.Heal;
            now.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void BuildClasses(RectTransform row)
        {
            var classes = HeroClassCatalog.All;
            float step = 188f;
            float start = -(classes.Count - 1) * step * 0.5f;
            for (int i = 0; i < classes.Count; i++)
            {
                _classes.Add(ClassSlot.Create(this, row, classes[i], new Vector2(start + i * step, 112f)));
            }
        }

        public override void Refresh()
        {
            if (Family == null) return;
            foreach (var row in _rows) row.Refresh(Family);
            foreach (var slot in _classes) slot.Refresh(Family);
            RefreshLegacy();
        }

        /// <summary>Pips of a row: 30 apart up to five, closer and smaller past that, so they keep to the price's width.</summary>
        internal static float PipStep(int count) => count > 5 ? 25f : 34f;

        internal static float PipSize(int count) => count > 5 ? 21f : 26f;

        public override void Shown()
        {
            _content.anchoredPosition = Vector2.zero;
            for (int i = 0; i < _rows.Count; i++) _rows[i].Enter(0.03f + i * 0.04f);
            for (int i = 0; i < _legacy.Count; i++) _legacy[i].Enter(0.03f + (_rows.Count + i) * 0.04f);
            if (Family != null && Family.HasLearned(LessonCatalog.For(DiscoveryLesson.Manor)) && Family.LegacyPoints > 0) TeachOnce(DiscoveryLesson.Legacy, _legacyHead);
            TeachOnce(DiscoveryLesson.Manor, _rows.Count > 0 ? _rows[0].transform as RectTransform : null);
        }

        internal void Buy(BuildingId id, BuildingRow row)
        {
            var check = Family.CheckBuild(id);
            if (check != BuildCheck.Ok)
            {
                row.Shake();
                Ui.Deny(Lexicon.BuildReason(check, Family.Manor.NextCost(id), Family.Manor, id));
                return;
            }

            int level = Family.Manor.Level(id) + 1;
            if (!Family.TryBuild(id)) return;
            Ui.Play(UiCue.Buy);
            Ui.Toast($"{ManorCatalog.Get(id).Name} {Lexicon.Roman(level)}: {row.EffectNow(Family)}", UiColors.Gold);
            Hall.PunchWallet();
            Hall.Refresh();
            row.Celebrate();
        }

        internal void Unlock(HeroClassId id, ClassSlot slot)
        {
            var info = HeroClassCatalog.Get(id);
            var check = Family.CheckUnlock(id);
            if (check == BuildCheck.AlreadyUnlocked || Family.Manor.IsUnlocked(id))
            {
                Ui.Play(UiCue.Click);
                Ui.Toast($"{info.Name}: {info.PassiveText}");
                return;
            }

            if (check != BuildCheck.Ok)
            {
                slot.Shake();
                Ui.Deny(check == BuildCheck.NeedsGold ? $"{info.Name} needs {info.UnlockCost} gold" : "Not yet");
                return;
            }

            if (!Family.TryUnlock(id, out var cousin)) return;
            Ui.Play(UiCue.Unlock);
            Ui.Toast(cousin != null ? $"{info.Name} cousin {cousin.Name} comes home" : $"The {info.Name} joins the family's children", UiColors.Gold);
            Hall.PunchWallet();
            Hall.Refresh();
            slot.Celebrate();
        }

        // ---------- Rows ----------

        internal sealed class BuildingRow : MonoBehaviour
        {
            private ManorPage _page;
            private BuildingInfo _info;
            private RectTransform _rt;
            private CanvasGroup _group;
            private Medallion _medallion;
            private TextMeshProUGUI _name;
            private TextMeshProUGUI _summary;
            private TextMeshProUGUI _now;
            private readonly List<Image> _pips = new List<Image>();
            private CarvedButton _buy;
            private float _y;

            public RectTransform Rect => _rt;

            public static BuildingRow Create(ManorPage page, RectTransform content, BuildingInfo info, float y, float height)
            {
                var ui = page.Ui;
                var rt = ui.Chrome.Panel(content, info.Name, new Vector2(0.5f, 1f), new Vector2(0, -y), new Vector2(0, height), PanelStyle.Row);
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(-8, height);
                rt.anchoredPosition = new Vector2(0, -y);
                var row = rt.gameObject.AddComponent<BuildingRow>();
                row._page = page;
                row._info = info;
                row._rt = rt;
                row._y = y;
                row.Build(ui);
                return row;
            }

            private void Build(UiContext ui)
            {
                _group = gameObject.AddComponent<CanvasGroup>();
                var left = new Vector2(0, 1);
                _medallion = ui.Chrome.Medallion(_rt, "Icon", left, new Vector2(82, -96), 112, Lexicon.BuildingIcon(_info.Id), Palette.Hex(0x2C2337), UiColors.Gold);
                _name = ui.Type.Text(_rt, "Name", _info.Name, TextStyle.Subheading, left, new Vector2(TextX, -22), new Vector2(_info.Id == BuildingId.Barracks ? 780 : TextWidth, 50), TextAlignmentOptions.Left);
                _name.rectTransform.pivot = new Vector2(0, 1);
                _name.fontSize = 40;
                _name.textWrappingMode = TextWrappingModes.NoWrap;
                ui.Type.Gold(_name, glow: false);

                bool barracks = _info.Id == BuildingId.Barracks;
                if (!barracks) BuildSteps(ui, _rt, _info.MaxLevel, _pips);
                BuildWords(ui, _rt, _info.Summary, -76f, barracks ? 780f : TextWidth, out _summary, out _now);
                _now.gameObject.SetActive(!barracks);

                if (!barracks)
                {
                    _buy = ui.Chrome.Button(_rt, "Buy", "BUILD", new Vector2(1, 1), new Vector2(SideX, PriceY), new Vector2(SideWidth, PriceHeight), ButtonKind.Secondary,
                        () => _page.Buy(_info.Id, this), IconId.Coin);
                    _buy.LockedTap += _ => _page.Buy(_info.Id, this);
                }
            }

            public void Refresh(Progression family)
            {
                if (_info.Id == BuildingId.Barracks)
                {
                    int unlocked = family.Manor.UnlockedClasses.Count;
                    _name.text = $"Barracks  <size=76%><color=#{UiColors.HexOf(TypeKit.Parchment)}>{unlocked} of {HeroClassCatalog.All.Count} classes</color></size>";
                    return;
                }

                var manor = family.Manor;
                int level = manor.Level(_info.Id);
                PaintSteps(_pips, level);
                _now.text = level > 0 ? "NOW " + EffectNow(family).ToUpperInvariant() : string.Empty;

                var check = family.CheckBuild(_info.Id);
                var cost = manor.NextCost(_info.Id);
                if (check == BuildCheck.Maxed)
                {
                    _buy.SetLabel("BUILT");
                    _buy.SetIcon(IconId.Check);
                    _buy.SetLocked("Fully built");
                }
                else
                {
                    _buy.SetLabel(cost.HasValue ? cost.Value.ToString() : "-");
                    _buy.SetIcon(check == BuildCheck.NeedsBoss ? IconId.Lock : IconId.Coin);
                    _buy.SetLocked(check == BuildCheck.Ok ? null : Lexicon.BuildReason(check, cost, manor, _info.Id));
                }

                // A finished building wears a gold face; one the purse can raise now glows.
                bool built = check == BuildCheck.Maxed;
                _medallion.Set(Lexicon.BuildingIcon(_info.Id), built ? UiColors.Picked : Palette.Hex(0x2C2337), UiColors.Gold);
                _medallion.SetGlow(UiColors.Gold, check == BuildCheck.Ok ? 0.34f : built ? 0.16f : 0f);
            }

            /// <summary>What the building gives the family at its current level, in a few words.</summary>
            public string EffectNow(Progression family)
            {
                var manor = family.Manor;
                switch (_info.Id)
                {
                    case BuildingId.Forge: return $"+{manor.AttackBonus} attack";
                    case BuildingId.Infirmary: return $"+{manor.BonusMaxHp} max HP";
                    case BuildingId.Apothecary: return $"+{manor.BonusHealthPotions} potions";
                    case BuildingId.TrainingYard: return $"+{Mathf.RoundToInt((float)(manor.WindowScale - 1) * 100)}% timing";
                    case BuildingId.Nursery:
                        return manor.RerollsPerGeneration > 0 ? $"{manor.ChildrenPerGeneration} children, 1 reroll" : $"{manor.ChildrenPerGeneration} children";
                    case BuildingId.FamilyVault: return $"keeps {manor.VaultKeepPercent}% on a fall";
                    case BuildingId.MapRoom:
                    {
                        var floors = manor.StartFloors;
                        return floors.Count > 0 ? $"start at floor {floors[floors.Count - 1]}" : "start at floor 1";
                    }
                    default: return string.Empty;
                }
            }

            public void Enter(float delay)
            {
                Motion.Fade(_group, 0f, 1f, 0.2f, Ease.OutCubic, delay);
                Motion.Move(_rt, new Vector2(0, -_y - 30), new Vector2(0, -_y), 0.32f, Ease.OutBackSoft, delay);
            }

            public void Shake() => Motion.Shake(_rt, 10f, 0.3f);

            public void Celebrate()
            {
                Motion.Punch(_rt, 0.04f, 0.24f);
                Motion.Scale((RectTransform)_medallion.transform, 1.35f, 1f, 0.45f, Ease.OutBack);
                int level = _page.Family.Manor.Level(_info.Id);
                if (level > 0 && level <= _pips.Count) Motion.Scale(_pips[level - 1].rectTransform, 2.2f, 1f, 0.4f, Ease.OutBack, 0.1f);
            }
        }

        internal sealed class ClassSlot : MonoBehaviour
        {
            private ManorPage _page;
            private HeroClassInfo _info;
            private RectTransform _rt;
            private Medallion _medallion;
            private TextMeshProUGUI _name;
            private TextMeshProUGUI _cost;
            private Image _lock;

            public static ClassSlot Create(ManorPage page, RectTransform row, HeroClassInfo info, Vector2 at)
            {
                var ui = page.Ui;
                var rt = UiKit.Rect(row, info.Name, new Vector2(0.5f, 0f), at, new Vector2(184, 210));
                var slot = rt.gameObject.AddComponent<ClassSlot>();
                slot._page = page;
                slot._info = info;
                slot._rt = rt;
                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var button = rt.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hit;
                button.onClick.AddListener(() => page.Unlock(info.Id, slot));
                slot._medallion = ui.Chrome.Medallion(rt, "Icon", new Vector2(0.5f, 1f), new Vector2(0, -56), 104, Lexicon.ClassIcon(info.Id), Lexicon.ClassColor(info.Id), UiColors.Ivory);
                slot._lock = ui.Chrome.Icon(rt, "Lock", IconId.Lock, new Vector2(0.5f, 1f), new Vector2(38, -92), 34, UiColors.Ivory);
                slot._name = ui.Type.Text(rt, "Name", info.Name, TextStyle.BodyStrong, new Vector2(0.5f, 0f), new Vector2(0, 74), new Vector2(184, 40));
                slot._name.enableAutoSizing = true;
                slot._name.fontSizeMin = 28f;
                slot._name.fontSizeMax = 32f;
                slot._name.textWrappingMode = TextWrappingModes.NoWrap;
                slot._cost = ui.Type.Text(rt, "Cost", "", TextStyle.Label, new Vector2(0.5f, 0f), new Vector2(0, 34), new Vector2(214, 38));
                slot._cost.characterSpacing = 0f;
                slot._cost.enableAutoSizing = true;
                slot._cost.fontSizeMin = 28f;
                slot._cost.fontSizeMax = UiSpace.MinText;
                slot._cost.textWrappingMode = TextWrappingModes.NoWrap;
                return slot;
            }

            public void Refresh(Progression family)
            {
                bool unlocked = family.Manor.IsUnlocked(_info.Id);
                var check = family.CheckUnlock(_info.Id);
                _lock.enabled = !unlocked;
                var color = Lexicon.ClassColor(_info.Id);
                _medallion.Set(Lexicon.ClassIcon(_info.Id), unlocked ? color : Color.Lerp(color, Color.black, 0.65f), unlocked ? UiColors.Ivory : UiColors.Ivory.WithAlpha(0.4f));
                _medallion.SetGlow(UiColors.Gold, check == BuildCheck.Ok ? 0.3f : 0f);
                _name.color = unlocked ? TypeKit.Ivory : TypeKit.Parchment;
                if (unlocked)
                {
                    _cost.text = _info.StartsUnlocked ? "STARTER" : "UNLOCKED";
                    _cost.color = UiColors.Heal;
                }
                else
                {
                    _cost.text = _info.UnlockCost + " GOLD";
                    _cost.color = check == BuildCheck.Ok ? UiColors.Gold : TypeKit.Parchment;
                }
            }

            public void Shake() => Motion.Shake(_rt, 10f, 0.3f);

            public void Celebrate()
            {
                Motion.Scale((RectTransform)_medallion.transform, 0.4f, 1f, 0.5f, Ease.OutBack);
                Motion.Punch(_rt, 0.1f, 0.25f);
            }
        }
    }
}
