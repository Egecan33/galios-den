using System;
using GaliosDen.Core.Gear;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// One piece of gear as a card: a frame in the rarity's colour, the
    /// item's silhouette, its name, level and power, and a durability bar
    /// that turns red and stamps BROKEN when the item is spent. The same card
    /// shows an empty slot as a faint silhouette. Cards are pooled: build
    /// once, then <see cref="Show"/> or <see cref="ShowEmpty"/> as the list changes.
    /// </summary>
    public sealed class GearCard : MonoBehaviour
    {
        public const float Width = 318f;
        public const float Height = 188f;

        private UiContext _ui;
        private Image _trim;
        private Image _glow;
        private Image _plate;
        private Image _icon;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _power;
        private TextMeshProUGUI _slot;
        private TextMeshProUGUI _stamp;
        private Image _stampPlate;
        private RarityPips _pips;
        private FillBar _bar;
        private ShinyGleam _gleam;
        private Action<GearCard> _tap;

        public RectTransform Rect { get; private set; }

        public CanvasGroup Group { get; private set; }

        /// <summary>The item shown; null for an empty slot.</summary>
        public GearItem Item { get; private set; }

        public GearSlot Slot { get; private set; }

        public bool Empty => Item == null;

        /// <summary>Where the card rests: its entrance rises to here, so a list that re-lays its cards sets it.</summary>
        public Vector2 Home { get; set; }

        /// <summary>True while the card shows a broken item.</summary>
        public bool ShowsBroken => _stampPlate != null && _stampPlate.gameObject.activeSelf;

        /// <summary>How full the durability bar is, 0 to 1.</summary>
        public float BarValue => _bar.Value;

        public string NameText => _name.text;

        public string KickerText => _kicker.text;

        /// <summary>The shiny mark: on while the card shows a shiny item.</summary>
        public ShinyGleam Gleam => _gleam;

        /// <summary>Builds a card centred on <paramref name="position"/> from <paramref name="anchor"/>.</summary>
        public static GearCard Create(UiContext ui, Transform parent, string name, Vector2 anchor, Vector2 position, Action<GearCard> tap)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, new Vector2(Width, Height));
            var card = rt.gameObject.AddComponent<GearCard>();
            card._ui = ui;
            card._tap = tap;
            card.Rect = rt;
            card.Home = position;
            card.Group = rt.gameObject.AddComponent<CanvasGroup>();
            card.Build();
            return card;
        }

        private void Build()
        {
            var chrome = _ui.Chrome;
            var centre = new Vector2(0.5f, 0.5f);
            var corner = new Vector2(0, 1);
            var size = new Vector2(Width, Height);

            chrome.Sprite(Rect, "Shadow", UiArt.Shadow, centre, new Vector2(0, -8), size + new Vector2(44, 44), new Color(0, 0, 0, 0.5f), true);
            var fill = chrome.Sprite(Rect, "Fill", UiArt.FillSmall, centre, Vector2.zero, size, Color.white, true);
            fill.gameObject.AddComponent<VerticalGradient>().Set(UiColors.ObsidianRow.WithAlpha(0.98f), UiColors.ObsidianBottom.WithAlpha(0.98f));
            fill.raycastTarget = true;
            var button = Rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = fill;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            button.onClick.AddListener(Press);
            Rect.gameObject.AddComponent<PressFeedback>();

            _glow = chrome.Sprite(Rect, "Glow", UiArt.Glow, corner, new Vector2(56, -52), new Vector2(150, 150), Color.clear);
            _plate = chrome.Sprite(Rect, "Plate", UiArt.Disc, corner, new Vector2(56, -52), new Vector2(84, 84), Color.black);
            _icon = chrome.Icon(Rect, "Icon", IconId.GearSword, corner, new Vector2(56, -52), 60, Color.white);
            _trim = chrome.Sprite(Rect, "Trim", UiArt.TrimSmall, centre, Vector2.zero, size - new Vector2(8, 8), UiColors.Gold.WithAlpha(0.3f), true);

            _pips = RarityPips.Create(chrome, Rect, corner, new Vector2(56, -85), 14f);

            // The name beside the picture; under both, one line for the rarity and one for power and slot.
            _name = _ui.Type.Text(Rect, "Name", string.Empty, TextStyle.BodyStrong, corner, new Vector2(208, -50), new Vector2(198, 78), TextAlignmentOptions.Left);
            _name.enableAutoSizing = true;
            _name.fontSizeMax = UiSpace.MinText;
            _name.fontSizeMin = 24;
            _name.lineSpacing = -14f;
            _name.overflowMode = TextOverflowModes.Ellipsis;

            _kicker = Line(Rect, "Kicker", TextStyle.Label, new Vector2(159, -114), 290f, 21f, TextAlignmentOptions.Left);
            _kicker.characterSpacing = -1f;
            _power = Line(Rect, "Power", TextStyle.Caption, new Vector2(159, -144), 286f, 26f, TextAlignmentOptions.Left);
            _slot = Line(Rect, "Slot", TextStyle.Label, new Vector2(218, -144), 168f, 24f, TextAlignmentOptions.Right);
            _slot.characterSpacing = -1f;
            _slot.color = TypeKit.Faint;

            _bar = FillBar.Create(chrome, Rect, "Durability", new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(Width - 32, 14), UiColors.Heal);

            // BROKEN is stamped across the picture on its own dark band, so it reads without its red.
            _stampPlate = chrome.Sprite(Rect, "BrokenPlate", UiArt.FillSmall, corner, new Vector2(74, -52), new Vector2(140, 42), new Color(0.16f, 0.03f, 0.05f, 0.94f), true);
            _stampPlate.rectTransform.localEulerAngles = new Vector3(0, 0, 10f);
            _stamp = _ui.Type.Text(_stampPlate.rectTransform, "Broken", "BROKEN", TextStyle.Label, centre, Vector2.zero, new Vector2(132, 38));
            _stamp.characterSpacing = 0f;
            _stamp.textWrappingMode = TextWrappingModes.NoWrap;
            _stamp.enableAutoSizing = true;
            _stamp.fontSizeMin = 24;
            _stamp.fontSizeMax = UiSpace.MinText;
            _stamp.color = Color.Lerp(UiColors.Danger, Color.white, 0.4f);
            _stampPlate.gameObject.SetActive(false);
            _gleam = ShinyGleam.Create(chrome, Rect, size - new Vector2(10, 10), new Vector2(-138, 74), 32f);
        }

        private TextMeshProUGUI Line(RectTransform parent, string name, TextStyle style, Vector2 at, float width, float least, TextAlignmentOptions align)
        {
            var label = _ui.Type.Text(parent, name, string.Empty, style, new Vector2(0, 1), at, new Vector2(width, 36), align);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = least;
            label.fontSizeMax = UiSpace.MinText;
            return label;
        }

        /// <summary>The slot's word shares its line with the power, stands alone on an empty slot and gives way to a broken item's note.</summary>
        private void PlaceSlot(bool alone, bool shown)
        {
            _slot.gameObject.SetActive(shown);
            _slot.alignment = alone ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            _slot.rectTransform.anchoredPosition = new Vector2(alone ? 159f : 230f, -144f);
            _slot.rectTransform.sizeDelta = new Vector2(alone ? 286f : 144f, 36f);
        }

        /// <summary>Shows an item. <paramref name="instant"/> snaps the bar (a pooled card taking a new item).</summary>
        public void Show(GearItem item, bool instant = true)
        {
            Item = item;
            Slot = item.Slot;
            var rarity = GearUi.RarityColor(item.Rarity);
            bool broken = item.IsBroken;

            _trim.color = rarity.WithAlpha(broken ? 0.45f : 0.85f);
            _glow.color = rarity.WithAlpha(broken ? 0.08f : 0.16f + 0.06f * (int)item.Rarity);
            _plate.color = Color.Lerp(rarity, Color.black, broken ? 0.86f : 0.7f);
            _icon.sprite = UiArt.Icon(GearUi.IconOf(item));
            _icon.color = broken ? Color.Lerp(rarity, Color.black, 0.45f).WithAlpha(0.7f) : Color.Lerp(rarity, Color.white, 0.45f);
            _slot.text = GearUi.SlotName(item.Slot).ToUpperInvariant();
            _name.text = item.Name;
            _name.color = broken ? UiColors.Parchment : UiColors.Ivory;
            _kicker.text = GearUi.Kicker(item);
            _kicker.color = Color.Lerp(rarity, Color.white, 0.2f);
            _power.gameObject.SetActive(true);
            _power.text = broken ? "Gives nothing" : "Power " + GearUi.Power(item);
            _power.color = broken ? Color.Lerp(UiColors.Danger, Color.white, 0.35f) : UiColors.Parchment;
            _bar.gameObject.SetActive(true);
            _bar.FillColor = GearUi.DurabilityColor(item.DurabilityShare);
            _bar.Set((float)item.DurabilityShare, instant);
            _stampPlate.gameObject.SetActive(broken);
            _pips.Show(item.Rarity, broken);
            PlaceSlot(false, !broken);
            _gleam.Show(item.IsShiny, item.Rarity == GearRarity.Legendary ? 1.5f : 1f);
        }

        /// <summary>Shows a slot with nothing in it: the slot's silhouette, faint.</summary>
        public void ShowEmpty(GearSlot slot)
        {
            Item = null;
            Slot = slot;
            _trim.color = UiColors.Gold.WithAlpha(0.18f);
            _glow.color = Color.clear;
            _plate.color = new Color(0.07f, 0.05f, 0.1f, 0.9f);
            _icon.sprite = UiArt.Icon(GearUi.SlotIcon(slot));
            _icon.color = UiColors.Parchment.WithAlpha(0.22f);
            _slot.text = GearUi.SlotName(slot).ToUpperInvariant();
            _name.text = "Empty";
            _name.color = UiColors.Parchment;
            _kicker.text = "NOTHING WORN";
            _kicker.color = UiColors.Faint;
            _power.gameObject.SetActive(false);
            _bar.gameObject.SetActive(false);
            _stampPlate.gameObject.SetActive(false);
            _pips.Hide();
            PlaceSlot(true, true);
            _gleam.Show(false);
        }

        /// <summary>The tap, for the pointer, the tests and the autopilot.</summary>
        public void Press() => _tap?.Invoke(this);

        public void SetAction(Action<GearCard> tap) => _tap = tap;

        /// <summary>
        /// Fades the card in and lets it rise into place after <paramref name="delay"/>
        /// (staggered entrances). The press squash owns the card's scale, so the entrance moves instead.
        /// </summary>
        public void Enter(float delay)
        {
            Motion.Fade(Group, 0f, 1f, 0.2f, Ease.OutCubic, delay);
            Motion.Move(Rect, Home + new Vector2(0, -22f), Home, 0.3f, Ease.OutBackSoft, delay);
        }
    }
}
