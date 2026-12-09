using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Settings' music list: the Hall's music is chosen there (Default, Shuffle
    /// or a track), kept across a restart, and a track tried from the list
    /// gives the music back when the list closes. Saves go to a slot of their own.
    /// </summary>
    public sealed class MusicSheetTests
    {
        private const string Slot = "test-music-sheet";

        [SetUp]
        public void SetUp() => new SaveService(Slot).EraseAll();

        [TearDown]
        public void TearDown()
        {
            new SaveService(Slot).EraseAll();
            UiHarness.Teardown();
        }

        private static IEnumerator Boot()
        {
            LaunchOptions.Override = LaunchOptions.Create(null, speed: 1f, seed: 7, fresh: false, nameHouse: false, saveSlot: Slot);
            GameBootstrap.PrepareFamily = family =>
            {
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
            };
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            yield return HallAndIndex();
        }

        private static IEnumerator HallAndIndex()
        {
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));
            var music = UiHarness.Context.Sound.Music;
            Assert.That(music, Is.Not.Null, "no music player");
            while (Time.realtimeSinceStartup < until && !music.Indexed) yield return null;
            Assert.That(music.Tracks.Count, Is.GreaterThanOrEqualTo(7), "the track list was not read");
        }

        [UnityTest]
        public IEnumerator The_chosen_hall_track_plays_and_survives_a_restart()
        {
            yield return Boot();
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            Assert.That(c.Progression.HallMusic, Is.Empty);
            Assert.That(director.HallTrackKeys(false), Is.EqualTo(new[] { MusicKeys.Hall }), "by default the Hall plays its own track");

            c.Settings.Show(true, false);
            c.Settings.Music.Show(c.Sound.Music, c.Progression.HallMusic);
            yield return null;
            var crypt = c.Settings.Music.Rows.First(r => r.Key == "crypt");
            Assert.That(c.Settings.Music.Rows.Single(r => r.HallChosen).Key, Is.EqualTo(MusicKeys.Hall), "one row is always the Hall's music");
            crypt.HallMark.Press();
            yield return null;
            Assert.That(c.Progression.HallMusic, Is.EqualTo("crypt"));
            Assert.That(crypt.HallChosen, Is.True);
            Assert.That(c.Settings.Music.Rows.Count(r => r.HallChosen), Is.EqualTo(1));
            Assert.That(director.HallTrackKeys(false)[0], Is.EqualTo("crypt"));
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && c.Sound.Music.Current != "crypt") yield return null;
            Assert.That(c.Sound.Music.Current, Is.EqualTo("crypt"), "the choice did not apply at once");
            director.FlushSaves();

            // A restart: the same save slot, a new scene.
            yield return SceneManager.LoadSceneAsync("Main");
            yield return HallAndIndex();
            Assert.That(UiHarness.Context.Progression.HallMusic, Is.EqualTo("crypt"), "the choice was not kept");
            Assert.That(GameDirector.Current.HallTrackKeys(false)[0], Is.EqualTo("crypt"));
        }

        [UnityTest]
        public IEnumerator Default_and_shuffle()
        {
            yield return Boot();
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            var sheet = c.Settings.Music;
            c.Settings.Show(true, false);
            sheet.Show(c.Sound.Music, c.Progression.HallMusic);
            yield return null;

            sheet.Choose(MusicKeys.Shuffle);
            Assert.That(c.Progression.HallMusic, Is.EqualTo(MusicKeys.Shuffle));
            yield return null;
            Assert.That(sheet.Rows.Any(r => r.HallChosen), Is.False, "with Shuffle no single track is the Hall's");
            string last = director.HallTrackKeys(false)[0];
            for (int i = 0; i < 12; i++)
            {
                string next = director.HallTrackKeys(true)[0];
                Assert.That(next, Is.Not.EqualTo(last), "Shuffle played the same track twice in a row");
                Assert.That(next, Is.Not.EqualTo(MusicKeys.Credits), "Shuffle drew the credits song");
                last = next;
            }

            sheet.Choose(string.Empty);
            Assert.That(c.Progression.HallMusic, Is.Empty);
            Assert.That(director.HallTrackKeys(true), Is.EqualTo(new[] { MusicKeys.Hall }));
            sheet.Choose(MusicKeys.Hall);
            Assert.That(c.Progression.HallMusic, Is.Empty, "the Hall's own track is the default");
        }

        [UnityTest]
        public IEnumerator A_track_tried_from_the_list_gives_the_music_back_when_the_list_closes()
        {
            yield return Boot();
            var c = UiHarness.Context;
            var music = c.Sound.Music;
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && music.Current != MusicKeys.Hall) yield return null;
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall));

            c.Settings.Show(true, false);
            var sheet = c.Settings.Music;
            sheet.Show(music, c.Progression.HallMusic);
            yield return null;
            var row = sheet.Rows.First(r => r.Key == "library");
            Assert.That(music.IsLoading("library"), Is.False);
            sheet.TogglePreview("library");
            // The editor reads the file within a frame or two, so the row is checked against the player while it lasts.
            Assert.That(music.IsLoading("library"), Is.True, "a track not yet downloaded is loading");
            until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && !(music.Current == "library" && music.Playing))
            {
                yield return null;
                if (music.IsLoading("library") && music.Current != "library") Assert.That(row.Loading, Is.True, "the row does not show the loading");
            }

            yield return null;
            Assert.That(row.Loading, Is.False);
            Assert.That(row.Sounding, Is.True, "the sounding row is marked");
            Assert.That(sheet.Rows.Count(r => r.Sounding), Is.EqualTo(1));

            c.Settings.Close();
            Assert.That(sheet.Open, Is.False, "Back closes the list first");
            Assert.That(c.Settings.Open, Is.True);
            Assert.That(music.Previewing, Is.Null);
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall), "the Hall's track came back");
        }

        // ---------- Layout ----------

        private const string LongTitles =
            "a_track_with_an_unusually_long_file_name\t\t100\n"
            + "boss\tNone Shall Pass\t178.47\n"
            + "credits\tThe House Remembers\t215.88\n"
            + "crypt\tDust and Lanterns Down the Long Corridors of the Very Old Crypt\t179.67\n"
            + "deep\tBelow the Last Stair\t188.84\n"
            + "hall\tEmbers at the Gate\t188.89\n"
            + "library\tWhispering Shelves\t194.77\n"
            + "yard\tWooden Swords\t183.28\n";

        [UnityTest] public IEnumerator Music_sheet_fits_at_390x844() => SheetAt(780, 1688);

        [UnityTest] public IEnumerator Music_sheet_fits_at_390x664() => SheetAt(780, 1328);

        [UnityTest] public IEnumerator Music_sheet_fits_at_360x640() => SheetAt(720, 1280);

        [UnityTest] public IEnumerator Music_sheet_fits_at_1080x1920() => SheetAt(1080, 1920);

        private static IEnumerator SheetAt(int width, int height)
        {
            yield return UiHarness.Load(null);
            yield return UiHarness.Resolution(width, height);
            var c = UiHarness.Context;
            var music = c.Sound.Music;
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && !music.Indexed) yield return null;
            music.UseIndex(LongTitles);
            c.Settings.Show(true, false);
            var sheet = c.Settings.Music;
            sheet.Show(music, string.Empty);
            yield return UiHarness.Wait(0.5f);

            var space = (RectTransform)c.Settings.transform;
            var card = sheet.Card;
            var parts = new List<(string, RectTransform)> { ("Card", card) };
            var problems = ResetProgressTests.Overlaps(space, parts);
            var inside = new[] { "Title", "By", "HallPlays", "Default", "Shuffle", "Hint", "List", "Close" }.Select(n => (n, (RectTransform)card.Find(n))).ToList();
            problems.AddRange(ResetProgressTests.Overlaps(card, inside));
            foreach (var row in sheet.Rows.Where(r => r.gameObject.activeSelf))
            {
                problems.AddRange(ResetProgressTests.Overflows(row.transform));
                row.TitleText.ForceMeshUpdate();
                if (row.TitleText.textInfo.lineCount > 2) problems.Add(row.Key + " title runs to " + row.TitleText.textInfo.lineCount + " lines");
                var title = UiHarness.LocalRect((RectTransform)row.transform, row.TitleText.rectTransform);
                var mark = UiHarness.LocalRect((RectTransform)row.transform, row.HallMark.Rect);
                if (title.Overlaps(mark)) problems.Add(row.Key + " title touches the Hall mark");
            }

            problems.AddRange(ResetProgressTests.Overflows(card.Find("Default")));
            problems.AddRange(ResetProgressTests.Overflows(card.Find("Shuffle")));
            Assert.That(problems, Is.Empty, $"{width}x{height}: " + string.Join("; ", problems));
            Assert.That(sheet.Scroll.content.rect.height, Is.GreaterThan(sheet.Scroll.viewport.rect.height), "eight tracks scroll");
            Assert.That(sheet.Rows.Single(r => r.Key == "a_track_with_an_unusually_long_file_name").Title, Is.EqualTo("A Track With An Unusually Long File Name"));
            Assert.That(sheet.Rows.Where(r => r.gameObject.activeSelf).Select(r => r.Key), Is.EqualTo(new[] { "hall", "yard", "crypt", "library", "deep", "boss", "credits", "a_track_with_an_unusually_long_file_name" }),
                "the list runs in the order a family meets the tracks");
            yield return UiHarness.Capture($"music-{width}x{height}");
        }
    }
}
