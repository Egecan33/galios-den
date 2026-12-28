using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// "Save backup": a house goes out as a code and comes back whole, on the
    /// same device or another; a bad code changes nothing; the house it
    /// replaces is kept and can come back.
    /// </summary>
    public sealed class BackupTests
    {
        /// <summary>A store that holds only so many letters.</summary>
        private sealed class Shelf : ISaveStore
        {
            public readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
            public int Room = int.MaxValue;

            public string Read(string key) => Texts.TryGetValue(key, out var text) ? text : string.Empty;

            public void Write(string key, string text)
            {
                if (text.Length + Texts.Where(p => p.Key != key).Sum(p => p.Value.Length) > Room) throw new IOException("full");
                Texts[key] = text;
            }

            public void Delete(string key) => Texts.Remove(key);
        }

        [TearDown]
        public void TearDown()
        {
            DeviceFiles.Override = null;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static Progression House(string name, ulong seed, int generations = 4)
        {
            var family = Progression.NewGame(new SeededRandom(seed), "en");
            family.RenameHouse(name);
            UiHarness.SeedHistory(family, generations, false, seed);
            UiShot.SendSomebody(family);
            return family;
        }

        private static Progression Fullest()
        {
            var family = DevHouse.Build(DevHouse.DefaultSeed, "tr");
            return family;
        }

        // ---------- The code ----------

        [Test]
        public void The_fullest_house_there_is_comes_back_to_the_letter()
        {
            var saves = new SaveService(new Shelf());
            var family = Fullest();
            string code = saves.WriteCode(family);
            string json = JsonUtility.ToJson(family.ToSaveData());
            Debug.Log($"The fullest house: {json.Length} letters of save, {code.Length} of code.");
            var house = saves.ReadCode(code);
            Assert.That(house.Problem, Is.EqualTo(BackupProblem.None));
            Assert.That(JsonUtility.ToJson(house.Save), Is.EqualTo(json));
            Assert.That(house.Card.Name, Is.EqualTo(family.Bloodline.FamilyName));
            Assert.That(house.Card.Gold, Is.EqualTo(family.Wallet));
            Assert.That(code.Length, Is.LessThan(json.Length / 2));
        }

        [Test]
        public void A_house_moves_between_a_browser_and_a_phone_both_ways()
        {
            string folder = Path.Combine(Application.temporaryCachePath, "backup-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var browser = new SaveService(new Shelf());
                var phone = new SaveService(new FileSaveStore(folder));
                var there = House("Hartwell", 11);
                var here = House("Demir", 12);
                browser.Save(there);
                phone.Save(here);

                Assert.That(phone.Replace(here, phone.ReadCode(browser.WriteCode(there)).Save), Is.True);
                Assert.That(phone.Load().Bloodline.FamilyName, Is.EqualTo("Hartwell"));
                here.RenameHouse("Hartwells");
                Assert.That(browser.Replace(there, browser.ReadCode(phone.WriteCode(here)).Save), Is.True);
                Assert.That(browser.Load().Bloodline.FamilyName, Is.EqualTo("Hartwells"));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void A_house_from_a_newer_game_and_one_that_cannot_be_read_are_told_apart()
        {
            var saves = new SaveService(new Shelf());
            string json = JsonUtility.ToJson(House("Hartwell", 11).ToSaveData());
            Assert.That(saves.ReadCode(BackupCode.Write(json.Replace("\"version\":2", "\"version\":3"))).Problem, Is.EqualTo(BackupProblem.Newer));
            Assert.That(saves.ReadCode(BackupCode.Write("{\"version\":2,\"bloodline\":{\"familyName\":\"X\",\"heirs\":[{\"id\":5,\"parentId\":3}]}}")).Problem, Is.EqualTo(BackupProblem.Unreadable));
            Assert.That(saves.ReadCode(BackupCode.Write("not a save at all")).Problem, Is.EqualTo(BackupProblem.Unreadable));
            Assert.That(saves.ReadCode("hello").Problem, Is.EqualTo(BackupProblem.NotACode));
        }

        [Test]
        public void Developer_houses_and_players_houses_do_not_mix()
        {
            var shelf = new Shelf();
            var player = new SaveService(shelf);
            var dev = new SaveService(shelf, "dev");
            var family = House("Hartwell", 11);
            Assert.That(player.ReadCode(dev.WriteCode(family)).Problem, Is.EqualTo(BackupProblem.OtherSlot));
            Assert.That(dev.ReadCode(player.WriteCode(family)).Problem, Is.EqualTo(BackupProblem.OtherSlot));
            Assert.That(dev.ReadCode(dev.WriteCode(family)).Problem, Is.EqualTo(BackupProblem.None));
        }

        [Test]
        public void The_replaced_house_is_kept_and_can_come_back()
        {
            var shelf = new Shelf();
            var saves = new SaveService(shelf);
            var family = House("Demir", 12);
            saves.Save(family);
            string before = JsonUtility.ToJson(family.ToSaveData());
            Assert.That(saves.KeptHouse(), Is.Null);
            saves.SaveRun(new RunSnapshot { version = RunSnapshot.CurrentVersion });

            Assert.That(saves.Replace(family, saves.ReadCode(saves.WriteCode(House("Hartwell", 11))).Save), Is.True);
            Assert.That(family.Bloodline.FamilyName, Is.EqualTo("Hartwell"));
            Assert.That(saves.RawSave, Is.EqualTo(JsonUtility.ToJson(family.ToSaveData())), "the disk and the game hold the same house");
            Assert.That(saves.RunText, Is.Empty, "the waiting descent was the other house's");
            Assert.That(shelf.Read(SaveService.GoodKey), Does.Not.Contain("Demir"), "a broken save must not bring back the replaced house");

            var kept = saves.KeptHouse();
            Assert.That(kept.Card.Name, Is.EqualTo("Demir"));
            Assert.That(saves.Replace(family, kept.Save), Is.True);
            Assert.That(JsonUtility.ToJson(family.ToSaveData()), Is.EqualTo(before));
            Assert.That(saves.KeptHouse().Card.Name, Is.EqualTo("Hartwell"));
        }

        [Test]
        public void Without_room_for_both_houses_nothing_changes()
        {
            var shelf = new Shelf();
            var saves = new SaveService(shelf);
            var family = House("Demir", 12);
            saves.Save(family);
            string before = saves.RawSave;
            var other = saves.ReadCode(saves.WriteCode(House("Hartwell", 11, 6)));
            shelf.Room = before.Length + 40;
            LogAssert.ignoreFailingMessages = true;
            Assert.That(saves.Replace(family, other.Save), Is.False);
            Assert.That(family.Bloodline.FamilyName, Is.EqualTo("Demir"));
            Assert.That(saves.RawSave, Is.EqualTo(before));
            Assert.That(saves.KeptHouse(), Is.Null);

            // Room for the copy, not for the longer house.
            shelf.Room = before.Length + saves.WriteCode(family).Length + 10;
            Assert.That(saves.Replace(family, other.Save), Is.False);
            Assert.That(saves.RawSave, Is.EqualTo(before));
            Assert.That(saves.KeptHouse(), Is.Null, "no copy is kept of a house that never left");

            SaveTabs.OutdatedOverride = _ => true;
            shelf.Room = int.MaxValue;
            Assert.That(saves.Replace(family, other.Save), Is.False, "another tab has the house");
            SaveTabs.OutdatedOverride = null;
            LogAssert.ignoreFailingMessages = false;
        }

        // ---------- The sheet ----------

        /// <summary>A device whose clipboard and files are held by the test.</summary>
        internal sealed class FakeDevice : IDevice
        {
            public string Clipboard = string.Empty;
            public string File;
            public string FileName;
            public byte[] Picture;
            public DeviceResult PictureResult = DeviceResult.Shared;
            public string PictureAt;
            public int Kept;

            public bool HasFiles { get; set; } = true;

            public bool TakesPictures { get; set; } = true;

            public bool SharesPictures { get; set; } = true;

            public bool Forgets { get; set; }

            public void Copy(string text, PageWords words, System.Action<DeviceAnswer> done)
            {
                Clipboard = text;
                done(new DeviceAnswer(DeviceResult.Done));
            }

            public void Paste(PageWords words, System.Action<DeviceAnswer> done) => done(new DeviceAnswer(DeviceResult.Done, Clipboard));

            public void SaveText(string fileName, string text, PageWords words, System.Action<DeviceAnswer> done)
            {
                FileName = fileName;
                File = text;
                done(new DeviceAnswer(DeviceResult.Done));
            }

            public void OpenText(PageWords words, System.Action<DeviceAnswer> done) => done(new DeviceAnswer(File == null ? DeviceResult.Failed : DeviceResult.Done, File));

            public void SendPicture(string fileName, byte[] jpg, PageWords words, System.Action<DeviceAnswer> done)
            {
                FileName = fileName;
                Picture = jpg;
                done(new DeviceAnswer(PictureResult, PictureAt));
            }

            public void AskToKeep() => Kept++;
        }

        private static IEnumerator Hall()
        {
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            yield return UiHarness.Wait(0.5f);
        }

        [UnityTest]
        public IEnumerator A_house_is_read_in_only_after_a_yes_and_the_hall_becomes_its()
        {
            var device = new FakeDevice();
            DeviceFiles.Override = device;
            var other = House("Hartwell", 11);
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 2, false, 12);
                UiShot.SendSomebody(family);
                family.RenameHouse("Demir");
            });
            yield return Hall();
            var c = UiHarness.Context;
            var here = c.Progression;
            c.Settings.Show(true, false);
            var sheet = c.Settings.Backup;
            sheet.Show();
            yield return null;
            Assert.That(sheet.OffersKept, Is.False);

            // Out, as a code and as a file: both read back as this very house.
            sheet.CopyCode();
            sheet.SaveFile();
            Assert.That(c.Saves.ReadCode(device.Clipboard).Card.Name, Is.EqualTo("Demir"));
            Assert.That(c.Saves.ReadCode(device.File).Card.Gold, Is.EqualTo(here.Wallet));
            Assert.That(device.FileName, Is.EqualTo("gabalios-den-demir-" + here.Year + ".txt"));

            // A bad code: one sentence and nothing else.
            string before = JsonUtility.ToJson(here.ToSaveData());
            device.Clipboard = device.Clipboard.Substring(0, device.Clipboard.Length / 2);
            sheet.PasteCode();
            Assert.That(sheet.Asking, Is.False);
            Assert.That(sheet.Status, Is.EqualTo(BackupCode.Sentence(BackupProblem.Cut)));

            // A good one asks; a no changes nothing.
            device.File = c.Saves.WriteCode(other);
            sheet.OpenFile();
            Assert.That(sheet.Asking, Is.True);
            c.Settings.Close();
            Assert.That(sheet.Asking, Is.False, "closing answers no");
            Assert.That(sheet.Open, Is.True);
            Assert.That(JsonUtility.ToJson(here.ToSaveData()), Is.EqualTo(before));

            sheet.OpenFile();
            sheet.Confirm();
            yield return null;
            Assert.That(here.Bloodline.FamilyName, Is.EqualTo("Hartwell"));
            Assert.That(here.Wallet, Is.EqualTo(other.Wallet));
            Assert.That(c.Settings.Open, Is.False);
            Assert.That(c.Hall.HouseLine, Does.Contain("Hartwell"));
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));

            // It plays: a descent starts with its own heir.
            yield return UiHarness.Wait(0.5f);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until && !c.Hud.gameObject.activeInHierarchy) yield return null;
            Assert.That(c.Hud.gameObject.activeInHierarchy, Is.True, "the new house can go down");
        }

        private static readonly (int, int)[] Sizes = { (780, 1328), (780, 1688), (1080, 1920) };

        [UnityTest]
        public IEnumerator The_sheet_and_its_question_fit_every_screen([Values("en", "tr", "de", "es")] string language)
        {
            DeviceFiles.Override = new FakeDevice { Forgets = true };
            UiHarness.Language = language;
            yield return UiHarness.Load(family =>
            {
                UiHarness.SeedHistory(family, 5, false, 12);
                UiShot.SendSomebody(family);
                family.RenameHouse("Yıldırımoğulları");
            });
            yield return Hall();
            var c = UiHarness.Context;
            var kept = c.Saves.ReadCode(c.Saves.WriteCode(House("Hartwell", 11)));
            c.Settings.Backup.KeptHouse = () => kept;
            var problems = new List<string>();
            foreach (var (width, height) in Sizes)
            {
                yield return UiHarness.Resolution(width, height);
                c.Pause.Show();
                yield return UiHarness.Wait(0.4f);
                yield return UiHarness.Capture($"keep-pause-{language}-{width}x{height}");
                problems.AddRange(UiHarness.TextProblems(c.Pause.transform, 29.4f * 1080f / ((RectTransform)c.Ui.Overlay.root).rect.width).Select(p => $"pause {width}x{height}: {p}"));
                c.Pause.Hide();
                yield return UiHarness.Wait(0.4f);
                c.Settings.Show(true, false);
                yield return UiHarness.Wait(0.4f);
                yield return UiHarness.Capture($"keep-settings-{language}-{width}x{height}");
                Check("settings", c.Settings.Card, c.Settings.Card.Cast<Transform>().Where(t => t.gameObject.activeSelf && t.GetComponentInChildren<TMPro.TMP_Text>() != null).Select(t => t.name));
                var sheet = c.Settings.Backup;
                sheet.Show();
                sheet.Offer("nothing");
                yield return UiHarness.Wait(0.4f);
                Assert.That(sheet.WarnsOfForgetting && sheet.OffersKept, Is.True);
                yield return UiHarness.Capture($"keep-backup-{language}-{width}x{height}");
                Check("backup", sheet.Card, new[] { "Title", "Present", "Body", "Out", "Copy", "SaveFile", "In", "Paste", "OpenFile", "Status", "Kept", "Forgets", "Close" });
                sheet.Offer(c.Saves.WriteCode(House("Hartwell", 11)));
                yield return UiHarness.Wait(0.4f);
                Assert.That(sheet.Asking, Is.True);
                yield return UiHarness.Capture($"keep-replace-{language}-{width}x{height}");
                Check("question", sheet.AskCard, new[] { "Title", "ComesIn", "Comes", "LeavesHere", "Leaves", "Body", "Replace", "Keep" });
                sheet.Keep();
                sheet.Close();
                c.Settings.CloseNow();

                void Check(string what, RectTransform card, IEnumerable<string> names)
                {
                    Canvas.ForceUpdateCanvases();
                    var parts = names.Select(n => (n, (RectTransform)card.Find(n))).ToList();
                    var found = ResetProgressTests.Overlaps(card, parts);
                    found.AddRange(card.GetComponentsInChildren<TMPro.TMP_Text>().Where(t => t.isTextTruncated || t.isTextOverflowing).Select(t => $"cut off: {t.name} \"{t.text}\""));
                    found.AddRange(ResetProgressTests.Overflows(card));
                    found.AddRange(UiHarness.TextProblems(card, 29.4f * 1080f / ((RectTransform)c.Ui.Overlay.root).rect.width));
                    problems.AddRange(found.Select(p => $"{what} {width}x{height}: {p}"));
                }
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void A_file_is_named_after_its_house_in_letters_every_system_takes()
        {
            Assert.That(DeviceFiles.FileName("gabalios-den-Yıldırımoğlu-37", ".txt"), Is.EqualTo("gabalios-den-yildirimoglu-37.txt"));
            Assert.That(DeviceFiles.FileName("O'Malley / ../x", ".jpg"), Is.EqualTo("omalley-x.jpg"));
        }

        [UnityTest]
        public IEnumerator A_Mac_answers_with_the_file_its_dialog_names()
        {
            string folder = Path.Combine(Application.temporaryCachePath, "mac-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string chosen = Path.Combine(folder, "my house");
            string[] asked = null;
            var mac = new MacDevice(Path.Combine(folder, "Pictures"), (script, words) =>
            {
                asked = words;
                return script == MacDevice.OpenDialog && words[0] == "no" ? (1, "", "execution error: User canceled. (-128)") : (0, chosen + (script == MacDevice.OpenDialog ? ".txt" : "") + "\n", "");
            });
            DeviceAnswer? answer = null;
            mac.SaveText("den.txt", "code", new PageWords("SAVE", "", "", ""), a => answer = a);
            while (answer == null) yield return null;
            Assert.That(asked, Is.EqualTo(new[] { "SAVE", "den.txt" }));
            Assert.That(answer.Value.Text, Is.EqualTo(chosen + ".txt"));
            Assert.That(File.ReadAllText(chosen + ".txt"), Is.EqualTo("code"));
            answer = null;
            mac.OpenText(new PageWords("OPEN", "", "", ""), a => answer = a);
            while (answer == null) yield return null;
            Assert.That(answer.Value.Text, Is.EqualTo("code"));
            answer = null;
            mac.OpenText(new PageWords("no", "", "", ""), a => answer = a);
            while (answer == null) yield return null;
            Assert.That(answer.Value.Result, Is.EqualTo(DeviceResult.Cancelled));
            mac.SendPicture("a.jpg", new byte[] { 1, 2 }, default, a => answer = a);
            Assert.That(answer.Value.Text, Is.EqualTo(Path.Combine(folder, "Pictures", "a.jpg")));
            Assert.That(File.Exists(answer.Value.Text), Is.True);
            Directory.Delete(folder, true);
        }
    }
}
