using System.Collections.Generic;
using System.IO;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Nothing the browser or the device does may cost a family: a save cut in
    /// half, one from a newer version, no room to write, a second tab, a descent
    /// left behind by another family.
    /// </summary>
    public sealed class SaveKeepingTests
    {
        /// <summary>A store in memory with, if asked, only so much room.</summary>
        private sealed class SmallStore : ISaveStore
        {
            public readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
            public int Room = int.MaxValue;
            public int Writes;

            public string Read(string key) => Texts.TryGetValue(key, out var text) ? text : string.Empty;

            public void Write(string key, string text)
            {
                int used = text.Length;
                foreach (var pair in Texts)
                {
                    if (pair.Key != key) used += pair.Value.Length;
                }

                if (used > Room) throw new IOException("full");
                Writes++;
                Texts[key] = text;
            }

            public void Delete(string key) => Texts.Remove(key);
        }

        private SmallStore _store;
        private SaveService _saves;

        [SetUp]
        public void SetUp()
        {
            _store = new SmallStore();
            _saves = new SaveService(_store);
        }

        [TearDown]
        public void TearDown() => SaveTabs.OutdatedOverride = null;

        /// <summary>A named family with some gold, saved and opened once, as the last session left it.</summary>
        private Progression Kept(ulong seed = 11)
        {
            var family = Progression.NewGame(new SeededRandom(seed));
            family.RenameHouse("Hartwell");
            _saves.Save(family);
            return _saves.Load();
        }

        [TestCase("{\"version\":2,\"wallet\":40,\"bloodl")]
        [TestCase("")]
        [TestCase("not a save")]
        [TestCase("{\"version\":2,\"bloodline\":{\"familyName\":\"X\",\"heirs\":[{\"id\":5,\"parentId\":3}]}}")]
        public void A_broken_save_gives_way_to_the_last_good_one(string broken)
        {
            var family = Kept();
            _store.Texts[SaveService.Key] = broken;
            var back = _saves.Load();
            Assert.That(back, Is.Not.Null, "the family was lost");
            Assert.That(_saves.LastLoad, Is.EqualTo(SaveService.LoadResult.Recovered));
            Assert.That(back.Bloodline.FamilyName, Is.EqualTo("Hartwell"));
            Assert.That(back.Bloodline.Founder.Name, Is.EqualTo(family.Bloodline.Founder.Name));
            if (broken.Length > 0) Assert.That(_store.Read(SaveService.BackupKey), Is.EqualTo(broken), "the broken text is set aside");

            // It is on disk again: the next launch finds it as any other.
            Assert.That(_saves.Load().Bloodline.FamilyName, Is.EqualTo("Hartwell"));
            Assert.That(_saves.LastLoad, Is.EqualTo(SaveService.LoadResult.Loaded));
        }

        [Test]
        public void A_save_from_a_newer_game_waits_until_that_game_is_back()
        {
            Kept();
            string newer = _store.Read(SaveService.Key).Replace("\"version\":2", "\"version\":3").Replace("Hartwell", "Tideborn");
            Assert.That(newer, Does.Contain("Tideborn"));
            _store.Texts[SaveService.Key] = newer;
            Assert.That(_saves.Load().Bloodline.FamilyName, Is.EqualTo("Hartwell"), "the last family this version can read");
            Assert.That(_store.Read(SaveService.NewerKey), Is.EqualTo(newer));

            // The page is up to date again: what waited is a save this game reads.
            _store.Texts[SaveService.NewerKey] = newer.Replace("\"version\":3", "\"version\":2");
            _store.Texts[SaveService.RunKey] = JsonUtility.ToJson(new RunSnapshot());
            Assert.That(_saves.Load().Bloodline.FamilyName, Is.EqualTo("Tideborn"));
            Assert.That(_store.Read(SaveService.NewerKey), Is.Empty);
            Assert.That(_store.Read(SaveService.BackupKey), Does.Contain("Hartwell"), "the family played meanwhile is not thrown away");
            Assert.That(_saves.LoadRun(), Is.Null, "the other family's descent waits for this one");
        }

        [Test]
        public void Without_room_the_spare_copies_go_first_and_the_last_whole_save_stays()
        {
            var family = Kept();
            Assert.That(_store.Read(SaveService.GoodKey), Is.Not.Empty);
            _store.Texts[SaveService.BackupKey] = "an older backup";
            string before = _store.Read(SaveService.Key);

            _store.Room = before.Length + 200;
            family.RenameHouse("Tideborn");
            _saves.Save(family);
            Assert.That(_store.Read(SaveService.Key), Does.Contain("Tideborn"));
            Assert.That(_store.Read(SaveService.GoodKey), Is.Empty);

            string whole = _store.Read(SaveService.Key);
            _store.Room = 10;
            family.RenameHouse("Lanternreach");
            Assert.DoesNotThrow(() => _saves.Save(family), "a full store must not stop the game");
            Assert.That(_store.Read(SaveService.Key), Is.EqualTo(whole));
        }

        [Test]
        public void A_phone_without_room_says_so_and_keeps_the_old_file()
        {
            string folder = Path.Combine(Application.temporaryCachePath, "save-keeping-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var files = new FileSaveStore(folder);
                files.Write(SaveService.Key, "older");
                // A folder in the temporary file's place: nothing can be written there, as on a full disk.
                Directory.CreateDirectory(files.PathFor(SaveService.Key) + ".tmp");
                Assert.That(() => files.Write(SaveService.Key, "newer"), Throws.InstanceOf<IOException>());
                Assert.That(files.Read(SaveService.Key), Is.EqualTo("older"));
                Assert.DoesNotThrow(() => new SaveService(files).Save(Progression.NewGame(new SeededRandom(3))), "a full phone must not stop the game");
                Assert.That(files.Read(SaveService.Key), Is.EqualTo("older"));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void A_tab_left_behind_writes_nothing_over_the_family_played_in_another()
        {
            var family = Kept();
            int writes = _store.Writes;
            _saves.Save(family);
            Assert.That(_store.Writes, Is.EqualTo(writes), "closing an idle tab writes nothing");

            SaveTabs.OutdatedOverride = key => key == SaveService.Key;
            string other = _store.Read(SaveService.Key);
            _store.Texts[SaveService.RunKey] = "{\"version\":1}";
            family.RenameHouse("Tideborn");
            _saves.Save(family);
            _saves.ClearRun();
            Assert.That(_store.Read(SaveService.Key), Is.EqualTo(other));
            Assert.That(_store.Read(SaveService.RunKey), Is.Not.Empty);
        }

        [Test]
        public void A_descent_of_a_family_that_is_gone_does_not_wait_for_the_new_one()
        {
            _store.Texts[SaveService.Key] = "{\"version\":2,";
            _store.Texts[SaveService.RunKey] = JsonUtility.ToJson(new RunSnapshot());
            Assert.That(_saves.Load(), Is.Null);
            Assert.That(_saves.LastLoad, Is.EqualTo(SaveService.LoadResult.Unreadable));
            Assert.That(_saves.LoadRun(), Is.Null);
        }

        [Test]
        public void A_house_of_thirty_generations_fits_the_browsers_store_with_its_spare_copy()
        {
            var family = Progression.NewGame(new SeededRandom(7));
            BigHouse.Grow(family, 30, 7);
            string json = JsonUtility.ToJson(family.ToSaveData());
            TestContext.WriteLine($"{family.Bloodline.All.Count} people, {family.Runs} descents: {json.Length / 1024} KB");
            Debug.Log($"SAVE SIZE {family.Bloodline.All.Count} people, {family.Runs} descents: {json.Length / 1024} KB");
            Assert.That(json.Length * 2, Is.LessThan(1024 * 1024));
        }
    }
}
