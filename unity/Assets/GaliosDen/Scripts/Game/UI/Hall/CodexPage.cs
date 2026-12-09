using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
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
    /// it, and every gear lesson with its moving picture), genes, combos,
    /// heirlooms, the bestiary, where each enemy gives up more about itself
    /// every time it is met, and the gear the family has held, slot by slot
    /// in its rarities' colours. Unseen entries stay sealed with a hint of
    /// their kind (gear as a dark silhouette) so there is always something
    /// left to find.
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
            Gear,
        }

        private static readonly string[] ShelfNames = { "Guide", "Genes", "Combos", "Heirlooms", "Bestiary", "Gear" };
        private static readonly string[] KindNames = { "BASICS", "ATTACK", "ELITE TRAIT", "ROOM", "MODE", "GEAR" };

        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _count;
        private readonly CarvedButton[] _shelves = new CarvedButton[6];
        private readonly List<EntryRow> _rows = new List<EntryRow>();
        private Shelf _shelf = Shelf.Guide;
        private int _signature = -1;

        protected override void Build()
        {
            // Six shelves share the row by the length of their names, so the long ones keep a readable size.
            const float row = 976f, gap = 6f, pad = 52f;
            int letters = 0;
            foreach (var name in ShelfNames) letters += name.Length;
            float per = (row - gap * (_shelves.Length - 1) - pad * _shelves.Length) / letters;
            float x = -row * 0.5f;
            for (int i = 0; i < _shelves.Length; i++)
            {
                var shelf = (Shelf)i;
                float width = pad + ShelfNames[i].Length * per;
                _shelves[i] = Ui.Chrome.Button(Root, ShelfNames[i], ShelfNames[i].ToUpperInvariant(), new Vector2(0.5f, 1f), new Vector2(x + width * 0.5f, -40), new Vector2(width, 76),
                    ButtonKind.Secondary, () => Pick(shelf));
                x += width + gap;
            }

            _count = Ui.Type.Text(Root, "Count", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(900, 34));
            _count.fontSize = 25;
            _count.color = TypeKit.Parchment;
            _scroll = UiKit.Scroll(Root, "Entries", new Vector4(0, 0, 0, 136), out _content);
        }

        /// <summary>Opens the gear shelf (tests and links from the Armory).</summary>
        public void ShowGear() => Pick(Shelf.Gear);

        /// <summary>Opens the guide, the first shelf.</summary>
        public void ShowGuide() => Pick(Shelf.Guide);

        /// <summary>The rows of the open shelf, top to bottom.</summary>
        public IReadOnlyList<EntryRow> Rows => _rows;

        /// <summary>The line that counts what the open shelf holds.</summary>
        public string CountText => _count.text;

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
                + codex.Lessons.Count * 7919 + meetings * 104729 + codex.FoundGear.Count * 15485863;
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
                    foreach (var lesson in LessonCatalog.All)
                    {
                        bool known = Family.HasLearned(lesson);
                        if (known) read++;
                        string kind = KindNames[(int)lesson.Kind];
                        // A gear lesson has its own icon and, beside it, the same moving picture its card showed.
                        bool pictured = GearDemo.TryFor(lesson, out var picture);
                        var row = Add(ref y, !known ? IconId.Lock : pictured ? GearLessonIcon(picture) : IconId.Codex, known ? Palette.Hex(0x2A2240) : Palette.Hex(0x1A1422), known ? UiColors.Gold : TypeKit.Faint,
                            known ? lesson.Title : "Sealed " + kind.ToLowerInvariant(),
                            known ? kind + "  ·  " + lesson.Verb : kind,
                            known ? string.Join(" ", lesson.Lines) : "Meet it in the den and it is explained here.", known, known ? 132f : 0f);
                        if (known && pictured) GearDemo.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-76f, -72f), 124f, picture);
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

                case Shelf.Gear:
                {
                    int found = 0, total = 0;
                    foreach (var slot in GearSlots.All)
                    {
                        foreach (var info in GearCatalog.For(slot)) y = AddGear(y, info, codex, ref found, ref total);
                    }

                    _count.text = $"{found} of {total} pieces of gear held, by slot";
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

        /// <summary>The icon of a gear lesson in the guide: what the lesson is about.</summary>
        private static IconId GearLessonIcon(GearDemo.Kind picture)
        {
            switch (picture)
            {
                case GearDemo.Kind.Drop: return IconId.Satchel;
                case GearDemo.Kind.Wear: return IconId.Armory;
                case GearDemo.Kind.Shrine: return IconId.Shrine;
                case GearDemo.Kind.Pack: return IconId.Pack;
                case GearDemo.Kind.Durability: return IconId.GearHammer;
                case GearDemo.Kind.Body: return IconId.Skull;
                default: return IconId.Candle;
            }
        }

        /// <summary>What an entry says of gear the family has never held.</summary>
        public const string UnfoundGear = "Never held. The den drops it, the shrine gives it, a pack may hold it.";

        /// <summary>
        /// One base item: its shape in the colour of the best rarity the
        /// family has held, and its five rarities, each in its own colour once
        /// held and dim until then. A base never held is a dark silhouette
        /// with no name.
        /// </summary>
        private float AddGear(float y, GearBaseInfo info, Codex codex, ref int found, ref int total)
        {
            int held = 0, best = -1;
            var rarities = new System.Text.StringBuilder();
            for (int r = 0; r < GearRarities.Count; r++)
            {
                var rarity = (GearRarity)r;
                total++;
                bool has = codex.HasFoundGear(GearItem.KeyOf(info.Id, rarity));
                if (has)
                {
                    held++;
                    found++;
                    best = r;
                }

                if (r > 0) rarities.Append("  ·  ");
                rarities.Append(has ? GearUi.Tinted(GearUi.RarityName(rarity), Color.Lerp(GearUi.RarityColor(rarity), Color.white, 0.2f)) : "<color=#5A5068>" + GearUi.RarityName(rarity) + "</color>");
            }

            string slot = GearUi.SlotName(info.Slot);
            var icon = GearUi.IconOf(info);
            if (held == 0)
            {
                var sealedRow = Add(ref y, icon, Palette.Hex(0x15101C), Palette.Hex(0x3B3348), "Unfound " + slot.ToLowerInvariant(), slot.ToUpperInvariant(), UnfoundGear, false);
                sealedRow.Kicker.color = TypeKit.Faint;
                return y;
            }

            var colour = GearUi.RarityColor((GearRarity)best);
            string body = rarities.ToString();
            if (!string.IsNullOrEmpty(info.PerkName)) body += "\n" + info.PerkName + ": " + info.PerkText;
            var row = Add(ref y, icon, Color.Lerp(colour, Color.black, 0.72f), Color.Lerp(colour, Color.white, 0.35f), info.Name, slot.ToUpperInvariant() + "  ·  " + held + " OF " + GearRarities.Count, body, true);
            row.Medallion.SetGlow(colour, 0.25f + 0.08f * best);
            return y;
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
