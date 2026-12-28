using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The fight camera at 1080x1920: the hero seen from behind in the bottom
    /// of the frame, the enemy clear of the hero above and beside them. A
    /// small enemy (Bone Hound), a person-sized one (Skeletons) and Galio
    /// spar in the Training Yard; once the challenge's framing has settled,
    /// the enemy's head and body rects on screen must not touch the hero's
    /// (for a boss, its head and chest core), and the hero's feet stand above
    /// the HUD's bottom band.
    /// </summary>
    public sealed class FightFramingTests
    {
        private const int Width = 1080;
        private const int Height = 1920;

        /// <summary>Top of the HUD's bottom band (heir name, HP, potions) in pixels from the bottom at 1080x1920.</summary>
        private const float HudBandTop = 250f;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator At_the_fight_pose_the_enemy_stands_clear_of_the_hero()
        {
            var problems = new StringBuilder();
            var report = new StringBuilder();
            yield return Spar("Bone Hound", () => new StandardEnemy(DenRoster.Find("bone-hound"), 1, 0, new SeededRandom(1)), problems, report);
            yield return Spar("Skeletons", () => new StandardEnemy(DenRoster.Find("skeletons"), 1, 0, new SeededRandom(1)), problems, report);
            yield return Spar("Galio", () => Boss.Create(EnemyKind.Galio, 3, 0, 0), problems, report);
            Debug.Log("Fight framing at 1080x1920 (pixels from the bottom left):\n" + report);
            Assert.That(problems.Length, Is.EqualTo(0), problems.ToString() + "\n" + report);
        }

        /// <summary>The very first card says "the enemy's blow": its light must fall on the enemy, not on the hero's helmet.</summary>
        [UnityTest]
        public IEnumerator The_first_lesson_shows_the_enemy_beside_the_hero()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(_ => { });
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            yield return UiHarness.Resolution(Width, Height);
            var c = UiHarness.Context;
            c.Hall.PressDescend();
            var director = GameDirector.Current;
            while (Time.realtimeSinceStartup < until && !LessonCard.AnyShowing) yield return null;
            Assert.That(director.Presenter.LessonCard, Is.Not.Null, "no lesson came");
            yield return UiHarness.Capture("first-lesson");
            var camera = c.Camera.Camera;
            var rig = director.Presenter.Enemy.Rig;
            var hero = ScreenRect(camera, c.Hero.Mover.GetComponentsInChildren<Renderer>(), null);
            var head = ScreenRect(camera, rig.head.GetComponentsInChildren<Renderer>(), null);
            Assert.That(head.width, Is.GreaterThan(0f));
            Assert.That(head.Overlaps(hero), Is.False, $"the enemy's head {Show(head)} is behind the hero {Show(hero)}");
        }

        private static IEnumerator Spar(string name, System.Func<Enemy> partner, StringBuilder problems, StringBuilder report)
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);

            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            Assert.That(director, Is.Not.Null, name + ": the game did not start");
            var genes = c.Progression.Bloodline.Current.Genes;
            Assert.That(genes.Contains(GeneId.Giant) || genes.Contains(GeneId.Tiny), Is.False, name + ": the founder should be of ordinary height");
            yield return UiHarness.Resolution(Width, Height);
            director.Challenges.Stage.UseCamera(UiHarness.UiCamera);

            director.NextSparringEnemy = partner();
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            while (Time.realtimeSinceStartup < until && !(director.Challenges.IsPlaying && director.Challenges.Current.Elapsed > 0.6)) yield return null;
            Assert.That(director.Challenges.IsPlaying, Is.True, name + ": no challenge started in the Training Yard");

            var camera = c.Camera.Camera;
            var enemy = director.Presenter.Enemy;
            var rig = enemy.Rig;
            var hero = ScreenRect(camera, c.Hero.Mover.GetComponentsInChildren<Renderer>(), null);
            report.AppendLine($"{name}: camera fighting {c.Camera.Fighting:0.00}, fov {camera.fieldOfView:0.0}");
            var head = rig.head != null ? ScreenRect(camera, rig.head.GetComponentsInChildren<Renderer>(), null) : Rect.zero;
            // The body is the torso: the head, the arms (Galio's fists hang beside the hero) and the legs are left out.
            var limbs = new[] { rig.head, rig.weaponArm, rig.offArm, rig.leftLeg, rig.rightLeg };
            var body = ScreenRect(camera, (rig.body != null ? rig.body : rig.transform).GetComponentsInChildren<Renderer>(), limbs);
            report.AppendLine($"{name}: hero {Show(hero)}, head {Show(head)}, body {Show(body)}, tall heir {CombatPresenter.TallHero(c.Hero)}");

            if (head.width > 0f && head.Overlaps(hero)) problems.AppendLine($"{name}: the head {Show(head)} overlaps the hero {Show(hero)}");
            if (!enemy.Enemy.IsBoss)
            {
                if (body.Overlaps(hero)) problems.AppendLine($"{name}: the body {Show(body)} overlaps the hero {Show(hero)}");
            }
            else
            {
                // A boss that fills the arch (Galio's gatehouse shell runs from about a metre off the floor and is
                // three and a half metres wide) always has its lower shell behind the hero; its chest core must show.
                var coreAt = rig.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Core");
                var corePoint = coreAt != null ? camera.WorldToScreenPoint(coreAt.position) : Vector3.zero;
                var core = coreAt != null ? new Rect(corePoint.x - 30f, corePoint.y - 30f, 60f, 60f) : Rect.zero;
                report.AppendLine($"{name}: core {Show(core)}");
                if (core.width <= 0f) problems.AppendLine($"{name}: no chest core to check");
                else if (core.Overlaps(hero)) problems.AppendLine($"{name}: the core {Show(core)} overlaps the hero {Show(hero)}");
            }
            if (hero.yMin < HudBandTop) problems.AppendLine($"{name}: the hero's feet ({hero.yMin:0}) are under the HUD band ({HudBandTop:0})");
            var screen = new Rect(0f, 0f, Width, Height);
            if (head.width > 0f && !Inside(head, screen)) problems.AppendLine($"{name}: the head {Show(head)} leaves the screen");
        }

        /// <summary>The screen box of the solid renderers (flat shadows, particles and trails left out), skipping any under one of <paramref name="except"/>.</summary>
        private static Rect ScreenRect(Camera camera, IEnumerable<Renderer> renderers, Transform[] except)
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            bool any = false;
            foreach (var r in renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (except != null && except.Any(t => t != null && r.transform.IsChildOf(t))) continue;
                if (r.bounds.size.y < 0.03f) continue;
                // The renderer's own box, turned with it: a world-aligned box swells when the figure turns to face its foe.
                var b = r.localBounds;
                var toWorld = r.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = toWorld.MultiplyPoint3x4(new Vector3(
                        (i & 1) == 0 ? b.min.x : b.max.x,
                        (i & 2) == 0 ? b.min.y : b.max.y,
                        (i & 4) == 0 ? b.min.z : b.max.z));
                    var p = camera.WorldToScreenPoint(corner);
                    if (p.z <= 0f) continue;
                    any = true;
                    xMin = Mathf.Min(xMin, p.x);
                    yMin = Mathf.Min(yMin, p.y);
                    xMax = Mathf.Max(xMax, p.x);
                    yMax = Mathf.Max(yMax, p.y);
                }
            }

            return any ? Rect.MinMaxRect(xMin, yMin, xMax, yMax) : Rect.zero;
        }

        private static bool Inside(Rect inner, Rect outer) =>
            inner.xMin >= outer.xMin && inner.yMin >= outer.yMin && inner.xMax <= outer.xMax && inner.yMax <= outer.yMax;

        private static string Show(Rect r) => $"x {r.xMin:0}-{r.xMax:0} y {r.yMin:0}-{r.yMax:0}";
    }
}
