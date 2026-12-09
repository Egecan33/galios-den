using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Developer mode (<c>?dev=1</c>) keeps a save of its own: without the
    /// switch only the player's keys are touched; with it the player's save
    /// stays byte for byte as it was through purchases, a descent and a
    /// reload. The saves live in a store in memory, never the editor's.
    /// </summary>
    public sealed class DevModeTests
    {
        /// <summary>A store in memory that remembers every key written or removed.</summary>
        private sealed class WatchedStore : ISaveStore
        {
            public readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
            public readonly HashSet<string> Touched = new HashSet<string>();
            public readonly List<string> Writes = new List<string>();

            public string Read(string key) => Texts.TryGetValue(key, out var text) ? text : string.Empty;

            public void Write(string key, string text)
            {
                Touched.Add(key);
                Writes.Add(key);
                Texts[key] = text;
            }

            public void Delete(string key)
            {
                Touched.Add(key);
                Texts.Remove(key);
            }
        }

        private static readonly string[] PlayerKeys = { SaveService.Key, SaveService.BackupKey, SaveService.RunKey };

        private WatchedStore _store;

        [SetUp]
        public void SetUp()
        {
            _store = new WatchedStore();
            SaveService.StoreOverride = _store;
        }

        [TearDown]
        public void TearDown()
        {
            SaveService.StoreOverride = null;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static GameDirector Director => GameDirector.Current;

        private static LaunchOptions Url(string query) => LaunchOptions.From(WebBridge.ParseQuery(query));

        private static IEnumerator Boot(LaunchOptions options)
        {
            LaunchOptions.Override = options;
            yield return SceneManager.LoadSceneAsync("Main");
            yield return Until(() => Director != null && (Director.ScreenName == "Hall" || Director.CurrentRun != null), 120f, "the Hall");
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
            Assert.That(done(), Is.True, "timed out waiting for " + what);
        }

        /// <summary>The autopilot goes down until the descent has written a safe point.</summary>
        private static IEnumerator DescendUntilSaved() =>
            Until(() => Director.CurrentRun != null && Director.LastSnapshot != null, 240f, "a descent with a saved safe point");

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Without_the_switch_only_the_players_own_keys_are_touched()
        {
            yield return Boot(LaunchOptions.Create("perfect", speed: 4f, seed: 7, fresh: false));
            var c = UiHarness.Context;
            Assert.That(c.Options.Dev, Is.False);
            Assert.That(c.DevMark, Is.Null, "the plain game shows no DEV mark");
            Assert.That(GameObject.Find("Dev mark"), Is.Null);
            Assert.That(c.Progression.BottomlessPurse, Is.False);
            Assert.That(c.Progression.Wallet, Is.Not.EqualTo(Progression.BottomlessGold));
            yield return DescendUntilSaved();
            Director.FlushSaves();
            Assert.That(_store.Touched, Does.Contain(SaveService.Key));
            Assert.That(_store.Touched, Does.Contain(SaveService.RunKey));
            Assert.That(_store.Touched.Except(PlayerKeys), Is.Empty, "the plain game touched keys of its own: " + string.Join(", ", _store.Touched));
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator With_the_switch_the_players_save_stays_byte_for_byte_and_the_dev_house_has_everything()
        {
            // The player's own house, and its descent waiting.
            var mine = Progression.NewGame(new SeededRandom(3), "en");
            mine.RenameHouse("Hartwell");
            new SaveService(_store).Save(mine);
            _store.Texts[SaveService.RunKey] = "{\"version\":-1}";
            var before = PlayerKeys.ToDictionary(k => k, k => _store.Read(k));
            _store.Touched.Clear();
            _store.Writes.Clear();

            yield return Boot(Url("?dev=1&seed=7&naming=0&autopilot=perfect&speed=4"));
            var c = UiHarness.Context;
            var family = c.Progression;
            Assert.That(c.Options.Dev, Is.True);
            Assert.That(c.DevMark, Is.Not.Null);
            Assert.That(c.DevMark.text, Is.EqualTo(DevMark.Text));
            Assert.That(c.DevMark.gameObject.activeInHierarchy, Is.True);
            Assert.That(family.Bloodline.FamilyName, Is.Not.EqualTo("Hartwell"), "the player's house was loaded");
            Assert.That(family.BottomlessPurse, Is.True);
            Assert.That(c.HouseName.Open, Is.False, "the developer house is named already");
            int people = family.Bloodline.All.Count;

            // Buying things: the purse never runs dry and the Manor stays at its caps.
            var dice = new SeededRandom(5);
            for (int i = 0; i < 3; i++) Assert.That(family.PullShrine(ShrineTuning.TenPulls, dice), Is.Not.Null);
            foreach (var pack in PackCatalog.All) Assert.That(family.BuyPack(pack.Id, dice), Is.Not.Null, pack.Id.ToString());
            Assert.That(family.Wallet, Is.EqualTo(Progression.BottomlessGold));
            foreach (var info in ManorCatalog.All) Assert.That(family.Manor.IsMaxed(info.Id), Is.True, info.Id.ToString());

            // Every track of the list is offered (none is gated).
            var music = c.Sound.Music;
            if (music != null)
            {
                yield return Until(() => music.Indexed, 60f, "the track list");
                c.Settings.Show(true, false);
                c.Settings.Music.Show(music, family.HallMusic);
                foreach (var track in music.Tracks) Assert.That(c.Settings.Music.Rows.Any(r => r.Key == track.Key), Is.True, track.Key);
                c.Settings.Music.Close();
                c.Settings.Close();
            }

            yield return DescendUntilSaved();
            Director.FlushSaves();

            // Reloaded in developer mode: the developer house comes back, from its own keys.
            yield return Boot(Url("?dev=1&seed=7&naming=0"));
            family = UiHarness.Context.Progression;
            Assert.That(family.BottomlessPurse, Is.True);
            Assert.That(family.Bloodline.All.Count, Is.GreaterThanOrEqualTo(people), "another house came back");
            Assert.That(family.Wallet, Is.EqualTo(Progression.BottomlessGold));
            Assert.That(Director.WaitingRun, Is.Not.Null, "the developer descent waits in its own slot");
            Assert.That(_store.Read(SaveService.Key + "." + LaunchOptions.DevSlot), Is.Not.Empty);

            // And "fresh" builds the developer house again in its slot, still away from the player's.
            yield return Boot(Url("?dev=1&fresh&seed=7&naming=0"));
            Assert.That(Director.WaitingRun, Is.Null, "fresh wipes the developer slot");
            Assert.That(DevHouse.Closed(UiHarness.Context.Progression), Is.Empty);

            foreach (var key in PlayerKeys) Assert.That(_store.Read(key), Is.EqualTo(before[key]), key + " changed in developer mode");
            Assert.That(_store.Touched.Intersect(PlayerKeys), Is.Empty, "developer mode touched the player's keys: " + string.Join(", ", _store.Touched));
            Assert.That(_store.Touched.All(k => k.EndsWith("." + LaunchOptions.DevSlot)), Is.True, string.Join(", ", _store.Touched));
        }
    }
}
