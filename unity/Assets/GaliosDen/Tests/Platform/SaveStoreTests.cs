using System.Collections.Generic;
using System.IO;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Platform;
using NUnit.Framework;

namespace GaliosDen.Platform.Tests
{
    /// <summary>The phone's save: one file, replaced whole, and the family read back from it.</summary>
    public sealed class SaveStoreTests
    {
        private string _folder;
        private FileSaveStore _store;

        private sealed class MemoryStore : ISaveStore
        {
            public readonly Dictionary<string, string> Slots = new Dictionary<string, string>();

            public string Read(string key) => Slots.TryGetValue(key, out var text) ? text : string.Empty;

            public void Write(string key, string text) => Slots[key] = text;

            public void Delete(string key) => Slots.Remove(key);
        }

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "galiosden-save-tests-" + Path.GetRandomFileName());
            _store = new FileSaveStore(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void Nothing_saved_reads_as_empty_even_without_the_folder()
        {
            Assert.That(Directory.Exists(_folder), Is.False);
            Assert.That(_store.Read("slot"), Is.EqualTo(string.Empty));
        }

        [Test]
        public void A_write_creates_the_folder_and_reads_back_with_every_letter()
        {
            const string text = "{\"family\":\"Yıldırımoğlu\",\"çğış\":\"—\"}";
            _store.Write("slot", text);
            Assert.That(File.Exists(_store.PathFor("slot")), Is.True);
            Assert.That(_store.Read("slot"), Is.EqualTo(text));
        }

        [Test]
        public void A_second_write_replaces_the_first_and_leaves_no_temporary_file()
        {
            _store.Write("slot", "first");
            _store.Write("slot", "second");
            string path = _store.PathFor("slot");
            Assert.That(_store.Read("slot"), Is.EqualTo("second"));
            Assert.That(File.Exists(path + ".tmp"), Is.False);
            Assert.That(File.ReadAllText(path + ".bak"), Is.EqualTo("first"));
            Assert.That(Directory.GetFiles(_folder).Length, Is.EqualTo(2));
        }

        [Test]
        public void A_write_cut_short_leaves_the_old_save_whole()
        {
            _store.Write("slot", "whole");
            // What a kill in the middle of the next write leaves behind: half a temporary file.
            File.WriteAllText(_store.PathFor("slot") + ".tmp", "{\"half\":");
            Assert.That(_store.Read("slot"), Is.EqualTo("whole"));

            _store.Write("slot", "next");
            Assert.That(_store.Read("slot"), Is.EqualTo("next"));
            Assert.That(File.Exists(_store.PathFor("slot") + ".tmp"), Is.False);
        }

        [Test]
        public void The_previous_save_stands_in_when_the_file_itself_is_gone()
        {
            _store.Write("slot", "older");
            _store.Write("slot", "newer");
            File.Delete(_store.PathFor("slot"));
            Assert.That(_store.Read("slot"), Is.EqualTo("older"));
        }

        [Test]
        public void The_previous_save_stands_in_for_a_file_left_without_its_text()
        {
            _store.Write("slot", "older");
            _store.Write("slot", "newer");
            File.WriteAllText(_store.PathFor("slot"), string.Empty);
            Assert.That(_store.Read("slot"), Is.EqualTo("older"));
        }

        [Test]
        public void Delete_removes_the_save_and_its_leftovers()
        {
            _store.Write("slot", "one");
            _store.Write("slot", "two");
            _store.Delete("slot");
            Assert.That(_store.Read("slot"), Is.EqualTo(string.Empty));
            Assert.That(Directory.GetFiles(_folder).Length, Is.EqualTo(0));
            _store.Delete("slot");
        }

        [Test]
        public void Keys_are_separate_files()
        {
            _store.Write(SaveService.Key, "save");
            _store.Write(SaveService.BackupKey, "backup");
            Assert.That(_store.Read(SaveService.Key), Is.EqualTo("save"));
            Assert.That(_store.Read(SaveService.BackupKey), Is.EqualTo("backup"));
        }

        [Test]
        public void A_family_goes_to_a_file_and_comes_back()
        {
            var saves = new SaveService(_store);
            Assert.That(saves.Load(), Is.Null);
            Assert.That(saves.LastLoad, Is.EqualTo(SaveService.LoadResult.Empty));

            var family = Progression.NewGame(new SeededRandom(11));
            family.Muted = true;
            family.Haptics = false;
            saves.Save(family);

            var loaded = new SaveService(new FileSaveStore(_folder)).Load();
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.Bloodline.FamilyName, Is.EqualTo(family.Bloodline.FamilyName));
            Assert.That(loaded.Bloodline.Current.Title, Is.EqualTo(family.Bloodline.Current.Title));
            Assert.That(loaded.Muted, Is.True);
            Assert.That(loaded.Haptics, Is.False);
        }

        [Test]
        public void Saving_on_every_change_keeps_the_last_one()
        {
            var saves = new SaveService(_store);
            var family = Progression.NewGame(new SeededRandom(5));
            family.Changed += () => saves.Save(family);
            family.Muted = true;
            family.ReducedMotion = true;
            family.Muted = false;

            var loaded = saves.Load();
            Assert.That(saves.LastLoad, Is.EqualTo(SaveService.LoadResult.Loaded));
            Assert.That(loaded.Muted, Is.False);
            Assert.That(loaded.ReducedMotion, Is.True);
        }

        [Test]
        public void An_unreadable_save_is_set_aside_and_a_new_family_can_start()
        {
            var memory = new MemoryStore();
            memory.Slots[SaveService.Key] = "{\"version\":2,\"bloodline\":";
            var saves = new SaveService(memory);
            Assert.That(saves.Load(), Is.Null);
            Assert.That(saves.LastLoad, Is.EqualTo(SaveService.LoadResult.Unreadable));
            Assert.That(memory.Slots[SaveService.BackupKey], Is.EqualTo("{\"version\":2,\"bloodline\":"));
        }

        [Test]
        public void A_first_version_save_is_migrated_and_kept_as_a_backup()
        {
            const string old = "{\"version\":1,\"wallet\":120,\"runs\":4,\"muted\":true}";
            var memory = new MemoryStore();
            memory.Slots[SaveService.Key] = old;
            var saves = new SaveService(memory);
            var family = saves.Load();
            Assert.That(saves.LastLoad, Is.EqualTo(SaveService.LoadResult.Migrated));
            Assert.That(family.Wallet, Is.EqualTo(120));
            Assert.That(family.Muted, Is.True);
            Assert.That(memory.Slots[SaveService.BackupKey], Is.EqualTo(old));
            Assert.That(memory.Slots[SaveService.Key], Does.Contain("\"version\":2"));
        }

        [Test]
        public void Clear_forgets_the_family()
        {
            var saves = new SaveService(_store);
            saves.Save(Progression.NewGame(new SeededRandom(2)));
            saves.Clear();
            Assert.That(saves.Load(), Is.Null);
            Assert.That(saves.LastLoad, Is.EqualTo(SaveService.LoadResult.Empty));
        }

        [Test]
        public void Off_a_phone_the_save_stays_in_PlayerPrefs()
        {
            // The editor stands in for the web build and desktop here: only an installed iOS or Android app moves to files.
            Assert.That(SaveService.DefaultStore(), Is.InstanceOf<PlayerPrefsSaveStore>());
        }
    }
}
