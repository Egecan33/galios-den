using System.Collections;
using System.IO;
using System.Linq;
using GaliosDen.Core.World;
using GaliosDen.Game.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    public sealed class MusicPlayerTests
    {
        [UnityTest]
        public IEnumerator The_first_track_that_exists_plays_and_a_place_without_one_falls_silent()
        {
            var go = new GameObject("Music");
            var music = go.AddComponent<MusicPlayer>();
            var boss = AudioClip.Create("boss", 4410, 1, 44100, false);
            music.Loader = key => key == MusicKeys.Boss ? boss : null;
            music.Initialise(false);
            yield return null;

            music.Play(MusicKeys.Keeper, MusicKeys.Boss, MusicKeys.For(BiomeId.Deep));
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Boss), "the Keeper has no track, so the boss track plays");
            float until = Time.realtimeSinceStartup + MusicPlayer.FadeSeconds + 1.5f;
            while (Time.realtimeSinceStartup < until && !music.Playing) yield return null;
            Assert.That(music.Playing, Is.True, "the track never faded in");

            music.Play(MusicKeys.For(BiomeId.Crypt));
            Assert.That(music.Current, Is.Null, "no file for the crypt: silence");
            until = Time.realtimeSinceStartup + MusicPlayer.FadeSeconds + 1.5f;
            while (Time.realtimeSinceStartup < until && music.Playing) yield return null;
            Assert.That(music.Playing, Is.False, "the old track kept playing");
            Object.Destroy(go);
            Object.Destroy(boss);
        }

        [UnityTest]
        public IEnumerator The_yard_track_on_disk_is_listed_fetched_and_played()
        {
            string folder = Path.Combine(Application.streamingAssetsPath, MusicPlayer.Folder);
            if (!File.Exists(Path.Combine(folder, MusicKeys.Hall + MusicPlayer.Extension))) Assert.Ignore("no hall track in StreamingAssets/Music");

            var go = new GameObject("Music");
            var music = go.AddComponent<MusicPlayer>();
            music.Initialise(false);
            music.Play(MusicKeys.Yard, MusicKeys.Hall);
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && !music.Playing) yield return null;

            Assert.That(music.Current, Is.EqualTo(MusicKeys.Yard), "the yard track never arrived (it is asked for first, the hall's is its fallback)");
            Assert.That(music.Playing, Is.True);
            foreach (var key in music.Known)
            {
                Assert.That(File.Exists(Path.Combine(folder, key + MusicPlayer.Extension)), Is.True, "tracks.txt lists " + key + " but it has no file");
            }

            Object.Destroy(go);
        }

        private static AudioClip Clip(string name, float seconds) => AudioClip.Create(name, (int)(44100 * seconds), 1, 44100, false);

        private static MusicPlayer Player(GameObject go, params AudioClip[] clips)
        {
            var music = go.AddComponent<MusicPlayer>();
            music.Loader = key => System.Array.Find(clips, c => c.name == key);
            music.StartGrace = 0.05f;
            music.Initialise(false);
            return music;
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds = 6f)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
        }

        [UnityTest]
        public IEnumerator A_one_shot_plays_once_and_then_the_player_goes_quiet_when_nothing_else_was_asked_for()
        {
            var go = new GameObject("Music");
            var credits = Clip("credits", 0.4f);
            var music = Player(go, credits);
            yield return null;

            music.PlayOnce(MusicKeys.Credits);
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Credits));
            Assert.That(music.PlayingOnce, Is.True);
            yield return Until(() => !music.PlayingOnce);
            Assert.That(music.PlayingOnce, Is.False, "the track never ended");
            Assert.That(music.Current, Is.Null, "it ended and nothing was waiting: silence, not a loop");
            Object.Destroy(go);
            Object.Destroy(credits);
        }

        [UnityTest]
        public IEnumerator Requests_made_during_a_one_shot_wait_and_the_last_one_plays_when_it_ends()
        {
            var go = new GameObject("Music");
            var credits = Clip("credits", 0.6f);
            var hall = Clip("hall", 5f);
            var crypt = Clip("crypt", 5f);
            var music = Player(go, credits, hall, crypt);
            yield return null;

            music.PlayOnce(MusicKeys.Credits);
            music.Play(MusicKeys.Hall);
            music.Play(MusicKeys.For(BiomeId.Crypt), MusicKeys.Hall);
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Credits), "a request must not interrupt the one-shot");
            yield return null;
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Credits));
            Assert.That(music.PlayingOnce, Is.True);

            yield return Until(() => !music.PlayingOnce);
            Assert.That(music.PlayingOnce, Is.False);
            Assert.That(music.Current, Is.EqualTo("crypt"), "the last request made meanwhile is what plays next");
            Object.Destroy(go);
            Object.Destroy(credits);
            Object.Destroy(hall);
            Object.Destroy(crypt);
        }

        [UnityTest]
        public IEnumerator A_descent_cuts_the_one_shot_short_and_the_dens_track_takes_over()
        {
            var go = new GameObject("Music");
            var credits = Clip("credits", 60f);
            var hall = Clip("hall", 5f);
            var crypt = Clip("crypt", 5f);
            var music = Player(go, credits, hall, crypt);
            yield return null;

            music.PlayOnce(MusicKeys.Credits);
            music.Play(MusicKeys.Hall);
            yield return null;
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Credits), "the Hall does not end the credits track");

            music.PlayDescent("crypt", MusicKeys.Hall);
            Assert.That(music.PlayingOnce, Is.False);
            Assert.That(music.Current, Is.EqualTo("crypt"));
            yield return Until(() => music.Playing);
            Assert.That(music.Playing, Is.True, "the den's track faded in");
            Object.Destroy(go);
            Object.Destroy(credits);
            Object.Destroy(hall);
            Object.Destroy(crypt);
        }

        // In a browser a downloaded track reports no length at first: on Chrome until it is decoded, on Safari and
        // iOS until its <audio> element has read the file's header, which may wait for playback to begin.
        // These clips sound for their real length while the player is told 0 (or nothing at all) about it.

        [UnityTest]
        public IEnumerator A_one_shot_whose_length_is_unknown_at_first_keeps_playing_until_its_real_length_is_known_and_has_passed()
        {
            var go = new GameObject("Music");
            var credits = Clip("credits", 1.4f);
            var hall = Clip("hall", 5f);
            var music = Player(go, credits, hall);
            float known = Time.realtimeSinceStartup + 0.6f;
            music.LengthOf = clip => clip == credits && Time.realtimeSinceStartup < known ? 0f : clip.length;
            yield return null;

            music.PlayOnce(MusicKeys.Credits);
            music.Play(MusicKeys.Hall);
            float started = Time.realtimeSinceStartup;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(music.PlayingOnce, Is.True, "a length of 0 while the track loads is not the end of the track");
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Credits), "the Hall track must wait for the credits song");

            yield return Until(() => !music.PlayingOnce);
            float lasted = Time.realtimeSinceStartup - started;
            Assert.That(music.PlayingOnce, Is.False, "the credits song never ended");
            Assert.That(lasted, Is.GreaterThan(1.2f), "it ended before its real length had passed");
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall), "the Hall track returns when it ends");
            Object.Destroy(go);
            Object.Destroy(credits);
            Object.Destroy(hall);
        }

        [UnityTest]
        public IEnumerator A_one_shot_whose_length_is_never_known_ends_when_it_stops_by_itself()
        {
            var go = new GameObject("Music");
            var credits = Clip("credits", 1.2f);
            var hall = Clip("hall", 5f);
            var music = Player(go, credits, hall);
            music.LengthOf = clip => clip == credits ? float.NaN : clip.length;
            yield return null;

            music.PlayOnce(MusicKeys.Credits);
            music.Play(MusicKeys.Hall);
            float started = Time.realtimeSinceStartup;
            yield return Until(() => Time.realtimeSinceStartup - started > 0.6f);
            Assert.That(music.PlayingOnce, Is.True, "an unknown length is not the end of the track");
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Credits));

            yield return Until(() => !music.PlayingOnce);
            Assert.That(music.PlayingOnce, Is.False, "it stopped sounding but never let the player go");
            Assert.That(Time.realtimeSinceStartup - started, Is.GreaterThan(1.1f), "it ended before it had finished sounding");
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall));
            Object.Destroy(go);
            Object.Destroy(credits);
            Object.Destroy(hall);
        }

        [UnityTest]
        public IEnumerator A_one_shot_with_no_known_length_cannot_hold_the_player_past_the_cap()
        {
            var go = new GameObject("Music");
            var credits = Clip("credits", 60f);
            var hall = Clip("hall", 5f);
            var music = Player(go, credits, hall);
            music.LengthOf = clip => clip == credits ? 0f : clip.length;
            music.LongestOnce = 0.8f;
            yield return null;

            music.PlayOnce(MusicKeys.Credits);
            music.Play(MusicKeys.Hall);
            yield return Until(() => !music.PlayingOnce, 4f);
            Assert.That(music.PlayingOnce, Is.False, "a track that never tells its length must still end at the cap");
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall));
            Object.Destroy(go);
            Object.Destroy(credits);
            Object.Destroy(hall);
        }

        [UnityTest]
        public IEnumerator The_length_listed_in_the_index_stands_in_while_the_clip_does_not_know_its_own()
        {
            var go = new GameObject("Music");
            var credits = Clip("credits", 60f);
            var hall = Clip("hall", 5f);
            var music = Player(go, credits, hall);
            music.LengthOf = clip => clip == credits ? 0f : clip.length;
            music.ListedLengths[MusicKeys.Credits] = 0.7f;
            yield return null;

            music.PlayOnce(MusicKeys.Credits);
            music.Play(MusicKeys.Hall);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(music.PlayingOnce, Is.True);
            yield return Until(() => !music.PlayingOnce, 4f);
            Assert.That(music.PlayingOnce, Is.False, "the listed length ends the track");
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall));
            Object.Destroy(go);
            Object.Destroy(credits);
            Object.Destroy(hall);
        }

        [Test]
        public void The_index_reads_names_with_or_without_a_length()
        {
            var lengths = MusicPlayer.ParseIndex("# tracks\nboss\t125.4\ncredits 215.8\r\nhall\n\nyard\tnot-a-number\n");
            Assert.That(lengths.Keys, Is.EquivalentTo(new[] { "boss", "credits", "hall", "yard" }));
            Assert.That(lengths["boss"], Is.EqualTo(125.4f).Within(0.01f));
            Assert.That(lengths["credits"], Is.EqualTo(215.8f).Within(0.01f));
            Assert.That(lengths["hall"], Is.EqualTo(0f), "an old one-column line: a name with no known length");
            Assert.That(lengths["yard"], Is.EqualTo(0f));
        }

        [Test]
        public void The_shipped_index_lists_each_track_with_its_real_length()
        {
            string folder = Path.Combine(Application.streamingAssetsPath, MusicPlayer.Folder);
            var lengths = MusicPlayer.ParseIndex(File.ReadAllText(Path.Combine(folder, MusicPlayer.IndexFile)));
            Assert.That(lengths[MusicKeys.Credits], Is.EqualTo(215.8f).Within(0.3f), "credits.mp3 is 215.8 s");
            Assert.That(lengths[MusicKeys.Hall], Is.EqualTo(188.8f).Within(0.3f), "hall.mp3 is 188.8 s");
            foreach (var pair in lengths)
            {
                Assert.That(pair.Value, Is.EqualTo(Mp3Length.Seconds(File.ReadAllBytes(Path.Combine(folder, pair.Key + MusicPlayer.Extension)))).Within(0.05f), pair.Key);
            }
        }

        [Test]
        public void The_track_list_reads_titles_in_every_format_and_makes_one_when_it_is_missing()
        {
            var tracks = MusicPlayer.ParseTracks(
                "# key<TAB>title<TAB>seconds\n"
                + "hall\tEmbers at the Gate\t188.89\n"
                + "crypt\t\t179.67\n"
                + "deep\t188.84\n"
                + "boss\n"
                + "credits 215.8\n"
                + "the_old-well\tThe Old Well, Again\n"
                + "hall\tA duplicate\t1\n");
            Assert.That(tracks.Select(t => t.Key), Is.EqualTo(new[] { "hall", "crypt", "deep", "boss", "credits", "the_old-well" }));
            Assert.That(tracks[0].Title, Is.EqualTo("Embers at the Gate"));
            Assert.That(tracks[0].Seconds, Is.EqualTo(188.89f).Within(0.01f));
            Assert.That(tracks[1].Title, Is.EqualTo("Crypt"), "an empty title is made from the file's name");
            Assert.That(tracks[1].Seconds, Is.EqualTo(179.67f).Within(0.01f));
            Assert.That(tracks[2].Title, Is.EqualTo("Deep"), "key and length, the format before titles");
            Assert.That(tracks[2].Seconds, Is.EqualTo(188.84f).Within(0.01f));
            Assert.That(tracks[3].Title, Is.EqualTo("Boss"), "one column, the first format");
            Assert.That(tracks[3].Seconds, Is.EqualTo(0f));
            Assert.That(tracks[4].Seconds, Is.EqualTo(215.8f).Within(0.01f));
            Assert.That(tracks[5].Title, Is.EqualTo("The Old Well, Again"));
            Assert.That(MusicTrack.TitleFromKey("the_old-well"), Is.EqualTo("The Old Well"));
        }

        [Test]
        public void Every_shipped_track_has_a_title_and_a_place()
        {
            string folder = Path.Combine(Application.streamingAssetsPath, MusicPlayer.Folder);
            var text = File.ReadAllText(Path.Combine(folder, MusicPlayer.IndexFile));
            var tracks = MusicPlayer.ParseTracks(text);
            Assert.That(tracks.Count, Is.GreaterThanOrEqualTo(7));
            foreach (var track in tracks)
            {
                Assert.That(track.Title, Is.Not.EqualTo(MusicTrack.TitleFromKey(track.Key)), track.Key + " has no title of its own in tracks.txt");
                Assert.That(MusicKeys.PlaceOf(track.Key), Is.Not.Null, track.Key + " plays nowhere");
            }

            Assert.That(tracks.First(t => t.Key == MusicKeys.Credits).Title, Is.EqualTo("The House Remembers"));
            Assert.That(tracks.First(t => t.Key == MusicKeys.Hall).Title, Is.EqualTo("Embers at the Gate"));
        }

        [UnityTest]
        public IEnumerator A_preview_plays_over_the_hall_and_letting_it_go_brings_the_hall_back()
        {
            var go = new GameObject("Music");
            var hall = Clip("hall", 5f);
            var crypt = Clip("crypt", 5f);
            var music = Player(go, hall, crypt);
            yield return null;

            music.Play(MusicKeys.Hall);
            music.Preview("crypt");
            Assert.That(music.Current, Is.EqualTo("crypt"));
            Assert.That(music.Previewing, Is.EqualTo("crypt"));
            music.Play("crypt", MusicKeys.Hall);
            music.Play(MusicKeys.Hall);
            Assert.That(music.Current, Is.EqualTo("crypt"), "a request does not cut a preview");
            music.EndPreview();
            Assert.That(music.Previewing, Is.Null);
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall), "the Hall's track came back");

            music.Preview("ghost");
            Assert.That(music.HasFailed("ghost"), Is.True, "a track that cannot be had is marked");
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall), "and the music is left alone");
            Object.Destroy(go);
            Object.Destroy(hall);
            Object.Destroy(crypt);
        }

        [UnityTest]
        public IEnumerator The_credits_song_keeps_its_hold_through_a_preview_and_a_new_hall_choice()
        {
            var go = new GameObject("Music");
            var credits = Clip("credits", 60f);
            var hall = Clip("hall", 5f);
            var crypt = Clip("crypt", 5f);
            var music = Player(go, credits, hall, crypt);
            yield return null;

            music.PlayOnce(MusicKeys.Credits);
            music.Play(MusicKeys.Hall);
            yield return Until(() => music.Playing);
            yield return new WaitForSecondsRealtime(0.3f);

            // The Hall's music is changed in the list: it waits.
            music.Play("crypt", MusicKeys.Hall);
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Credits), "a new Hall choice cut the credits song");
            Assert.That(music.PlayingOnce, Is.True);

            music.Preview(MusicKeys.Hall);
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall));
            Assert.That(music.PlayingOnce, Is.True, "a preview does not end the credits song");
            yield return new WaitForSecondsRealtime(0.3f);
            music.EndPreview();
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Credits), "the credits song comes back after the preview");
            Assert.That(music.PlayingOnce, Is.True);
            yield return Until(() => music.Playing);
            var front = go.GetComponents<AudioSource>().First(s => s.clip == credits);
            Assert.That(front.time, Is.GreaterThan(0.15f), "it goes on where it was, not from the top");
            Object.Destroy(go);
            Object.Destroy(credits);
            Object.Destroy(hall);
            Object.Destroy(crypt);
        }

        [UnityTest]
        public IEnumerator A_one_shot_with_no_file_ends_at_once_and_hands_over()
        {
            var go = new GameObject("Music");
            var hall = Clip("hall", 5f);
            var music = Player(go, hall);
            yield return null;

            music.Play(MusicKeys.Hall);
            music.PlayOnce(MusicKeys.Credits);
            Assert.That(music.PlayingOnce, Is.False, "no credits.mp3: nothing to hold the player");
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall), "the Hall track plays on");
            Object.Destroy(go);
            Object.Destroy(hall);
        }

        [UnityTest]
        public IEnumerator Mute_silences_a_one_shot_without_ending_it()
        {
            var go = new GameObject("Music");
            var credits = Clip("credits", 60f);
            var music = Player(go, credits);
            yield return null;

            music.PlayOnce(MusicKeys.Credits);
            music.SetMuted(true);
            yield return Until(() => music.Playing);
            for (int i = 0; i < 5; i++) yield return null;
            foreach (var source in go.GetComponents<AudioSource>()) Assert.That(source.volume, Is.EqualTo(0f), "muted must be silent");
            Assert.That(music.PlayingOnce, Is.True, "mute does not end the track");

            music.SetMuted(false);
            yield return null;
            float loudest = 0f;
            foreach (var source in go.GetComponents<AudioSource>()) loudest = Mathf.Max(loudest, source.volume);
            Assert.That(loudest, Is.GreaterThan(0f), "unmuted it sounds again");
            Object.Destroy(go);
            Object.Destroy(credits);
        }

        [UnityTest]
        public IEnumerator The_yard_has_its_own_track_and_the_hall_track_returns_when_it_is_left()
        {
            var go = new GameObject("Music");
            var yard = Clip("yard", 5f);
            var hall = Clip("hall", 5f);
            var music = Player(go, yard, hall);
            yield return null;

            music.PlayDescent(MusicKeys.Yard, MusicKeys.Hall);
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Yard));
            music.Play(MusicKeys.Hall);
            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall));
            Object.Destroy(go);
            Object.Destroy(yard);
            Object.Destroy(hall);
        }

        [Test]
        public void The_credits_and_yard_tracks_ship_and_are_listed()
        {
            string folder = Path.Combine(Application.streamingAssetsPath, MusicPlayer.Folder);
            var listed = MusicPlayer.ParseIndex(File.ReadAllText(Path.Combine(folder, MusicPlayer.IndexFile)));
            foreach (var key in new[] { MusicKeys.Credits, MusicKeys.Yard })
            {
                Assert.That(File.Exists(Path.Combine(folder, key + MusicPlayer.Extension)), Is.True, key + ".mp3 is missing");
                Assert.That(listed.ContainsKey(key), Is.True, "tracks.txt does not list " + key);
            }
        }

        [Test]
        public void Every_biome_has_a_track_name()
        {
            foreach (BiomeId biome in System.Enum.GetValues(typeof(BiomeId)))
            {
                Assert.That(string.IsNullOrEmpty(MusicKeys.For(biome)), Is.False, biome.ToString());
            }

            Assert.That(MusicKeys.For(BiomeId.Deep), Is.EqualTo("deep"));
        }
    }
}
