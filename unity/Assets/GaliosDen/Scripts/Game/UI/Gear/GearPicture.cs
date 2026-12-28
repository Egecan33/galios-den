using GaliosDen.Core.Gear;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// An item's picture on any gear screen: a photograph of the very model the heir wears, standing out of a dark disc
    /// that glows in the rarity's colour. The flat silhouette stands in until the photograph is there, and is all an
    /// empty slot has. A broken item's glow is out; its model is dull and snapped.
    /// </summary>
    public sealed class GearPicture
    {
        /// <summary>How much wider than its disc the item stands.</summary>
        private const float Out = 1.32f;

        private readonly Image _glow;
        private readonly Image _plate;
        private readonly Image _icon;
        private readonly PhotoView _photo;
        private readonly bool _large;
        private RawImage _live;
        private PhotoSubject _turning;
        private readonly CanvasGroup _group;

        private GearPicture(Chrome chrome, RectTransform root, float disc, bool large)
        {
            var centre = new Vector2(0.5f, 0.5f);
            Rect = root;
            _large = large;
            _group = root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _glow = chrome.Sprite(root, "Glow", UiArt.Glow, centre, Vector2.zero, new Vector2(disc, disc) * 1.8f, Color.clear);
            _plate = chrome.Sprite(root, "Plate", UiArt.Disc, centre, Vector2.zero, new Vector2(disc, disc), Color.black);
            _icon = chrome.Icon(root, "Icon", IconId.GearSword, centre, Vector2.zero, disc * 0.7f, Color.white);
            _photo = PhotoView.Create(root, "Photo", centre, Vector2.zero, new Vector2(disc, disc) * Out);
            _photo.Changed = photographed => PhotoView.Veil(_icon, photographed);
        }

        public RectTransform Rect { get; }

        public PhotoView Photo => _photo;

        public Image Glow => _glow;

        /// <summary>Fades the whole picture.</summary>
        public float Alpha
        {
            get => _group.alpha;
            set => _group.alpha = value;
        }

        /// <summary><paramref name="disc"/> is the width of the dark disc; the item itself stands a third wider. <paramref name="large"/> asks for the large photograph.</summary>
        public static GearPicture Create(Chrome chrome, Transform parent, Vector2 anchor, Vector2 position, float disc, bool large = false) =>
            new GearPicture(chrome, UiKit.Rect(parent, "Picture", anchor, position, new Vector2(disc, disc)), disc, large);

        public void Show(GearItem item)
        {
            Paint(item);
            _photo.Show(PhotoSubject.Of(item, _large));
            PhotoView.Veil(_icon, _photo.Ready);
        }

        /// <summary>The model itself in the photograph's place, turning slowly, until <see cref="Stop"/>. Asked again for the same item it goes on turning.</summary>
        public void Turn(GearItem item)
        {
            Paint(item);
            var subject = PhotoSubject.Of(item);
            if (Turning && subject.Key == _turning.Key) return;
            if (_live == null)
            {
                var rt = UiKit.Rect(Rect, "Live", new Vector2(0.5f, 0.5f), Vector2.zero, Rect.sizeDelta * (Out * 1.12f));
                rt.SetSiblingIndex(_photo.transform.GetSiblingIndex());
                _live = rt.gameObject.AddComponent<RawImage>();
                _live.raycastTarget = false;
                _live.material = CodexPhotos.LiveMaterial;
            }

            _turning = subject;
            _live.texture = CodexPhotos.Shared.Live(subject, PhotoView.PixelsOf(_live.rectTransform));
            _live.enabled = _live.texture != null;
            if (_live.enabled) _photo.Clear();
            PhotoView.Veil(_icon, _live.enabled);
        }

        /// <summary>True while the model turns here.</summary>
        public bool Turning => _live != null && _live.enabled && _live.texture != null;

        /// <summary>Frees the turning model; the silhouette stands in its place.</summary>
        public void Stop()
        {
            if (!Turning) return;
            var photos = CodexPhotos.Existing;
            if (photos != null) photos.StopLive(_live.texture);
            _live.texture = null;
            _live.enabled = false;
            PhotoView.Veil(_icon, false);
        }

        private void Paint(GearItem item)
        {
            var rarity = GearUi.RarityColor(item.Rarity);
            bool broken = item.IsBroken;
            _glow.color = rarity.WithAlpha(broken ? 0.06f : 0.24f + 0.07f * (int)item.Rarity);
            _plate.color = Color.Lerp(rarity, Color.black, broken ? 0.9f : 0.72f);
            _icon.sprite = UiArt.Icon(GearUi.IconOf(item));
            _icon.color = broken ? Color.Lerp(rarity, Color.black, 0.45f).WithAlpha(0.7f) : Color.Lerp(rarity, Color.white, 0.45f);
        }

        /// <summary>A slot with nothing in it: its silhouette, faint.</summary>
        public void ShowEmpty(GearSlot slot)
        {
            _photo.Clear();
            _glow.color = Color.clear;
            _plate.color = new Color(0.07f, 0.05f, 0.1f, 0.9f);
            _icon.sprite = UiArt.Icon(GearUi.SlotIcon(slot));
            _icon.color = UiColors.Parchment.WithAlpha(0.22f);
            PhotoView.Veil(_icon, false);
        }

        /// <summary>Another thing in the item's place: the shards a copy broke into.</summary>
        public void ShowIcon(IconId icon, Color colour)
        {
            _photo.Clear();
            _glow.color = colour.WithAlpha(0.35f);
            _plate.color = Color.Lerp(colour, Color.black, 0.7f);
            _icon.sprite = UiArt.Icon(icon);
            _icon.color = Color.Lerp(colour, Color.white, 0.3f);
            PhotoView.Veil(_icon, false);
        }
    }
}
