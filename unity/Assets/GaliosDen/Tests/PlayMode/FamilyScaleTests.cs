using System.Collections;
using System.Collections.Generic;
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
    /// The family at scale (unity/DESIGN.md, "The family at scale") on a phone
    /// 390 points wide, 844 and 664 tall (drawn at 2x): a house of 8 and of 16
    /// generations, about 14 alive, with a cousin of a cadet branch. The tree
    /// opens readable (faces and taps of 44 pt and more, no text under the
    /// reading floor), nothing overlaps and no line runs through a face in any
    /// view, every living person of the blood is reachable in two taps (FIND,
    /// then their row), a folded branch holds exactly what it says, the cousin
    /// stands on the row of their age, and the picker of a crowded house lists
    /// everyone who may go down and fits the screen in every language.
    /// </summary>
    public sealed class FamilyScaleTests
    {
        private static readonly (int W, int H)[] Sizes = { (390, 844), (390, 664) };
        private static readonly int[] Houses = { 8, 16 };

        /// <summary>The smallest tap target, in points (Apple's and Google's floor).</summary>
        private const float MinTap = 44f;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Language = null;
            UiHarness.Teardown();
        }

        [UnityTest]
        public IEnumerator A_big_house_opens_readable_and_every_living_heir_is_two_taps_away()
        {
            foreach (int generations in Houses)
            foreach (var (w, h) in Sizes)
            {
                yield return UiHarness.Load(family => BigHouse.Grow(family, generations, generations));
                yield return UiHarness.Resolution(w * 2, h * 2);
                var c = UiHarness.Context;
                var family = c.Progression;
                var bloodline = family.Bloodline;
                c.Hall.Show(HallTab.Family);
                yield return UiHarness.Wait(0.8f);
                var page = c.Hall.FamilyPage;
                string where = $"g{generations} at {w}x{h}";
                var problems = new List<string>();
                float pt = FamilyScaleMeasure.PointsPerUnit(page.Scroll, 2f);

                // The default view: LIVING at life size, on the heir.
                Assert.That(page.View, Is.EqualTo(TreeView.Living), where);
                Assert.That(page.Zoom, Is.EqualTo(1f), where);
                Assert.That(page.IsBuilt(bloodline.Current.Id), Is.True, where + ": it opens on the heir");
                problems.AddRange(UiHarness.Problems("Hall/Content/Family/Sheet/Body", new[] { "Summary", "HeirLine", "Legend", "ViewLiving", "ViewLine", "ViewAll", "FindLiving", "Chronicle", "ZoomOut", "ZoomIn", "Zoom", "FindHeir" }));
                problems.AddRange(UiHarness.Problems("Hall/Content/Family/Sheet/Body", new[] { "ViewLiving", "Tree" }));
                foreach (var chip in page.Chips) problems.AddRange(Tap(chip.Rect, pt, chip.name));

                // Every node in view: a tap of 44 pt, a face of 30 pt (one who married in a little less), text at the reading floor.
                foreach (var node in page.Layout.Nodes)
                {
                    var rt = node.IsStub ? page.StubNode(node.FoldedBy) : page.NodeOf(node.Person.Id);
                    if (rt == null) continue;
                    problems.AddRange(Tap(rt, pt, node.IsStub ? "stub of " + node.Person.Name : node.Person.Name));
                    if (node.IsStub)
                    {
                        var count = rt.GetComponentsInChildren<TextMeshProUGUI>().First(t => t.name == "Count");
                        if (count.text != "+" + node.Folded) problems.Add($"stub says {count.text}, holds {node.Folded}");
                        continue;
                    }

                    var face = (RectTransform)rt.Find("Portrait");
                    float facePt = face.rect.width * face.localScale.x * pt;
                    if (facePt < (node.MarriedIn ? 30f : 38f)) problems.Add($"{node.Person.Name}: face {facePt:0.0} pt");
                }

                problems.AddRange(UiHarness.TextProblems(page.Scroll.content).Where(p => !p.Contains("Legend")));
                Assert.That(problems, Is.Empty, where + ": " + string.Join("; ", problems.Take(12)));

                // No overlap, no line through a face, in every view.
                foreach (var view in new[] { TreeView.Living, TreeView.Line, TreeView.All })
                {
                    page.SetView(view);
                    yield return null;
                    Assert.That(FamilyScaleMeasure.Overlaps(page), Is.Zero, $"{where} {view}: nodes overlap");
                    Assert.That(FamilyScaleMeasure.LinesThroughFaces(page), Is.Zero, $"{where} {view}: a line runs through a face");
                }

                // A folded branch opens to exactly the people it counted.
                page.SetView(TreeView.Living);
                yield return null;
                var stub = page.Layout.Nodes.FirstOrDefault(n => n.IsStub && n.FoldedBy != n.Person.Id && page.Layout.NodeOf(n.FoldedBy) != null);
                if (stub != null)
                {
                    int before = page.Layout.PeopleShown;
                    int folded = stub.Folded;
                    var stubsBefore = new HashSet<int>(page.Layout.Stubs.Select(s => s.FoldedBy));
                    page.OpenStub(stub.FoldedBy);
                    yield return null;
                    int opened = page.Layout.PeopleShown - before;
                    // The children that came out may fold their own children in turn: new stubs under the opened parent.
                    int newStubs = page.Layout.Stubs.Where(s => !stubsBefore.Contains(s.FoldedBy) && Descends(bloodline, s.FoldedBy, stub.FoldedBy)).Sum(s => s.Folded);
                    Assert.That(opened + newStubs, Is.EqualTo(folded), $"{where}: the stub said {folded}, {opened} came out and {newStubs} stay folded under them");
                    Assert.That(page.IsBuilt(stub.Person.Id), Is.True, where + ": the eldest folded child stands where the stub was");
                    page.SetView(TreeView.Living);
                    yield return null;
                }

                // The old generations fold into the strip; one tap opens them.
                if (page.Layout.FoldedRows.Count > 0)
                {
                    Assert.That(page.Strip, Is.Not.Null, where + ": folded generations show a strip");
                    problems.AddRange(Tap(page.Strip, pt, "strip"));
                    page.OpenOldRows();
                    yield return null;
                    Assert.That(page.OldRowsOpen && page.Layout.FoldedRows.Count == 0, Is.True, where + ": one tap opens the old generations");
                    Assert.That(page.Layout.NodeOf(bloodline.Founder.Id), Is.Not.Null, where + ": the founder is drawn again");
                    page.SetView(TreeView.Living);
                    yield return null;
                }

                // Two taps: FIND, then the row. Every living person of the blood comes into view.
                foreach (var person in bloodline.All.Where(p => p.IsAlive && p.IsBlood).ToList())
                {
                    page.SetView(TreeView.Line);
                    page.OpenFind();
                    yield return null;
                    var row = page.Living.RowOf(person);
                    Assert.That(row, Is.Not.Null, $"{where}: FIND lists {person.Name}");
                    problems.AddRange(Tap(row, pt, "FIND row " + person.Name));
                    var name = row.GetComponentsInChildren<TextMeshProUGUI>().First(t => t.name == "Name");
                    name.ForceMeshUpdate();
                    Assert.That(name.textInfo.characterInfo.Take(name.textInfo.characterCount).Count(ch => ch.isVisible), Is.GreaterThan(0), $"{where}: FIND shows no name for {person.Name}");
                    page.Living.Pick(person);
                    yield return null;
                    Assert.That(page.Living.Open, Is.False);
                    var node = page.NodeOf(person.Id);
                    Assert.That(node, Is.Not.Null, $"{where}: {person.Name} is not built after FIND");
                    var view = FamilyScaleMeasure.WorldRect((RectTransform)page.Scroll.transform);
                    Assert.That(view.Overlaps(FamilyScaleMeasure.WorldRect((RectTransform)node.Find("Portrait"))), Is.True, $"{where}: {person.Name} is out of view after FIND");
                }

                // The cousin of a cadet branch: on the row of their age, with the shield.
                var cousin = bloodline.All.FirstOrDefault(p => p.Kin == Kin.Cadet && p.IsAlive);
                Assert.That(cousin, Is.Not.Null, where + ": the house has a cousin");
                page.GoTo(cousin);
                yield return null;
                var cousinNode = page.Layout.NodeOf(cousin.Id);
                Assert.That(cousinNode, Is.Not.Null);
                var peers = page.Layout.Nodes.Where(n => !n.IsStub && n.Row == cousinNode.Row && n.Person.IsBlood && n.Person.Kin != Kin.Cadet).ToList();
                Assert.That(peers, Is.Not.Empty, where + ": the cousin shares a row with people of the blood");
                float mean = (float)peers.Average(n => n.Person.BirthYear);
                Assert.That(Mathf.Abs(cousin.BirthYear - mean), Is.LessThan(20f), $"{where}: {cousin.Name} (born {cousin.BirthYear}) sits among people born about {mean:0}");
                var kin = page.NodeOf(cousin.Id).Find("Kin");
                Assert.That(kin != null && kin.gameObject.activeSelf, Is.True, where + ": the cousin carries the shield");
                Assert.That(problems, Is.Empty, where + ": " + string.Join("; ", problems.Take(12)));
                UiHarness.Teardown();
            }
        }

        [UnityTest]
        public IEnumerator The_picker_of_a_crowded_house_lists_everyone_who_may_go_and_fits_in_every_language()
        {
            foreach (var language in new[] { "en", "tr", "de", "es", "it", "pt", "fr" })
            foreach (var (w, h) in Sizes)
            {
                UiHarness.Language = language;
                yield return UiHarness.Load(family => BigHouse.Grow(family, 16, 16));
                yield return UiHarness.Resolution(w * 2, h * 2);
                var c = UiHarness.Context;
                var family = c.Progression;
                string where = $"{language} at {w}x{h}";
                var people = FamilyWords.Roster(family.Bloodline);
                c.Hall.Hide();
                c.Picker.ShowLiving(family, people, HeirChoice.Strongest(family));
                yield return UiHarness.Wait(1.4f);
                var picker = c.Picker;
                float pt = FamilyScaleMeasure.PointsPerUnit(picker, 2f);
                Assert.That(picker.Crowded, Is.True, where + ": a big house is crowded");
                Assert.That(picker.People, Is.EquivalentTo(people), where + ": the picker's roster is the whole living family, as before");

                // The row: the suggestions, each with its reason, then ALL. It fits without scrolling.
                var row = picker.RowPeople.ToList();
                var suggested = HeirChoice.Suggest(family);
                Assert.That(row.Take(suggested.Count), Is.EqualTo(suggested.Select(s => s.Person)), where);
                Assert.That(row.Last(), Is.Null, where + ": the row ends with ALL");
                foreach (var s in suggested) Assert.That(picker.ReasonFor(s.Person), Is.EqualTo(s.Reason), where);
                foreach (var tile in picker.RowTiles.Take(suggested.Count))
                {
                    // The reason must be drawn, not only set: a box shorter than one line draws nothing.
                    var reason = tile.Find("Age").GetComponent<TextMeshProUGUI>();
                    reason.ForceMeshUpdate();
                    int drawn = 0;
                    bool cut = false;
                    for (int i = 0; i < reason.textInfo.characterCount; i++)
                    {
                        var info = reason.textInfo.characterInfo[i];
                        if (info.isVisible) drawn++;
                        if (info.character == '\u2026') cut = true;
                    }

                    Assert.That(drawn, Is.GreaterThan(2), where + ": the reason under " + tile.name + " is drawn");
                    Assert.That(cut, Is.False, where + ": the reason under " + tile.name + " is drawn whole");
                }

                var strip = (RectTransform)picker.FaceScroll.transform;
                Assert.That(picker.FaceScroll.content.rect.width, Is.LessThanOrEqualTo(strip.rect.width + 1f), where + ": the row needs no sideways scroll");
                var problems = new List<string>();
                foreach (var tile in picker.RowTiles) problems.AddRange(Tap(tile, pt, tile.name));
                problems.AddRange(UiHarness.TextProblems(strip));

                // ALL: everyone in one list, those who may go first; a tap selects and closes.
                picker.OpenList();
                yield return UiHarness.Wait(0.5f);
                var list = picker.List;
                Assert.That(list.Open, Is.True);
                Assert.That(list.People, Is.EquivalentTo(people), where + ": the list holds everyone");
                int ready = family.Candidates.Count;
                Assert.That(list.People.Take(ready), Is.EquivalentTo(family.Candidates), where + ": who may go comes first");
                problems.AddRange(OnScreen(list.Panel, where + " list"));
                problems.AddRange(UiHarness.TextProblems(list.Panel));
                foreach (var person in list.People.Take(4)) problems.AddRange(Tap(list.RowOf(person), pt, "list row " + person.Name));
                foreach (CandidateSort sort in System.Enum.GetValues(typeof(CandidateSort)))
                {
                    list.Sort(sort);
                    yield return null;
                    Assert.That(list.People, Is.EquivalentTo(people), $"{where} {sort}");
                    problems.AddRange(UiHarness.TextProblems(list.Panel));
                }

                var pick = list.People[ready - 1];
                list.Pick(pick);
                yield return UiHarness.Wait(0.4f);
                Assert.That(list.Open, Is.False);
                Assert.That(picker.SelectedPerson, Is.EqualTo(pick), where + ": the list selects");
                Assert.That(picker.RowPeople, Does.Contain(pick), where + ": the one picked stands in the row");
                Assert.That(picker.FaceScroll.content.rect.width, Is.LessThanOrEqualTo(strip.rect.width + 1f), where + ": still no sideways scroll");
                Assert.That(problems.Distinct(), Is.Empty, where + ": " + string.Join("; ", problems.Distinct().Take(12)));
                c.Picker.Hide();
                UiHarness.Teardown();
            }
        }

        // ---------- Checks ----------

        private static IEnumerable<string> Tap(RectTransform rt, float pt, string who)
        {
            if (rt == null) yield break;
            var world = FamilyScaleMeasure.WorldRect(rt);
            var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
            float unit = canvas.transform.lossyScale.y;
            float wPt = world.width / unit * pt, hPt = world.height / unit * pt;
            if (Mathf.Min(wPt, hPt) < MinTap - 0.5f) yield return $"{who}: tap {wPt:0}x{hPt:0} pt";
        }

        private static IEnumerable<string> OnScreen(RectTransform rt, string who)
        {
            var canvas = (RectTransform)rt.GetComponentInParent<Canvas>().rootCanvas.transform;
            var screen = FamilyScaleMeasure.WorldRect(canvas);
            var r = FamilyScaleMeasure.WorldRect(rt);
            if (r.xMin < screen.xMin - 1 || r.xMax > screen.xMax + 1 || r.yMin < screen.yMin - 1 || r.yMax > screen.yMax + 1) yield return who + " leaves the screen";
        }

        /// <summary>Whether <paramref name="id"/> is <paramref name="ancestor"/> or descends from them by blood.</summary>
        private static bool Descends(Bloodline bloodline, int id, int ancestor)
        {
            for (var at = bloodline.TryGet(id, out var p) ? p : null; at != null; at = bloodline.ParentOf(at))
            {
                if (at.Id == ancestor) return true;
            }

            return false;
        }
    }
}
