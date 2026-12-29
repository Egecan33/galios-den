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
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The cloud save on screen, against a server in memory: the house goes up
    /// from the Hall, Save backup shows its key, a house played elsewhere is
    /// asked about when the Hall is quiet, a key brings a house here, and the
    /// Online switch and "Reset all progress" take the copy away. No request
    /// leaves the machine. Saves go to a slot of their own.
    /// </summary>
    public sealed class CloudSaveScreenTests
    {
        private const string Slot = "test-cloud-save";

        /// <summary>backend/cloudflare's three save calls; the boards get no answer.</summary>
        private sealed class CloudServer : IBoardTransport
        {
            public sealed class Row
            {
                public string Code;
                public long Rev;
            }

            public readonly Dictionary<string, Row> Saves = new Dictionary<string, Row>();
            public readonly List<string> Calls = new List<string>();
            public bool Down;

            public void Post(string path, string json, Action<TransportResult> done)
            {
                if (Down || !path.StartsWith(CloudCalls.Prefix, StringComparison.Ordinal))
                {
                    done(TransportResult.Failed());
                    return;
                }

                Calls.Add(path);
                var b = (Dictionary<string, object>)OnlineJson.Parse(json);
                string key = (string)b["key"];
                Saves.TryGetValue(key, out var row);
                long rev = b.TryGetValue("rev", out var r) ? (long)r : 0;
                string answer;
                if (path == CloudCalls.Put)
                {
                    bool force = b.TryGetValue("force", out var f) && f is bool yes && yes;
                    if (row != null && row.Rev != rev && !force) answer = $"{{\"ok\":false,\"reason\":\"newer\",\"rev\":{row.Rev},\"code\":\"{row.Code}\"}}";
                    else
                    {
                        if (row == null) row = Saves[key] = new Row { Rev = rev };
                        row.Code = (string)b["code"];
                        row.Rev++;
                        answer = $"{{\"ok\":true,\"rev\":{row.Rev}}}";
                    }
                }
                else if (path == CloudCalls.Get) answer = row == null ? "{\"ok\":false,\"reason\":\"none\"}" : $"{{\"ok\":true,\"rev\":{row.Rev},\"code\":\"{(row.Rev == rev ? string.Empty : row.Code)}\"}}";
                else
                {
                    Saves.Remove(key);
                    answer = "{\"ok\":true}";
                }

                done(new TransportResult(true, 200, answer));
            }

            public int Count(string path) => Calls.Count(c => c == path);
        }

        private CloudServer _server;
        private BackupTests.FakeDevice _device;

        [SetUp]
        public void SetUp()
        {
            new SaveService(Slot).EraseAll();
            _server = new CloudServer();
            _device = new BackupTests.FakeDevice();
            DeviceFiles.Override = _device;
            OnlineConfig.TestLine = _server;
        }

        [TearDown]
        public void TearDown()
        {
            OnlineConfig.TestLine = null;
            DeviceFiles.Override = null;
            new SaveService(Slot).EraseAll();
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        // ---------- Houses and the Hall ----------

        private static Progression House(string name, ulong seed, int generations)
        {
            var family = Progression.NewGame(new SeededRandom(seed), "en");
            family.RenameHouse(name);
            UiHarness.SeedHistory(family, generations, false, seed);
            UiShot.SendSomebody(family);
            foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
            return family;
        }

        /// <summary>The player's own game in its slot, with whatever that slot holds.</summary>
        private static IEnumerator Open(Action<Progression> prepare = null)
        {
            LaunchOptions.Override = LaunchOptions.Create(null, speed: 1f, seed: 7, fresh: false, nameHouse: true, saveSlot: Slot);
            GameBootstrap.PrepareFamily = family =>
            {
                if (UiHarness.Language != null) family.Language = UiHarness.Language;
                prepare?.Invoke(family);
            };
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            yield return Until(() => GameDirector.Current != null && GameDirector.Current.ScreenName == "Hall", 60f);
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));
        }

        private static IEnumerator Until(Func<bool> done, float seconds = 12f)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
        }

        private static void Keep(Progression family) => new SaveService(Slot).Save(family);

        /// <summary>This device has been in step with the server once: a session that ended before.</summary>
        private IEnumerator SavedOnline(Progression family)
        {
            Keep(family);
            yield return Open();
            yield return Until(() => _server.Saves.Count > 0);
            Assert.That(_server.Saves.Count, Is.EqualTo(1), "the house did not go up from the Hall");
        }

        private static string CodeOf(Progression family) => new SaveService(Slot).WriteCode(family);

        private static CloudWatch Cloud => GameDirector.Current.Cloud;

        private static string NameNow => UiHarness.Context.Progression.Bloodline.FamilyName;

        // ---------- Up, and its key ----------

        [UnityTest]
        public IEnumerator The_house_goes_up_from_the_hall_and_save_backup_shows_its_key()
        {
            yield return SavedOnline(House("Demir", 12, 2));
            var c = UiHarness.Context;
            string key = _server.Saves.Keys.Single();
            Assert.That(HouseKey.IsKey(key), Is.True);
            Assert.That(c.Saves.ReadCode(_server.Saves[key].Code).Card.Name, Is.EqualTo("Demir"));
            Assert.That(c.Saves.CloudText, Does.Contain(key), "the key is kept beside the save");
            GameDirector.Current.FlushSaves();
            Assert.That(c.Saves.RawSave, Does.Not.Contain(key), "and is no part of it");

            c.Settings.Show(true, false);
            var sheet = c.Settings.Backup;
            sheet.Show();
            yield return null;
            Assert.That(sheet.ShowsKey, Is.True);
            Assert.That(sheet.KeyText, Is.EqualTo(HouseKey.Show(key)));
            Assert.That(sheet.KeyStatus, Does.StartWith("Saved online just now."));
            sheet.CopyKey();
            Assert.That(_device.Clipboard, Is.EqualTo(HouseKey.Show(key)));
            Assert.That(sheet.Status, Does.Contain("key is copied"));

            _server.Down = true;
            c.Progression.RenameHouse("Demirci");
            Cloud.Save.Leaving(Time.unscaledTimeAsDouble + 30, true);
            yield return UiHarness.Wait(1f);
            Assert.That(sheet.KeyStatus, Does.StartWith("The server could not be reached."));
            Assert.That(NameNow, Is.EqualTo("Demirci"), "a failure never touches the house here");
        }

        [UnityTest]
        public IEnumerator A_house_that_never_descended_has_no_key_yet_and_one_without_a_server_no_line_about_it()
        {
            yield return Open(family => family.RenameHouse("Demir"));
            yield return UiHarness.Wait(2f);
            Assert.That(_server.Calls, Is.Empty);
            var sheet = UiHarness.Context.Settings.Backup;
            UiHarness.Context.Settings.Show(true, false);
            sheet.Show();
            Assert.That(sheet.ShowsKey, Is.True);
            Assert.That(sheet.KeyText, Is.EqualTo("After the first descent"));
            Assert.That(sheet.KeyStatus, Does.Contain("first descent"));
            float tall = sheet.Card.sizeDelta.y;

            OnlineConfig.TestLine = null;
            yield return Open(family => family.RenameHouse("Demir"));
            Assert.That(Cloud, Is.Null);
            sheet = UiHarness.Context.Settings.Backup;
            UiHarness.Context.Settings.Show(true, false);
            sheet.Show();
            Assert.That(sheet.ShowsKey, Is.False);
            Assert.That(sheet.Card.sizeDelta.y, Is.LessThan(tall - 100f), "the page closes up over the missing line");

            // A key pasted there is just not a code.
            _device.Clipboard = HouseKey.Show(HouseKey.Make());
            sheet.PasteCode();
            Assert.That(sheet.Status, Is.EqualTo(BackupCode.Sentence(BackupProblem.NotACode)));
        }

        [UnityTest]
        public IEnumerator A_throwaway_house_never_goes_online()
        {
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 3, false, 12);
                UiShot.SendSomebody(family);
            });
            yield return Until(() => GameDirector.Current != null && GameDirector.Current.ScreenName == "Hall", 60f);
            yield return UiHarness.Wait(2f);
            Assert.That(Cloud, Is.Null);
            Assert.That(_server.Calls, Is.Empty);
        }

        // ---------- Two devices ----------

        /// <summary>The other device plays on: another house under the same key.</summary>
        private void PlayedElsewhere(Progression family)
        {
            var row = _server.Saves.Values.Single();
            row.Code = CodeOf(family);
            row.Rev++;
        }

        [UnityTest]
        public IEnumerator A_house_played_elsewhere_is_asked_about_in_a_quiet_hall_and_this_one_can_stay()
        {
            yield return SavedOnline(House("Demir", 12, 2));
            PlayedElsewhere(House("Hartwell", 11, 4));
            yield return Open();
            var c = UiHarness.Context;
            // The player is quicker than the question: it waits for the sheet to close.
            Assert.That(Cloud.Question.Asking, Is.False, "it came before the Hall had settled");
            c.Settings.Show(true, false);
            yield return Until(() => Cloud.Save.Newer != null);
            Assert.That(Cloud.Save.Newer, Is.Not.Null, "the first Hall did not ask the server");
            yield return UiHarness.Wait(CloudWatch.SettleSeconds + 1f);
            Assert.That(Cloud.Question.Asking, Is.False, "it came over an open sheet");
            c.Settings.CloseNow();
            yield return Until(() => Cloud.Question.Asking);
            Assert.That(Cloud.Question.Asking, Is.True, "it never came");
            Assert.That(Cloud.Question.Comes.Name, Does.Contain("Hartwell"));
            Assert.That(Cloud.Question.Here.Name, Does.Contain("Demir"));
            Assert.That(Cloud.Question.GoldTakes, Is.True, "the gold goes to the house with more descents behind it");

            // Back is no answer: nothing moves, and it does not nag.
            int calls = _server.Calls.Count;
            Assert.That(BackStack.CloseTop(), Is.True);
            Assert.That(Cloud.Question.Asking, Is.False);
            yield return UiHarness.Wait(CloudWatch.SettleSeconds + 1f);
            Assert.That(Cloud.Question.Asking, Is.False);
            Assert.That(_server.Calls.Count, Is.EqualTo(calls), "nothing goes up over a house nobody decided about");
            Assert.That(NameNow, Is.EqualTo("Demir"));

            // Save backup is where to answer it later.
            c.Settings.Show(true, false);
            c.Settings.Backup.Show();
            Assert.That(Cloud.Question.Asking, Is.True);
            Cloud.Question.Keep();
            Assert.That(c.Settings.Backup.Open, Is.True);
            yield return Until(() => _server.Saves.Values.Single().Rev == 3);
            Assert.That(c.Saves.ReadCode(_server.Saves.Values.Single().Code).Card.Name, Is.EqualTo("Demir"));
            Assert.That(NameNow, Is.EqualTo("Demir"));
            Assert.That(Cloud.Save.Status, Is.EqualTo(CloudStatus.Saved));
        }

        [UnityTest]
        public IEnumerator Taking_the_other_house_keeps_this_one_as_the_backup_copy()
        {
            yield return SavedOnline(House("Demir", 12, 4));
            var other = House("Hartwell", 11, 2);
            PlayedElsewhere(other);
            yield return Open();
            var c = UiHarness.Context;
            yield return Until(() => Cloud.Question.Asking);
            Assert.That(Cloud.Question.GoldTakes, Is.False, "the house here has more behind it");
            Cloud.Question.Take();
            yield return null;
            Assert.That(NameNow, Is.EqualTo("Hartwell"));
            Assert.That(c.Progression.Wallet, Is.EqualTo(other.Wallet));
            Assert.That(c.Saves.KeptHouse().Card.Name, Is.EqualTo("Demir"));
            yield return UiHarness.Wait(2.5f);
            Assert.That(Cloud.Question.Asking, Is.False, "it asked again");
            Assert.That(_server.Saves.Values.Single().Rev, Is.EqualTo(2), "the house that came is not sent back");
            Assert.That(Cloud.Save.Status, Is.EqualTo(CloudStatus.Saved));

            // The next session has nothing to ask.
            yield return Open();
            yield return UiHarness.Wait(CloudWatch.SettleSeconds + 1.5f);
            Assert.That(Cloud.Question.Asking, Is.False);
            Assert.That(NameNow, Is.EqualTo("Hartwell"));
        }

        // ---------- A key from another device ----------

        [UnityTest]
        public IEnumerator A_pasted_key_brings_its_house_after_a_yes_and_this_device_goes_on_under_it()
        {
            yield return SavedOnline(House("Demir", 12, 2));
            string own = _server.Saves.Keys.Single();
            string key = HouseKey.Make();
            _server.Saves[key] = new CloudServer.Row { Code = CodeOf(House("Hartwell", 11, 4)), Rev = 9 };
            var c = UiHarness.Context;
            var sheet = c.Settings.Backup;
            c.Settings.Show(true, false);
            sheet.Show();

            // What does not work says so in one sentence and changes nothing.
            _device.Clipboard = HouseKey.Show(HouseKey.Make());
            sheet.PasteCode();
            Assert.That(sheet.Status, Is.EqualTo("No house is saved under this key."));
            _device.Clipboard = HouseKey.Show(own);
            sheet.PasteCode();
            Assert.That(sheet.Status, Is.EqualTo("This is the key of the house you are in."));
            _device.Clipboard = "my key: " + HouseKey.Show(key).ToLowerInvariant();
            _server.Down = true;
            sheet.PasteCode();
            Assert.That(sheet.Status, Is.EqualTo("The server could not be reached. Try again later."));
            _server.Down = false;
            Assert.That(sheet.Asking, Is.False);

            sheet.PasteCode();
            Assert.That(sheet.Asking, Is.True);
            sheet.Keep();
            Assert.That(NameNow, Is.EqualTo("Demir"));
            Assert.That(Cloud.Save.Key, Is.EqualTo(own));

            sheet.PasteCode();
            sheet.Confirm();
            yield return null;
            Assert.That(NameNow, Is.EqualTo("Hartwell"));
            Assert.That(Cloud.Save.Key, Is.EqualTo(key));
            yield return UiHarness.Wait(1f);
            Assert.That(_server.Saves[own].Rev, Is.EqualTo(1), "the house that left keeps its own copy");
            c.Progression.RenameHouse("Hartwells");
            Cloud.Save.Leaving(Time.unscaledTimeAsDouble + 30, true);
            yield return Until(() => _server.Saves[key].Rev == 10);
            Assert.That(c.Saves.ReadCode(_server.Saves[key].Code).Card.Name, Is.EqualTo("Hartwells"));

            // BRING BACK returns the old house to its old key.
            c.Settings.Show(true, false);
            sheet.Show();
            UiHarness.Find("Kept/BringBack").GetComponent<CarvedButton>().Press();
            sheet.Confirm();
            yield return null;
            Assert.That(NameNow, Is.EqualTo("Demir"));
            Assert.That(Cloud.Save.Key, Is.EqualTo(own));
        }

        // ---------- The switch, and erasing ----------

        [UnityTest]
        public IEnumerator Online_off_drops_the_copy_and_on_again_saves_under_the_same_key()
        {
            yield return SavedOnline(House("Demir", 12, 2));
            string key = _server.Saves.Keys.Single();
            var c = UiHarness.Context;
            c.Settings.Show(true, false, online: true);
            c.Settings.OnlineSwitch.Toggle();
            Assert.That(c.Progression.OnlineBoards, Is.False);
            yield return Until(() => _server.Saves.Count == 0);
            Assert.That(_server.Saves, Is.Empty, "the copy is still there");
            var sheet = c.Settings.Backup;
            sheet.Show();
            Assert.That(sheet.KeyText, Is.EqualTo("Online is off"));
            Assert.That(sheet.KeyStatus, Does.Contain("Settings"));
            int calls = _server.Calls.Count;
            _device.Clipboard = HouseKey.Show(HouseKey.Make());
            sheet.PasteCode();
            Assert.That(sheet.Status, Does.StartWith("Online is off in Settings."));
            c.Progression.RenameHouse("Demirci");
            yield return UiHarness.Wait(1.5f);
            Assert.That(_server.Calls.Count, Is.EqualTo(calls), "off, and still talking");
            sheet.Close();

            c.Settings.OnlineSwitch.Toggle();
            yield return Until(() => _server.Saves.Count == 1 && _server.Saves.Values.Single().Code != null);
            Assert.That(_server.Saves.Keys.Single(), Is.EqualTo(key));
        }

        [UnityTest]
        public IEnumerator Erasing_everything_drops_the_copy_too_and_the_next_house_starts_without_a_key()
        {
            yield return SavedOnline(House("Demir", 12, 2));
            var c = UiHarness.Context;
            string key = _server.Saves.Keys.Single();
            bool done = false;
            GameDirector.Current.ProgressWasReset += () => done = true;
            _server.Down = true;
            c.Settings.Show(true, false);
            var reset = c.Settings.ResetAll;
            c.Settings.AskResetProgress();
            reset.ResetButton.Press();
            reset.ResetButton.Press();
            reset.Seal.GetComponentInChildren<ResetProgressSheet.HoldSensor>().Press();
            yield return Until(() => done, ResetProgressSheet.HoldSeconds + 3f);
            Assert.That(done, Is.True);
            Assert.That(Cloud.Save.Key, Is.Empty);
            Assert.That(c.Saves.CloudText, Does.Contain(key), "what is still to be deleted is written down");

            // The game was closed before the server could be reached: the copy goes next time.
            _server.Down = false;
            yield return Open();
            yield return Until(() => _server.Saves.Count == 0);
            Assert.That(_server.Saves, Is.Empty);
            Assert.That(Cloud.Save.Key, Is.Empty, "a new house has no key before its first descent");
        }

        // ---------- The reminder ----------

        [UnityTest]
        public IEnumerator After_the_third_descent_a_tip_tells_of_the_key_once()
        {
            var lesson = LessonCatalog.For(LiveLesson.HouseKey);
            var family = Progression.NewGame(new SeededRandom(12), "en");
            family.RenameHouse("Demir");
            UiHarness.SeedHistory(family, 3, false, 12);
            UiShot.SendSomebody(family);
            foreach (var other in LessonCatalog.All) if (other != lesson) family.MarkLearned(other);
            Keep(family);
            yield return Open();
            var chip = GameDirector.Current.Tips;
            yield return Until(() => chip.Current == lesson, 15f);
            Assert.That(chip.Current, Is.SameAs(lesson));
            Assert.That(LessonCard.AnyShowing, Is.False, "a chip, never a card over the Hall");
            yield return Open();
            chip = GameDirector.Current.Tips;
            bool again = false;
            float until = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < until)
            {
                again |= chip.Current == lesson;
                yield return null;
            }

            Assert.That(again, Is.False, "it reminded a second time");
        }

        // ---------- Layout ----------

        private static readonly (int, int)[] Sizes = { (780, 1328), (780, 1688), (1080, 1920), (1440, 900) };

        [UnityTest]
        public IEnumerator The_key_and_the_question_fit_every_screen([Values("en", "tr", "de", "es", "fr", "it", "pt")] string language)
        {
            _device.Forgets = true;
            UiHarness.Language = language;
            yield return SavedOnline(House("Yıldırımoğulları", 12, 4));
            var other = House("Hartwell", 11, 5);
            var c = UiHarness.Context;
            var kept = c.Saves.ReadCode(CodeOf(other));
            c.Settings.Backup.KeptHouse = () => kept;
            var problems = new List<string>();
            foreach (var (width, height) in Sizes)
            {
                yield return UiHarness.Resolution(width, height);
                c.Settings.Show(true, false, online: true);
                yield return UiHarness.Wait(0.4f);
                yield return UiHarness.Capture($"cloud-settings-{language}-{width}x{height}");
                var sheet = c.Settings.Backup;
                sheet.Show();
                yield return UiHarness.Wait(0.4f);
                yield return UiHarness.Capture($"cloud-backup-{language}-{width}x{height}");
                Check("backup", sheet.Card, new[] { "Title", "Present", "HouseKey", "key-status", "Body", "Out", "Copy", "SaveFile", "In", "Paste", "OpenFile", "Status", "Kept", "Forgets", "Close" });
                Check("key", sheet.KeyRow, new[] { "Label", "Key", "CopyKey" });
                sheet.Close();
                c.Settings.CloseNow();
                PlayedElsewhere(other);
                Assert.That(c.Progression.RenameHouse("Yıldırımoğullar" + "aeou"[Array.IndexOf(Sizes, (width, height))]), Is.EqualTo(HouseNameCheck.Ok), "nothing changed, nothing to ask");
                Cloud.Save.Leaving(Time.unscaledTimeAsDouble + 30 * width, true);
                yield return Until(() => Cloud.Question.Asking);
                Assert.That(Cloud.Question.Asking, Is.True);
                yield return UiHarness.Wait(0.4f);
                yield return UiHarness.Capture($"cloud-question-{language}-{width}x{height}");
                Check("question", Cloud.Question.Card, new[] { "Title", "ComesIn", "Comes", "LeavesHere", "Leaves", "Body", "Replace", "Keep" });
                Cloud.Question.Keep();
                yield return Until(() => Cloud.Save.Status == CloudStatus.Saved);

                void Check(string what, RectTransform card, IEnumerable<string> names)
                {
                    Canvas.ForceUpdateCanvases();
                    var found = ResetProgressTests.Overlaps(card, names.Select(n => (n, (RectTransform)card.Find(n))).ToList());
                    found.AddRange(card.GetComponentsInChildren<TMPro.TMP_Text>().Where(t => t.isTextTruncated || t.isTextOverflowing).Select(t => $"cut off: {t.name} \"{t.text}\""));
                    found.AddRange(ResetProgressTests.Overflows(card));
                    if (width < height) found.AddRange(UiHarness.TextProblems(card, 29.4f * 1080f / ((RectTransform)c.Ui.Overlay.root).rect.width));
                    problems.AddRange(found.Select(p => $"{what} {width}x{height}: {p}"));
                }
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }
    }
}
