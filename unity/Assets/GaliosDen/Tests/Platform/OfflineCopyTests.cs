using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GaliosDen.Editor;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Platform.Tests
{
    /// <summary>What a web build writes for its offline copy, and what the installed game is made of.</summary>
    public sealed class OfflineCopyTests
    {
        private static readonly string Template = Path.Combine(Application.dataPath, "WebGLTemplates", "GaliosDen");
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "den-offline-" + System.Guid.NewGuid().ToString("N"));
            Put("index.html", "<meta name=\"den-build\" content=\"\"> the page");
            Put("Build/play.wasm.unityweb", "abc");
            Put("StreamingAssets/Music/hall.mp3", "a long song");
            Put("StreamingAssets/Music/tracks.txt", "hall|The Hall|10");
            Put("StreamingAssets/Music/README.txt", "for people");
            Put("sw.js", File.ReadAllText(Path.Combine(Template, "sw.js")));
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_folder, true);

        private void Put(string path, string text)
        {
            string full = Path.Combine(_folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, text);
        }

        [Test]
        public void The_worker_gets_the_stamp_and_every_file_the_game_starts_with()
        {
            OfflineCopy.Write(_folder, "1234567 2026-12-28 18:00Z");
            string worker = File.ReadAllText(Path.Combine(_folder, "sw.js"));
            Assert.That(worker, Does.Contain("stamp: \"1234567 2026-12-28 18:00Z\""));
            Assert.That(File.ReadAllText(Path.Combine(_folder, "index.html")), Does.Contain("<meta name=\"den-build\" content=\"1234567 2026-12-28 18:00Z\">"), "the page knows its build");
            var paths = Regex.Matches(worker, "path: \"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
            Assert.That(paths, Is.EqualTo(new[] { "Build/play.wasm.unityweb", "StreamingAssets/Music/tracks.txt", "index.html" }));
            Assert.That(worker, Does.Contain("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"), "the hash of abc");
        }

        [Test]
        public void A_worker_that_cannot_be_written_stops_the_build()
        {
            Put("sw.js", "const BUILD = { stamp: \"old\" };");
            Assert.That(() => OfflineCopy.Write(_folder, "x"), Throws.InvalidOperationException);
        }

        [Test]
        public void The_manifest_names_icons_that_are_there_in_the_size_it_says()
        {
            string manifest = File.ReadAllText(Path.Combine(Template, "manifest.webmanifest"));
            var icons = Regex.Matches(manifest, "\"src\": \"([^\"]+)\", \"sizes\": \"(\\d+)x").Cast<Match>().ToArray();
            Assert.That(icons.Length, Is.EqualTo(3));
            foreach (var icon in icons)
            {
                var picture = new Texture2D(2, 2);
                Assert.That(picture.LoadImage(File.ReadAllBytes(Path.Combine(Template, icon.Groups[1].Value))), Is.True);
                Assert.That((picture.width, picture.height), Is.EqualTo((int.Parse(icon.Groups[2].Value), int.Parse(icon.Groups[2].Value))));
                Object.DestroyImmediate(picture);
            }

            Assert.That(File.Exists(Path.Combine(Template, "icons/icon-180.png")), Is.True, "the iPhone's own");
            Assert.That(File.ReadAllText(Path.Combine(Template, "index.html")), Does.Contain("manifest.webmanifest").And.Contain("icons/icon-180.png").And.Contain("offline.js").And.Contain("<meta name=\"den-build\" content=\"\">"));
        }
    }
}
