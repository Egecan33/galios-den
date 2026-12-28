using System;
using System.Globalization;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Settings' "Save backup": the house goes out as a code or a file and
    /// comes in the same way (unity/DESIGN.md, "Moving a house"). A code read
    /// in is checked to its last heir first; then the sheet shows both houses
    /// side by side and asks. The gold button keeps the present one. The house
    /// that was replaced stays as the backup copy and can come back from here.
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

        private RectTransform _ask;
        private CanvasGroup _askGroup;
        private RectTransform _askCard;
        private HousePlate _comes;
        private HousePlate _leaves;
        private TextMeshProUGUI _askBody;
        private SaveService.BackupHouse _offered;
        private SaveService.BackupHouse _kept;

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

        public bool Open => _root.gameObject.activeSelf;

        /// <summary>True while the two houses are shown and the sheet asks.</summary>
        public bool Asking => _ask.gameObject.activeSelf;

        /// <summary>The line under the buttons: what happened, or what was wrong with a code.</summary>
        public string Status => _status.text;

        public RectTransform Card => _card;

        public RectTransform AskCard => _askCard;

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
            sheet.BuildAsk();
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
            var body = Line("Body", "A code holds the whole house: heirs, gold, gear and Codex. It opens on the web, on Android and on a Mac.", ref y, 90f, TypeKit.Parchment);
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
            _forgets = Line("Forgets", "This browser clears a game's data after a week without a visit. Keep a code, or play from the home screen.", ref y, 90f, TypeKit.Parchment);
            _forgets.gameObject.SetActive(device.Forgets);
            if (!device.Forgets) y += 90f;
            y -= 18f;
            _height = -y + 112f + 34f;
            _card.sizeDelta = new Vector2(CardWidth, _height);
            _ui.Chrome.Button(_card, "Close", "DONE", new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(520, 112), ButtonKind.Secondary, Close, IconId.Check);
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

        /// <summary>Opens the sheet over Settings.</summary>
        public void Show()
        {
            Say(string.Empty);
            Refresh();
            _ask.gameObject.SetActive(false);
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Fit(_card);
            Motion.Fade(_group, 0f, 1f, 0.2f);
            Motion.Scale(_card, _card.localScale.x * 0.92f, _card.localScale.x, 0.28f, Ease.OutBack);
        }

        private void Refresh()
        {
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
            else _root.gameObject.SetActive(false);
        }

        private void Fit(RectTransform card)
        {
            float room = ((RectTransform)_root.parent).rect.height - 60f;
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

        // ---------- In ----------

        public void PasteCode() => DeviceFiles.Current.Paste(new PageWords(
                Loc.T("PASTE CODE"), Loc.T("Paste the code of the house here."), Loc.T("PASTE"), Loc.T("CLOSE")), answer =>
        {
            if (answer.Result == DeviceResult.Done) Offer(answer.Text);
        });

        public void OpenFile() => DeviceFiles.Current.OpenText(new PageWords(
                Loc.T("OPEN FILE"), Loc.T("Choose the file your house was saved in."), Loc.T("OPEN FILE"), Loc.T("CLOSE")), answer =>
        {
            if (answer.Result == DeviceResult.Done) Offer(answer.Text);
            else if (answer.Result == DeviceResult.Failed) Say("The file could not be opened.", true);
        });

        /// <summary>A code came in: a good one is shown beside the present house, a bad one gets one sentence.</summary>
        public void Offer(string text)
        {
            if (!Open) return;
            var house = ReadCode(text);
            if (house.Problem != BackupProblem.None)
            {
                _ui.Play(UiCue.Deny);
                Say(BackupCode.Sentence(house.Problem), true);
                return;
            }

            Say(string.Empty);
            Ask(house);
        }

        // ---------- The question ----------

        private void BuildAsk()
        {
            _ask = UiKit.Stretch(_root, "Replace house");
            _askGroup = _ask.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_ask, "Scrim", 0.8f);
            var no = scrim.gameObject.AddComponent<Button>();
            no.transition = Selectable.Transition.None;
            no.onClick.AddListener(Keep);

            var top = new Vector2(0.5f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            _askCard = _ui.Chrome.Panel(_ask, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(960, 1150));
            var block = _askCard.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var title = _ui.Type.Text(_askCard, "Title", "REPLACE YOUR HOUSE?", TextStyle.Subheading, top, new Vector2(0, -78), new Vector2(860, 70));
            _ui.Type.Gold(title, glow: false);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = UiSpace.MinText;
            title.fontSizeMax = 46;
            _ui.Chrome.Divider(_askCard, top, new Vector2(0, -128), 520f, 0.6f);
            AskHeading("ComesIn", "COMES IN", -174f, UiColors.Heal);
            _comes = HousePlate.Create(_ui, _askCard, "Comes", top, new Vector2(0, -276), 860f);
            AskHeading("LeavesHere", "LEAVES", -392f, UiColors.Danger);
            _leaves = HousePlate.Create(_ui, _askCard, "Leaves", top, new Vector2(0, -494), 860f);
            _askBody = _ui.Type.Text(_askCard, "Body", "", TextStyle.Body, top, new Vector2(0, -664), new Vector2(840, 168));
            _askBody.fontSize = 32;
            _askBody.color = TypeKit.Parchment;
            _askBody.enableAutoSizing = true;
            _askBody.fontSizeMin = UiSpace.MinText;
            _askBody.fontSizeMax = 32;
            _askBody.textWrappingMode = TextWrappingModes.Normal;
            _ui.Chrome.Button(_askCard, "Replace", "REPLACE IT", bottom, new Vector2(0, 288), new Vector2(560, 122), ButtonKind.Danger, Confirm);
            _ui.Chrome.Button(_askCard, "Keep", "KEEP MY HOUSE", bottom, new Vector2(0, 124), new Vector2(640, 128), ButtonKind.Primary, Keep, IconId.Shield);
            _ask.gameObject.SetActive(false);
        }

        private void AskHeading(string name, string text, float y, Color color)
        {
            var heading = _ui.Type.Text(_askCard, name, text, TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(840, 42));
            heading.fontSize = UiSpace.MinText;
            heading.color = color;
            heading.characterSpacing = 4f;
        }

        private void Ask(SaveService.BackupHouse house)
        {
            if (house == null) return;
            _ui.Play(UiCue.Click);
            _offered = house;
            _comes.Show(house.Card);
            _leaves.Show(Present());
            _askBody.text = DescentWaits()
                ? "Your house is kept as a backup copy and can come back from this page. Its waiting descent ends here."
                : "Your house is kept as a backup copy and can come back from this page.";
            _ask.gameObject.SetActive(true);
            _ask.SetAsLastSibling();
            Fit(_askCard);
            Motion.Fade(_askGroup, 0f, 1f, 0.16f);
        }

        /// <summary>No: nothing changes.</summary>
        public void Keep()
        {
            _offered = null;
            _ask.gameObject.SetActive(false);
        }

        /// <summary>Yes: the house in the code takes this one's place, or a line says why it could not.</summary>
        public void Confirm()
        {
            var house = _offered;
            Keep();
            if (house == null) return;
            if (Replace(house))
            {
                _root.gameObject.SetActive(false);
                return;
            }

            _ui.Play(UiCue.Deny);
            Say("There is no room here to keep both houses. Nothing was changed.", true);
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
