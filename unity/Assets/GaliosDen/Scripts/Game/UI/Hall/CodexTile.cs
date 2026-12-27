using System;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// One Codex entry as a tile: its picture on a dark plate, its short name
    /// under it (auto-sized with a floor, then cut with an ellipsis) and a
    /// small mark in the corner: NEW, mastered or sealed. The whole tile is
    /// a button that opens the entry's sheet. Tiles are pooled: a section
    /// rebinds the same tiles when the family learns something. A still tile
    /// does no work per frame; it only polls while its photo is being taken.
    /// </summary>
    public sealed class CodexTile : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private static readonly Color Silhouette = new Color(0.03f, 0.02f, 0.05f, 0.94f);
        private static readonly Color SealedPlate = Palette.Hex(0x120E18);

        /// <summary>Behind a photo: dusk violet with a little of the section's tint, light enough for dark cloth to stand out from it.</summary>
        private static readonly Color Backdrop = Palette.Hex(0x4C4068);

        /// <summary>Behind an unmet model: its black shape stands before a dim glow instead of before more black.</summary>
        private static readonly Color UnmetPlate = Palette.Hex(0x2B2440);
        private static readonly Color UnmetGlow = Palette.Hex(0x7A6AA6);

        private UiContext _ui;
        private Action<CodexTile> _tapped;
        private RectTransform _pictureRoot;
        private Image _plate;
        private Image _glow;
        private RawImage _photo;
        private Image _standIn;
        private Medallion _medallion;
        private GestureDemo _gesture;
        private GestureDemo.Kind _gestureKind;
        private WrathPortrait _wrath;
        private Behaviour _demo;
        private string _demoKey;
        private Medallion _badge;
        private RectTransform _newMark;
        private Image _masteredMark;
        private Image _lockMark;
        private Image _shinyMark;

        /// <summary>True while the tile wears the gold star of a shiny find.</summary>
        public bool ShowsShiny => _shinyMark != null && _shinyMark.gameObject.activeSelf;
        private CodexPhotos.Photo _waiting;
        private int _generation = -1;
        private float _picture;

        public RectTransform Rect { get; private set; }

        /// <summary>The tile's background, which is also its button's target.</summary>
        public Image Back { get; private set; }

        public Button Button { get; private set; }

        public TextMeshProUGUI Label { get; private set; }

        public CodexEntry Entry { get; private set; }

        public CodexMark Mark { get; private set; }

        /// <summary>Position of the entry in its section.</summary>
        public int Index { get; internal set; }

        /// <summary>What the tile shows as its picture now.</summary>
        public CodexPictureKind PictureKind { get; private set; }

        /// <summary>True when a picture is up: a medallion, a gesture, a portrait, or a photo (or its stand-in while it is taken).</summary>
        public bool HasPicture =>
            (_photo != null && _photo.gameObject.activeSelf && (_photo.texture != null || (_standIn != null && _standIn.gameObject.activeSelf)))
            || (_medallion != null && _medallion.gameObject.activeSelf && _medallion.Icon.sprite != null)
            || (_gesture != null && _gesture.gameObject.activeSelf)
            || (_wrath != null && _wrath.gameObject.activeSelf)
            || (_demo != null && _demo.gameObject.activeSelf);

        /// <summary>True once the tile shows a finished photo (photo entries only).</summary>
        public bool PhotoReady => _photo != null && _photo.gameObject.activeSelf && _photo.texture != null && _waiting == null;

        /// <summary>The still picture of a room, a live lesson or a pact page, if the tile shows one.</summary>
        public Behaviour Demo => _demo != null && _demo.gameObject.activeSelf ? _demo : null;

        /// <summary>The rendered photo, if the tile shows one.</summary>
        public RawImage Photo => _photo;

        public static CodexTile Create(UiContext ui, RectTransform parent, Vector2 size, Action<CodexTile> tapped)
        {
            var rt = UiKit.Rect(parent, "Tile", new Vector2(0f, 1f), Vector2.zero, size, new Vector2(0f, 1f));
            var tile = rt.gameObject.AddComponent<CodexTile>();
            tile._ui = ui;
            tile._tapped = tapped;
            tile.Rect = rt;
            tile.Build(size);
            return tile;
        }

        private void Build(Vector2 size)
        {
            Back = UiKit.Image(Rect, UiArt.FillSmall, UiColors.ObsidianRow, sliced: true, raycast: true);
            var trim = _ui.Chrome.Sprite(Rect, "Trim", UiArt.TrimSmall, new Vector2(0.5f, 0.5f), Vector2.zero, size, UiColors.Gold.WithAlpha(0.22f), true);
            trim.rectTransform.anchorMin = Vector2.zero;
            trim.rectTransform.anchorMax = Vector2.one;
            trim.rectTransform.sizeDelta = Vector2.zero;

            Button = Rect.gameObject.AddComponent<Button>();
            Button.transition = Selectable.Transition.None;
            var navigation = Button.navigation;
            navigation.mode = Navigation.Mode.None;
            Button.navigation = navigation;
            Button.onClick.AddListener(() => _tapped?.Invoke(this));

            float pad = 10f;
            _picture = size.x - pad * 2f;
            _pictureRoot = UiKit.Rect(Rect, "Picture", new Vector2(0.5f, 1f), new Vector2(0f, -pad - _picture * 0.5f), new Vector2(_picture, _picture));
            _plate = _ui.Chrome.Sprite(_pictureRoot, "Plate", UiArt.FillSmall, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(_picture, _picture), SealedPlate, true);
            _glow = _ui.Chrome.Sprite(_pictureRoot, "Glow", UiArt.Glow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(_picture * 1.05f, _picture * 1.05f), Color.clear);

            float nameTop = pad + _picture + 4f;
            float nameHeight = size.y - nameTop - 8f;
            Label = _ui.Type.Text(Rect, "Name", string.Empty, TextStyle.BodyStrong, new Vector2(0.5f, 1f), new Vector2(0f, -nameTop - nameHeight * 0.5f), new Vector2(size.x - 18f, nameHeight));
            Label.textWrappingMode = TextWrappingModes.Normal;
            Label.enableAutoSizing = true;
            Label.fontSizeMax = UiSpace.MinText;
            Label.fontSizeMin = 24f;
            Label.overflowMode = TextOverflowModes.Ellipsis;
            Label.lineSpacing = -8f;
            Label.color = TypeKit.Ivory;
        }

        /// <summary>Shows <paramref name="entry"/>. Cheap when nothing changed; photos come from <paramref name="photos"/>.</summary>
        public void Bind(CodexEntry entry, CodexMark mark, Color tint, CodexPhotos photos)
        {
            bool same = Entry != null && entry != null && Entry.Key == entry.Key && Entry.Known == entry.Known && Entry.TileLabel == entry.TileLabel
                && photos != null && _generation == photos.Generation;
            Entry = entry;
            SetMark(mark);
            if (entry.Shiny && _shinyMark == null)
            {
                _shinyMark = _ui.Chrome.Icon(Rect, "Shiny", IconId.Star, new Vector2(0f, 1f), new Vector2(28f, -28f), 34f, GearUi.ShinyColour);
                _shinyMark.raycastTarget = false;
            }

            if (_shinyMark != null) _shinyMark.gameObject.SetActive(entry.Shiny);
            if (same) return;

            bool known = entry.Known;
            Label.text = entry.TileLabel;
            Label.color = known ? TypeKit.Ivory : TypeKit.Faint;
            Label.fontStyle = known ? FontStyles.Normal : FontStyles.Italic;
            bool photo = entry.Picture.IsPhoto && photos != null;
            if (photo)
            {
                _plate.color = known ? Color.Lerp(Backdrop, tint, 0.16f) : UnmetPlate;
                _glow.color = known ? Color.Lerp(tint, TypeKit.Parchment, 0.6f).WithAlpha(0.3f) : UnmetGlow.WithAlpha(0.42f);
            }
            else
            {
                _plate.color = known ? Color.Lerp(tint, Color.black, 0.82f) : SealedPlate;
                _glow.color = known ? tint.WithAlpha(0.16f) : Color.clear;
            }

            ShowPicture(entry.Picture, known, photos);
        }

        private void ShowPicture(CodexPicture picture, bool known, CodexPhotos photos)
        {
            HideAll();
            _waiting = null;
            enabled = false;
            _generation = photos != null ? photos.Generation : -1;

            var kind = picture.Kind;
            if (picture.IsPhoto && photos == null) kind = CodexPictureKind.Icon;

            // A sealed lesson or medallion is a sealed tile; a sealed photo is the model's silhouette.
            if (!known && !picture.Silhouette && (kind == CodexPictureKind.Icon || kind == CodexPictureKind.Gesture || kind == CodexPictureKind.Demo))
            {
                PictureKind = CodexPictureKind.Icon;
                ShowMedallion(IconId.Lock, SealedPlate, TypeKit.Faint);
                ShowBadge(picture.Badge, false);
                return;
            }

            PictureKind = kind;
            switch (kind)
            {
                case CodexPictureKind.Gesture:
                    if (_gesture == null || _gestureKind != picture.Gesture)
                    {
                        if (_gesture != null) Destroy(_gesture.gameObject);
                        _gesture = GestureDemo.Create(_ui, _pictureRoot, new Vector2(0.5f, 0.5f), Vector2.zero, picture.Gesture, picture.Ink);
                        _gestureKind = picture.Gesture;
                        _gesture.transform.localScale = Vector3.one * (_picture * 0.78f / 110f);
                    }

                    _gesture.gameObject.SetActive(true);
                    _gesture.Freeze();
                    ShowBadge(picture.Badge, true);
                    break;

                case CodexPictureKind.Demo:
                    // Its own looping picture, held still on the tile like a gesture; the sheet plays it.
                    if (_demo == null || _demoKey != picture.DemoKey)
                    {
                        if (_demo != null) Destroy(_demo.gameObject);
                        _demo = picture.Make(_ui, _pictureRoot, _picture * 0.84f);
                        _demoKey = picture.DemoKey;
                    }

                    _demo.gameObject.SetActive(true);
                    _demo.enabled = false;
                    break;

                case CodexPictureKind.Wrath:
                    if (_wrath == null) _wrath = WrathPortrait.Create(_ui, _pictureRoot, new Vector2(0.5f, 0.5f), Vector2.zero, _picture * 0.8f);
                    _wrath.gameObject.SetActive(true);
                    break;

                case CodexPictureKind.Enemy:
                case CodexPictureKind.Heir:
                case CodexPictureKind.Gear:
                    ShowPhoto(picture, known, photos);
                    ShowBadge(picture.Badge, known);
                    break;

                default:
                    ShowMedallion(picture.Icon, picture.Face, picture.Ink);
                    ShowBadge(picture.Badge, true);
                    break;
            }
        }

        private void ShowPhoto(CodexPicture picture, bool known, CodexPhotos photos)
        {
            if (_photo == null)
            {
                var rt = UiKit.Rect(_pictureRoot, "Photo", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(_picture, _picture));
                _photo = rt.gameObject.AddComponent<RawImage>();
                _photo.raycastTarget = false;
                _standIn = _ui.Chrome.Icon(_pictureRoot, "StandIn", picture.Icon, new Vector2(0.5f, 0.5f), Vector2.zero, _picture * 0.42f, TypeKit.Faint.WithAlpha(0.5f));
            }

            var photo = photos.Request(picture);
            _photo.gameObject.SetActive(true);
            _photo.texture = photo.Texture;
            _photo.uvRect = photo.Uv;
            _photo.color = known ? Color.white : Silhouette;
            _standIn.sprite = UiArt.Icon(picture.Icon);
            if (photo.Ready && !photo.Failed) return;
            _standIn.gameObject.SetActive(true);
            if (photo.Failed) return;
            _waiting = photo;
            enabled = true;
        }

        private void Update()
        {
            if (_waiting == null)
            {
                enabled = false;
                return;
            }

            if (!_waiting.Ready) return;
            if (!_waiting.Failed) _standIn.gameObject.SetActive(false);
            _waiting = null;
            enabled = false;
        }

        private void ShowMedallion(IconId icon, Color face, Color ink)
        {
            if (_medallion == null) _medallion = _ui.Chrome.Medallion(_pictureRoot, "Medallion", new Vector2(0.5f, 0.5f), Vector2.zero, _picture * 0.74f, icon, face, ink);
            _medallion.Set(icon, face, ink);
            _medallion.gameObject.SetActive(true);
        }

        private void ShowBadge(IconId? icon, bool known)
        {
            if (!icon.HasValue) return;
            float size = _picture * 0.27f;
            if (_badge == null)
            {
                _badge = _ui.Chrome.Medallion(_pictureRoot, "Badge", new Vector2(1f, 0f), new Vector2(-size * 0.5f, size * 0.5f), size, icon.Value, UiColors.ObsidianRow, UiColors.Gold);
            }

            _badge.Set(icon.Value, UiColors.ObsidianRow, known ? UiColors.Gold : TypeKit.Faint);
            _badge.gameObject.SetActive(true);
            _badge.transform.SetAsLastSibling();
        }

        private void HideAll()
        {
            if (_photo != null) _photo.gameObject.SetActive(false);
            if (_standIn != null) _standIn.gameObject.SetActive(false);
            if (_medallion != null) _medallion.gameObject.SetActive(false);
            if (_gesture != null) _gesture.gameObject.SetActive(false);
            if (_wrath != null) _wrath.gameObject.SetActive(false);
            if (_demo != null) _demo.gameObject.SetActive(false);
            if (_badge != null) _badge.gameObject.SetActive(false);
        }

        public void SetMark(CodexMark mark)
        {
            if (Mark == mark && (_newMark != null || _masteredMark != null || _lockMark != null || mark == CodexMark.None)) return;
            Mark = mark;
            var corner = new Vector2(1f, 1f);
            if (mark == CodexMark.New && _newMark == null)
            {
                _newMark = _ui.Chrome.Sprite(Rect, "New", UiArt.Pill, corner, new Vector2(-52f, -22f), new Vector2(104f, 42f), UiColors.Gold, true).rectTransform;
                var text = _ui.Type.Text(_newMark, "Label", "NEW", TextStyle.Label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(98f, 40f));
                text.fontSize = UiSpace.MinText;
                text.enableAutoSizing = true;
                text.fontSizeMin = 22f;
                text.fontSizeMax = UiSpace.MinText;
                text.color = UiColors.InkDark;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.characterSpacing = 0f;
            }

            if (mark == CodexMark.Mastered && _masteredMark == null)
            {
                var disc = _ui.Chrome.Sprite(Rect, "Mastered", UiArt.Disc, corner, new Vector2(-28f, -28f), new Vector2(40f, 40f), UiColors.Gold);
                _ui.Chrome.Icon(disc.rectTransform, "Check", IconId.Check, new Vector2(0.5f, 0.5f), Vector2.zero, 26f, UiColors.InkDark);
                _masteredMark = disc;
            }

            if (mark == CodexMark.Sealed && _lockMark == null)
            {
                _lockMark = _ui.Chrome.Icon(Rect, "Sealed", IconId.Lock, corner, new Vector2(-26f, -26f), 30f, TypeKit.Faint.WithAlpha(0.8f));
            }

            if (_newMark != null) _newMark.gameObject.SetActive(mark == CodexMark.New);
            if (_masteredMark != null) _masteredMark.gameObject.SetActive(mark == CodexMark.Mastered);
            if (_lockMark != null) _lockMark.gameObject.SetActive(mark == CodexMark.Sealed);
        }

        /// <summary>Taps the tile, for tests.</summary>
        public void Press() => Button.onClick.Invoke();

        public void OnPointerDown(PointerEventData eventData) => Motion.ScaleTo(Rect, 0.95f, 0.08f);

        public void OnPointerUp(PointerEventData eventData) => Motion.ScaleTo(Rect, 1f, 0.14f, Ease.OutBack);

        public void OnPointerExit(PointerEventData eventData) => Motion.ScaleTo(Rect, 1f, 0.14f);
    }
}
