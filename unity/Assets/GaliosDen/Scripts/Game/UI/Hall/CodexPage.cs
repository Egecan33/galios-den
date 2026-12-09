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
    /// The Codex: what the family has learned. Five shelves: the guide (every
    /// rule, attack, trait and room met so far, with its gesture drawn beside
    /// it), genes, combos, heirlooms and the bestiary, where each enemy gives
    /// up more about itself every time it is met. Unseen entries stay sealed
    /// with a hint of their kind so there is always something left to find.
    /// The secret boss is the exception: his lesson and his bestiary entry
    /// have no row until he has been met, and then both show his picture.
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
        }

        private static readonly string[] ShelfNames = { "Guide", "Genes", "Combos", "Heirlooms", "Bestiary" };
        private static readonly string[] KindNames = { "BASICS", "ATTACK", "ELITE TRAIT", "ROOM", "MODE", "GEAR", "BOSS", "FAMILY" };

        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _count;
        private readonly CarvedButton[] _shelves = new CarvedButton[5];
        private readonly List<EntryRow> _rows = new List<EntryRow>();
        private Shelf _shelf = Shelf.Guide;
        private int _signature = -1;

        protected override void Build()
        {
            float width = 196f;
            for (int i = 0; i < _shelves.Length; i++)
            {
                var shelf = (Shelf)i;
                _shelves[i] = Ui.Chrome.Button(Root, ShelfNames[i], ShelfNames[i].ToUpperInvariant(), new Vector2(0.5f, 1f), new Vector2((i - 2f) * (width + 8f), -40), new Vector2(width, 76),
                    ButtonKind.Secondary, () => Pick(shelf));
            }

            _count = Ui.Type.Text(Root, "Count", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(900, 34));
            _count.fontSize = 25;
            _count.color = TypeKit.Parchment;
            _scroll = UiKit.Scroll(Root, "Entries", new Vector4(0, 0, 0, 136), out _content);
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
            float y = 4f;
            switch (_shelf)
            {
                case Shelf.Guide:
                {
                    int read = 0;
                    var lessons = CodexKnowledge.ListedLessons(codex);
                    foreach (var lesson in lessons)
                    {
                        bool known = Family.HasLearned(lesson);
                        if (known) read++;
                        string kind = KindNames[(int)lesson.Kind];
                        var row = Add(ref y, known ? IconId.Codex : IconId.Lock, known ? Palette.Hex(0x2A2240) : Palette.Hex(0x1A1422), known ? UiColors.Gold : TypeKit.Faint,
                            known ? lesson.Title : "Sealed " + kind.ToLowerInvariant(),
                            known ? kind + "  ·  " + lesson.Verb : kind,
                            known ? string.Join(" ", lesson.Lines) : "Meet it in the den and it is explained here.", known, known ? 132f : 0f);
                        if (!known) continue;
                        // A lesson shows its gesture; the secret boss's shows him.
                        if (IsSecret(lesson.Boss)) WrathPortrait.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), 112f);
                        else if (FamilyDemo.For(lesson.Picture).HasValue) FamilyDemo.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), 110f, lesson);
                        else GestureDemo.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), GestureDemo.For(lesson.Verb), UiColors.Gold);
                    }

                    _count.text = $"{read} of {lessons.Count} lessons learned in the den";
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
                        y = Add(y, known ? Lexicon.KindIcon(gene.Kind) : IconId.Lock, known ? Color.Lerp(color, Color.black, 0.55f) : Palette.Hex(0x1A1422), known ? color : TypeKit.Faint,
                            known ? gene.Name : "Unknown " + Lexicon.KindName(gene.Kind).ToLowerInvariant(),
                            Lexicon.KindName(gene.Kind).ToUpperInvariant(),
                            known ? gene.EffectText : "Born to some heir, some day.", known);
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
                        y = Add(y, known ? IconId.Combo : IconId.Lock, known ? Palette.Hex(0x163C3A) : Palette.Hex(0x1A1422), known ? UiColors.Magic : TypeKit.Faint,
                            known ? combo.Name : "Sealed combo", known ? "COMBO" : string.Empty,
                            known ? pair + ": " + combo.BonusText : "Two genes in one heir make something new.", known);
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

        private static List<T> KnownFirst<T>(IReadOnlyList<T> all, System.Func<T, bool> known)
        {
            var list = new List<T>(all.Count);
            foreach (var item in all) if (known(item)) list.Add(item);
            foreach (var item in all) if (!known(item)) list.Add(item);
            return list;
        }

        private float AddEnemy(float y, EnemyDefinition enemy, Codex codex, ref int met, ref int total)
        {
            // The secret boss has no row, sealed or not, and no place in the count until he has been met.
            if (!CodexKnowledge.IsListed(enemy, codex)) return y;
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
            var row = Add(ref y, IconId.Skull, Palette.Hex(0x3A1A1E), tier >= CodexKnowledge.MaxTier ? UiColors.Gold : UiColors.Danger, Title(enemy.Name), kicker, string.Join("\n", lines), true);
            if (IsSecret(BossCatalog.FromEnemyId(enemy.Id)))
            {
                // The secret boss shows his face where the others show a skull.
                row.Medallion.gameObject.SetActive(false);
                WrathPortrait.Create(Ui, row.Rect, new Vector2(0f, 1f), new Vector2(66f, -64f), 100f);
            }

            return y;
        }

        private static bool IsSecret(BossId? boss) => boss.HasValue && BossCatalog.IsSecret(boss.Value);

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
