using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The walk-in, for every enemy of the den: it must read from its first
    /// step, so the hero's back never covers it, and it must stand inside the
    /// screen once the two have met, on a 390 wide phone too.
    /// </summary>
    public sealed class WalkInFramingTests
    {
        /// <summary>No step of the walk shows less of the enemy than the fight itself does, give or take this share of its box.</summary>
        private const float Slack = 0.1f;

        /// <summary>The least of any enemy's head and body that shows once the two stand apart (measured before the change: 0.33, the courtier).</summary>
        private const float LeastSettled = 0.3f;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Every_enemy_reads_from_its_first_step_at_390x844() => WalkAll(780, 1688);

        [UnityTest, Timeout(600000)]
        public IEnumerator Every_enemy_reads_from_its_first_step_at_390x664() => WalkAll(780, 1328);

        [UnityTest, Timeout(600000)]
        public IEnumerator Every_enemy_reads_from_its_first_step_at_1080x1920() => WalkAll(1080, 1920);

        private static IEnumerator WalkAll(int width, int height)
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(width, height);
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            var heir = c.Progression.Bloodline.Current;
            Assert.That(CombatPresenter.TallHero(c.Hero), Is.False, "the founder should be of ordinary height");
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until && director.Presenter.Enemy == null) yield return null;
            director.Challenges.Paused = true;
            var profile = c.Progression.BuildProfile(heir, GameModeId.TrainingYard);
            var camera = c.Camera.Camera;
            var report = new StringBuilder();
            var problems = new StringBuilder();
            bool gallery = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("GALIOS_GALLERY"));
            foreach (var enemy in Everyone())
            {
                director.Presenter.Spar(enemy, heir, profile);
                var view = director.Presenter.Enemy;
                float least = 1f;
                float leastAt = 0f;
                float start = Time.time;
                bool shot = false;
                while (Time.time - start < 1.1f)
                {
                    yield return null;
                    float shown = Shown(camera, c.Hero, view);
                    // The very first frames belong to the last fight's camera and to the hero stepping aside.
                    if (Time.time - start > 0.25f && shown < least)
                    {
                        least = shown;
                        leastAt = Time.time - start;
                    }

                    if (gallery && !shot && Time.time - start > 0.3f && (enemy.Name.Contains("Rat") || enemy.Name.Contains("Bat")))
                    {
                        shot = true;
                        yield return UiHarness.Capture("feel-walk-" + enemy.Definition.Id + "-" + width + "x" + height);
                    }
                }

                yield return UiHarness.Wait(0.5f);
                var figure = Whole(camera, view);
                float right = width - figure.xMax;
                float settled = Shown(camera, c.Hero, view);
                report.AppendLine($"{enemy.Name,-24} shown {least:0.00} at {leastAt:0.00}s  settled {settled:0.00}  right {right:0}px  gap {view.Gap:0.00}");
                // An empty box would pass every comparison below: the enemy has to be on the screen first.
                if (settled < LeastSettled) problems.AppendLine($"{enemy.Name}: only {settled:P0} of it shows in the fight. Hero {c.Hero.Mover.position}, enemy {view.Mover.position}, camera {camera.transform.position} facing {camera.transform.forward}");
                if (least < settled - Slack) problems.AppendLine($"{enemy.Name}: only {least:P0} of it shows {leastAt:0.00} s into the walk, {settled:P0} in the fight");
                if (right < 0f) problems.AppendLine($"{enemy.Name}: {-right:0} pixels of it are cut off at the right edge");
                if (gallery && right < 10f) yield return UiHarness.Capture("feel-wide-" + enemy.Definition.Id + "-" + width + "x" + height);
            }

            Debug.Log($"Walk-in at {width}x{height}:\n{report}");
            Assert.That(problems.Length, Is.EqualTo(0), problems + "\n" + report);
        }

        /// <summary>
        /// The mutant says hello with a third arm. Measured at the wrong moment of the wave the arm was in, the room
        /// came out too large, and its hand later waved at the very edge of a narrow phone.
        /// </summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator A_waving_enemy_gets_room_for_the_whole_wave()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(780, 1688);
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            var heir = c.Progression.Bloodline.Current;
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until && director.Presenter.Enemy == null) yield return null;
            director.Challenges.Paused = true;
            director.Presenter.Spar(new StandardEnemy(DenRoster.Find("mutant"), 1, 0, new SeededRandom(1)), heir, c.Progression.BuildProfile(heir, GameModeId.TrainingYard));
            var view = director.Presenter.Enemy;
            yield return UiHarness.Wait(1.6f);
            var arm = view.Rig.GetComponentsInChildren<Transform>().First(t => t.name == "Wave");
            float seenLeast = float.MaxValue, seenMost = float.MinValue, least = float.MaxValue, most = float.MinValue;
            float start = Time.time;
            while (Time.time - start < 2f)
            {
                yield return null;
                var before = arm.localRotation;
                float now = arm.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.x) - view.Mover.position.x;
                float reach = view.ReachRight(0f, out _);
                Assert.That(Quaternion.Angle(before, arm.localRotation), Is.LessThan(0.5f), "measuring must leave the wave where it was");
                seenLeast = Mathf.Min(seenLeast, now);
                seenMost = Mathf.Max(seenMost, now);
                least = Mathf.Min(least, reach);
                most = Mathf.Max(most, reach);
            }

            Debug.Log($"The mutant's hand goes {seenLeast:0.00} to {seenMost:0.00} m to the right, its measured reach {least:0.00} to {most:0.00} m");
            Assert.That(seenMost - seenLeast, Is.GreaterThan(0.08f), "the hand should be waving");
            Assert.That(most - least, Is.LessThan(0.05f), "the measured reach must not follow the wave");
        }

        /// <summary>Three leaves turn round the tome. Measured where they happened to be, its room on a narrow phone came out 50 pixels different from one fight to the next.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator An_enemy_with_things_turning_round_it_always_gets_the_same_room()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(780, 1688);
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            var heir = c.Progression.Bloodline.Current;
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until && director.Presenter.Enemy == null) yield return null;
            director.Challenges.Paused = true;
            director.Presenter.Spar(new StandardEnemy(DenRoster.Find("living_tome"), 1, 0, new SeededRandom(1)), heir, c.Progression.BuildProfile(heir, GameModeId.TrainingYard));
            var view = director.Presenter.Enemy;
            yield return UiHarness.Wait(1.6f);
            var leaves = view.Rig.GetComponentsInChildren<Transform>().First(t => t.name == "Leaves");
            float least = float.MaxValue, most = float.MinValue, turned = 0f;
            var last = leaves.localRotation;
            float start = Time.time;
            while (Time.time - start < 3.2f)
            {
                yield return null;
                turned += Quaternion.Angle(last, leaves.localRotation);
                last = leaves.localRotation;
                float reach = view.ReachRight(0f, out _);
                Assert.That(Quaternion.Angle(last, leaves.localRotation), Is.LessThan(0.5f), "measuring must leave the leaves where they were");
                least = Mathf.Min(least, reach);
                most = Mathf.Max(most, reach);
            }

            Debug.Log($"The tome's leaves turned {turned:0} degrees, its measured reach {least:0.00} to {most:0.00} m");
            Assert.That(turned, Is.GreaterThan(100f), "the leaves should be turning");
            Assert.That(most - least, Is.LessThan(0.05f), "the measured reach must not follow the leaves");
        }

        private static IEnumerable<Enemy> Everyone()
        {
            var ids = EnemyCatalog.All().Concat(DenRoster.NewEnemies).Where(d => d.Kind <= EnemyKind.Monk).Select(d => d.Id).Distinct();
            foreach (var id in ids) yield return new StandardEnemy(DenRoster.Find(id), 1, 0, new SeededRandom(1));
        }

        /// <summary>
        /// The share of the enemy's head and body that no part of the hero's box covers, at the worst end of whatever
        /// it flaps or waves. Read at the moment itself, the Living Tome's page wings made the same stand show 69 % in
        /// one run and 86 % in the next, and the walk's worst moment was held against the fight's luckiest.
        /// </summary>
        private static float Shown(Camera camera, HeroView hero, EnemyView enemy)
        {
            var life = enemy.Rig.GetComponentInChildren<EnemyLife>();
            if (life == null) return ShownNow(camera, hero, enemy);
            life.Reach(-1f);
            float one = ShownNow(camera, hero, enemy);
            life.Reach(1f);
            float other = ShownNow(camera, hero, enemy);
            life.Reach(null);
            return Mathf.Min(one, other);
        }

        private static float ShownNow(Camera camera, HeroView hero, EnemyView enemy)
        {
            var rig = enemy.Rig;
            var body = Box(camera, (rig.body != null ? rig.body : rig.transform).GetComponentsInChildren<Renderer>());
            if (body.width <= 0f) return 0f;
            var front = Box(camera, hero.Mover.GetComponentsInChildren<Renderer>());
            float w = Mathf.Min(body.xMax, front.xMax) - Mathf.Max(body.xMin, front.xMin);
            float h = Mathf.Min(body.yMax, front.yMax) - Mathf.Max(body.yMin, front.yMin);
            return w <= 0f || h <= 0f ? 1f : 1f - w * h / (body.width * body.height);
        }

        /// <summary>
        /// The figure's own outline on the screen, by its vertices: the corners of a turned part's box stick out past
        /// the part, and called a spider that stands well inside the picture 124 pixels outside it.
        /// </summary>
        private static Rect Whole(Camera camera, EnemyView enemy)
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            foreach (var filter in enemy.Rig.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<Renderer>();
                if (renderer == null || !renderer.enabled || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                if (renderer.bounds.size.y < 0.03f || filter.name.Contains("Halo") || filter.name.Contains("Glow")) continue;
                filter.sharedMesh.GetVertices(Vertices);
                var place = filter.transform.localToWorldMatrix;
                foreach (var v in Vertices)
                {
                    var p = camera.WorldToScreenPoint(place.MultiplyPoint3x4(v));
                    if (p.z <= 0f) continue;
                    xMin = Mathf.Min(xMin, p.x);
                    xMax = Mathf.Max(xMax, p.x);
                    yMin = Mathf.Min(yMin, p.y);
                    yMax = Mathf.Max(yMax, p.y);
                }
            }

            return xMax < xMin ? Rect.zero : Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static readonly List<Vector3> Vertices = new List<Vector3>();

        private static Rect Box(Camera camera, IEnumerable<Renderer> renderers)
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            foreach (var r in renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.bounds.size.y < 0.03f) continue;
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = camera.WorldToScreenPoint(corner);
                    if (p.z <= 0f) continue;
                    xMin = Mathf.Min(xMin, p.x);
                    xMax = Mathf.Max(xMax, p.x);
                    yMin = Mathf.Min(yMin, p.y);
                    yMax = Mathf.Max(yMax, p.y);
                }
            }

            return xMax < xMin ? Rect.zero : Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
