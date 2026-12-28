namespace GaliosDen.Core.Locale
{
    /// <summary>
    /// Portuguese joins "de" to the article behind it: "de" + "a Cripta" is
    /// "da Cripta", never "de a Cripta". A template that needs "de" in front
    /// of a name writes <c>{home|de}</c>; the name may bring an article
    /// ("A Cripta", "o covil") or none ("Colosso de Ossos").
    /// </summary>
    public static class PortugueseContraction
    {
        /// <summary>
        /// "de" and <paramref name="value"/>, joined the Portuguese way, in
        /// capitals when the value is: "A CRIPTA" → "DA CRIPTA",
        /// "Gabalio" → "de Gabalio". Tags in front of the value stay in front.
        /// </summary>
        public static string WithDe(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            int start = 0;
            while (start < value.Length && value[start] == '<')
            {
                int close = LangRules.TagEnd(value, start);
                if (close < 0) break;
                start = close + 1;
            }

            string tags = value.Substring(0, start);
            string name = value.Substring(start);
            bool capitals = LangRules.IsAllUpper(name);
            int space = name.IndexOf(' ');
            string first = space > 0 ? name.Substring(0, space).ToLowerInvariant() : string.Empty;
            bool article = first == "o" || first == "a" || first == "os" || first == "as";
            string opening = article ? "d" + first : "de ";
            return tags + (capitals ? opening.ToUpperInvariant() : opening) + (article ? name.Substring(space) : name);
        }
    }
}
