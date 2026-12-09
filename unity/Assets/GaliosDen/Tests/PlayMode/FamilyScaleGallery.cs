using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Simulation;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The family at scale, pictured and measured: old houses of 4, 8, 12 and
    /// 16 generations (<see cref="BigHouse"/>) on the family tree (as it opens,
    /// after FIT ALL, and the other views) and in the "Who goes down?" picker,
    /// at 390x844 and 390x664 (drawn at twice the points), in English and
    /// Turkish. Pictures go to unity/Gallery/scale (gitignored) with
    /// metrics.txt: the numbers behind the design in unity/DESIGN.md,
    /// "The family at scale". Only runs when GALIOS_TREE is set; the guard
    /// tests are <see cref="FamilyScaleTests"/>.
    /// </summary>
    public sealed class FamilyScaleGallery
    {
        public static readonly int[] Houses = { 4, 8, 12, 16 };
        public static readonly (int W, int H)[] Sizes = { (390, 844), (390, 664) };

        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        [UnityTest, Timeout(3600000)]
        public IEnumerator Capture_big_houses()
        {
            string only = Environment.GetEnvironmentVariable("GALIOS_TREE");
            if (string.IsNullOrEmpty(only)) Assert.Ignore("Set GALIOS_TREE=1 (or a language list such as en,tr) to render the family at scale.");
            var languages = only == "1" ? new[] { "en", "tr" } : only.Split(',');
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery", "scale"));
            Directory.CreateDirectory(folder);
            var metrics = new List<string>();
            foreach (var language in languages)
            {
                foreach (var (w, h) in Sizes)
                {
                    foreach (int generations in Houses)
                    {
                        UiHarness.Language = language;
                        yield return UiHarness.Load(family => BigHouse.Grow(family, generations, generations, true, false));
                        yield return UiHarness.Resolution(w * 2, h * 2);
                        yield return Shoot(language, w, h, generations, metrics);
                        File.WriteAllLines(Path.Combine(folder, "metrics.txt"), metrics);
                        UiHarness.Teardown();
                        yield return null;
                    }
                }
            }

            Assert.Pass(metrics.Count + " lines in unity/Gallery/scale/metrics.txt");
        }

        private static IEnumerator Shoot(string language, int w, int h, int generations, List<string> metrics)
        {
            var c = UiHarness.Context;
            var family = c.Progression;
            string tag = $"{language}-{h}-g{generations:00}";
            c.Hall.Show(HallTab.Family);
            yield return UiHarness.Wait(1.0f);
            var page = c.Hall.FamilyPage;
            metrics.Add(tag + "\t" + string.Join("  ", FamilyScaleMeasure.House(family.Bloodline)));
            metrics.Add(tag + "\topen\t" + string.Join("  ", FamilyScaleMeasure.Tree(page, family.Bloodline, 2f)));
            yield return UiHarness.Capture("scale/" + tag + "-1-open");

            foreach (var view in FamilyScaleMeasure.ExtraViews(page))
            {
                yield return view.Go();
                yield return UiHarness.Wait(0.4f);
                metrics.Add(tag + "\t" + view.Name + "\t" + string.Join("  ", FamilyScaleMeasure.Tree(page, family.Bloodline, 2f)));
                yield return UiHarness.Capture("scale/" + tag + "-" + view.Shot);
            }

            // Who goes down? Everyone of the blood and of age, chosen from the living family.
            var people = FamilyWords.Roster(family.Bloodline);
            c.Hall.Hide();
            c.Picker.ShowLiving(family, people, FamilyBot.Strongest(family));
            yield return UiHarness.Wait(1.4f);
            metrics.Add(tag + "\tpicker\t" + string.Join("  ", FamilyScaleMeasure.Picker(c.Picker, family)));
            yield return UiHarness.Capture("scale/" + tag + "-5-picker");
            foreach (var step in FamilyScaleMeasure.PickerSteps(c.Picker))
            {
                yield return step.Go();
                yield return UiHarness.Wait(0.6f);
                yield return UiHarness.Capture("scale/" + tag + "-" + step.Shot);
            }

            c.Picker.Hide();
        }
    }

    /// <summary>The numbers of the family at scale, shared by the gallery and the guard tests.</summary>
    public static class FamilyScaleMeasure
    {
        /// <summary>A view of the tree to picture: how to get there and the file's suffix.</summary>
        public sealed class Step
        {
            public string Name;
            public string Shot;
            public Func<IEnumerator> Go;
        }

        public static IEnumerable<string> House(Bloodline bloodline)
        {
            var all = bloodline.All;
            yield return $"people={all.Count}";
            yield return $"living={all.Count(p => p.IsAlive)}";
            yield return $"livingBlood={all.Count(p => p.IsAlive && p.IsBlood)}";
            yield return $"marriedIn={all.Count(p => !p.IsBlood)}";
            yield return $"dead={all.Count(p => !p.IsAlive)}";
            yield return $"canGo={bloodline.Candidates().Count}";
            yield return $"cadets={all.Count(p => p.Kin == Kin.Cadet)}";
            yield return $"rows={BigHouse.Rows(bloodline)}";
        }

        /// <summary>Points per canvas unit on a phone drawn at <paramref name="renderScale"/> pixels a point.</summary>
        public static float PointsPerUnit(Component any, float renderScale)
        {
            var canvas = any.GetComponentInParent<Canvas>().rootCanvas;
            return canvas.scaleFactor / renderScale;
        }

        public static IEnumerable<string> Tree(FamilyPage page, Bloodline bloodline, float renderScale)
        {
            float pt = PointsPerUnit(page.Scroll, renderScale);
            var viewport = (RectTransform)page.Scroll.transform;
            var view = viewport.rect;
            var content = page.Scroll.content;
            float zoom = page.Zoom;
            yield return $"zoom={zoom:0.00}";
            yield return $"view={view.width * pt:0}x{view.height * pt:0}pt";
            yield return $"content={content.rect.width * zoom / view.width:0.0}x{content.rect.height * zoom / view.height:0.0}screens";
            yield return $"pan={(Mathf.Max(0, content.rect.width * zoom - view.width) + Mathf.Max(0, content.rect.height * zoom - view.height)) * pt:0}pt";
            yield return $"layoutNodes={page.NodeCount}";

            int onScreen = 0, livingOn = 0;
            float smallestFace = float.MaxValue, smallestName = float.MaxValue, smallestLine = float.MaxValue, smallestTap = float.MaxValue;
            var world = WorldRect(viewport);
            foreach (var node in page.Layout.Nodes)
            {
                var rt = page.NodeOf(node.Person.Id);
                if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                var r = WorldRect(rt);
                if (!world.Overlaps(r)) continue;
                onScreen++;
                if (node.Person.IsAlive && node.Person.IsBlood) livingOn++;
                var portrait = rt.Find("Portrait") as RectTransform;
                if (portrait != null) smallestFace = Mathf.Min(smallestFace, Size(portrait).x * pt);
                smallestTap = Mathf.Min(smallestTap, Mathf.Min(Size(rt).x, Size(rt).y) * pt);
                var name = rt.Find("Name")?.GetComponent<TextMeshProUGUI>();
                if (name != null && name.gameObject.activeInHierarchy)
                {
                    name.ForceMeshUpdate();
                    smallestName = Mathf.Min(smallestName, name.fontSize * Scale(name.rectTransform) * pt);
                }

                var line = rt.Find("Line")?.GetComponent<TextMeshProUGUI>();
                if (line != null && line.gameObject.activeInHierarchy)
                {
                    line.ForceMeshUpdate();
                    smallestLine = Mathf.Min(smallestLine, line.fontSize * Scale(line.rectTransform) * pt);
                }
            }

            int livingBlood = bloodline.All.Count(p => p.IsAlive && p.IsBlood);
            yield return $"onScreen={onScreen}";
            yield return $"livingBloodOnScreen={livingOn}/{livingBlood}";
            yield return $"face={Show(smallestFace)}pt";
            yield return $"tap={Show(smallestTap)}pt";
            yield return $"name={Show(smallestName)}pt";
            yield return $"line={Show(smallestLine)}pt";
            yield return $"overlaps={Overlaps(page)}";
            yield return $"linesThroughFaces={LinesThroughFaces(page)}";
        }

        private static string Show(float value) => value == float.MaxValue ? "-" : value.ToString("0.0");

        private static float Scale(RectTransform rt)
        {
            var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
            return rt.lossyScale.y / canvas.transform.lossyScale.y;
        }

        private static Vector2 Size(RectTransform rt) => rt.rect.size * Scale(rt);

        public static Rect WorldRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        /// <summary>Pairs of people whose boxes overlap, in layout units (the whole tree, built or not).</summary>
        public static int Overlaps(FamilyPage page)
        {
            var boxes = page.Layout.Nodes.Select(n => page.NodeBox(n)).ToList();
            int count = 0;
            for (int i = 0; i < boxes.Count; i++)
            for (int j = i + 1; j < boxes.Count; j++)
            {
                if (boxes[i].Overlaps(boxes[j])) count++;
            }

            return count;
        }

        /// <summary>Lines that cross someone's face (a line may end at a face's edge, not run through it).</summary>
        public static int LinesThroughFaces(FamilyPage page)
        {
            int count = 0;
            var faces = page.Layout.Nodes.Select(n => page.FaceBox(n)).ToList();
            foreach (var segment in page.Segments)
            {
                foreach (var face in faces)
                {
                    var inner = new Rect(face.xMin + 6f, face.yMin + 6f, face.width - 12f, face.height - 12f);
                    if (segment.Overlaps(inner)) count++;
                }
            }

            return count;
        }

        public static IEnumerable<string> Picker(HeirPickerView picker, Progression family)
        {
            float pt = PointsPerUnit(picker, 2f);
            yield return $"shown={picker.People.Count}";
            yield return $"canGo={family.Candidates.Count}";
            var strip = (RectTransform)picker.FaceScroll.transform;
            yield return $"strip={picker.FaceScroll.content.rect.width / Mathf.Max(1f, strip.rect.width):0.0}screens";
            yield return $"stripPan={Mathf.Max(0f, picker.FaceScroll.content.rect.width - strip.rect.width) * pt:0}pt";
            foreach (var extra in picker.Measures(pt)) yield return extra;
        }

        public static IEnumerable<Step> ExtraViews(FamilyPage page)
        {
            yield return new Step { Name = "fit", Shot = "2-fit", Go = () => Do(() => page.SetZoom(true)) };
            yield return new Step { Name = "back", Shot = "2b-closeup", Go = () => Do(() => page.SetZoom(false)) };
            foreach (var step in page.GalleryViews()) yield return new Step { Name = step.name, Shot = step.shot, Go = () => Do(step.go) };
        }

        public static IEnumerable<Step> PickerSteps(HeirPickerView picker)
        {
            foreach (var step in picker.GallerySteps()) yield return new Step { Name = step.name, Shot = step.shot, Go = () => Do(step.go) };
        }

        private static IEnumerator Do(Action action)
        {
            action();
            yield return null;
        }
    }
}
