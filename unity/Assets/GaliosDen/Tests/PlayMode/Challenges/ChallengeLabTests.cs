using System.Collections;
using System.IO;
using System.Text;
using GaliosDen.Core.Lineage;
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
    /// The Challenge Lab in the real scene: the world, the hero, an enemy and
    /// the event rooms around the views. The autopilot runs every entry once.
    /// </summary>
    public sealed class ChallengeLabTests
    {
        [TearDown]
        public void TearDown()
        {
            LaunchOptions.Override = null;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Lab_runs_every_challenge_in_the_real_scene()
        {
            LaunchOptions.Override = LaunchOptions.CreateLab("all", depth: 4, genes: "Colorblind,Seasick,EagleEye", autopilot: "perfect", speed: 3f, seed: 5);
            yield return SceneManager.LoadSceneAsync("Main");

            float until = Time.realtimeSinceStartup + 240f;
            while (Time.realtimeSinceStartup < until && (ChallengeLab.Current == null || ChallengeLab.Current.Presenter == null)) yield return null;

            // Text never lands on text: on every verdict, no judgement word on the
            // verb pill or its rule line, and no two words on screen on top of each other.
            var overlaps = new StringBuilder();
            var presenter = ChallengeLab.Current != null ? ChallengeLab.Current.Presenter : null;
            if (presenter != null)
            {
                var words = presenter.GetComponentInChildren<JudgementPopups>(true);
                var pill = presenter.GetComponentInChildren<VerbPill>(true);
                var rects = new Rect[8];
                presenter.Judged += verdict =>
                {
                    string name = presenter.Current != null ? presenter.Current.GetType().Name : "?";
                    int n = words.Active(rects);
                    bool pillUp = pill.TryGetBounds(out var pillRect);
                    for (int i = 0; i < n; i++)
                    {
                        if (pillUp && rects[i].Overlaps(pillRect)) overlaps.AppendLine(name + ": a judgement word covers the verb pill " + rects[i] + " / " + pillRect);
                        for (int j = i + 1; j < n; j++)
                        {
                            if (rects[i].Overlaps(rects[j])) overlaps.AppendLine(name + ": two judgement words overlap " + rects[i] + " / " + rects[j]);
                        }
                    }
                };
            }

            while (Time.realtimeSinceStartup < until && (ChallengeLab.Current == null || !ChallengeLab.Current.RanAll)) yield return null;

            var lab = ChallengeLab.Current;
            Assert.That(lab, Is.Not.Null, "The lab did not open.");
            Assert.That(lab.RanAll, Is.True, "The lab did not get through every challenge in time.");
            Assert.That(lab.Results.Count, Is.EqualTo(LabCatalog.All.Count));
            Assert.That(overlaps.Length, Is.EqualTo(0), overlaps.ToString());
            var problems = new StringBuilder();
            foreach (var r in lab.Results)
            {
                if (!r.Finished) problems.AppendLine(r.Name + ": not finished");
                if (r.Verdicts == 0) problems.AppendLine(r.Name + ": no verdict");
                if (r.Judged != r.Verdicts) problems.AppendLine(r.Name + ": " + r.Judged + " of " + r.Verdicts + " verdicts raised");
            }

            Assert.That(problems.Length, Is.EqualTo(0), problems.ToString());
        }
    }

    /// <summary>
    /// Renders a still of every challenge view over the real scene into
    /// unity/Gallery/challenges, at a phone's 720x1280. Explicit: run it by
    /// name (needs graphics, so not with -nographics).
    /// </summary>
    [Explicit("Writes PNGs; run by name.")]
    public sealed class ChallengeGallery
    {
        private const int Width = 720;
        private const int Height = 1280;

        private struct Shot
        {
            public string File;
            public string Pick;
            public float At;
            public GeneId[] Genes;

            public Shot(string file, string pick, float at, params GeneId[] genes)
            {
                File = file;
                Pick = pick;
                At = at;
                Genes = genes;
            }
        }

        private static readonly Shot[] Shots =
        {
            new Shot("ring-strike", "Strike", 0.62f),
            new Shot("ring-heavy", "Heavy", 0.6f),
            new Shot("ring-feint", "Feint", 0.3f, GeneId.Bookworm),
            new Shot("ring-shadow-pips", "Shadow", 0.62f, GeneId.PerfectPitch),
            new Shot("ring-twin", "Twin", 0.3f),
            new Shot("ring-twin-words", "Twin", 0.5f),
            new Shot("ring-twin-second", "Twin", 0.83f),
            new Shot("fight-camera", "Strike", 0.4f),
            new Shot("charge", "Charge", 0.62f),
            new Shot("sweep", "Sweep", 0.6f),
            new Shot("flurry", "Flurry", 0.5f),
            new Shot("grapple", "Grapple", 0.45f),
            new Shot("sigil", "Sigil", 0.3f),
            new Shot("chant", "Chant", 0.55f),
            new Shot("volley", "Volley", 0.5f),
            new Shot("bomb", "Bomb", 0.45f),
            new Shot("weak-spot", "WeakSpot", 0.12f),
            new Shot("slash-chain", "Chain", 0.45f),
            new Shot("stagger", "Stagger", 0.3f),
            new Shot("stagger-finisher", "StaggerFinisher", 0.8f),
            new Shot("room-lockpick", "Lockpick", 0.35f),
            new Shot("room-spike-run", "SpikeRun", 0.45f),
            new Shot("room-rune-door", "RuneDoor", 0.15f),
            new Shot("room-brew", "Brew", 0.55f),
            new Shot("room-rat-chase", "RatChase", 0.4f),
            new Shot("room-temper", "Temper", 0.55f),
            new Shot("room-skull-cups-show", "SkullCups", 0.03f),
            new Shot("room-skull-cups", "SkullCups", 0.13f),
            new Shot("room-skull-cups-reveal", "SkullCups", 0.27f),
            new Shot("room-dart-gallery", "DartHall", 0.42f),
            new Shot("room-dart-gallery-late", "DartHall", 0.9f),
            new Shot("room-chain-haul", "ChainHaul", 0.2f),
            new Shot("room-chain-haul-high", "ChainHaul", 0.45f),
            new Shot("perception-strike", "Strike", 0.62f, GeneId.Colorblind, GeneId.NightBlind, GeneId.EagleEye),
            new Shot("perception-chain", "Chain", 0.45f, GeneId.Seasick, GeneId.MirrorHanded, GeneId.PerfectPitch),
        };

        [TearDown]
        public void TearDown()
        {
            LaunchOptions.Override = null;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Render_challenge_gallery()
        {
            LaunchOptions.Override = LaunchOptions.CreateLab(null, depth: 4, autopilot: "perfect", seed: 9);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return Real(1f);
            var lab = ChallengeLab.Current;
            Assert.That(lab, Is.Not.Null);

            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Gallery", "challenges");
            Directory.CreateDirectory(folder);
            string only = System.Environment.GetEnvironmentVariable("GALLERY_ONLY");
            foreach (var shot in Shots)
            {
                if (!string.IsNullOrEmpty(only) && !only.Contains(shot.File)) continue;
                lab.Configure(shot.Pick, 4, shot.Genes, "perfect");
                lab.Play();
                float until = Time.realtimeSinceStartup + 15f;
                while (!lab.Presenter.IsPlaying && Time.realtimeSinceStartup < until) yield return null;
                var challenge = lab.Presenter.Current;
                Assert.That(challenge, Is.Not.Null, shot.Pick);
                double at = challenge.Duration * shot.At;
                while (lab.Presenter.IsPlaying && challenge.Elapsed < at && Time.realtimeSinceStartup < until) yield return null;
                lab.Presenter.Paused = true;
                yield return Capture(lab, Path.Combine(folder, shot.File + ".png"));
                lab.Presenter.Paused = false;
                until = Time.realtimeSinceStartup + 15f;
                while (lab.Busy && Time.realtimeSinceStartup < until) yield return null;
                yield return Real(1.2f); // the last words fade before the next shot
            }
        }

        private static IEnumerator Capture(ChallengeLab lab, string path)
        {
            var camera = Camera.main;
            var msaa = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var resolved = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32);
            camera.targetTexture = msaa;
            lab.Presenter.Stage.UseCamera(camera);
            // Let the scaler, the anchors and the views settle at the new size (the clock is paused).
            yield return null;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (System.Environment.GetEnvironmentVariable("GALLERY_DUMP") == "1") Dump(lab);
            camera.Render();
            Graphics.Blit(msaa, resolved);
            var previous = RenderTexture.active;
            RenderTexture.active = resolved;
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.Destroy(texture);
            camera.targetTexture = null;
            lab.Presenter.Stage.UseCamera(null);
            msaa.Release();
            resolved.Release();
            Object.Destroy(msaa);
            Object.Destroy(resolved);
            Debug.Log("Gallery: wrote " + path);
        }

        private static IEnumerator Real(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        private static void Dump(ChallengeLab lab)
        {
            var sb = new StringBuilder("Gallery dump:\n");
            foreach (var g in lab.Presenter.Stage.GetComponentsInChildren<UnityEngine.UI.Graphic>(false))
            {
                var rt = g.rectTransform;
                sb.Append(GetPath(rt)).Append(" pos=").Append(rt.anchoredPosition).Append(" world=").Append(rt.position)
                    .Append(" size=").Append(rt.rect.size).Append(" a=").Append(g.color.a.ToString("0.00"))
                    .Append(" cr=").Append(g.canvasRenderer.GetAlpha().ToString("0.00")).Append(" cull=").Append(g.canvasRenderer.cull)
                    .Append(" canvas=").Append(g.canvas != null ? g.canvas.name : "none").Append('\n');
            }

            Debug.Log(sb.ToString());
        }

        private static string GetPath(Transform t) => t.parent == null || t.GetComponent<Canvas>() != null && t.parent.GetComponent<Canvas>() == null ? t.name : GetPath(t.parent) + "/" + t.name;
    }
}
