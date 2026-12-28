using System;
using System.Globalization;
using System.Text;

namespace GaliosDen.Core.Locale
{
    /// <summary>
    /// The rules that differ between the game's languages, in one place:
    /// plural categories, letter case, and how numbers are written.
    /// </summary>
    public static class LangRules
    {
        /// <summary>
        /// The plural category of <paramref name="n"/>: "one" or "other". English,
        /// German and Spanish say "one" only for exactly 1. Turkish puts no plural
        /// after a number at all ("3 düşman"), so every count is "other" except 1,
        /// and the two forms are written the same.
        /// French counts 0, 1 and everything below 2 as "one" ("0 mort", "1,5 pièce").
        /// </summary>
        public static string Plural(string language, double n)
        {
            switch (language)
            {
                // Portuguese counts anything from 1 up to 2 as singular ("1,5 ponto"), and 0 as plural.
                case Languages.Portuguese:
                    return n >= 1 && n < 2 ? "one" : "other";
                case Languages.French: return n > -2 && n < 2 ? "one" : "other";
                case Languages.Turkish:
                case Languages.German:
                case Languages.Spanish:
                case Languages.Italian:
                case Languages.English:
                default:
                    return n == 1 ? "one" : "other";
            }
        }

        // ---------- Letter case ----------

        /// <summary>
        /// Upper case as the language writes it, leaving rich text tags alone:
        /// Turkish i → İ and ı → I; German ß → SS (the capital ẞ is in none of the
        /// game's display fonts, and SS is the usual spelling in capitals).
        /// </summary>
        public static string Upper(string text, string language)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var sb = new StringBuilder(text.Length + 4);
            bool turkish = language == Languages.Turkish;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int close = c == '<' ? TagEnd(text, i) : -1;
                if (close > i)
                {
                    sb.Append(text, i, close - i + 1);
                    i = close;
                    continue;
                }

                if (turkish && c == 'i') sb.Append('İ');
                else if (turkish && c == 'ı') sb.Append('I');
                else if (c == 'ß') sb.Append("SS");
                else sb.Append(char.ToUpperInvariant(c));
            }

            return sb.ToString();
        }

        /// <summary>Lower case as the language writes it (Turkish I → ı, İ → i), leaving tags alone.</summary>
        public static string Lower(string text, string language)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var sb = new StringBuilder(text.Length);
            bool turkish = language == Languages.Turkish;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int close = c == '<' ? TagEnd(text, i) : -1;
                if (close > i)
                {
                    sb.Append(text, i, close - i + 1);
                    i = close;
                    continue;
                }

                if (turkish && c == 'I') sb.Append('ı');
                else if (turkish && c == 'İ') sb.Append('i');
                else sb.Append(char.ToLowerInvariant(c));
            }

            return sb.ToString();
        }

        /// <summary>The first letter (after any tags) in upper case.</summary>
        public static string Capitalize(string text, string language) => ChangeFirst(text, language, true);

        /// <summary>
        /// The first letter (after any tags) in lower case. German keeps its
        /// capital unless the text opens with an article: a noun is written
        /// with a capital wherever it stands ("die Waffe", never "waffe").
        /// </summary>
        public static string Uncapitalize(string text, string language)
        {
            if (Languages.Normalize(language) == "de" && !OpensWithArticle(text)) return text;
            if (language == Languages.French && FrenchWords.IsName(text)) return text;
            return ChangeFirst(text, language, false);
        }

        private static readonly string[] GermanArticles = { "der", "die", "das", "den", "dem", "des", "ein", "eine", "einen", "einem", "einer", "eines" };

        private static bool OpensWithArticle(string text)
        {
            string plain = System.Text.RegularExpressions.Regex.Replace(text ?? string.Empty, "<[^>]*>", string.Empty).TrimStart();
            int end = 0;
            while (end < plain.Length && char.IsLetter(plain[end])) end++;
            string first = plain.Substring(0, end);
            foreach (string article in GermanArticles)
                if (string.Equals(first, article, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string ChangeFirst(string text, string language, bool upper)
        {
            if (string.IsNullOrEmpty(text)) return text;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int close = c == '<' ? TagEnd(text, i) : -1;
                if (close > i)
                {
                    i = close;
                    continue;
                }

                if (!char.IsLetter(c)) continue;
                string one = upper ? Upper(c.ToString(), language) : Lower(c.ToString(), language);
                return text.Substring(0, i) + one + text.Substring(i + 1);
            }

            return text;
        }

        /// <summary>True when the text has letters and none of them is lower case (tags aside).</summary>
        public static bool IsAllUpper(string text)
        {
            bool any = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int close = c == '<' ? TagEnd(text, i) : -1;
                if (close > i)
                {
                    i = close;
                    continue;
                }

                if (!char.IsLetter(c)) continue;
                if (char.IsLower(c)) return false;
                any = true;
            }

            return any;
        }

        /// <summary>The index of the '>' closing a rich text tag at <paramref name="open"/>, or -1 when it is only a less-than sign.</summary>
        public static int TagEnd(string text, int open)
        {
            if (open + 1 >= text.Length) return -1;
            char first = text[open + 1];
            if (!char.IsLetter(first) && first != '/' && first != '#') return -1;
            int limit = Math.Min(text.Length, open + 128);
            for (int i = open + 1; i < limit; i++)
            {
                if (text[i] == '>') return i;
                if (text[i] == '<') return -1;
            }

            return -1;
        }

        // ---------- Numbers ----------

        /// <summary>
        /// A number as the game's English writes it ("1,200", "1.5", "12") in the
        /// language's own way: German, Spanish and Turkish group thousands with a
        /// dot and write decimals with a comma, French groups them with a no-break
        /// space. Plain digits keep their exact
        /// spelling ("05" in a timer stays "05").
        /// </summary>
        public static string Number(string english, string language)
        {
            if (string.IsNullOrEmpty(english) || language == Languages.English) return english;
            bool grouped = english.IndexOf(',') >= 0;
            bool decimals = english.IndexOf('.') >= 0;
            if (!grouped && !decimals) return english;
            string plain = english.Replace(",", string.Empty);
            int dot = plain.IndexOf('.');
            string whole = dot >= 0 ? plain.Substring(0, dot) : plain;
            string fraction = dot >= 0 ? plain.Substring(dot + 1) : string.Empty;
            if (grouped && whole.Length > 3)
            {
                var sb = new StringBuilder();
                int lead = whole.Length % 3;
                if (lead > 0) sb.Append(whole, 0, lead);
                for (int i = lead; i < whole.Length; i += 3)
                {
                    if (sb.Length > 0) sb.Append(language == Languages.French ? '\u00A0' : '.');
                    sb.Append(whole, i, 3);
                }

                whole = sb.ToString();
            }

            return fraction.Length > 0 ? whole + "," + fraction : whole;
        }

        /// <summary>
        /// A percentage that stands alone ("46%", "+3.2%") the language's way:
        /// "%46" in Turkish, "46 %" in German, Spanish and French. Any other text comes
        /// back as it is.
        /// </summary>
        public static string Percent(string text, string language)
        {
            if (string.IsNullOrEmpty(text) || language == Languages.English || text[text.Length - 1] != '%') return text;
            int start = text[0] == '+' || text[0] == '-' || text[0] == '\u2212' ? 1 : 0;
            if (text.Length - start < 2 || !char.IsDigit(text[start])) return text;
            for (int i = start; i < text.Length - 1; i++)
                if (!char.IsDigit(text[i]) && text[i] != '.' && text[i] != ',') return text;

            string sign = text.Substring(0, start);
            string number = Number(text.Substring(start, text.Length - 1 - start), language);
            switch (language)
            {
                case Languages.Turkish: return sign + "%" + number;
                case Languages.German:
                case Languages.French:
                case Languages.Spanish: return sign + number + "\u00A0%";
                case Languages.Italian: return sign + number + "%";
                case Languages.Portuguese: return sign + number + "%";
                default: return text;
            }
        }

        /// <summary>The colon after a label: French puts a no-break space before it.</summary>
        public static string Colon(string language) => language == Languages.French ? "\u00A0:" : ":";

        /// <summary>The value of a number written the English way.</summary>
        public static double Value(string english)
        {
            double.TryParse((english ?? string.Empty).Replace(",", string.Empty), NumberStyles.Float, CultureInfo.InvariantCulture, out double v);
            return v;
        }
    }
}
