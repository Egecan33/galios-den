using System;
using System.Collections;
using System.IO;
using System.Text;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// A scene as a film: one picture every twelfth of a second of its own
    /// time, whatever the machine is doing, and a list of which shot each
    /// belongs to. <c>tools/scene_film.py</c> makes the strip (a frame every half
    /// second) and the video. Which ones: <c>SCENE_FILM="KeeperFalls@390x844-en,Opening@1440x900-tr"</c>,
    /// every scene on a phone in English without it.
    /// </summary>
    [Explicit("Writes a few thousand pictures; run by name.")]
    public sealed class SceneFilm
    {
        private const int Steps = 24;
        private const int Every = 2;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            UiHarness.Teardown();
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator Film()
        {
            string asked = Environment.GetEnvironmentVariable("SCENE_FILM");
            if (string.IsNullOrEmpty(asked))
            {
                var all = new StringBuilder();
                foreach (var id in Scenes.All) all.Append(all.Length > 0 ? "," : string.Empty).Append(id).Append("@390x844-en");
                asked = all.ToString();
            }

            foreach (string one in asked.Split(','))
            {
                var parts = one.Split('@');
                yield return Shoot((SceneId)Enum.Parse(typeof(SceneId), parts[0]), parts[1]);
                Time.captureFramerate = 0;
                UiHarness.Teardown();
            }
        }

        private static IEnumerator Shoot(SceneId id, string look)
        {
            var size = look.Substring(0, look.IndexOf('-')).Split('x');
            int w = int.Parse(size[0]), h = int.Parse(size[1]);
            float scale = w < h ? 540f / w : 1280f / w;
            UiHarness.Language = look.Substring(look.IndexOf('-') + 1);
            yield return UiHarness.Load(family => SceneGallery.Finished(family, 9), 21);
            yield return UiHarness.Resolution(Mathf.RoundToInt(w * scale / 2f) * 2, Mathf.RoundToInt(h * scale / 2f) * 2);
            var director = GameDirector.Current;
            var player = director.ScenePlayer;
            UiHarness.Context.Hall.Show(UI.HallTab.Codex);
            yield return UiHarness.Wait(0.6f);
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "film", id + "-" + look));
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            var list = new StringBuilder();
            var picture = new Texture2D(UiHarness.Target.width, UiHarness.Target.height, TextureFormat.RGB24, false);
            Time.captureFramerate = Steps;
            player.Delta = () => 1f / Steps;
            director.WatchAgain(id);
            float until = Time.realtimeSinceStartup + 30f;
            while (!player.Playing && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(player.Playing, Is.True, id + " did not start");
            int frame = 0;
            for (int step = 0; player.Playing && step < Steps * 150; step++)
            {
                yield return null;
                if (step % Every != 0) continue;
                UiHarness.WorldCamera.Render();
                UiHarness.UiCamera.Render();
                var before = RenderTexture.active;
                RenderTexture.active = UiHarness.Target;
                picture.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
                RenderTexture.active = before;
                File.WriteAllBytes(Path.Combine(folder, $"{frame:0000}.jpg"), picture.EncodeToJPG(88));
                list.AppendLine(FormattableString.Invariant($"{frame}\t{player.Line}\t{player.Shot}\t{player.Clock:0.00}\t{player.Seconds:0.00}"));
                frame++;
            }

            File.WriteAllText(Path.Combine(folder, "list.txt"), list.ToString());
            UnityEngine.Object.Destroy(picture);
            Time.captureFramerate = 0;
            Assert.That(player.Playing, Is.False, id + " did not end");
        }
    }
}
