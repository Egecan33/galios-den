using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The family tree at three family sizes (4, about 15, 40 and more) on
    /// four screens: the header, the legend, the generation labels, the
    /// couple lines and elbows, the marks, names that fit, and the moves
    /// (fit all, find the heir, zoom). Stills go to unity/Gallery as tree-*.png.
    /// </summary>
    public sealed class FamilyTreeTests
    {
        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        /// <summary>
        /// Runs descents until the family has at least <paramref name="people"/>
        /// people: every third heir falls, the rest come home, and the youngest
        /// who may go down is sent next, so the heir moves down the tree.
        /// </summary>
        public static System.Action<Progression> Grown(int people) => family =>
        {
            family.TutorialDone = true;
            foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
            for (int i = 0; i < 200 && family.Bloodline.All.Count < people; i++)
            {
                bool fell = i % 3 == 2;
                var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = fell ? RunOutcome.Fallen : RunOutcome.Escaped, Floor = 3, GoldCarried = 40, KillerName = fell ? "Galio" : null };
                family.Record(report);
                var candidates = family.Candidates;
                if (candidates.Count > 0) family.SendDown(candidates[candidates.Count - 1]);
            }
        };

        private static readonly (int people, string name)[] Families = { (4, "small"), (15, "middle"), (40, "large") };

        [UnityTest] public IEnumerator Tree_fits_at_390x844() => At(780, 1688);

        [UnityTest] public IEnumerator Tree_fits_at_390x664() => At(780, 1328);

        [UnityTest] public IEnumerator Tree_fits_at_360x640() => At(720, 1280);

        [UnityTest] public IEnumerator Tree_fits_at_1080x1920() => At(1080, 1920);

        private static IEnumerator At(int width, int height)
        {
            foreach (var (people, name) in Families)
            {
                yield return UiHarness.Load(Grown(people));
                yield return UiHarness.Resolution(width, height);
                var c = UiHarness.Context;
                var family = c.Progression;
                Assert.That(family.Bloodline.All.Count, Is.GreaterThanOrEqualTo(people));
                c.Hall.Show(HallTab.Family);
                yield return UiHarness.Wait(0.8f);
                var page = c.Hall.FamilyPage;
                var problems = new List<string>();
                string where = $"{name} ({family.Bloodline.All.Count} people) at {width}x{height}";

                // The frame: header, legend, tree and buttons apart and on screen.
                problems.AddRange(UiHarness.Problems("Hall/Content/Family/Sheet/Body", new[] { "Summary", "HeirLine", "Legend", "ViewLiving", "ViewLine", "ViewAll", "FindLiving", "Chronicle", "ZoomOut", "ZoomIn", "Zoom", "FindHeir" }));
                problems.AddRange(UiHarness.Problems("Hall/Content/Family/Sheet/Body", new[] { "Legend", "ViewLiving", "Tree" }));
                problems.AddRange(Fits(page.Legend.GetComponentsInChildren<TextMeshProUGUI>()));
                problems.AddRange(Fits(new[] { Text("Summary"), Text("HeirLine") }));
                Assert.That(page.SummaryText, Does.Contain("Year " + family.Bloodline.Year).And.Contain("living"));
                Assert.That(page.SummaryText, Does.Contain("Heir: " + family.Bloodline.Current.Name), "the header names the heir");

                // It opens on the heir, whole, inside the view.
                var heir = family.Bloodline.Current;
                Assert.That(page.IsBuilt(heir.Id), Is.True, where + ": the heir is not built");
                problems.AddRange(Inside(page, heir.Id, "the heir"));

                // People: names on at most two lines, never broken inside a word; the marks match the rules.
                foreach (var node in page.Layout.Nodes.Where(n => !n.IsStub))
                {
                    var rt = page.NodeOf(node.Person.Id);
                    if (rt == null) continue;
                    var nameText = rt.Find("Name").GetComponent<TextMeshProUGUI>();
                    nameText.ForceMeshUpdate();
                    if (nameText.textInfo.lineCount > 2) problems.Add($"{node.Person.Name}: {nameText.textInfo.lineCount} lines");
                    if (BrokenWord(nameText)) problems.Add($"{node.Person.Name}: broken inside a word");
                    var lineText = rt.Find("Line").GetComponent<TextMeshProUGUI>();
                    lineText.ForceMeshUpdate();
                    if (lineText.isTextOverflowing) problems.Add($"{node.Person.Name}: line \"{lineText.text}\" overflows");
                    var mark = FamilyPage.MarkOf(node.Person, node.MarriedIn, family.Bloodline);
                    if (node.MarriedIn && node.Person.IsAlive && mark != TreeMark.MarriedIn) problems.Add(node.Person.Name + " married in but not marked");
                    if (mark == TreeMark.CanGoDown && family.CheckSend(node.Person) != SendCheck.Ok) problems.Add(node.Person.Name + " marked as able to go down");
                }

                problems.AddRange(Elbows(page));
                Assert.That(problems, Is.Empty, where + ": " + string.Join("; ", problems));
                yield return UiHarness.Capture($"tree-{name}-{width}x{height}");

                // Fit all: everyone is in view; then the heir again at life size.
                page.SetZoom(true);
                yield return UiHarness.Wait(0.3f);
                Assert.That(page.BuiltNodes, Is.EqualTo(page.NodeCount), where + ": fit all leaves people out");
                foreach (var node in page.Layout.Nodes.Where(n => !n.IsStub)) problems.AddRange(Inside(page, node.Person.Id, node.Person.Name, slack: 0.5f));
                if (page.Strip != null) problems.AddRange(FacesUnder(page, page.Strip, "the strip of old generations"));
                Assert.That(problems, Is.Empty, where + " (fit all): " + string.Join("; ", problems));
                if (name == "large" || width == 780 && height == 1688) yield return UiHarness.Capture($"tree-{name}-fit-{width}x{height}");
                page.SetZoom(false);
                yield return null;
                Assert.That(page.Zoom, Is.EqualTo(1f));
                problems.AddRange(Inside(page, heir.Id, "the heir after close up"));
                Assert.That(problems, Is.Empty, where + ": " + string.Join("; ", problems));

                if (name == "middle" && width == 780 && height == 1688)
                {
                    foreach (var person in new[] { heir, family.Bloodline.All.FirstOrDefault(p => !p.IsBlood), family.Bloodline.All.FirstOrDefault(p => p.Fate == HeirFate.Fell), family.Bloodline.All.FirstOrDefault(p => p.IsAlive && family.CheckSend(p) == SendCheck.TooYoung) })
                    {
                        if (person == null) continue;
                        page.OpenCard(person);
                        yield return UiHarness.Wait(0.7f);
                        yield return UiHarness.Capture($"tree-card-{FamilyPage.MarkOf(person, !person.IsBlood, family.Bloodline)}");
                        page.CloseCard();
                        yield return UiHarness.Wait(0.3f);
                    }
                }

                UiHarness.Teardown();
            }
        }

        /// <summary>People whose face lies under <paramref name="cover"/>, which is drawn over the tree.</summary>
        private static IEnumerable<string> FacesUnder(FamilyPage page, RectTransform cover, string what)
        {
            var corners = new Vector3[4];
            cover.GetWorldCorners(corners);
            var over = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            foreach (var node in page.Layout.Nodes)
            {
                if (node.IsStub) continue;
                var box = page.FaceBox(node);
                var content = (RectTransform)cover.parent;
                var low = content.TransformPoint(new Vector3(box.xMin, box.yMin, 0f));
                var high = content.TransformPoint(new Vector3(box.xMax, box.yMax, 0f));
                if (over.Overlaps(Rect.MinMaxRect(low.x, low.y, high.x, high.y))) yield return $"{node.Person.Name}'s face is under {what}";
            }
        }

        [UnityTest]
        public IEnumerator The_buttons_zoom_find_the_heir_and_the_view_keeps_its_place()
        {
            yield return UiHarness.Load(Grown(40));
            yield return UiHarness.Resolution(780, 1688);
            var c = UiHarness.Context;
            c.Hall.Show(HallTab.Family);
            yield return UiHarness.Wait(0.8f);
            var page = c.Hall.FamilyPage;
            var heir = c.Progression.Bloodline.Current;

            UiHarness.Find("Hall/Content/Family/Sheet/Body/ZoomOut").GetComponent<CarvedButton>().Press();
            yield return null;
            Assert.That(page.Zoom, Is.LessThan(1f));
            UiHarness.Find("Hall/Content/Family/Sheet/Body/ZoomIn").GetComponent<CarvedButton>().Press();
            yield return null;
            Assert.That(page.Zoom, Is.EqualTo(1f).Within(0.001f));
            Assert.That(page.IsBuilt(heir.Id), Is.True, "zooming keeps the middle of the view where it was");

            // The founder is drawn in ALL (LIVING folds the old generations into the strip).
            page.SetView(TreeView.All);
            yield return null;
            page.FocusOn(c.Progression.Bloodline.Founder, false);
            yield return null;
            Assert.That(page.IsBuilt(heir.Id) && Inside(page, heir.Id, "heir").Count == 0, Is.False, "the founder is far from the heir in a big tree");
            UiHarness.Find("Hall/Content/Family/Sheet/Body/FindHeir").GetComponent<CarvedButton>().Press();
            yield return UiHarness.Wait(0.7f);
            Assert.That(Inside(page, heir.Id, "the heir"), Is.Empty, "HEIR brings the heir into view");

            UiHarness.Find("Hall/Content/Family/Sheet/Body/Zoom").GetComponent<CarvedButton>().Press();
            yield return null;
            Assert.That(page.Zoom, Is.EqualTo(page.FitScale).Within(0.001f));
            Assert.That(page.BuiltNodes, Is.EqualTo(page.NodeCount));
            page.ZoomTo(0.01f, Vector2.zero);
            Assert.That(page.Zoom, Is.GreaterThanOrEqualTo(Mathf.Min(FamilyPage.MinZoom, page.FitScale) - 0.001f), "the zoom has a floor");
            page.ZoomTo(9f, Vector2.zero);
            Assert.That(page.Zoom, Is.EqualTo(FamilyPage.MaxZoom).Within(0.001f), "and a ceiling");

            // Leaving and coming back opens on the heir at life size.
            c.Hall.Show(HallTab.Manor);
            yield return UiHarness.Wait(0.4f);
            c.Hall.Show(HallTab.Family);
            yield return UiHarness.Wait(0.6f);
            Assert.That(page.Zoom, Is.EqualTo(1f));
            Assert.That(Inside(page, heir.Id, "the heir"), Is.Empty);
        }

        // ---------- Checks ----------

        private static TextMeshProUGUI Text(string name) => UiHarness.Find("Hall/Content/Family/Sheet/Body/" + name).GetComponent<TextMeshProUGUI>();

        private static IEnumerable<string> Fits(IEnumerable<TextMeshProUGUI> texts)
        {
            foreach (var text in texts)
            {
                text.ForceMeshUpdate();
                if (text.isTextOverflowing) yield return $"\"{text.text}\" overflows";
            }
        }

        /// <summary>A person's portrait, name and line lie inside the tree's view.</summary>
        private static List<string> Inside(FamilyPage page, int id, string who, float slack = 0f)
        {
            var problems = new List<string>();
            var node = page.NodeOf(id);
            if (node == null)
            {
                problems.Add(who + " is not built");
                return problems;
            }

            var view = (RectTransform)page.Scroll.transform;
            var box = UiHarness.LocalRect(view, (RectTransform)node.Find("Portrait"));
            var name = UiHarness.LocalRect(view, (RectTransform)node.Find("Name"));
            var line = UiHarness.LocalRect(view, (RectTransform)node.Find("Line"));
            var all = Rect.MinMaxRect(Mathf.Min(box.xMin, name.xMin, line.xMin), Mathf.Min(box.yMin, line.yMin), Mathf.Max(box.xMax, name.xMax, line.xMax), box.yMax);
            var room = view.rect;
            float give = slack * all.width;
            if (all.xMin < room.xMin - give || all.xMax > room.xMax + give || all.yMin < room.yMin - give || all.yMax > room.yMax + give) problems.Add($"{who} is cut by the view's edge ({all} in {room})");
            return problems;
        }

        /// <summary>True when a line break falls inside a word.</summary>
        private static bool BrokenWord(TextMeshProUGUI text)
        {
            var info = text.textInfo;
            for (int i = 0; i < info.lineCount - 1; i++)
            {
                int last = info.lineInfo[i].lastCharacterIndex;
                if (last < 0 || last + 1 >= info.characterCount) continue;
                char end = info.characterInfo[last].character;
                char next = info.characterInfo[last + 1].character;
                if (!char.IsWhiteSpace(end) && !char.IsWhiteSpace(next) && end != '-') return true;
            }

            return false;
        }

        /// <summary>Every line is straight (an elbow is made of straight pieces), and each child's drop meets a bar or a stem.</summary>
        private static IEnumerable<string> Elbows(FamilyPage page)
        {
            var boxes = page.Segments.ToList();
            foreach (var box in boxes)
            {
                if (box.width > 8f && box.height > 8f) yield return $"a slanted line {box}";
            }

            int bars = boxes.Count(b => b.width > 8f && b.height <= 8f);
            int couples = page.Layout.Links.Count(l => l.Kind == TreeLinkKind.Couple);
            int families = page.Layout.Links.Where(l => l.Kind == TreeLinkKind.Descent).Select(l => (l.FromX, l.FromRow)).Distinct().Count();
            if (bars > couples + families) yield return $"{bars} level lines for {couples} couples and {families} families: a bar is drawn more than once";
        }
    }
}
