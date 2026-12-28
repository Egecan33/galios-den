using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using GaliosDen.Game.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The Hall's menu camera after the key art, on a 1080x1920 and a
    /// 1080x2340 phone: the heir stands small at lower right, wholly between
    /// the header and the Hall's bottom panel. Each shape is also written to
    /// unity/Gallery/integration/ (gitignored) for a look.
    /// </summary>
    public sealed class HallFramingTests
    {
        private const int Width = 1080;

        /// <summary>The header (title, gold, generation) in pixels from the top.</summary>
        private const float HeaderBottom = 300f;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
        }

        [UnityTest]
        public IEnumerator In_the_hall_the_heir_stands_small_at_lower_right_above_the_panel()
        {
            var problems = new StringBuilder();
            var report = new StringBuilder();
            yield return UiHarness.Load(family => family.TutorialDone = true);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var director = GameDirector.Current;
            Assert.That(director, Is.Not.Null, "the game did not start");
            var c = UiHarness.Context;

            foreach (int height in new[] { 1920, 2340 })
            {
                yield return UiHarness.Resolution(Width, height);
                c.Camera.SnapTo(director.MenuPose());
                yield return UiHarness.Wait(0.3f);
                var camera = c.Camera.Camera;
                var hero = HeroRect(camera, c.Hero.Mover);
                float panelTop = PanelTop();
                report.AppendLine($"{Width}x{height}: hero x {hero.xMin:0}-{hero.xMax:0} y {hero.yMin:0}-{hero.yMax:0} (from the bottom), panel top {panelTop:0}, fov {camera.fieldOfView:0.0}");
                if (hero.yMin < panelTop) problems.AppendLine($"{height}: the heir's feet ({hero.yMin:0}) are under the bottom panel ({panelTop:0})");
                if (hero.yMax > height - HeaderBottom) problems.AppendLine($"{height}: the heir ({hero.yMax:0}) reaches into the header");
                if (hero.center.x < Width * 0.58f) problems.AppendLine($"{height}: the heir ({hero.center.x:0}) is not on the right");
                if (hero.xMax > Width) problems.AppendLine($"{height}: the heir leaves the screen ({hero.xMax:0})");
                if (hero.height > 480f) problems.AppendLine($"{height}: the heir is not small ({hero.height:0} px tall)");

                if (System.Environment.GetEnvironmentVariable("GALIOS_GALLERY") == "1")
                {
                    Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "integration")));
                    yield return UiHarness.Capture(Path.Combine("integration", "hall-menu-" + height));
                }
            }

            Debug.Log("Hall framing:\n" + report);
            Assert.That(problems.Length, Is.EqualTo(0), problems.ToString() + "\n" + report);
        }

        [UnityTest]
        public IEnumerator In_a_wide_window_the_heir_and_the_den_stand_beside_the_cards()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            var c = UiHarness.Context;
            var problems = new StringBuilder();
            foreach (var shape in new[] { new Vector2Int(1024, 768), new Vector2Int(1440, 900), new Vector2Int(2560, 1080), new Vector2Int(3840, 1080) })
            {
                // The window changes under the open Hall: the camera finds its new place by itself.
                yield return UiHarness.Resolution(shape.x, shape.y);
                yield return UiHarness.Wait(0.3f);
                var camera = c.Camera.Camera;
                float cards = UI.SafeArea.Aside(new Rect(0, 0, shape.x, shape.y), shape).xMin;
                float bar = shape.y * UI.HallScreen.TabBarHeight / 1920f;
                var hero = HeroRect(camera, c.Hero.Mover);
                string where = $"{shape.x}x{shape.y}";
                if (hero.xMax > cards) problems.AppendLine($"{where}: the heir ({hero.xMax:0}) stands behind the cards ({cards:0})");
                if (hero.yMin < bar) problems.AppendLine($"{where}: the heir's feet ({hero.yMin:0}) are under the tabs ({bar:0})");
                if (hero.height < shape.y * 0.18f) problems.AppendLine($"{where}: the heir is small ({hero.height:0} px)");
                foreach (var corner in new[] { new Vector3(-4.3f, 0f, 8.8f), new Vector3(1.4f, 4.2f, 8.8f) })
                {
                    var p = camera.WorldToScreenPoint(c.Dungeon.Hall.transform.TransformPoint(corner));
                    if (p.x < 0f || p.x > cards || p.y < bar || p.y > shape.y) problems.AppendLine($"{where}: the den's corner {corner} is at {p}, the open ground ends at {cards:0}");
                }
            }

            Assert.That(problems.Length, Is.EqualTo(0), problems.ToString());
        }

        /// <summary>Top of the Hall's bottom panel (the mode strip over the heir card), in pixels from the bottom.</summary>
        private static float PanelTop()
        {
            var strip = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).First(r => r.name == "Modes" && r.gameObject.activeInHierarchy);
            var corners = new Vector3[4];
            strip.GetWorldCorners(corners);
            return corners.Max(p => RectTransformUtility.WorldToScreenPoint(UiHarness.UiCamera, p).y);
        }

        private static Rect HeroRect(Camera camera, Transform hero)
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            foreach (var r in hero.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                var b = r.bounds;
                if (b.size.y < 0.03f) continue;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var p = camera.WorldToScreenPoint(corner);
                    xMin = Mathf.Min(xMin, p.x);
                    yMin = Mathf.Min(yMin, p.y);
                    xMax = Mathf.Max(xMax, p.x);
                    yMax = Mathf.Max(yMax, p.y);
                }
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
