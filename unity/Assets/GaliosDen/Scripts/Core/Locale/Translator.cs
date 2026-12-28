using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace GaliosDen.Core.Locale
{
    /// <summary>
    /// Turns English text, as the code writes it, into one language. The
    /// English is the key (gettext style), so a label's text stays English
    /// and is translated on its way to the screen.
    /// <para>The steps, first hit wins:</para>
    /// <list type="number">
    /// <item>the text itself is a key;</item>
    /// <item>with its numbers taken out ("Floor 12" → "Floor {0}") it is a key;</item>
    /// <item>either of those ignoring letter case ("FLOOR 12"), the result cased like the input;</item>
    /// <item>it fits a template with named slots ("{boss} guards floor {0}."); the slots are translated in turn;</item>
    /// <item>it is cut where the code joins parts (rich text tags, new lines, " · ") and each part goes through 1-4.</item>
    /// </list>
    /// What finds no entry stays English and is remembered as missing.
    /// </summary>
    public sealed class Translator
    {
        private const int CacheLimit = 8192;
        private const int MaxDepth = 4;

        private static readonly Regex NumberPattern = new Regex(
            @"(?<![\d.,])\d{1,3}(?:,\d{3})+(?:\.\d+)?(?![\d,]|\.\d)|(?<![\d.,])\d+(?:\.\d+)?(?![\d]|\.\d)",
            RegexOptions.CultureInvariant);

        private static readonly Regex SlotPattern = new Regex(@"\{([A-Za-z][A-Za-z0-9_]*|\d+)\}", RegexOptions.CultureInvariant);

        private static readonly string[] Separators = { "\n", "  ·  ", " · ", "  —  ", " — ", ": " };  // a name and its rule ("Bulwark: ...") last

        private readonly Dictionary<string, string> _plain = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _context = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _folded = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<Template> _templates = new List<Template>();
        private readonly Dictionary<string, string> _cache = new Dictionary<string, string>(StringComparer.Ordinal);

        public Translator(LocTable table)
        {
            Table = table ?? throw new ArgumentNullException(nameof(table));
            Language = table.Language;
            foreach (var entry in table.Entries)
            {
                if (!entry.Translated) continue;
                if (entry.Context != null)
                {
                    _context[entry.Id] = entry.Text;
                    continue;
                }

                _plain[entry.Key] = entry.Text;
                string fold = Fold(entry.Key);
                if (!_folded.ContainsKey(fold)) _folded[fold] = entry.Key;
                // A key that is nothing but slots ("{kin}") would match every text: never a template.
                if (HasNamedSlot(entry.Key) && HasLetter(System.Text.RegularExpressions.Regex.Replace(entry.Key, @"\{[^}]*\}", string.Empty)))
                    _templates.Add(new Template(entry.Key, entry.Text));
            }

            // The most specific template first: the one with the most fixed words.
            _templates.Sort((a, b) => b.Literal.CompareTo(a.Literal));
        }

        public LocTable Table { get; }

        public string Language { get; }

        /// <summary>English texts that found no entry (each once), for the missing report.</summary>
        public HashSet<string> Misses { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Texts that were translated only by cutting them into parts: worth a look, and often worth an entry of their own.</summary>
        public HashSet<string> Assembled { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>When false, misses are not remembered (tests that probe lookups).</summary>
        public bool Record { get; set; } = true;

        /// <summary>The text in this language; English when nothing fits.</summary>
        public string Translate(string text, string context = null)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (!HasLetter(text)) return LangRules.Percent(text, Language);
            if (context != null && _context.TryGetValue(LocEntry.Join(context, text), out string withContext)) return withContext;
            if (_cache.TryGetValue(text, out string known)) return known;

            string result = Whole(text, 0);
            if (result == null)
            {
                result = Parts(text, 0, out bool complete);
                if (result != null && Record) Assembled.Add(text);
                if (!complete && Record) Misses.Add(text);
                if (result == null) result = text;
            }

            if (_cache.Count >= CacheLimit) _cache.Clear();
            _cache[text] = result;
            return result;
        }

        /// <summary>The translation of an entry by its exact key and context, or null.</summary>
        public string Lookup(string key, string context = null)
        {
            if (context != null) return _context.TryGetValue(LocEntry.Join(context, key), out string c) ? c : null;
            return _plain.TryGetValue(key, out string t) ? t : null;
        }

        /// <summary>Renders a translated template: named slots from <paramref name="slots"/>, plural blocks, Turkish endings.</summary>
        public string Fill(string template, IReadOnlyDictionary<string, string> slots) => Render(template, slots, Language);

        public void ForgetCache() => _cache.Clear();

        // ---------- Steps ----------

        /// <summary>Steps 1 to 4 on the whole text; null when none fits.</summary>
        private string Whole(string text, int depth)
        {
            if (_plain.TryGetValue(text, out string exact)) return Capitals(exact, text);

            string normal = Normalize(text, out var numbers);
            if (numbers.Count > 0 && _plain.TryGetValue(normal, out string numbered)) return Capitals(Render(numbered, Numbers(numbers), Language), text);

            if (_folded.TryGetValue(Fold(normal), out string key) && _plain.TryGetValue(key, out string folded))
                return MatchCase(Render(folded, Numbers(numbers), Language), text, key);

            if (depth < MaxDepth)
            {
                foreach (var template in _templates)
                {
                    string filled = template.TryFill(this, text, depth, false);
                    if (filled != null) return filled;
                }

                // Code that puts a sentence in capitals, or changes its first letter: the same templates, blind to case.
                foreach (var template in _templates)
                {
                    string filled = template.TryFill(this, text, depth, true);
                    if (filled != null) return MatchCase(filled, text, template.Key);
                }
            }

            // A quoted line, or a label with a stop or a colon after it ("Mastery."): the words inside.
            if (depth < MaxDepth && text.Length > 2)
            {
                char first = text[0], last = text[text.Length - 1];
                if ((first == '\u201C' && last == '\u201D') || (first == '"' && last == '"'))
                {
                    string inner = Whole(text.Substring(1, text.Length - 2), depth + 1);
                    if (inner != null) return Quote(inner);
                }

                if ((last == '.' || last == ':') && text[text.Length - 2] != '.')
                {
                    string inner = Whole(text.Substring(0, text.Length - 1), depth + 1);
                    if (inner != null) return inner.EndsWith(last.ToString(), StringComparison.Ordinal) || inner.EndsWith("!") || inner.EndsWith("?") ? inner : inner + (last == ':' ? LangRules.Colon(Language) : ".");
                }
            }

            return null;
        }

        /// <summary>Step 5: the text cut at tags, new lines and separators; null when no part could be translated.</summary>
        private string Parts(string text, int depth, out bool complete)
        {
            complete = true;
            if (depth >= MaxDepth) return null;

            // Rich text tags: first the words without them, as one sentence (a colour lost is better than a sentence cut in three)...
            if (text.IndexOf('<') >= 0)
            {
                string bare = StripTags(text);
                if (bare != text && LooksLikeOneSentence(text))
                {
                    string whole = Whole(bare, depth + 1);
                    if (whole != null) return whole;
                }
            }

            // ...then the words between them.
            if (text.IndexOf('<') >= 0)
            {
                var sb = new StringBuilder(text.Length + 16);
                bool any = false, all = true;
                int i = 0, run = 0;
                while (i < text.Length)
                {
                    int close = text[i] == '<' ? LangRules.TagEnd(text, i) : -1;
                    if (close > i)
                    {
                        if (i > run) any |= Part(text.Substring(run, i - run), sb, depth, ref all);
                        sb.Append(text, i, close - i + 1);
                        i = run = close + 1;
                        continue;
                    }

                    i++;
                }

                if (run > 0)
                {
                    if (run < text.Length) any |= Part(text.Substring(run), sb, depth, ref all);
                    complete = all;
                    return any ? sb.ToString() : null;
                }
            }

            foreach (string separator in Separators)
            {
                if (text.IndexOf(separator, StringComparison.Ordinal) < 0) continue;
                // "Bulwark: Once per fight: the next..." is a name and one rule: cut at the first colon only.
                string[] pieces = separator == ": " ? text.Split(new[] { separator }, 2, StringSplitOptions.None) : text.Split(new[] { separator }, StringSplitOptions.None);
                var sb = new StringBuilder(text.Length + 16);
                bool any = false, all = true;
                for (int p = 0; p < pieces.Length; p++)
                {
                    if (p > 0) sb.Append(separator == ": " ? LangRules.Colon(Language) + " " : separator);
                    any |= Part(pieces[p], sb, depth, ref all);
                }

                complete = all;
                return any ? sb.ToString() : null;
            }

            complete = false;
            return null;
        }

        /// <summary>One part: its spaces kept, its words translated if they can be. True when it was.</summary>
        private bool Part(string piece, StringBuilder into, int depth, ref bool all)
        {
            int start = 0, end = piece.Length;
            while (start < end && char.IsWhiteSpace(piece[start])) start++;
            while (end > start && char.IsWhiteSpace(piece[end - 1])) end--;
            string core = piece.Substring(start, end - start);
            into.Append(piece, 0, start);
            if (!HasLetter(core))
            {
                into.Append(Numbers(core));
                into.Append(piece, end, piece.Length - end);
                return false;
            }

            string done = Whole(core, depth + 1);
            if (done == null) done = Parts(core, depth + 1, out bool complete) is string parts ? parts : null;
            if (done == null)
            {
                all = false;
                if (Record) Misses.Add(core);
                into.Append(core);
            }
            else
            {
                into.Append(done);
            }

            into.Append(piece, end, piece.Length - end);
            return done != null;
        }

        /// <summary>A slot's value: translated when an entry fits, else kept (a name).</summary>
        internal string Slot(string value, int depth)
        {
            if (string.IsNullOrEmpty(value) || !HasLetter(value)) return Numbers(value);
            if (Loc.TryComposite(value, this, out string composite)) return composite;
            return Whole(value, depth + 1) ?? Parts(value, depth + 1, out _) ?? value;
        }

        // ---------- Helpers ----------

        /// <summary>The text without its rich text tags.</summary>
        public static string StripTags(string text)
        {
            if (text.IndexOf('<') < 0) return text;
            var sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                int close = text[i] == '<' ? LangRules.TagEnd(text, i) : -1;
                if (close > i)
                {
                    i = close;
                    continue;
                }

                sb.Append(text[i]);
            }

            return sb.ToString();
        }

        /// <summary>Tags inside a running sentence (a coloured word mid-line), not tags around whole lines or parts.</summary>
        private static bool LooksLikeOneSentence(string text) => text.IndexOf('\n') < 0 && text.IndexOf(" · ", StringComparison.Ordinal) < 0;

        /// <summary>The numbers in a text without letters, written the language's way.</summary>
        private string Numbers(string text)
        {
            if (string.IsNullOrEmpty(text) || Language == Languages.English) return text;
            return NumberPattern.Replace(text, m => LangRules.Number(m.Value, Language));
        }

        /// <summary>"Floor 12 of 30" → "Floor {0} of {1}", with 12 and 30 in <paramref name="numbers"/>. Tags are left as they are.</summary>
        public static string Normalize(string text, out List<string> numbers)
        {
            numbers = new List<string>(2);
            if (text.IndexOfAny(Digits) < 0) return text;
            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                int close = text[i] == '<' ? LangRules.TagEnd(text, i) : -1;
                if (close > i)
                {
                    sb.Append(text, i, close - i + 1);
                    i = close + 1;
                    continue;
                }

                // A slot already in the text ("{0}") is not a number of the text.
                if (text[i] == '{')
                {
                    int end = text.IndexOf('}', i);
                    if (end > i)
                    {
                        sb.Append(text, i, end - i + 1);
                        i = end + 1;
                        continue;
                    }
                }

                var m = NumberPattern.Match(text, i);
                if (!m.Success || m.Index != i)
                {
                    sb.Append(text[i]);
                    i++;
                    continue;
                }

                sb.Append('{').Append(numbers.Count).Append('}');
                numbers.Add(m.Value);
                i += m.Length;
            }

            return sb.ToString();
        }

        private static readonly char[] Digits = "0123456789".ToCharArray();

        private static Dictionary<string, string> Numbers(List<string> numbers)
        {
            var slots = new Dictionary<string, string>(numbers.Count);
            for (int i = 0; i < numbers.Count; i++) slots[i.ToString()] = numbers[i];
            return slots;
        }

        /// <summary>A key folded for case-blind lookup.</summary>
        private static string Fold(string text) => text.ToUpperInvariant();

        /// <summary>Capitals in, capitals out: a heading written in capitals stays in capitals whatever the table says.</summary>
        private string Capitals(string translated, string input) =>
            LangRules.IsAllUpper(input) && !LangRules.IsAllUpper(translated) ? LangRules.Upper(translated, Language) : translated;

        /// <summary>The translation cased like the input was against its key: all capitals, or the first letter.</summary>
        private string MatchCase(string translated, string input, string key)
        {
            if (LangRules.IsAllUpper(input) && !LangRules.IsAllUpper(key)) return LangRules.Upper(translated, Language);
            char a = FirstLetter(input), b = FirstLetter(key);
            if (char.IsUpper(a) && char.IsLower(b)) return LangRules.Capitalize(translated, Language);
            if (char.IsLower(a) && char.IsUpper(b)) return LangRules.Uncapitalize(translated, Language);
            return translated;
        }

        private static char FirstLetter(string text)
        {
            foreach (char c in text)
                if (char.IsLetter(c)) return c;
            return ' ';
        }

        /// <summary>A quotation in this language's marks: „…“ in German, «…» in Spanish, « … » in French, “…” elsewhere.</summary>
        private string Quote(string text)
        {
            switch (Language)
            {
                case Languages.German: return "\u201E" + text + "\u201C";
                case Languages.Spanish: return "\u00AB" + text + "\u00BB";
                case Languages.French: return "\u00AB\u00A0" + text + "\u00A0\u00BB";
                default: return "\u201C" + text + "\u201D";
            }
        }

        private static bool HasLetter(string text)
        {
            foreach (char c in text)
                if (char.IsLetter(c)) return true;
            return false;
        }

        internal static bool HasNamedSlot(string key)
        {
            foreach (Match m in SlotPattern.Matches(key))
                if (char.IsLetter(m.Groups[1].Value[0])) return true;
            return false;
        }

        /// <summary>
        /// Fills a translated template. A slot is <c>{name}</c> or <c>{0}</c>,
        /// with optional modifiers after a bar: <c>{name|upper}</c>,
        /// <c>{name|lower}</c>, <c>{name|cap}</c>, and in Turkish the endings
        /// <c>|gen |acc |dat |loc |abl |ins</c> (apostrophe and vowel harmony,
        /// for numbers and proper names). A plural block chooses by a number:
        /// <c>{0, plural, one {# foe} other {# foes}}</c>, where # is the number.
        /// </summary>
        public static string Render(string template, IReadOnlyDictionary<string, string> slots, string language)
        {
            if (string.IsNullOrEmpty(template) || template.IndexOf('{') < 0) return template;
            var sb = new StringBuilder(template.Length + 32);
            int i = 0;
            while (i < template.Length)
            {
                char c = template[i];
                if (c != '{')
                {
                    sb.Append(c);
                    i++;
                    continue;
                }

                int end = Matching(template, i);
                if (end < 0)
                {
                    sb.Append(template, i, template.Length - i);
                    break;
                }

                string inner = template.Substring(i + 1, end - i - 1);
                sb.Append(Slot(inner, slots, language));
                i = end + 1;
            }

            return sb.ToString();
        }

        private static string Slot(string inner, IReadOnlyDictionary<string, string> slots, string language)
        {
            int comma = inner.IndexOf(',');
            if (comma > 0 && inner.IndexOf("plural", comma, StringComparison.Ordinal) > 0)
                return Plural(inner, slots, language);

            string[] parts = inner.Split('|');
            string name = parts[0].Trim();
            if (slots == null || !slots.TryGetValue(name, out string value)) return "{" + inner + "}";
            if (char.IsDigit(name[0]) || IsNumber(value)) value = LangRules.Number(value, language);
            for (int p = 1; p < parts.Length; p++)
            {
                string mod = parts[p].Trim();
                if (mod == "upper") value = LangRules.Upper(value, language);
                else if (mod == "lower") value = LangRules.Lower(value, language);
                else if (mod == "cap") value = LangRules.Capitalize(value, language);
                else if (language == Languages.French && FrenchWords.TryApply(mod, value, out string french)) value = french;
                else if (TurkishSuffix.TryParse(mod, out var kind)) value = TurkishSuffix.Attach(value, kind);
                else if (language == Languages.Portuguese && PortugueseArticle.TryApply(mod, value, out string bent)) value = bent;
            }

            return value;
        }

        internal static bool IsNumber(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            foreach (char c in value)
                if (!char.IsDigit(c) && c != ',' && c != '.') return false;
            return true;
        }

        /// <summary>{n, plural, one {...} other {...}}: the block for the number's category, # standing for the number.</summary>
        private static string Plural(string inner, IReadOnlyDictionary<string, string> slots, string language)
        {
            int comma = inner.IndexOf(',');
            string name = inner.Substring(0, comma).Trim();
            string raw = slots != null && slots.TryGetValue(name, out string v) ? v : "0";
            string category = LangRules.Plural(language, LangRules.Value(raw));
            int at = inner.IndexOf(',', comma + 1);
            if (at < 0) return raw;
            string body = inner.Substring(at + 1);
            string chosen = null, other = null;
            int k = 0;
            while (k < body.Length)
            {
                int open = body.IndexOf('{', k);
                if (open < 0) break;
                string label = body.Substring(k, open - k).Trim();
                int close = Matching(body, open);
                if (close < 0) break;
                string block = body.Substring(open + 1, close - open - 1);
                if (label == category || label == "=" + raw) chosen = chosen ?? block;
                if (label == "other") other = block;
                k = close + 1;
            }

            string text = (chosen ?? other ?? string.Empty).Replace("#", LangRules.Number(raw, language));
            return Render(text, slots, language);
        }

        private static int Matching(string text, int open)
        {
            int depth = 0;
            for (int i = open; i < text.Length; i++)
            {
                if (text[i] == '{') depth++;
                else if (text[i] == '}' && --depth == 0) return i;
            }

            return -1;
        }

        /// <summary>A key with named slots, turned into a pattern that reads the slots back out of English text.</summary>
        private sealed class Template
        {
            private readonly Regex _pattern;
            private readonly Regex _folded;
            private readonly string _anchor;
            private readonly string _translation;
            private readonly List<string> _names = new List<string>();

            public Template(string key, string translation)
            {
                _translation = translation;
                var sb = new StringBuilder("^");
                int at = 0;
                string longest = string.Empty;
                foreach (Match m in SlotPattern.Matches(key))
                {
                    string literal = key.Substring(at, m.Index - at);
                    if (literal.Length > longest.Length) longest = literal;
                    Literal += literal.Length;
                    sb.Append(Regex.Escape(literal));
                    string name = m.Groups[1].Value;
                    if (char.IsDigit(name[0])) sb.Append("(?<n").Append(name).Append(">[-+]?\\d[\\d,]*(?:\\.\\d+)?)");
                    // A slot never swallows a " · " the key does not have: "GENERATION I  ·  BAYRAK" is two parts, not one generation.
                    // Nor a new line: "0.7% less damage taken\n+1 max HP" is two lines of an item, not one number with a long sign.
                    else if (!_names.Contains(name)) sb.Append("(?<").Append(name).Append(Reach(key));
                    else sb.Append("\\k<").Append(name).Append('>');
                    if (!_names.Contains(name)) _names.Add(name);
                    at = m.Index + m.Length;
                }

                string tail = key.Substring(at);
                if (tail.Length > longest.Length) longest = tail;
                Literal += tail.Length;
                sb.Append(Regex.Escape(tail)).Append('$');
                _anchor = longest;
                _pattern = new Regex(sb.ToString(), RegexOptions.CultureInvariant | RegexOptions.Singleline);
                _folded = new Regex(sb.ToString(), RegexOptions.CultureInvariant | RegexOptions.Singleline | RegexOptions.IgnoreCase);
                Key = key;
            }

            /// <summary>What a named slot may hold: anything but the separators its key does not have itself.</summary>
            private static string Reach(string key)
            {
                string not = (key.IndexOf('\u00B7') >= 0 ? string.Empty : "\u00B7") + (key.IndexOf('\n') >= 0 ? string.Empty : "\\n");
                return not.Length == 0 ? ">.+?)" : ">[^" + not + "]+?)";
            }

            /// <summary>How many fixed characters the key has: more means more specific.</summary>
            public int Literal { get; }

            public string Key { get; }

            public string TryFill(Translator owner, string text, int depth, bool anyCase)
            {
                if (_anchor.Length > 0 && text.IndexOf(_anchor, anyCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) < 0) return null;
                var m = (anyCase ? _folded : _pattern).Match(text);
                if (!m.Success) return null;
                var slots = new Dictionary<string, string>(_names.Count);
                foreach (string name in _names)
                {
                    bool number = char.IsDigit(name[0]);
                    string value = m.Groups[number ? "n" + name : name].Value;
                    slots[name] = number ? value : owner.Slot(value, depth);
                }

                return Render(_translation, slots, owner.Language);
            }
        }
    }
}
