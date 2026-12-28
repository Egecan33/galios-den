using System;
using System.Collections;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The sheet a tapped item opens: its lines and perk, each line set
    /// against the item worn in the same slot (green for a gain, red for a
    /// loss), and what can be done with it: wear it or take it off, level it
    /// with shards, mend it with gold, sell it or break it into shards. A
    /// button that cannot be used says why. Selling or salvaging a shiny, or a Rare or
    /// better asks first. Every number is the core's.
    /// </summary>
    public sealed class GearSheet : MonoBehaviour
    {
        private const int MaxLines = 6;
        private const float CardWidth = 980f;
        private const float CardHeight = 1500f;

        private enum Pending
        {
            None,
            Sell,
            Salvage,
        }

        private UiContext _ui;
        private Progression _family;
        private RectTransform _root;
        private RectTransform _card;
        private CanvasGroup _group;
        private GearPicture _picture;
        private Coroutine _turn;
        private const float TurnAfter = 0.6f;
        private ShinyGleam _gleam;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _power;
        private TextMeshProUGUI _durability;
        private FillBar _bar;
        private TextMeshProUGUI _compare;
        private readonly TextMeshProUGUI[] _lineText = new TextMeshProUGUI[MaxLines];
        private readonly TextMeshProUGUI[] _lineDelta = new TextMeshProUGUI[MaxLines];
        private readonly Image[] _lineArrow = new Image[MaxLines];
        private RarityPips _pips;
        private RectTransform _stamp;
        private CarvedButton _equip;
        private CarvedButton _equipAside;
        private CarvedButton _repair;
        private CarvedButton _repairFirst;
        private bool _broken;
        private RectTransform _perk;
        private TextMeshProUGUI _perkName;
        private TextMeshProUGUI _perkText;
        private TextMeshProUGUI _shards;
        private RectTransform _actions;
        private RectTransform _confirm;
        private TextMeshProUGUI _confirmText;
        private Pending _pending;

        /// <summary>The item on the sheet; null while it is closed.</summary>
        public GearItem Item { get; private set; }

        public bool Visible => _root != null && _root.gameObject.activeSelf && Item != null;

        /// <summary>True while the sheet asks before selling or salvaging.</summary>
        public bool Confirming => _confirm != null && _confirm.gameObject.activeSelf;

        /// <summary>The item's picture: its model, turning slowly while the sheet is open.</summary>
        public GearPicture Picture => _picture;

        /// <summary>The shiny mark beside the medallion: on while the sheet shows a shiny item.</summary>
        public ShinyGleam Gleam => _gleam;

        public CarvedButton EquipButton => _broken ? _equipAside : _equip;

        public CarvedButton LevelButton { get; private set; }

        public CarvedButton RepairButton => _broken ? _repairFirst : _repair;

        public CarvedButton SellButton { get; private set; }

        public CarvedButton SalvageButton { get; private set; }

        public CarvedButton ConfirmButton { get; private set; }

        public CarvedButton KeepButton { get; private set; }

        public CarvedButton CloseButton { get; private set; }

        /// <summary>How many stat lines the sheet shows now.</summary>
        public int LineCount { get; private set; }

        public string LineText(int index) => _lineText[index].text;

        /// <summary>The change beside a line ("+2", "-1.5%"), empty for the worn item.</summary>
        public string LineChange(int index) => _lineDelta[index].text;

        public Color LineChangeColor(int index) => _lineDelta[index].color;

        /// <summary>Raised when an item was sold or salvaged, with the gold or the shards it gave.</summary>
        public event Action<GearItem, int, bool> Parted;

        public static GearSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "GearSheet");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<GearSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet._group = root.gameObject.AddComponent<CanvasGroup>();
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Visible, () => sheet.Close());
            return sheet;
        }

        public void Bind(Progression family) => _family = family;

        private void Build()
        {
            var chrome = _ui.Chrome;
            var type = _ui.Type;
            var scrim = chrome.Scrim(_root, "Scrim", 0.78f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _card = chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(CardWidth, CardHeight));
            // The card swallows taps so only the scrim around it closes the sheet.
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);

            CloseButton = chrome.Button(_card, "Close", null, new Vector2(1, 1), new Vector2(-76, -76), new Vector2(100, 100), ButtonKind.Quiet, Close, IconId.Close);

            chrome.Sprite(_card, "Rim", UiArt.MedallionRim, top, new Vector2(-340, -170), new Vector2(216, 216), UiColors.Gold.WithAlpha(0.7f));
            _picture = GearPicture.Create(chrome, _card, top, new Vector2(-340, -170), 200f);
            _gleam = ShinyGleam.Create(chrome, _card, new Vector2(-340, CardHeight * 0.5f - 170), new Vector2(230, 230), new Vector2(-436, CardHeight * 0.5f - 78), 44f);

            _pips = RarityPips.Create(chrome, _card, top, new Vector2(-340, -272), 26f);

            // A broken item says so across its picture, on a dark band.
            _stamp = chrome.Sprite(_card, "BrokenPlate", UiArt.FillSmall, top, new Vector2(-340, -170), new Vector2(228, 58), new Color(0.16f, 0.03f, 0.05f, 0.95f), true).rectTransform;
            _stamp.localEulerAngles = new Vector3(0, 0, 10f);
            var broken = type.Text(_stamp, "Broken", "BROKEN", TextStyle.Label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(212, 48));
            broken.color = Color.Lerp(UiColors.Danger, Color.white, 0.4f);
            broken.textWrappingMode = TextWrappingModes.NoWrap;
            type.Fit(broken, 38f);
            _stamp.gameObject.SetActive(false);

            _name = type.Text(_card, "Name", string.Empty, TextStyle.Heading, top, new Vector2(64, -112), new Vector2(556, 120), TextAlignmentOptions.Left);
            _name.enableAutoSizing = true;
            _name.fontSizeMax = 56;
            _name.fontSizeMin = 34;
            _name.lineSpacing = -18f;
            _kicker = type.Text(_card, "Kicker", string.Empty, TextStyle.Label, top, new Vector2(96, -212), new Vector2(620, 80), TextAlignmentOptions.Left);
            _kicker.characterSpacing = 2f;
            _kicker.lineSpacing = -8f;
            type.Fit(_kicker, UiSpace.MinText);
            _power = type.Text(_card, "Power", string.Empty, TextStyle.BodyStrong, top, new Vector2(96, -282), new Vector2(620, 50), TextAlignmentOptions.Left);
            _power.textWrappingMode = TextWrappingModes.NoWrap;
            type.Fit(_power, 38f);

            _durability = type.Text(_card, "DurabilityText", string.Empty, TextStyle.Label, top, new Vector2(0, -350), new Vector2(880, 42), TextAlignmentOptions.Left);
            _durability.textWrappingMode = TextWrappingModes.NoWrap;
            _durability.characterSpacing = 1f;
            _durability.enableAutoSizing = true;
            _durability.fontSizeMin = 26f;
            _durability.fontSizeMax = UiSpace.MinText;
            _durability.color = UiColors.Parchment;
            _bar = FillBar.Create(chrome, _card, "Durability", top, new Vector2(0, -390), new Vector2(880, 24), UiColors.Heal);
            chrome.Divider(_card, top, new Vector2(0, -432), 760f, 0.6f);

            for (int i = 0; i < MaxLines; i++)
            {
                float y = -482f - i * 58f;
                _lineText[i] = type.Text(_card, "Line" + i, string.Empty, TextStyle.Body, top, new Vector2(-115, y), new Vector2(650, 52), TextAlignmentOptions.Left);
                _lineText[i].textWrappingMode = TextWrappingModes.NoWrap;
                type.Fit(_lineText[i], 36f);
                _lineDelta[i] = type.Text(_card, "Change" + i, string.Empty, TextStyle.BodyStrong, top, new Vector2(305, y), new Vector2(190, 52), TextAlignmentOptions.Right);
                _lineArrow[i] = chrome.Icon(_card, "Arrow" + i, IconId.ChevronRight, top, new Vector2(423, y), 34, Color.white);
                _lineDelta[i].textWrappingMode = TextWrappingModes.NoWrap;
                type.Fit(_lineDelta[i], 36f);
            }

            _compare = type.Text(_card, "Compare", string.Empty, TextStyle.Caption, top, new Vector2(0, -836), new Vector2(880, 44), TextAlignmentOptions.Left);
            _compare.textWrappingMode = TextWrappingModes.NoWrap;
            _compare.color = UiColors.Parchment;
            _compare.overflowMode = TextOverflowModes.Ellipsis;

            _perk = chrome.Panel(_card, "Perk", top, new Vector2(0, -952), new Vector2(900, 160), PanelStyle.Row);
            chrome.Icon(_perk, "Icon", IconId.Star, new Vector2(0, 0.5f), new Vector2(62, 0), 60, GearUi.RarityColor(GearRarity.Legendary));
            _perkName = type.Text(_perk, "Name", string.Empty, TextStyle.BodyStrong, new Vector2(0.5f, 1f), new Vector2(52, -36), new Vector2(760, 44), TextAlignmentOptions.Left);
            _perkName.fontSize = 34;
            _perkName.textWrappingMode = TextWrappingModes.NoWrap;
            _perkName.color = Color.Lerp(GearUi.RarityColor(GearRarity.Legendary), Color.white, 0.3f);
            _perkText = type.Text(_perk, "Text", string.Empty, TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(52, -104), new Vector2(760, 80), TextAlignmentOptions.Left);
            _perkText.lineSpacing = -8f;
            _perkText.color = UiColors.Parchment;
            _perkText.enableAutoSizing = true;
            _perkText.fontSizeMax = UiSpace.MinText;
            _perkText.fontSizeMin = 26;

            // What can be done with it.
            var bottom = new Vector2(0.5f, 0f);
            _actions = UiKit.Rect(_card, "Actions", bottom, new Vector2(0, 218), new Vector2(900, 380));
            var centre = new Vector2(0.5f, 0.5f);
            _shards = type.Text(_actions, "Shards", string.Empty, TextStyle.Label, centre, new Vector2(0, 178), new Vector2(880, 40));
            _shards.textWrappingMode = TextWrappingModes.NoWrap;
            _shards.color = UiColors.Parchment;
            _equip = chrome.Button(_actions, "Equip", "EQUIP", centre, new Vector2(0, 92), new Vector2(900, 116), ButtonKind.Primary, ToggleWorn, IconId.Armory);
            LevelButton = chrome.Button(_actions, "LevelUp", "LEVEL UP", centre, new Vector2(-228, -32), new Vector2(444, 104), ButtonKind.Secondary, LevelUp, IconId.Shard);
            _repair = chrome.Button(_actions, "Repair", "REPAIR", centre, new Vector2(228, -32), new Vector2(444, 104), ButtonKind.Secondary, Repair, IconId.Forge);
            // A broken item gives nothing, so mending it is the gold call and wearing it steps aside.
            _repairFirst = chrome.Button(_actions, "RepairFirst", "REPAIR", centre, new Vector2(0, 92), new Vector2(900, 116), ButtonKind.Primary, Repair, IconId.Forge);
            _equipAside = chrome.Button(_actions, "EquipAside", "EQUIP", centre, new Vector2(228, -32), new Vector2(444, 104), ButtonKind.Secondary, ToggleWorn, IconId.Armory);
            SellButton = chrome.Button(_actions, "Sell", "SELL", centre, new Vector2(-228, -146), new Vector2(444, 100), ButtonKind.Secondary, () => Part(Pending.Sell), IconId.Coin);
            SalvageButton = chrome.Button(_actions, "Salvage", "SALVAGE", centre, new Vector2(228, -146), new Vector2(444, 100), ButtonKind.Secondary, () => Part(Pending.Salvage), IconId.Shard);
            foreach (var button in new[] { _equip, _equipAside, LevelButton, _repair, _repairFirst, SellButton, SalvageButton }) button.LockedTap += reason => _ui.Deny(reason);

            _confirm = chrome.Panel(_card, "Confirm", bottom, new Vector2(0, 218), new Vector2(900, 380), PanelStyle.Row);
            _confirmText = type.Text(_confirm, "Text", string.Empty, TextStyle.Body, centre, new Vector2(0, 76), new Vector2(820, 170));
            _confirmText.fontSize = 38;
            KeepButton = chrome.Button(_confirm, "Keep", "KEEP IT", centre, new Vector2(-214, -100), new Vector2(404, 116), ButtonKind.Secondary, () =>
            {
                _ui.Play(UiCue.Click);
                Ask(Pending.None);
            });
            ConfirmButton = chrome.Button(_confirm, "Confirm", "SELL", centre, new Vector2(214, -100), new Vector2(404, 116), ButtonKind.Danger, () => Do(_pending));
            _confirm.gameObject.SetActive(false);
        }

        // ---------- Open and close ----------

        public void Open(GearItem item)
        {
            if (item == null || _family == null) return;
            Item = _family.Gear.Owned(item) ?? item;
            _pending = Pending.None;
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            _actions.gameObject.SetActive(true);
            _confirm.gameObject.SetActive(false);
            _picture.Stop();
            Refresh(true);
            if (_turn != null) StopCoroutine(_turn);
            _turn = StartCoroutine(TurnSoon());
            Motion.Fade(_group, 0f, 1f, 0.18f);
            Motion.Scale(_card, 0.92f, 1f, 0.3f, Ease.OutBack);
            Motion.Scale(_picture.Rect, 0.6f, 1f, 0.42f, Ease.OutBack, 0.08f);
            for (int i = 0; i < LineCount; i++)
            {
                Motion.Tint(_lineDelta[i], _lineDelta[i].color.WithAlpha(0f), _lineDelta[i].color, 0.25f, Ease.OutCubic, 0.16f + i * 0.06f);
            }

            _ui.Play(UiCue.Click);
        }

        public void Close()
        {
            if (!_root.gameObject.activeSelf) return;
            Item = null;
            Motion.Fade(_group, _group.alpha, 0f, 0.14f, Ease.InCubic, 0f, true);
        }

        /// <summary>The photograph opens with the sheet; the model that turns is built once the sheet has come to rest, so its opening never stutters.</summary>
        private IEnumerator TurnSoon()
        {
            for (float t = 0f; t < TurnAfter; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) yield return null;
            _turn = null;
            if (Item != null) _picture.Turn(Item);
        }

        /// <summary>The model turns as long as the sheet can be seen, its last fade included.</summary>
        private void OnDisable() => _picture?.Stop();

        /// <summary>Re-reads the item after the family changed; closes when the item is gone.</summary>
        public void Refresh() => Refresh(false);

        private void Refresh(bool instant)
        {
            if (Item == null || _family == null) return;
            if (!_family.Gear.Owns(Item))
            {
                Close();
                return;
            }

            var item = Item;
            var locker = _family.Gear;
            bool worn = locker.IsEquipped(item);
            var rarity = GearUi.RarityColor(item.Rarity);
            var compare = GearComparison.Of(item, locker.Equipped(item.Slot));

            // A mended item is another model, so it is built again; everything else leaves it turning.
            if (_picture.Turning) _picture.Turn(item);
            else _picture.Show(item);
            _name.text = item.Name;
            _pips.Show(item.Rarity, item.IsBroken);
            _stamp.gameObject.SetActive(item.IsBroken);
            PutForward(item.IsBroken);
            _kicker.text = Loc.Join("\n", new[]
            {
                (GearUi.Rarity(item) + " " + GearUi.SlotName(item.Slot)).ToUpperInvariant(),
                "LEVEL " + item.Level + " OF " + GearTuning.MaxLevel,
            });
            _gleam.Show(item.IsShiny, item.Rarity == GearRarity.Legendary ? 1.5f : 1f);
            _kicker.color = Color.Lerp(rarity, Color.white, 0.2f);

            string power = "Power " + GearUi.Power(item);
            if (item.IsBroken) power = GearUi.Tinted("Broken: it gives nothing until it is repaired", Color.Lerp(UiColors.Danger, Color.white, 0.35f));
            else if (!compare.IsWorn)
            {
                int change = Mathf.RoundToInt((float)compare.PowerChange);
                if (change != 0) power += "  " + GearUi.Tinted((change > 0 ? "+" : string.Empty) + change, change > 0 ? UiColors.Heal : UiColors.Danger);
            }

            _power.text = power;
            _durability.text = "DURABILITY " + item.Durability + " / " + item.MaxDurability + "  ·  " + WearLine(item.Base.Wear);
            _bar.FillColor = GearUi.DurabilityColor(item.DurabilityShare);
            _bar.Set((float)item.DurabilityShare, instant);

            LineCount = Mathf.Min(MaxLines, compare.Lines.Count);
            for (int i = 0; i < MaxLines; i++)
            {
                bool on = i < LineCount;
                _lineText[i].gameObject.SetActive(on);
                _lineDelta[i].gameObject.SetActive(on);
                _lineArrow[i].gameObject.SetActive(on && !compare.IsWorn && compare.Lines[i].Sign != 0);
                if (!on) continue;
                var line = compare.Lines[i];
                _lineText[i].text = line.OnItem ? line.Text : line.Text + "  (lost)";
                _lineText[i].color = line.OnItem ? (line.IsPrimary ? UiColors.Ivory : UiColors.Parchment) : UiColors.Faint;
                _lineDelta[i].text = compare.IsWorn ? string.Empty : line.Sign == 0 ? "=" : line.ChangeText;
                _lineDelta[i].color = line.Sign > 0 ? UiColors.Heal : line.Sign < 0 ? UiColors.Danger : UiColors.Faint;
                _lineArrow[i].color = _lineDelta[i].color;
                _lineArrow[i].rectTransform.localEulerAngles = new Vector3(0, 0, line.Sign > 0 ? 90f : -90f);
            }

            _compare.text = compare.WornLine ?? "You are wearing this.";

            _perk.gameObject.SetActive(item.HasPerk);
            if (item.HasPerk)
            {
                _perkName.text = item.PerkName;
                _perkText.text = item.PerkText;
            }

            _shards.text = "YOU HAVE " + locker.Shards + " SHARDS";
            EquipButton.SetLabel(worn ? "TAKE OFF" : "EQUIP");

            var level = _family.CheckLevelUp(item);
            LevelButton.SetLabel(level == GearCheck.Maxed ? "MAX LEVEL" : "LEVEL UP  " + item.NextLevelCost);
            LevelButton.SetLocked(level == GearCheck.Ok ? null
                : level == GearCheck.Maxed ? "It is at the highest level"
                : level == GearCheck.NeedsShards ? "Needs " + item.NextLevelCost + " shards, you have " + locker.Shards
                : "It is not in the stash");

            var repair = _family.CheckRepair(item);
            RepairButton.SetLabel(repair == RepairCheck.Whole ? "WHOLE" : "REPAIR  " + item.RepairCost);
            RepairButton.SetLocked(repair == RepairCheck.Ok ? null
                : repair == RepairCheck.Whole ? "It needs no mending"
                : repair == RepairCheck.NeedsGold ? "Needs " + item.RepairCost + " gold"
                : "It is not in the stash");

            SellButton.SetLabel("SELL  " + item.SellValue);
            SalvageButton.SetLabel("SALVAGE  " + item.SalvageValue);
        }

        /// <summary>Which call wears the gold: mending a broken item, else wearing it.</summary>
        private void PutForward(bool broken)
        {
            _broken = broken;
            _equip.gameObject.SetActive(!broken);
            _repair.gameObject.SetActive(!broken);
            _equipAside.gameObject.SetActive(broken);
            _repairFirst.gameObject.SetActive(broken);
        }

        private static string WearLine(GearWear wear)
        {
            switch (wear)
            {
                case GearWear.PerFight: return "WEARS WITH EACH FIGHT";
                case GearWear.PerHit: return "WEARS WITH EACH HIT TAKEN";
                default: return "WEARS WITH EACH FLOOR";
            }
        }

        // ---------- Actions ----------

        private void ToggleWorn()
        {
            if (Item == null) return;
            bool worn = _family.Gear.IsEquipped(Item);
            if (_family.InTheDen)
            {
                _ui.Deny(Progression.InTheDenLine);
                return;
            }

            bool done = worn ? _family.Unequip(Item.Slot) : _family.Equip(Item);
            if (!done) return;
            _ui.Play(UiCue.Equip);
            Motion.Punch(_picture.Rect, worn ? 0.08f : 0.18f, 0.26f);
            Refresh(false);
        }

        private void LevelUp()
        {
            if (Item == null || !_family.TryLevelUp(Item)) return;
            _ui.Play(UiCue.LevelUp);
            Motion.Punch(_picture.Rect, 0.22f, 0.3f);
            Motion.Tint(_picture.Glow, Color.white.WithAlpha(0.9f), _picture.Glow.color, 0.5f);
            Refresh(false);
        }

        private void Repair()
        {
            if (Item == null || !_family.Repair(Item)) return;
            _ui.Play(UiCue.Repair);
            Motion.Punch(_picture.Rect, 0.12f, 0.26f);
            Refresh(false);
        }

        /// <summary>Sells or salvages; a Rare or better, or any shiny, asks first.</summary>
        private void Part(Pending what)
        {
            if (Item == null) return;
            if (Item.Rarity >= GearRarity.Rare || Item.IsShiny)
            {
                _ui.Play(UiCue.Click);
                Ask(what);
                return;
            }

            Do(what);
        }

        private void Ask(Pending what)
        {
            _pending = what;
            bool asking = what != Pending.None && Item != null;
            _actions.gameObject.SetActive(!asking);
            _confirm.gameObject.SetActive(asking);
            if (!asking) return;
            bool sell = what == Pending.Sell;
            _confirmText.text = Loc.Join("\n", new[]
            {
                sell
                    ? Loc.Format("Sell {item} for {0} gold?", ("item", GearUi.Named(Item)), ("0", Item.SellValue))
                    : Loc.Format("Break {item} into {0} shards?", ("item", GearUi.Named(Item)), ("0", Item.SalvageValue)),
                "<size=80%>" + GearUi.Tinted(Item.IsShiny ? "A shiny is rare. It is gone for good." : "It is gone for good.", UiColors.Parchment) + "</size>",
            });
            ConfirmButton.SetLabel(sell ? "SELL" : "SALVAGE");
            Motion.Scale(_confirm, 0.94f, 1f, 0.22f, Ease.OutBack);
        }

        private void Do(Pending what)
        {
            if (Item == null || what == Pending.None) return;
            var item = Item;
            bool sell = what == Pending.Sell;
            if (_family.WornBelow(item))
            {
                _ui.Deny(Progression.InTheDenLine);
                return;
            }

            int got = sell ? _family.Sell(item) : _family.Salvage(item);
            if (got < 0) return;
            _ui.Play(sell ? UiCue.Coin : UiCue.Shards);
            _ui.Toast(sell ? "Sold for " + got + " gold" : "Salvaged for " + got + " shards", sell ? UiColors.Gold : UiColors.Magic);
            Parted?.Invoke(item, got, sell);
            Close();
        }
    }
}
