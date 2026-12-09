using System;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The player names the house: the rules for a typed name, renaming, and the save.</summary>
    public sealed class HouseNameTests
    {
        [TestCase("Kestrel", "Kestrel")]
        [TestCase("  Kestrel  ", "Kestrel")]
        [TestCase("kestrel", "Kestrel")]
        [TestCase("Castelo   Branco", "Castelo Branco")]
        [TestCase("castelo\tbranco", "Castelo branco")]
        [TestCase("Corte-Real", "Corte-Real")]
        [TestCase("O'Dell", "O'Dell")]
        [TestCase("O’Dell", "O'Dell")]
        [TestCase("d'Aubigny", "D'Aubigny")]
        [TestCase("Yıldız", "Yıldız")]
        [TestCase("ateş", "Ateş")]
        [TestCase("Weißdorn", "Weißdorn")]
        [TestCase("épervier", "Épervier")]
        [TestCase("Zúñiga", "Zúñiga")]
        [TestCase("Guimarães", "Guimarães")]
        [TestCase("Li", "Li")]
        [TestCase("Abcdefghijklmnop", "Abcdefghijklmnop")]
        public void A_good_name_is_kept_trimmed_and_capitalised(string typed, string stored)
        {
            Assert.That(HouseName.Clean(typed, out string name), Is.EqualTo(HouseNameCheck.Ok), typed);
            Assert.That(name, Is.EqualTo(stored));
            Assert.That(HouseName.IsValid(typed), Is.True);
        }

        [TestCase(null, HouseNameCheck.Empty)]
        [TestCase("", HouseNameCheck.Empty)]
        [TestCase("   ", HouseNameCheck.Empty)]
        [TestCase("A", HouseNameCheck.TooShort)]
        [TestCase(" x ", HouseNameCheck.TooShort)]
        [TestCase("Abcdefghijklmnopq", HouseNameCheck.TooLong)]
        [TestCase("The Very Long House Name", HouseNameCheck.TooLong)]
        [TestCase("House7", HouseNameCheck.BadCharacter)]
        [TestCase("Bay_rak", HouseNameCheck.BadCharacter)]
        [TestCase("Bayrak!", HouseNameCheck.BadCharacter)]
        [TestCase("<b>Bold</b>", HouseNameCheck.BadCharacter)]
        [TestCase("<color=red>Red", HouseNameCheck.BadCharacter)]
        [TestCase("Bay>rak", HouseNameCheck.BadCharacter)]
        [TestCase("Иванов", HouseNameCheck.BadCharacter)]
        [TestCase("山田", HouseNameCheck.BadCharacter)]
        [TestCase("-Kaya", HouseNameCheck.BadShape)]
        [TestCase("Kaya-", HouseNameCheck.BadShape)]
        [TestCase("Kaya'", HouseNameCheck.BadShape)]
        [TestCase("Ka--ya", HouseNameCheck.BadShape)]
        [TestCase("Ka -ya", HouseNameCheck.BadShape)]
        [TestCase("''", HouseNameCheck.BadShape)]
        public void A_bad_name_is_refused_with_the_reason(string typed, HouseNameCheck reason)
        {
            Assert.That(HouseName.Clean(typed, out string name), Is.EqualTo(reason), typed ?? "null");
            Assert.That(name, Is.Null);
            Assert.That(HouseName.IsValid(typed), Is.False);
            Assert.That(HouseName.Explain(reason), Is.Not.Empty);
        }

        [Test]
        public void A_letter_the_fonts_cannot_draw_is_written_plain()
        {
            Assert.That(NameLetters.IsDrawn('ĉ'), Is.False, "the test needs a Latin letter the fonts lack");
            Assert.That(HouseName.Clean("Ĉapelo", out string esperanto), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(esperanto, Is.EqualTo("Capelo"));
            Assert.That(HouseName.Clean("Nguyễn", out string vietnamese), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(vietnamese, Is.EqualTo("Nguyen"));
            Assert.That(HouseName.Clean("STRAẞE", out string street), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(street, Is.EqualTo("STRASSE"));

            // Folding can make a name longer, and the limit is on what is stored.
            Assert.That(HouseName.Clean("ẞẞẞẞẞẞẞẞ", out string sixteen), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(sixteen.Length, Is.EqualTo(16));
            Assert.That(HouseName.Clean("ẞẞẞẞẞẞẞẞẞ", out _), Is.EqualTo(HouseNameCheck.TooLong));
        }

        [Test]
        public void The_first_capital_follows_turkish_when_the_name_or_the_language_is_turkish()
        {
            Assert.That(HouseName.Clean("inci", out string english), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(english, Is.EqualTo("Inci"));
            Assert.That(HouseName.Clean("inci", out string turkish, "tr"), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(turkish, Is.EqualTo("İnci"));
            Assert.That(HouseName.Clean("ışık", out string dotless), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(dotless, Is.EqualTo("Işık"));
            Assert.That(HouseName.Clean("iğde", out string marked), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(marked, Is.EqualTo("İğde"), "a Turkish-only letter makes the name Turkish");
        }

        [Test]
        public void Only_letters_and_joiners_may_be_typed()
        {
            foreach (char c in "aZğßéĉ '-’") Assert.That(HouseName.Allows(c), Is.True, c.ToString());
            foreach (char c in "0<>_!@\n\t/\\Ж山") Assert.That(HouseName.Allows(c), Is.False, ((int)c).ToString());
        }

        [Test]
        public void A_new_house_awaits_its_name_until_the_player_gives_one()
        {
            var family = Bloodline.Found(new TestNursery(), new SeededRandom(3));
            string rolled = family.FamilyName;
            Assert.That(family.AwaitsName, Is.True);

            Assert.That(family.Rename("x"), Is.EqualTo(HouseNameCheck.TooShort));
            Assert.That(family.Rename("<i>Kaya</i>"), Is.EqualTo(HouseNameCheck.BadCharacter));
            Assert.That(family.FamilyName, Is.EqualTo(rolled), "a refused name changes nothing");
            Assert.That(family.AwaitsName, Is.True);

            Assert.That(family.Rename("  falcon  crest "), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(family.FamilyName, Is.EqualTo("Falcon crest"));
            Assert.That(family.AwaitsName, Is.False);

            Assert.That(family.Rename("Ravenhurst"), Is.EqualTo(HouseNameCheck.Ok), "renaming is free and unlimited");
            Assert.That(family.Rename("Kestrel"), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(family.FamilyName, Is.EqualTo("Kestrel"));
        }

        [Test]
        public void Keeping_the_suggestion_names_the_house_too()
        {
            var family = Bloodline.Found(new TestNursery(), new SeededRandom(3));
            string rolled = family.FamilyName;
            Assert.That(family.Rename(rolled), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(family.FamilyName, Is.EqualTo(rolled));
            Assert.That(family.AwaitsName, Is.False);
        }

        [Test]
        public void The_family_says_when_its_house_is_renamed()
        {
            var family = Progression.NewGame(new SeededRandom(8));
            int changes = 0;
            family.Changed += () => changes++;
            Assert.That(family.AwaitsHouseName, Is.True);

            Assert.That(family.RenameHouse("no1"), Is.EqualTo(HouseNameCheck.BadCharacter));
            Assert.That(changes, Is.EqualTo(0));
            Assert.That(family.AwaitsHouseName, Is.True);

            Assert.That(family.RenameHouse("Kestrel"), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(family.Bloodline.FamilyName, Is.EqualTo("Kestrel"));
            Assert.That(family.AwaitsHouseName, Is.False);
        }

        [Test]
        public void The_house_name_and_whether_it_was_chosen_survive_a_save()
        {
            var family = Progression.NewGame(new SeededRandom(8), "tr");
            var unnamed = new Progression(family.ToSaveData());
            Assert.That(unnamed.Bloodline.FamilyName, Is.EqualTo(family.Bloodline.FamilyName));
            Assert.That(unnamed.AwaitsHouseName, Is.True, "a house that was never named still asks after a reload");

            Assert.That(unnamed.RenameHouse("Yıldız Hanı"), Is.EqualTo(HouseNameCheck.Ok));
            var named = new Progression(unnamed.ToSaveData());
            Assert.That(named.Bloodline.FamilyName, Is.EqualTo("Yıldız Hanı"));
            Assert.That(named.AwaitsHouseName, Is.False);
        }

        [Test]
        public void A_save_from_before_naming_keeps_its_house_and_is_not_asked()
        {
            var save = Progression.NewGame(new SeededRandom(8)).ToSaveData();
            save.bloodline.familyName = "Bayrak";
            save.bloodline.namePending = false; // what an old save reads as: the field is missing
            var loaded = new Progression(save);
            Assert.That(loaded.Bloodline.FamilyName, Is.EqualTo("Bayrak"));
            Assert.That(loaded.AwaitsHouseName, Is.False);
            Assert.That(loaded.RenameHouse("Kestrel"), Is.EqualTo(HouseNameCheck.Ok), "an old save can rename too");
            Assert.That(new Progression(loaded.ToSaveData()).Bloodline.FamilyName, Is.EqualTo("Kestrel"));
        }

        [Test]
        public void A_saved_name_the_rules_refuse_is_kept_without_its_brackets()
        {
            var save = Progression.NewGame(new SeededRandom(8)).ToSaveData();
            save.bloodline.namePending = false;

            save.bloodline.familyName = "The Extremely Long House";
            Assert.That(new Progression(save).Bloodline.FamilyName, Is.EqualTo("The Extremely Long House"));

            save.bloodline.familyName = "<size=300>Kaya</size>";
            string loaded = new Progression(save).Bloodline.FamilyName;
            Assert.That(loaded.IndexOf('<') < 0 && loaded.IndexOf('>') < 0, Is.True, loaded);

            save.bloodline.familyName = "   ";
            var blank = new Progression(save);
            Assert.That(blank.Bloodline.FamilyName, Is.EqualTo(Names.Families[0]));
            Assert.That(blank.AwaitsHouseName, Is.True, "a house with no name asks for one");
        }
    }
}
