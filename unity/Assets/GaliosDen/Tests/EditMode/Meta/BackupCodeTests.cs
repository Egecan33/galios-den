using System;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Meta
{
    /// <summary>
    /// The code a house travels in: what goes in comes out letter for letter,
    /// and a code that is cut, changed, from a newer game or no code at all is
    /// told apart and gives nothing.
    /// </summary>
    public sealed class BackupCodeTests
    {
        private const string Json = "{\"version\":2,\"wallet\":1240,\"bloodline\":{\"familyName\":\"Yıldırımoğlu\",\"heirs\":[]}}";

        /// <summary>A text as long and as varied as an old house's save.</summary>
        private static string Long()
        {
            var random = new SeededRandom(5);
            return string.Join(",", Enumerable.Range(0, 9000).Select(i => "{\"id\":" + i + ",\"name\":\"Heir" + random.Range(0, 99999) + "\",\"fate\":\"Fell\"}"));
        }

        [Test]
        public void A_text_comes_back_letter_for_letter()
        {
            foreach (var text in new[] { Json, Long(), "x" })
            {
                var read = BackupCode.Read(BackupCode.Write(text));
                Assert.That(read.Problem, Is.EqualTo(BackupProblem.None));
                Assert.That(read.Text, Is.EqualTo(text));
            }
        }

        [Test]
        public void A_code_is_far_shorter_than_the_save_and_made_only_of_letters_a_message_keeps()
        {
            string text = Long();
            string code = BackupCode.Write(text);
            Assert.That(code.Length, Is.LessThan(text.Length / 2));
            // No underscore, star, tilde or dot: a chat app would read them as formatting or as an address.
            Assert.That(code.All(c => c < 128 && (char.IsLetterOrDigit(c) || c == '-' || c == '+' || c == '/')), Is.True);
        }

        [Test]
        public void Broken_lines_and_words_around_the_code_do_no_harm()
        {
            string code = BackupCode.Write(Json);
            string wrapped = "Gabalio's Den\nThe House of Yıldırımoğlu\n\n" + string.Join("\r\n ", Chunks(code, 40)) + "\u200b\n\nSent from my phone";
            var read = BackupCode.Read(wrapped);
            Assert.That(read.Problem, Is.EqualTo(BackupProblem.None));
            Assert.That(read.Text, Is.EqualTo(Json));
        }

        private static string[] Chunks(string text, int size) =>
            Enumerable.Range(0, (text.Length + size - 1) / size).Select(i => text.Substring(i * size, Math.Min(size, text.Length - i * size))).ToArray();

        [Test]
        public void A_cut_code_says_so_wherever_it_was_cut()
        {
            string code = BackupCode.Write(Json);
            for (int length = BackupCode.Mark.Length + 2; length < code.Length; length++)
            {
                var read = BackupCode.Read(code.Substring(0, length));
                Assert.That(read.Problem, Is.EqualTo(BackupProblem.Cut), "cut to " + length);
                Assert.That(read.Text, Is.Null);
            }
        }

        [Test]
        public void One_changed_letter_anywhere_is_noticed()
        {
            string code = BackupCode.Write(Json);
            for (int i = code.IndexOf('-') + 1; i < code.Length; i++)
            {
                char other = code[i] == 'A' ? 'B' : 'A';
                var read = BackupCode.Read(code.Substring(0, i) + other + code.Substring(i + 1));
                Assert.That(read.Problem, Is.Not.EqualTo(BackupProblem.None), "letter " + i + " changed unnoticed");
                Assert.That(read.Text, Is.Null);
            }
        }

        [Test]
        public void A_code_from_a_newer_game_is_named_as_such()
        {
            string code = BackupCode.Write(Json).Replace(BackupCode.Mark + BackupCode.Version, BackupCode.Mark + (BackupCode.Version + 1));
            Assert.That(BackupCode.Read(code).Problem, Is.EqualTo(BackupProblem.Newer));
            Assert.That(BackupCode.Read(BackupCode.Mark + "12-whatever comes then").Problem, Is.EqualTo(BackupProblem.Newer));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  \n")]
        [TestCase("hello")]
        [TestCase("{\"version\":2}")]
        [TestCase("GABALIO's Den")]
        public void Anything_else_is_no_code(string text)
        {
            var read = BackupCode.Read(text);
            Assert.That(read.Problem, Is.EqualTo(BackupProblem.NotACode));
            Assert.That(read.Text, Is.Null);
        }

        [Test]
        public void The_slot_travels_with_the_code_and_cannot_be_changed()
        {
            string dev = BackupCode.Write(Json, "dev");
            Assert.That(BackupCode.Read(dev).Slot, Is.EqualTo("dev"));
            Assert.That(BackupCode.Read(BackupCode.Write(Json)).Slot, Is.EqualTo(string.Empty));
            Assert.That(BackupCode.Read(dev.Replace("-dev-", "-house-")).Problem, Is.EqualTo(BackupProblem.Changed));
        }

        [Test]
        public void Every_problem_has_one_sentence_of_its_own()
        {
            var problems = Enum.GetValues(typeof(BackupProblem)).Cast<BackupProblem>().Where(p => p != BackupProblem.None).ToList();
            var sentences = problems.Select(BackupCode.Sentence).ToList();
            Assert.That(sentences, Has.All.Not.Empty);
            Assert.That(sentences.Distinct().Count(), Is.EqualTo(problems.Count));
            Assert.That(BackupCode.Sentence(BackupProblem.None), Is.Null);
        }

        // ---------- Whose house ----------

        private static Progression Played()
        {
            var family = Progression.NewGame(new SeededRandom(11), "en");
            family.RenameHouse("Hartwell");
            family.Record(new RunReport { Outcome = RunOutcome.Fallen, Floor = 3, GoldCarried = 200, KillerName = "Bone Hound" });
            family.OfferChildren(new SeededRandom(3));
            family.ChooseHeir(0);
            family.Record(new RunReport { Outcome = RunOutcome.Escaped, Floor = 6, GoldCarried = 900 });
            return family;
        }

        [Test]
        public void The_card_of_a_house_says_its_name_year_generation_and_gold()
        {
            var family = Played();
            var card = HouseCard.Of(family);
            Assert.That(card.Name, Is.EqualTo("Hartwell"));
            Assert.That(card.Year, Is.EqualTo(family.Year));
            Assert.That(card.Generation, Is.EqualTo(family.Bloodline.Current.Generation));
            Assert.That(card.Gold, Is.EqualTo(family.Wallet).And.GreaterThan(0));
        }

        [Test]
        public void A_house_moves_in_whole_and_the_device_keeps_its_own_preferences()
        {
            var old = Played();
            old.Muted = false;
            old.MusicVolume = 80;
            var here = Progression.NewGame(new SeededRandom(77), "tr");
            here.RenameHouse("Demir");
            here.Muted = true;
            here.ReducedMotion = true;
            here.MusicVolume = 25;
            here.EffectsVolume = 60;
            here.HallMusic = "crypt";
            here.InTheDen = true;
            int changed = 0;
            here.Changed += () => changed++;

            here.Restore(old.ToSaveData());

            Assert.That(changed, Is.GreaterThan(0), "the caller must hear of it to save");
            Assert.That(here.Bloodline.FamilyName, Is.EqualTo("Hartwell"));
            Assert.That(here.Wallet, Is.EqualTo(old.Wallet));
            Assert.That(here.Stats.Runs, Is.EqualTo(old.Stats.Runs));
            Assert.That(here.InTheDen, Is.False, "the descent under way was the other house's");
            Assert.That(here.Live.PlayerId, Is.EqualTo(old.Live.PlayerId));
            Assert.That(here.Muted && here.ReducedMotion, Is.True);
            Assert.That(here.Language, Is.EqualTo("tr"));
            Assert.That(here.MusicVolume, Is.EqualTo(25));
            Assert.That(here.EffectsVolume, Is.EqualTo(60));
            Assert.That(here.HallMusic, Is.EqualTo("crypt"));

            // Apart from those preferences, the save is the other house's to the letter.
            var expected = old.ToSaveData();
            var actual = here.ToSaveData();
            expected.settings = actual.settings = new SettingsRecord();
            Assert.That(SaveTests.SaveText.Of(actual), Is.EqualTo(SaveTests.SaveText.Of(expected)));
        }

        [Test]
        public void A_house_that_cannot_be_read_changes_nothing()
        {
            var here = Played();
            string before = SaveTests.SaveText.Of(here.ToSaveData());
            var broken = here.ToSaveData();
            broken.bloodline.heirs.RemoveAt(0);
            Assert.That(() => here.Restore(broken), Throws.Exception);
            var newer = here.ToSaveData();
            newer.version = SaveData.CurrentVersion + 1;
            Assert.That(() => here.Restore(newer), Throws.Exception);
            Assert.That(SaveTests.SaveText.Of(here.ToSaveData()), Is.EqualTo(before));
        }

        // ---------- Volumes ----------

        [Test]
        public void Both_volumes_are_full_until_turned_down_and_the_choice_is_saved()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            Assert.That(family.MusicVolume, Is.EqualTo(100));
            Assert.That(family.EffectsVolume, Is.EqualTo(100));
            family.MusicVolume = 35;
            family.EffectsVolume = 0;
            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.MusicVolume, Is.EqualTo(35));
            Assert.That(loaded.EffectsVolume, Is.EqualTo(0));
            family.MusicVolume = 400;
            family.EffectsVolume = -5;
            Assert.That(family.MusicVolume, Is.EqualTo(100));
            Assert.That(family.EffectsVolume, Is.EqualTo(0));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void A_save_from_before_the_sliders_keeps_its_choice(bool muted)
        {
            var old = Progression.NewGame(new SeededRandom(3)).ToSaveData();
            old.settings = new SettingsRecord { muted = muted };
            var family = new Progression(old);
            Assert.That(family.Muted, Is.EqualTo(muted));
            Assert.That(family.MusicVolume, Is.EqualTo(100), "a missing volume reads as full");
            Assert.That(family.EffectsVolume, Is.EqualTo(100));
        }

        [Test]
        public void Starting_over_keeps_the_volumes()
        {
            var family = Played();
            family.MusicVolume = 40;
            family.EffectsVolume = 70;
            family.StartOver(new SeededRandom(9));
            Assert.That(family.MusicVolume, Is.EqualTo(40));
            Assert.That(family.EffectsVolume, Is.EqualTo(70));
        }
    }
}
