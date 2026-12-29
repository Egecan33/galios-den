using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace GaliosDen.Core.Live
{
    /// <summary>
    /// The key a house's cloud copy is kept under (unity/DESIGN.md, "The cloud
    /// save"): sixteen letters from a source nobody can guess, shown in fours.
    /// Whoever has it can open the house, so it is the only thing a player has
    /// to write down. The alphabet is Crockford's base 32, without the letters
    /// that read as others (I, L, O) and without U.
    /// </summary>
    public static class HouseKey
    {
        public const int Length = 16;

        private static readonly string Alphabet = "0123456789abcdefghjkmnpqrstvwxyz".ToUpperInvariant();
        private const int Group = 4;

        /// <summary>A new key: sixteen letters of five bits each, from the system's cryptographic source.</summary>
        public static string Make()
        {
            var bytes = new byte[Length];
#pragma warning disable SYSLIB0023 // Named outright: RandomNumberGenerator.Create finds its class by name, which a stripped web build may not have.
            using (var source = new RNGCryptoServiceProvider()) source.GetBytes(bytes);
#pragma warning restore SYSLIB0023
            var key = new char[Length];
            for (int i = 0; i < Length; i++) key[i] = Alphabet[bytes[i] & 31];
            return new string(key);
        }

        public static bool IsKey(string key)
        {
            if (key == null || key.Length != Length) return false;
            foreach (char c in key)
                if (Alphabet.IndexOf(c) < 0) return false;
            return true;
        }

        /// <summary>The key as a player reads it, "7K3M-Q9TZ-4B8X-W2NC"; empty when there is none.</summary>
        public static string Show(string key) =>
            IsKey(key) ? key.Substring(0, 4) + "-" + key.Substring(4, 4) + "-" + key.Substring(8, 4) + "-" + key.Substring(12, 4) : string.Empty;

        /// <summary>
        /// Reads a key back however it was written down: small letters, other
        /// dashes, spaces or none, O for 0, I or L for 1, alone or somewhere in
        /// a longer text. False when the text holds no key.
        /// </summary>
        public static bool TryRead(string text, out string key)
        {
            key = null;
            if (string.IsNullOrEmpty(text)) return false;
            var words = new List<string>();
            var gaps = new List<string> { string.Empty };
            Split(text, words, gaps);

            // The text is a key and nothing else, in whatever groups.
            bool alone = true;
            foreach (string gap in gaps) alone &= IsPlain(gap);
            string all = string.Concat(words);
            if (alone && all.Length == Length) return Take(all, out key);

            for (int i = 0; i < words.Count; i++)
            {
                if (words[i].Length == Length && IsLoose(gaps[i], gaps[i + 1]) && HasDigit(words[i]) && Take(words[i], out key)) return true;
                if (i + Group > words.Count || !IsLoose(gaps[i], gaps[i + Group])) continue;
                bool fours = true, dashed = true;
                for (int k = 0; k < Group; k++) fours &= words[i + k].Length == Group;
                for (int k = 1; k < Group; k++)
                {
                    fours &= IsPlain(gaps[i + k]);
                    dashed &= gaps[i + k].IndexOf('-') >= 0;
                }

                if (!fours) continue;
                // Four words of four letters each are common; a key without a single digit is not.
                string whole = words[i] + words[i + 1] + words[i + 2] + words[i + 3];
                if ((dashed || HasDigit(whole)) && Take(whole, out key)) return true;
            }

            return false;
        }

        private static bool Take(string letters, out string key)
        {
            key = IsKey(letters) ? letters : null;
            return key != null;
        }

        /// <summary>The text as words of letters (already in the key's alphabet where they can be) and what stands between them.</summary>
        private static void Split(string text, List<string> words, List<string> gaps)
        {
            var word = new StringBuilder();
            var gap = new StringBuilder();
            foreach (char c in text)
            {
                if (c == '\u00AD' || (c >= '\u200B' && c <= '\u200F') || c == '\u2060' || c == '\uFEFF') continue; // marks nobody sees
                if (char.IsLetterOrDigit(c))
                {
                    if (word.Length == 0)
                    {
                        if (words.Count > 0) gaps.Add(gap.ToString());
                        else gaps[0] = gap.ToString();
                        gap.Clear();
                    }

                    word.Append(Letter(c));
                    continue;
                }

                if (word.Length > 0)
                {
                    words.Add(word.ToString());
                    word.Clear();
                }

                gap.Append(char.IsWhiteSpace(c) ? ' ' : c == '\u2212' || (c >= '\u2010' && c <= '\u2015') ? '-' : c);
            }

            if (word.Length > 0) words.Add(word.ToString());
            gaps.Add(word.Length > 0 || words.Count == 0 ? string.Empty : gap.ToString());
        }

        private static char Letter(char c)
        {
            if (c >= 'a' && c <= 'z') c = (char)(c - 32);
            switch (c)
            {
                case 'O': return '0';
                case 'I':
                case 'L':
                case '\u0130': // a Turkish keyboard's capital i
                case '\u0131': return '1';
                default: return c;
            }
        }

        private static bool IsPlain(string gap)
        {
            foreach (char c in gap)
                if (c != ' ' && c != '-') return false;
            return true;
        }

        /// <summary>Not a piece of something longer, such as a code or a web address.</summary>
        private static bool IsLoose(string before, string after) =>
            (before.Length == 0 || "-+/=_".IndexOf(before[before.Length - 1]) < 0) && (after.Length == 0 || "-+/=_".IndexOf(after[0]) < 0);

        /// <summary>A digit that was written as one: 0 and 1 may have been an O, an I or an L.</summary>
        private static bool HasDigit(string letters)
        {
            foreach (char c in letters)
                if (c >= '2' && c <= '9') return true;
            return false;
        }
    }
}
