using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GaliosDen.Core.Locale
{
    /// <summary>
    /// The game's text in the player's language. The code keeps writing
    /// English; the screen translates it on the way to the glyphs (the UI's
    /// text sink calls <see cref="Translate"/>), so a label's text, saves and
    /// tests all stay English and a change of language needs only a redraw.
    /// <para>
    /// Sentences built from parts whose order or grammar differs between
    /// languages go through <see cref="Format"/>: it returns the English and
    /// remembers the template and the slot values behind it, so the sink can
    /// build the sentence again in the other language from its parts.
    /// </para>
    /// </summary>
    public static class Loc
    {
        private static readonly Dictionary<string, LocTable> Tables = new Dictionary<string, LocTable>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Translator> Translators = new Dictionary<string, Translator>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Formatted> Recent = new Dictionary<string, Formatted>(StringComparer.Ordinal);
        private static readonly Queue<string> RecentOrder = new Queue<string>();
        private const int RecentLimit = 4096;

        private static string _language = Languages.English;
        private static Translator _active;

        /// <summary>The languages the game's text is offered in: each has a complete table (a test checks it).</summary>
        public static readonly string[] Offered = { Languages.English, Languages.Turkish, Languages.German, Languages.Spanish, Languages.French, Languages.Italian, Languages.Portuguese };

        /// <summary>Raised after <see cref="Language"/> changes: everything on screen should draw again.</summary>
        public static event Action<string> Changed;

        /// <summary>True when <paramref name="code"/> is a language the text is offered in.</summary>
        public static bool IsOffered(string code) => Array.IndexOf(Offered, Languages.Normalize(code)) >= 0;

        /// <summary>
        /// The language text is shown in. A name language without a table
        /// (French, say) shows English text; "en" switches translation off.
        /// </summary>
        public static string Language => _language;

        /// <summary>The active translator, or null while the text is English.</summary>
        public static Translator Active => _active;

        /// <summary>Registers a language's table (read from its PO file). Replaces any earlier one.</summary>
        public static void Register(LocTable table)
        {
            if (table == null) return;
            Tables[table.Language] = table;
            Translators.Remove(table.Language);
            if (table.Language == _language) _active = TranslatorFor(_language);
        }

        public static bool HasTable(string code) => Tables.ContainsKey(code ?? string.Empty);

        public static LocTable TableFor(string code) => Tables.TryGetValue(code ?? string.Empty, out var t) ? t : null;

        /// <summary>
        /// Holds the text in one language whatever the game asks for (a test
        /// run that reads every screen in Turkish, say); null lets go.
        /// </summary>
        public static string Pinned { get; private set; }

        public static void Pin(string code)
        {
            Pinned = null;
            if (code != null) Use(code);
            Pinned = code == null ? null : _language;
        }

        /// <summary>Switches the text to <paramref name="code"/> (English when it is not offered or has no table) and raises <see cref="Changed"/>.</summary>
        public static void Use(string code)
        {
            if (Pinned != null) code = Pinned;
            string wanted = Languages.Normalize(code);
            if (!IsOffered(wanted) || (wanted != Languages.English && !Tables.ContainsKey(wanted))) wanted = Languages.English;
            if (wanted == _language && (wanted == Languages.English || _active != null)) return;
            _language = wanted;
            _active = wanted == Languages.English ? null : TranslatorFor(wanted);
            Changed?.Invoke(_language);
        }

        public static Translator TranslatorFor(string code)
        {
            if (!Tables.TryGetValue(code ?? string.Empty, out var table)) return null;
            if (!Translators.TryGetValue(code, out var translator))
            {
                translator = new Translator(table);
                Translators[code] = translator;
            }

            return translator;
        }

        /// <summary>English <paramref name="text"/> in the current language (the text sink).</summary>
        public static string Translate(string text, string context = null)
        {
            var active = _active;
            if (active == null || string.IsNullOrEmpty(text)) return text;
            if (Recent.Count > 0 && Recent.TryGetValue(text, out var formatted)) return formatted.In(active);
            return active.Translate(text, context);
        }

        /// <summary>A short text where it is needed as a string now (a toast's width, a sort): the translation of an exact key, else the text.</summary>
        public static string T(string english, string context = null) => Translate(english, context);

        /// <summary>
        /// Builds an English sentence from a template with named slots and
        /// remembers how, so it can be built again in the player's language:
        /// <c>Loc.Format("{heir} wed {spouse}", ("heir", a), ("spouse", b))</c>.
        /// Slot values that are English texts of the game (an item, a creature)
        /// are translated in turn; names stay. A number slot can drive a plural
        /// block in the template. The returned text is plain English.
        /// </summary>
        public static string Format(string template, params (string name, object value)[] slots)
        {
            var values = new Dictionary<string, string>(slots?.Length ?? 0, StringComparer.Ordinal);
            if (slots != null)
                foreach (var (name, value) in slots)
                    values[name] = value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : value?.ToString() ?? string.Empty;
            string english = Translator.Render(template, values, Languages.English);
            Remember(english, new Formatted(template, values));
            return english;
        }

        /// <summary>The template and slots behind a text made by <see cref="Format"/>, or false.</summary>
        public static bool TryGetFormat(string english, out string template, out IReadOnlyDictionary<string, string> slots)
        {
            if (Recent.TryGetValue(english ?? string.Empty, out var f) && f.Template != null)
            {
                template = f.Template;
                slots = f.Slots;
                return true;
            }

            template = null;
            slots = null;
            return false;
        }

        /// <summary>A text made by <see cref="Format"/>, <see cref="Join"/> or <see cref="List"/>, rebuilt in the translator's language.</summary>
        internal static bool TryComposite(string text, Translator translator, out string result)
        {
            if (Recent.Count > 0 && text != null && Recent.TryGetValue(text, out var formatted))
            {
                result = formatted.In(translator);
                return true;
            }

            result = null;
            return false;
        }

        /// <summary>Back to English with no tables (tests).</summary>
        public static void Reset()
        {
            Tables.Clear();
            Pinned = null;
            Translators.Clear();
            Recent.Clear();
            RecentOrder.Clear();
            _language = Languages.English;
            _active = null;
        }

        private sealed class Formatted
        {
            public Formatted(string template, Dictionary<string, string> slots)
            {
                Template = template;
                Slots = slots;
            }

            public Formatted(string separator, List<string> parts, bool list)
            {
                Separator = separator;
                Parts = parts;
                IsList = list;
            }

            public string Separator { get; }

            public List<string> Parts { get; }

            public bool IsList { get; }

            public string Template { get; }

            public Dictionary<string, string> Slots { get; }

            public string In(Translator translator)
            {
                if (Parts != null)
                {
                    var parts = new List<string>(Parts.Count);
                    foreach (string part in Parts) parts.Add(translator.Slot(part, 0));
                    return IsList ? ListIn(translator.Language, parts) : string.Join(Separator == ": " ? LangRules.Colon(translator.Language) + " " : Separator, parts);
                }

                string target = translator.Lookup(Template);
                if (target == null)
                {
                    if (translator.Record) translator.Misses.Add(Template);
                    return Translator.Render(Template, Slots, Languages.English);
                }

                var local = new Dictionary<string, string>(Slots.Count, StringComparer.Ordinal);
                // A number stays as it is: Fill writes it the language's way, and twice made 15 of 1.5.
                foreach (var pair in Slots) local[pair.Key] = Translator.IsNumber(pair.Value) ? pair.Value : translator.Slot(pair.Value, 0);
                return translator.Fill(target, local);
            }
        }

        /// <summary>A text in a language, built by hand (reports and tests).</summary>
        public static string In(string code, string english)
        {
            var t = code == Languages.English ? null : TranslatorFor(code);
            return t == null ? english : t.Translate(english);
        }

        /// <summary>
        /// Joins English parts (sentences of a paragraph, say) with
        /// <paramref name="separator"/> and remembers the parts, so the sink
        /// translates each one and joins them the same way.
        /// </summary>
        public static string Join(string separator, IEnumerable<string> parts)
        {
            var list = new List<string>(parts ?? Array.Empty<string>());
            string english = string.Join(separator ?? string.Empty, list);

            // One part is the part itself: remembering it would shadow (and loop on) what the part already is.
            if (list.Count > 1) Remember(english, new Formatted(separator ?? string.Empty, list, false));
            return english;
        }

        /// <summary>
        /// A list in English ("a, b and c") whose items the sink translates
        /// and joins the language's way ("a, b ve c", "a, b und c", "a, b y c").
        /// </summary>
        public static string List(IEnumerable<string> items)
        {
            var list = new List<string>(items ?? Array.Empty<string>());
            string english = ListIn(Languages.English, list);
            if (list.Count > 1) Remember(english, new Formatted(null, list, true));
            return english;
        }

        /// <summary>Items joined as a list in <paramref name="language"/>: commas, and the language's "and" before the last.</summary>
        public static string ListIn(string language, IReadOnlyList<string> items)
        {
            if (items.Count == 0) return string.Empty;
            if (items.Count == 1) return items[0];
            string and = language == Languages.Turkish ? " ve " : language == Languages.German ? " und " : language == Languages.Spanish ? " y " : language == Languages.French ? " et " : " and ";

            // Spanish writes "e" for "y" before a word that starts with the sound i ("Fuego e Hielo").
            string last = items[items.Count - 1];
            if (language == Languages.Spanish && StartsWithI(last)) and = " e ";
            if (language == Languages.Italian) and = StartsWithE(last) ? " ed " : " e ";
            if (language == Languages.Portuguese) and = " e ";
            var sb = new StringBuilder();
            for (int i = 0; i < items.Count - 1; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(items[i]);
            }

            return sb.Append(and).Append(last).ToString();
        }

        /// <summary>Italian writes "ed" for "e" before a word that starts with an e ("Arma ed Elmo").</summary>
        private static bool StartsWithE(string word)
        {
            string w = Translator.StripTags(word ?? string.Empty).TrimStart().ToLowerInvariant();
            return w.Length > 0 && "eéè".IndexOf(w[0]) >= 0;
        }

        private static bool StartsWithI(string word)
        {
            string w = Translator.StripTags(word ?? string.Empty).TrimStart().ToLowerInvariant();
            if (w.StartsWith("hie", StringComparison.Ordinal) || w.StartsWith("hia", StringComparison.Ordinal)) return false;
            return w.StartsWith("i", StringComparison.Ordinal) || w.StartsWith("í", StringComparison.Ordinal) || w.StartsWith("hi", StringComparison.Ordinal) || w.StartsWith("hí", StringComparison.Ordinal);
        }

        private static void Remember(string english, Formatted how)
        {
            if (Recent.ContainsKey(english)) Recent[english] = how;
            else
            {
                if (Recent.Count >= RecentLimit) Recent.Remove(RecentOrder.Dequeue());
                Recent[english] = how;
                RecentOrder.Enqueue(english);
            }
        }
    }
}
