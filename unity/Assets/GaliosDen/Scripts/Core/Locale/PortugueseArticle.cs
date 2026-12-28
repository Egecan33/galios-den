using System.Text.RegularExpressions;

namespace GaliosDen.Core.Locale
{
    /// <summary>
    /// Portuguese names of places and bosses often bring their article
    /// ("A Cripta", "O Colosso de Ossos"), and a sentence around them has to
    /// bend it. A template asks for that with a modifier on the slot:
    /// <c>{home|de}</c> puts "de" in front ("da Cripta", never "de a Cripta"),
    /// <c>{boss|mid}</c> writes the article small in mid sentence.
    /// </summary>
    public static class PortugueseArticle
    {
        private static readonly Regex Opening = new Regex("^((?:<[^>]*>)*)(?:([oa]s?) )?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex InList = new Regex("(^|>|, | e )([OA]s?)(?= )", RegexOptions.CultureInvariant);

        /// <summary>Applies the modifier <paramref name="name"/> ("de", "mid"); false when it is neither.</summary>
        public static bool TryApply(string name, string value, out string result)
        {
            result = value;
            if (name != "de" && name != "mid") return false;
            if (!string.IsNullOrEmpty(value)) result = name == "de" ? WithDe(value) : Mid(value);
            return true;
        }

        /// <summary>
        /// "de" and the name, joined the Portuguese way and in capitals when the
        /// name is: "A CRIPTA" → "DA CRIPTA", "Gabalio" → "de Gabalio". Tags in
        /// front of the name stay in front.
        /// </summary>
        public static string WithDe(string value)
        {
            var opening = Opening.Match(value);
            string joined = opening.Groups[2].Success ? "d" + opening.Groups[2].Value.ToLowerInvariant() + " " : "de ";
            if (LangRules.IsAllUpper(value)) joined = joined.ToUpperInvariant();
            return opening.Groups[1].Value + joined + value.Substring(opening.Length);
        }

        /// <summary>
        /// A name, or a list of names, as it stands in mid sentence:
        /// "O Guardião Gabalio e A Bruxa-Mãe" → "o Guardião Gabalio e a Bruxa-Mãe".
        /// Capitals stay capitals.
        /// </summary>
        public static string Mid(string value) =>
            LangRules.IsAllUpper(value) ? value : InList.Replace(value, m => m.Groups[1].Value + m.Groups[2].Value.ToLowerInvariant());
    }
}
