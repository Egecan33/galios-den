using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Arranging a match for an unwed adult of the blood: three suitors from
    /// other houses, each with a face, class and age, every gene with its
    /// effect, renown (blood might for the children) and the dowry the house
    /// pays. WED pays and weds; NEW SUITORS is the Nursery's reroll. Opened
    /// from the "who goes down?" picker.
    /// </summary>
    public sealed class MatchSheet : MonoBehaviour
    {
        private const float Width = 1010f;
        private const float Height = 1720f;
        private const float RowHeight = 444f;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _wallet;
        private RectTransform _content;
        private ScrollRect _scroll;
        private CarvedButton _reroll;
        private readonly List<CarvedButton> _wed = new List<CarvedButton>();

        private Progression _family;
        private Heir _person;

        /// <summary>A match was made: the person and the spouse who joined the house.</summary>
        public event Action<Heir, Heir> Wed;

        /// <summary>The sheet was closed.</summary>
        public event Action Closed;

        public bool Open => _root.gameObject.activeSelf;

        /// <summary>Who the sheet finds a match for.</summary>
        public Heir Person => _person;

        /// <summary>The suitors shown now (tests read them).</summary>
        public IReadOnlyList<Heir> Suitors { get; private set; } = Array.Empty<Heir>();

        /// <summary>The WED button of each suitor, in order (tests press them).</summary>
        public IReadOnlyList<CarvedButton> WedButtons => _wed;

        public CarvedButton RerollButton => _reroll;

        public static MatchSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "MatchSheet");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<MatchSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, () => sheet.Close());
            return sheet;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.78f);
            var tap = scrim.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(Close);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(Width, Height));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);
            _ui.Chrome.Medallion(_card, "Rings", top, new Vector2(0, -72), 92, IconId.Rings, Palette.Hex(0x2C2337), UiColors.Gold);
            _kicker = _ui.Type.Text(_card, "Kicker", "", TextStyle.Label, top, new Vector2(0, -140), new Vector2(920, 34));
            _kicker.color = UiColors.Gold;
            _kicker.characterSpacing = 5f;
            _title = _ui.Type.Text(_card, "Title", "", TextStyle.Heading, top, new Vector2(0, -196), new Vector2(920, 70));
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 32;
            _title.fontSizeMax = 54;
            _wallet = _ui.Type.Text(_card, "Wallet", "", TextStyle.LoreItalic, top, new Vector2(0, -250), new Vector2(920, 40));
            _wallet.color = TypeKit.Parchment;
            _wallet.fontSize = 28;
            _ui.Chrome.Divider(_card, top, new Vector2(0, -286), 780f, 0.6f);

            var body = UiKit.Stretch(_card, "Body");
            body.offsetMin = new Vector2(30, 190);
            body.offsetMax = new Vector2(-30, -306);
            _scroll = UiKit.Scroll(body, "Scroll", Vector4.zero, out _content);

            _reroll = _ui.Chrome.Button(_card, "NewSuitors", "NEW SUITORS", new Vector2(0.5f, 0f), new Vector2(-236, 96), new Vector2(440, 118), ButtonKind.Secondary, CallNew, IconId.Reroll);
            _reroll.LockedTap += _ui.Deny;
            _ui.Chrome.Button(_card, "Close", "CLOSE", new Vector2(0.5f, 0f), new Vector2(236, 96), new Vector2(440, 118), ButtonKind.Secondary, Close, IconId.Close);
        }

        /// <summary>Opens the sheet for <paramref name="person"/>, who must be free to wed.</summary>
        public void Show(Progression family, Heir person)
        {
            _family = family;
            _person = person;
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            _ui.Play(UiCue.Reveal);
            Fill();
            Motion.Fade(_group, 0f, 1f, 0.22f);
            Motion.Scale(_card, 0.92f, 1f, 0.34f, Ease.OutBack);
            MagicText.On(_title).SpellIn(0.03f, true, 4f, 0.24f);
        }

        private void Fill()
        {
            var bloodline = _family.Bloodline;
            _kicker.text = "THE HOUSE OF " + Names.Upper(bloodline.FamilyName, _family.Language) + "  ·  YEAR " + bloodline.Year;
            _title.text = "A match for " + _person.Name;
            _ui.Type.Gold(_title, glow: false);
            _wallet.text = $"The house has {_family.Wallet} gold. The dowry is paid on the wedding day.";

            HeirCard.Clear(_content);
            _wed.Clear();
            Suitors = _family.Suitors(_person);
            float y = 6f;
            float width = Width - 60f - 20f;
            if (Suitors.Count == 0)
            {
                string why = FamilyWords.MatchLock(bloodline.CheckMatch(_person)) ?? "No suitors today.";
                y += HeirCard.Line(_ui, _content, why, TextStyle.BodyStrong, UiColors.Burden, y, width) + 16f;
            }

            for (int i = 0; i < Suitors.Count; i++) y = Row(i, Suitors[i], y, width);
            _content.sizeDelta = new Vector2(0, y + 16f);
            _content.anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;

            string lockReason = _family.CanCallNewSuitors
                ? null
                : _family.Manor.Level(BuildingId.Nursery) >= 2 ? "New suitors come once the years pass" : "Nursery II calls new suitors once between descents";
            _reroll.SetLocked(lockReason);
        }

        private float Row(int index, Heir suitor, float y, float width)
        {
            var bloodline = _family.Bloodline;
            var row = _ui.Chrome.Panel(_content, "Suitor" + index, new Vector2(0, 1), Vector2.zero, new Vector2(width, RowHeight), PanelStyle.Row);
            row.pivot = new Vector2(0, 1);
            row.anchorMin = row.anchorMax = new Vector2(0, 1);
            row.anchoredPosition = new Vector2(0, -y);
            var left = new Vector2(0, 1);
            var portrait = _ui.Chrome.Portrait(row, "Portrait", left, new Vector2(96, -100), 140);
            Lexicon.Paint(portrait, suitor);
            portrait.SetBadge(false);

            var name = _ui.Type.Text(row, "Name", bloodline.Called(suitor), TextStyle.Subheading, left, new Vector2(186, -26), new Vector2(width - 200f, 48), TextAlignmentOptions.TopLeft);
            name.rectTransform.pivot = new Vector2(0, 1);
            name.fontSize = 36;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 24;
            name.fontSizeMax = 36;
            _ui.Type.Solid(name, TypeKit.Ivory);
            var line = _ui.Type.Text(row, "Line", FamilyWords.SuitorLine(bloodline, suitor), TextStyle.Caption, left, new Vector2(186, -76), new Vector2(width - 200f, 32), TextAlignmentOptions.TopLeft);
            line.rectTransform.pivot = new Vector2(0, 1);
            line.fontSize = 24;
            line.color = TypeKit.Parchment;

            float x = 186f;
            var genes = suitor.Genes;
            for (int i = 0; i < genes.Count && i < 3; i++)
            {
                var gene = GeneCatalog.Get(genes[i]);
                var chip = _ui.Chrome.Chip(row, "Gene", gene.Name, Lexicon.KindIcon(gene.Kind), Lexicon.KindColor(gene.Kind), left, new Vector2(x, -130), 42f);
                chip.pivot = new Vector2(0, 0.5f);
                chip.anchoredPosition = new Vector2(x, -132);
                x += chip.sizeDelta.x + 10f;
                if (x > width - 80f) break;
            }

            if (genes.Count == 0)
            {
                var chip = _ui.Chrome.Chip(row, "Gene", "No genes", IconId.Star, TypeKit.Parchment, left, new Vector2(x, -132), 42f);
                chip.pivot = new Vector2(0, 0.5f);
                chip.anchoredPosition = new Vector2(x, -132);
            }

            var effects = new System.Text.StringBuilder();
            for (int i = 0; i < genes.Count && i < 3; i++)
            {
                if (effects.Length > 0) effects.Append('\n');
                var gene = GeneCatalog.Get(genes[i]);
                effects.Append("<b>").Append(gene.Name).Append(":</b> ").Append(gene.EffectText);
            }

            var effectText = _ui.Type.Text(row, "Effects", effects.ToString(), TextStyle.Caption, left, new Vector2(30, -166), new Vector2(width - 60f, 90), TextAlignmentOptions.TopLeft);
            effectText.rectTransform.pivot = new Vector2(0, 1);
            effectText.fontSize = 22;
            effectText.color = TypeKit.Ivory;
            effectText.enableAutoSizing = true;
            effectText.fontSizeMin = 16;
            effectText.fontSizeMax = 22;

            var renown = _ui.Type.Text(row, "Renown", FamilyWords.RenownLine(suitor), TextStyle.Caption, left, new Vector2(30, -266), new Vector2(width - 380f, 30), TextAlignmentOptions.TopLeft);
            renown.rectTransform.pivot = new Vector2(0, 1);
            renown.fontSize = 22;
            renown.color = suitor.Renown > 0 ? UiColors.Gold : TypeKit.Faint;
            renown.textWrappingMode = TextWrappingModes.NoWrap;
            renown.enableAutoSizing = true;
            renown.fontSizeMin = 15;
            renown.fontSizeMax = 22;

            // True blood or new blood, and what this match brings the children (counts of the genes shown above).
            bool home = suitor.Match == MatchKind.House;
            var kind = _ui.Type.Text(row, "Kind", FamilyWords.MatchKindWord(suitor.Match), TextStyle.Label, left, new Vector2(30, -300), new Vector2(width - 380f, 34), TextAlignmentOptions.TopLeft);
            kind.rectTransform.pivot = new Vector2(0, 1);
            kind.fontSize = 26;
            kind.color = home ? UiColors.Gold : TypeKit.Parchment;
            kind.textWrappingMode = TextWrappingModes.NoWrap;
            kind.overflowMode = TextOverflowModes.Ellipsis;
            var brings = _ui.Type.Text(row, "Brings", FamilyWords.SuitorBrings(_person, suitor), TextStyle.Caption, left, new Vector2(30, -338), new Vector2(width - 380f, 96), TextAlignmentOptions.TopLeft);
            brings.rectTransform.pivot = new Vector2(0, 1);
            brings.fontSize = 26;
            brings.color = TypeKit.Ivory;
            brings.enableAutoSizing = true;
            brings.fontSizeMin = 26;
            brings.fontSizeMax = 28;
            brings.overflowMode = TextOverflowModes.Ellipsis;

            var check = _family.CheckMatch(_person, index);
            int slot = index;
            var wed = _ui.Chrome.Button(row, "Wed", suitor.Dowry > 0 ? $"WED  ·  {suitor.Dowry}" : "WED", new Vector2(1f, 0f), new Vector2(-170, 56), new Vector2(300, 92), ButtonKind.Primary, () => Marry(slot), suitor.Dowry > 0 ? IconId.Coin : IconId.Rings);
            wed.SetLocked(FamilyWords.MatchLock(check, suitor.Dowry));
            wed.LockedTap += _ui.Deny;
            _wed.Add(wed);
            Motion.Scale(row, 0.9f, 1f, 0.3f, Ease.OutBack, 0.08f + index * 0.08f);
            return y + RowHeight + 16f;
        }

        /// <summary>Weds the suitor at <paramref name="index"/> if the house can pay; tests call it.</summary>
        public void Marry(int index)
        {
            if (_family == null || _person == null) return;
            var check = _family.CheckMatch(_person, index);
            if (check != MatchCheck.Ok)
            {
                var suitors = _family.Suitors(_person);
                _ui.Deny(FamilyWords.MatchLock(check, index >= 0 && index < suitors.Count ? suitors[index].Dowry : 0));
                return;
            }

            var spouse = _family.ArrangeMatch(_person, index);
            if (spouse == null) return;
            _ui.Play(UiCue.Wedding);
            _ui.Toast($"{_person.Name} wed {_family.Bloodline.Called(spouse)}", UiColors.Gold, high: true);
            var person = _person;
            Dismiss();
            Wed?.Invoke(person, spouse);
        }

        private void CallNew()
        {
            if (!_family.CanCallNewSuitors) return;
            _ui.Play(UiCue.Click);
            _family.CallNewSuitors();
            Fill();
        }

        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Click);
            Motion.Fade(_group, 1f, 0f, 0.16f, Ease.InCubic, 0f, true);
            Motion.ScaleTo(_card, 0.94f, 0.16f, Ease.InCubic);
            Closed?.Invoke();
        }

        /// <summary>Closes at once, without a sound.</summary>
        public void Dismiss()
        {
            if (!Open) return;
            _root.gameObject.SetActive(false);
            Closed?.Invoke();
        }
    }
}
