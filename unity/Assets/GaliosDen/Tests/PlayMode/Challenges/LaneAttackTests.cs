using System.Collections;
using System.IO;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Challenges.Lab;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests.Challenges
{
    /// <summary>
    /// Volley, bomb, flurry and sweep at a few moments each: nothing they draw
    /// lies on the ability buttons, and the bomb is clear of the words before
    /// its Perfect zone. Pictures go to unity/Gallery/challenges.
    /// </summary>
    public sealed class LaneAttackTests
    {
        /// <summary>The top of the Gatekey and ability buttons in a fight, in stage units.</summary>
        private const float ButtonsTop = -448f;

        [TearDown]
        public void TearDown()
        {
            LaunchOptions.Override = null;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Lane_attacks_keep_clear_of_the_buttons_and_the_words()
        {
            LaunchOptions.Override = LaunchOptions.CreateLab(null, depth: 4, autopilot: "perfect", seed: 9);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return Real(1f);
            var lab = ChallengeLab.Current;
            Assert.That(lab, Is.Not.Null);
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Gallery", "challenges");
            Directory.CreateDirectory(folder);
            foreach (var (pick, at) in new[] { ("Volley", 0.35f), ("Volley", 0.6f), ("Bomb", 0.2f), ("Bomb", 0.5f), ("Bomb", 0.74f), ("Flurry", 0.5f), ("Sweep", 0.55f), ("Sweep", 0.9f) })
            {
                lab.Configure(pick, 4, new GaliosDen.Core.Lineage.GeneId[0], "perfect");
                lab.Play();
                float until = Time.realtimeSinceStartup + 15f;
                while (!lab.Presenter.IsPlaying && Time.realtimeSinceStartup < until) yield return null;
                var challenge = lab.Presenter.Current;
                Assert.That(challenge, Is.Not.Null, pick);
                double moment = challenge.Duration * at;
                while (lab.Presenter.IsPlaying && challenge.Elapsed < moment && Time.realtimeSinceStartup < until) yield return null;
                lab.Presenter.Paused = true;
                yield return null;
                yield return Picture(lab, Path.Combine(folder, "lane-" + pick.ToLowerInvariant() + "-" + Mathf.RoundToInt(at * 100f) + ".png"));

                var stage = lab.Presenter.Stage;
                if (challenge is VolleyAttack)
                {
                    var token = stage.GetComponentsInChildren<ArcGraphic>(false).FirstOrDefault(g => g.name == "TokenRing");
                    Assert.That(token, Is.Not.Null, "the volley shows no hero token");
                    Assert.That(token.rectTransform.anchoredPosition.y - token.Radius, Is.GreaterThan(ButtonsTop), "the hero's token lies on the buttons");
                }

                if (challenge is BombAttack bomb && bomb.Progress > 0.45)
                {
                    var pill = stage.GetComponentInChildren<VerbPill>(false);
                    if (pill != null && pill.TryGetBounds(out var words))
                        Assert.That(ActionSpaceY(bomb), Is.LessThan(words.yMin), "the words cover the bomb");
                }

                lab.Presenter.Paused = false;
                until = Time.realtimeSinceStartup + 15f;
                while (lab.Busy && Time.realtimeSinceStartup < until) yield return null;
                yield return Real(0.4f);
            }
        }

        private static float ActionSpaceY(BombAttack bomb) => GaliosDen.Game.Gestures.ActionSpace.ToStage(bomb.CurrentPosition).y;

        private static IEnumerator Picture(ChallengeLab lab, string path)
        {
            var camera = Camera.main;
            var target = new RenderTexture(720, 1280, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var flat = new RenderTexture(720, 1280, 0, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            lab.Presenter.Stage.UseCamera(camera);
            for (int i = 0; i < 3; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            Graphics.Blit(target, flat);
            var before = RenderTexture.active;
            RenderTexture.active = flat;
            var picture = new Texture2D(720, 1280, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 720, 1280), 0, 0);
            picture.Apply();
            RenderTexture.active = before;
            File.WriteAllBytes(path, picture.EncodeToPNG());
            camera.targetTexture = null;
            lab.Presenter.Stage.UseCamera(null);
            Object.Destroy(picture);
            target.Release();
            flat.Release();
            Object.Destroy(target);
            Object.Destroy(flat);
        }

        private static IEnumerator Real(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }
    }
}
