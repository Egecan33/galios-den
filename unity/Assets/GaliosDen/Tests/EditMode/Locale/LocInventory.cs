using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Tests.Locale
{
    /// <summary>
    /// Every player-facing English string of the game, with where it comes
    /// from: the display text of the Core catalogs (walked by reflection) and
    /// the string literals of the game's code (read from the source files).
    /// The extraction tool behind the "missing in &lt;language&gt;" report
    /// (<see cref="LocReportTests"/>) and the completeness tests.
    /// </summary>
    public static class LocInventory
    {
        public enum Kind
        {
            /// <summary>A catalog's display text (a creature, a gene, a lesson...).</summary>
            Catalog,

            /// <summary>A plain string literal in the code.</summary>
            Literal,

            /// <summary>An interpolated string: its holes are slots, and some table key must fit it.</summary>
            Template,

            /// <summary>A piece the code glues to others ("Floor " + n): some key must contain it.</summary>
            Fragment,
        }

        public sealed class Item
        {
            public Item(Kind kind, string text, string source)
            {
                Kind = kind;
                Text = text;
                Source = source;
            }

            public Kind Kind { get; }

            public string Text { get; }

            public string Source { get; }

            /// <summary>For a template or fragment: the pattern a table key has to fit.</summary>
            public Regex Pattern { get; set; }
        }

        // ---------- Where the project is ----------

        /// <summary>The repository root (the folder holding unity/ and docs/).</summary>
        public static string Root
        {
            get
            {
                foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                {
                    var dir = new DirectoryInfo(start);
                    while (dir != null)
                    {
                        if (Directory.Exists(Path.Combine(dir.FullName, "unity", "Assets", "GaliosDen"))) return dir.FullName;
                        dir = dir.Parent;
                    }
                }

                throw new DirectoryNotFoundException("no unity/Assets/GaliosDen above " + Directory.GetCurrentDirectory());
            }
        }

        public static string Scripts => Path.Combine(Root, "unity", "Assets", "GaliosDen", "Scripts");

        public static string TablePath(string code) => Path.Combine(Root, "unity", "Assets", "GaliosDen", "Resources", "Loc", code + ".txt");

        public static string DocsDir => Path.Combine(Root, "docs", "localization");

        /// <summary>A language's table from disk, or an empty one.</summary>
        public static LocTable Table(string code)
        {
            string path = TablePath(code);
            return File.Exists(path) ? LocTable.Parse(code, File.ReadAllText(path)) : new LocTable(code);
        }

        /// <summary>Texts the scanner finds that no player reads (debug lines, keys): one per line in docs/localization/ignore.txt.</summary>
        public static HashSet<string> Ignored()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            string path = Path.Combine(DocsDir, "ignore.txt");
            if (!File.Exists(path)) return set;
            foreach (string line in File.ReadAllLines(path))
            {
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                set.Add(Regex.Unescape(line));
            }

            return set;
        }

        // ---------- Everything ----------

        public static List<Item> All()
        {
            var items = new List<Item>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in Catalogs().Concat(Code()))
            {
                if (seen.Add(item.Kind + "\u0001" + item.Text)) items.Add(item);
            }

            var ignored = Ignored();
            items.RemoveAll(i => ignored.Contains(i.Text));
            return items;
        }

        /// <summary>
        /// The items a language's table does not cover. A catalog text or a
        /// literal needs an entry of its own (or, if it holds numbers, its
        /// numbered key); a template or fragment needs a key that fits it.
        /// </summary>
        public static List<Item> Missing(LocTable table, IEnumerable<Item> items)
        {
            // The whole game against one table is asked for by several tests and by the reports.
            if (!ReferenceEquals(items, _asked)) Answers.Clear();
            _asked = items;
            if (!Answers.TryGetValue(table, out var answer)) Answers.Add(table, answer = FindMissing(table, items));
            return answer;
        }

        private static IEnumerable<Item> _asked;
        private static readonly Dictionary<LocTable, List<Item>> Answers = new Dictionary<LocTable, List<Item>>();

        private static List<Item> FindMissing(LocTable table, IEnumerable<Item> items)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var folded = new HashSet<string>(StringComparer.Ordinal);
            var all = new List<string>();
            foreach (var e in table.Entries)
            {
                if (!e.Translated) continue;
                keys.Add(e.Key);
                folded.Add(e.Key.ToUpperInvariant());
                all.Add(e.Key);
            }

            var missing = new List<Item>();
            foreach (var item in items)
            {
                bool ok;
                switch (item.Kind)
                {
                    case Kind.Catalog:
                    case Kind.Literal:
                        string normal = Translator.Normalize(item.Text, out _);
                        ok = keys.Contains(item.Text) || keys.Contains(normal) || folded.Contains(normal.ToUpperInvariant())
                             || Loc.In(table.Language, item.Text) != item.Text;
                        break;
                    default:
                        bool glued = item.Kind == Kind.Fragment || (item.Text.Length > 0 && (char.IsWhiteSpace(item.Text[0]) || char.IsPunctuation(item.Text[0])));
                        ok = Pieces(item.Text).All(piece => all.Any(PieceFits(piece, glued)));
                        break;
                }

                if (!ok) missing.Add(item);
            }

            return missing;
        }

        private static readonly string[] Cuts = { "\n", "  ·  ", " · ", "  —  ", " — " };

        /// <summary>
        /// The parts of an assembled text the sink looks up one by one: cut at
        /// tags, line breaks and separators, as the sink cuts, keeping only the
        /// parts with words outside their holes.
        /// </summary>
        public static IEnumerable<string> Pieces(string text)
        {
            var parts = new List<string> { Tag.Replace(text, "\u0002") };
            foreach (string cut in Cuts.Concat(new[] { "\u0002" }))
                parts = parts.SelectMany(p => p.Split(new[] { cut }, StringSplitOptions.None)).ToList();
            foreach (string part in parts)
            {
                string piece = part.Trim(' ', '·', '\u00B7', ',', ':', '(', ')', '+', '.', '<', '>');
                if (IsWords(piece.Replace("{…}", " "))) yield return piece;
            }
        }

        /// <summary>
        /// A piece is covered by a key that is the piece with its holes filled by slots, or (for a glued fragment) that
        /// holds the piece. Its pattern is made once and then asked of every key.
        /// </summary>
        private static Func<string, bool> PieceFits(string piece, bool fragment)
        {
            string whole = piece.IndexOf("{…}", StringComparison.Ordinal) < 0 ? piece.Trim() : null;
            // The sink reads numbers as holes too ("Clear 3 floors" is "Clear {0} floors"), and the piece lost its outer punctuation.
            var pattern = new StringBuilder(@"^[\s\p{P}\p{S}]*");
            string[] bits = piece.Split(new[] { "{…}" }, StringSplitOptions.None);
            for (int i = 0; i < bits.Length; i++)
            {
                if (i > 0) pattern.Append(@"(\{[^}]+\}|.*?)");
                pattern.Append(Regex.Replace(Regex.Escape(bits[i]), @"\d+", @"(\{[^}]+\}|\d+)"));
            }

            pattern.Append(@"[\s\p{P}\p{S}]*$");
            string p = fragment ? pattern.ToString().Trim('^', '$') : pattern.ToString();
            var fits = new Regex(p, RegexOptions.IgnoreCase | RegexOptions.Singleline);
            // Only holes and numbers may differ, so a key without the piece's longest run of words cannot match: most keys go here.
            string run = bits.SelectMany(b => Regex.Split(b, @"\d+")).OrderByDescending(b => b.Length).First();
            return key => (whole != null && key.IndexOf(whole, StringComparison.OrdinalIgnoreCase) >= 0)
                || (key.IndexOf(run, StringComparison.OrdinalIgnoreCase) >= 0 && fits.IsMatch(key));
        }

        // ---------- The catalogs ----------

        public static IEnumerable<Item> Catalogs()
        {
            var catalogs = new Dictionary<string, IEnumerable>
            {
                { "enemies", EnemyCatalog.All().ToList() },
                { "bosses", BossCatalog.All },
                { "warden lines", WardenLines.All },
                { "ledger pages", LedgerPages.All },
                { "lessons", LessonCatalog.All },
                { "feats", FeatCatalog.All },
                { "modes", ModeCatalog.All },
                { "den events", DenEventCatalog.All },
                { "biomes", BiomeCatalog.All },
                { "heirlooms", HeirloomCatalog.All },
                { "pact conditions", PactCatalog.All },
                { "pact milestones", PactRules.AllMilestones },
                { "buildings", ManorCatalog.All },
                { "curses", CurseCatalog.All },
                { "genes", GeneCatalog.All },
                { "gene combos", GeneComboCatalog.All },
                { "classes", HeroClassCatalog.All },
                { "patterns", PatternCatalog.All },
                { "minigames", MinigameCatalog.All },
                { "gear", GearCatalog.All },
                { "packs", PackCatalog.All },
                { "mutators", Mutators.All },
                { "weekly themes", WeeklyThemes.All },
                { "cosmetics", CosmeticCatalog.All },
                { "credits", Credits.Build(new Progression(), CreditsKind.Ending) },
                { "codex facts", EnemyCatalog.All().SelectMany(e => CodexKnowledge.Facts(e, CodexKnowledge.Needed(e))).ToList() },
            };

            foreach (var catalog in catalogs)
            {
                var seen = new HashSet<object>(ReferenceComparer.Instance);
                foreach (var row in catalog.Value)
                {
                    foreach (string text in Texts(row, 0, seen))
                    {
                        if (IsWords(text)) yield return new Item(Kind.Catalog, text, "catalog: " + catalog.Key);
                    }
                }
            }
        }

        /// <summary>Every string a catalog row shows: its string properties, lists of them and the rows inside it, but never an id or key.</summary>
        public static IEnumerable<string> Texts(object item, int depth, HashSet<object> seen)
        {
            if (item == null) yield break;
            if (item is string s)
            {
                yield return s;
                yield break;
            }

            var type = item.GetType();
            if (type.IsPrimitive || type.IsEnum || depth > 3) yield break;
            if (item is IEnumerable list)
            {
                foreach (var element in list)
                    foreach (var text in Texts(element, depth + 1, seen))
                        yield return text;
                yield break;
            }

            if (type.Namespace == null || !type.Namespace.StartsWith("GaliosDen", StringComparison.Ordinal)) yield break;
            if (!type.IsValueType && !seen.Add(item)) yield break;
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length > 0 || IsKey(property.Name)) continue;
                object value;
                try
                {
                    value = property.GetValue(item);
                }
                catch (TargetInvocationException)
                {
                    continue;
                }

                foreach (var text in Texts(value, depth + 1, seen)) yield return text;
            }
        }

        private static bool IsKey(string name) =>
            name.EndsWith("Id", StringComparison.Ordinal) || name.EndsWith("Ids", StringComparison.Ordinal)
            || name.EndsWith("Key", StringComparison.Ordinal) || name.EndsWith("Keys", StringComparison.Ordinal)
            || name == "Variant" || name == "Code" || name == "Seed";

        // ---------- The code ----------

        /// <summary>Files whose strings no player reads: diagnostics, playtest drivers, editor tools.</summary>
        private static readonly string[] SkippedFiles =
        {
            "GfxDiagnostics.cs", "GfxSwitches.cs", "FrameStats.cs", "Autopilot.cs", "PlaytestStock.cs", "DevHouse.cs", "DevMark.cs", "SaveStore.cs", "SaveMapper.cs", "LiveMapper.cs",
            "Names.Packs.cs", "Names.cs", "NameLetters.cs", "Languages.cs", "AssemblyInfo.cs",
        };

        /// <summary>A call whose string arguments are never shown: a statement with one of these is skipped.</summary>
        private static readonly Regex Unshown = new Regex(
            @"Debug\.|Exception\(|nameof\(|Resources\.Load|PlayerPrefs|Shader\.Find|\.Find\(|GetComponent|Animator|SetTrigger|Path\.Combine|" +
            @"Application\.|Assert\.|new GameObject\(|PropertyToID|SetFloat\(|SetColor\(|EnableKeyword|\bcase\s*$|==\s*$|!=\s*$|StartsWith\(|EndsWith\(|" +
            @"\.Split\(|\.Replace\(\s*$|TryGetValue\(|\bp\[|Query|\[Tooltip|\[Header|DllImport|Obsolete\(|GetString\(|SetString\(|\bKeys?\s*=|\bId\s*=",
            RegexOptions.CultureInvariant);

        private static readonly Regex GameObjectName = new Regex(@"\(\s*[\w.\[\]()]+\s*,\s*$", RegexOptions.CultureInvariant);
        private static readonly Regex Identifier = new Regex(@"^[A-Za-z][A-Za-z0-9]*( [A-Z0-9][A-Za-z0-9]*)?$", RegexOptions.CultureInvariant);
        private static readonly Regex Tag = new Regex(@"</?[a-z]+(=[^>]*)?>?|<#[0-9A-Fa-f]+>", RegexOptions.CultureInvariant);

        /// <summary>Folders whose strings no player reads: balance simulations, models, art, sound cue names.</summary>
        private static readonly string[] SkippedFolders = { "Editor/", "Core/Locale/", "Core/Simulation/","Game/Characters/", "Game/World/", "Game/Art/", "Game/Audio/", "Game/Fx/" };

        /// <summary>The music's titles (StreamingAssets/Music/tracks.txt): key, title, seconds.</summary>
        public static IEnumerable<Item> Tracks()
        {
            string path = Path.Combine(Root, "unity", "Assets", "StreamingAssets", "Music", "tracks.txt");
            if (!File.Exists(path)) yield break;
            int line = 0;
            foreach (string raw in File.ReadAllLines(path))
            {
                line++;
                if (raw.StartsWith("#", StringComparison.Ordinal)) continue;
                string[] parts = raw.Split('\t');
                if (parts.Length >= 2 && IsWords(parts[1])) yield return new Item(Kind.Catalog, parts[1].Trim(), "tracks.txt:" + line);
            }
        }

        public static IEnumerable<Item> Code()
        {
            foreach (var track in Tracks()) yield return track;
            foreach (string path in Directory.GetFiles(Scripts, "*.cs", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
            {
                string relative = path.Substring(Scripts.Length + 1).Replace('\\', '/');
                if (SkippedFolders.Any(f => relative.StartsWith(f, StringComparison.Ordinal))) continue;
                if (SkippedFiles.Contains(Path.GetFileName(path))) continue;
                foreach (var item in Literals(File.ReadAllText(path), relative)) yield return item;
            }
        }

        /// <summary>The player-facing string literals of one source file.</summary>
        public static IEnumerable<Item> Literals(string source, string file)
        {
            int line = 1;
            int statement = 0;
            int i = 0;
            int n = source.Length;
            while (i < n)
            {
                char c = source[i];
                if (c == '\n')
                {
                    line++;
                    i++;
                    continue;
                }

                if (c == '/' && i + 1 < n && source[i + 1] == '/')
                {
                    while (i < n && source[i] != '\n') i++;
                    continue;
                }

                if (c == '/' && i + 1 < n && source[i + 1] == '*')
                {
                    int end = source.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    end = end < 0 ? n : end + 2;
                    for (int k = i; k < end; k++)
                        if (source[k] == '\n') line++;
                    i = end;
                    continue;
                }

                if (c == ';' || c == '{' || c == '}')
                {
                    statement = i + 1;
                    i++;
                    continue;
                }

                if (c == '\'')
                {
                    // A char literal: skip it whole ('"' would open a string otherwise).
                    int end = i + 1;
                    while (end < n && source[end] != '\'')
                    {
                        if (source[end] == '\\') end++;
                        end++;
                    }

                    i = end + 1;
                    continue;
                }

                bool interpolated = false, verbatim = false;
                int start = i;
                if (c == '$' || c == '@')
                {
                    int k = i;
                    while (k < n && (source[k] == '$' || source[k] == '@'))
                    {
                        if (source[k] == '$') interpolated = true;
                        if (source[k] == '@') verbatim = true;
                        k++;
                    }

                    if (k >= n || source[k] != '"')
                    {
                        i++;
                        continue;
                    }

                    i = k;
                }
                else if (c != '"')
                {
                    i++;
                    continue;
                }

                // Read the literal.
                int at = line;
                var text = new StringBuilder();
                var holes = new List<string>();
                i++;
                while (i < n)
                {
                    char d = source[i];
                    if (d == '\n') line++;
                    if (verbatim && d == '"' && i + 1 < n && source[i + 1] == '"')
                    {
                        text.Append('"');
                        i += 2;
                        continue;
                    }

                    if (!verbatim && d == '\\' && i + 1 < n)
                    {
                        char e = source[i + 1];
                        if (e == 'u' && i + 5 < n && int.TryParse(source.Substring(i + 2, 4), System.Globalization.NumberStyles.HexNumber, null, out int code))
                        {
                            text.Append((char)code);
                            i += 6;
                            continue;
                        }

                        text.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e);
                        i += 2;
                        continue;
                    }

                    if (d == '"')
                    {
                        i++;
                        break;
                    }

                    if (interpolated && d == '{')
                    {
                        if (i + 1 < n && source[i + 1] == '{')
                        {
                            text.Append('{');
                            i += 2;
                            continue;
                        }

                        int depth = 0, k = i;
                        for (; k < n; k++)
                        {
                            if (source[k] == '{') depth++;
                            else if (source[k] == '}' && --depth == 0) break;
                            else if (source[k] == '"')
                            {
                                // A string inside the hole.
                                k++;
                                while (k < n && source[k] != '"')
                                {
                                    if (source[k] == '\\') k++;
                                    k++;
                                }
                            }
                        }

                        holes.Add(source.Substring(i + 1, Math.Max(0, k - i - 1)));
                        text.Append('\u0001');
                        i = k + 1;
                        continue;
                    }

                    if (interpolated && d == '}' && i + 1 < n && source[i + 1] == '}')
                    {
                        text.Append('}');
                        i += 2;
                        continue;
                    }

                    text.Append(d);
                    i++;
                }

                string literal = text.ToString();
                string before = source.Substring(statement, Math.Max(0, start - statement));
                var item = Classify(literal, holes.Count > 0, before, source, i, file + ":" + at);
                if (item != null) yield return item;
            }
        }

        private static Item Classify(string literal, bool holes, string before, string source, int after, string where)
        {
            string words = Tag.Replace(literal.Replace('\u0001', ' '), " ");
            if (!IsWords(words)) return null;
            if (Unshown.IsMatch(before)) return null;

            // A game object's name: one word (or two) right after the parent in a factory call.
            // Capitals only ("GATE SHUT", "CLAIMED") are words on screen, never a name.
            if (!holes && Identifier.IsMatch(literal) && GameObjectName.IsMatch(before) && literal != literal.ToUpperInvariant()) return null;

            // Colours.
            if (!holes && Regex.IsMatch(literal, @"^#[0-9A-Fa-f]{6,8}$")) return null;

            // Ids and paths: no capitals, no spaces.
            if (!holes && Regex.IsMatch(literal, @"^[a-z0-9_\-./:#|]+$")) return null;

            // Glued to something else: "Floor " + n.
            string next = NextCode(source, after);
            bool glued = !holes && (next.StartsWith("+", StringComparison.Ordinal) || Regex.IsMatch(before, @"\+\s*$"));

            if (holes)
            {
                var pattern = new StringBuilder("^");
                foreach (string part in literal.Split('\u0001'))
                {
                    if (pattern.Length > 1) pattern.Append(@"(\{[^}]+\}|.*?)");
                    pattern.Append(Regex.Escape(part));
                }

                pattern.Append('$');
                string shown = literal.Replace("\u0001", "{…}");
                return new Item(Kind.Template, shown, where) { Pattern = new Regex(pattern.ToString(), RegexOptions.Singleline) };
            }

            if (glued || literal != literal.Trim())
            {
                string core = literal.Trim();
                if (!IsWords(core)) return null;
                return new Item(Kind.Fragment, literal, where) { Pattern = new Regex(Regex.Escape(core), RegexOptions.Singleline) };
            }

            return new Item(Kind.Literal, literal, where);
        }

        private static string NextCode(string source, int at)
        {
            while (at < source.Length && char.IsWhiteSpace(source[at])) at++;
            return at < source.Length ? source.Substring(at, Math.Min(2, source.Length - at)) : string.Empty;
        }

        /// <summary>True when the text has a word in it: two letters running.</summary>
        public static bool IsWords(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i + 1 < text.Length; i++)
                if (char.IsLetter(text[i]) && char.IsLetter(text[i + 1])) return true;
            return false;
        }

        // ---------- The report ----------

        /// <summary>The inventory as tab-separated lines: kind, source, text (escaped), then one column per language: ok or MISSING.</summary>
        public static string Report(List<Item> items, IReadOnlyList<LocTable> tables)
        {
            var missing = tables.Select(t => new HashSet<Item>(Missing(t, items))).ToList();
            var sb = new StringBuilder("kind\tsource\ttext");
            foreach (var t in tables) sb.Append('\t').Append(t.Language);
            sb.Append('\n');
            foreach (var item in items)
            {
                sb.Append(item.Kind).Append('\t').Append(item.Source).Append('\t').Append(Escape(item.Text));
                for (int k = 0; k < tables.Count; k++) sb.Append('\t').Append(missing[k].Contains(item) ? "MISSING" : "ok");
                sb.Append('\n');
            }

            return sb.ToString();
        }

        public static string Escape(string text) => text.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t");

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            public new bool Equals(object a, object b) => ReferenceEquals(a, b);

            public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }
    }
}
