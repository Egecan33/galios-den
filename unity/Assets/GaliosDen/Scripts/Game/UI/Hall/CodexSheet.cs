using System;
using System.Collections.Generic;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A Codex entry's page, over the Hall: the big picture on top (the model
    /// turning slowly, the gesture playing, the medallion), the kicker, the
    /// name and the gesture plate, then everything the Codex knows in a
    /// scrolling body so nothing is ever cut, and chips for the related pages.
    /// Previous and next walk the section; the close button, a tap on the
    /// dark around the card and the back key close it.
    /// </summary>
    public sealed class CodexSheet : MonoBehaviour
    {
        private const float PictureSize = 500f;
        private const float PictureTop = 34f;

        /// <summary>The biggest a picture grows where the facts leave the card room: a creature's photo, and any other picture.</summary>
        private const float PhotoMost = 900f, PictureMost = 700f;

        /// <summary>Under the facts: the arrows and the count, at the same place on every page so a thumb can stay on one.</summary>
        private const float FootBar = 156f;
        private const float BodyFont = 34f;
        private const float ChipHeight = 74f;

        private UiContext _ui;
        private CodexPhotos _photos;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _panel;
        private RectTransform _picture;
        private Image _pictureGlow;
        private RawImage _live;
        private Medallion _medallion;
        private GestureDemo _gesture;
        private GestureDemo.Kind _gestureKind;
        private WrathPortrait _wrath;
        private Behaviour _demo;
        private string _demoKey;
        private Medallion _badge;
        private TextMeshProUGUI _position;
        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _title;
        private RectTransform _verbPlate;
        private TextMeshProUGUI _verb;
        private KeyRow _verbKeys;
        private ScrollRect _scroll;
        private RectTransform _body;
        private RectTransform _content;
        private CarvedButton _previous;
        private CarvedButton _next;
        private CarvedButton _watch;
        private readonly List<TextMeshProUGUI> _facts = new List<TextMeshProUGUI>();
        private readonly List<Chip> _chips = new List<Chip>();
        private TextMeshProUGUI _related;
        private IReadOnlyList<CodexEntry> _list;
        private Color _tint;
        private float _size = PictureSize;
        private Vector2 _pictureAt;
        private Vector2 _laidFor;
        private Func<string, CodexEntry> _find;

        private sealed class Chip
        {
            public RectTransform Rect;
            public TextMeshProUGUI Label;
            public Button Button;
            public string Key;
        }

        public bool Open { get; private set; }

        public CodexEntry Entry { get; private set; }

        public int Index { get; private set; }

        public int Count => _list != null ? _list.Count : 0;

        /// <summary>The card the sheet is drawn on: every label must stay inside it.</summary>
        public RectTransform Panel => _panel;

        /// <summary>The scrolling body that holds the facts and the chips.</summary>
        public ScrollRect Body => _scroll;

        public TextMeshProUGUI Title => _title;

        public TextMeshProUGUI Kicker => _kicker;

        /// <summary>The live photo while the sheet shows a model, else null.</summary>
        public RawImage LivePhoto => _live != null && _live.gameObject.activeSelf ? _live : null;

        /// <summary>The moving picture of a room, a live lesson or a pact page, if the sheet shows one.</summary>
        public Behaviour Demo => _demo != null && _demo.gameObject.activeSelf ? _demo : null;

        /// <summary>Raised when an entry is shown (to mark its page read).</summary>
        public event Action<CodexEntry> Showing;

        /// <summary>Raised when a related chip is tapped: the page opens that entry.</summary>
        public event Action<string> Follow;

        public event Action Closed;

        /// <summary>Raised when a scene's page is asked to play it.</summary>
        public event Action<SceneId> Watch;

        /// <summary>The button that plays the scene, while the page of one is open; else null.</summary>
        public CarvedButton WatchButton => _watch != null && _watch.gameObject.activeSelf ? _watch : null;

        /// <summary>The keys of the chips shown now, in order.</summary>
        public IReadOnlyList<string> ChipKeys
        {
            get
            {
                var keys = new List<string>();
                foreach (var chip in _chips)
                    if (chip.Rect.gameObject.activeSelf) keys.Add(chip.Key);
                return keys;
            }
        }

        public static CodexSheet Create(UiContext ui, RectTransform parent, CodexPhotos photos, Func<string, CodexEntry> find)
        {
            var root = UiKit.Stretch(parent, "CodexSheet");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<CodexSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet._photos = photos;
            sheet._find = find;
            sheet._group = root.gameObject.AddComponent<CanvasGroup>();
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, () => sheet.Close());
            return sheet;
        }

        private void Build()
        {
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.78f);
            var scrimButton = scrim.gameObject.AddComponent<Button>();
            scrimButton.transition = Selectable.Transition.None;
            scrimButton.onClick.AddListener(Close);

            _panel = UiKit.Stretch(_root, "Card");
            _panel.offsetMin = new Vector2(26f, 40f);
            _panel.offsetMax = new Vector2(-26f, -40f);
            _ui.Chrome.Dress(_panel, PanelStyle.Card);
            // The card itself eats taps so only the dark around it closes the sheet.
            UiKit.Image(UiKit.Stretch(_panel, "Catch"), null, new Color(0, 0, 0, 0), false, true);

            var top = new Vector2(0.5f, 1f);
            _picture = UiKit.Rect(_panel, "Picture", top, new Vector2(0f, -PictureTop - PictureSize * 0.5f), new Vector2(PictureSize, PictureSize));
            _pictureGlow = _ui.Chrome.Sprite(_picture, "Glow", UiArt.Glow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PictureSize * 1.1f, PictureSize * 1.1f), Color.clear);
            var liveRect = UiKit.Rect(_picture, "Live", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PictureSize, PictureSize));
            _live = liveRect.gameObject.AddComponent<RawImage>();
            _live.raycastTarget = false;
            _live.material = CodexPhotos.LiveMaterial;

            _previous = _ui.Chrome.Button(_panel, "Previous", null, new Vector2(0f, 0f), new Vector2(210f, 84f), new Vector2(104f, 104f), ButtonKind.Secondary, () => Step(-1), IconId.ChevronLeft);
            _next = _ui.Chrome.Button(_panel, "Next", null, new Vector2(1f, 0f), new Vector2(-210f, 84f), new Vector2(104f, 104f), ButtonKind.Secondary, () => Step(1), IconId.ChevronRight);
            _ui.Chrome.Button(_panel, "Close", null, new Vector2(1f, 1f), new Vector2(-70f, -70f), new Vector2(96f, 96f), ButtonKind.Quiet, Close, IconId.Close);

            _position = _ui.Type.Text(_panel, "Position", string.Empty, TextStyle.Label, new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(300f, 42f));
            _position.fontSize = UiSpace.MinText;
            _position.color = TypeKit.Parchment;
            _position.textWrappingMode = TextWrappingModes.NoWrap;
            _kicker = _ui.Type.Text(_panel, "Kicker", string.Empty, TextStyle.Label, top, Vector2.zero, new Vector2(860f, 40f));
            _kicker.color = UiColors.Gold;
            _kicker.fontSize = 30f;
            _kicker.textWrappingMode = TextWrappingModes.NoWrap;
            _kicker.enableAutoSizing = true;
            _kicker.fontSizeMin = 22f;
            _kicker.fontSizeMax = 30f;
            _kicker.overflowMode = TextOverflowModes.Ellipsis;
            _title = _ui.Type.Text(_panel, "Title", string.Empty, TextStyle.Heading, top, Vector2.zero, new Vector2(880f, 76f));
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 36f;
            _title.fontSizeMax = 60f;
            _title.overflowMode = TextOverflowModes.Ellipsis;
            _verbPlate = _ui.Chrome.Sprite(_panel, "VerbPlate", UiArt.Pill, top, Vector2.zero, new Vector2(300f, 56f), new Color(0.16f, 0.12f, 0.2f, 0.95f), true).rectTransform;
            _verb = _ui.Type.Text(_verbPlate, "Verb", string.Empty, TextStyle.Label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 50f));
            _verb.color = UiColors.Gold;
            _verbKeys = KeyRow.Create(_panel, "VerbKeys", 54f, LayVerb);
            _verbKeys.Rect.anchorMin = _verbKeys.Rect.anchorMax = top;
            _verb.fontSize = 30f;
            _verb.textWrappingMode = TextWrappingModes.NoWrap;
            _verb.enableAutoSizing = true;
            _verb.fontSizeMin = 20f;
            _verb.fontSizeMax = 30f;
            _verb.overflowMode = TextOverflowModes.Ellipsis;

            _body = UiKit.Stretch(_panel, "BodyHolder");
            _scroll = UiKit.Scroll(_body, "Body", new Vector4(44f, 0f, 44f, 0f), out _content);
            _ui.Chrome.Divider(_body, new Vector2(0.5f, 1f), new Vector2(0f, 6f), 640f, 0.6f);
        }

        /// <summary>Opens the entry at <paramref name="index"/> of <paramref name="list"/> (a section's entries, in order).</summary>
        public void Show(IReadOnlyList<CodexEntry> list, int index, Color tint)
        {
            if (list == null || list.Count == 0) return;
            _list = list;
            _tint = tint;
            bool wasOpen = Open;
            Open = true;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Present(Mathf.Clamp(index, 0, list.Count - 1));
            if (!wasOpen)
            {
                SheetMotion.Arrive(_root, _group, _panel);
            }
        }

        /// <summary>Shows the next (+1) or previous (-1) entry of the section, wrapping round.</summary>
        public void Step(int direction)
        {
            if (!Open || _list == null || _list.Count < 2) return;
            _ui.Play(UiCue.Click);
            int index = (Index + direction + _list.Count) % _list.Count;
            Present(index);
            if (Paper != null) Motion.Move(_paper.Rect, _paper.Rect.anchoredPosition + new Vector2(direction * 90f, 0f), _paper.Rect.anchoredPosition, 0.22f, Ease.OutCubic);
            Motion.Move(_picture, _pictureAt + new Vector2(direction * 90f, 0f), _pictureAt, 0.22f, Ease.OutCubic);
        }

        public void Close() => Close(false);

        public void Close(bool instant)
        {
            if (!Open) return;
            Open = false;
            if (_photos != null) _photos.StopLive();
            if (_live != null) _live.texture = null;
            if (_gesture != null) _gesture.enabled = false;
            if (instant) _root.gameObject.SetActive(false);
            else
            {
                _ui.Play(UiCue.Click);
                SheetMotion.Leave(_root, _group, _panel);
            }

            Closed?.Invoke();
        }

        private void Present(int index)
        {
            Index = index;
            Entry = _list[index];
            var entry = Entry;
            bool known = entry.Known;
            bool several = _list.Count > 1;
            _previous.gameObject.SetActive(several);
            _next.gameObject.SetActive(several);
            _position.gameObject.SetActive(several);
            _position.text = (index + 1) + " / " + _list.Count;

            _kicker.text = entry.Kicker ?? string.Empty;
            _title.text = entry.Name;
            _title.color = known ? TypeKit.Ivory : TypeKit.Faint;
            bool verb = known && !string.IsNullOrEmpty(entry.Verb);
            _verbPlate.gameObject.SetActive(verb);
            if (verb)
            {
                _verb.text = entry.Verb;
                _verbPlate.sizeDelta = new Vector2(Mathf.Clamp(TextPipe.Preferred(_verb, entry.Verb).x + 70f, 200f, 560f), 56f);
                _verb.rectTransform.sizeDelta = new Vector2(_verbPlate.sizeDelta.x - 30f, 50f);
            }

            float facts = FillBody(entry);
            Arrange(facts, entry.Picture.IsPhoto, verb, several);
            _verbKeys.Show(verb ? entry.Keys : null);
            ShowPicture(entry.Picture, known);
            HoldUp(entry.Page, known);
            _laidFor = _panel.rect.size;
            Showing?.Invoke(entry);
        }

        /// <summary>
        /// Shares the card out: the facts take what they need, the picture grows
        /// into what they leave (a new creature's page has little to say yet),
        /// and what is left over after that goes above and below.
        /// </summary>
        private void Arrange(float facts, bool photo, bool verb, bool several)
        {
            float foot = several ? FootBar : 30f, under = 18f + 40f + 84f + (verb ? 72f : 8f);
            float room = _panel.rect.height - PictureTop - under - foot - facts;
            _size = Mathf.Clamp(room, PictureSize, photo ? PhotoMost : PictureMost);
            float top = PictureTop + Mathf.Min(150f, Mathf.Max(0f, room - _size) * 0.35f);
            _pictureAt = new Vector2(0f, -top - _size * 0.5f);
            Motion.Kill(_picture);
            _picture.anchoredPosition = _pictureAt;
            _picture.localScale = Vector3.one * (_size / PictureSize);
            float y = top + _size + 18f;
            _kicker.rectTransform.anchoredPosition = new Vector2(0f, -y - 18f);
            y += 40f;
            _title.rectTransform.anchoredPosition = new Vector2(0f, -y - 38f);
            y += 84f;
            _verbPlate.anchoredPosition = new Vector2(0f, -y - 28f);
            _body.offsetMin = new Vector2(0f, foot);
            _body.offsetMax = new Vector2(0f, -(top + _size + under));
        }

        /// <summary>A window that changes shape while a page is open shares its card out again.</summary>
        private void LateUpdate()
        {
            if (Open && _list != null && _laidFor != _panel.rect.size) Present(Index);
        }

        private LedgerPaper _paper;

        /// <summary>The leaf itself, while a page of the ledger (or its gap) is open; else null.</summary>
        public LedgerPaper Paper => _paper != null && _paper.gameObject.activeSelf ? _paper : null;

        /// <summary>
        /// A page of the ledger is not told about, it is shown: the leaf takes
        /// the card, title, words, drawing and all, and the arrows wait under it.
        /// </summary>
        private void HoldUp(Core.Story.LedgerPage page, bool found)
        {
            bool up = page != null;
            _picture.gameObject.SetActive(!up);
            _kicker.gameObject.SetActive(!up);
            _title.gameObject.SetActive(!up);
            _body.gameObject.SetActive(!up);
            if (_paper != null) _paper.gameObject.SetActive(up);
            if (!up) return;
            if (_paper == null) _paper = LedgerPaper.Create(_ui, _panel, new Vector2(0.5f, 1f));
            const float over = 128f, under = 170f;
            var room = _panel.rect;
            float scale = Mathf.Min(1f, Mathf.Min((room.height - over - under) / LedgerPaper.Height, (room.width - 56f) / LedgerPaper.Width));
            float high = LedgerPaper.Height * scale;
            float drop = Mathf.Max(0f, (room.height - over - under - high) * 0.5f);
            _paper.Rect.localScale = Vector3.one * scale;
            _paper.Rect.anchoredPosition = new Vector2(0f, -over - drop - high * 0.5f);
            _paper.Write(page, found);
        }

        /// <summary>The verb's plate and, while keys are in use, its keys beside it, centred together.</summary>
        private void LayVerb()
        {
            if (_verbKeys == null) return;
            float room = _verbKeys.Width > 0f ? _verbKeys.Width + 14f : 0f;
            float y = _verbPlate.anchoredPosition.y;
            _verbPlate.anchoredPosition = new Vector2(-room * 0.5f, y);
            _verbKeys.Rect.anchoredPosition = new Vector2(-room * 0.5f + _verbPlate.sizeDelta.x * 0.5f + 14f, y);
        }

        private void ShowPicture(CodexPicture picture, bool known)
        {
            _live.gameObject.SetActive(false);
            if (_medallion != null) _medallion.gameObject.SetActive(false);
            if (_gesture != null) _gesture.gameObject.SetActive(false);
            if (_wrath != null) _wrath.gameObject.SetActive(false);
            if (_demo != null) _demo.gameObject.SetActive(false);
            if (_badge != null) _badge.gameObject.SetActive(false);
            if (_photos != null) _photos.StopLive();
            _pictureGlow.color = known ? _tint.WithAlpha(0.28f) : Color.clear;

            if (!known && !picture.Silhouette && (picture.Kind == CodexPictureKind.Icon || picture.Kind == CodexPictureKind.Gesture || picture.Kind == CodexPictureKind.Demo))
            {
                ShowMedallion(IconId.Lock, Palette.Hex(0x120E18), TypeKit.Faint);
                ShowBadge(picture.Badge, false);
                return;
            }

            switch (picture.Kind)
            {
                case CodexPictureKind.Gesture:
                    if (_gesture == null || _gestureKind != picture.Gesture)
                    {
                        if (_gesture != null) Destroy(_gesture.gameObject);
                        _gesture = GestureDemo.Create(_ui, _picture, new Vector2(0.5f, 0.5f), Vector2.zero, picture.Gesture, picture.Ink);
                        _gestureKind = picture.Gesture;
                        _gesture.transform.localScale = Vector3.one * (PictureSize * 0.62f / 110f);
                    }

                    _gesture.gameObject.SetActive(true);
                    _gesture.Play();
                    ShowBadge(picture.Badge, true);
                    break;

                case CodexPictureKind.Demo:
                    // Its own looping picture, moving here (the tile holds it still).
                    if (_demo == null || _demoKey != picture.DemoKey)
                    {
                        if (_demo != null) Destroy(_demo.gameObject);
                        _demo = picture.Make(_ui, _picture, PictureSize * 0.72f);
                        _demoKey = picture.DemoKey;
                    }

                    _demo.gameObject.SetActive(true);
                    _demo.enabled = true;
                    break;

                case CodexPictureKind.Wrath:
                    if (_wrath == null) _wrath = WrathPortrait.Create(_ui, _picture, new Vector2(0.5f, 0.5f), Vector2.zero, PictureSize * 0.66f);
                    _wrath.gameObject.SetActive(true);
                    break;

                case CodexPictureKind.Enemy:
                case CodexPictureKind.Heir:
                case CodexPictureKind.Gear:
                    var texture = _photos != null ? _photos.Live(PhotoSubject.Of(picture), Mathf.CeilToInt(PhotoView.PixelsOf(_live.rectTransform) * _size / PictureSize), CodexPhotos.SheetSize) : null;
                    if (texture == null)
                    {
                        ShowMedallion(picture.Icon, UiColors.ObsidianRow, known ? picture.Ink : TypeKit.Faint);
                        break;
                    }

                    _live.texture = texture;
                    _live.color = known ? Color.white : new Color(0.03f, 0.02f, 0.05f, 0.94f);
                    _live.gameObject.SetActive(true);
                    ShowBadge(picture.Badge, known);
                    break;

                default:
                    ShowMedallion(picture.Icon, picture.Face, picture.Ink);
                    ShowBadge(picture.Badge, true);
                    break;
            }
        }

        private void ShowMedallion(IconId icon, Color face, Color ink)
        {
            if (_medallion == null) _medallion = _ui.Chrome.Medallion(_picture, "Medallion", new Vector2(0.5f, 0.5f), Vector2.zero, PictureSize * 0.62f, icon, face, ink);
            _medallion.Set(icon, face, ink);
            _medallion.gameObject.SetActive(true);
        }

        private void ShowBadge(IconId? icon, bool known)
        {
            if (!icon.HasValue) return;
            const float size = 110f;
            if (_badge == null) _badge = _ui.Chrome.Medallion(_picture, "Badge", new Vector2(1f, 0f), new Vector2(-size * 0.5f, size * 0.5f), size, icon.Value, UiColors.ObsidianRow, UiColors.Gold);
            _badge.Set(icon.Value, UiColors.ObsidianRow, known ? UiColors.Gold : TypeKit.Faint);
            _badge.gameObject.SetActive(true);
            _badge.transform.SetAsLastSibling();
        }

        /// <summary>Writes the facts, the scene's button and the related pages; returns the height they take.</summary>
        private float FillBody(CodexEntry entry)
        {
            float width = _content.rect.width;
            if (width <= 1f) width = Mathf.Max(400f, _panel.rect.width - 88f);
            float y = 22f;
            int used = 0;
            foreach (var fact in entry.Facts)
            {
                var label = FactLabel(used++);
                string gold = UiColors.HexOf(fact.Sealed ? TypeKit.Faint : UiColors.Gold);
                string text = string.IsNullOrEmpty(fact.Label) ? fact.Text : "<color=#" + gold + "><b>" + fact.Label + ".</b></color>  " + fact.Text;
                label.text = text;
                label.color = fact.Sealed ? TypeKit.Faint : TypeKit.Parchment;
                label.fontStyle = fact.Sealed ? FontStyles.Italic : FontStyles.Normal;
                float height = TextPipe.Preferred(label, text, width, 0f).y + 4f;
                var rt = label.rectTransform;
                rt.sizeDelta = new Vector2(width, height);
                rt.anchoredPosition = new Vector2(0f, -y);
                y += height + 18f;
            }

            for (int i = used; i < _facts.Count; i++) _facts[i].gameObject.SetActive(false);

            if (_watch != null) _watch.gameObject.SetActive(entry.Scene.HasValue);
            if (entry.Scene.HasValue)
            {
                if (_watch == null)
                {
                    _watch = _ui.Chrome.Button(_content, "Watch", "WATCH THE SCENE", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(620f, 124f), ButtonKind.Primary, () =>
                    {
                        if (Entry != null && Entry.Scene.HasValue) Watch?.Invoke(Entry.Scene.Value);
                    });
                }

                _watch.gameObject.SetActive(true);
                ((RectTransform)_watch.transform).anchoredPosition = new Vector2(0f, -y - 76f);
                y += 160f;
            }

            // Related pages: chips that flow in rows, each opening its entry.
            int chips = 0;
            if (entry.Known && _find != null)
            {
                float x = 0f;
                bool header = false;
                foreach (var key in entry.Links)
                {
                    var target = _find(key);
                    if (target == null || !target.Known) continue;
                    if (!header)
                    {
                        if (_related == null)
                        {
                            _related = _ui.Type.Text(_content, "Related", "SEE ALSO", TextStyle.Label, new Vector2(0f, 1f), Vector2.zero, new Vector2(400f, 34f), TextAlignmentOptions.Left);
                            _related.rectTransform.pivot = new Vector2(0f, 1f);
                            _related.color = UiColors.Gold;
                            _related.fontSize = 28f;
                            _related.textWrappingMode = TextWrappingModes.NoWrap;
                        }

                        _related.gameObject.SetActive(true);
                        _related.rectTransform.anchoredPosition = new Vector2(0f, -y - 6f);
                        y += 50f;
                        header = true;
                    }

                    var chip = ChipAt(chips++);
                    chip.Key = key;
                    chip.Label.text = target.Name;
                    float chipWidth = Mathf.Min(width, Mathf.Max(150f, TextPipe.Preferred(chip.Label, target.Name).x + 64f));
                    if (x > 0f && x + chipWidth > width)
                    {
                        x = 0f;
                        y += ChipHeight + 14f;
                    }

                    chip.Rect.sizeDelta = new Vector2(chipWidth, ChipHeight);
                    chip.Label.rectTransform.sizeDelta = new Vector2(chipWidth - 40f, ChipHeight - 12f);
                    chip.Rect.anchoredPosition = new Vector2(x, -y);
                    x += chipWidth + 14f;
                }

                if (header) y += ChipHeight + 14f;
            }

            if (chips == 0 && _related != null) _related.gameObject.SetActive(false);
            for (int i = chips; i < _chips.Count; i++) _chips[i].Rect.gameObject.SetActive(false);
            _content.sizeDelta = new Vector2(0f, y + 20f);
            _content.anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;
            return y + 20f;
        }

        private TextMeshProUGUI FactLabel(int index)
        {
            while (_facts.Count <= index)
            {
                var label = _ui.Type.Text(_content, "Fact", string.Empty, TextStyle.Body, new Vector2(0f, 1f), Vector2.zero, new Vector2(400f, 40f), TextAlignmentOptions.TopLeft);
                label.rectTransform.pivot = new Vector2(0f, 1f);
                label.fontSize = BodyFont;
                label.lineSpacing = 4f;
                label.textWrappingMode = TextWrappingModes.Normal;
                _facts.Add(label);
            }

            var fact = _facts[index];
            fact.gameObject.SetActive(true);
            return fact;
        }

        private Chip ChipAt(int index)
        {
            while (_chips.Count <= index)
            {
                var rt = UiKit.Rect(_content, "Chip", new Vector2(0f, 1f), Vector2.zero, new Vector2(200f, ChipHeight), new Vector2(0f, 1f));
                var face = UiKit.Image(rt, UiArt.Pill, Palette.Hex(0x2A2240), sliced: true, raycast: true);
                var trim = _ui.Chrome.Sprite(rt, "Trim", UiArt.TrimPill, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiColors.Gold.WithAlpha(0.45f), true);
                trim.rectTransform.anchorMin = Vector2.zero;
                trim.rectTransform.anchorMax = Vector2.one;
                var label = _ui.Type.Text(rt, "Label", string.Empty, TextStyle.BodyStrong, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, ChipHeight - 12f));
                label.fontSize = 28f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.color = TypeKit.Ivory;
                var button = rt.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                var chip = new Chip { Rect = rt, Label = label, Button = button };
                button.onClick.AddListener(() =>
                {
                    _ui.Play(UiCue.Click);
                    Follow?.Invoke(chip.Key);
                });
                face.raycastTarget = true;
                _chips.Add(chip);
            }

            var c = _chips[index];
            c.Rect.gameObject.SetActive(true);
            return c;
        }

        /// <summary>Taps the related chip for <paramref name="key"/>, for tests.</summary>
        public bool PressChip(string key)
        {
            foreach (var chip in _chips)
            {
                if (chip.Key != key || !chip.Rect.gameObject.activeSelf) continue;
                chip.Button.onClick.Invoke();
                return true;
            }

            return false;
        }

        private void OnDisable()
        {
            if (Open) Close(true);
        }
    }
}
