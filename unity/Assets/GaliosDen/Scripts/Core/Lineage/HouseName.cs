using System.Text;

namespace GaliosDen.Core.Lineage
{
    /// <summary>What <see cref="HouseName.Clean"/> found in a typed house name.</summary>
    public enum HouseNameCheck
    {
        Ok,

        /// <summary>Nothing was typed.</summary>
        Empty,

        /// <summary>Fewer than <see cref="HouseName.MinLength"/> characters.</summary>
        TooShort,

        /// <summary>More than <see cref="HouseName.MaxLength"/> characters.</summary>
        TooLong,

        /// <summary>Something other than letters, spaces, hyphens and apostrophes (digits, symbols, rich-text brackets, letters no font draws).</summary>
        BadCharacter,

        /// <summary>A space, hyphen or apostrophe at an end, or two of them side by side.</summary>
        BadShape,
    }

    /// <summary>
    /// The rules for a house name the player types. A name is 2 to 16
    /// characters: letters, with single spaces, hyphens and apostrophes
    /// between them ("Castelo Branco", "Corte-Real", "O'Dell"). It is trimmed,
    /// runs of spaces become one, and its first letter is made a capital. A
    /// letter the fonts cannot draw is written plain ("ĉ" becomes "c"), so a
    /// missing-glyph box can never appear; text that is not a Latin letter is
    /// refused. Angle brackets are refused like any symbol, so a name can
    /// never carry rich-text tags into a label.
    /// </summary>
    public static class HouseName
    {
        public const int MinLength = 2;
        public const int MaxLength = 16;

        /// <summary>
        /// Checks <paramref name="typed"/> and gives the name as it will be
        /// stored. On anything but <see cref="HouseNameCheck.Ok"/>
        /// <paramref name="name"/> is null. <paramref name="language"/> only
        /// decides the first capital ("inci" becomes "İnci" in Turkish).
        /// </summary>
        public static HouseNameCheck Clean(string typed, out string name, string language = null)
        {
            name = null;
            if (string.IsNullOrWhiteSpace(typed)) return HouseNameCheck.Empty;

            var clean = new StringBuilder(typed.Length + 2);
            bool gap = false;
            foreach (char raw in typed.Trim())
            {
                if (char.IsWhiteSpace(raw))
                {
                    gap = true;
                    continue;
                }

                if (gap) clean.Append(' ');
                gap = false;

                char c = Plain(raw);
                if (c == '-' || c == '\'' || NameLetters.IsDrawn(c)) clean.Append(c);
                else if (NameLetters.TryFold(c, out string folded)) clean.Append(folded);
                else return HouseNameCheck.BadCharacter;
            }

            if (clean.Length < MinLength) return HouseNameCheck.TooShort;
            if (clean.Length > MaxLength) return HouseNameCheck.TooLong;

            for (int i = 0; i < clean.Length; i++)
            {
                if (!IsJoiner(clean[i])) continue;
                bool atEnd = i == 0 || i == clean.Length - 1;
                if (atEnd || IsJoiner(clean[i - 1])) return HouseNameCheck.BadShape;
            }

            clean[0] = NameLetters.Upper(clean[0], NameLetters.WritesTurkish(clean.ToString(), language));
            name = clean.ToString();
            return HouseNameCheck.Ok;
        }

        /// <summary>True when <paramref name="typed"/> is a name the house can take.</summary>
        public static bool IsValid(string typed) => Clean(typed, out _) == HouseNameCheck.Ok;

        /// <summary>
        /// Whether a key may go into the name field at all: a Latin letter, a
        /// space, a hyphen or an apostrophe. Digits, symbols and other
        /// scripts are dropped as they are typed; <see cref="Clean"/> still
        /// has the last word.
        /// </summary>
        public static bool Allows(char c)
        {
            c = Plain(c);
            return c == ' ' || c == '-' || c == '\'' || NameLetters.IsDrawn(c) || NameLetters.TryFold(c, out _);
        }

        /// <summary>One short line that tells the player what is wrong, or empty for <see cref="HouseNameCheck.Ok"/>.</summary>
        public static string Explain(HouseNameCheck check)
        {
            switch (check)
            {
                case HouseNameCheck.Empty:
                case HouseNameCheck.TooShort: return "A house name needs at least " + MinLength + " letters.";
                case HouseNameCheck.TooLong: return "A house name has at most " + MaxLength + " letters.";
                case HouseNameCheck.BadCharacter: return "Letters, spaces, hyphens and apostrophes only.";
                case HouseNameCheck.BadShape: return "A name begins and ends with a letter.";
                default: return string.Empty;
            }
        }

        private static bool IsJoiner(char c) => c == ' ' || c == '-' || c == '\'';

        /// <summary>Curly apostrophes and typographic hyphens as the plain keys.</summary>
        private static char Plain(char c)
        {
            switch (c)
            {
                case '‘':
                case '’':
                case 'ʼ':
                case '´':
                case '`':
                    return '\'';
                case '‐':
                case '‑':
                case '‒':
                case '–':
                case '—':
                    return '-';
                default:
                    return c;
            }
        }
    }
}
