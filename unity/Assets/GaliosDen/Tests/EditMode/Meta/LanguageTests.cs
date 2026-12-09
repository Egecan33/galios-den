using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The language list, the saved language setting and how it is changed.</summary>
    public sealed class LanguageTests
    {
        [Test]
        public void The_game_has_seven_languages_with_english_first()
        {
            Assert.That(Languages.All.Select(l => l.Code), Is.EqualTo(new[] { "en", "tr", "de", "fr", "es", "it", "pt" }));
            Assert.That(Languages.Default.Code, Is.EqualTo(Languages.English));
            Assert.That(Languages.All.Select(l => l.NativeName),
                Is.EqualTo(new[] { "English", "Türkçe", "Deutsch", "Français", "Español", "Italiano", "Português" }));
            Assert.That(Languages.All.Select(l => l.EnglishName),
                Is.EqualTo(new[] { "English", "Turkish", "German", "French", "Spanish", "Italian", "Portuguese" }));
        }

        [TestCase("tr", "tr")]
        [TestCase("TR", "tr")]
        [TestCase(" de ", "de")]
        [TestCase("pt-BR", "pt")]
        [TestCase("es_MX", "es")]
        [TestCase("fr.UTF-8", "fr")]
        [TestCase("ja", "")]
        [TestCase("eng", "")]
        [TestCase("", "")]
        [TestCase(null, "")]
        public void A_locale_tag_becomes_one_of_the_codes_or_nothing(string tag, string code)
        {
            Assert.That(Languages.Normalize(tag), Is.EqualTo(code));
            Assert.That(Languages.IsSupported(tag), Is.EqualTo(code.Length > 0));
        }

        [Test]
        public void An_unknown_language_falls_back_to_english()
        {
            Assert.That(Languages.Get("ja").Code, Is.EqualTo("en"));
            Assert.That(Languages.Get(null).Code, Is.EqualTo("en"));
            Assert.That(Languages.Get("it").NativeName, Is.EqualTo("Italiano"));
            Assert.That(Languages.Resolve("ja-JP", "ko", "de-AT", "fr"), Is.EqualTo("de"));
            Assert.That(Languages.Resolve("ja-JP"), Is.EqualTo("en"));
            Assert.That(Languages.Resolve(), Is.EqualTo("en"));
        }

        [Test]
        public void A_family_founded_without_a_language_has_none()
        {
            var family = Progression.NewGame(new SeededRandom(4));
            Assert.That(family.Language, Is.EqualTo(string.Empty));
            Assert.That(family.NeedsLanguage, Is.True);
            Assert.That(family.Names, Is.SameAs(Names.Classic));
        }

        [Test]
        public void Choosing_a_language_stores_it_and_tells_listeners_once()
        {
            var family = Progression.NewGame(new SeededRandom(4));
            var heard = new List<string>();
            int changes = 0;
            family.LanguageChanged += heard.Add;
            family.Changed += () => changes++;

            family.Language = "TR";
            Assert.That(family.Language, Is.EqualTo("tr"));
            Assert.That(family.SavedLanguage, Is.EqualTo("tr"));
            Assert.That(family.NeedsLanguage, Is.False);
            Assert.That(family.Names, Is.SameAs(Names.For("tr")));
            Assert.That(heard, Is.EqualTo(new[] { "tr" }));
            Assert.That(changes, Is.EqualTo(1));

            family.Language = "tr";
            Assert.That(heard.Count, Is.EqualTo(1), "the same language again is not a change");
            Assert.That(changes, Is.EqualTo(1));

            family.Language = "klingon";
            family.Language = string.Empty;
            Assert.That(family.Language, Is.EqualTo("tr"), "an unknown code is ignored");
            Assert.That(heard.Count, Is.EqualTo(1));
        }

        [Test]
        public void A_session_language_is_used_but_never_saved()
        {
            var family = Progression.NewGame(new SeededRandom(4), "en");
            var heard = new List<string>();
            int changes = 0;
            family.LanguageChanged += heard.Add;
            family.Changed += () => changes++;

            family.UseLanguageForSession("de");
            Assert.That(family.Language, Is.EqualTo("de"));
            Assert.That(family.SavedLanguage, Is.EqualTo("en"));
            Assert.That(family.ToSaveData().settings.language, Is.EqualTo("en"));
            Assert.That(heard, Is.EqualTo(new[] { "de" }));
            Assert.That(changes, Is.EqualTo(0), "nothing to save");

            family.UseLanguageForSession("xx");
            Assert.That(family.Language, Is.EqualTo("de"));

            family.Language = "fr";
            Assert.That(family.Language, Is.EqualTo("fr"), "a real choice ends the override");
            Assert.That(family.SavedLanguage, Is.EqualTo("fr"));
            Assert.That(heard, Is.EqualTo(new[] { "de", "fr" }));
        }

        [Test]
        public void The_language_survives_a_save_and_load()
        {
            var family = Progression.NewGame(new SeededRandom(9), "pt");
            Assert.That(family.Language, Is.EqualTo("pt"));

            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.Language, Is.EqualTo("pt"));
            Assert.That(loaded.NeedsLanguage, Is.False);

            loaded.Language = "it";
            Assert.That(new Progression(loaded.ToSaveData()).Language, Is.EqualTo("it"));
        }

        [Test]
        public void A_save_from_before_languages_loads_with_none_chosen()
        {
            var save = Progression.NewGame(new SeededRandom(9)).ToSaveData();
            save.settings.language = null;
            var loaded = new Progression(save);
            Assert.That(loaded.Language, Is.EqualTo(string.Empty));
            Assert.That(loaded.NeedsLanguage, Is.True);

            save.settings = null;
            Assert.That(new Progression(save).NeedsLanguage, Is.True);

            save.settings = new SettingsRecord { language = "zz" };
            Assert.That(new Progression(save).Language, Is.EqualTo(string.Empty), "a code this build does not know is dropped");
        }
    }
}
