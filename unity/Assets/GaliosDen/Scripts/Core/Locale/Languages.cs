using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Locale
{
    /// <summary>One language the game can be played in.</summary>
    public sealed class GameLanguage
    {
        internal GameLanguage(string code, string nativeName, string englishName, string letters)
        {
            Code = code;
            NativeName = nativeName;
            EnglishName = englishName;
            Letters = letters;
        }

        /// <summary>Two lower-case letters: "en", "tr", "de".</summary>
        public string Code { get; }

        /// <summary>The language in its own words ("Türkçe", "Deutsch"), for a selector.</summary>
        public string NativeName { get; }

        public string EnglishName { get; }

        /// <summary>
        /// The letters this language writes beyond A to Z, both cases. Every
        /// game font draws them (the glyph tests check it), so text and names
        /// in this language keep their true spelling.
        /// </summary>
        public string Letters { get; }

        public override string ToString() => Code;
    }

    /// <summary>
    /// The languages of the game. The saved choice is a code on
    /// <c>Progression.Language</c>; an empty code means "never chosen".
    /// </summary>
    public static class Languages
    {
        public const string English = "en";
        public const string Turkish = "tr";
        public const string German = "de";
        public const string French = "fr";
        public const string Spanish = "es";
        public const string Italian = "it";
        public const string Portuguese = "pt";

        private static readonly GameLanguage[] Table =
        {
            new GameLanguage(English, "English", "English", string.Empty),
            new GameLanguage(Turkish, "Türkçe", "Turkish", "ÇĞİÖŞÜçğıöşü"),
            new GameLanguage(German, "Deutsch", "German", "ÄÖÜäöüß"),
            new GameLanguage(French, "Français", "French", "ÀÂÆÇÈÉÊËÎÏÔŒÙÛÜŸàâæçèéêëîïôœùûüÿ"),
            new GameLanguage(Spanish, "Español", "Spanish", "ÁÉÍÑÓÚÜáéíñóúü"),
            new GameLanguage(Italian, "Italiano", "Italian", "ÀÈÉÌÍÒÓÙàèéìíòóù"),
            new GameLanguage(Portuguese, "Português", "Portuguese", "ÀÁÂÃÇÉÊÍÓÔÕÚàáâãçéêíóôõú"),
        };

        /// <summary>Every language, English first.</summary>
        public static IReadOnlyList<GameLanguage> All => Table;

        /// <summary>English: what an unknown device language falls back to.</summary>
        public static GameLanguage Default => Table[0];

        public static bool IsSupported(string code) => TryGet(code, out _);

        /// <summary>The language for a code or tag ("tr", "TR", "pt-BR"); false when the game does not have it.</summary>
        public static bool TryGet(string code, out GameLanguage language)
        {
            string wanted = Normalize(code);
            foreach (var entry in Table)
            {
                if (entry.Code == wanted)
                {
                    language = entry;
                    return true;
                }
            }

            language = null;
            return false;
        }

        /// <summary>The language for a code, or English when the code is empty or unknown.</summary>
        public static GameLanguage Get(string code) => TryGet(code, out var language) ? language : Default;

        /// <summary>
        /// A code or locale tag as one of the game's codes: "TR", "tr-TR" and
        /// "tr_TR" all give "tr". Empty when the game does not have the language.
        /// </summary>
        public static string Normalize(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return string.Empty;
            string text = tag.Trim();
            int cut = text.IndexOfAny(TagBreaks);
            if (cut >= 0) text = text.Substring(0, cut);
            if (text.Length != 2) return string.Empty;
            text = text.ToLowerInvariant();
            foreach (var entry in Table)
            {
                if (entry.Code == text) return text;
            }

            return string.Empty;
        }

        /// <summary>
        /// The first of <paramref name="tags"/> the game has, as a code, or
        /// English: how a device's preferred languages become the game's.
        /// </summary>
        public static string Resolve(params string[] tags)
        {
            if (tags != null)
            {
                foreach (var tag in tags)
                {
                    string code = Normalize(tag);
                    if (code.Length > 0) return code;
                }
            }

            return Default.Code;
        }

        private static readonly char[] TagBreaks = { '-', '_', '.', '@' };
    }
}
