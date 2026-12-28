using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using GaliosDen.Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The world fills the window and the interface keeps its portrait column
    /// (DESIGN.md, "Any window"): the two agree at every shape, a button is
    /// pressed where it is seen, and a window may change shape at any moment.
    /// </summary>
    public sealed class WideWindowTests
    {
        private static readonly Vector2Int[] Shapes =
        {
            new Vector2Int(1440, 900), new Vector2Int(1024, 768), new Vector2Int(2560, 1080), new Vector2Int(3840, 1080),
        };

        [TearDown]
        public void TearDown()
        {
            SidewaysCard.Probe = null;
            UiHarness.Lessons = false;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static IEnumerator Hall()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
        }

        private static IEnumerator Shape(int width, int height)
        {
            yield return UiHarness.Resolution(width, height);
            GameDirector.Current.Challenges.Stage.UseCamera(UiHarness.UiCamera);
            yield return UiHarness.Wait(0.3f);
            Canvas.ForceUpdateCanvases();
        }

        /// <summary>A fight with a still picture: the first attack is on screen and the clocks are stopped.</summary>
        private static IEnumerator Spar()
        {
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            director.NextSparringEnemy = new StandardEnemy(DenRoster.Find("skeletons"), 1, 0, new SeededRandom(1));
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && !(director.Challenges.IsPlaying && director.Challenges.Current.Elapsed > 0.5)) yield return null;
            Assert.That(director.Challenges.IsPlaying, Is.True, "no fight started");
            director.Challenges.Paused = true;
            c.Time.Paused = true;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator The_column_shows_the_same_fight_at_every_shape()
        {
            yield return Hall();
            yield return Shape(1080, 1920);
            yield return Spar();
            var c = UiHarness.Context;
            c.Camera.ReducedMotion = true; // it breathes a few units otherwise
            yield return UiHarness.Wait(1.5f);
            var stage = GameDirector.Current.Challenges.Stage;
            var points = new[] { c.Hero.Focus, c.Hero.Focus + new Vector3(0.6f, 0.3f, 1.4f), c.Hero.Focus + new Vector3(-0.4f, 0.8f, 3f) };
            var phone = new List<Vector2>();
            foreach (var world in points)
            {
                Assert.That(stage.WorldToStage(world, out var at), Is.True);
                phone.Add(at);
            }

            foreach (var shape in Shapes)
            {
                yield return Shape(shape.x, shape.y);
                string where = $"{shape.x}x{shape.y}";
                for (int i = 0; i < points.Length; i++)
                {
                    stage.WorldToStage(points[i], out var at);
                    Assert.That(Vector2.Distance(at, phone[i]), Is.LessThan(3f), $"{where}: the fight stands elsewhere in the column than on a phone ({at}, was {phone[i]})");

                    // The popups' own canvas says the same (it counts from the column's lower left corner).
                    var popup = c.Popups.WorldToCanvas(points[i]) - ((RectTransform)c.Popups.transform).rect.size * 0.5f;
                    Assert.That(Vector2.Distance(popup, at), Is.LessThan(3f), $"{where}: a popup and the stage disagree ({popup} and {at})");

                    // And a finger put on the point is read there.
                    var pixel = UiHarness.WorldCamera.WorldToScreenPoint(points[i]);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(stage.Stage, pixel, UiHarness.UiCamera, out var touch);
                    Assert.That(Vector2.Distance(touch, at), Is.LessThan(1f), $"{where}: a touch and the stage disagree");
                }
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator The_interface_stays_in_its_column_and_is_pressed_where_it_is_seen()
        {
            yield return Hall();
            var canvas = (RectTransform)UiHarness.Context.Fader.GetComponentInParent<Canvas>().rootCanvas.transform;
            var hits = new List<RaycastResult>();
            foreach (var shape in Shapes)
            {
                yield return Shape(shape.x, shape.y);
                string where = $"{shape.x}x{shape.y}";
                var column = SafeArea.Aside(new Rect(0, 0, shape.x, shape.y), shape); // the Hall's own, beside the scene
                Assert.That(canvas.rect.height, Is.EqualTo(1920f).Within(1f), where + ": the interface is not at its own size");
                int pressed = 0;
                foreach (var button in canvas.GetComponentsInChildren<CarvedButton>().Where(b => b.isActiveAndEnabled))
                {
                    var middle = UiHarness.UiCamera.WorldToScreenPoint(button.Rect.TransformPoint(button.Rect.rect.center));
                    if (!column.Contains(middle)) continue; // a tile of the mode strip, scrolled out
                    var corner = UiHarness.UiCamera.WorldToScreenPoint(button.Rect.TransformPoint(button.Rect.rect.min));
                    Assert.That(corner.x, Is.GreaterThan(column.xMin - 2f), $"{where}: {button.name} hangs out of the column");
                    hits.Clear();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = middle }, hits);
                    if (hits.Count > 0 && hits[0].gameObject.GetComponentInParent<CarvedButton>() == button) pressed++;
                }

                Assert.That(pressed, Is.GreaterThanOrEqualTo(1), where + ": no button answers where it is drawn");

                // The big one by name: DESCEND, at its middle and near its four corners.
                var descend = canvas.GetComponentsInChildren<CarvedButton>().Where(b => b.isActiveAndEnabled).OrderByDescending(b => b.Rect.rect.width * b.Rect.rect.height).First();
                foreach (var share in new[] { new Vector2(0.5f, 0.5f), new Vector2(0.06f, 0.2f), new Vector2(0.94f, 0.2f), new Vector2(0.06f, 0.8f), new Vector2(0.94f, 0.8f) })
                {
                    var r = descend.Rect.rect;
                    var at = UiHarness.UiCamera.WorldToScreenPoint(descend.Rect.TransformPoint(new Vector2(r.x + r.width * share.x, r.y + r.height * share.y)));
                    hits.Clear();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, hits);
                    Assert.That(hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<CarvedButton>() : null, Is.SameAs(descend), $"{where}: a press on {descend.name} at {share} misses it");
                }
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator The_card_for_a_phone_on_its_side_reads_well([Values("en", "tr", "de", "es")] string language)
        {
            UiHarness.Language = language;
            yield return Hall();
            var card = UiHarness.Context.Sideways;
            SidewaysCard.Probe = screen => (true, screen.y / 2f);
            yield return UiHarness.Resolution(1688, 780);
            yield return UiHarness.Wait(2f);
            Assert.That(card.Showing, Is.True);
            Assert.That(UiHarness.TextProblems(card.transform, 60f * 1080f / 4155f), Is.Empty);
            var title = card.GetComponentsInChildren<TMPro.TMP_Text>().First(t => t.text == SidewaysCard.Title);
            title.ForceMeshUpdate();
            var info = title.textInfo;
            Assert.That(info.lineCount, Is.LessThanOrEqualTo(2));
            if (info.lineCount == 2)
            {
                float first = info.lineInfo[0].length, second = info.lineInfo[1].length;
                Assert.That(Mathf.Min(first, second) / Mathf.Max(first, second), Is.GreaterThan(0.4f), "a word stands alone under a long line");
            }

            if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) yield return UiHarness.Capture("sideways-" + language);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator The_dark_behind_a_sheet_covers_the_sides_too()
        {
            yield return Hall();
            var c = UiHarness.Context;
            c.Hall.DescendPage.OpenToday();
            yield return Shape(1440, 900);
            var canvas = (RectTransform)c.Fader.GetComponentInParent<Canvas>().rootCanvas.transform;
            var short_ = new List<string>();
            int covers = 0;
            foreach (var image in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                // A plain dark sheet as large as the column: a dimmer, whatever it is called.
                var rt = image.rectTransform;
                if (image.sprite != null || rt.anchorMin != Vector2.zero || rt.anchorMax != Vector2.one || image.color.maxColorComponent > 0.2f) continue;
                if (rt.rect.width < 1070f || rt.rect.height < 1900f) continue;
                covers++;
                if (rt.rect.width < canvas.rect.width - 1f) short_.Add(rt.parent.name + "/" + rt.name);
            }

            Assert.That(covers, Is.GreaterThan(10), "the test finds no dimmers");
            Assert.That(short_, Is.Empty, "dark sheets that end at the column's edge");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator A_window_changes_shape_live()
        {
            yield return Hall();
            var c = UiHarness.Context;
            var canvas = c.Fader.GetComponentInParent<Canvas>().rootCanvas.transform;
            var shade = canvas.GetComponentInChildren<SideShade>(true);
            var hall = UiHarness.Find("Canvas/Hall").GetComponent<RectTransform>();
            var sides = c.Dungeon.Hall.Sides;
            foreach (var shape in new[] { new Vector2Int(780, 1688), new Vector2Int(1440, 900), new Vector2Int(780, 1328), new Vector2Int(3840, 1080), new Vector2Int(1024, 768), new Vector2Int(768, 1024), new Vector2Int(1080, 1920) })
            {
                yield return UiHarness.Resolution(shape.x, shape.y);
                yield return null;
                yield return null;
                string where = $"{shape.x}x{shape.y}";
                float aspect = shape.x / (float)shape.y;
                float height = 1080f / Mathf.Min(aspect, SafeArea.ColumnAspect);
                Assert.That(((RectTransform)canvas).rect.height, Is.EqualTo(height).Within(2f), where + ": the canvas kept another shape's size");
                Assert.That(hall.rect.width, Is.EqualTo(1080f).Within(2f), where + ": the interface is not one column wide");
                Assert.That(sides.Shown, Is.EqualTo(aspect > HallSides.WideAspect), where + ": the Hall's sides");
                Assert.That(shade.Width > 0f, Is.EqualTo(aspect > SideShade.WidestWorld), where + ": the shade past 21:9");
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator A_phone_laid_on_its_side_pauses_the_fight_under_a_card()
        {
            yield return Hall();
            var c = UiHarness.Context;
            var director = GameDirector.Current;
            yield return Shape(780, 1688);
            bool touch = true;
            SidewaysCard.Probe = screen => (touch, screen.y / 2f);
            yield return Spar();
            director.Challenges.Paused = false;
            c.Time.Paused = false;
            yield return null;
            Assert.That(c.Sideways.Showing, Is.False, "the card shows on a phone held upright");

            yield return UiHarness.Resolution(1688, 780);
            yield return null;
            Assert.That(c.Sideways.Showing, Is.True, "no card on a phone laid on its side");
            Assert.That(c.Time.Paused, Is.True, "the fight runs on under the card");
            Assert.That(c.Sideways.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == SidewaysCard.Waiting), Is.True, "the card does not say that the game waits");
            yield return UiHarness.Wait(2f);
            // Its letters are measured against the window's height: 60 units are 12 px on the lowest phone (390).
            Assert.That(UiHarness.TextProblems(c.Sideways.transform, 60f * 1080f / 4155f), Is.Empty);
            if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) yield return UiHarness.Capture("sideways-phone");

            yield return UiHarness.Resolution(780, 1688);
            yield return null;
            Assert.That(c.Sideways.Showing, Is.False, "the card stays on a phone held upright again");
            Assert.That(c.Time.Paused, Is.True, "the fight goes on before the player asks for it");

            // A tablet on its side has room; a small window on a computer is the player's own choice.
            SidewaysCard.Probe = screen => (true, 768f);
            yield return UiHarness.Resolution(1024, 768);
            yield return null;
            Assert.That(c.Sideways.Showing, Is.False, "a tablet is told to stand up");
            touch = false;
            SidewaysCard.Probe = screen => (touch, 390f);
            yield return UiHarness.Resolution(844, 390);
            yield return null;
            Assert.That(c.Sideways.Showing, Is.False, "a computer is told to stand up");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator The_light_of_a_lesson_stays_on_the_enemy_when_the_window_changes()
        {
            UiHarness.Lessons = true;
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                foreach (var lesson in LessonCatalog.All.Where(l => l.Kind == LessonKind.Mode)) family.MarkLearned(lesson);
            });
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && director.ScreenName != "Hall") yield return null;
            c.Hall.PressDescend();
            while (Time.realtimeSinceStartup < until && !(director.Presenter.LessonCard != null && director.Presenter.LessonCard.Showing)) yield return null;
            var card = director.Presenter.LessonCard;
            Assert.That(card != null && card.Showing, Is.True, "no lesson card in the first fight");
            Assert.That(card.HoleCenter.HasValue, Is.True, "the first fight's lesson has no light");
            var before = card.HoleCenter.Value;
            var frame = card.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "Spotlight");
            foreach (var shape in Shapes)
            {
                yield return UiHarness.Resolution(shape.x, shape.y);
                yield return null;
                yield return null;
                var pixel = UiHarness.WorldCamera.WorldToScreenPoint(director.Presenter.Enemy.Focus);
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)frame.parent, pixel, UiHarness.UiCamera, out var enemy);
                Assert.That(Vector2.Distance(frame.anchoredPosition, before), Is.LessThan(1f), "the light moved");
                Assert.That(Vector2.Distance(frame.anchoredPosition, enemy), Is.LessThan(60f), $"{shape.x}x{shape.y}: the light is not on the enemy");
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator No_verdict_lands_on_the_enemys_name([Values("bone-hound", "gravedigger")] string enemy)
        {
            // Seen at 1440x900: PERFECT over a hero in a tall helmet went over the verb plate too, and onto the enemy's name.
            yield return Hall();
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            yield return Shape(1440, 900);
            director.Autopilot = Autopilot.Create("perfect", 3);
            director.NextSparringEnemy = new StandardEnemy(DenRoster.Find(enemy), 4, 0, new SeededRandom(1));
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            var stage = director.Challenges.Stage;
            var words = new Rect[8];
            float until = Time.realtimeSinceStartup + 45f;
            int seen = 0, last = 0;
            while (Time.realtimeSinceStartup < until && seen < 14)
            {
                yield return null;
                var popups = stage.GetComponentInChildren<JudgementPopups>(true);
                if (popups == null || !director.Challenges.IsPlaying || c.Hud.EnemyFoot <= 0f || popups.Shown == last) continue;
                last = popups.Shown;
                seen++;
                float line = stage.VisibleHalfHeight - c.Hud.EnemyFoot;
                int n = popups.Active(words);
                for (int i = 0; i < n; i++) Assert.That(words[i].yMax, Is.LessThan(line), $"{popups.LastWord} {popups.LastSub} reaches the enemy's plate");
            }

            Assert.That(seen, Is.GreaterThan(3), "no verdicts to look at");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator The_verb_plate_keeps_off_the_instruction_line_of_a_first_fight([Values("en", "tr", "de")] string language)
        {
            // Seen at 540x960 in Turkish: a two-line rule pushed KAYDIR up over "Dokun, savuştur; ...".
            UiHarness.Language = language;
            yield return UiHarness.Load(family => { });
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            float until = Time.realtimeSinceStartup + 90f;
            while (Time.realtimeSinceStartup < until && director.ScreenName != "Hall") yield return null;
            yield return UiHarness.Resolution(540, 960);
            director.Challenges.Stage.UseCamera(UiHarness.UiCamera);
            c.Hall.PressDescend();
            var stage = director.Challenges.Stage;
            int seen = 0;
            while (Time.realtimeSinceStartup < until && seen < 40)
            {
                yield return null;
                var pill = stage.GetComponentInChildren<VerbPill>(true);
                if (pill == null || !pill.TryGetBounds(out var plate) || c.Hud.HintFoot <= 0f) continue;
                seen++;
                float line = stage.VisibleHalfHeight - c.Hud.HintFoot;
                Assert.That(plate.yMax, Is.LessThan(line), $"{pill.Text} covers the instruction line");
                var hint = UiHarness.LocalRect(stage.Stage, UiHarness.Find("Hint/Text").GetComponent<RectTransform>());
                Assert.That(line, Is.LessThan(hint.center.y), "the line's foot is measured over the line itself");
            }

            Assert.That(seen, Is.EqualTo(40), "no plate over an instruction line in the first fight");
        }
    }
}
