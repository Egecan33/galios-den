using System;
using System.Globalization;
using GaliosDen.Core.Locale;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The run's picture as it will be shared, and one button: SHARE where the
    /// system has a share sheet, SAVE PICTURE where it has none. The player
    /// sees all that leaves the game before anything does.
    /// </summary>
    public sealed class ShareSheet : MonoBehaviour
    {
        private const float PictureWidth = 900f;
        private const float PictureHeight = PictureWidth * RunPicture.Height / RunPicture.Width;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private RawImage _image;
        private TextMeshProUGUI _status;
        private CarvedButton _send;
        private Texture2D _picture;
        private byte[] _bytes;
        private string _name;

        public bool Open => _root.gameObject.activeSelf;

        /// <summary>The picture on show (tests); null while closed.</summary>
        public Texture2D Picture => _picture;

        public string Status => _status.text;

        public CarvedButton SendButton => _send;

        public RectTransform Card => _card;

        public static ShareSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "Share run");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<ShareSheet>();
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
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.88f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            // The picture has its own frame, so the card has none: a plain column that scales as one.
            var top = new Vector2(0.5f, 1f);
            _card = UiKit.Rect(_root, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PictureWidth, PictureHeight + 24f + 84f + 16f + 134f + 20f + 118f));
            _image = UiKit.Rect(_card, "Picture", top, new Vector2(0, -PictureHeight * 0.5f), new Vector2(PictureWidth, PictureHeight)).gameObject.AddComponent<RawImage>();
            float y = -PictureHeight - 24f;
            _status = _ui.Type.Text(_card, "Status", "", TextStyle.Caption, top, new Vector2(0, y - 42f), new Vector2(PictureWidth, 84f));
            _status.fontSize = UiSpace.MinText;
            _status.color = UiColors.Gold;
            _status.textWrappingMode = TextWrappingModes.Normal;
            y -= 84f + 16f;
            bool shares = DeviceFiles.Current.SharesPictures;
            _send = _ui.Chrome.Button(_card, "Send", shares ? "SHARE" : "SAVE PICTURE", top, new Vector2(0, y - 67f), new Vector2(640, 134), ButtonKind.Primary, Send, IconId.Share);
            y -= 134f + 20f;
            _ui.Chrome.Button(_card, "Close", "CLOSE", top, new Vector2(0, y - 59f), new Vector2(520, 118), ButtonKind.Secondary, Close, IconId.Close);
        }

        /// <summary>Shows <paramref name="picture"/>, which is the sheet's from now on.</summary>
        public void Show(Texture2D picture, string fileName)
        {
            Drop();
            _picture = picture;
            // Encoded before the button can be pressed: a browser gives its share sheet only right after a tap.
            _bytes = RunPicture.Encode(picture);
            _name = fileName;
            _image.texture = picture;
            _status.text = string.Empty;
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            float room = _root.rect.height - 60f;
            float scale = room > 0f ? Mathf.Min(1f, room / _card.sizeDelta.y) : 1f;
            _card.localScale = new Vector3(scale, scale, 1f);
            Motion.Fade(_group, 0f, 1f, 0.2f);
        }

        /// <summary>Hands the picture on, or saves it.</summary>
        public void Send()
        {
            if (!Open || _bytes == null) return;
            var words = new PageWords(Loc.T("SHARE"), Loc.T("The picture is ready."), Loc.T("SHARE"), Loc.T("CLOSE"));
            DeviceFiles.Current.SendPicture(_name, _bytes, words, answer =>
            {
                if (!Open) return;
                bool failed = answer.Result == DeviceResult.Failed;
                _status.color = failed ? UiColors.Danger : UiColors.Gold;
                if (failed) _status.text = "The picture could not be saved.";
                else if (answer.Result == DeviceResult.Done) _status.text = Loc.Format("The picture is saved: {file}", ("file", Place(answer.Text.Length > 0 ? answer.Text : _name)));
                else if (answer.Result == DeviceResult.Shared && answer.Text.Length > 0) _status.text = "A copy is in the phone's Pictures folder.";
            });
        }

        /// <summary>A path as a person writes it: the home folder as "~".</summary>
        private static string Place(string path)
        {
            string home = Environment.GetEnvironmentVariable("HOME");
            return !string.IsNullOrEmpty(home) && path.StartsWith(home + "/", StringComparison.Ordinal) ? "~" + path.Substring(home.Length) : path;
        }

        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Click);
            _root.gameObject.SetActive(false);
            Drop();
        }

        private void Drop()
        {
            _bytes = null;
            if (_image != null) _image.texture = null;
            if (_picture != null) Destroy(_picture);
            _picture = null;
        }

        private void OnDestroy() => Drop();

        /// <summary>The name the picture's file gets: the game, the house, the floor and the year.</summary>
        public static string FileNameOf(RunPictureFacts facts) =>
            DeviceFiles.FileName(string.Format(CultureInfo.InvariantCulture, "gabalios-den-{0}-floor-{1}-year-{2}", facts.House, facts.Floor, facts.Year), ".jpg");
    }
}
