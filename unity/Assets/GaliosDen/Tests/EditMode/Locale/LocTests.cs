using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Locale;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Locale
{
    public sealed class LocTests
    {
        private const string Po = @"
msgid """"
msgstr """"
""Language: tr\n""

#. the button
msgid ""Back""
msgstr ""Geri""

msgctxt ""body part""
msgid ""Back""
msgstr ""Sırt""

msgid ""Floor {0}""
msgstr ""Kat {0}""

msgid ""{0} foes""
msgstr ""{0} düşman""

msgid ""{boss} guards floor {0}.""
msgstr ""{boss}, {0}. katı bekliyor.""

msgid ""Bone Colossus""
msgstr ""Kemik Devi""

msgid ""{a} wed {b}""
msgstr ""{a} ile {b} evlendi""

msgid ""Two lines\nhere""
msgstr ""İki satır\nburada""

msgid ""Settings""
msgstr ""Ayarlar""

msgid ""Gold""
msgstr ""Altın""

msgid ""+{0}% gold""
msgstr ""+%{0} altın""

#, fuzzy
msgid ""Maybe""
msgstr ""Belki""

msgid ""Untranslated""
msgstr """"
";

        [SetUp]
        public void SetUp()
        {
            Loc.Reset();
            Loc.Register(LocTable.Parse("tr", Po));
        }

        [TearDown]
        public void TearDown() => Loc.Reset();

        private static Translator Tr => Loc.TranslatorFor("tr");

        [Test]
        public void ParsesEntriesContextsAndFlags()
        {
            var table = Loc.TableFor("tr");
            Assert.That(table.TryGet("Back", null, out var back) && back.Text == "Geri" && back.Note == "the button");
            Assert.That(table.TryGet("Back", "body part", out var body) && body.Text == "Sırt");
            Assert.That(table.TryGet("Maybe", null, out var maybe) && maybe.Fuzzy && !maybe.Translated);
            Assert.That(table.TryGet("Untranslated", null, out var none) && !none.Translated);
            Assert.That(table.TryGet("Two lines\nhere", null, out var lines) && lines.Text == "İki satır\nburada");
        }

        [Test]
        public void WriteThenParseKeepsEverything()
        {
            var table = Loc.TableFor("tr");
            var again = LocTable.Parse("tr", table.Write("header line"));
            Assert.That(again.Count, Is.EqualTo(table.Count));
            foreach (var e in table.Entries)
            {
                Assert.That(again.TryGet(e.Key, e.Context, out var copy), e.Key);
                Assert.That(copy.Text, Is.EqualTo(e.Text));
                Assert.That(copy.Fuzzy, Is.EqualTo(e.Fuzzy));
            }
        }

        [Test]
        public void EnglishByDefaultAndForUnofferedLanguages()
        {
            Assert.That(Loc.Translate("Settings"), Is.EqualTo("Settings"));
            Loc.Use("fr");
            Assert.That(Loc.Language, Is.EqualTo("en"));
            Assert.That(Loc.Translate("Settings"), Is.EqualTo("Settings"));
        }

        [Test]
        public void ExactNumberedAndContextLookups()
        {
            Loc.Use("tr");
            Assert.That(Loc.Translate("Settings"), Is.EqualTo("Ayarlar"));
            Assert.That(Loc.Translate("Back"), Is.EqualTo("Geri"));
            Assert.That(Loc.Translate("Back", "body part"), Is.EqualTo("Sırt"));
            Assert.That(Loc.Translate("Floor 3"), Is.EqualTo("Kat 3"));
            Assert.That(Loc.Translate("Floor 12"), Is.EqualTo("Kat 12"));
            Assert.That(Loc.Translate("1,250 foes"), Is.EqualTo("1.250 düşman"));
            Assert.That(Loc.Translate("+15% gold"), Is.EqualTo("+%15 altın"));
            Assert.That(Loc.Translate("Two lines\nhere"), Is.EqualTo("İki satır\nburada"));
        }

        [Test]
        public void CapitalsFollowTheInputWithTurkishLetters()
        {
            Loc.Use("tr");
            Assert.That(Loc.Translate("SETTINGS"), Is.EqualTo("AYARLAR"));
            Assert.That(Loc.Translate("FLOOR 4"), Is.EqualTo("KAT 4"));
            Assert.That(Loc.Translate("gold"), Is.EqualTo("altın"));
            Assert.That(LangRules.Upper("istif ılık <b>iz</b>", "tr"), Is.EqualTo("İSTİF ILIK <b>İZ</b>"));
            Assert.That(LangRules.Lower("IŞIK İZİ", "tr"), Is.EqualTo("ışık izi"));
            Assert.That(LangRules.Upper("Straße", "de"), Is.EqualTo("STRASSE"));
            Assert.That(LangRules.Upper("istif", "en"), Is.EqualTo("ISTIF"));
        }

        [Test]
        public void TemplatesReadSlotsBackAndTranslateThem()
        {
            Loc.Use("tr");
            Assert.That(Loc.Translate("Bone Colossus guards floor 5."), Is.EqualTo("Kemik Devi, 5. katı bekliyor."));
            Assert.That(Loc.Translate("Ayla wed Kerem"), Is.EqualTo("Ayla ile Kerem evlendi"));
        }

        [Test]
        public void PartsAreTranslatedAcrossTagsLinesAndSeparators()
        {
            Loc.Use("tr");
            Assert.That(Loc.Translate("<b>Settings</b>\nFloor 2"), Is.EqualTo("<b>Ayarlar</b>\nKat 2"));
            Assert.That(Loc.Translate("Gold  ·  Floor 7"), Is.EqualTo("Altın  ·  Kat 7"));
            Assert.That(Tr.Assembled, Does.Contain("Gold  ·  Floor 7"));
        }

        [Test]
        public void MissingTextStaysEnglishAndIsReported()
        {
            Loc.Use("tr");
            Assert.That(Loc.Translate("Untranslated"), Is.EqualTo("Untranslated"));
            Assert.That(Loc.Translate("Maybe"), Is.EqualTo("Maybe"));
            Assert.That(Tr.Misses, Does.Contain("Untranslated"));
            Assert.That(Tr.Misses, Does.Contain("Maybe"));
            Assert.That(Loc.Translate("12 / 30"), Is.EqualTo("12 / 30"), "no letters, nothing to translate");
        }

        [Test]
        public void FormatRemembersTheTemplateForTheSink()
        {
            string english = Loc.Format("{a} wed {b}", ("a", "Ayla"), ("b", "Kerem"));
            Assert.That(english, Is.EqualTo("Ayla wed Kerem"));
            Loc.Use("tr");
            Assert.That(Loc.Translate(english), Is.EqualTo("Ayla ile Kerem evlendi"));
            Loc.Use("en");
            Assert.That(Loc.Translate(english), Is.EqualTo("Ayla wed Kerem"));
        }

        [Test]
        public void JoinsAndListsAreRebuiltFromTheirParts()
        {
            string para = Loc.Join(" ", new[] { "Settings", "Floor 3" });
            string list = Loc.List(new[] { "Gold", "Settings", "Bone Colossus" });
            Assert.That(list, Is.EqualTo("Gold, Settings and Bone Colossus"));
            Loc.Use("tr");
            Assert.That(Loc.Translate(para), Is.EqualTo("Ayarlar Kat 3"));
            Assert.That(Loc.Translate(list), Is.EqualTo("Altın, Ayarlar ve Kemik Devi"));
            Assert.That(Loc.ListIn("es", new[] { "Agua", "Hilo" }), Is.EqualTo("Agua e Hilo"));
            Assert.That(Loc.ListIn("es", new[] { "Fuego", "Iras" }), Is.EqualTo("Fuego e Iras"));
            Assert.That(Loc.ListIn("es", new[] { "Agua", "Hierro" }), Is.EqualTo("Agua y Hierro"));
            Assert.That(Loc.ListIn("it", new[] { "Arma", "Elmo", "Anello" }), Is.EqualTo("Arma, Elmo e Anello"));
            Assert.That(Loc.ListIn("it", new[] { "Arma", "Elmo" }), Is.EqualTo("Arma ed Elmo"));
            Assert.That(Loc.ListIn("pt", new[] { "Elmo", "Anel", "Botas" }), Is.EqualTo("Elmo, Anel e Botas"));
        }

        [Test]
        public void TemplatesMatchWhateverTheCaseAndThroughColouredWords()
        {
            Loc.Use("tr");
            Assert.That(Loc.Translate("BONE COLOSSUS GUARDS FLOOR 5."), Is.EqualTo("KEMİK DEVİ, 5. KATI BEKLİYOR."));
            Assert.That(Loc.Translate("<color=#FF0000>Bone Colossus</color> guards floor 5."), Is.EqualTo("Kemik Devi, 5. katı bekliyor."));
        }

        [Test]
        public void PluralBlocksChooseByTheLanguagesRule()
        {
            var slots = new Dictionary<string, string> { { "n", "1" } };
            const string de = "{n, plural, one {# Feind} other {# Feinde}}";
            Assert.That(Translator.Render(de, slots, "de"), Is.EqualTo("1 Feind"));
            slots["n"] = "1500";
            Assert.That(Translator.Render(de, slots, "de"), Is.EqualTo("1500 Feinde"));
            slots["n"] = "1,500";
            Assert.That(Translator.Render(de, slots, "de"), Is.EqualTo("1.500 Feinde"));
            Assert.That(LangRules.Plural("tr", 3), Is.EqualTo("other"));
            Assert.That(LangRules.Plural("es", 1), Is.EqualTo("one"));
            Assert.That(LangRules.Plural("it", 0), Is.EqualTo("other"));
            Assert.That(new[] { 0, 1, 1.5, 2 }.Select(n => LangRules.Plural("pt", n)), Is.EqualTo(new[] { "other", "one", "one", "other" }));
        }

        [Test]
        public void NumbersAreWrittenTheLanguagesWay()
        {
            Assert.That(LangRules.Number("1,200", "de"), Is.EqualTo("1.200"));
            Assert.That(LangRules.Number("1.5", "tr"), Is.EqualTo("1,5"));
            Assert.That(LangRules.Number("12,345.25", "es"), Is.EqualTo("12.345,25"));
            Assert.That(LangRules.Number("12,345.25", "it"), Is.EqualTo("12.345,25"));
            Assert.That(LangRules.Number("12,345.25", "pt"), Is.EqualTo("12.345,25"));
            Assert.That(LangRules.Number("05", "tr"), Is.EqualTo("05"));
            Assert.That(LangRules.Number("1.5", "en"), Is.EqualTo("1.5"));
        }

        [TestCase("1,474", "1.474 düşman")]
        [TestCase("1.5", "1,5 düşman")]
        [TestCase("12,345.25", "12.345,25 düşman")]
        [TestCase("12", "12 düşman")]
        public void ANumberInAFormattedSentenceIsWrittenTheLanguagesWayOnce(string number, string turkish)
        {
            string english = Loc.Format("{0} foes", ("0", number));
            Loc.Use("tr");
            Assert.That(Loc.Translate(english), Is.EqualTo(turkish));
        }

        [TestCase("46%", "tr", "%46")]
        [TestCase("3.2%", "tr", "%3,2")]
        [TestCase("+15%", "tr", "+%15")]
        [TestCase("46%", "de", "46\u00A0%")]
        [TestCase("3.2%", "es", "3,2\u00A0%")]
        [TestCase("3.2%", "it", "3,2%")]
        [TestCase("+3.2%", "pt", "+3,2%")]
        [TestCase("46%", "en", "46%")]
        [TestCase("1:05", "tr", "1:05")]
        [TestCase("%", "tr", "%")]
        public void A_percentage_on_its_own_is_written_the_languages_way(string english, string language, string expected)
        {
            Assert.That(LangRules.Percent(english, language), Is.EqualTo(expected));
        }

        [TestCase("Today: 4th, up from 8th, passed 3 houses", "Bugün: 8. sıradan 4. sıraya, 3 hane geride")]
        [TestCase("Today: 21st, a new place", "Bugün: 21. sıra, ilk kez listede")]
        [TestCase("Today: 2nd, up from 3rd", "Bugün: 3. sıradan 2. sıraya")]
        public void A_place_on_a_board_keeps_its_dot_in_Turkish(string english, string expected)
        {
            Loc.Reset();
            Loc.Register(LocInventory.Table("tr"));
            try
            {
                Assert.That(Loc.TranslatorFor("tr").Translate(english), Is.EqualTo(expected));
            }
            finally
            {
                Loc.Reset();
            }
        }

        [TestCase("3", TurkishSuffix.Case.Locative, "3'te")]
        [TestCase("3", TurkishSuffix.Case.Dative, "3'e")]
        [TestCase("6", TurkishSuffix.Case.Dative, "6'ya")]
        [TestCase("40", TurkishSuffix.Case.Accusative, "40'ı")]
        [TestCase("12", TurkishSuffix.Case.Accusative, "12'yi")]
        [TestCase("100", TurkishSuffix.Case.Ablative, "100'den")]
        [TestCase("4", TurkishSuffix.Case.Ablative, "4'ten")]
        [TestCase("1000", TurkishSuffix.Case.Locative, "1000'de")]
        [TestCase("Ayşe", TurkishSuffix.Case.Genitive, "Ayşe'nin")]
        [TestCase("Kerem", TurkishSuffix.Case.Genitive, "Kerem'in")]
        [TestCase("Doruk", TurkishSuffix.Case.Dative, "Doruk'a")]
        [TestCase("Ulaş", TurkishSuffix.Case.Locative, "Ulaş'ta")]
        [TestCase("Işık", TurkishSuffix.Case.Instrumental, "Işık'la")]
        [TestCase("Rowan", TurkishSuffix.Case.Genitive, "Rowan'ın")]
        public void TurkishEndingsFollowTheSpokenWord(string word, TurkishSuffix.Case kind, string expected)
        {
            Assert.That(TurkishSuffix.Attach(word, kind), Is.EqualTo(expected));
        }

        [Test]
        public void TemplatesCanAskForATurkishEnding()
        {
            var slots = new Dictionary<string, string> { { "name", "Ayşe" }, { "0", "3" } };
            Assert.That(Translator.Render("{name|gen} kılıcı, {0|loc} kırıldı", slots, "tr"), Is.EqualTo("Ayşe'nin kılıcı, 3'te kırıldı"));
        }

        [TestCase("A Cripta", "da Cripta")]
        [TestCase("A CRIPTA", "DA CRIPTA")]
        [TestCase("As Profundezas", "das Profundezas")]
        [TestCase("o covil", "do covil")]
        [TestCase("Gabalio", "de Gabalio")]
        [TestCase("COLOSSO DE OSSOS", "DE COLOSSO DE OSSOS")]
        [TestCase("Aranha Avantajada", "de Aranha Avantajada")]
        [TestCase("<color=#FF3300>O Cavaleiro Sombrio</color>", "<color=#FF3300>do Cavaleiro Sombrio</color>")]
        public void Portuguese_de_joins_the_article_behind_it(string name, string expected)
        {
            var slots = new Dictionary<string, string> { { "home", name } };
            Assert.That(Translator.Render("{home|de}", slots, "pt"), Is.EqualTo(expected));
        }

        [TestCase("O Guardião Gabalio", "o Guardião Gabalio")]
        [TestCase("O Guardião Gabalio, a Bruxa-Mãe e O Colosso de Ossos", "o Guardião Gabalio, a Bruxa-Mãe e o Colosso de Ossos")]
        [TestCase("Gabalio", "Gabalio")]
        [TestCase("AS PROFUNDEZAS", "AS PROFUNDEZAS")]
        public void Portuguese_articles_are_small_in_mid_sentence(string name, string expected)
        {
            var slots = new Dictionary<string, string> { { "boss", name } };
            Assert.That(Translator.Render("{boss|mid}", slots, "pt"), Is.EqualTo(expected));
        }

        [Test]
        public void NormalizeLeavesTagsAndTimersReadable()
        {
            Assert.That(Translator.Normalize("<color=#FF3300>Floor 12</color> of 30", out var n), Is.EqualTo("<color=#FF3300>Floor {0}</color> of {1}"));
            Assert.That(n, Is.EqualTo(new[] { "12", "30" }));
            Assert.That(Translator.Normalize("x1.5 in 0.8.1", out var v), Is.EqualTo("x{0} in 0.8.1"));
            Assert.That(v, Is.EqualTo(new[] { "1.5" }));
        }

        [Test]
        public void German_nouns_keep_their_capital_mid_sentence()
        {
            Assert.That(LangRules.Uncapitalize("Waffe", "de"), Is.EqualTo("Waffe"));
            Assert.That(LangRules.Uncapitalize("Die Hexenmutter", "de"), Is.EqualTo("die Hexenmutter"));
            Assert.That(LangRules.Uncapitalize("La Capa Sombría", "es"), Is.EqualTo("la Capa Sombría"));
        }

        [Test]
        public void A_key_of_slots_alone_does_not_catch_every_text()
        {
            var table = new LocTable("tr");
            table.Add(new LocEntry("{kin}", "{kin}"));
            table.Add(new LocEntry("STASH", "SANDIK"));
            var t = new Translator(table);
            Assert.That(t.Translate("STASH  ·  CREATURES"), Is.EqualTo("SANDIK  ·  CREATURES"));
        }

        [Test]
        public void A_quoted_line_and_a_label_with_a_stop_find_their_words()
        {
            var table = new LocTable("de");
            table.Add(new LocEntry("Mind the pointy bits.", "Vorsicht, spitz."));
            table.Add(new LocEntry("Mastery", "Meisterschaft"));
            var t = new Translator(table);
            Assert.That(t.Translate("\u201CMind the pointy bits.\u201D"), Is.EqualTo("\u201EVorsicht, spitz.\u201C"));
            Assert.That(t.Translate("Mastery."), Is.EqualTo("Meisterschaft."));
            Assert.That(t.Translate("Mastery:"), Is.EqualTo("Meisterschaft:"));
        }

        [Test]
        public void A_slot_does_not_reach_across_a_separator()
        {
            var table = new LocTable("tr");
            table.Add(new LocEntry("GENERATION {gen}", "{gen}. KUŞAK"));
            var t = new Translator(table);
            Assert.That(t.Translate("GENERATION I  \u00B7  BAYRAK"), Is.EqualTo("I. KUŞAK  \u00B7  BAYRAK"));
        }

        [Test]
        public void A_slot_does_not_reach_across_a_line()
        {
            var table = new LocTable("tr");
            table.Add(new LocEntry("{sign}{n} max HP", "Azami can {sign}{n}"));
            table.Add(new LocEntry("+{0} max HP", "+{0} azami can"));
            table.Add(new LocEntry("{0}% less damage taken", "Alınan hasar -%{0}"));
            var t = new Translator(table);
            Assert.That(t.Translate("0.7% less damage taken\n+1 max HP"), Is.EqualTo("Alınan hasar -%0,7\n+1 azami can"));
        }

        [Test]
        public void A_name_and_a_rule_with_its_own_colon_cut_once()
        {
            var table = new LocTable("tr");
            table.Add(new LocEntry("Bulwark", "Siper"));
            table.Add(new LocEntry("Once per fight: the next {0} failed challenges deal half damage", "Dövüş başına bir kez: sonraki {0} başarısız sınama yarı hasar verir"));
            var t = new Translator(table);
            Assert.That(t.Translate("Bulwark: Once per fight: the next 2 failed challenges deal half damage"),
                Is.EqualTo("Siper: Dövüş başına bir kez: sonraki 2 başarısız sınama yarı hasar verir"));
        }
    }
}
