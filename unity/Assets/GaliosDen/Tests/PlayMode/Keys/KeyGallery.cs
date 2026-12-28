using System;
using System.Collections;
using System.IO;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Challenges.Lab;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests.Keys
{
    /// <summary>
    /// Pictures of the fights as a player at the keys or with a pad sees them:
    /// the caps on the verb pill, the crosshair and the pick ring. Written to
    /// unity/Gallery/keys; only runs when GALIOS_GALLERY is set.
    /// </summary>
    public sealed class KeyGallery
    {
        private FakeKeys _keys;
        private FakePad _pad;

        [SetUp]
        public void SetUp()
        {
            Controls.Reset();
            Controls.Keys = _keys = new FakeKeys();
            Controls.Pad = _pad = new FakePad();
        }

        [TearDown]
        public void TearDown()
        {
            Controls.Reset();
            LaunchOptions.Override = null;
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Fights([Values("keyboard-844", "keyboard-664", "pad-844")] string how)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the pictures.");
            LaunchOptions.Override = LaunchOptions.CreateLab(null, depth: 4, autopilot: null, seed: 9);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return Real(1f);
            var lab = ChallengeLab.Current;
            bool pad = how.StartsWith("pad", StringComparison.Ordinal);
            int height = int.Parse(how.Substring(how.IndexOf('-') + 1)) * 2;
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Gallery", "keys");
            Directory.CreateDirectory(folder);
            foreach (string pick in new[] { "Strike", "Heavy", "Sigil", "WeakSpot", "Volley", "Grapple", "Bomb", "Brew", "RatChase", "SkullCups", "RuneDoor" })
            {
                lab.Configure(pick, 4, new Core.Lineage.GeneId[0], null);
                lab.Play();
                float until = Time.realtimeSinceStartup + 15f;
                while (!lab.Presenter.IsPlaying && Time.realtimeSinceStartup < until) yield return null;
                var challenge = lab.Presenter.Current;
                if (pad) _pad.Tap(PadButton.LeftTrigger);
                else _keys.Tap(KeyCode.PageDown);
                yield return Real(0.3f);
                if (challenge is Brew) while (((Brew)challenge).IsShowing) yield return null;
                if (challenge is SkullCups) while (!((SkullCups)challenge).IsPicking) yield return null;
                if (challenge is WeakSpotAttack)
                {
                    if (pad) _pad.Flick(new Vector2(0.6f, 0.5f), 0.12f);
                    else _keys.Tap(KeyCode.RightArrow, 0.1f);
                }

                yield return Real(0.25f);
                lab.Presenter.Paused = true;
                yield return null;
                yield return Picture(lab, Path.Combine(folder, pick.ToLowerInvariant() + "-" + how + "-" + Loc.Language + ".png"), height);
                lab.Presenter.Paused = false;
                until = Time.realtimeSinceStartup + 25f;
                while (lab.Busy && Time.realtimeSinceStartup < until) yield return null;
                yield return Real(0.3f);
            }
        }

        private static IEnumerator Picture(ChallengeLab lab, string path, int height)
        {
            var camera = Camera.main;
            var target = new RenderTexture(780, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var flat = new RenderTexture(780, height, 0, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            lab.Presenter.Stage.UseCamera(camera);
            for (int i = 0; i < 3; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            Graphics.Blit(target, flat);
            var before = RenderTexture.active;
            RenderTexture.active = flat;
            var picture = new Texture2D(780, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 780, height), 0, 0);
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
