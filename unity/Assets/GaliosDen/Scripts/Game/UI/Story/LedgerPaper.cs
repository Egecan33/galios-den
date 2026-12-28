using GaliosDen.Core.Locale;
using GaliosDen.Core.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A page of the ledger large enough to read: the torn leaf, her title and
    /// words in ink, the drawing under them and the number in the corner. The
    /// run summary and the Codex hold up the same one.
    /// </summary>
    public sealed class LedgerPaper : MonoBehaviour
    {
        public const float Height = 1230f, Width = Height * LedgerArt.LeafAspect;

        private static readonly Color Gap = new Color(0.07f, 0.05f, 0.1f);

        private TextMeshProUGUI _title, _words, _number;
        private UiContext _ui;
        private Image _shade, _paper, _drawing;

        public RectTransform Rect { get; private set; }

        public LedgerPage Page { get; private set; }

        public TextMeshProUGUI Title => _title;

        public TextMeshProUGUI Words => _words;

        public static LedgerPaper Create(UiContext ui, RectTransform parent, Vector2 anchor)
        {
            var size = new Vector2(Width, Height);
            var root = UiKit.Rect(parent, "Leaf", anchor, Vector2.zero, size);
            var paper = root.gameObject.AddComponent<LedgerPaper>();
            paper.Rect = root;
            paper.Build(ui, size);
            return paper;
        }

        private void Build(UiContext ui, Vector2 size)
        {
            _ui = ui;
            var centre = new Vector2(0.5f, 0.5f);
            _shade = ui.Chrome.Sprite(Rect, "Shade", LedgerArt.Leaf, centre, new Vector2(16f, -22f), size, new Color(0f, 0f, 0f, 0.55f));
            _paper = ui.Chrome.Sprite(Rect, "Paper", LedgerArt.Leaf, centre, Vector2.zero, size, Color.white);

            // Everything stands a little right of the middle: the left edge is torn.
            var top = new Vector2(0.5f, 1f);
            const float x = 24f;
            _title = ui.Type.Text(Rect, "Title", string.Empty, TextStyle.LoreItalic, top, new Vector2(x, -128f), new Vector2(780f, 90f));
            _words = ui.Type.Text(Rect, "Words", string.Empty, TextStyle.Lore, top, new Vector2(x, -490f), new Vector2(780f, 590f), TextAlignmentOptions.TopLeft);
            _drawing = ui.Chrome.Sprite(Rect, "Drawing", LedgerArt.Sketch(1), new Vector2(0.5f, 0f), new Vector2(x, 250f), new Vector2(310f, 310f), LedgerArt.Ink);
            // The story's type has no figures of its own: the number is set in the titles'.
            _number = ui.Type.Text(Rect, "Number", string.Empty, TextStyle.Heading, new Vector2(1f, 0f), new Vector2(-92f, 84f), new Vector2(110f, 66f));
            ui.Type.Solid(_number, LedgerArt.Ink);
            _number.fontSize = 40f;
            _number.characterSpacing = 0f;
        }

        private void Dress(TextMeshProUGUI label, TextStyle style, float size)
        {
            _ui.Type.Apply(label, style);
            label.textWrappingMode = label == _title ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
            label.lineSpacing = 6f;
            _ui.Type.Fit(label, size);
        }

        /// <summary>The page, or while it is missing the dark place it left with a word on when it turns up.</summary>
        public void Write(LedgerPage page, bool found)
        {
            Page = page;
            Dress(_title, found ? TextStyle.LoreItalic : TextStyle.Heading, found ? 66f : 60f);
            Dress(_words, found ? TextStyle.Lore : TextStyle.Body, found ? 52f : 40f);
            _title.fontStyle = found ? FontStyles.Bold : FontStyles.Normal;
            _title.text = found ? page.Title : Loc.Format("Page {0}", ("0", page.Number));
            _words.text = found ? page.Text : page.Hint;
            _words.alignment = found ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Top;
            _number.text = page.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _ui.Type.Solid(_title, found ? LedgerArt.Ink : TypeKit.Parchment);
            _ui.Type.Solid(_words, found ? LedgerArt.Ink : TypeKit.Parchment);
            _number.gameObject.SetActive(found);
            _shade.gameObject.SetActive(found);
            _drawing.gameObject.SetActive(found);
            _paper.color = found ? Color.white : Gap;
            _drawing.sprite = LedgerArt.Sketch(page.Number);
            _drawing.color = LedgerArt.InkOf(page.Number);
        }
    }
}
