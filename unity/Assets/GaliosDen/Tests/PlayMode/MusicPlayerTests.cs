using System.Collections;
using System.IO;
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
            var listed = new System.Collections.Generic.HashSet<string>(File.ReadAllText(Path.Combine(folder, MusicPlayer.IndexFile)).Split('\n'));
            foreach (var key in new[] { MusicKeys.Credits, MusicKeys.Yard })
            {
                Assert.That(File.Exists(Path.Combine(folder, key + MusicPlayer.Extension)), Is.True, key + ".mp3 is missing");
                Assert.That(listed.Contains(key), Is.True, "tracks.txt does not list " + key);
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
