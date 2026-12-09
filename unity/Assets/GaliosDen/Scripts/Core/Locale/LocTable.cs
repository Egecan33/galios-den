using System;
using System.Collections.Generic;
using System.Text;

namespace GaliosDen.Core.Locale
{
    /// <summary>One entry of a language table: an English source text and what it becomes.</summary>
    public sealed class LocEntry
    {
        public LocEntry(string key, string text, string context = null, string note = null, string source = null)
        {
            Key = key ?? string.Empty;
            Text = text ?? string.Empty;
            Context = string.IsNullOrEmpty(context) ? null : context;
            Note = note;
            Source = source;
        }

        /// <summary>The English text or template, exactly as the code writes it (numbers as {0}, {1}...).</summary>
        public string Key { get; }

        /// <summary>The translation; empty means "not translated yet" (the English shows).</summary>
        public string Text { get; set; }

        /// <summary>Set where one English text needs two translations ("Back" the button, "back" the body part).</summary>
        public string Context { get; }

        /// <summary>A note for the translator (a "#." line).</summary>
        public string Note { get; set; }

        /// <summary>Where the English comes from (a "#:" line).</summary>
        public string Source { get; set; }

        /// <summary>Marked "#, fuzzy": a guess that still needs a look; treated as missing.</summary>
        public bool Fuzzy { get; set; }

        public bool Translated => Text.Length > 0 && !Fuzzy;

        /// <summary>The dictionary key: context and source joined the gettext way.</summary>
        public string Id => Join(Context, Key);

        internal static string Join(string context, string key) => context == null ? key : context + "\u0004" + key;
    }

    /// <summary>
    /// A language table, read from and written as a gettext PO file: one entry
    /// per English source text, optional <c>msgctxt</c>, translator notes in
    /// <c>#.</c> lines and sources in <c>#:</c> lines. The files are plain text,
    /// easy to diff and to hand to a translator's tool.
    /// </summary>
    public sealed class LocTable
    {
        private readonly Dictionary<string, LocEntry> _byId = new Dictionary<string, LocEntry>(StringComparer.Ordinal);
        private readonly List<LocEntry> _entries = new List<LocEntry>();

        public LocTable(string language)
        {
            Language = language ?? string.Empty;
        }

        /// <summary>The language code ("tr").</summary>
        public string Language { get; }

        public IReadOnlyList<LocEntry> Entries => _entries;

        public int Count => _entries.Count;

        /// <summary>Adds or replaces an entry.</summary>
        public void Add(LocEntry entry)
        {
            if (entry == null || entry.Key.Length == 0) return;
            if (_byId.TryGetValue(entry.Id, out var old)) _entries.Remove(old);
            _byId[entry.Id] = entry;
            _entries.Add(entry);
        }

        public bool TryGet(string key, string context, out LocEntry entry) => _byId.TryGetValue(LocEntry.Join(context, key), out entry);

        /// <summary>Reads a PO file. Lines it does not understand are skipped, so a bad line never breaks the game.</summary>
        public static LocTable Parse(string language, string text)
        {
            var table = new LocTable(language);
            if (string.IsNullOrEmpty(text)) return table;

            string context = null, id = null, str = null, note = null, source = null;
            bool fuzzy = false;
            StringBuilder target = null;
            var ctxBuf = new StringBuilder();
            var idBuf = new StringBuilder();
            var strBuf = new StringBuilder();

            void Flush()
            {
                if (id != null || idBuf.Length > 0)
                {
                    string key = idBuf.ToString();
                    string value = strBuf.ToString();
                    string ctx = ctxBuf.Length > 0 ? ctxBuf.ToString() : context;
                    if (key.Length > 0) table.Add(new LocEntry(key, value, ctx, note, source) { Fuzzy = fuzzy });
                }

                context = id = str = note = source = null;
                fuzzy = false;
                target = null;
                ctxBuf.Length = idBuf.Length = strBuf.Length = 0;
            }

            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r').Trim();
                if (line.Length == 0)
                {
                    Flush();
                    continue;
                }

                if (line.StartsWith("#", StringComparison.Ordinal))
                {
                    // A comment after a complete entry starts the next one.
                    if (strBuf.Length > 0 || str != null) Flush();
                    if (line.StartsWith("#.", StringComparison.Ordinal)) note = Append(note, line.Substring(2).Trim());
                    else if (line.StartsWith("#:", StringComparison.Ordinal)) source = Append(source, line.Substring(2).Trim());
                    else if (line.StartsWith("#,", StringComparison.Ordinal) && line.Contains("fuzzy")) fuzzy = true;
                    continue;
                }

                if (line.StartsWith("msgctxt", StringComparison.Ordinal))
                {
                    if (str != null) Flush();
                    target = ctxBuf;
                    context = string.Empty;
                    target.Append(Unquote(line.Substring(7)));
                }
                else if (line.StartsWith("msgid", StringComparison.Ordinal))
                {
                    if (str != null) Flush();
                    target = idBuf;
                    id = string.Empty;
                    target.Append(Unquote(line.Substring(5)));
                }
                else if (line.StartsWith("msgstr", StringComparison.Ordinal))
                {
                    target = strBuf;
                    str = string.Empty;
                    target.Append(Unquote(line.Substring(6)));
                }
                else if (line.StartsWith("\"", StringComparison.Ordinal) && target != null)
                {
                    target.Append(Unquote(line));
                }
            }

            Flush();
            return table;
        }

        /// <summary>Writes the table as a PO file, entries in their order, with a header naming the language.</summary>
        public string Write(string header = null)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(header))
            {
                foreach (var line in header.Split('\n')) sb.Append("# ").Append(line).Append('\n');
                sb.Append('\n');
            }

            sb.Append("msgid \"\"\nmsgstr \"\"\n\"Language: ").Append(Language).Append("\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\n");
            foreach (var e in _entries)
            {
                if (!string.IsNullOrEmpty(e.Note))
                    foreach (var n in e.Note.Split('\n')) sb.Append("#. ").Append(n).Append('\n');
                if (!string.IsNullOrEmpty(e.Source))
                    foreach (var s in e.Source.Split('\n')) sb.Append("#: ").Append(s).Append('\n');
                if (e.Fuzzy) sb.Append("#, fuzzy\n");
                if (e.Context != null) sb.Append("msgctxt ").Append(Quote(e.Context)).Append('\n');
                sb.Append("msgid ").Append(Quote(e.Key)).Append('\n');
                sb.Append("msgstr ").Append(Quote(e.Text)).Append("\n\n");
            }

            return sb.ToString();
        }

        private static string Append(string to, string line) => string.IsNullOrEmpty(to) ? line : to + "\n" + line;

        public static string Quote(string s)
        {
            var sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\r': break;
                    default: sb.Append(c); break;
                }
            }

            return sb.Append('"').ToString();
        }

        private static string Unquote(string s)
        {
            s = s.Trim();
            if (s.Length < 2 || s[0] != '"' || s[s.Length - 1] != '"') return string.Empty;
            var sb = new StringBuilder(s.Length);
            for (int i = 1; i < s.Length - 1; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length - 1)
                {
                    char n = s[++i];
                    switch (n)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        default: sb.Append('\\').Append(n); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }
    }
}
