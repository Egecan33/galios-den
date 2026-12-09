using System.Text;
using TMPro;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Draws the numbers in a lore line with the UI face's lining figures. The
    /// lore face (IM Fell English) only has old-style figures, where 0 looks
    /// like a small ring and 1 like a dotless i, so "with 0 gold" read as
    /// "with ○ gold". Set as the label's text preprocessor by
    /// <see cref="TypeKit.Apply"/>: the label's <c>text</c> stays as written,
    /// and only the drawn string wraps each run of digits in a font tag. Tags
    /// already in the text (a colour's hex digits) are left alone.
    /// </summary>
    public sealed class LiningDigits : ITextPreprocessor
    {
        /// <summary>The name the font tag asks for; <see cref="Use"/> answers it with the UI face.</summary>
        public const string FontName = "Lining";

        public static readonly LiningDigits Shared = new LiningDigits();

        private static TMP_FontAsset _face;
        private static bool _hooked;

        /// <summary>Makes <paramref name="face"/> the font that <c>&lt;font="Lining"&gt;</c> draws with.</summary>
        public static void Use(TMP_FontAsset face)
        {
            _face = face;
            if (_hooked) return;
            _hooked = true;
            TMP_Text.OnFontAssetRequest += (hash, name) => name == FontName ? _face : null;
        }

        public string PreprocessText(string text) => Wrap(text);

        /// <summary>The string as drawn: every run of digits outside a tag wrapped in the lining font.</summary>
        public static string Wrap(string text)
        {
            if (string.IsNullOrEmpty(text) || _face == null) return text;
            StringBuilder result = null;
            bool inTag = false;
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '<') inTag = true;
                else if (c == '>') inTag = false;
                if (!inTag && char.IsDigit(c))
                {
                    int end = i;
                    while (end < text.Length && char.IsDigit(text[end])) end++;
                    result ??= new StringBuilder(text, 0, i, text.Length + 32);
                    result.Append("<font=\"").Append(FontName).Append("\">").Append(text, i, end - i).Append("</font>");
                    i = end;
                    continue;
                }

                result?.Append(c);
                i++;
            }

            return result != null ? result.ToString() : text;
        }
    }
}
