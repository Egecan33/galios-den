using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The photographs (unity/DESIGN.md, "Photographs"): one capped atlas for every screen, held while seen and given
    /// up oldest first, nothing taken while a fight runs, and a drawn stand-in wherever a picture is not there yet.
    /// </summary>
    public sealed class PhotoTests
    {
        /// <summary>What every cache of pictures may take on a phone, in bytes.</summary>
        private const long PhoneBudget = 24L * 1024 * 1024;

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _made) if (go != null) UnityEngine.Object.Destroy(go);
            _made.Clear();
            UiHarness.Teardown();
        }

        // ---------- Keys ----------

        [Test]
        public void A_key_holds_everything_that_changes_the_picture()
        {
            var look = new Look(1, 2, 3, 1, 2, 4);
            var knight = PhotoGallery.Somebody(HeroClassId.Knight, look);
            ulong plain = PhotoSubject.Face(knight).Key;
            Assert.That(PhotoSubject.Face(PhotoGallery.Somebody(HeroClassId.Knight, look)).Key, Is.EqualTo(plain), "two heirs who look alike share a photograph");
            Assert.That(PhotoSubject.Face(knight, true).Key, Is.Not.EqualTo(plain), "the large picture is another one");
            Assert.That(PhotoSubject.Face(PhotoGallery.Somebody(HeroClassId.Bard, look)).Key, Is.Not.EqualTo(plain), "class");
            Assert.That(PhotoSubject.Face(PhotoGallery.Somebody(HeroClassId.Knight, look, GeneId.OldSoul)).Key, Is.Not.EqualTo(plain), "genes");
            var looks = new[] { new Look(2, 2, 3, 1, 2, 4), new Look(1, 3, 3, 1, 2, 4), new Look(1, 2, 4, 1, 2, 4), new Look(1, 2, 3, 2, 2, 4), new Look(1, 2, 3, 1, 3, 4), new Look(1, 2, 3, 1, 2, 5) };
            var keys = looks.Select(l => PhotoSubject.Face(PhotoGallery.Somebody(HeroClassId.Knight, l)).Key).Append(plain).ToList();
            Assert.That(keys.Distinct().Count(), Is.EqualTo(keys.Count), "every part of a look changes the picture");

            HouseStyle.Preview(CosmeticCatalog.All.First(c => c.Kind == CosmeticKind.Cloak && c != CosmeticCatalog.StarterOf(CosmeticKind.Cloak)));
            try
            {
                Assert.That(PhotoSubject.Face(knight).Key, Is.Not.EqualTo(plain), "the wardrobe's cloak is on every heir's shoulders");
            }
            finally
            {
                HouseStyle.EndPreview();
            }

            var axe = new GearLook(GearSlot.Weapon, "axe", GearRarity.Rare);
            var others = new[]
            {
                axe, new GearLook(GearSlot.Weapon, "axe", GearRarity.Epic), new GearLook(GearSlot.Weapon, "axe", GearRarity.Rare, true),
                new GearLook(GearSlot.Weapon, "axe", GearRarity.Rare, false, 1), new GearLook(GearSlot.Weapon, "axe", GearRarity.Rare, false, 0, true), new GearLook(GearSlot.Weapon, "sword", GearRarity.Rare),
            };
            Assert.That(others.Select(g => PhotoSubject.Of(g).Key).Distinct().Count(), Is.EqualTo(others.Length), "rarity, wear, material and shine each change the picture");
        }

        // ---------- The atlas ----------

        [UnityTest]
        public IEnumerator The_atlas_stays_in_a_phones_budget_and_gives_up_what_was_seen_longest_ago()
        {
            yield return Hall();
            var photos = CodexPhotos.Shared;
            photos.Release();
            int cells = CodexPhotos.MaxPages * CodexPhotos.Columns * CodexPhotos.Rows;
            Assert.That(CodexPhotos.MaxPages * CodexPhotos.PageBytes, Is.LessThan(PhoneBudget - 6L * 1024 * 1024), "the pages leave no room for a live photo");

            var faces = Faces(cells + 40).ToList();
            var first = photos.Request(faces[0]);
            photos.Flush();
            var held = View();
            held.Show(faces[1]);
            photos.Flush();
            Assert.That(held.Arrived, Is.True);
            var heldTexture = held.Image.texture;
            var heldUv = held.Image.uvRect;
            foreach (var face in faces.Skip(2)) photos.Request(face);
            photos.Flush();

            Assert.That(photos.Pages, Is.LessThanOrEqualTo(CodexPhotos.MaxPages));
            Assert.That(photos.CellsInUse, Is.LessThanOrEqualTo(cells));
            Assert.That(photos.Bytes, Is.LessThan(PhoneBudget));
            Assert.That(photos.Request(faces[0]), Is.Not.SameAs(first), "the oldest picture nobody shows should have gone first");
            Assert.That(held.Arrived, Is.True, "a picture on screen was taken away");
            Assert.That(held.Image.texture, Is.SameAs(heldTexture));
            Assert.That(held.Image.uvRect, Is.EqualTo(heldUv));
        }

        [UnityTest]
        public IEnumerator With_every_cell_on_screen_a_new_view_waits_with_its_stand_in()
        {
            yield return Hall();
            var photos = CodexPhotos.Shared;
            photos.Release();
            var ui = UiHarness.Context.Ui;
            // Large pictures fill the atlas four cells at a time.
            int blocks = CodexPhotos.MaxPages * CodexPhotos.Columns * CodexPhotos.Rows / 4;
            var faces = Faces(blocks + 1).Select(f => f.Sized(true)).ToList();
            var views = faces.Select(face =>
            {
                var view = View();
                view.Show(face);
                return view;
            }).ToList();
            photos.Flush();
            var shown = views.Where(v => v.Arrived).ToList();
            var waiting = views.Where(v => !v.Arrived).ToList();
            Assert.That(shown.Count, Is.LessThanOrEqualTo(blocks));
            Assert.That(waiting.Count, Is.GreaterThan(0), "more pictures than cells");
            Assert.That(photos.Bytes, Is.LessThan(PhoneBudget));
            foreach (var view in waiting) Assert.That(view.Ready, Is.False);

            foreach (var view in shown.Take(waiting.Count + 1)) view.Clear();
            photos.Flush();
            Assert.That(waiting.All(v => v.Arrived), Is.True, "a cell came free and the waiting view did not get it");
            Assert.That(ui, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator A_view_holds_its_picture_only_while_it_can_be_seen()
        {
            yield return Hall();
            var photos = CodexPhotos.Shared;
            var parent = Layer();
            var window = UiKit.Rect(parent, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 300f));
            window.gameObject.AddComponent<RectMask2D>();
            var list = UiKit.Rect(window, "List", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 3000f));
            var faces = Faces(2).ToList();
            var near = PhotoView.Create(list, "Near", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            var far = PhotoView.Create(list, "Far", new Vector2(0.5f, 0.5f), new Vector2(0f, 1200f), new Vector2(100f, 100f));
            near.Show(faces[0]);
            far.Show(faces[1]);
            yield return null;
            yield return null;
            yield return null;
            Assert.That(photos.Request(faces[0]).Holds, Is.EqualTo(1));
            Assert.That(photos.Request(faces[1]).Holds, Is.EqualTo(0), "a row scrolled out of its list holds a picture");

            list.anchoredPosition = new Vector2(0f, -1200f);
            yield return null;
            yield return null;
            photos.Flush();
            Assert.That(photos.Request(faces[0]).Holds, Is.EqualTo(0));
            Assert.That(photos.Request(faces[1]).Holds, Is.EqualTo(1));
            Assert.That(far.Arrived, Is.True);

            parent.gameObject.SetActive(false);
            Assert.That(photos.Request(faces[1]).Holds, Is.EqualTo(0), "a closed screen holds a picture");
            parent.gameObject.SetActive(true);
            Assert.That(far.Arrived, Is.True, "a screen opened again asked for a picture that was still there");
        }

        [UnityTest]
        public IEnumerator Lost_pages_are_photographed_again()
        {
            yield return Hall();
            var photos = CodexPhotos.Shared;
            var view = View();
            view.Show(Faces(1).First());
            photos.Flush();
            Assert.That(view.Arrived, Is.True);
            // What a browser does when it takes the graphics context away.
            foreach (var page in Resources.FindObjectsOfTypeAll<RenderTexture>().Where(t => t.name.StartsWith("CodexPhotos"))) page.Release();
            yield return null;
            Assert.That(view.Ready, Is.False, "an empty page is shown as a picture");
            photos.Flush();
            Assert.That(view.Arrived, Is.True);
        }

        // ---------- Portraits ----------

        [UnityTest]
        public IEnumerator Every_face_of_a_big_house_becomes_a_photograph()
        {
            yield return UiHarness.Load(family => BigHouse.Grow(family, 8, 8));
            yield return UiHarness.Resolution(780, 1688);
            var hall = UiHarness.Context.Hall;
            hall.Select(HallTab.Family);
            yield return null;
            var portraits = hall.FamilyPage.GetComponentsInChildren<Portrait>(false).Where(p => p.Photo != null && !p.Photo.Subject.IsNone).ToList();
            Assert.That(portraits.Count, Is.GreaterThan(4));
            Assert.That(portraits.Any(p => !p.Photo.Ready), Is.True, "every photograph in the first frame: that frame was a long one");
            foreach (var portrait in portraits.Where(p => !p.Photo.Ready))
                Assert.That(Head(portrait).canvasRenderer.GetAlpha(), Is.EqualTo(1f), "no drawn face while the photograph is taken");

            CodexPhotos.Shared.Flush();
            yield return UiHarness.Wait(0.4f);
            // The page may have panned to the heir and rebound its nodes meanwhile.
            CodexPhotos.Shared.Flush();
            yield return UiHarness.Wait(0.4f);
            portraits = hall.FamilyPage.GetComponentsInChildren<Portrait>(false).Where(p => p.Photo != null && !p.Photo.Image.canvasRenderer.cull && !p.Photo.Subject.IsNone).ToList();
            Assert.That(portraits.Count, Is.GreaterThan(4));
            foreach (var portrait in portraits)
            {
                Assert.That(portrait.Photo.Ready, Is.True, "a face of the tree is not a photograph");
                Assert.That(Head(portrait).canvasRenderer.GetAlpha(), Is.EqualTo(0f), "the drawn face is still under the photograph");
            }
        }

        private static Image Head(Portrait portrait) => portrait.transform.Find("Head").GetComponent<Image>();

        // ---------- Fights ----------

        [UnityTest, Timeout(120000)]
        public IEnumerator Nothing_is_photographed_while_a_fight_runs()
        {
            yield return Hall(family => ArmoryTests.Stock(family, 500));
            var photos = CodexPhotos.Shared;
            var hall = UiHarness.Context.Hall;
            hall.Select(HallTab.Family);
            yield return UiHarness.Wait(0.5f);
            photos.Flush();
            Assert.That(photos.Pages, Is.GreaterThan(0));

            hall.Select(HallTab.Descend);
            yield return UiHarness.Wait(0.4f);
            // The Hall asks who goes down first, and then for the word to go.
            var director = GameDirector.Current;
            float until = Time.realtimeSinceStartup + 40f;
            while (Time.realtimeSinceStartup < until && !CodexPhotos.Busy())
            {
                if (director.ScreenName == "Picker") UiHarness.Context.Picker.Choose();
                else if (director.ScreenName == "Hall" && director.Run == null) hall.PressDescend();
                float next = Time.realtimeSinceStartup + 0.5f;
                while (Time.realtimeSinceStartup < next && !CodexPhotos.Busy()) yield return null;
            }

            Assert.That(CodexPhotos.Busy(), Is.True, "no fight began: " + director.ScreenName + ", " + (director.Run != null ? director.Run.Phase.ToString() : "no run")
                + ", the button " + (hall.DescendPage.DescendButton.Locked ? "locked" : "free"));
            yield return null;
            yield return null;
            int taken = photos.Taken;
            Assert.That(photos.Pages, Is.EqualTo(0), "the Hall's pictures are still in memory in the den");

            // A view that asks during the fight waits for its end.
            var view = View();
            view.Show(Faces(3).Last());
            for (int i = 0; i < 90 && CodexPhotos.Busy(); i++)
            {
                yield return null;
                if (!CodexPhotos.Busy()) break;
                Assert.That(photos.Taken, Is.EqualTo(taken), "a photograph was taken during a fight");
                Assert.That(view.Ready, Is.False);
            }

            CodexPhotos.Busy = () => false;
            yield return UiHarness.Wait(0.6f);
            Assert.That(view.Ready, Is.True, "the photograph asked for in the fight never came");
        }

        [UnityTest]
        public IEnumerator Warming_up_leaves_the_face_and_nothing_running()
        {
            yield return Hall();
            var photos = CodexPhotos.Shared;
            var heir = PhotoGallery.Somebody(HeroClassId.Bard, new Look(5, 4, 3, 2, 1, 0));
            photos.WarmUp(heir, true);
            Assert.That(photos.Request(PhotoSubject.Face(heir, true)).Ready, Is.True);
            Assert.That(photos.Pending, Is.EqualTo(0));
            Assert.That(photos.LiveTexture, Is.Null);
            int taken = photos.Taken;
            photos.WarmUp(heir, true);
            Assert.That(photos.Taken, Is.EqualTo(taken), "the second time there is nothing left to warm");
        }

        // ---------- Helpers ----------

        private static IEnumerator Hall(Action<Progression> prepare = null)
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                prepare?.Invoke(family);
            });
            float until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            CodexPhotos.Shared.Flush();
        }

        private RectTransform Layer()
        {
            var layer = UiKit.Rect(UiHarness.Context.Ui.Overlay, "PhotoTests", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 900f));
            _made.Add(layer.gameObject);
            return layer;
        }

        private PhotoView View() => PhotoView.Create(Layer(), "View", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));

        private static IEnumerable<PhotoSubject> Faces(int count)
        {
            for (int i = 0; i < count; i++)
                yield return PhotoSubject.Face(PhotoGallery.Somebody((HeroClassId)(i % 5), new Look(i % 8, i / 8 % 8, i / 64 % 6, 0, i / 5 % 5, 0)));
        }
    }
}
