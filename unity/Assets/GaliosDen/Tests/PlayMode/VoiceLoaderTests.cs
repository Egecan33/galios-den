using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Story;
using GaliosDen.Game.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>The recorded lines on disk: every one listed is there, belongs to a line of the game and can be fetched when asked for.</summary>
    public sealed class VoiceLoaderTests
    {
        private static string Folder => Path.Combine(Application.streamingAssetsPath, VoiceLoader.Folder);

        private static List<string> Listed() => File.ReadAllLines(Path.Combine(Folder, VoiceLoader.IndexFile))
            .Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').ToList();

        [Test]
        public void The_list_and_the_files_agree()
        {
            var listed = Listed();
            var files = VoiceBank.Recorded.Where(l => Directory.Exists(Path.Combine(Folder, l)))
                .SelectMany(l => Directory.GetFiles(Path.Combine(Folder, l), "*.mp3").Select(f => l + "/" + Path.GetFileNameWithoutExtension(f)));
            Assert.That(listed, Is.EquivalentTo(files));

            var ids = new HashSet<string>(WardenLines.All.Where(l => l.Voiced).Select(l => l.Id));
            ids.UnionWith(LedgerPages.All.Select(p => p.VoiceId));
            ids.UnionWith(SceneLines.All.Select(l => l.Id));
            Assert.That(listed.Where(key => !ids.Contains(key.Substring(key.IndexOf('/') + 1))), Is.Empty, "a recording nobody speaks");
        }

        [UnityTest]
        public IEnumerator A_recording_arrives_when_it_is_wanted_and_a_missing_one_costs_nothing()
        {
            var host = new GameObject("Voices");
            host.AddComponent<VoiceLoader>();
            try
            {
                VoiceBank.Source = null;
                AudioClip got = null;
                VoiceBank.When("nobody.says.this", clip => got = clip);
                string known = Listed().FirstOrDefault(k => k.StartsWith("en/"));
                AudioClip heard = null;
                if (known != null) VoiceBank.When(known.Substring(3), clip => heard = clip);
                float until = Time.realtimeSinceStartup + 10f;
                while (known != null && heard == null && Time.realtimeSinceStartup < until) yield return null;
                yield return UiHarness.Wait(0.2f);
                Assert.That(got, Is.Null);
                Assert.That(VoiceBank.Clip("nobody.says.this"), Is.Null);
                if (known != null)
                {
                    Assert.That(heard, Is.Not.Null, known);
                    Assert.That(heard.length, Is.GreaterThan(0.2f));
                    Assert.That(VoiceBank.Clip(known.Substring(3)), Is.SameAs(heard));
                }
            }
            finally
            {
                Object.Destroy(host);
            }
        }

        [UnityTest]
        public IEnumerator A_recording_that_is_still_being_decoded_is_not_given_out()
        {
            string known = Listed().First(k => k.StartsWith("en/")).Substring(3);
            var host = new GameObject("Voices");
            host.AddComponent<VoiceLoader>();
            var state = VoiceLoader.StateOf;
            int asked = 0;
            bool decoded = false;
            try
            {
                VoiceBank.Source = null;
                VoiceLoader.StateOf = _ =>
                {
                    asked++;
                    return decoded ? AudioDataLoadState.Loaded : AudioDataLoadState.Loading;
                };
                AudioClip heard = null;
                VoiceBank.When(known, clip => heard = clip);
                float until = Time.realtimeSinceStartup + 10f;
                while (asked < 5 && heard == null && Time.realtimeSinceStartup < until) yield return null;
                Assert.That(asked, Is.GreaterThanOrEqualTo(5), "it arrived and was looked at");
                Assert.That(heard, Is.Null, "a browser would play it as silence");
                Assert.That(VoiceBank.Clip(known), Is.Null);

                decoded = true;
                while (heard == null && Time.realtimeSinceStartup < until) yield return null;
                Assert.That(heard, Is.Not.Null);
                Assert.That(VoiceBank.Clip(known), Is.SameAs(heard));
            }
            finally
            {
                VoiceLoader.StateOf = state;
                Object.Destroy(host);
            }
        }
    }
}
