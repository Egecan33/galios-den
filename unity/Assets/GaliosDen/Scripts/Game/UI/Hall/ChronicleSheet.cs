using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// "Meanwhile at the manor": what the years brought while the heir was
    /// below, one line per event with its picture (a ring for a wedding, a
    /// cradle for a birth, a candle for a death), written in one after the
    /// other. Opens over the family tree after a run and from the tree's
    /// CHRONICLE button.
    /// </summary>
    public sealed class ChronicleSheet : MonoBehaviour
    {
        private const float Width = 1000f;
        private const float Height = 1380f;

        /// <summary>The card is as tall as its lines need, between this and <see cref="Height"/>: two lines do not lie in an empty page.</summary>
        private const float LeastHeight = 720f;

        /// <summary>What the card keeps above the list (picture, title, years) and below it (the button).</summary>
        private const float HeadRoom = 288f, FootRoom = 176f;
        private const float RowGap = UiSpace.M;

        /// <summary>The picture at the left of a line, and where its words begin.</summary>
        private const float Medal = 84f;
        private const float WordsX = Medal + UiSpace.M;

        /// <summary>The soft edge at the top and bottom of the list, and the room that keeps a resting line clear of it.</summary>
        private const int Soft = 56;
        private const float SoftPad = 30f;

        /// <summary>The sheet shows at most this many of the latest lines.</summary>
        public const int MostLines = 40;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _years;
        private RectTransform _content;
        private ScrollRect _scroll;
        private CarvedButton _close;

        /// <summary>The sheet was closed (the Hall shows its growth button again).</summary>
        public event Action Closed;

        public bool Open => SheetMotion.Up(_root);

        /// <summary>The family, for its lessons (the Hall sets it).</summary>
        public Progression Family { get; set; }

        /// <summary>Whether the chronicle's lesson is taught here (off for the autopilot).</summary>
        public bool LessonsOn { get; set; } = true;

        private LessonCard _lessonCard;

        /// <summary>How many lines the sheet shows now (tests read it).</summary>
        public int Lines { get; private set; }

        /// <summary>The text of every line shown, in order (tests read it).</summary>
        public IReadOnlyList<string> Texts => _texts;

        private readonly List<string> _texts = new List<string>();

        public static ChronicleSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "ChronicleSheet");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<ChronicleSheet>();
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
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.72f);
            var tap = scrim.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(Close);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(Width, Height));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);
            _ui.Chrome.Medallion(_card, "Quill", top, new Vector2(0, -74), 92, IconId.Quill, Palette.Hex(0x2C2337), UiColors.Gold);
            _title = _ui.Type.Text(_card, "Title", FamilyWords.ChronicleTitle, TextStyle.Heading, top, new Vector2(0, -170), new Vector2(900, 70));
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 34;
            _title.fontSizeMax = 54;
            _years = _ui.Type.Text(_card, "Years", "", TextStyle.LoreItalic, top, new Vector2(0, -228), new Vector2(900, 48));
            _years.color = TypeKit.Parchment;
            _ui.Chrome.Divider(_card, top, new Vector2(0, -270), 760f, 0.6f);

            var body = UiKit.Stretch(_card, "Body");
            body.offsetMin = new Vector2(UiSpace.Edge, FootRoom);
            body.offsetMax = new Vector2(-UiSpace.Edge, -HeadRoom);
            _scroll = UiKit.Scroll(body, "Scroll", Vector4.zero, out _content);
            // A long chronicle fades out at both ends instead of being cut through a line.
            _scroll.viewport.GetComponent<RectMask2D>().softness = new Vector2Int(0, Soft);
            _close = _ui.Chrome.Button(_card, "Close", "SEE THE FAMILY", new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(620, 120), ButtonKind.Primary, Close, IconId.Bloodline);
        }

        /// <summary>
        /// Shows <paramref name="events"/> (one step of years, or the whole
        /// chronicle kept this session). An empty list says the house was quiet.
        /// </summary>
        public void Show(IReadOnlyList<ChronicleEvent> events, string button = null)
        {
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            _ui.Play(UiCue.Page);
            _close.SetLabel(button ?? "SEE THE FAMILY");
            HeirCard.Clear(_content);
            _texts.Clear();

            int first = int.MaxValue, last = int.MinValue;
            if (events != null)
            {
                for (int i = Math.Max(0, events.Count - MostLines); i < events.Count; i++)
                {
                    var e = events[i];
                    first = Math.Min(first, e.Year);
                    last = Math.Max(last, e.Year);
                }
            }

            _years.text = first == int.MaxValue ? "Nothing new" : first == last ? $"Year {first} of the house" : $"Years {first} to {last} of the house";

            float y = SoftPad;
            float width = Width - UiSpace.Edge * 2f - UiSpace.S;
            int shown = 0;
            if (events == null || events.Count == 0)
            {
                y += HeirCard.Line(_ui, _content, "The house was quiet. Nothing to tell yet.", TextStyle.LoreItalic, TypeKit.Parchment, y, width) + RowGap;
            }
            else
            {
                int skip = Math.Max(0, events.Count - MostLines);
                for (int i = skip; i < events.Count; i++)
                {
                    var e = events[i];
                    y = Row(e, y, width, shown);
                    _texts.Add(e.Text);
                    shown++;
                }
            }

            Lines = shown;
            _content.sizeDelta = new Vector2(0, y + SoftPad);
            _card.sizeDelta = new Vector2(Width, Mathf.Clamp(HeadRoom + y + SoftPad + FootRoom, LeastHeight, Height));
            _content.anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;
            SheetMotion.Arrive(_root, _group, _card);
            MagicText.On(_title).SpellIn(0.03f, true, 4f, 0.24f);
            var cue = Loudest(events);
            if (cue.HasValue) StartCoroutine(PlayLater(cue.Value, 0.55f));
            if (button == null) Teach();
        }

        /// <summary>The step's most telling sound: a birth, else a wedding, else a death.</summary>
        private static UiCue? Loudest(IReadOnlyList<ChronicleEvent> events)
        {
            if (events == null) return null;
            UiCue? cue = null;
            foreach (var e in events)
            {
                if (e.Kind == ChronicleKind.Birth) return UiCue.Birth;
                if (e.Kind == ChronicleKind.Wedding) cue = UiCue.Wedding;
                else if (e.Kind == ChronicleKind.DeathOfAge && cue == null) cue = UiCue.Toll;
            }

            return cue;
        }

        private IEnumerator PlayLater(UiCue cue, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
            if (Open) _ui.Play(cue);
        }

        private void Teach()
        {
            var lesson = LessonCatalog.For(FamilyLesson.Chronicle);
            if (!LessonsOn || Family == null || Family.HasLearned(lesson)) return;
            if (_lessonCard == null) _lessonCard = LessonCard.Create(_ui);
            if (_lessonCard.Showing) return;
            Family.MarkLearned(lesson);
            StartCoroutine(_lessonCard.Show(lesson, LessonCard.AroundUi(_card, 8f)));
        }

        private float Row(ChronicleEvent e, float y, float width, int index)
        {
            var row = UiKit.Rect(_content, "Event", new Vector2(0, 1), new Vector2(0, -y), new Vector2(width, Medal), new Vector2(0, 1));
            row.anchorMin = row.anchorMax = new Vector2(0, 1);
            var group = row.gameObject.AddComponent<CanvasGroup>();
            var medal = _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 1), new Vector2(Medal * 0.5f, -Medal * 0.5f), Medal, Icon(e.Kind), Palette.Hex(0x221A2B), Tint(e.Kind));
            var kind = _ui.Type.Text(row, "Kind", FamilyWords.KindWord(e.Kind).ToUpperInvariant(), TextStyle.Label, new Vector2(0, 1), new Vector2(WordsX, 0), new Vector2(width - WordsX, 38), TextAlignmentOptions.TopLeft);
            kind.rectTransform.pivot = new Vector2(0, 1);
            kind.fontSize = UiSpace.MinText;
            kind.characterSpacing = 4f;
            kind.color = Tint(e.Kind);
            float text = HeirCard.Line(_ui, row, e.Text, TextStyle.Body, TypeKit.Ivory, 40f, width - WordsX, WordsX);
            float height = Mathf.Max(Medal, 40f + text);
            row.sizeDelta = new Vector2(width, height);
            float delay = 0.25f + Mathf.Min(index, 10) * 0.16f;
            Motion.Fade(group, 0f, 1f, 0.3f, Ease.OutCubic, delay);
            Motion.Scale((RectTransform)medal.transform, 0.3f, 1f, 0.4f, Ease.OutBack, delay);
            return y + height + RowGap;
        }

        /// <summary>The picture for each kind of event.</summary>
        public static IconId Icon(ChronicleKind kind)
        {
            switch (kind)
            {
                case ChronicleKind.Wedding: return IconId.Rings;
                case ChronicleKind.Birth: return IconId.Nursery;
                case ChronicleKind.ComingOfAge: return IconId.Descend;
                case ChronicleKind.DeathOfAge: return IconId.Candle;
                case ChronicleKind.CadetSummoned: return IconId.Bloodline;
                case ChronicleKind.LessonsBegun: return IconId.Book;
                case ChronicleKind.LessonsFinished: return IconId.Laurel;
                case ChronicleKind.LessonsCutShort: return IconId.Scroll;
                case ChronicleKind.Missed: return IconId.GearBoots;
                default: return IconId.Quill;
            }
        }

        private static Color Tint(ChronicleKind kind)
        {
            switch (kind)
            {
                case ChronicleKind.Wedding: return UiColors.Gold;
                case ChronicleKind.Birth: return UiColors.Heal;
                case ChronicleKind.ComingOfAge: return UiColors.Magic;
                case ChronicleKind.DeathOfAge: return UiColors.Parchment;
                case ChronicleKind.CadetSummoned: return UiColors.Gold;
                case ChronicleKind.LessonsBegun: return UiColors.Magic;
                case ChronicleKind.LessonsFinished: return UiColors.Gold;
                case ChronicleKind.LessonsCutShort: return UiColors.Burden;
                default: return UiColors.Parchment;
            }
        }

        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Click);
            SheetMotion.Leave(_root, _group, _card);
            Closed?.Invoke();
        }

        /// <summary>Closes at once, without a sound (the picker takes over).</summary>
        public void Dismiss()
        {
            if (!Open) return;
            _root.gameObject.SetActive(false);
        }
    }
}
