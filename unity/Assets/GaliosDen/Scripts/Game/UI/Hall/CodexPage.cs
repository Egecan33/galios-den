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
    /// The Codex: what the family has learned. Four shelves (genes, combos,
    /// heirlooms, the bestiary); unseen entries stay sealed with a hint of
    /// their kind so there is always something left to find.
    /// </summary>
    public sealed class CodexPage : HallPage
    {
        private enum Shelf
        {
            Genes,
            Combos,
            Heirlooms,
            Bestiary,
        }

        private static readonly string[] ShelfNames = { "Genes", "Combos", "Heirlooms", "Bestiary" };

        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _count;
        private readonly CarvedButton[] _shelves = new CarvedButton[4];
        private readonly List<EntryRow> _rows = new List<EntryRow>();
        private Shelf _shelf = Shelf.Genes;
        private int _signature = -1;

        protected override void Build()
        {
            float width = 232f;
            for (int i = 0; i < _shelves.Length; i++)
            {
                var shelf = (Shelf)i;
                _shelves[i] = Ui.Chrome.Button(Root, ShelfNames[i], ShelfNames[i].ToUpperInvariant(), new Vector2(0.5f, 1f), new Vector2((i - 1.5f) * (width + 10f), -40), new Vector2(width, 76),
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
            int signature = (int)_shelf * 100000 + codex.Genes.Count * 1000 + codex.Combos.Count * 100 + codex.Heirlooms.Count * 10 + codex.Enemies.Count;
            if (signature == _signature) return;
            _signature = signature;

            foreach (var row in _rows) Destroy(row.gameObject);
            _rows.Clear();
            float y = 4f;
            switch (_shelf)
            {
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
            total++;
            bool known = codex.HasMet(enemy.Id);
            if (known) met++;
            return Add(y, known ? IconId.Skull : IconId.Lock, known ? Palette.Hex(0x3A1A1E) : Palette.Hex(0x1A1422), known ? UiColors.Danger : TypeKit.Faint,
                known ? Title(enemy.Name) : "Unmet", known && codex.HasMetElite(enemy.Id) ? "ELITE MET" : string.Empty,
                known ? enemy.Variant : "Somewhere below.", known);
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
            var row = EntryRow.Create(Ui, _content, y, icon, face, ink, title, kicker, body);
            row.Title.color = known ? TypeKit.Ivory : TypeKit.Faint;
            if (!known)
            {
                row.Body.color = TypeKit.Faint;
                row.Body.fontStyle = FontStyles.Italic;
            }

            _rows.Add(row);
            return y + row.Height + 10f;
        }

        public override void Shown()
        {
            _content.anchoredPosition = Vector2.zero;
            int n = Mathf.Min(_rows.Count, 9);
            for (int i = 0; i < n; i++) _rows[i].Enter(0.03f + i * 0.03f);
        }
    }
}
