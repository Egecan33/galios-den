using System;
using System.Collections.Generic;
using System.Globalization;
using GaliosDen.Core.Live;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Settings' "Save backup": the house goes out as a code or a file and
    /// comes in the same way (unity/DESIGN.md, "Moving a house"), and its key
    /// opens the copy saved online ("The cloud save"). A code read in, or the
    /// house a key brought, is checked to its last heir first; then the sheet
    /// shows both houses side by side and asks. The gold button keeps the
    /// present one. The house that was replaced stays as the backup copy and
    /// can come back from here.
    /// </summary>
    public sealed class BackupSheet : MonoBehaviour
    {
        private const float CardWidth = 1000f;
        private const float Inner = 900f;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private HousePlate _present;
        private TextMeshProUGUI _status;
        private TextMeshProUGUI _forgets;
        private RectTransform _keptRow;
        private TextMeshProUGUI _keptName;
        private float _height;

        private RectTransform _keyRow;
        private TextMeshProUGUI _keyText;
        private TextMeshProUGUI _keyLine;
        private GameObject _copyKey;
        private readonly List<RectTransform> _underKey = new List<RectTransform>();
        private bool _keyed = true;
        private float _nextLook;

        private HouseQuestion _question;
        private SaveService.BackupHouse _offered;
        private SaveService.BackupHouse _kept;

        // The house a key brought, while it is the one asked about; and which paste is still waiting for its answer.
        private CloudFetch _fetched;
        private int _asked;

        /// <summary>The house played now.</summary>
        public Func<HouseCard> Present { get; set; }

        /// <summary>Writes the present house as a code.</summary>
        public Func<string> WriteCode { get; set; }

        /// <summary>Reads a code and changes nothing.</summary>
        public Func<string, SaveService.BackupHouse> ReadCode { get; set; }

        /// <summary>The house in the backup copy, or null.</summary>
        public Func<SaveService.BackupHouse> KeptHouse { get; set; }

        /// <summary>A descent waits to be continued: it would end with the house that leaves.</summary>
        public Func<bool> DescentWaits { get; set; }

        /// <summary>The player said yes. False when there was no room, and nothing changed.</summary>
        public Func<SaveService.BackupHouse, bool> Replace { get; set; }

        /// <summary>The house saved online; null in a session without a server: then the page has no key.</summary>
        public CloudWatch Cloud { get; set; }

        public bool Open => SheetMotion.Up(_root);

        /// <summary>True while the two houses are shown and the sheet asks.</summary>
        public bool Asking => _question.Asking;

        /// <summary>The line under the buttons: what happened, or what was wrong with a code.</summary>
        public string Status => _status.text;

        public RectTransform Card => _card;

        public RectTransform AskCard => _question.Card;

        /// <summary>The page has a line for the house key.</summary>
        public bool ShowsKey => _keyRow.gameObject.activeSelf;

        public RectTransform KeyRow => _keyRow;

        /// <summary>The key as shown, or why there is none.</summary>
        public string KeyText => _keyText.text;

        /// <summary>The line under the key: saved online and when, or why not.</summary>
        public string KeyStatus => _keyLine.text;

        /// <summary>The line about browsers that forget; only there when this one does.</summary>
        public bool WarnsOfForgetting => _forgets.gameObject.activeSelf;

        /// <summary>The replaced house is offered back.</summary>
        public bool OffersKept => _keptRow.gameObject.activeSelf;

        public static BackupSheet Create(UiContext ui, RectTransform parent)
        {
            var root = UiKit.Stretch(parent, "Backup");
            var sheet = root.gameObject.AddComponent<BackupSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            sheet._question = HouseQuestion.Create(ui, root, "Replace house", replaces: true);
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, sheet.Close);
            return sheet;
        }

        // ---------- The sheet ----------

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.72f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            var device = DeviceFiles.Current;
            var top = new Vector2(0.5f, 1f);
            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(CardWidth, 1500));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var title = _ui.Type.Text(_card, "Title", "SAVE BACKUP", TextStyle.Subheading, top, new Vector2(0, -66), new Vector2(800, 64));
            _ui.Type.Gold(title, glow: false);
            title.characterSpacing = 6f;
            _ui.Chrome.Divider(_card, top, new Vector2(0, -114), 600f, 0.6f);

            float y = -138f;
            _present = HousePlate.Create(_ui, _card, "Present", top, new Vector2(0, y - 74f), Inner);
            y -= 148f + 18f;
            BuildKey(ref y);
            int keyed = _card.childCount;
            var body = Line("Body", "A code holds the whole house: heirs, gold, gear and Codex. It opens on the web, on Android and on a Mac.", ref y, 112f, TypeKit.Parchment);
            body.alignment = TextAlignmentOptions.Center;
            y -= 18f;
            Heading("Out", "TAKE THIS HOUSE WITH YOU", ref y);
            Pair("Copy", "COPY CODE", CopyCode, "SaveFile", "SAVE FILE", SaveFile, device.HasFiles, ButtonKind.Primary, ref y);
            y -= 26f;
            Heading("In", "BRING A HOUSE HERE", ref y);
            Pair("Paste", "PASTE CODE", PasteCode, "OpenFile", "OPEN FILE", OpenFile, device.HasFiles, ButtonKind.Secondary, ref y);
            y -= 14f;
            _status = Line("Status", "", ref y, 84f, UiColors.Gold);
            y -= 10f;

            _keptRow = _ui.Chrome.Panel(_card, "Kept", top, new Vector2(0, y - 66f), new Vector2(Inner, 132), PanelStyle.Row);
            var keptLabel = _ui.Type.Text(_keptRow, "Label", "The house here before", TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(286, 26), new Vector2(512, 42), TextAlignmentOptions.Left);
            keptLabel.fontSize = UiSpace.MinText;
            keptLabel.color = TypeKit.Parchment;
            _keptName = _ui.Type.Text(_keptRow, "Name", "", TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(286, -22), new Vector2(512, 46), TextAlignmentOptions.Left);
            OneLine(_keptName, 34);
            _ui.Chrome.Button(_keptRow, "BringBack", "BRING BACK", new Vector2(1, 0.5f), new Vector2(-180, 0), new Vector2(324, 118), ButtonKind.Secondary, () => Ask(_kept));
            y -= 132f + 16f;

            // Last, so the card can end above it in every browser that does not need it.
            _forgets = Line("Forgets", "This browser clears a game's data after a week without a visit. A code brings your house back.", ref y, 90f, TypeKit.Parchment);
            _forgets.gameObject.SetActive(device.Forgets);
            if (!device.Forgets) y += 90f;
            y -= 18f;
            _height = -y + 112f + 34f;
            _card.sizeDelta = new Vector2(CardWidth, _height);
            for (int i = keyed; i < _card.childCount; i++) _underKey.Add((RectTransform)_card.GetChild(i));
            _ui.Chrome.Button(_card, "Close", "DONE", new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(520, 112), ButtonKind.Secondary, Close, IconId.Check);
        }

        /// <summary>Height of the key's line and what it says, with the gap under them.</summary>
        private const float KeyRoom = 132f + 6f + 84f + 14f;

        private void BuildKey(ref float y)
        {
            _keyRow = _ui.Chrome.Panel(_card, "HouseKey", new Vector2(0.5f, 1f), new Vector2(0, y - 66f), new Vector2(Inner, 132), PanelStyle.Row);
            var label = _ui.Type.Text(_keyRow, "Label", "House key", TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(296, 30), new Vector2(532, 42), TextAlignmentOptions.Left);
            label.fontSize = UiSpace.MinText;
            label.color = UiColors.Gold;
            _keyText = _ui.Type.Text(_keyRow, "Key", "", TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(296, -20), new Vector2(532, 52), TextAlignmentOptions.Left);
            OneLine(_keyText, 42);
            TextPipe.Keep(_keyText);
            _copyKey = _ui.Chrome.Button(_keyRow, "CopyKey", "COPY KEY", new Vector2(1, 0.5f), new Vector2(-172, 0), new Vector2(308, 118), ButtonKind.Secondary, CopyKey).gameObject;
            y -= 132f + 6f;
            _keyLine = Line("key-status", "", ref y, 84f, TypeKit.Parchment);
            y -= 14f;
        }

        /// <summary>Shows the key and how the house stands online; without a server the page closes up over the line.</summary>
        private void RefreshKey()
        {
            bool keyed = Cloud != null;
            if (keyed != _keyed)
            {
                _keyed = keyed;
                _keyRow.gameObject.SetActive(keyed);
                _keyLine.gameObject.SetActive(keyed);
                float up = keyed ? -KeyRoom : KeyRoom;
                foreach (var part in _underKey) part.anchoredPosition += new Vector2(0, up);
                _height -= up;
                _card.sizeDelta = new Vector2(CardWidth, _height);
            }

            if (!keyed) return;
            var save = Cloud.Save;
            bool has = save.Key.Length > 0 && save.Status != CloudStatus.Off;
            _copyKey.SetActive(has);
            Set(_keyText, has ? HouseKey.Show(save.Key) : Loc.T(save.Status == CloudStatus.Off ? "Online is off" : "After the first descent"));
            Set(_keyLine, Cloud.Line());
        }

        private static void Set(TextMeshProUGUI label, string text)
        {
            if (label.text != text) label.text = text;
        }

        private void Update()
        {
            if (Cloud == null || Time.unscaledTime < _nextLook || !Open) return;
            _nextLook = Time.unscaledTime + 0.5f;
            RefreshKey();
        }

        private TextMeshProUGUI Line(string name, string text, ref float y, float height, Color color)
        {
            var line = _ui.Type.Text(_card, name, text, TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, y - height * 0.5f), new Vector2(Inner - 20f, height));
            line.fontSize = UiSpace.MinText;
            line.color = color;
            line.textWrappingMode = TextWrappingModes.Normal;
            y -= height;
            return line;
        }

        private void Heading(string name, string text, ref float y)
        {
            var heading = Line(name, text, ref y, 42f, UiColors.Gold);
            heading.characterSpacing = 4f;
            y -= 10f;
        }

        /// <summary>Two buttons of one size side by side; without files, the first alone in the middle.</summary>
        private void Pair(string firstName, string first, Action firstDo, string secondName, string second, Action secondDo, bool both, ButtonKind kind, ref float y)
        {
            const float width = 436f, height = 124f;
            var top = new Vector2(0.5f, 1f);
            var a = _ui.Chrome.Button(_card, firstName, first, top, new Vector2(both ? -(width * 0.5f + 12f) : 0f, y - height * 0.5f), new Vector2(width, height), kind, firstDo);
            if (both)
            {
                var b = _ui.Chrome.Button(_card, secondName, second, top, new Vector2(width * 0.5f + 12f, y - height * 0.5f), new Vector2(width, height), kind, secondDo);
                CarvedButton.SameSize(a, b);
            }

            y -= height;
        }

        private static void OneLine(TextMeshProUGUI text, float size)
        {
            // A house's name can come from another player's code: it is shown as it is, never read as markup.
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = UiSpace.MinText;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }

        /// <summary>Opens the sheet over Settings. A house played elsewhere that was put off is asked about again here.</summary>
        public void Show()
        {
            _asked++;
            Say(string.Empty);
            Refresh();
            _question.Dismiss();
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Fit(_root, _card);
            SheetMotion.Arrive(_root, _group, _card);
            Cloud?.Ask();
        }

        /// <summary>Gone at once: another house lives here now.</summary>
        public void CloseNow()
        {
            _asked++;
            _question.Dismiss();
            _root.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            RefreshKey();
            _present.Show(Present());
            _kept = KeptHouse();
            _keptRow.gameObject.SetActive(_kept != null);
            if (_kept != null) _keptName.text = Named(_kept.Card);
        }

        /// <summary>Closes the question first, then the sheet.</summary>
        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Click);
            if (Asking) Keep();
            else SheetMotion.Leave(_root, _group, _card);
        }

        /// <summary>Scales a card down on a short screen so all of it stays on.</summary>
        internal static void Fit(RectTransform root, RectTransform card)
        {
            float room = ((RectTransform)root.parent).rect.height - 60f;
            float scale = room > 0f ? Mathf.Min(1f, room / (card.sizeDelta.y + 60f)) : 1f;
            card.localScale = new Vector3(scale, scale, 1f);
        }

        private void Say(string text, bool bad = false)
        {
            _status.text = text ?? string.Empty;
            _status.color = bad ? UiColors.Danger : UiColors.Gold;
        }

        private static string Named(HouseCard card) => Loc.Format("The House of {house}", ("house", card.Name));

        // ---------- Out ----------

        public void CopyCode() => DeviceFiles.Current.Copy(WriteCode(), new PageWords(
                Loc.T("SAVE BACKUP"), Loc.T("This is your house's code. Copy all of it."), Loc.T("COPY CODE"), Loc.T("CLOSE")), answer =>
        {
            if (answer.Result == DeviceResult.Done) Say("The code is copied. Paste it into a note or a message to yourself.");
            else if (answer.Result == DeviceResult.Failed) Say("The code could not be copied.", true);
        });

        public void SaveFile()
        {
            var card = Present();
            // The house's name above the code, so a file found years later says what it is; lines short enough for any editor.
            var text = new System.Text.StringBuilder("Gabalio's Den\n").Append(Named(card)).Append("\n\n");
            string code = WriteCode();
            for (int i = 0; i < code.Length; i += 100) text.Append(code, i, Math.Min(100, code.Length - i)).Append('\n');
            string name = DeviceFiles.FileName("gabalios-den-" + card.Name + "-" + card.Year.ToString(CultureInfo.InvariantCulture), ".txt");
            DeviceFiles.Current.SaveText(name, text.ToString(), new PageWords(Loc.T("SAVE BACKUP"), string.Empty, string.Empty, string.Empty), answer =>
            {
                if (answer.Result == DeviceResult.Done) Say(Loc.Format("The file is saved: {file}", ("file", answer.Text.Length > 0 ? System.IO.Path.GetFileName(answer.Text) : name)));
                else if (answer.Result == DeviceResult.Failed) Say("The file could not be saved.", true);
            });
        }

        public void CopyKey()
        {
            if (Cloud == null || Cloud.Save.Key.Length == 0) return;
            DeviceFiles.Current.Copy(HouseKey.Show(Cloud.Save.Key), new PageWords(
                Loc.T("SAVE BACKUP"), Loc.T("This is your house's key. Copy all of it."), Loc.T("COPY KEY"), Loc.T("CLOSE")), answer =>
            {
                if (answer.Result == DeviceResult.Done) Say("The key is copied. Keep it somewhere safe.");
                else if (answer.Result == DeviceResult.Failed) Say("The key could not be copied.", true);
            });
        }

        // ---------- In ----------

        public void PasteCode() => DeviceFiles.Current.Paste(new PageWords(
                Loc.T("PASTE CODE"), Loc.T("Paste the code or the key of the house here."), Loc.T("PASTE"), Loc.T("CLOSE")), answer =>
        {
            if (answer.Result == DeviceResult.Done) Offer(answer.Text);
        });

        public void OpenFile() => DeviceFiles.Current.OpenText(new PageWords(
                Loc.T("OPEN FILE"), Loc.T("Choose the file your house was saved in."), Loc.T("OPEN FILE"), Loc.T("CLOSE")), answer =>
        {
            if (answer.Result == DeviceResult.Done) Offer(answer.Text);
            else if (answer.Result == DeviceResult.Failed) Say("The file could not be opened.", true);
        });

        /// <summary>A code or a key came in: a good one is shown beside the present house, a bad one gets one sentence.</summary>
        public void Offer(string text)
        {
            if (!Open) return;
            _asked++;
            var house = ReadCode(text);
            if (house.Problem == BackupProblem.NotACode && Cloud != null && HouseKey.TryRead(text, out string key)) Fetch(key);
            else Offer(house, null);
        }

        private void Offer(SaveService.BackupHouse house, CloudFetch fetched)
        {
            if (house.Problem != BackupProblem.None)
            {
                Refuse(BackupCode.Sentence(house.Problem));
                return;
            }

            Say(string.Empty);
            Ask(house, fetched);
        }

        private void Refuse(string why)
        {
            _ui.Play(UiCue.Deny);
            Say(why, true);
        }

        /// <summary>A key: the house under it is fetched first. Nothing changes until a yes.</summary>
        private void Fetch(string key)
        {
            int asked = _asked;
            Say("Looking for the house...");
            Cloud.Save.Fetch(key, answer =>
            {
                // The player has gone on to something else meanwhile.
                if (asked != _asked || !Open || Asking) return;
                switch (answer.Found)
                {
                    case CloudFound.House: Offer(ReadCode(answer.Code), answer); break;
                    case CloudFound.Own: Refuse("This is the key of the house you are in."); break;
                    case CloudFound.Nothing: Refuse("No house is saved under this key."); break;
                    case CloudFound.Off: Refuse("Online is off in Settings. Switch it on to use a key."); break;
                    default: Refuse("The server could not be reached. Try again later."); break;
                }
            });
        }

        // ---------- The question ----------

        private void Ask(SaveService.BackupHouse house, CloudFetch fetched = null)
        {
            if (house == null) return;
            _offered = house;
            _fetched = fetched;
            _question.Ask(new HouseQuestion.Words
            {
                Title = "REPLACE YOUR HOUSE?",
                Comes = "COMES IN",
                Here = "LEAVES",
                Body = DescentWaits()
                    ? "Your house is kept as a backup copy and can come back from this page. Its waiting descent ends here."
                    : "Your house is kept as a backup copy and can come back from this page.",
                Take = "REPLACE IT",
                Keep = "KEEP MY HOUSE",
            }, house.Card, Present(), false, Take, Forget, Forget);
        }

        /// <summary>No: nothing changes.</summary>
        public void Keep() => _question.Away();

        /// <summary>Yes: the other house takes this one's place, or a line says why it could not.</summary>
        public void Confirm() => _question.Take();

        private void Forget()
        {
            _offered = null;
            _fetched = null;
        }

        private void Take()
        {
            var house = _offered;
            var fetched = _fetched;
            bool back = house == _kept;
            Forget();
            if (house == null) return;
            if (Replace(house))
            {
                if (fetched != null) Cloud?.Save.Moved(fetched);
                else if (back) Cloud?.Save.BroughtBack();
                else Cloud?.Save.CameByCode();
                CloseNow();
                return;
            }

            Refuse("There is no room here to keep both houses. Nothing was changed.");
            Refresh();
        }

        /// <summary>One house as a player knows it: its name, and under it the year, the generation and the gold.</summary>
        public sealed class HousePlate : MonoBehaviour
        {
            private TextMeshProUGUI _name;
            private TextMeshProUGUI _facts;

            public string Name => _name.text;

            public string Facts => _facts.text;

            public static HousePlate Create(UiContext ui, RectTransform parent, string name, Vector2 anchor, Vector2 position, float width)
            {
                var rt = ui.Chrome.Panel(parent, name, anchor, position, new Vector2(width, 148), PanelStyle.Row);
                var plate = rt.gameObject.AddComponent<HousePlate>();
                ui.Chrome.Medallion(rt, "Icon", new Vector2(0, 0.5f), new Vector2(82, 0), 96, IconId.Manor, Palette.Hex(0x2C2337), UiColors.Gold);
                float words = width - 150f - 24f;
                var at = new Vector2(150f + words * 0.5f, 0);
                plate._name = ui.Type.Text(rt, "Name", "", TextStyle.BodyStrong, new Vector2(0, 0.5f), at + new Vector2(0, 26), new Vector2(words, 54), TextAlignmentOptions.Left);
                OneLine(plate._name, 40);
                plate._facts = ui.Type.Text(rt, "Facts", "", TextStyle.Caption, new Vector2(0, 0.5f), at + new Vector2(0, -30), new Vector2(words, 44), TextAlignmentOptions.Left);
                OneLine(plate._facts, 32);
                plate._facts.color = TypeKit.Parchment;
                return plate;
            }

            public void Show(HouseCard card)
            {
                _name.text = Named(card);
                _facts.text = Loc.Format("Year {year}  ·  Generation {generation}  ·  {gold} gold",
                    ("year", card.Year), ("generation", Lexicon.Roman(card.Generation)), ("gold", card.Gold.ToString("N0", CultureInfo.InvariantCulture)));
            }
        }
    }
}
