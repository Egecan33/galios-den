using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// No name can show a missing-glyph box: every letter of every name pack,
    /// of every language's alphabet and of <see cref="NameLetters.Drawn"/> is
    /// looked up in the cmap table of each game font, read from the TTF files
    /// (the TMP font assets are built from these files at start-up, with
    /// dynamic atlases, so what the file maps is what the game can draw).
    /// </summary>
    public sealed class NameGlyphTests
    {
        /// <summary>Every font a name is shown in: display, lore, lore italic and the three UI weights.</summary>
        private static readonly string[] FontFiles =
        {
            "Cinzel.ttf", "IMFellEnglish.ttf", "IMFellEnglish-Italic.ttf", "Inter-Regular.ttf", "Inter-SemiBold.ttf", "Inter-Bold.ttf",
        };

        private static Dictionary<string, HashSet<int>> _fonts;

        private static Dictionary<string, HashSet<int>> Fonts
        {
            get
            {
                if (_fonts != null) return _fonts;
                string folder = FontFolder();
                Assert.That(folder, Is.Not.Null, "Assets/GaliosDen/Fonts was not found from " + Directory.GetCurrentDirectory());
                var fonts = new Dictionary<string, HashSet<int>>();
                foreach (var file in FontFiles) fonts[file] = Cmap.Read(File.ReadAllBytes(Path.Combine(folder, file)));
                _fonts = fonts;
                return _fonts;
            }
        }

        private static string FontFolder()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    foreach (var relative in new[] { "Assets/GaliosDen/Fonts", "unity/Assets/GaliosDen/Fonts" })
                    {
                        string path = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(Path.Combine(path, FontFiles[0]))) return path;
                    }
                }
            }

            return null;
        }

        private static void AssertDrawn(string text, string what)
        {
            foreach (var font in Fonts)
            {
                foreach (char c in text)
                {
                    Assert.That(font.Value.Contains(c), Is.True,
                        font.Key + " cannot draw '" + c + "' (U+" + ((int)c).ToString("X4") + ") of " + what);
                }
            }
        }

        [Test]
        public void The_font_files_are_read()
        {
            foreach (var font in Fonts)
            {
                Assert.That(font.Value.Count, Is.GreaterThan(200), font.Key);
                AssertDrawn("ABCXYZabcxyz '-", "the plain alphabet");
            }

            // Proof that the reader can say no: the display fonts have no capital sharp s and no Cyrillic.
            Assert.That(Fonts["Cinzel.ttf"].Contains('ẞ'), Is.False);
            Assert.That(Fonts["IMFellEnglish.ttf"].Contains('Ж'), Is.False);
            Assert.That(Fonts["Inter-Regular.ttf"].Contains('Ж'), Is.True);
        }

        [Test]
        public void Every_font_draws_every_name_letter()
        {
            AssertDrawn(NameLetters.Drawn, "NameLetters.Drawn");
            Assert.That(NameLetters.Drawn.Distinct().Count(), Is.EqualTo(NameLetters.Drawn.Length), "a letter is listed twice");
            foreach (char c in NameLetters.Drawn) Assert.That(char.IsLetter(c), Is.True, c.ToString());
        }

        [Test]
        public void Every_font_draws_every_language()
        {
            foreach (var language in Languages.All)
            {
                AssertDrawn(language.NativeName, "the name of " + language.Code);
                AssertDrawn(language.Letters, "the alphabet of " + language.Code);
                foreach (char c in language.Letters) Assert.That(NameLetters.IsDrawn(c), Is.True, language.Code + " '" + c + "'");
            }
        }

        [Test]
        public void Every_font_draws_every_name_of_every_pack_also_in_capitals()
        {
            foreach (var pack in Names.Packs.Concat(new[] { Names.Classic }))
            {
                foreach (var name in pack.Given.Concat(pack.Families))
                {
                    string upper = Names.Upper(name, pack.Language);
                    AssertDrawn(name, name);
                    AssertDrawn(upper, upper);
                    foreach (char c in name + upper) Assert.That(c == ' ' || NameLetters.IsDrawn(c), Is.True, name + " '" + c + "'");
                }
            }
        }

        [Test]
        public void Capitals_of_name_letters_are_name_letters()
        {
            foreach (bool turkish in new[] { false, true })
            {
                foreach (char c in NameLetters.Drawn + "abcdefghijklmnopqrstuvwxyz")
                {
                    string upper = NameLetters.Upper(c.ToString(), turkish ? "tr" : "en");
                    Assert.That(upper.Length, Is.EqualTo(c == 'ß' ? 2 : 1), c.ToString());
                    foreach (char u in upper) Assert.That(NameLetters.IsDrawn(u), Is.True, "'" + c + "' in capitals is '" + u + "'");
                    if (char.IsLower(c)) Assert.That(upper.All(char.IsUpper), Is.True, "'" + c + "' stayed small: " + upper);
                }
            }
        }

        [Test]
        public void Names_are_upper_cased_the_way_their_language_does()
        {
            Assert.That(Names.Upper("Bayrak", "en"), Is.EqualTo("BAYRAK"));
            Assert.That(Names.Upper("Elif", "en"), Is.EqualTo("ELIF"));
            Assert.That(Names.Upper("Elif", "tr"), Is.EqualTo("ELİF"));
            Assert.That(Names.Upper("İnci", "en"), Is.EqualTo("İNCİ"), "a Turkish name stays Turkish in any language");
            Assert.That(Names.Upper("Yıldız", "de"), Is.EqualTo("YILDIZ"));
            Assert.That(Names.Upper("Ilgaz", "tr"), Is.EqualTo("ILGAZ"));
            Assert.That(Names.Upper("Ateş", null), Is.EqualTo("ATEŞ"));
            Assert.That(Names.Upper("Weißdorn", "de"), Is.EqualTo("WEISSDORN"));
            Assert.That(Names.Upper("Käthe", "de"), Is.EqualTo("KÄTHE"));
            Assert.That(Names.Upper("Héloïse", "fr"), Is.EqualTo("HÉLOÏSE"));
            Assert.That(Names.Upper("Íñigo", "es"), Is.EqualTo("ÍÑIGO"));
            Assert.That(Names.Upper("Estêvão", "pt"), Is.EqualTo("ESTÊVÃO"));
            Assert.That(Names.Upper("Castelo Branco", "pt"), Is.EqualTo("CASTELO BRANCO"));
            Assert.That(Names.Upper(null, "en"), Is.EqualTo(string.Empty));
        }

        [Test]
        public void Marked_letters_fold_to_plain_ones()
        {
            Assert.That(NameLetters.Fold("Rüzgar"), Is.EqualTo("Ruzgar"));
            Assert.That(NameLetters.Fold("İnci Yıldız"), Is.EqualTo("Inci Yildiz"));
            Assert.That(NameLetters.Fold("Weißdorn"), Is.EqualTo("Weissdorn"));
            Assert.That(NameLetters.Fold("Æsir Œuvre Þór"), Is.EqualTo("AEsir OEuvre Thor"));
            Assert.That(NameLetters.Fold("ğşıöüç ĞŞİÖÜÇ éèêàñãõ"), Is.EqualTo("gsiouc GSIOUC eeeanao"));
            Assert.That(NameLetters.Fold("Plain-Name O'Dell 7"), Is.EqualTo("Plain-Name O'Dell 7"));
            Assert.That(NameLetters.Fold(null), Is.EqualTo(string.Empty));
            foreach (char c in NameLetters.Drawn)
            {
                Assert.That(NameLetters.TryFold(c, out string plain), Is.True, c.ToString());
                Assert.That(plain.All(p => p < 128 && char.IsLetter(p)), Is.True, c + " folds to " + plain);
            }

            Assert.That(NameLetters.TryFold('Ж', out _), Is.False);
            Assert.That(NameLetters.TryFold('7', out _), Is.False);
            Assert.That(NameLetters.Same("Ruzgar", "RÜZGAR"), Is.True);
            Assert.That(NameLetters.Same("Ines", "Inès"), Is.True);
            Assert.That(NameLetters.Same("Ada", "Eda"), Is.False);
        }

        /// <summary>The Unicode cmap of a TrueType file: the code points that have a glyph (formats 4 and 12).</summary>
        private static class Cmap
        {
            public static HashSet<int> Read(byte[] font)
            {
                int tables = U16(font, 4);
                int cmap = -1;
                for (int i = 0; i < tables; i++)
                {
                    int record = 12 + i * 16;
                    if (font[record] == 'c' && font[record + 1] == 'm' && font[record + 2] == 'a' && font[record + 3] == 'p') cmap = (int)U32(font, record + 8);
                }

                Assert.That(cmap, Is.GreaterThan(0), "the font has no cmap table");
                var mapped = new HashSet<int>();
                int subtables = U16(font, cmap + 2);
                for (int i = 0; i < subtables; i++)
                {
                    int record = cmap + 4 + i * 8;
                    int platform = U16(font, record);
                    int encoding = U16(font, record + 2);
                    bool unicode = platform == 0 || (platform == 3 && (encoding == 1 || encoding == 10));
                    if (!unicode) continue;
                    int table = cmap + (int)U32(font, record + 4);
                    int format = U16(font, table);
                    if (format == 4) ReadFormat4(font, table, mapped);
                    else if (format == 12) ReadFormat12(font, table, mapped);
                }

                return mapped;
            }

            private static void ReadFormat4(byte[] font, int table, HashSet<int> mapped)
            {
                int segments = U16(font, table + 6) / 2;
                int ends = table + 14;
                int starts = ends + segments * 2 + 2;
                int deltas = starts + segments * 2;
                int offsets = deltas + segments * 2;
                for (int s = 0; s < segments; s++)
                {
                    int end = U16(font, ends + s * 2);
                    int start = U16(font, starts + s * 2);
                    int delta = U16(font, deltas + s * 2);
                    int offset = U16(font, offsets + s * 2);
                    for (int c = start; c <= end && c < 0xFFFF; c++)
                    {
                        int glyph;
                        if (offset == 0)
                        {
                            glyph = (c + delta) & 0xFFFF;
                        }
                        else
                        {
                            glyph = U16(font, offsets + s * 2 + offset + (c - start) * 2);
                            if (glyph != 0) glyph = (glyph + delta) & 0xFFFF;
                        }

                        if (glyph != 0) mapped.Add(c);
                    }
                }
            }

            private static void ReadFormat12(byte[] font, int table, HashSet<int> mapped)
            {
                long groups = U32(font, table + 12);
                for (long g = 0; g < groups; g++)
                {
                    int group = table + 16 + (int)g * 12;
                    long start = U32(font, group);
                    long end = U32(font, group + 4);
                    long glyph = U32(font, group + 8);
                    for (long c = start; c <= end && c <= 0xFFFF; c++)
                    {
                        if (glyph + (c - start) != 0) mapped.Add((int)c);
                    }
                }
            }

            private static int U16(byte[] data, int at) => (data[at] << 8) | data[at + 1];

            private static long U32(byte[] data, int at) => ((long)data[at] << 24) | ((long)data[at + 1] << 16) | ((long)data[at + 2] << 8) | data[at + 3];
        }
    }
}
