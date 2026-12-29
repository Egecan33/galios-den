using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Runs the real scene at a chosen resolution: the canvas moves to a
    /// camera that draws into a render texture of that size (with the world
    /// camera under it), so layout is checked, and screenshots are taken, at
    /// exactly 1080x1920 or a tall phone whatever the editor window is.
    /// </summary>
    internal static class UiHarness
    {
        public static RenderTexture Target { get; private set; }
        public static Camera UiCamera { get; private set; }
        public static Camera WorldCamera { get; private set; }

        public static GameContext Context => GameBootstrap.Current;

        /// <summary>When true the next Load keeps the family's lessons unread, so the first-meeting cards show.</summary>
        public static bool Lessons;

        /// <summary>When set, the next Load's family reads the game in this language (the layout tests per language).</summary>
        public static string Language;

        public static IEnumerator Load(System.Action<Progression> prepare, ulong seed = 7)
        {
            LaunchOptions.Override = LaunchOptions.Create(null, speed: 1f, seed: seed);
            // Lesson cards stop the game for a tap; harness families have read them all unless a test asks otherwise.
            GameBootstrap.PrepareFamily = family =>
            {
                if (!Lessons) foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
                if (Language != null) family.Language = Language;
                prepare?.Invoke(family);
            };
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            yield return null;
        }

        /// <summary>
        /// Takes away a game an earlier test left open: its director and the fight it was in. The scene stays, and in it
        /// the challenge would otherwise play on under the autopilot and hand its verdicts to a director that is gone.
        /// </summary>
        public static void CloseGame()
        {
            foreach (var presenter in Object.FindObjectsByType<GaliosDen.Game.Challenges.ChallengePresenter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(presenter.gameObject);
            var director = GaliosDen.Game.Flow.GameDirector.Current;
            if (director != null) Object.DestroyImmediate(director.gameObject);
        }

        public static void Teardown()
        {
            LaunchOptions.Override = null;
            GameBootstrap.PrepareFamily = null;
            // A lesson card left open keeps the clock stopped, and the next class would wait on it for ever.
            if (Context != null && Context.Time != null) Context.Time.enabled = false;
            Time.timeScale = 1f;
            Lessons = false;
            Language = null;
            if (WorldCamera != null) WorldCamera.targetTexture = null;
            if (UiCamera != null) UiCamera.targetTexture = null;
            if (Target != null)
            {
                Target.Release();
                Object.Destroy(Target);
            }

            Target = null;
        }

        /// <summary>Draws the UI (and the world) into a <paramref name="width"/>x<paramref name="height"/> texture.</summary>
        public static IEnumerator Resolution(int width, int height)
        {
            // GALIOS_WINDOW=1440x900 draws any gallery in that window instead of its own phone.
            var window = System.Environment.GetEnvironmentVariable("GALIOS_WINDOW");
            if (!string.IsNullOrEmpty(window))
            {
                var parts = window.Split('x');
                width = int.Parse(parts[0]);
                height = int.Parse(parts[1]);
            }

            var canvas = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).First(c => c.isRootCanvas && c.name == "Canvas");
            if (Target != null)
            {
                if (WorldCamera != null) WorldCamera.targetTexture = null;
                if (UiCamera != null) UiCamera.targetTexture = null;
                Target.Release();
                Object.Destroy(Target);
            }

            Target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Target.Create();

            if (UiCamera == null)
            {
                var go = new GameObject("UiCamera");
                go.transform.position = new Vector3(0, -2000, 0);
                UiCamera = go.AddComponent<Camera>();
                UiCamera.clearFlags = CameraClearFlags.Depth;
                UiCamera.orthographic = true;
                UiCamera.depth = 50;
                UiCamera.nearClipPlane = 0.1f;
                UiCamera.farClipPlane = 20f;
            }

            UiCamera.targetTexture = Target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = UiCamera;
            canvas.planeDistance = 5f;

            WorldCamera = Context.Camera.Camera;
            WorldCamera.targetTexture = Target;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        public static IEnumerator Capture(string name)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            WorldCamera.Render();
            UiCamera.Render();

            // The heir's senses are drawn over the finished screen at the end of a real frame; a capture gets the same pass here.
            GaliosDen.Game.Challenges.SenseScreenPass.Stamp(Target);
            var previous = RenderTexture.active;
            RenderTexture.active = Target;
            var texture = new Texture2D(Target.width, Target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Target.width, Target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery"));
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, name + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        /// <summary>
        /// A good-to-know lesson at its moment (unity/DESIGN.md, "Pacing the lessons"): no card, but its tip chip, or,
        /// when the moment is a fight, a place in the tip queue. Then the tip is tapped and <paramref name="read"/> gets
        /// the card it opened, for the checks a card used to get at that moment.
        /// </summary>
        public static IEnumerator ReadTip(Lesson lesson, System.Action<GaliosDen.Game.UI.LessonCard> read, float seconds = 15f)
        {
            Assert.That(LessonNeeds.Of(lesson), Is.EqualTo(LessonNeed.GoodToKnow), lesson.Id + " is needed now: it should show a card");
            var chip = GaliosDen.Game.Flow.GameDirector.Current.Tips;
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && chip.Current != lesson)
            {
                var pacer = GaliosDen.Game.UI.LessonCard.Pacer;
                if (pacer != null && pacer.Queued.Contains(lesson) && GaliosDen.Game.UI.LessonCard.MomentNow == LessonMoment.Fight)
                {
                    // Its moment came in a fight: it waits for a calm one. The test reads it now.
                    chip.Offer(lesson, null);
                    break;
                }

                yield return null;
            }

            Assert.That(chip.Current, Is.SameAs(lesson), lesson.Title + " showed no tip at its moment");
            chip.Open();
            yield return null;
            yield return null;
            read(chip.Card);
        }

        public static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        // ---------- Layout ----------

        public static GameObject Find(string path)
        {
            var parts = path.Split('/');
            string rest = string.Join("/", parts.Skip(1));
            var match = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)
                .Where(t => t.name == parts[0])
                .Select(t => rest.Length == 0 ? t : t.Find(rest))
                .FirstOrDefault(t => t != null);
            Assert.That(match, Is.Not.Null, $"Nothing at {path}");
            return match.gameObject;
        }

        public static Rect LocalRect(RectTransform space, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var min = space.InverseTransformPoint(corners[0]);
            var max = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x + 0.5f, min.y + 0.5f, max.x - 0.5f, max.y - 0.5f);
        }

        /// <summary>Pairs of the named rects that overlap, and names that leave the screen.</summary>
        public static List<string> Problems(string root, IReadOnlyList<string> names)
        {
            var space = Find(root).GetComponent<RectTransform>();
            var screen = space.rect;
            var rects = names.ToDictionary(n => n, n => LocalRect(space, Find(root + "/" + n).GetComponent<RectTransform>()));
            var problems = new List<string>();
            for (int i = 0; i < names.Count; i++)
            {
                var a = rects[names[i]];
                if (a.xMin < screen.xMin - 1 || a.xMax > screen.xMax + 1 || a.yMin < screen.yMin - 1 || a.yMax > screen.yMax + 1)
                {
                    problems.Add($"{names[i]} leaves the screen ({a} in {screen})");
                }

                for (int j = i + 1; j < names.Count; j++)
                {
                    if (a.Overlaps(rects[names[j]])) problems.Add($"{names[i]} x {names[j]}");
                }
            }

            return problems;
        }

        /// <summary>
        /// The text-fit rule of the overflow pass, for every visible text under <paramref name="root"/>:
        /// no text runs past its own box unless it is set to end in an ellipsis (or is a NoWrap line that
        /// knows it overflows on purpose, like a label wider than its icon), and no text is shrunk under
        /// <paramref name="minPx"/> pixels on a screen 1080 wide (about 9 CSS px on a 390-wide phone at 26).
        /// Text inside a mask is judged only where the mask shows it.
        /// </summary>
        public static List<string> TextProblems(Transform root, float minPx = 26f)
        {
            var problems = new List<string>();
            if (root == null) return problems;
            var canvas = root.GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null) return problems;
            var canvasRect = (RectTransform)canvas.transform;
            foreach (var text in root.GetComponentsInChildren<TMPro.TMP_Text>(false))
            {
                if (!text.isActiveAndEnabled || string.IsNullOrWhiteSpace(text.text) || text.color.a < 0.05f) continue;
                var group = text.GetComponentInParent<CanvasGroup>();
                if (group != null && group.alpha < 0.05f) continue;
                text.ForceMeshUpdate();
                if (text.textInfo.characterCount == 0) continue;
                string name = PathOf(text.transform, root) + " \"" + Short(text.GetParsedText()) + "\"";
                var box = text.rectTransform.rect;
                var bounds = text.textBounds;
                // Ellipsis shows the cut on purpose. Truncate cuts with no mark (TMP also falls back to it when a
                // font has no ellipsis glyph, as Cinzel has not). Overflow draws past its box: judged by its ink.
                var mode = text.overflowMode;
                if (mode == TMPro.TextOverflowModes.Truncate)
                {
                    if (text.isTextOverflowing) problems.Add(name + " is cut: it does not fit its box and has no ellipsis");
                }
                else if (mode == TMPro.TextOverflowModes.Overflow)
                {
                    // A box much shorter than a line is an anchor (a list row places its text by it), not a frame.
                    float slack = Mathf.Max(4f, text.fontSize * 0.3f);
                    bool anchor = box.height < text.fontSize * 0.5f;
                    if (!anchor && bounds.size.y > box.height + slack) problems.Add($"{name} is {bounds.size.y:0} tall in a {box.height:0} box");
                    else if (bounds.size.x > box.width + 6f) problems.Add($"{name} is {bounds.size.x:0} wide in a {box.width:0} box");
                }

                float px = text.fontSize * text.rectTransform.lossyScale.y / canvas.transform.lossyScale.y * 1080f / canvasRect.rect.width;
                if (px < minPx) problems.Add($"{name} is squeezed to {px:0.#} px at 1080 wide");
            }

            return problems;
        }

        private static string PathOf(Transform t, Transform root)
        {
            var parts = new List<string>();
            for (var at = t; at != null && at != root; at = at.parent) parts.Insert(0, at.name);
            return string.Join("/", parts);
        }

        private static string Short(string text)
        {
            text = (text ?? string.Empty).Replace('\n', ' ');
            return text.Length > 40 ? text.Substring(0, 40) + "..." : text;
        }

        // ---------- A family with a past ----------

        private static readonly string[] Killers = { "The Hexmother", "a Bone Archer", "Galio", "a Gloom Bat", "the Colossus", "the Shade Knight", "a Cave Troll" };

        /// <summary>
        /// Plays out <paramref name="generations"/> runs on the family: falls
        /// and escapes on deeper and deeper floors, a few bosses (so there are
        /// heirlooms and curses), children chosen each time. With
        /// <paramref name="endFallen"/> the last heir falls and children wait.
        /// </summary>
        public static void SeedHistory(Progression family, int generations, bool endFallen, ulong seed = 11)
        {
            var random = new SeededRandom(seed);
            var enemies = EnemyCatalog.All().Take(9).Select(e => e.Id).ToList();
            for (int g = 0; g < generations; g++)
            {
                bool escaped = g % 3 == 1;
                var report = new RunReport
                {
                    Mode = GameModeId.Bloodline,
                    Outcome = escaped ? RunOutcome.Escaped : RunOutcome.Fallen,
                    Floor = 2 + g * 2,
                    GoldCarried = escaped ? 900 + g * 300 : 140 + g * 90,
                    KillerName = escaped ? null : Killers[g % Killers.Length],
                };
                report.Stats.Kills = 4 + g * 3;
                foreach (var id in enemies.Take(3 + g)) report.Stats.EnemiesMet.Add(id);
                if (g == 2) report.Stats.BossesDefeated.Add(BossId.Galio);
                if (g == 4)
                {
                    report.Stats.BossesDefeated.Add(BossId.Hexmother);
                    report.Stats.BossesDefeated.Add(BossId.ShadeKnight);
                }

                family.Record(report);
                var offer = family.OfferChildren(random);
                family.ChooseHeir((g * 2 + 1) % offer.Count);
            }

            family.TryBuild(BuildingId.Forge);
            family.TryBuild(BuildingId.Infirmary);
            family.TryBuild(BuildingId.Forge);
            family.TryBuild(BuildingId.Nursery);
            family.TryBuild(BuildingId.Apothecary);
            if (family.Curses.Unlocked && CurseCatalog.All.Count > 1) family.SetCurse(CurseCatalog.All[1].Id, true);
            family.TutorialDone = true;

            if (endFallen)
            {
                var last = new RunReport
                {
                    Mode = GameModeId.Bloodline,
                    Outcome = RunOutcome.Fallen,
                    Floor = 9,
                    GoldCarried = 420,
                    KillerName = "The Hexmother",
                };
                last.Stats.Kills = 17;
                family.Record(last);
            }
        }
    }
}
