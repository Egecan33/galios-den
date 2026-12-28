using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Art;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// "Name your house": the sheet a new family meets before anything else,
    /// and the one the Hall's house line opens later to rename it. It shows
    /// "The House of ____" with a suggestion ready, a button for another
    /// suggestion, the name itself as a field to write your own, and the
    /// languages the names come in. The one big button keeps what is on the
    /// plate, so the player can never be stuck: a suggestion is always there
    /// and a refused name falls back to the last good one. The first naming
    /// cannot be closed; a renaming closes with its cross or a tap outside.
    /// The scrim eats every tap meant for the Hall behind.
    /// </summary>
    public sealed class HouseNameSheet : MonoBehaviour
    {
        private const float NameSize = 64f;

        /// <summary>The plate, the language chips and the big button share one pair of edges.</summary>
        private const float PlateWidth = 1000f - UiSpace.Edge * 2f;

        /// <summary>A tap on the big button this soon after a refused name is not taken as "keep the old one".</summary>
        private const float RefusalGuard = 1f;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private RectTransform _plate;
        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _hint;
        private TMP_InputField _field;
        private GameObject _promptHit;
        private CarvedButton _close;
        private readonly List<CarvedButton> _chips = new List<CarvedButton>();
        private readonly List<string> _chipCodes = new List<string>();

        private Progression _family;
        private IRandom _random;
        private string _name = string.Empty;
        private bool _suggested;
        private bool _usesPrompt;
        private float _refusedAt = -100f;
        private float _editedAt = -100f;

        /// <summary>
        /// The house was named: the name as stored, and whether this was the
        /// founding (true) or a later renaming (false).
        /// </summary>
        public event Action<string, bool> Named;

        /// <summary>True from <see cref="Show"/> until the sheet is confirmed or closed.</summary>
        public bool Open { get; private set; }

        /// <summary>True for the first naming of a new house, false for a renaming.</summary>
        public bool Founding { get; private set; }

        /// <summary>The name on the plate: what the big button would keep. Always a valid house name.</summary>
        public string Suggestion => _name;

        /// <summary>The line under the plate when a typed name was refused; empty otherwise.</summary>
        public string Message { get; private set; } = string.Empty;

        /// <summary>True while the player is writing in the name field.</summary>
        public bool Typing => _field != null && _field.isFocused;

        /// <summary>The heading as shown ("NAME YOUR HOUSE" or "RENAME YOUR HOUSE").</summary>
        public string Heading => _title.text;

        /// <summary>The big button's words ("FOUND THE HOUSE" or "KEEP THIS NAME").</summary>
        public string ConfirmWords => ConfirmButton.Label.text;

        /// <summary>How many language chips the sheet offers.</summary>
        public int LanguageChips => _chips.Count;

        public CarvedButton ConfirmButton { get; private set; }

        public CarvedButton AnotherButton { get; private set; }

        public static HouseNameSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "HouseName");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<HouseNameSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, () => sheet.BackPressed());
            return sheet;
        }

        // ---------- Build ----------

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.82f);
            var outside = scrim.gameObject.AddComponent<Button>();
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(TapOutside);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1000, 1210));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);

            _kicker = _ui.Type.Text(_card, "Kicker", "A NEW BLOODLINE", TextStyle.Label, top, new Vector2(0, -68), new Vector2(640, 40));
            _kicker.color = UiColors.Gold;
            _title = _ui.Type.Text(_card, "Title", "NAME YOUR HOUSE", TextStyle.Subheading, top, new Vector2(0, -132), new Vector2(700, 64));
            _ui.Type.Gold(_title, glow: false);
            _title.characterSpacing = 6f;
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMax = 44;
            _title.fontSizeMin = UiSpace.MinText;
            _close = _ui.Chrome.Button(_card, "Close", null, new Vector2(1f, 1f), new Vector2(-UiSpace.S - UiSpace.Row * 0.5f, -UiSpace.S - UiSpace.Row * 0.5f), new Vector2(UiSpace.Row, UiSpace.Row), ButtonKind.Quiet, Close, IconId.Close);
            _ui.Chrome.Divider(_card, top, new Vector2(0, -186), 600f, 0.6f);

            var lead = _ui.Type.Text(_card, "Lead", "The House of", TextStyle.LoreItalic, top, new Vector2(0, -252), new Vector2(760, 56));
            lead.fontSize = 42;

            BuildPlate(top);

            _hint = _ui.Type.Text(_card, "Hint", string.Empty, TextStyle.Caption, top, new Vector2(0, -480), new Vector2(920, 44));
            _hint.fontSize = UiSpace.MinText;
            _hint.textWrappingMode = TextWrappingModes.NoWrap;
            _hint.enableAutoSizing = true;
            _hint.fontSizeMax = UiSpace.MinText;
            _hint.fontSizeMin = 26;

            AnotherButton = _ui.Chrome.Button(_card, "Another", "ANOTHER", top, new Vector2(0, -584), new Vector2(560, UiSpace.Row), ButtonKind.Secondary, () =>
            {
                _ui.Play(UiCue.Click);
                Another();
            }, IconId.Reroll);

            BuildLanguages(top);

            ConfirmButton = _ui.Chrome.Button(_card, "Confirm", "FOUND THE HOUSE", new Vector2(0.5f, 0f), new Vector2(0, UiSpace.L + 70f), new Vector2(PlateWidth, 140), ButtonKind.Primary, ConfirmTapped, IconId.Check);
        }

        /// <summary>The plate the name is written on: an input field, or on touch-first browsers a button that asks the page.</summary>
        private void BuildPlate(Vector2 top)
        {
            _plate = _ui.Chrome.Panel(_card, "Plate", top, new Vector2(0, -366), new Vector2(PlateWidth, 156), PanelStyle.Row);
            var line = UiKit.Rect(_plate, "Line", new Vector2(0.5f, 0.5f), new Vector2(0, -46), new Vector2(560, 3));
            UiKit.Image(line, null, UiColors.Gold.WithAlpha(0.35f));
            _ui.Chrome.Icon(_plate, "Quill", IconId.Quill, new Vector2(1f, 0.5f), new Vector2(-62, 2), 46, UiColors.Gold.WithAlpha(0.85f));

            // Built switched off, so the field wakes up with its text and viewport already in place.
            var holder = new GameObject("Field", typeof(RectTransform));
            holder.SetActive(false);
            var rect = (RectTransform)holder.transform;
            rect.SetParent(_plate, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(104, 10);
            rect.offsetMax = new Vector2(-104, -10);
            var hit = holder.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            hit.raycastTarget = true;

            var area = UiKit.Stretch(rect, "Text Area");
            area.gameObject.AddComponent<RectMask2D>();
            var text = UiKit.Stretch(area, "Text").gameObject.AddComponent<TextMeshProUGUI>();
            // The lore face, not the display one: Cinzel writes small letters as small capitals,
            // which would drop the dot of a Turkish "i".
            _ui.Type.Apply(text, TextStyle.Lore);
            TextPipe.Keep(text); // the player's own words are never translated
            text.fontSize = NameSize;
            text.color = TypeKit.Ivory;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = false;
            text.raycastTarget = false;

            _field = holder.AddComponent<TMP_InputField>();
            _field.transition = Selectable.Transition.None;
            var navigation = _field.navigation;
            navigation.mode = Navigation.Mode.None;
            _field.navigation = navigation;
            _field.targetGraphic = hit;
            _field.textViewport = area;
            _field.textComponent = text;
            _field.pointSize = NameSize;
            _field.lineType = TMP_InputField.LineType.SingleLine;
            _field.characterLimit = HouseName.MaxLength;
            _field.richText = false;
            _field.onFocusSelectAll = true;
            _field.restoreOriginalTextOnEscape = true;
            _field.customCaretColor = true;
            _field.caretColor = UiColors.Gold;
            _field.caretWidth = 3;
            _field.selectionColor = UiColors.Gold.WithAlpha(0.3f);
            _field.onValidateInput = (current, index, added) => HouseName.Allows(added) ? added : '\0';
            _field.onSelect.AddListener(_ => Say(null));
            _field.onEndEdit.AddListener(EndEdit);
            holder.SetActive(true);

            // Over the field when the page's prompt does the typing (phones and tablets in a browser).
            var prompt = UiKit.Stretch(_plate, "Prompt");
            UiKit.Image(prompt, null, new Color(0, 0, 0, 0), false, true);
            var ask = prompt.gameObject.AddComponent<Button>();
            ask.transition = Selectable.Transition.None;
            var askNavigation = ask.navigation;
            askNavigation.mode = Navigation.Mode.None;
            ask.navigation = askNavigation;
            ask.onClick.AddListener(TapName);
            _promptHit = prompt.gameObject;
            _promptHit.SetActive(false);
        }

        /// <summary>One chip per language, by its own name: the pack the names come from.</summary>
        private void BuildLanguages(Vector2 top)
        {
            var label = _ui.Type.Text(_card, "NamesIn", LanguageLabel, TextStyle.Label, top, new Vector2(0, -696), new Vector2(PlateWidth, 40));
            label.color = TypeKit.Parchment;
            label.enableAutoSizing = true;
            label.fontSizeMin = 26f;
            label.fontSizeMax = UiSpace.MinText;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            _namesIn = label;

            const int firstRow = 4;
            const float gap = UiSpace.Gap;
            const float width = (PlateWidth - gap * (firstRow - 1)) / firstRow;
            var all = Languages.All;
            for (int i = 0; i < all.Count; i++)
            {
                string code = all[i].Code;
                bool upper = i < firstRow;
                int inRow = upper ? firstRow : all.Count - firstRow;
                int column = upper ? i : i - firstRow;
                float x = (column - (inRow - 1) * 0.5f) * (width + gap);
                var chip = _ui.Chrome.Button(_card, "Language " + code, all[i].NativeName, top, new Vector2(x, upper ? -790f : -790f - UiSpace.Row - gap), new Vector2(width, UiSpace.Row), ButtonKind.Secondary, () =>
                {
                    _ui.Play(UiCue.Toggle);
                    PickLanguage(code);
                });
                chip.Label.fontSizeMax = 34f;
                TextPipe.Keep(chip.Label); // each language by its own name, whatever the text is in
                _chips.Add(chip);
                _chipCodes.Add(code);
            }
        }

        // ---------- Showing ----------

        /// <summary>
        /// Opens the sheet for <paramref name="family"/>. A founding starts on
        /// the name rolled with the family; a renaming starts on the house's
        /// own name. <paramref name="random"/> draws the other suggestions.
        /// </summary>
        public void Show(Progression family, IRandom random, bool founding)
        {
            _family = family ?? throw new ArgumentNullException(nameof(family));
            _random = random ?? SeededRandom.FromTime();
            Founding = founding;
            _name = family.Bloodline.FamilyName;
            _suggested = founding;
            _refusedAt = -100f;
            _editedAt = -100f;

            // Awake first, so the labels below lay themselves out on a live sheet.
            Open = true;
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.FirstLaunch);

            _usesPrompt = WebBridge.UsesPrompt;
            _field.interactable = !_usesPrompt;
            _promptHit.SetActive(_usesPrompt);
            _kicker.text = founding ? "A NEW BLOODLINE" : "THE FAMILY RECORD";
            _title.text = founding ? "NAME YOUR HOUSE" : "RENAME YOUR HOUSE";
            ConfirmButton.SetLabel(founding ? "FOUND THE HOUSE" : "KEEP THIS NAME");
            _close.gameObject.SetActive(!founding);
            Write(_name);
            Say(null);
            MarkLanguage();

            Motion.Fade(_group, 0f, 1f, 0.2f);
            Motion.Scale(_card, 0.9f, 1f, 0.3f, Ease.OutBack);
        }

        /// <summary>Leaves a renaming without changing the name. The first naming cannot be left this way.</summary>
        public void Close()
        {
            if (!Open || Founding) return;
            _ui.Play(UiCue.Click);
            Hide();
        }

        private void Hide()
        {
            Open = false;
            if (_field.isFocused) _field.DeactivateInputField();
            Motion.Fade(_group, 1f, 0f, 0.16f, Ease.InCubic, 0f, true);
        }

        private void TapOutside()
        {
            if (Founding) Motion.Punch(_card, 0.02f, 0.2f);
            else Close();
        }

        /// <summary>
        /// Escape or Android's back (through <see cref="BackStack"/>): leaves a renaming. The
        /// first naming cannot be left, and while the name is being typed the key is the field's.
        /// </summary>
        public void BackPressed()
        {
            if (Open && !Founding && !Typing && Time.unscaledTime - _editedAt > 0.25f) Close();
        }

        // ---------- The name ----------

        /// <summary>Puts another suggestion from the language's pack on the plate, never the one already there.</summary>
        public void Another()
        {
            if (!Open) return;
            _name = _family.SuggestHouseName(_random, _name);
            _suggested = true;
            Write(_name);
            Say(null);
            Motion.Punch(_plate, 0.04f, 0.2f);
        }

        /// <summary>
        /// The player wrote <paramref name="typed"/>. A good name goes on the
        /// plate as it will be stored (trimmed, capitalised, undrawable
        /// letters written plain) and true comes back. A bad one is refused:
        /// the plate keeps the name it had and <see cref="Message"/> says why.
        /// </summary>
        public bool Type(string typed)
        {
            if (!Open) return false;
            var check = HouseName.Clean(typed, out string name, _family.Language);
            if (check != HouseNameCheck.Ok)
            {
                Write(_name);
                Say(HouseName.Explain(check));
                _refusedAt = Time.unscaledTime;
                _ui.Play(UiCue.Deny);
                Motion.Shake(_plate, 12f, 0.34f);
                return false;
            }

            _name = name;
            _suggested = false;
            Write(_name);
            Say(null);
            return true;
        }

        /// <summary>
        /// A tap on the name where the page's prompt does the typing: asks
        /// for a name and takes the answer like <see cref="Type"/>. Cancelling
        /// the prompt changes nothing. Elsewhere it puts the caret in the field.
        /// </summary>
        public void TapName()
        {
            if (!Open) return;
            if (!WebBridge.UsesPrompt)
            {
                _field.ActivateInputField();
                return;
            }

            _ui.Play(UiCue.Click);
            string answer = WebBridge.Prompt("The House of...  (2 to 16 letters)", _name);
            if (answer != null && answer.Trim() != _name) Type(answer);
        }

        private void EndEdit(string text)
        {
            if (!Open) return;
            _editedAt = Time.unscaledTime;
            if (text != _name) Type(text);
        }

        private void Write(string name)
        {
            if (_field.text != name) _field.SetTextWithoutNotify(name);
        }

        private void Say(string message)
        {
            bool refused = !string.IsNullOrEmpty(message);
            Message = refused ? message : string.Empty;
            _hint.text = refused ? message : "Tap the name to write your own.";
            _hint.color = refused ? UiColors.Danger : TypeKit.Parchment;
            if (refused) Motion.Punch(_hint.rectTransform, 0.06f, 0.24f);
        }

        // ---------- The language ----------

        /// <summary>
        /// Chooses the language names come in (a code of <see cref="Languages"/>)
        /// and stores it on the family. A suggestion on the plate changes at
        /// once to the same place in the new language's list; a name the
        /// player wrote, or the house's own name, stays.
        /// </summary>
        public void PickLanguage(string code)
        {
            if (!Open || !Languages.IsSupported(code)) return;
            var before = _family.Names;
            _family.Language = code;
            var after = _family.Names;
            if (_suggested && !ReferenceEquals(before, after))
            {
                int place = IndexOf(before.Families, _name);
                _name = place >= 0 && place < after.Families.Count ? after.Families[place] : _family.SuggestHouseName(_random, _name);
                Write(_name);
                Motion.Punch(_plate, 0.04f, 0.2f);
            }

            Say(null);
            MarkLanguage();
        }

        private static int IndexOf(IReadOnlyList<string> names, string name)
        {
            for (int i = 0; i < names.Count; i++)
            {
                if (names[i] == name) return i;
            }

            return -1;
        }

        /// <summary>Over the chips: the language of the game and its names.</summary>
        public const string LanguageLabel = "LANGUAGE";

        /// <summary>Over the chips when the chosen language has names but no text yet (French, Italian, Portuguese).</summary>
        public const string NamesOnlyLabel = "NAMES ONLY: THE GAME IS IN ENGLISH";

        private TMPro.TextMeshProUGUI _namesIn;

        private void MarkLanguage()
        {
            string current = _family != null ? _family.Language : string.Empty;
            if (_namesIn != null) _namesIn.text = current.Length == 0 || Core.Locale.Loc.IsOffered(current) ? LanguageLabel : NamesOnlyLabel;
            for (int i = 0; i < _chips.Count; i++)
            {
                bool chosen = _chipCodes[i] == current;
                _chips[i].SetSelected(chosen);
                _chips[i].Label.color = chosen ? TypeKit.GoldTop : UiColors.Ivory;
            }
        }

        // ---------- Confirm ----------

        private void ConfirmTapped()
        {
            // The same tap that took the caret out of the field can have just refused what was written there:
            // keeping the old name on that tap would found the house on a name the player did not mean.
            if (Time.unscaledTime - _refusedAt < RefusalGuard)
            {
                _refusedAt = -100f;
                Motion.Punch(_hint.rectTransform, 0.08f, 0.24f);
                return;
            }

            Confirm();
        }

        /// <summary>The Return key: confirms, unless it has just finished the name field's own edit.</summary>
        public void KeyConfirm()
        {
            if (!Open || Typing || Time.unscaledTime - _editedAt < 0.25f) return;
            Confirm();
        }

        /// <summary>
        /// Keeps the name on the plate: the house takes it, the family saves
        /// (through its <c>Changed</c>), the sheet closes and <see cref="Named"/>
        /// tells the game. A renaming that changes nothing just closes.
        /// </summary>
        public void Confirm()
        {
            if (!Open) return;
            bool founding = Founding;
            if (!founding && _name == _family.Bloodline.FamilyName)
            {
                _ui.Play(UiCue.Click);
                Hide();
                return;
            }

            var check = _family.RenameHouse(_name);
            if (check != HouseNameCheck.Ok)
            {
                // Cannot happen with a name from Type or a pack; if it ever does, offer one that works.
                _name = _family.SuggestHouseName(_random, _name);
                _suggested = true;
                Write(_name);
                Say(HouseName.Explain(check));
                return;
            }

            _ui.Play(UiCue.Unlock);
            Hide();
            Named?.Invoke(_family.Bloodline.FamilyName, founding);
        }
    }
}
