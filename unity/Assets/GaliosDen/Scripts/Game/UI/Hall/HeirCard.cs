using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The story card of one heir, opened from the tree or the Descend card:
    /// portrait, name and class, every gene with its one-line effect, the
    /// combos, the fate as an inscription and the heir's story.
    /// </summary>
    public sealed class HeirCard : MonoBehaviour
    {
        private const float Width = 1000f;
        private const float Height = 1460f;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private Portrait _portrait;
        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _class;
        private Image _classLock;
        private RectTransform _content;
        private ScrollRect _scroll;

        public bool Open => _root.gameObject.activeSelf;

        public static HeirCard Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "HeirCard");
            UiKit.SubCanvas(root, true);
            var card = root.gameObject.AddComponent<HeirCard>();
            card._ui = ui;
            card._root = root;
            card.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => card.Open, () => card.Close());
            return card;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.78f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(Width, Height));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);

            var top = new Vector2(0, 1);
            _portrait = _ui.Chrome.Portrait(_card, "Portrait", top, new Vector2(150, -150), 200);
            _kicker = _ui.Type.Text(_card, "Kicker", "", TextStyle.Label, top, new Vector2(290 + 332, -86), new Vector2(664, 36), TextAlignmentOptions.Left);
            _kicker.color = UiColors.Gold;
            _kicker.characterSpacing = 4f;
            _kicker.textWrappingMode = TextWrappingModes.NoWrap;
            _kicker.enableAutoSizing = true;
            _kicker.fontSizeMin = 26;
            _kicker.fontSizeMax = UiSpace.MinText;
            _name = _ui.Type.Text(_card, "Name", "", TextStyle.Heading, top, new Vector2(290 + 332, -146), new Vector2(664, 76), TextAlignmentOptions.Left);
            _name.textWrappingMode = TextWrappingModes.NoWrap;
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 34;
            _name.fontSizeMax = 58;
            _class = _ui.Type.Text(_card, "Class", "", TextStyle.Body, top, new Vector2(290 + 332, -206), new Vector2(664, 44), TextAlignmentOptions.Left);
            _class.fontSize = 34;
            _class.color = TypeKit.Parchment;
            _classLock = _ui.Chrome.Icon(_card, "ClassLock", IconId.Lock, top, new Vector2(290 + 19, -205), 38f, UiColors.Burden);
            _classLock.gameObject.SetActive(false);
            _ui.Chrome.Divider(_card, new Vector2(0.5f, 1f), new Vector2(0, -282), 820f, 0.6f);

            var body = UiKit.Stretch(_card, "Body");
            body.offsetMin = new Vector2(UiSpace.Edge, 170);
            body.offsetMax = new Vector2(-UiSpace.Edge, -306);
            _scroll = UiKit.Scroll(body, "Scroll", Vector4.zero, out _content);
            SoftEnds(_scroll);

            _ui.Chrome.Button(_card, "Close", "CLOSE", new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(560, 112), ButtonKind.Secondary, Close, IconId.Close);
        }

        public void Show(Heir heir, Bloodline bloodline) => Show(heir, bloodline, null);

        /// <summary>
        /// True when the card should mark the class as one the house has not
        /// bought. Only someone who married in can have one: the blood is born
        /// into the Barracks' classes. Display only; who may go down is
        /// <see cref="Bloodline.CheckSend"/>'s to say.
        /// </summary>
        public static bool ClassLocked(Heir heir, Progression family) =>
            heir != null && family != null && !family.Manor.IsUnlocked(heir.Class);

        /// <summary>
        /// The card with the living family's lines: age, kin, might, parents,
        /// spouse and children, and for someone who cannot go down, why.
        /// </summary>
        public void Show(Heir heir, Bloodline bloodline, Progression family)
        {
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            _ui.Play(UiCue.Reveal);

            Lexicon.Paint(_portrait, heir);
            bool current = bloodline != null && bloodline.Current == heir && heir.Fate == HeirFate.Alive;
            _portrait.SetGlow(HeroLooks.Crest(heir.Look), current ? 0.5f : 0.2f);
            _portrait.SetDim(heir.Fate == HeirFate.StayedHome ? 0.75f : 1f);

            string role = !heir.IsBlood ? (heir.IsAlive ? "MARRIED IN  \u00B7  CANNOT GO DOWN" : "MARRIED IN")
                : heir.Kin == Kin.Cadet && !heir.HasParent ? "CADET BRANCH"
                : heir.HasParent ? (heir.Fate == HeirFate.StayedHome ? "STAYED HOME" : heir.Descents > 0 || heir.Fate != HeirFate.Alive ? "HEIR" : "OF THE BLOOD") : "FOUNDER";
            // Someone who married in is told apart by that, not by a generation; both together ran into the name below.
            _kicker.text = heir.IsBlood || !heir.IsAlive ? "GENERATION " + Lexicon.Roman(heir.Generation) + "  ·  " + role : role;
            _name.text = heir.Title;
            _ui.Type.Gold(_name, glow: false);
            _class.text = Lexicon.ClassLine(heir);
            // Someone who married in keeps the trade they came with, which may be one the house has not bought.
            bool locked = ClassLocked(heir, family);
            _classLock.gameObject.SetActive(locked);
            _class.rectTransform.anchoredPosition = new Vector2(290 + 332 + (locked ? 25 : 0), -206);
            _class.rectTransform.sizeDelta = new Vector2(664 - (locked ? 50 : 0), 44);

            Clear(_content);
            float y = 6f;
            float width = Width - UiSpace.Edge * 2f;
            y = Section(_ui, _content, "FATE", y);
            string fateText = Lexicon.FateLine(heir, current);
            if (!current && heir.IsBlood && heir.IsAlive && heir.Fate == HeirFate.Alive && bloodline != null)
            {
                // "Waits to be chosen" said nothing a child could do.
                var send = bloodline.CheckSend(heir);
                if (send == SendCheck.TooYoung) fateText = "Growing up at the manor";
                else if (send == SendCheck.Ok) fateText = "At home, ready to go down";
            }

            var fate = Line(_ui, _content, fateText, TextStyle.LoreItalic, Lexicon.FateColor(heir), y, width);
            y += fate + 18f;
            if (bloodline != null && bloodline.SagaEndedById == heir.Id)
            {
                y += Line(_ui, _content, "Beat the First Keeper and ended the family's saga.", TextStyle.BodyStrong, UiColors.Gold, y, width) + 18f;
            }

            // Who they are comes before whose they are: the genes used to hide under the pupils' buttons.
            var rows = new PillRows(_ui, _content);
            Genes(rows, heir, bloodline, null);
            ClassRows(rows, heir, locked);
            y = rows.Place(y + 6f, width);

            if (bloodline != null && bloodline.TryGet(heir.Id, out var member) && member == heir)
            {
                y = Section(_ui, _content, "FAMILY", y + 6f);
                y += Line(_ui, _content, FamilyWords.Who(bloodline, heir), TextStyle.Caption, TypeKit.Parchment, y, width) + 10f;
                string relations = FamilyWords.Relations(bloodline, heir);
                if (relations != null) y += Line(_ui, _content, relations, TextStyle.Body, TypeKit.Ivory, y, width) + 10f;
                // Might is what the living take down; the dead keep their story instead.
                if (heir.IsBlood && heir.IsAlive) y += Line(_ui, _content, FamilyWords.MightParts(bloodline, heir), TextStyle.Caption, UiColors.Gold, y, width) + 10f;
                string reason = heir.IsAlive ? FamilyWords.SendReason(bloodline, heir) : null;
                if (reason != null) y += Line(_ui, _content, reason, TextStyle.BodyStrong, UiColors.Burden, y, width) + 10f;
                y = Choices(heir, bloodline, family, y, width);
                y += 8f;
            }

            y = Section(_ui, _content, "STORY", y + 6f);
            y += Line(_ui, _content, heir.Story(), TextStyle.Lore, TypeKit.Parchment, y, width) + 12f;
            var parent = bloodline?.ParentOf(heir);
            if (parent != null && family == null) y += Line(_ui, _content, "Child of " + parent.Title, TextStyle.Caption, TypeKit.Faint, y, width) + 12f;

            _content.sizeDelta = new Vector2(0, y + SoftEnd);
            _content.anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;

            Motion.Fade(_group, 0f, 1f, 0.2f);
            Motion.Scale(_card, 0.9f, 1f, 0.32f, Ease.OutBack);
            Motion.Scale((RectTransform)_portrait.transform, 0.6f, 1f, 0.4f, Ease.OutBack, 0.08f);
            MagicText.On(_name).SpellIn(0.03f, false, 4f, 0.24f);
        }

        /// <summary>
        /// What the family's choices left (unity/DESIGN.md, "Family choices"): the wedding and its kind,
        /// lessons given and taken, marks with their effect; and, for one who may teach, a button per pupil.
        /// </summary>
        private float Choices(Heir heir, Bloodline bloodline, Progression family, float y, float width)
        {
            string wedding = FamilyWords.WeddingLine(heir);
            if (wedding != null) y += Line(_ui, _content, wedding, TextStyle.Caption, TypeKit.Parchment, y, width) + 10f;
            foreach (string line in FamilyWords.LessonLines(bloodline, heir)) y += Line(_ui, _content, line, TextStyle.Caption, UiColors.Gold, y, width) + 10f;
            foreach (string line in FamilyWords.MarkLines(bloodline, heir)) y += Line(_ui, _content, line, TextStyle.BodyStrong, UiColors.Burden, y, width) + 10f;
            if (family == null || !heir.IsAlive || !bloodline.CanTeach(heir) || bloodline.PupilOf(heir) != null) return y;

            int shown = 0;
            foreach (var pupil in bloodline.Living)
            {
                if (family.CheckTeach(heir, pupil) != TeachCheck.Ok) continue;
                var teacher = heir;
                var button = _ui.Chrome.Button(_content, "Teach" + pupil.Id, Loc.Format("TEACH {pupil}", ("pupil", Names.Upper(pupil.Name, family.Language))), new Vector2(0.5f, 1f),
                    new Vector2(0, -y - 70f), new Vector2(width - 40f, 132), ButtonKind.Secondary, () =>
                    {
                        if (!family.Teach(teacher, pupil)) return;
                        _ui.Play(UiCue.Reveal);
                        _ui.Toast(Loc.Format("{teacher} took {pupil} as a pupil.", ("teacher", teacher.Name), ("pupil", pupil.Name)), UiColors.Gold, high: true);
                        Show(teacher, bloodline, family);
                    }, IconId.Book);
                y += 146f;
                if (++shown == 3) break;
            }

            if (shown == 0 && bloodline.PupilsOf(heir).Count == 0)
            {
                string why = bloodline.InTraining().Count >= family.TrainingPlaces ? FamilyWords.TeachLock(TeachCheck.NoRoom) : "No one young of the blood to teach yet";
                y += Line(_ui, _content, why, TextStyle.Caption, TypeKit.Faint, y, width) + 10f;
            }

            return y;
        }

        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Click);
            Motion.Fade(_group, 1f, 0f, 0.16f, Ease.InCubic, 0f, true);
            Motion.ScaleTo(_card, 0.94f, 0.16f, Ease.InCubic);
        }

        // ---------- Shared builders (the picker uses them too) ----------

        public static void Clear(RectTransform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
        }

        /// <summary>A small spaced-capitals heading with a hairline; returns the next y.</summary>
        public static float Section(UiContext ui, RectTransform content, string title, float y)
        {
            var label = ui.Type.Text(content, "Section " + title, title, TextStyle.Label, new Vector2(0, 1), new Vector2(0, -y), new Vector2(600, 34), TextAlignmentOptions.Left);
            label.rectTransform.pivot = new Vector2(0, 1);
            label.color = UiColors.Gold.WithAlpha(0.9f);
            label.fontSize = UiSpace.MinText;
            label.characterSpacing = 6f;
            return y + 50f;
        }

        /// <summary>A wrapped line of text; returns its height.</summary>
        public static float Line(UiContext ui, RectTransform content, string text, TextStyle style, Color color, float y, float width, float x = 0f)
        {
            var label = ui.Type.Text(content, "Line", text, style, new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, 40), TextAlignmentOptions.TopLeft);
            label.rectTransform.pivot = new Vector2(0, 1);
            label.color = color;
            if (style == TextStyle.Body || style == TextStyle.BodyStrong) label.fontSize = 32;
            if (style == TextStyle.Lore || style == TextStyle.LoreItalic) label.fontSize = 34;
            if (style == TextStyle.Label)
            {
                label.fontSize = UiSpace.MinText;
                label.characterSpacing = 2f;
            }

            label.rectTransform.sizeDelta = new Vector2(width, 40f);
            label.ForceMeshUpdate(true);
            float height = Mathf.Max(label.preferredHeight, TextPipe.Preferred(label, text, width, 0).y);
            label.rectTransform.sizeDelta = new Vector2(width, height);
            return height;
        }

        /// <summary>How far a list fades at its lower end; content keeps this much empty space under it.</summary>
        public const float SoftEnd = 40f;

        /// <summary>
        /// A list that goes on below its frame fades out there instead of being cut through a line of text,
        /// so it is plain there is more. The upper edge fades outside the frame: a list at rest is whole.
        /// </summary>
        public static void SoftEnds(ScrollRect scroll)
        {
            var mask = scroll.viewport.GetComponent<RectMask2D>();
            if (mask == null) return;
            mask.softness = new Vector2Int(0, (int)SoftEnd);
            mask.padding = new Vector4(0, 0, 0, -SoftEnd * 0.5f);
        }

        /// <summary>
        /// Every gene as a coloured pill with its effect beside it and, under the effect, its kind and where it
        /// came from; then the combos. <paramref name="fresh"/> marks genes this heir brought into the family
        /// first (the picker passes the codex).
        /// </summary>
        public static void Genes(PillRows rows, Heir heir, Bloodline bloodline, Codex fresh)
        {
            var genes = heir.Genes;
            rows.Section(genes.Count == 0 ? "NO GENES" : "GENES");
            if (genes.Count == 0) rows.Note("A clean slate: nothing helps, nothing hinders.", TypeKit.Parchment);
            for (int i = 0; i < genes.Count; i++)
            {
                var gene = GeneCatalog.Get(genes[i]);
                string tag = Lexicon.KindName(gene.Kind).ToUpperInvariant();
                string from = FamilyWords.Provenance(bloodline, heir, genes[i]);
                if (from != null) tag += "  ·  " + from;
                if (fresh != null && fresh.FirstSeenBy(genes[i]) == heir.Id) tag += "  ·  NEW TO THE FAMILY";
                rows.Add("Gene", gene.Name, Lexicon.KindIcon(gene.Kind), Lexicon.KindColor(gene.Kind), gene.EffectText, tag);
            }

            var combos = heir.Combos;
            if (combos.Count == 0) return;
            rows.Section("COMBOS");
            for (int i = 0; i < combos.Count; i++)
            {
                var combo = GeneComboCatalog.Get(combos[i]);
                rows.Add("Combo", combo.Name, IconId.Combo, UiColors.Magic, combo.BonusText);
            }
        }

        /// <summary>What the class does all the time and what its ability does, in the same two columns as the genes.</summary>
        public static void ClassRows(PillRows rows, Heir heir, bool locked)
        {
            var cls = heir.ClassInfo;
            rows.Section("CLASS");
            rows.Add("Class", cls.Name, locked ? IconId.Lock : Lexicon.ClassIcon(heir.Class), locked ? UiColors.Burden : UiColors.Gold, cls.PassiveText);
            rows.Add("Ability", cls.AbilityName, IconId.Focus, UiColors.Magic, cls.AbilityText);
            if (locked) rows.Note("Their own trade; the house has not opened it.", UiColors.Burden);
        }
    }

    /// <summary>
    /// The two columns of a story card: a pill on the left, what it does on the right, every effect starting at
    /// the same edge so people can be compared at a glance. A pill longer than its column (Turkish and German
    /// words) takes a line of its own with the effect under it, so words never touch a pill.
    /// </summary>
    public sealed class PillRows
    {
        private const float PillHeight = 56f;

        /// <summary>The column of the pills as shares of the card: at least this wide, so it stands still from one person to the next, and at most that.</summary>
        private const float LeastShare = 0.35f, MostShare = 0.44f;

        private struct Row
        {
            public string Section;
            public string Note;
            public RectTransform Pill;
            public string Text;
            public string Tag;
            public Color Tint;
        }

        private readonly UiContext _ui;
        private readonly RectTransform _content;
        private readonly List<Row> _rows = new List<Row>(12);

        public PillRows(UiContext ui, RectTransform content)
        {
            _ui = ui;
            _content = content;
        }

        public void Section(string title) => _rows.Add(new Row { Section = title });

        /// <summary>A line across both columns.</summary>
        public void Note(string text, Color color) => _rows.Add(new Row { Note = text, Tint = color });

        public void Add(string name, string pill, IconId icon, Color tint, string text, string tag = null)
        {
            var chip = _ui.Chrome.Chip(_content, name, pill, icon, tint, new Vector2(0, 1), Vector2.zero, PillHeight);
            chip.pivot = new Vector2(0, 1);
            _rows.Add(new Row { Pill = chip, Text = text, Tag = tag, Tint = tint });
        }

        /// <summary>Lays everything out from <paramref name="y"/> down; returns the next y.</summary>
        public float Place(float y, float width)
        {
            float most = width * MostShare;
            float column = width * LeastShare;
            foreach (var row in _rows)
            {
                if (row.Pill != null && row.Pill.sizeDelta.x <= most) column = Mathf.Max(column, row.Pill.sizeDelta.x);
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                if (row.Section != null)
                {
                    y = HeirCard.Section(_ui, _content, row.Section, i == 0 ? y : y + UiSpace.Xs);
                    continue;
                }

                if (row.Note != null)
                {
                    y += HeirCard.Line(_ui, _content, row.Note, TextStyle.Body, row.Tint, y, width) + UiSpace.M;
                    continue;
                }

                bool beside = row.Pill.sizeDelta.x <= column + 0.5f;
                row.Pill.anchoredPosition = new Vector2(0, -y);
                float x = beside ? column + UiSpace.M : 0f;
                float at = beside ? y + UiSpace.Xs : y + PillHeight + UiSpace.Xs;
                float end = at + HeirCard.Line(_ui, _content, row.Text, TextStyle.Body, TypeKit.Ivory, at, width - x, x);
                if (row.Tag != null)
                {
                    end += 4f;
                    end += HeirCard.Line(_ui, _content, row.Tag, TextStyle.Label, Color.Lerp(row.Tint, Color.white, 0.25f), end, width - x, x);
                }

                y = Mathf.Max(end, y + PillHeight) + UiSpace.M;
            }

            return y;
        }
    }
}
