using System;
using System.Collections.Generic;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Settings' music list: every track with its title and where it plays.
    /// Tapping a row tries the track (it plays over everything, marked by
    /// moving bars; a track not yet downloaded shows a small turning ring and
    /// the sheet stays live); tapping it again, or closing the sheet, gives the
    /// music back to what should be playing. The round HALL mark on each row
    /// chooses the Hall's music; DEFAULT (the Hall's own track) and SHUFFLE (a
    /// different track each time the Hall opens) sit above the list. Only the
    /// Hall's music is chosen here.
    /// </summary>
    public sealed class MusicSheet : MonoBehaviour
    {
        public const float CardHeight = 1600f;
        private const float RowStep = 150f;
        private const string Hint = "Tap a track to listen. The round mark plays it in the Hall.";
        private const string SilentHint = "The music is turned off. Its slider in Settings turns it up.";

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _empty;
        private TextMeshProUGUI _hint;
        private Radio _default;
        private Radio _shuffle;
        private MusicPlayer _music;
        private string _choice = string.Empty;
        private readonly List<Row> _rows = new List<Row>();

        /// <summary>The Hall's music was chosen: empty for its own track, <see cref="MusicKeys.Shuffle"/>, or a track key.</summary>
        public event Action<string> ChoiceChanged;

        public bool Open => _root.gameObject.activeSelf;

        /// <summary>The Hall's music as the sheet shows it.</summary>
        public string Choice => _choice;

        public RectTransform Card => _card;

        public ScrollRect Scroll => _scroll;

        /// <summary>The track rows, in the list's order (tests).</summary>
        public IReadOnlyList<Row> Rows => _rows;

        public static MusicSheet Create(UiContext ui, RectTransform parent)
        {
            var root = UiKit.Stretch(parent, "Music");
            var sheet = root.gameObject.AddComponent<MusicSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, sheet.Close);
            return sheet;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.72f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1000, CardHeight));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);
            var title = _ui.Type.Text(_card, "Title", "MUSIC", TextStyle.Subheading, top, new Vector2(0, -66), new Vector2(800, 64));
            _ui.Type.Gold(title, glow: false);
            title.characterSpacing = 6f;
            var by = _ui.Type.Text(_card, "By", "Music by Egecan Aktan", TextStyle.Caption, top, new Vector2(0, -121), new Vector2(800, 42));
            by.color = TypeKit.Parchment;
            by.fontSize = UiSpace.MinText;
            _ui.Chrome.Divider(_card, top, new Vector2(0, -146), 600f, 0.6f);

            var hallPlays = _ui.Type.Text(_card, "HallPlays", "IN THE HALL", TextStyle.Caption, top, new Vector2(0, -184), new Vector2(800, 42));
            hallPlays.color = UiColors.Gold;
            hallPlays.characterSpacing = 4f;
            hallPlays.fontSize = UiSpace.MinText;
            _default = Radio.Create(_ui, _card, "Default", "Default", top, new Vector2(-228, -270), new Vector2(444, 122), () => Choose(string.Empty));
            _shuffle = Radio.Create(_ui, _card, "Shuffle", "Shuffle", top, new Vector2(228, -270), new Vector2(444, 122), () => Choose(MusicKeys.Shuffle));
            var hint = _hint = _ui.Type.Text(_card, "Hint", Hint, TextStyle.Caption, top, new Vector2(0, -380), new Vector2(900, 84));
            hint.color = TypeKit.Parchment;
            hint.fontSize = UiSpace.MinText;

            // The list scrolls between the choices and DONE.
            _scroll = UiKit.Scroll(_card, "List", new Vector4(50, 196, 50, 430), out _content);
            _empty = _ui.Type.Text(_content, "Empty", "The list is still on its way.", TextStyle.Caption, top, new Vector2(0, -60), new Vector2(800, 40));
            _empty.color = TypeKit.Faint;
            _ui.Chrome.Button(_card, "Close", "DONE", new Vector2(0.5f, 0f), new Vector2(0, 92), new Vector2(520, 112), ButtonKind.Secondary, Close, IconId.Check);
        }

        /// <summary>Opens the list over Settings, with <paramref name="choice"/> marked as the Hall's music.</summary>
        public void Show(MusicPlayer music, string choice)
        {
            if (_music != null) _music.IndexRead -= Fill;
            _music = music;
            _choice = choice ?? string.Empty;
            if (_music != null) _music.IndexRead += Fill;
            Fill();
            _hint.text = _music != null && _music.TurnedOff ? SilentHint : Hint;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            FitCard();
            _scroll.verticalNormalizedPosition = 1f;
            Motion.Fade(_group, 0f, 1f, 0.2f);
            Motion.Scale(_card, 0.92f, 1f, 0.28f, Ease.OutBack);
        }

        /// <summary>Closes the list; a track being tried stops and the music goes back to what should be playing.</summary>
        public void Close()
        {
            if (!Open) return;
            _music?.EndPreview();
            _ui.Play(UiCue.Click);
            _root.gameObject.SetActive(false);
        }

        /// <summary>Tries a track, or stops trying it (tests and a tap on the row).</summary>
        public void TogglePreview(string key)
        {
            if (_music == null) return;
            if (_music.Previewing == key) _music.EndPreview();
            else _music.Preview(key);
        }

        /// <summary>Chooses the Hall's music: empty for its own track, <see cref="MusicKeys.Shuffle"/>, or a track key.</summary>
        public void Choose(string choice)
        {
            // The Hall's own track chosen from its row is the default.
            if (choice == MusicKeys.Hall) choice = string.Empty;
            choice = choice ?? string.Empty;
            _ui.Play(UiCue.Toggle);
            if (choice == _choice) return;
            _choice = choice;
            ChoiceChanged?.Invoke(choice);
        }

        private void Fill()
        {
            var tracks = new List<MusicTrack>();
            if (_music != null) tracks.AddRange(_music.Tracks);
            // The order a family meets them; a track the game does not place keeps the file's order at the end.
            var listed = new List<MusicTrack>(tracks);
            tracks.Sort((a, b) =>
            {
                int byPlace = MusicKeys.OrderOf(a.Key).CompareTo(MusicKeys.OrderOf(b.Key));
                return byPlace != 0 ? byPlace : listed.IndexOf(a).CompareTo(listed.IndexOf(b));
            });
            for (int i = 0; i < tracks.Count; i++)
            {
                if (i >= _rows.Count) _rows.Add(Row.Create(_ui, _content, this));
                _rows[i].Bind(tracks[i], -RowStep * i - 74f);
            }

            for (int i = tracks.Count; i < _rows.Count; i++) _rows[i].gameObject.SetActive(false);
            _empty.gameObject.SetActive(tracks.Count == 0);
            _content.sizeDelta = new Vector2(0, Mathf.Max(120f, tracks.Count * RowStep + 10f));
        }

        private void FitCard()
        {
            float room = ((RectTransform)_root.parent).rect.height - 60f;
            float scale = room > 0f ? Mathf.Min(1f, room / (CardHeight + 60f)) : 1f;
            _card.localScale = new Vector3(scale, scale, 1f);
        }

        private void Update()
        {
            if (_music == null) return;
            _default.Set(_choice.Length == 0);
            _shuffle.Set(_choice == MusicKeys.Shuffle);
            foreach (var row in _rows)
            {
                if (!row.gameObject.activeSelf) continue;
                string key = row.Key;
                bool chosen = _choice.Length == 0 ? key == MusicKeys.Hall : key == _choice;
                row.Show(_music.Current == key && _music.Playing, _music.IsLoading(key), _music.HasFailed(key), _music.Previewing == key, chosen);
            }
        }

        // ---------- Parts ----------

        /// <summary>A round mark with a word: on, a gold dot in a gold ring.</summary>
        public sealed class Radio : MonoBehaviour
        {
            private Image _ring;
            private Image _dot;
            private TextMeshProUGUI _label;

            public bool On { get; private set; }

            public RectTransform Rect => (RectTransform)transform;

            public static Radio Create(UiContext ui, RectTransform parent, string name, string word, Vector2 anchor, Vector2 position, Vector2 size, Action pressed)
            {
                var rt = ui.Chrome.Panel(parent, name, anchor, position, size, PanelStyle.Row);
                var radio = rt.gameObject.AddComponent<Radio>();
                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var button = rt.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hit;
                button.onClick.AddListener(() => pressed());
                bool wide = size.x > size.y * 1.6f;
                var markAt = wide ? new Vector2(56, 0) : new Vector2(0, 12);
                var markAnchor = wide ? new Vector2(0, 0.5f) : new Vector2(0.5f, 0.5f);
                radio._ring = ui.Chrome.Sprite(rt, "Ring", UiArt.RingThick, markAnchor, markAt, new Vector2(52, 52), UiColors.GoldFaint);
                radio._dot = ui.Chrome.Sprite(rt, "Dot", UiArt.Disc, markAnchor, markAt, new Vector2(26, 26), UiColors.Gold);
                radio._ring.raycastTarget = radio._dot.raycastTarget = false;
                radio._label = wide
                    ? ui.Type.Text(rt, "Word", word, TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(96 + (size.x - 120) / 2, 0), new Vector2(size.x - 120, 44), TextAlignmentOptions.Left)
                    : ui.Type.Text(rt, "Word", word, TextStyle.Caption, new Vector2(0.5f, 0.5f), new Vector2(0, -34), new Vector2(size.x - 8, 40));
                radio._label.fontSize = wide ? 32 : UiSpace.MinText;
                radio._label.raycastTarget = false;
                radio._label.textWrappingMode = TextWrappingModes.NoWrap;
                radio.Set(false);
                return radio;
            }

            public void Set(bool on)
            {
                On = on;
                _ring.color = on ? UiColors.Gold : UiColors.GoldFaint;
                _dot.enabled = on;
                _label.color = on ? UiColors.Gold : TypeKit.Parchment;
            }

            /// <summary>Presses it (tests).</summary>
            public void Press() => GetComponent<Button>().onClick.Invoke();
        }

        /// <summary>One track: listen on the left, its title and place in the middle, the Hall's mark on the right.</summary>
        public sealed class Row : MonoBehaviour
        {
            private MusicSheet _sheet;
            private RectTransform _rt;
            private Medallion _listen;
            private RectTransform _bars;
            private readonly Image[] _bar = new Image[3];
            private Image _spinner;
            private TextMeshProUGUI _title;
            private TextMeshProUGUI _place;
            private Radio _hall;
            private Image _glow;
            private string _placeText;

            public string Key { get; private set; }

            public string Title => _title.text;

            public bool Sounding { get; private set; }

            public bool Loading { get; private set; }

            public bool Failed { get; private set; }

            public bool HallChosen => _hall.On;

            public Radio HallMark => _hall;

            public TextMeshProUGUI TitleText => _title;

            public static Row Create(UiContext ui, RectTransform content, MusicSheet sheet)
            {
                var rt = ui.Chrome.Panel(content, "Track", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(880, 136), PanelStyle.Row);
                var row = rt.gameObject.AddComponent<Row>();
                row._sheet = sheet;
                row._rt = rt;
                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var button = rt.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hit;
                button.onClick.AddListener(() =>
                {
                    ui.Play(UiCue.Click);
                    sheet.TogglePreview(row.Key);
                });

                row._glow = ui.Chrome.Sprite(rt, "Playing", UiArt.Pill, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(876, 132), UiColors.Gold.WithAlpha(0.16f), true);
                row._glow.raycastTarget = false;
                var left = new Vector2(0, 0.5f);
                row._listen = ui.Chrome.Medallion(rt, "Listen", left, new Vector2(70, 0), 84, IconId.Music, Palette.Hex(0x2C2337), UiColors.Gold);
                row._bars = UiKit.Rect(rt, "Bars", left, new Vector2(70, 0), new Vector2(60, 50));
                for (int i = 0; i < row._bar.Length; i++)
                {
                    row._bar[i] = ui.Chrome.Sprite(row._bars, "Bar", UiArt.Pill, new Vector2(0.5f, 0f), new Vector2(-18 + i * 18, 0), new Vector2(12, 40), UiColors.Gold, true);
                    row._bar[i].rectTransform.pivot = new Vector2(0.5f, 0f);
                    row._bar[i].raycastTarget = false;
                }

                row._spinner = ui.Chrome.Sprite(rt, "Loading", UiArt.RingThick, left, new Vector2(70, 0), new Vector2(70, 70), UiColors.Gold);
                row._spinner.type = Image.Type.Filled;
                row._spinner.fillMethod = Image.FillMethod.Radial360;
                row._spinner.fillAmount = 0.3f;
                row._spinner.raycastTarget = false;

                row._title = ui.Type.Text(rt, "Name", "", TextStyle.BodyStrong, left, new Vector2(136 + 268, 18), new Vector2(536, 72), TextAlignmentOptions.BottomLeft);
                row._title.fontSize = 34;
                row._title.enableAutoSizing = true;
                row._title.fontSizeMin = UiSpace.MinText;
                row._title.fontSizeMax = 34;
                row._title.textWrappingMode = TextWrappingModes.Normal;
                row._title.overflowMode = TextOverflowModes.Overflow;
                row._title.maxVisibleLines = 2;
                row._title.lineSpacing = -8f;
                row._title.raycastTarget = false;
                row._place = ui.Type.Text(rt, "Place", "", TextStyle.Caption, left, new Vector2(136 + 268, -40), new Vector2(536, 40), TextAlignmentOptions.TopLeft);
                row._place.fontSize = UiSpace.MinText;
                row._place.textWrappingMode = TextWrappingModes.NoWrap;
                row._place.enableAutoSizing = true;
                row._place.fontSizeMin = 26;
                row._place.fontSizeMax = UiSpace.MinText;
                row._place.raycastTarget = false;
                row._hall = Radio.Create(ui, rt, "Hall", "HALL", new Vector2(1, 0.5f), new Vector2(-82, 0), new Vector2(128, 124), () => sheet.Choose(row.Key));
                return row;
            }

            public void Bind(MusicTrack track, float y)
            {
                gameObject.SetActive(true);
                Key = track.Key;
                _rt.anchoredPosition = new Vector2(0, y);
                _title.text = track.Title;
                _placeText = MusicKeys.PlaceOf(track.Key) ?? "Not placed in the den yet";
                _place.text = _placeText;
                Show(false, false, false, false, false);
            }

            public void Show(bool sounding, bool loading, bool failed, bool previewing, bool chosen)
            {
                Sounding = sounding;
                Loading = loading && !failed;
                Failed = failed;
                _hall.Set(chosen);
                _glow.enabled = sounding;
                _title.color = sounding ? UiColors.Gold : UiColors.Ivory;
                _bars.gameObject.SetActive(sounding && !Loading);
                _spinner.gameObject.SetActive(Loading);
                _listen.gameObject.SetActive(!sounding && !Loading);
                _place.text = failed ? "Could not load this track." : _placeText;
                _place.color = failed ? UiColors.Danger : previewing ? UiColors.Gold : TypeKit.Parchment;
                if (Loading) _spinner.rectTransform.localEulerAngles = new Vector3(0, 0, -Time.unscaledTime * 300f);
                if (sounding)
                {
                    for (int i = 0; i < _bar.Length; i++)
                    {
                        float h = 14f + 30f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * (3.1f + i * 1.3f) + i));
                        _bar[i].rectTransform.sizeDelta = new Vector2(12, h);
                    }
                }
            }
        }
    }
}
