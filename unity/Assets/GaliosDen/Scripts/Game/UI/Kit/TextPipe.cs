using System;
using System.Collections.Generic;
using System.Text;
using GaliosDen.Core.Locale;
using TMPro;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The one place every label's text passes on its way to the glyphs
    /// (TextMesh Pro's preprocessor hook). In order: the English is
    /// translated into the player's language (<see cref="Loc"/>), cased the
    /// way the language writes capitals, given lining figures in the lore
    /// faces, and last read by a sense that scrambles words (Word-Blind).
    /// A label's <c>text</c> is never changed, so code and tests that read
    /// it back still get the English, and a change of language is only a
    /// redraw.
    /// </summary>
    public sealed class TextPipe : ITextPreprocessor
    {
        private static readonly List<TextPipe> Live = new List<TextPipe>(1024);
        private static readonly StringBuilder Builder = new StringBuilder(256);
        private static int _tidyAt = 2048;
        private static bool _hooked;

        private readonly TMP_Text _label;

        private TextPipe(TMP_Text label)
        {
            _label = label;
        }

        /// <summary>The display face (Cinzel): its small letters are small capitals, so a Turkish i needs its dot drawn on.</summary>
        public static TMP_FontAsset Display { get; set; }

        /// <summary>Old-style figures replaced by lining ones (the lore faces).</summary>
        public bool Lining { get; set; }

        /// <summary>Text that is never translated: what the player typed, a name on its own.</summary>
        public bool Verbatim { get; set; }

        /// <summary>Never scrambled by Word-Blind (the sense's own picture).</summary>
        public bool Unscrambled { get; set; }

        /// <summary>For running text on a wide label: the last words of a paragraph stay together, so none stands alone on its last line.</summary>
        public bool Tied { get; set; }

        /// <summary>A sense that reads the words last (Word-Blind's reader), or null.</summary>
        public ITextPreprocessor Scramble
        {
            get => _scramble;
            set
            {
                // Scrambled words run wider than the ones a label was measured for: a label that fits its size may go smaller while they show.
                if (_label != null && _label.enableAutoSizing && (value != null) != (_scramble != null))
                {
                    if (value != null) _leastSize = _label.fontSizeMin;
                    _label.fontSizeMin = value != null ? _leastSize * 0.62f : _leastSize;
                }

                _scramble = value;
            }
        }

        private ITextPreprocessor _scramble;
        private float _leastSize;

        /// <summary>The table context for this label, where one English word needs two translations.</summary>
        public string Context { get; set; }

        /// <summary>The label's pipe, attached (keeping any reader it had) when it has none.</summary>
        public static TextPipe On(TMP_Text label)
        {
            if (label == null) return null;
            if (label.textPreprocessor is TextPipe pipe) return pipe;
            pipe = new TextPipe(label);
            if (label.textPreprocessor is LiningDigits) pipe.Lining = true;
            else if (label.textPreprocessor != null) pipe.Scramble = label.textPreprocessor;
            label.textPreprocessor = pipe;
            Hook();
            Live.Add(pipe);
            if (Live.Count > _tidyAt)
            {
                Live.RemoveAll(p => p._label == null);
                _tidyAt = Live.Count * 2 + 1024;
            }

            return pipe;
        }

        /// <summary>A label whose text is a name or the player's own words: shown as written.</summary>
        public static void Keep(TMP_Text label)
        {
            var pipe = On(label);
            if (pipe != null) pipe.Verbatim = true;
        }

        public string PreprocessText(string text) => Through(text, true);

        /// <summary>What <paramref name="text"/> would show as on this label, without the sense that scrambles.</summary>
        public string Shown(string text) => Through(text, false);

        private string Through(string text, bool senses)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string shown = Verbatim ? text : Loc.Translate(text, Context);
            string language = Loc.Language;
            if (language != Languages.English && !Verbatim)
            {
                if ((_label.fontStyle & FontStyles.UpperCase) != 0) shown = LangRules.Upper(shown, language);
                else if (language == Languages.Turkish && Display != null && _label.font == Display) shown = DottedCapitalI(shown);
                if (language != Languages.Turkish) shown = PercentTogether(shown);
                if (language == Languages.Turkish || language == Languages.German) shown = OrdinalTogether(shown);
            }

            if (Tied) shown = TieLastWords(shown);

            if (Lining) shown = LiningDigits.Wrap(shown);
            if (senses && Scramble != null && !Unscrambled) shown = Scramble.PreprocessText(shown);
            return shown;
        }

        /// <summary>German and Spanish write "25 %": the sign never starts a line without its number.</summary>
        public static string PercentTogether(string text)
        {
            int at = text.IndexOf(" %", StringComparison.Ordinal);
            if (at < 1) return text;
            Builder.Length = 0;
            Builder.Append(text);
            for (; at >= 1; at = text.IndexOf(" %", at + 2, StringComparison.Ordinal))
                if (char.IsDigit(text[at - 1]) || text[at - 1] == '>') Builder[at] = '\u00A0';
            return Builder.ToString();
        }

        /// <summary>Turkish and German write "4. kat", "4. Stock": the number never ends a line without its word.</summary>
        public static string OrdinalTogether(string text)
        {
            int at = text.IndexOf(". ", StringComparison.Ordinal);
            if (at < 1) return text;
            Builder.Length = 0;
            Builder.Append(text);
            for (; at >= 1; at = text.IndexOf(". ", at + 2, StringComparison.Ordinal))
                if (char.IsDigit(text[at - 1])) Builder[at + 1] = '\u00A0';
            return Builder.ToString();
        }

        /// <summary>Paragraphs shorter than this are left as they are: they stand on one line.</summary>
        private const int TieFrom = 30;

        /// <summary>The most letters tied together at a paragraph's end.</summary>
        private const int TieMost = 24;

        /// <summary>Ties the last two words of every paragraph (three where the last two are very short) with unbreakable spaces.</summary>
        public static string TieLastWords(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length < TieFrom) return text;
            Builder.Length = 0;
            Builder.Append(text);
            for (int from = 0; from < text.Length;)
            {
                int end = text.IndexOf('\n', from);
                if (end < 0) end = text.Length;
                if (end - from >= TieFrom)
                {
                    int at = end - 1;
                    for (int ties = 0; ties < 2; ties++)
                    {
                        // Past a mark that stands apart ("·", "=") and past the word, to the space before it.
                        int space = text.LastIndexOf(' ', at, at - from + 1);
                        if (space <= from) break;
                        int before = text.LastIndexOf(' ', space - 1, space - from);
                        if (end - before - 1 > TieMost || (ties == 1 && end - space - 1 > 9)) break;
                        Builder[space] = '\u00A0';
                        at = space - 1;
                    }
                }

                from = end + 1;
            }

            return Builder.ToString();
        }

        /// <summary>
        /// The display face draws its small letters as small capitals, and its
        /// small i has no dot: Turkish "Bilgi" would read as BILGI. Each i is
        /// drawn as a capital İ at small-capital height instead (ı stays
        /// dotless). Tags are left alone.
        /// </summary>
        public static string DottedCapitalI(string text)
        {
            if (text.IndexOf('i') < 0) return text;
            Builder.Length = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int close = c == '<' ? LangRules.TagEnd(text, i) : -1;
                if (close > i)
                {
                    Builder.Append(text, i, close - i + 1);
                    i = close;
                    continue;
                }

                if (c == 'i') Builder.Append(SmallDottedI);
                else Builder.Append(c);
            }

            return Builder.ToString();
        }

        /// <summary>A capital İ scaled to the display face's small-capital height (600 of 700 units).</summary>
        public const string SmallDottedI = "<size=86%>İ</size>";

        /// <summary>
        /// The size of <paramref name="text"/> as this label would show it,
        /// translated (TextMesh Pro's own <c>GetPreferredValues(string)</c>
        /// measures the raw English, skipping the pipe).
        /// </summary>
        public static Vector2 Preferred(TMP_Text label, string text, float width = 0f, float height = 0f)
        {
            if (label == null) return Vector2.zero;
            string shown = label.textPreprocessor is TextPipe pipe ? pipe.Shown(text) : text;
            return width > 0f || height > 0f ? label.GetPreferredValues(shown, width, height) : label.GetPreferredValues(shown);
        }

        /// <summary>Every label with a pipe reads its text again: the language changed.</summary>
        public static void RedrawAll()
        {
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var label = Live[i]._label;
                if (label == null)
                {
                    Live.RemoveAt(i);
                    continue;
                }

                label.havePropertiesChanged = true;
                label.SetAllDirty();

                // A button centres its icon and words by the words' width.
                var parent = label.transform.parent;
                var button = parent != null ? parent.GetComponent<CarvedButton>() : null;
                if (button != null && button.Label == label) button.LayoutIcon();
            }
        }

        private static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            LocTables.Load();
            Loc.Changed += _ => RedrawAll();
        }
    }
}
