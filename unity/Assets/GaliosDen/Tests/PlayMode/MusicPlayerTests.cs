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
        public IEnumerator The_hall_track_on_disk_is_listed_fetched_and_played()
        {
            string folder = Path.Combine(Application.streamingAssetsPath, MusicPlayer.Folder);
            if (!File.Exists(Path.Combine(folder, MusicKeys.Hall + MusicPlayer.Extension))) Assert.Ignore("no hall track in StreamingAssets/Music");

            var go = new GameObject("Music");
            var music = go.AddComponent<MusicPlayer>();
            music.Initialise(false);
            music.Play(MusicKeys.Yard, MusicKeys.Hall);
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && !music.Playing) yield return null;

            Assert.That(music.Current, Is.EqualTo(MusicKeys.Hall), "the hall track never arrived");
            Assert.That(music.Playing, Is.True);
            foreach (var key in music.Known)
            {
                Assert.That(File.Exists(Path.Combine(folder, key + MusicPlayer.Extension)), Is.True, "tracks.txt lists " + key + " but it has no file");
            }

            Object.Destroy(go);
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
