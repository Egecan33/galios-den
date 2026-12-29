using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests.Keys
{
    /// <summary>
    /// Every menu without a pointer. On each screen the ring is walked with the
    /// four directions from where it starts, and every control a tap could
    /// reach there (scrolled to if need be) has to be reached by it.
    /// </summary>
    public sealed class KeyMenuTests
    {
        private static readonly Vector2[] Ways = { Vector2.down, Vector2.up, Vector2.left, Vector2.right };

        private FakeKeys _keys;

        [SetUp]
        public void SetUp()
        {
            Controls.Reset();
            _keys = new FakeKeys();
            Controls.Keys = _keys;
            Controls.Pad = new FakePad { State = default };
        }

        [TearDown]
        public void TearDown()
        {
            Controls.Reset();
            UiHarness.Teardown();
        }

        private static MenuFocus Focus => MenuFocus.Current;

        private static IEnumerator Load()
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                family.ReducedMotion = true; // lists jump instead of rolling
                UiHarness.SeedHistory(family, 6, false, UiShot.SeedWithGoodEyes());
                UiShot.SendSomebody(family);
                ArmoryTests.Stock(family, 20000);
                family.Receive(Core.Gear.GearItem.Create("bone-handled-axe", Core.Gear.GearRarity.Legendary, 0, true));
                family.EquipBest();
            });
            yield return UiHarness.Resolution(780, 1688);
            yield return UiHarness.Wait(0.8f);
        }

        private static IEnumerator Open(string screen)
        {
            var c = UiHarness.Context;
            switch (screen)
            {
                case "reset":
                    c.Settings.Show(true, false, true, true, false);
                    yield return UiHarness.Wait(0.4f);
                    UiHarness.Find("Card/Reset all progress").GetComponentInChildren<Button>().onClick.Invoke();
                    yield return UiHarness.Wait(0.6f);
                    break;
                case "abandon":
                    yield return UiShot.Open("pause");
                    c.Pause.Question.Ask("Somebody");
                    yield return UiHarness.Wait(0.6f);
                    break;
                default:
                    yield return UiShot.Open(screen);
                    break;
            }
        }

        private IEnumerator Wake()
        {
            _keys.Tap(KeyCode.DownArrow);
            for (int i = 0; i < 6; i++) yield return null;
        }

        private static IEnumerator Settle()
        {
            yield return null;
            for (int i = 0; i < 90 && !Focus.Settled; i++) yield return null;
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator The_ring_reaches_every_control(
            [Values("descend", "family", "armory", "shrine", "manor", "codex", "feats", "curses", "gearsheet", "reveal", "codexentry",
                "heircard", "today", "pact", "settings", "language", "music", "housename", "summary", "escaped", "chronicle", "picker", "match",
                "pause", "gate", "event", "reset", "abandon")] string screen)
        {
            yield return Load();
            yield return Open(screen);
            yield return Wake();
            Assert.That(Focus.RingShown, Is.True, "the first key shows the ring");
            var start = Focus.Focused;
            yield return UiHarness.Capture("focus/" + screen);

            // What a finger could tap here, every list scrolled from end to end.
            var here = new List<Component>();
            var wanted = new HashSet<Component>();
            bool tree = screen == "family"; // its people are built as they come into view: only those on screen are asked for
            Focus.Reachable(here);
            wanted.UnionWith(here);
            if (!tree)
            {
                foreach (var list in Object.FindObjectsByType<ScrollRect>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
                {
                    var at = list.normalizedPosition;
                    var content = list.content.rect.size;
                    var view = ((RectTransform)list.viewport).rect.size;
                    int steps = Mathf.Max(list.vertical ? Mathf.CeilToInt(content.y / view.y * 2f) : 0, list.horizontal ? Mathf.CeilToInt(content.x / view.x * 2f) : 0);
                    if (steps <= 2) continue;
                    for (int i = 0; i <= steps; i++)
                    {
                        list.normalizedPosition = new Vector2(list.horizontal ? (float)i / steps : at.x, list.vertical ? (float)i / steps : at.y);
                        yield return null;
                        Focus.Reachable(here);
                        wanted.UnionWith(here);
                    }

                    list.normalizedPosition = at;
                    yield return null;
                }
            }

            var asked = wanted.ToDictionary(w => w, Who);
            var seen = new HashSet<object> { Who(start) };
            var open = new Queue<(Component At, object Who, Vector2 Rolled)>();
            open.Enqueue((start, Who(start), Rolled(tree)));
            while (open.Count > 0)
            {
                var (from, who, rolled) = open.Dequeue();
                foreach (var way in Ways)
                {
                    if (tree)
                    {
                        // Back to where this one was found: their card may have gone to somebody else since.
                        UiHarness.Context.Hall.FamilyPage.Scroll.normalizedPosition = rolled;
                        yield return null;
                        from = CardOf(who) ?? from;
                    }

                    // A push may only scroll the page: a person pushes again.
                    if (from == null) break;
                    Focus.Focus(from);
                    yield return Settle();
                    for (int push = 0; push < 12; push++)
                    {
                        bool moved = Focus.Move(way);
                        yield return Settle();
                        var to = Focus.Focused;
                        if (to != null && !Equals(Who(to), who))
                        {
                            if (seen.Add(Who(to))) open.Enqueue((to, Who(to), Rolled(tree)));
                            break;
                        }

                        if (!moved) break;
                    }
                }
            }

            var missed = asked.Where(w => !seen.Contains(w.Value) && (w.Value is string || (w.Key != null && w.Key.gameObject.activeInHierarchy)))
                .Select(w => w.Value as string ?? PathOf(w.Key.transform)).ToList();
            Debug.Log($"KeyMenu {screen}: starts on {PathOf(start.transform)}, {seen.Count} reached of {wanted.Count}");
            Assert.That(missed, Is.Empty, $"{missed.Count} of {wanted.Count} never reached from {PathOf(start.transform)}");
        }

        /// <summary>
        /// Who a control is. The family tree gives the card of somebody who left the view to the next one who comes in,
        /// so its people are known by themselves; counting cards, a run lost one of 27 when two people had shared a card.
        /// </summary>
        private static object Who(Component control)
        {
            var page = UiHarness.Context.Hall.FamilyPage;
            foreach (var person in UiHarness.Context.Progression.Bloodline.All)
            {
                if (page.NodeOf(person.Id) == control.transform) return "person " + person.Id;
                if (page.StubNode(person.Id) == control.transform) return "branch " + person.Id;
            }

            return control;
        }

        private static Component CardOf(object who)
        {
            if (!(who is string name)) return null;
            var page = UiHarness.Context.Hall.FamilyPage;
            int id = int.Parse(name.Substring(name.IndexOf(' ') + 1));
            var card = name.StartsWith("person") ? page.NodeOf(id) : page.StubNode(id);
            return card != null ? card.GetComponent<Button>() : null;
        }

        private static Vector2 Rolled(bool tree) => tree ? UiHarness.Context.Hall.FamilyPage.Scroll.normalizedPosition : Vector2.zero;

        private IEnumerator Tap(KeyCode key, float wait = 0.2f)
        {
            _keys.Tap(key);
            yield return UiHarness.Wait(wait);
        }

        /// <summary>Walks towards a control with the arrows.</summary>
        private IEnumerator WalkTo(Component target)
        {
            for (int i = 0; i < 40 && Focus.Focused != target; i++)
            {
                var from = (RectTransform)Focus.Focused.transform;
                var rect = (RectTransform)target.transform;
                Vector2 to = rect.TransformPoint(rect.rect.center) - from.TransformPoint(from.rect.center);
                yield return Mathf.Abs(to.y) > Mathf.Abs(to.x) ? Tap(to.y > 0f ? KeyCode.UpArrow : KeyCode.DownArrow, 0.15f) : Tap(to.x > 0f ? KeyCode.RightArrow : KeyCode.LeftArrow, 0.15f);
            }

            Assert.That(PathOf(Focus.Focused.transform), Is.EqualTo(PathOf(target.transform)));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator E_and_Q_walk_the_tabs_and_Escape_closes_the_sheet_on_top()
        {
            yield return Load();
            var hall = UiHarness.Context.Hall;
            Assert.That(Focus.RingShown, Is.False, "no ring before a key");
            yield return Tap(KeyCode.DownArrow);
            Assert.That(Focus.RingShown, Is.True);
            var seen = new List<HallTab> { hall.Tab };
            for (int i = 0; i < 6; i++)
            {
                yield return Tap(KeyCode.E, 0.4f);
                Assert.That(Focus.RingShown && Focus.Focused != null, Is.True, "no ring on " + hall.Tab);
                seen.Add(hall.Tab);
            }

            Assert.That(seen.Distinct().Count(), Is.EqualTo(7), string.Join(" ", seen));
            yield return Tap(KeyCode.Q, 0.4f);
            Assert.That(hall.Tab, Is.EqualTo(seen[5]));

            UiHarness.Context.Settings.Show(true, false, true, true, false);
            yield return UiHarness.Wait(0.6f);
            var tab = hall.Tab;
            yield return Tap(KeyCode.E, 0.4f);
            Assert.That(hall.Tab, Is.EqualTo(tab), "the tabs under a sheet stay where they are");
            var row = UiHarness.Find("Card/Keys").GetComponent<Button>();
            yield return WalkTo(row);
            yield return Tap(KeyCode.Return, 0.6f);
            Assert.That(UiHarness.Context.Settings.Keys.Open, Is.True, "Enter opened the Controls sheet");
            yield return UiHarness.Capture("focus/controls");
            yield return Tap(KeyCode.Escape, 0.4f);
            Assert.That(UiHarness.Context.Settings.Keys.Open, Is.False);
            Assert.That(Focus.Focused, Is.EqualTo(row), "back on the row that opened it");
            yield return Tap(KeyCode.Escape, 0.5f);
            Assert.That(UiHarness.Context.Settings.Open, Is.False);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator A_page_that_slides_in_gets_the_ring_on_its_first_control_and_a_pressed_tab_keeps_it()
        {
            yield return Load();
            var family = UiHarness.Context.Progression;
            family.ReducedMotion = false;
            Motion.Reduced = false; // the pages slide and the chips pop in
            var hall = UiHarness.Context.Hall;
            yield return Tap(KeyCode.DownArrow);
            yield return Tap(KeyCode.E, 0.7f);
            Assert.That(hall.Tab, Is.EqualTo(HallTab.Family));
            Assert.That(Focus.Focused.name, Is.EqualTo("ViewLiving"));
            yield return Tap(KeyCode.E, 0.7f);
            Assert.That(hall.Tab, Is.EqualTo(HallTab.Armory));
            var place = Focus.Focused;
            Assert.That(place.GetComponentInParent<FocusTabs>(), Is.Null, "on the page, not on the row of tabs");

            // Down to the row of tabs, along it, and Enter: the page changes and the ring stays on the tab.
            for (int i = 0; i < 40 && Focus.Focused.GetComponentInParent<FocusTabs>() == null; i++) yield return Tap(KeyCode.DownArrow, 0.12f);
            Assert.That(Focus.Focused.GetComponentInParent<FocusTabs>(), Is.Not.Null, "the arrows reach the tabs");
            var tab = Focus.Focused.GetComponentInParent<FocusTabs>().GetComponentsInChildren<Button>().First(b => b.name.Contains("Manor"));
            yield return WalkTo(tab);
            yield return Tap(KeyCode.Return, 0.8f);
            Assert.That(hall.Tab, Is.EqualTo(HallTab.Manor));
            Assert.That(Focus.Focused, Is.EqualTo(tab));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator A_switch_is_flipped_once_by_Space_and_a_key_kept_down_walks_on()
        {
            yield return Load();
            var settings = UiHarness.Context.Settings;
            settings.Show(true, false, true, true, false);
            yield return UiHarness.Wait(0.6f);
            int flips = 0;
            settings.VisualCuesChanged += _ => flips++;
            yield return Tap(KeyCode.DownArrow);
            yield return WalkTo(UiHarness.Find("Card/Visual sound cues").GetComponentInChildren<Button>());
            yield return Tap(KeyCode.Space);
            Assert.That(flips, Is.EqualTo(1));

            var before = Focus.Focused.transform.position.y;
            _keys.Hold(KeyCode.DownArrow);
            yield return UiHarness.Wait(1.35f); // nine rows down, the Online row among them
            _keys.LetGo(KeyCode.DownArrow);
            yield return null;
            Assert.That(before - Focus.Focused.transform.position.y, Is.GreaterThan(0f));
            Assert.That(Focus.Focused.name, Is.EqualTo("Close").Or.EqualTo("Reset all progress"), "it walked to the bottom");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator The_three_questions_of_the_reset_are_answered_with_keys_and_the_seal_is_held()
        {
            yield return Load();
            var settings = UiHarness.Context.Settings;
            var reset = settings.ResetAll;
            settings.Show(true, true, true, true, false);
            yield return UiHarness.Wait(0.6f);
            settings.AskResetProgress();
            yield return UiHarness.Wait(0.5f);
            yield return Tap(KeyCode.DownArrow);
            Assert.That(Focus.Focused, Is.EqualTo(reset.KeepButton.GetComponent<Button>()), "the ring starts on the safe answer");
            yield return WalkTo(reset.ResetButton.GetComponent<Button>());
            yield return Tap(KeyCode.Return, 0.6f);
            Assert.That(reset.Step, Is.EqualTo(2));
            yield return WalkTo(reset.ResetButton.GetComponent<Button>());
            yield return Tap(KeyCode.Return, 0.6f);
            Assert.That(reset.Step, Is.EqualTo(3));
            Assert.That(Focus.Focused, Is.EqualTo(reset.KeepButton.GetComponent<Button>()).Or.EqualTo(reset.Seal.GetComponentInChildren<FocusMark>()));
            yield return WalkTo(reset.Seal.GetComponentInChildren<FocusMark>());

            // Let go halfway: nothing. Held to the end: the house starts over.
            _keys.Hold(KeyCode.Space);
            yield return UiHarness.Wait(ResetProgressSheet.HoldSeconds * 0.5f);
            Assert.That(reset.HoldProgress, Is.InRange(0.1f, 0.95f));
            _keys.LetGo(KeyCode.Space);
            yield return UiHarness.Wait(0.3f);
            Assert.That(reset.HoldProgress, Is.EqualTo(0f));
            Assert.That(reset.Step, Is.EqualTo(3));
            yield return Tap(KeyCode.Escape, 0.3f);
            Assert.That(reset.Open, Is.False, "and Escape says no");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator A_lesson_card_is_read_and_closed_with_a_key_and_names_the_keys()
        {
            yield return Load();
            yield return Tap(KeyCode.DownArrow);
            var c = UiHarness.Context;
            var card = LessonCard.Create(c.Ui);
            c.Hall.StartCoroutine(card.Read(Core.Meta.LessonCatalog.For(Core.Combat.Patterns.PatternId.Strike), null));
            yield return UiHarness.Wait(0.3f);
            yield return Tap(KeyCode.Return, 0.2f);
            Assert.That(card.Showing, Is.True, "not before it could be read");
            yield return UiHarness.Wait(1f);
            yield return UiHarness.Capture("focus/lesson-keys");
            var rows = card.GetComponentsInChildren<KeyRow>();
            Assert.That(rows.All(r => r.Width > 0f), Is.True, "its keys are drawn");
            yield return Tap(KeyCode.Return, 0.7f);
            Assert.That(card.Showing, Is.False);
            Assert.That(GaliosDen.Game.Flow.GameDirector.Current.ScreenName, Is.EqualTo("Hall"), "the same Enter did not start a descent");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Nothing_changes_for_a_finger_or_a_mouse()
        {
            yield return Load();
            var rows = Object.FindObjectsByType<KeyRow>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.Always == null).ToList();
            Assert.That(rows, Is.Not.Empty);
            Assert.That(rows.All(r => r.Width == 0f), Is.True, "no keys are drawn");
            Assert.That(Focus.RingShown, Is.False);
            Assert.That(Focus.Ring.GetComponentsInChildren<Graphic>(true).Any(g => g.raycastTarget), Is.False, "the ring never takes a tap");

            yield return Tap(KeyCode.DownArrow);
            Assert.That(Focus.RingShown, Is.True);
            Assert.That(rows.All(r => r.Width > 0f || r.Signs.Length == 0), Is.True, "every hint has its keys: " + string.Join(", ", rows.Where(r => r.Width <= 0f).Select(r => PathOf(r.transform))));

            // The pointer takes over again: the ring and the keys are gone at once.
            Controls.Reset();
            yield return null;
            yield return null;
            Assert.That(Focus.RingShown, Is.False);
            Assert.That(rows.All(r => r.Width == 0f), Is.True);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator A_ring_at_rest_makes_no_garbage()
        {
            yield return Load();
            int rate = Application.targetFrameRate;
            Application.targetFrameRate = -1;
            var recorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            recorder.FilterToCurrentThread();
            var counts = new int[2];
            var frames = new List<int>(120);
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) yield return Tap(KeyCode.DownArrow, 0.5f);
                Assert.That(Focus.RingShown, Is.EqualTo(pass == 1));
                frames.Clear();
                recorder.enabled = true;
                yield return null;
                for (int i = 0; i < 120; i++)
                {
                    yield return null;
                    frames.Add(recorder.sampleBlockCount);
                }

                recorder.enabled = false;
                frames.Sort();
                counts[pass] = frames[60];
            }

            Application.targetFrameRate = rate;
            Debug.Log($"KeyMenu garbage: {counts[0]} pieces a frame without the ring, {counts[1]} with it");
            Assert.That(counts[1] - counts[0], Is.LessThanOrEqualTo(4));
        }

        /// <summary>Pictures of everything that names a key, for the eye: small, tall and full size, in the language asked for.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Gallery_of_hints([Values(1328, 1688, 1920)] int height, [Values] bool pad)
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the pictures.");
            var hand = new FakePad();
            if (pad) Controls.Pad = hand;
            yield return Load();
            yield return UiHarness.Resolution(height == 1920 ? 1080 : 780, height);
            string end = $"-{height}-{(pad ? "pad" : "keys")}-{Core.Locale.Loc.Language}";
            var c = UiHarness.Context;
            IEnumerator Wake()
            {
                if (pad) hand.Tap(PadButton.DpadDown);
                else _keys.Tap(KeyCode.DownArrow);
                yield return UiHarness.Wait(0.3f);
            }

            yield return Wake();
            c.Settings.Show(true, false, true, true, false);
            yield return UiHarness.Wait(0.6f);
            yield return UiHarness.Capture("hints/settings" + end);
            c.Settings.Keys.Show();
            yield return UiHarness.Wait(0.6f);
            yield return UiHarness.Capture("hints/controls" + end);
            c.Settings.Keys.Close();
            c.Settings.Close();
            var card = LessonCard.Create(c.Ui);
            c.Hall.StartCoroutine(card.Read(Core.Meta.LessonCatalog.For(Core.Combat.Patterns.PatternId.WeakSpot), null));
            yield return UiHarness.Wait(1.2f);
            yield return UiHarness.Capture("hints/lesson" + end);
            _keys.Tap(KeyCode.Return);
            yield return UiHarness.Wait(0.6f);
            yield return UiShot.Open("codex");
            Assert.That(c.Hall.CodexPage.OpenEntry("lesson:attack:Strike"), Is.True);
            yield return UiHarness.Wait(1.2f);
            yield return Wake();
            yield return UiHarness.Capture("hints/codex" + end);
            c.Credits.Show(c.Progression, Core.Meta.CreditsKind.Replay);
            yield return UiHarness.Wait(2.5f);
            yield return Wake();
            yield return UiHarness.Capture("hints/credits" + end);
            c.Credits.Close();
            yield return UiHarness.Wait(0.5f);
            yield return UiShot.Open("pause");
            yield return Wake();
            yield return UiHarness.Capture("hints/pause" + end);
        }

        private static string PathOf(Transform t) =>
            t == null ? "nothing" : (t.parent != null && t.parent.parent != null ? t.parent.parent.name + "/" : "") + (t.parent != null ? t.parent.name + "/" : "") + t.name;
    }
}
