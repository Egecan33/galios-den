using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Challenges.Views;
using GaliosDen.Game.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Every glyph a Sigil (or the Rune Door) asks for, drawn in the real game over a fight with the HUD up, on a tall
    /// and a short phone in each language: each of its numbered marks, 1 to N, is shown once, at full size and
    /// alpha, on screen, clear of the other marks, the HUD's buttons, the verb pill and any banner, and a tap there
    /// reaches the challenge, not a control above it. (The owner saw a rune read 2-3-4: the Triangle ends on its first
    /// dot, and the fourth mark was drawn over the first.)
    /// </summary>
    public sealed class GlyphMarkTests
    {
        private static readonly Vector2Int[] Screens = { new Vector2Int(390, 844), new Vector2Int(390, 664) };

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Every_mark_of_every_glyph_is_numbered_on_screen_and_clear(
            [Values(Languages.English, Languages.Turkish, Languages.German, Languages.Spanish, Languages.Italian, Languages.Portuguese, Languages.French)] string language)
        {
            UiHarness.Language = language;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                if (family.NeedsHeir) family.SendDown(family.Candidates.First());
            });
            yield return UiHarness.Resolution(Screens[0].x, Screens[0].y);
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            director.Challenges.Stage.UseCamera(UiHarness.UiCamera);

            // The Training Yard: a fight on screen, HUD up, nothing at stake.
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 90f;
            while (Time.realtimeSinceStartup < until && !director.Challenges.IsPlaying) yield return null;
            Assert.That(director.Challenges.IsPlaying, Is.True, "the Training Yard never started a challenge");
            yield return new WaitForSecondsRealtime(1.2f); // the partner has walked in

            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "glyphs")));
            var problems = new List<string>();
            foreach (var glyph in Glyphs.All)
            {
                var sigil = SigilWith(glyph);
                director.Challenges.Begin(sigil, new ChallengeViewContext
                {
                    Hero = c.Hero,
                    Enemy = director.Presenter.Enemy,
                    Timing = TimingProfile.Default,
                    Sound = c.Sound,
                    Time = c.Time,
                    Camera = c.Camera,
                    Fx = c.Fx,
                    RuleLine = PatternCatalog.Info(PatternId.Sigil).HowTo,
                    FrameFight = true,
                });
                // Past the fade-in (and the last glyph's outro), with no finger down; then held still.
                director.Challenges.Paused = false;
                yield return new WaitForSecondsRealtime(0.6f);
                Assert.That(director.Challenges.Current, Is.SameAs(sigil), glyph.Name + ": the Sigil ended on its own");
                director.Challenges.Paused = true;

                foreach (var screen in Screens)
                {
                    yield return UiHarness.Resolution(screen.x, screen.y);
                    director.Challenges.Stage.UseCamera(UiHarness.UiCamera);
                    yield return null;
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    string label = $"{glyph.Name} ({language}, {screen.x}x{screen.y})";
                    var view = director.Challenges.CurrentView as SigilView;
                    Assert.That(view, Is.Not.Null, label + ": no Sigil view");
                    problems.AddRange(Check(view.Glyph, glyph, c, label));
                    yield return UiHarness.Capture($"glyphs/{glyph.Name}-{language}-{screen.x}x{screen.y}");
                }
            }

            director.Challenges.Stop();
            director.Challenges.Paused = false;

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        /// <summary>A Sigil showing <paramref name="glyph"/>: the seed and depth found where the pick lands on it.</summary>
        private static SigilAttack SigilWith(Glyph glyph)
        {
            for (int depth = 1; depth <= 12; depth++)
            {
                var context = new PatternContext(1.0, 1.0, TimingProfile.Default, depth);
                for (ulong seed = 1; seed < 400; seed++)
                {
                    var sigil = new SigilAttack(context, new SeededRandom(seed));
                    if (sigil.Glyph == glyph) return sigil;
                }
            }

            Assert.Fail("no Sigil picks " + glyph.Name);
            return null;
        }

        private static IEnumerable<string> Check(GlyphDrawer drawer, Glyph glyph, GameContext c, string label)
        {
            var camera = UiHarness.UiCamera;
            int n = glyph.Dots.Count;
            if (drawer.Count != n) yield return $"{label}: {drawer.Count} marks for {n} dots";

            // Each number from 1 to N on exactly one shown mark.
            var seen = new Dictionary<int, int>();
            var marks = new List<(int lead, Rect rect)>();
            for (int i = 0; i < drawer.Count; i++)
            {
                if (drawer.LeadOf(i) != i) continue;
                var dot = drawer.DotImage(i);
                var number = drawer.Number(i);
                if (!dot.gameObject.activeInHierarchy || !number.gameObject.activeInHierarchy)
                {
                    yield return $"{label}: mark {i + 1} is not shown";
                    continue;
                }

                foreach (var part in number.text.Split('·'))
                {
                    if (int.TryParse(part, out int k)) seen[k] = seen.TryGetValue(k, out int times) ? times + 1 : 1;
                    else yield return $"{label}: mark {i + 1} reads '{number.text}'";
                }

                if (Alpha(dot) < 0.5f || Alpha(number) < 0.5f) yield return $"{label}: mark {number.text} is faint ({Alpha(dot):F2})";
                var rect = ScreenRect(camera, dot.rectTransform);
                if (rect.width < 20f || rect.height < 20f) yield return $"{label}: mark {number.text} is {rect.width:F0} px wide";
                if (rect.xMin < 0 || rect.yMin < 0 || rect.xMax > camera.pixelWidth || rect.yMax > camera.pixelHeight)
                    yield return $"{label}: mark {number.text} leaves the screen ({rect})";
                marks.Add((i, rect));
            }

            for (int k = 1; k <= n; k++)
            {
                if (!seen.TryGetValue(k, out int times)) yield return $"{label}: no mark reads {k}";
                else if (times > 1) yield return $"{label}: {times} marks read {k}";
            }

            // Clear of each other and of what is drawn over the stage.
            for (int a = 0; a < marks.Count; a++)
            {
                for (int b = a + 1; b < marks.Count; b++)
                {
                    if (Shrunk(marks[a].rect).Overlaps(Shrunk(marks[b].rect))) yield return $"{label}: marks {marks[a].lead + 1} and {marks[b].lead + 1} overlap";
                }
            }

            var covers = Covers(c, camera);
            foreach (var mark in marks)
            {
                foreach (var cover in covers)
                {
                    if (cover.Value.Overlaps(mark.rect)) yield return $"{label}: mark {mark.lead + 1} is under {cover.Key}";
                }

                // A tap on the mark: nothing that takes taps sits above it.
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = mark.rect.center }, hits);
                foreach (var hit in hits)
                {
                    var control = hit.gameObject.GetComponentInParent<Selectable>();
                    if (control != null && control.isActiveAndEnabled && control.interactable)
                        yield return $"{label}: a tap on mark {mark.lead + 1} lands on {control.name}";
                    var carved = hit.gameObject.GetComponentInParent<UI.CarvedButton>();
                    if (carved != null && carved.isActiveAndEnabled) yield return $"{label}: a tap on mark {mark.lead + 1} lands on {carved.name}";
                }
            }
        }

        /// <summary>The HUD's shown buttons, the verb pill and any banner, in screen pixels.</summary>
        private static Dictionary<string, Rect> Covers(GameContext c, Camera camera)
        {
            var rects = new Dictionary<string, Rect>();
            foreach (var t in c.Hud.GetComponentsInChildren<RectTransform>(false))
            {
                if (t.name != "Ability" && t.name != "Trick" && t.name != "HealthPotion" && t.name != "RagePotion" && t.name != "Pause") continue;
                if (Alpha(t) <= 0.01f) continue;
                rects["the HUD's " + t.name] = ScreenRect(camera, t);
            }

            foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                if (t.name == "Banner" && Alpha(t) > 0.05f) rects["a banner"] = ScreenRect(camera, t);
                if (t.name == "Trim" && t.parent != null && t.parent.name == "Verb Pill" && Alpha(t) > 0.05f) rects["the verb pill"] = ScreenRect(camera, t);
            }

            return rects;
        }

        private static float Alpha(Component c)
        {
            float alpha = c is Graphic g ? g.color.a : 1f;
            foreach (var group in c.GetComponentsInParent<CanvasGroup>()) alpha *= group.alpha;
            return alpha;
        }

        private static Rect ScreenRect(Camera camera, RectTransform t)
        {
            var corners = new Vector3[4];
            t.GetWorldCorners(corners);
            var a = camera.WorldToScreenPoint(corners[0]);
            var b = camera.WorldToScreenPoint(corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private static Rect Shrunk(Rect r) => Rect.MinMaxRect(r.xMin + 2f, r.yMin + 2f, r.xMax - 2f, r.yMax - 2f);
    }
}
