using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A shade was laid to rest and its body searched: whose body it was,
    /// what came back and how much stayed behind for good. The card slides
    /// in under the floor's name, where the shade's own health bar just
    /// emptied, waits long enough to be read and leaves by itself; it never
    /// takes a tap.
    /// </summary>
    public sealed class RecoveryCard : MonoBehaviour
    {
        /// <summary>How long the card stays, in real seconds.</summary>
        public const float Life = 3.4f;

        /// <summary>Reduced Motion drops the slide, not the reading time.</summary>
        private const float Slide = 70f;

        private static readonly Vector2 Home = new Vector2(-44, -330);

        private RectTransform _root;
        private CanvasGroup _group;
        private Image _glow;
        private Image _plate;
        private Image _rim;
        private Image _icon;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _items;
        private TextMeshProUGUI _left;
        private float _until;

        public bool Showing => _root.gameObject.activeSelf && _until > 0f;

        /// <summary>The last recovery shown.</summary>
        public GearRecovery Last { get; private set; }

        /// <summary>"FROM DENIZ'S BODY".</summary>
        public string TitleText => _title.text;

        /// <summary>What came back (rich text, each name in its rarity's colour).</summary>
        public string ItemsText => _items.text;

        /// <summary>What stayed behind.</summary>
        public string LeftText => _left.text;

        public static RecoveryCard Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Rect(parent, "Recovery", new Vector2(0.5f, 1f), Home, new Vector2(840, 250));
            var card = root.gameObject.AddComponent<RecoveryCard>();
            card._root = root;
            card._group = root.gameObject.AddComponent<CanvasGroup>();
            card._group.blocksRaycasts = false;
            card._group.interactable = false;
            card.Build(ui);
            root.gameObject.SetActive(false);
            return card;
        }

        private void Build(UiContext ui)
        {
            var chrome = ui.Chrome;
            var type = ui.Type;
            chrome.Panel(_root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840, 250), PanelStyle.Glass);
            var left = new Vector2(0f, 0.5f);
            _glow = chrome.Sprite(_root, "Glow", UiArt.Glow, left, new Vector2(118, 0), new Vector2(300, 300), Color.clear);
            _plate = chrome.Sprite(_root, "Plate", UiArt.Disc, left, new Vector2(118, 0), new Vector2(150, 150), Color.black);
            _rim = chrome.Sprite(_root, "Rim", UiArt.MedallionRim, left, new Vector2(118, 0), new Vector2(162, 162), UiColors.Gold);
            _icon = chrome.Icon(_root, "Icon", IconId.GearSword, left, new Vector2(118, 0), 104, Color.white);

            _title = type.Text(_root, "Title", string.Empty, TextStyle.Label, left, new Vector2(510, 78), new Vector2(580, 40), TextAlignmentOptions.Left);
            _title.color = UiColors.Gold;
            _title.fontSize = 30;
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 26;
            _title.fontSizeMax = 32;
            _items = type.Text(_root, "Items", string.Empty, TextStyle.BodyStrong, left, new Vector2(510, 8), new Vector2(580, 96), TextAlignmentOptions.Left);
            _items.richText = true;
            _items.enableAutoSizing = true;
            _items.fontSizeMin = 28;
            _items.fontSizeMax = 34;
            _left = type.Text(_root, "Left", string.Empty, TextStyle.Caption, left, new Vector2(510, -78), new Vector2(580, 40), TextAlignmentOptions.Left);
            _left.textWrappingMode = TextWrappingModes.NoWrap;
            _left.enableAutoSizing = true;
            _left.fontSizeMin = 26;
            _left.fontSizeMax = UiSpace.MinText;

            foreach (var graphic in _root.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        }

        /// <summary>Shows what <paramref name="recovery"/> took back from the body.</summary>
        public void Show(GearRecovery recovery)
        {
            Last = recovery;
            var best = GearBodyRules.Best(recovery.Items);
            var colour = best != null ? GearUi.RarityColor(best.Rarity) : UiColors.Gold;
            _glow.color = colour.WithAlpha(0.35f);
            _plate.color = Color.Lerp(colour, Color.black, 0.72f);
            _rim.color = Color.Lerp(colour, UiColors.Gold, 0.4f);
            _icon.sprite = UiArt.Icon(best != null ? GearUi.IconOf(best) : IconId.Satchel);
            _icon.color = Color.Lerp(colour, Color.white, 0.5f);

            _title.text = "FROM " + Names.Upper(recovery.Fallen.Name, Loc.Language) + "'S BODY";
            _items.text = Loc.Format("Recovered {items}", ("items", GearUi.List(recovery.Items, 3)));
            int lost = recovery.LeftBehind;
            _left.text = lost <= 0
                ? "Nothing was left behind."
                : lost + " of " + GearUi.Count(recovery.Held) + " stayed behind, lost for good.";
            _left.color = lost <= 0 ? TypeKit.Parchment : UiColors.Danger;

            _root.gameObject.SetActive(true);
            _until = Time.unscaledTime + Life;
            Motion.Fade(_group, 0f, 1f, 0.25f);
            if (Motion.Reduced) _root.anchoredPosition = Home;
            else Motion.Move(_root, Home + new Vector2(0, Slide), Home, 0.4f, Ease.OutBackSoft);
        }

        public void Hide()
        {
            _until = 0f;
            Motion.Kill(_group);
            Motion.Kill(_root);
            _root.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_until <= 0f || Time.unscaledTime < _until) return;
            _until = 0f;
            Motion.Fade(_group, _group.alpha, 0f, 0.3f, Ease.InCubic, 0f, true);
        }
    }
}
