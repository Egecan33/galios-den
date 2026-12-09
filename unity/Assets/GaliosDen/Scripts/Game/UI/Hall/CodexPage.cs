using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Codex: what the family has learned. Six shelves: the guide (every
    /// rule, attack, trait and room met so far, with its gesture drawn beside
    /// it), genes, combos, heirlooms, the bestiary, where each enemy gives
    /// up more about itself every time it is met, and the den events, where
    /// each choice is written in once some heir has taken it. Unseen entries
    /// stay sealed with a hint of their kind so there is always something
    /// left to find. Den events, the later genes and combos, the senses and
    /// the later elite traits each carry a small picture.
    /// </summary>
    public sealed class CodexPage : HallPage
    {
        private enum Shelf
        {
            Guide,
            Genes,
            Combos,
            Heirlooms,
            Bestiary,
            Events,
        }

        private static readonly string[] ShelfNames = { "Guide", "Genes", "Combos", "Heirlooms", "Bestiary", "Events" };

        /// <summary>Six buttons share the sheet's width: each is as wide as its name needs.</summary>
        private static readonly float[] ShelfWidths = { 138f, 138f, 152f, 196f, 176f, 146f };

        /// <summary>Indexed by <see cref="LessonKind"/>.</summary>
        private static readonly string[] KindNames = { "BASICS", "ATTACK", "ELITE TRAIT", "ROOM", "MODE", "EVENT", "GENE" };

        /// <summary>A row's picture sits in its top right corner, where the gesture drawings are.</summary>
        private static readonly Vector2 PictureSize = new Vector2(200f, 100f);

        private const float PictureInset = 224f;

        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _count;
        private readonly CarvedButton[] _shelves = new CarvedButton[6];
        private readonly List<EntryRow> _rows = new List<EntryRow>();
        private readonly List<string> _titles = new List<string>();
        private readonly List<string> _bodies = new List<string>();
        private readonly List<string> _pictures = new List<string>();
        private Shelf _shelf = Shelf.Guide;
        private int _signature = -1;

        /// <summary>The open shelf, by its name ("Guide", "Events").</summary>
        public string OpenShelf => ShelfNames[(int)_shelf];

        /// <summary>The open shelf's entry titles, top to bottom (a sealed entry reads "Sealed ...").</summary>
        public IReadOnlyList<string> Titles => _titles;

        /// <summary>The open shelf's entry texts, in the same order.</summary>
        public IReadOnlyList<string> Bodies => _bodies;

        /// <summary>What the open shelf's pictures show: "event:TitheBowl", "gene:Gambler", "combo:Saint", "trait:Warded".</summary>
        public IReadOnlyList<string> Pictures => _pictures;

        /// <summary>The room the shelf buttons take, side to side.</summary>
        public static float ShelfRowWidth
        {
            get
            {
                float total = -ShelfGap;
                foreach (float width in ShelfWidths) total += width + ShelfGap;
                return total;
            }
        }

        private const float ShelfGap = 6f;

        protected override void Build()
        {
            float x = -ShelfRowWidth * 0.5f;
            for (int i = 0; i < _shelves.Length; i++)
            {
                var shelf = (Shelf)i;
                float width = ShelfWidths[i];
                _shelves[i] = Ui.Chrome.Button(Root, ShelfNames[i], ShelfNames[i].ToUpperInvariant(), new Vector2(0.5f, 1f), new Vector2(x + width * 0.5f, -40), new Vector2(width, 76),
                    ButtonKind.Secondary, () => Pick(shelf));
                x += width + ShelfGap;
            }

            _count = Ui.Type.Text(Root, "Count", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(900, 34));
            _count.fontSize = 25;
            _count.color = TypeKit.Parchment;
            _scroll = UiKit.Scroll(Root, "Entries", new Vector4(0, 0, 0, 136), out _content);
        }

        /// <summary>Opens a shelf by its name; false when there is none by that name.</summary>
        public bool Open(string shelf)
        {
            int index = Array.IndexOf(ShelfNames, shelf);
            if (index < 0) return false;
            Pick((Shelf)index);
            return true;
        }

        private void Pick(Shelf shelf)
        {
            if (shelf == _shelf) return;
            Ui.Play(UiCue.Tab);
            _shelf = shelf;
            _signature = -1;
            Refresh();
            Shown();
        }

        public override void Refresh()
        {
            if (Family == null) return;
            for (int i = 0; i < _shelves.Length; i++) _shelves[i].SetFace(i == (int)_shelf ? Palette.Hex(0x4A3A22) : Palette.Hex(0x2C2337));

            var codex = Family.Codex;
            int meetings = 0;
            foreach (var pair in codex.AllMeetings) meetings += pair.Value;
            int signature = (int)_shelf * 100000 + codex.Genes.Count * 1000 + codex.Combos.Count * 100 + codex.Heirlooms.Count * 10 + codex.Enemies.Count
                + codex.Lessons.Count * 7919 + meetings * 104729;
            if (signature == _signature) return;
            _signature = signature;

            foreach (var row in _rows) Destroy(row.gameObject);
            _rows.Clear();
            _titles.Clear();
            _bodies.Clear();
            _pictures.Clear();
            float y = 4f;
            switch (_shelf)
            {
                case Shelf.Guide:
                {
                    int read = 0;
                    foreach (var lesson in LessonCatalog.All)
                    {
                        bool known = Family.HasLearned(lesson);
                        if (known) read++;
                        string kind = KindNames[(int)lesson.Kind];
                        // A den event, a gene or one of the later elite traits shows its picture; every other lesson its gesture.
                        bool pictured = known && DenPicture.Has(lesson);
                        var row = Add(ref y, known ? IconId.Codex : IconId.Lock, known ? Palette.Hex(0x2A2240) : Palette.Hex(0x1A1422), known ? UiColors.Gold : TypeKit.Faint,
                            known ? lesson.Title : "Sealed " + kind.ToLowerInvariant(),
                            known ? kind + "  ·  " + lesson.Verb : kind,
                            known ? string.Join(" ", lesson.Lines) : "Meet it in the den and it is explained here.", known, pictured ? PictureInset : known ? 132f : 0f);
                        if (pictured) Pin(DenPicture.ForLesson(Ui, row.Rect, lesson, Vector2.zero, PictureSize), lesson.Id);
                        else if (known) GestureDemo.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), GestureDemo.For(lesson.Verb), UiColors.Gold);
                    }

                    _count.text = $"{read} of {LessonCatalog.All.Count} lessons learned in the den";
                    break;
                }

                case Shelf.Genes:
                {
                    int seen = 0;
                    foreach (var gene in KnownFirst(GeneCatalog.All, g => codex.HasSeen(g.Id)))
                    {
                        bool known = codex.HasSeen(gene.Id);
                        if (known) seen++;
                        var color = Lexicon.KindColor(gene.Kind);
                        bool pictured = known && DenPicture.Has(gene.Id);
                        var row = Add(ref y, known ? Lexicon.KindIcon(gene.Kind) : IconId.Lock, known ? Color.Lerp(color, Color.black, 0.55f) : Palette.Hex(0x1A1422), known ? color : TypeKit.Faint,
                            known ? gene.Name : "Unknown " + Lexicon.KindName(gene.Kind).ToLowerInvariant(),
                            Lexicon.KindName(gene.Kind).ToUpperInvariant(),
                            known ? gene.EffectText : "Born to some heir, some day.", known, pictured ? PictureInset : 0f);
                        if (pictured) Pin(DenPicture.ForGene(Ui, row.Rect, gene.Id, Vector2.zero, PictureSize), DenLessons.GeneLessonId(gene.Id));
                    }

                    _count.text = $"{seen} of {GeneCatalog.All.Count} genes seen in the family";
                    break;
                }

                case Shelf.Combos:
                {
                    int seen = 0;
                    foreach (var combo in KnownFirst(GeneComboCatalog.All, c => codex.HasSeen(c.Id)))
                    {
                        bool known = codex.HasSeen(combo.Id);
                        if (known) seen++;
                        string pair = GeneCatalog.Get(combo.Genes.First).Name + " + " + GeneCatalog.Get(combo.Genes.Second).Name;
                        bool pictured = known && DenArt.Has(combo.Id);
                        var row = Add(ref y, known ? IconId.Combo : IconId.Lock, known ? Palette.Hex(0x163C3A) : Palette.Hex(0x1A1422), known ? UiColors.Magic : TypeKit.Faint,
                            known ? combo.Name : "Sealed combo", known ? "COMBO" : string.Empty,
                            known ? pair + ": " + combo.BonusText : "Two genes in one heir make something new.", known, pictured ? PictureInset : 0f);
                        if (pictured)
                        {
                            var picture = DenPicture.Combo(Ui, row.Rect, combo.Id, new Vector2(0.5f, 0.5f), Vector2.zero, PictureSize);
                            if (picture != null) Pin(picture.Rect, picture.Subject);
                        }
                    }

                    _count.text = $"{seen} of {GeneComboCatalog.All.Count} combos found";
                    break;
                }

                case Shelf.Heirlooms:
                {
                    int found = 0;
                    foreach (var heirloom in HeirloomCatalog.All)
                    {
                        bool known = Family.Heirlooms.Has(heirloom.Id);
                        if (known) found++;
                        string boss = BossCatalog.Get(heirloom.Source).Name;
                        y = Add(y, known ? IconId.Heirloom : IconId.Lock, known ? Palette.Hex(0x4A3A22) : Palette.Hex(0x1A1422), known ? UiColors.Gold : TypeKit.Faint,
                            known ? heirloom.Name : "Sealed heirloom", "FROM " + boss.ToUpperInvariant(),
                            known ? heirloom.EffectText : $"Beat {boss} to claim it.", known);
                    }

                    _count.text = $"{found} of {HeirloomCatalog.All.Count} heirlooms in the family vault";
                    break;
                }

                case Shelf.Events:
                {
                    int met = 0;
                    foreach (var info in KnownFirst(DenEventCatalog.All, e => codex.Meetings(DenEventCatalog.Key(e.Id)) > 0))
                    {
                        int times = codex.Meetings(DenEventCatalog.Key(info.Id));
                        bool known = times > 0;
                        if (known) met++;
                        var tint = DenArt.ColorOf(info.Id);
                        var row = Add(ref y, known ? IconId.Book : IconId.Lock, known ? Color.Lerp(tint, Color.black, 0.6f) : Palette.Hex(0x1A1422), known ? tint : TypeKit.Faint,
                            known ? info.Title : "Sealed event",
                            known ? "MET " + times + (times == 1 ? " TIME" : " TIMES") : string.Empty,
                            known ? EventText(info, codex) : "Somewhere below, the den offers a choice.", known, known ? PictureInset : 0f);
                        if (known)
                        {
                            var picture = DenPicture.Event(Ui, row.Rect, info.Id, new Vector2(0.5f, 0.5f), Vector2.zero, PictureSize);
                            Pin(picture.Rect, picture.Subject);
                        }
                    }

                    _count.text = $"{met} of {DenEventCatalog.All.Count} den events met";
                    break;
                }

                default:
                {
                    int met = 0, total = 0;
                    foreach (var enemy in EnemyCatalog.All()) y = AddEnemy(y, enemy, codex, ref met, ref total);
                    foreach (var enemy in DenRoster.NewEnemies) y = AddEnemy(y, enemy, codex, ref met, ref total);
                    _count.text = $"{met} of {total} creatures met";
                    break;
                }
            }

            _content.sizeDelta = new Vector2(0, y + 16f);
        }

        /// <summary>
        /// A den event's entry: its story, then its choices. A choice some heir
        /// has taken is written in, with what came of it (both ways when it is
        /// a gamble); the others stay blank until someone tries them.
        /// </summary>
        private static string EventText(DenEventInfo info, Codex codex)
        {
            var text = new System.Text.StringBuilder();
            foreach (var line in info.Story)
            {
                if (text.Length > 0) text.Append(' ');
                text.Append(line.Replace("{kin}", "Some delver never came back for it.").Replace("{shade}", "someone you knew"));
            }

            for (int i = 0; i < info.Choices.Count; i++)
            {
                var choice = info.Choices[i];
                text.Append('\n');
                if (codex.Meetings(DenEventCatalog.Key(info.Id, i)) <= 0)
                {
                    text.Append("<color=#6E6280><b>Choice ").Append(i + 1).Append(".</b> Nobody has tried it yet.</color>");
                    continue;
                }

                text.Append("<b>").Append(choice.Label).Append(".</b> ").Append(choice.WonText);
                if (choice.IsRisky && !string.IsNullOrEmpty(choice.LostText) && choice.LostText != choice.WonText) text.Append(" <b>Or:</b> ").Append(choice.LostText);
            }

            return text.ToString();
        }

        /// <summary>Pins a picture to the top right corner of its row and notes what it shows.</summary>
        private void Pin(RectTransform picture, string subject)
        {
            if (picture == null) return;
            picture.anchorMin = picture.anchorMax = new Vector2(1f, 1f);
            picture.pivot = new Vector2(0.5f, 0.5f);
            picture.anchoredPosition = new Vector2(-14f - PictureSize.x * 0.5f, -14f - PictureSize.y * 0.5f);
            _pictures.Add(subject);
        }

        private static List<T> KnownFirst<T>(IReadOnlyList<T> all, System.Func<T, bool> known)
        {
            var list = new List<T>(all.Count);
            foreach (var item in all) if (known(item)) list.Add(item);
            foreach (var item in all) if (!known(item)) list.Add(item);
            return list;
        }

        private float AddEnemy(float y, EnemyDefinition enemy, Codex codex, ref int met, ref int total)
        {
            total++;
            bool known = codex.HasMet(enemy.Id);
            if (known) met++;
            if (!known)
            {
                return Add(y, IconId.Lock, Palette.Hex(0x1A1422), TypeKit.Faint, "Unmet", string.Empty, "Somewhere below.", false);
            }

            // Every meeting teaches more: a family that met it before the Codex kept count still knows its face.
            int needed = CodexKnowledge.Needed(enemy);
            int meetings = Math.Max(1, codex.Meetings(CodexKnowledge.EnemyKey(enemy.Id)));
            int tier = CodexKnowledge.Tier(meetings, needed);
            var lines = new List<string>();
            foreach (var fact in CodexKnowledge.Facts(enemy, meetings))
            {
                if (fact.Known) lines.Add("<b>" + fact.Label + ".</b> " + fact.Text);
                else
                {
                    int more = CodexKnowledge.MeetingsFor(fact.Tier, needed) - meetings;
                    lines.Add("<color=#6E6280><b>" + fact.Label + ".</b> Sealed: meet it " + more + (more == 1 ? " more time" : " more times") + ".</color>");
                }
            }

            string kicker = tier >= CodexKnowledge.MaxTier ? "FULLY KNOWN" : "MET " + meetings + " OF " + needed;
            if (codex.HasMetElite(enemy.Id)) kicker = "ELITE MET  ·  " + kicker;
            return Add(y, IconId.Skull, Palette.Hex(0x3A1A1E), tier >= CodexKnowledge.MaxTier ? UiColors.Gold : UiColors.Danger, Title(enemy.Name), kicker, string.Join("\n", lines), true);
        }

        private static string Title(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            var lower = name.ToLowerInvariant();
            var chars = lower.ToCharArray();
            bool start = true;
            for (int i = 0; i < chars.Length; i++)
            {
                if (start && char.IsLetter(chars[i])) chars[i] = char.ToUpperInvariant(chars[i]);
                start = chars[i] == ' ' || chars[i] == '-';
            }

            return new string(chars);
        }

        private float Add(float y, IconId icon, Color face, Color ink, string title, string kicker, string body, bool known)
        {
            Add(ref y, icon, face, ink, title, kicker, body, known);
            return y;
        }

        private EntryRow Add(ref float y, IconId icon, Color face, Color ink, string title, string kicker, string body, bool known, float rightInset = 0f)
        {
            var row = EntryRow.Create(Ui, _content, y, icon, face, ink, title, kicker, body, rightInset);
            row.Title.color = known ? TypeKit.Ivory : TypeKit.Faint;
            if (!known)
            {
                row.Body.color = TypeKit.Faint;
                row.Body.fontStyle = FontStyles.Italic;
            }

            _rows.Add(row);
            _titles.Add(title);
            _bodies.Add(body);
            y += row.Height + 10f;
            return row;
        }

        public override void Shown()
        {
            _content.anchoredPosition = Vector2.zero;
            int n = Mathf.Min(_rows.Count, 9);
            for (int i = 0; i < n; i++) _rows[i].Enter(0.03f + i * 0.03f);
        }
    }
}
