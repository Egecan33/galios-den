using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace GaliosDen.Core.Locale
{
    /// <summary>
    /// French articles and elisions for the words a template cannot know in
    /// advance: <c>{heir|de}</c> is "de Kaan" and "d'Ayşe", <c>{boss|le}</c>
    /// "le Colosse d'os" and plain "Gabalio le Gardien", <c>{killer|un|de}</c>
    /// "d'une goule", "de squelettes" and "du Colosse d'os". The gender comes
    /// from a small list of first words (creatures, bosses, attacks, classes,
    /// modes); FrenchTests checks that every one the game has is in it. A word
    /// the list does not know is left without an article.
    /// </summary>
    public static class FrenchWords
    {
        private const string Masculine =
            "bébé zombie vampire guerrier assassin éventreur maton arnaqueur vagabond feu fantôme mage rat flamant pingouin cyclope " +
            "grincheux mutant fossoyeur faux spectre molosse diablotin grimoire golem geôlier slime courtisan bourreau arbalétrier œil " +
            "serviteur moine colosse chevalier premier " +
            "duelliste alchimiste barde coup balayage glyphe cantique point boss calvaire antre classique";

        private const string Feminine =
            "goule araignée liche sentinelle sangsue ombre brute frappe double feinte charge rafale étreinte salve bombe cour lignée";

        private const string PluralWords = "squelettes démons chauves-souris ombres";

        /// <summary>There is only one of each: always "le", never "un".</summary>
        private static readonly string[] OneOfAKind = { "colosse", "chevalier de l'ombre", "premier gardien", "ombre de ", "ombre d'" };

        /// <summary>Names: no article, and the capital stays.</summary>
        private static readonly string[] Names = { "gabalio", "mère maléfice", "toi," };

        /// <summary>First names with a silent h ("d'Héloïse"); any other h keeps its "de" ("de Hasan", "de Hugh").</summary>
        private static readonly string[] SilentH = { "hél", "hen", "her", "hip", "hon", "hor", "hub" };

        private const string Vowels = "aàâäáãåæeéèêëiîïíìıİoôöóòõøœuùûüú";

        private static readonly Dictionary<string, char> Genders = Lexicon();

        private static readonly Regex Items = new Regex(", | et ", RegexOptions.CultureInvariant);

        /// <summary>Applies the modifier <paramref name="mod"/> ("de", "le", "un"); false when it is none of them.</summary>
        public static bool TryApply(string mod, string value, out string result)
        {
            switch (mod)
            {
                case "de": result = De(value); return true;
                case "le": result = Le(value); return true;
                case "un": result = Un(value); return true;
                default: result = value; return false;
            }
        }

        /// <summary>True for a name that keeps its capital in the middle of a sentence and takes no article.</summary>
        public static bool IsName(string text) => StartsWithAny(Bare(text), Names);

        /// <summary>True when the first word of <paramref name="text"/> has a gender here, or needs none.</summary>
        public static bool Knows(string text) => IsName(text) || GenderOf(Bare(text)) != ' ' || ArticleOf(Bare(text)).Length > 0;

        /// <summary>"de" before a word: "de Kaan", "d'Ayşe", "du Colosse d'os", "de la Brute", "d'une goule", "de squelettes".</summary>
        public static string De(string text)
        {
            if (!Open(text, out string tags, out string word, out bool capitals)) return text;
            string lower = word.ToLowerInvariant();
            string article = ArticleOf(lower);
            switch (article)
            {
                case "le ": return tags + Cased("du ", capitals) + word.Substring(3);
                case "les ": return tags + Cased("des ", capitals) + word.Substring(4);
                case "des ": return De(tags + word.Substring(4));
                case "la ":
                case "l'": return tags + Cased("de " + article, capitals) + word.Substring(article.Length);
                default: return tags + Cased(Elides(lower) ? "d'" : "de ", capitals) + word;
            }
        }

        /// <summary>The definite article before a creature, boss, attack, class or mode; each item of a list gets its own.</summary>
        public static string Le(string text)
        {
            if (!Open(text, out string tags, out string word, out bool capitals)) return text;
            string lower = word.ToLowerInvariant();
            if (IsName(word) && !Items.IsMatch(word)) return tags + char.ToUpperInvariant(word[0]) + word.Substring(1);
            if (Items.IsMatch(word)) return tags + Each(word);

            string article = ArticleOf(lower);
            if (article.Length > 0) return tags + Cased(article, capitals) + word.Substring(article.Length);
            char gender = GenderOf(lower);
            if (gender == ' ') return text;
            string with = gender == 'p' ? "les " : Elides(lower) ? "l'" : gender == 'f' ? "la " : "le ";
            return tags + Cased(with, capitals) + word;
        }

        /// <summary>The indefinite article and a small letter ("une goule"); a boss that is one of a kind keeps "le".</summary>
        public static string Un(string text)
        {
            if (!Open(text, out string tags, out string word, out bool capitals)) return text;
            string lower = word.ToLowerInvariant();
            if (lower.StartsWith("toi,", StringComparison.Ordinal)) return tags + (capitals ? word : LangRules.Uncapitalize(word, Languages.English));
            if (IsName(word) || ArticleOf(lower).Length > 0) return Le(text);
            char gender = GenderOf(lower);
            if (gender == ' ') return text;
            string noun = capitals ? word : LangRules.Uncapitalize(word, Languages.English);
            if (StartsWithAny(lower, OneOfAKind)) return Le(tags + (lower.StartsWith("ombre", StringComparison.Ordinal) ? noun : word));
            return tags + Cased(gender == 'p' ? "des " : gender == 'f' ? "une " : "un ", capitals) + noun;
        }

        private static string Each(string list)
        {
            string result = string.Empty;
            int at = 0;
            foreach (Match m in Items.Matches(list))
            {
                result += Le(list.Substring(at, m.Index - at)) + m.Value;
                at = m.Index + m.Length;
            }

            return result + Le(list.Substring(at));
        }

        /// <summary>True before a vowel sound, where "de" and "le" lose their e.</summary>
        private static bool Elides(string lower)
        {
            char first = lower[0];
            if (first == 'h') return StartsWithAny(lower, SilentH);

            // "d'Yves", but "de Yann" and "de Yıldız": the y before a vowel is a consonant.
            if (first == 'y') return lower.Length > 1 && Vowels.IndexOf(lower[1]) < 0;
            return Vowels.IndexOf(first) >= 0;
        }

        private static string ArticleOf(string lower)
        {
            foreach (string article in new[] { "le ", "la ", "les ", "l'", "des " })
                if (lower.StartsWith(article, StringComparison.Ordinal)) return article;
            return string.Empty;
        }

        private static char GenderOf(string lower)
        {
            int end = 0;
            while (end < lower.Length && (char.IsLetter(lower[end]) || lower[end] == '-')) end++;
            return Genders.TryGetValue(lower.Substring(0, end), out char gender) ? gender : ' ';
        }

        private static string Cased(string article, bool capitals) => capitals ? article.ToUpperInvariant() : article;

        /// <summary>Cuts <paramref name="text"/> into the tags it opens with and the rest; false when there is no word.</summary>
        private static bool Open(string text, out string tags, out string word, out bool capitals)
        {
            int start = 0;
            while (!string.IsNullOrEmpty(text) && start < text.Length && text[start] == '<')
            {
                int close = LangRules.TagEnd(text, start);
                if (close < 0) break;
                start = close + 1;
            }

            tags = string.IsNullOrEmpty(text) ? string.Empty : text.Substring(0, start);
            word = string.IsNullOrEmpty(text) ? string.Empty : text.Substring(start);
            capitals = word.Length > 1 && LangRules.IsAllUpper(word);
            return word.Length > 0;
        }

        private static string Bare(string text) => Translator.StripTags(text ?? string.Empty).ToLowerInvariant();

        private static bool StartsWithAny(string lower, string[] starts)
        {
            foreach (string start in starts)
                if (lower.StartsWith(start, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static Dictionary<string, char> Lexicon()
        {
            var words = new Dictionary<string, char>(StringComparer.Ordinal);
            foreach (string w in Masculine.Split(' ')) words[w] = 'm';
            foreach (string w in Feminine.Split(' ')) words[w] = 'f';
            foreach (string w in PluralWords.Split(' ')) words[w] = 'p';
            return words;
        }
    }
}
