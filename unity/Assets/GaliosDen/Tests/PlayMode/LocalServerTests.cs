using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The game against the real server program, running on this machine:
    /// "wrangler dev --local --port 8787" in backend/cloudflare. Skipped when
    /// nothing answers there. The players' server is never called.
    /// </summary>
    public sealed class LocalServerTests
    {
        private const string Server = "http://127.0.0.1:8787";
        private const string Slot = "test-local-server";

        /// <summary>The other device's disk.</summary>
        private sealed class Disk : ISaveStore
        {
            private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();

            public string Read(string key) => _texts.TryGetValue(key, out string text) ? text : string.Empty;

            public void Write(string key, string text) => _texts[key] = text;

            public void Delete(string key) => _texts.Remove(key);
        }

        private BoardTransport _line;

        [SetUp]
        public void SetUp()
        {
            Assert.That(OnlineConfig.IsLocal(Server), Is.True);
            new SaveService(Slot).EraseAll();
        }

        [TearDown]
        public void TearDown()
        {
            OnlineConfig.TestLine = null;
            if (_line != null) UnityEngine.Object.Destroy(_line.gameObject);
            new SaveService(Slot).EraseAll();
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static IEnumerator Until(Func<bool> done, float seconds = 25f)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
        }

        /// <summary>Connects, or skips the test.</summary>
        private IEnumerator Connect()
        {
            _line = BoardTransport.Create(Server);
            TransportResult answer = null;
            _line.Post(OnlineLeaderboards.TopPath, ScorePayload.TopJson(BoardId.ClassEver(HeroClassId.Bard), 1, null), r => answer = r);
            yield return Until(() => answer != null);
            if (answer == null || !answer.Answered) Assert.Ignore("Nothing answers on " + Server + ".");
            Assert.That(answer.Status, Is.EqualTo(200), answer.Body);
        }

        private static Progression House(string name, ulong seed, int generations)
        {
            var family = Progression.NewGame(new SeededRandom(seed), "en");
            family.RenameHouse(name);
            UiHarness.SeedHistory(family, generations, false, seed);
            UiShot.SendSomebody(family);
            foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
            return family;
        }

        [UnityTest]
        public IEnumerator A_score_goes_up_and_stands_on_the_board_under_the_houses_name()
        {
            yield return Connect();
            var family = House("Yıldırımoğulları", 12, 3);
            var boards = new OnlineLeaderboards(_line, family.Live);
            var board = BoardId.ClassEver(HeroClassId.Bard);
            SubmitResult sent = null;
            boards.Submit(new LeaderboardEntry(family.Live.PlayerId, "House Yıldırımoğulları", string.Empty, HeroClassId.Bard, 1234, 6, 1, board, true), r => sent = r);
            yield return Until(() => sent != null);
            Assert.That(sent, Is.Not.Null);
            Assert.That(sent.Accepted, Is.True, sent.Error);
            Assert.That(sent.NewBest, Is.True);
            Assert.That(boards.ServerDay, Is.Not.EqualTo(int.MinValue));

            BoardPage page = null;
            boards.Top(board, 20, p => page = p);
            yield return Until(() => page != null);
            Assert.That(page, Is.Not.Null);
            Assert.That(page.Offline, Is.False);
            Assert.That(page.PlayerRank, Is.EqualTo(sent.RankAfter));
            var own = page.Entries.FirstOrDefault(e => e.PlayerId == family.Live.PlayerId) ?? page.Player;
            Assert.That(own, Is.Not.Null, "the score is not on the board");
            Assert.That(own.House, Is.EqualTo("House Yıldırımoğulları"));
            Assert.That((own.Score, own.Floor, own.Blight, own.Escaped), Is.EqualTo((1234, 6, 1, true)));
        }

        [UnityTest]
        public IEnumerator A_house_goes_up_another_device_takes_it_and_plays_on_and_the_first_one_is_asked()
        {
            yield return Connect();
            new SaveService(Slot).Save(House("Yıldırımoğulları", 12, 4));
            OnlineConfig.TestLine = _line;
            LaunchOptions.Override = LaunchOptions.Create(null, speed: 1f, seed: 7, fresh: false, nameHouse: true, saveSlot: Slot);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return Until(() => GameDirector.Current != null && GameDirector.Current.ScreenName == "Hall", 60f);
            var cloud = GameDirector.Current.Cloud;
            var here = UiHarness.Context;
            yield return Until(() => cloud.Save.Status == CloudStatus.Saved);
            Assert.That(cloud.Save.Status, Is.EqualTo(CloudStatus.Saved), "the house did not go up");

            // The other device: a game of its own, with nothing but the key.
            var family = House("Hartwell", 11, 2);
            var saves = new SaveService(new Disk(), Slot);
            saves.Save(family);
            var other = new CloudSave(_line, new CloudHouse(family, saves));
            CloudFetch found = null;
            Assert.That(HouseKey.TryRead(HouseKey.Show(cloud.Save.Key).ToLowerInvariant(), out string key), Is.True);
            other.Fetch(key, f => found = f);
            yield return Until(() => found != null);
            Assert.That(found?.Found, Is.EqualTo(CloudFound.House));
            var house = saves.ReadCode(found.Code);
            Assert.That(house.Problem, Is.EqualTo(BackupProblem.None));
            Assert.That(house.Card.Name, Is.EqualTo("Yıldırımoğulları"));
            Assert.That(saves.Replace(family, house.Save), Is.True);
            other.Moved(found);
            family.RenameHouse("Şahinoğulları");
            other.Changed();
            other.Tick(100, true);
            yield return Until(() => saves.CloudText.Contains("\"rev\":2"));
            Assert.That(saves.CloudText, Does.Contain("\"rev\":2"), "the other device's save did not go up");

            // The first device played on too: nothing is written over, it is asked.
            here.Progression.RenameHouse("Demir");
            cloud.Save.Leaving(Time.unscaledTimeAsDouble + CloudSave.LeavingGap, true);
            yield return Until(() => cloud.Question.Asking);
            Assert.That(cloud.Question.Asking, Is.True, "two houses, and no question");
            Assert.That(cloud.Question.Comes.Name, Does.Contain("Şahinoğulları"));
            Assert.That(cloud.Question.Here.Name, Does.Contain("Demir"));
            cloud.Question.Take();
            yield return null;
            Assert.That(here.Progression.Bloodline.FamilyName, Is.EqualTo("Şahinoğulları"));
            Assert.That(here.Saves.KeptHouse().Card.Name, Is.EqualTo("Demir"));

            // Online off deletes the copy: the key opens nothing any more.
            here.Settings.Show(true, false, online: true);
            here.Settings.OnlineSwitch.Toggle();
            yield return Until(() => !here.Saves.CloudText.Contains("\"drops\":\"" + key));
            found = null;
            other.Fetch(key, f => found = f);
            yield return Until(() => found != null);
            Assert.That(found?.Found, Is.EqualTo(CloudFound.Nothing));
        }
    }
}
