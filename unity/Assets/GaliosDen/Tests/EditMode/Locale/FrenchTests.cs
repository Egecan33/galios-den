using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Locale
{
    /// <summary>French: articles, elisions, contractions, plurals, numbers and the spaces before the high marks.</summary>
    public sealed class FrenchTests
    {
        private static Translator _t;

        [OneTimeSetUp]
        public void Load()
        {
            Loc.Reset();
            Loc.Register(LocInventory.Table("fr"));
            _t = Loc.TranslatorFor("fr");
        }

        [OneTimeTearDown]
        public void Unload() => Loc.Reset();

        [TestCase("Kaan", "de Kaan")]
        [TestCase("Ayşe", "d'Ayşe")]
        [TestCase("Émile Tête de Mule", "d'Émile Tête de Mule")]
        [TestCase("Œdipe", "d'Œdipe")]
        [TestCase("Işık", "d'Işık")]
        [TestCase("Héloïse", "d'Héloïse")]
        [TestCase("Hasan", "de Hasan")]
        [TestCase("Yves", "d'Yves")]
        [TestCase("Yann", "de Yann")]
        [TestCase("Yıldız", "de Yıldız")]
        [TestCase("KAAN", "DE KAAN")]
        [TestCase("AYŞE", "D'AYŞE")]
        [TestCase("<color=#FFFFFF>Ayşe</color>", "<color=#FFFFFF>d'Ayşe</color>")]
        [TestCase("le Colosse d'os", "du Colosse d'os")]
        [TestCase("LE COLOSSE D'OS", "DU COLOSSE D'OS")]
        [TestCase("les Tréfonds", "des Tréfonds")]
        [TestCase("la Brute", "de la Brute")]
        [TestCase("l'antre", "de l'antre")]
        [TestCase("une araignée", "d'une araignée")]
        [TestCase("des squelettes", "de squelettes")]
        [TestCase("des ombres jumelles", "d'ombres jumelles")]
        public void De_contracts_and_elides(string word, string expected) => Assert.That(FrenchWords.De(word), Is.EqualTo(expected));

        [TestCase("Colosse d'os", "le Colosse d'os")]
        [TestCase("COLOSSE D'OS", "LE COLOSSE D'OS")]
        [TestCase("Le Chevalier de l'Ombre", "le Chevalier de l'Ombre")]
        [TestCase("Gabalio le Gardien", "Gabalio le Gardien")]
        [TestCase("mère Maléfice", "Mère Maléfice")]
        [TestCase("Alchimiste", "l'Alchimiste")]
        [TestCase("BRUTE", "LA BRUTE")]
        [TestCase("Gabalio le Gardien, Mère Maléfice et Colosse d'os", "Gabalio le Gardien, Mère Maléfice et le Colosse d'os")]
        [TestCase("Quelque chose", "Quelque chose")]
        public void Le_knows_the_gender_and_the_names(string word, string expected) => Assert.That(FrenchWords.Le(word), Is.EqualTo(expected));

        [TestCase("Goule", "une goule")]
        [TestCase("Squelettes", "des squelettes")]
        [TestCase("Œil des abysses", "un œil des abysses")]
        [TestCase("Colosse d'os", "le Colosse d'os")]
        [TestCase("Le Premier Gardien", "le Premier Gardien")]
        [TestCase("Mère Maléfice", "Mère Maléfice")]
        [TestCase("Toi, en mieux", "toi, en mieux")]
        [TestCase("Ombre miroir", "une ombre miroir")]
        [TestCase("Ombre de Kaan", "l'ombre de Kaan")]
        [TestCase("l'antre", "l'antre")]
        public void Un_is_for_creatures_and_le_for_the_only_one(string word, string expected) => Assert.That(FrenchWords.Un(word), Is.EqualTo(expected));

        [Test]
        public void Every_creature_boss_class_and_attack_has_a_gender()
        {
            var words = EnemyCatalog.All().Select(e => e.Name).Concat(BossCatalog.All.Select(b => b.Name)).Concat(HeroClassCatalog.All.Select(c => c.Name)).ToList();
            words.AddRange(new[] { "Strike", "Heavy Slam", "Feint", "Shadow Strike", "Twin Strike", "Charge", "Sweep", "Flurry", "Grapple", "Sigil", "Chant", "Volley", "Bomb", "Weak Spot" });
            words.AddRange(new[] { "Boss Rush", "Gauntlet", "Classic", "Daily Den", "Training Yard" });
            var unknown = words.Where(w => !FrenchWords.Knows(_t.Translate(w))).Select(w => w + " => " + _t.Translate(w)).ToList();
            Assert.That(words, Has.Count.GreaterThan(50));
            Assert.That(unknown, Is.Empty, "add the first word to FrenchWords: " + string.Join(", ", unknown));
        }

        [TestCase("Fell to Ghoul on floor 3.", "Victime d'une goule à l'étage 3.")]
        [TestCase("Fell to Skeletons on floor 1.", "Victime de squelettes à l'étage 1.")]
        [TestCase("Fell to the Hexmother on floor 6.", "Victime de Mère Maléfice à l'étage 6.")]
        [TestCase("Fell to Bone Colossus on floor 9.", "Victime du Colosse d'os à l'étage 9.")]
        [TestCase("Fell to the Shade Knight on floor 12.", "Victime du Chevalier de l'Ombre à l'étage 12.")]
        [TestCase("Fell to the den on floor 2.", "Victime de l'antre à l'étage 2.")]
        [TestCase("The Hexmother guards floor 6.", "Mère Maléfice garde l'étage 6.")]
        [TestCase("Bone Colossus guards floor 9.", "Le Colosse d'os garde l'étage 9.")]
        [TestCase("The children of Ayşe the Knight", "Les enfants d'Ayşe au Bouclier")]
        [TestCase("SHADE OF AYŞE THE STUBBORN", "OMBRE D'AYŞE TÊTE DE MULE")]
        [TestCase("ABILITY OF THE BRUTE", "CAPACITÉ DE LA BRUTE")]
        [TestCase("BEGIN GAUNTLET", "LANCER LE CALVAIRE")]
        [TestCase("No boots in the stash yet", "Pas encore de bottes en réserve")]
        [TestCase("No armor in the stash yet", "Pas encore d'armure en réserve")]
        public void Sentences_read_as_French(string english, string french) => Assert.That(_t.Translate(english), Is.EqualTo(french));

        [Test]
        public void Lists_of_bosses_get_an_article_each()
        {
            Loc.Use("fr");
            try
            {
                Assert.That(Loc.Translate(Loc.Format("Beat {bosses}.", ("bosses", Loc.List(new[] { "Gatekeeper Gabalio", "The Hexmother", "Bone Colossus" })))),
                    Is.EqualTo("A battu Gabalio le Gardien, Mère Maléfice et le Colosse d'os."));
                Assert.That(Loc.Translate(Loc.Format("Bounty paid for {bosses}: +{0} gold, +{1} shards", ("bosses", Loc.Join(", ", new[] { "Bone Colossus", "The Shade Knight" })), ("0", "1,200"), ("1", 3))),
                    Is.EqualTo("Prime payée pour le Colosse d'os, le Chevalier de l'Ombre\u00A0: +1\u00A0200 or, +3 éclats"));
            }
            finally
            {
                Loc.Use(Languages.English);
            }
        }

        [TestCase("1st", "1re")]
        [TestCase("2nd", "2e")]
        [TestCase("21st", "21e")]
        [TestCase("Your house is 1st of 10", "Ta maison est 1re sur 10")]
        [TestCase("Fell on floor 1 with 0 gold.", "Chute à l'étage 1, avec 0 pièce d'or.")]
        [TestCase("Fell on floor 8 with 1,240 gold.", "Chute à l'étage 8, avec 1\u00A0240 pièces d'or.")]
        public void Ordinals_and_plurals(string english, string french) => Assert.That(_t.Translate(english), Is.EqualTo(french));

        [Test]
        public void Numbers_percents_marks_and_lists()
        {
            Assert.That(LangRules.Plural("fr", 0), Is.EqualTo("one"));
            Assert.That(LangRules.Plural("fr", 1.5), Is.EqualTo("one"));
            Assert.That(LangRules.Plural("fr", 2), Is.EqualTo("other"));
            Assert.That(LangRules.Number("12,345.5", "fr"), Is.EqualTo("12\u00A0345,5"));
            Assert.That(LangRules.Percent("+3.2%", "fr"), Is.EqualTo("+3,2\u00A0%"));
            Assert.That(Loc.ListIn("fr", new[] { "a", "b", "c" }), Is.EqualTo("a, b et c"));
            Assert.That(LangRules.Uncapitalize("Mère Maléfice", "fr"), Is.EqualTo("Mère Maléfice"));
            Assert.That(LangRules.Uncapitalize("Le Colosse d'os", "fr"), Is.EqualTo("le Colosse d'os"));
            Assert.That(_t.Translate("\u201CMind the pointy bits.\u201D"), Is.EqualTo("\u00AB\u00A0Attention, ça pique.\u00A0\u00BB"));
            Assert.That(_t.Translate("Mastery:"), Is.EqualTo("Maîtrise\u00A0:"));
            Assert.That(_t.Translate(Loc.Join(": ", new[] { "Armor", "Boots" })), Is.EqualTo("Armure\u00A0: Bottes"));
            Assert.That(_t.Translate("Armor: Boots"), Is.EqualTo("Armure\u00A0: Bottes"));
        }

        [Test]
        public void Every_heir_title_is_French()
        {
            var english = GeneCatalog.All.Select(g => "Kaan " + g.Epithet).Concat(HeroClassCatalog.All.Select(c => "Kaan the " + c.Name)).Where(t => _t.Translate(t) == t).ToList();
            Assert.That(english, Is.Empty, string.Join(", ", english));
        }

        /// <summary>No plain space before ; : ! ? % or inside « », so a line never starts with a lone mark.</summary>
        [Test]
        public void High_marks_keep_their_word()
        {
            var bad = new List<string>();
            foreach (var e in Loc.TableFor("fr").Entries)
                if (System.Text.RegularExpressions.Regex.IsMatch(e.Text, " [;:!?%»]|« |[\u202F\u2019]")) bad.Add(e.Text);
            Assert.That(bad, Is.Empty, string.Join("\n", bad.Take(20)));
        }
    }
}
