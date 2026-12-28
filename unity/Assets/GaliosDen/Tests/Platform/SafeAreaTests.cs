using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Platform.Tests
{
    /// <summary>The notch, the Dynamic Island, the home indicator and Android's cutouts, on screens the editor does not have.</summary>
    public sealed class SafeAreaTests
    {
        // An iPhone 15 Pro: 1179 x 2556 pixels at 3 pixels a point, 59 points lost at the top and 34 at the bottom.
        private static readonly Vector2 Phone = new Vector2(1179f, 2556f);
        private static readonly Rect PhoneSafe = SafeArea.FromInsets(Phone, 3f, 59f, 34f);

        private GameObject _screen;

        [TearDown]
        public void TearDown()
        {
            SafeArea.Reset();
            if (_screen != null) Object.DestroyImmediate(_screen);
        }

        /// <summary>A stand-in for the canvas: a rect of the screen's size in pixels.</summary>
        private RectTransform Screen(Vector2 size)
        {
            _screen = new GameObject("Screen", typeof(RectTransform));
            var rt = (RectTransform)_screen.transform;
            rt.sizeDelta = size;
            return rt;
        }

        private static Rect In(RectTransform space, RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 min = space.InverseTransformPoint(corners[0]);
            Vector2 max = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        [Test]
        public void Insets_in_points_become_a_pixel_rectangle()
        {
            Assert.That(PhoneSafe.xMin, Is.EqualTo(0f));
            Assert.That(PhoneSafe.yMin, Is.EqualTo(102f));
            Assert.That(PhoneSafe.width, Is.EqualTo(1179f));
            Assert.That(PhoneSafe.yMax, Is.EqualTo(2556f - 177f));
        }

        [Test]
        public void A_screen_without_cutouts_is_used_whole()
        {
            SafeArea.Anchors(new Rect(0, 0, 1080, 1920), new Vector2(1080, 1920), out var min, out var max);
            Assert.That(min, Is.EqualTo(Vector2.zero));
            Assert.That(max, Is.EqualTo(Vector2.one));
        }

        [Test]
        public void The_notch_and_the_home_indicator_move_the_anchors_in()
        {
            SafeArea.Anchors(PhoneSafe, Phone, out var min, out var max);
            Assert.That(min.x, Is.EqualTo(0f));
            Assert.That(max.x, Is.EqualTo(1f));
            Assert.That(min.y * Phone.y, Is.EqualTo(102f).Within(0.01f));
            Assert.That((1f - max.y) * Phone.y, Is.EqualTo(177f).Within(0.01f));
        }

        [Test]
        public void A_side_cutout_moves_the_side_anchors()
        {
            var screen = new Vector2(1080f, 2400f);
            SafeArea.Anchors(SafeArea.FromInsets(screen, 1f, 0f, 0f, 90f, 30f), screen, out var min, out var max);
            Assert.That(min.x * screen.x, Is.EqualTo(90f).Within(0.01f));
            Assert.That((1f - max.x) * screen.x, Is.EqualTo(30f).Within(0.01f));
            Assert.That(min.y, Is.EqualTo(0f));
            Assert.That(max.y, Is.EqualTo(1f));
        }

        [Test]
        public void A_senseless_reading_never_folds_the_interface_away()
        {
            var rects = new[]
            {
                new Rect(0, 0, 0, 0),
                new Rect(0, 0, -50, 2000),
                new Rect(5000, 5000, 100, 100),
            };
            foreach (var rect in rects)
            {
                SafeArea.Anchors(rect, Phone, out var min, out var max);
                Assert.That(min, Is.EqualTo(Vector2.zero), rect.ToString());
                Assert.That(max, Is.EqualTo(Vector2.one), rect.ToString());
            }

            SafeArea.Anchors(PhoneSafe, Vector2.zero, out var a, out var b);
            Assert.That(a, Is.EqualTo(Vector2.zero));
            Assert.That(b, Is.EqualTo(Vector2.one));
        }

        [Test]
        public void A_fitted_root_keeps_its_edges_out_of_the_cutouts()
        {
            var screen = Screen(Phone);
            SafeArea.Simulate(Phone, PhoneSafe);
            var root = UiKit.Stretch(screen, "HUD");
            SafeAreaFitter.Fit(root);

            // The pause button's place on the HUD (top left) and a potion's (bottom left).
            var pause = UiKit.Rect(root, "Pause", new Vector2(0, 1), new Vector2(86, -90), new Vector2(112, 112));
            var potion = UiKit.Rect(root, "Potion", new Vector2(0, 0), new Vector2(150, 148), new Vector2(150, 190));

            var whole = In(screen, screen);
            Assert.That(In(screen, root).yMax, Is.EqualTo(whole.yMax - 177f).Within(0.01f));
            Assert.That(In(screen, root).yMin, Is.EqualTo(whole.yMin + 102f).Within(0.01f));
            Assert.That(In(screen, pause).yMax, Is.LessThan(whole.yMax - 177f));
            Assert.That(In(screen, potion).yMin, Is.GreaterThan(whole.yMin + 102f));
        }

        [Test]
        public void Backgrounds_still_reach_the_edges_of_the_glass()
        {
            var screen = Screen(Phone);
            SafeArea.Simulate(Phone, PhoneSafe);
            var root = UiKit.Stretch(screen, "Hall");
            SafeAreaFitter.Fit(root);
            var scrim = SafeArea.BleedOut(UiKit.Stretch(root, "Scrim"));
            var top = SafeArea.EdgeCap(root, "TopCap", true, Color.black).rectTransform;
            var bottom = SafeArea.EdgeCap(root, "BottomCap", false, Color.black).rectTransform;

            var whole = In(screen, screen);
            var covered = In(screen, scrim);
            Assert.That(covered.xMin <= whole.xMin && covered.xMax >= whole.xMax && covered.yMin <= whole.yMin && covered.yMax >= whole.yMax, Is.True);

            // Each cap starts where the fitted root ends and runs past the screen's own edge.
            var safe = In(screen, root);
            Assert.That(In(screen, top).yMin, Is.EqualTo(safe.yMax).Within(0.01f));
            Assert.That(In(screen, top).yMax, Is.GreaterThanOrEqualTo(whole.yMax));
            Assert.That(In(screen, bottom).yMax, Is.EqualTo(safe.yMin).Within(0.01f));
            Assert.That(In(screen, bottom).yMin, Is.LessThanOrEqualTo(whole.yMin));
        }

        [Test]
        public void The_fitter_follows_a_screen_that_changes()
        {
            var screen = Screen(Phone);
            var root = UiKit.Stretch(screen, "Root");
            SafeArea.Simulate(Phone, new Rect(0, 0, Phone.x, Phone.y));
            var fitter = SafeAreaFitter.Fit(root);
            Assert.That(root.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(root.anchorMax, Is.EqualTo(Vector2.one));

            SafeArea.Simulate(Phone, PhoneSafe);
            fitter.Apply();
            Assert.That(root.anchorMax.y, Is.LessThan(1f));
            Assert.That(root.offsetMin, Is.EqualTo(Vector2.zero));
            Assert.That(root.offsetMax, Is.EqualTo(Vector2.zero));

            SafeArea.Reset();
            fitter.Apply();
            Assert.That(SafeAreaFitter.Fit(root), Is.SameAs(fitter));
        }

        // ---------- Any window: the interface's column ----------

        [TestCase(390, 844, 0f, 390f)]
        [TestCase(1080, 1920, 0f, 1080f)]
        [TestCase(390, 664, 8.25f, 373.5f)]
        [TestCase(1024, 768, 296f, 432f)]
        [TestCase(1440, 900, 466.875f, 506.25f)]
        [TestCase(2560, 1080, 976.25f, 607.5f)]
        public void The_interface_keeps_a_column_no_wider_than_a_phone(int width, int height, float left, float column)
        {
            var screen = new Vector2(width, height);
            var rect = SafeArea.Column(new Rect(0, 0, width, height), screen);
            Assert.That(rect.width, Is.EqualTo(column).Within(0.01f));
            Assert.That(rect.x, Is.EqualTo(left).Within(0.01f), "the column stands in the middle");
            Assert.That(rect.height, Is.EqualTo(height), "the column uses the whole height");

            // Its width is the 1080 units every screen is laid out for, whatever the window.
            SafeArea.Fit(new Rect(0, 0, width, height), screen, out float match, out var reference);
            float scale = match < 0.5f ? width / reference.x : height / reference.y;
            Assert.That(rect.width / scale, Is.EqualTo(1080f).Within(0.5f));
        }

        [TestCase(390, 844, 0f)]
        [TestCase(768, 1024, 0f)]
        [TestCase(1024, 768, 0.5f)]
        [TestCase(1440, 900, 0.5f)]
        [TestCase(2560, 1080, 0.6f)]
        [TestCase(3840, 1080, 0.3f)]
        public void The_halls_column_steps_aside_where_the_window_has_room(int width, int height, float open)
        {
            var screen = new Vector2(width, height);
            var whole = new Rect(0, 0, width, height);
            var column = SafeArea.Column(whole, screen);
            var aside = SafeArea.Aside(whole, screen);
            Assert.That(aside.size, Is.EqualTo(column.size), "the same column, elsewhere");
            if (open <= 0f)
            {
                Assert.That(aside, Is.EqualTo(column), "a phone and a tablet held upright keep it in the middle");
                return;
            }

            Assert.That(aside.xMax, Is.LessThan(width), "it stands off the window's edge");
            float left = Mathf.Max(0f, (width - height * SideShade.WidestWorld) * 0.5f);
            Assert.That((aside.xMin - left) / width, Is.GreaterThan(open), "too little of the scene is in the open");
            SafeArea.Open(width / (float)height, out float middle, out float shape);
            Assert.That((middle + 1f) * 0.5f * width, Is.EqualTo((left + aside.xMin) * 0.5f).Within(0.5f), "the middle of the open ground");
            Assert.That(shape, Is.EqualTo((aside.xMin - left) / height).Within(0.001f));

            // The Hall's dark bands and bar still cross the whole window from there.
            float unit = height / 1920f;
            Assert.That(SafeArea.SideBleed * unit, Is.GreaterThanOrEqualTo(aside.xMin));
        }

        [Test]
        public void A_cutout_at_the_side_pushes_the_column_only_when_it_is_in_the_way()
        {
            var screen = new Vector2(2400f, 1080f);
            var wide = SafeArea.Column(SafeArea.FromInsets(screen, 1f, 0f, 0f, 120f), screen);
            Assert.That(wide.center.x, Is.EqualTo(1200f).Within(0.01f), "a cutout far from the column leaves it in the middle");
            var narrow = new Vector2(700f, 1080f);
            var pushed = SafeArea.Column(SafeArea.FromInsets(narrow, 1f, 0f, 0f, 90f), narrow);
            Assert.That(pushed.xMin, Is.GreaterThanOrEqualTo(90f), "the column runs under the cutout");
            Assert.That(pushed.xMax, Is.LessThanOrEqualTo(700f));
        }

        [Test]
        public void A_fitted_root_is_the_column_and_its_dark_sheets_cover_the_window()
        {
            var window = new Vector2(1440f, 900f);
            var screen = Screen(window);
            SafeArea.Simulate(window, new Rect(0, 0, 1440, 900));
            var root = UiKit.Stretch(screen, "HUD");
            SafeAreaFitter.Fit(root);
            var scrim = SafeArea.BleedOut(UiKit.Stretch(root, "Scrim"));
            var whole = In(screen, screen);
            var column = In(screen, root);
            Assert.That(column.width, Is.EqualTo(506.25f).Within(0.01f));
            Assert.That(column.center.x, Is.EqualTo(whole.center.x).Within(0.01f));
            var covered = In(screen, scrim);
            Assert.That(covered.xMin <= whole.xMin && covered.xMax >= whole.xMax && covered.yMin <= whole.yMin && covered.yMax >= whole.yMax, Is.True, "a sheet's dark leaves the sides lit");
        }

        [Test]
        public void Only_a_phone_on_its_side_is_asked_to_stand_up()
        {
            // The page's height in its own pixels, on touch screens and on computers.
            Assert.That(SidewaysCard.IsSideways(true, new Vector2(2532f, 1170f), 390f), Is.True, "an iPhone on its side");
            Assert.That(SidewaysCard.IsSideways(true, new Vector2(1866f, 824f), 338f), Is.True, "a phone with the browser's bars on");
            Assert.That(SidewaysCard.IsSideways(true, new Vector2(1170f, 2532f), 844f), Is.False, "a phone held upright");
            Assert.That(SidewaysCard.IsSideways(true, new Vector2(2048f, 1536f), 768f), Is.False, "a tablet on its side");
            Assert.That(SidewaysCard.IsSideways(true, new Vector2(1024f, 552f), 552f), Is.False, "a small tablet with the browser's bars on");
            Assert.That(SidewaysCard.IsSideways(false, new Vector2(900f, 400f), 400f), Is.False, "a low window on a computer");
            Assert.That(SidewaysCard.IsSideways(true, new Vector2(900f, 400f), 0f), Is.False, "a page that gives no height");
        }

        [Test]
        public void Without_cutouts_the_scaler_follows_the_plain_portrait_rule()
        {
            // Tall phone: match width. Wide window: match height. Either way the reference stays 1080 x 1920.
            SafeArea.Fit(new Rect(0, 0, 1080, 2400), new Vector2(1080, 2400), out float tall, out var tallReference);
            Assert.That(tall, Is.EqualTo(0f));
            Assert.That(tallReference, Is.EqualTo(new Vector2(1080, 1920)));

            SafeArea.Fit(new Rect(0, 0, 1920, 1080), new Vector2(1920, 1080), out float wide, out var wideReference);
            Assert.That(wide, Is.EqualTo(1f));
            Assert.That(wideReference, Is.EqualTo(new Vector2(1080, 1920)));

            SafeArea.Fit(new Rect(0, 0, 1080, 1920), new Vector2(1080, 1920), out float exact, out var exactReference);
            Assert.That(exact, Is.EqualTo(1f));
            Assert.That(exactReference, Is.EqualTo(new Vector2(1080, 1920)));
        }

        [Test]
        public void A_tall_phone_keeps_its_width_and_has_room_for_the_layout_between_the_cutouts()
        {
            SafeArea.Fit(PhoneSafe, Phone, out float match, out var reference);
            Assert.That(match, Is.EqualTo(0f));
            Assert.That(reference.x, Is.EqualTo(1080f).Within(0.01f));
            // Canvas units per pixel when matching width, then the safe height in canvas units.
            float unitsPerPixel = reference.x / Phone.x;
            Assert.That(PhoneSafe.height * unitsPerPixel, Is.GreaterThanOrEqualTo(1920f));
        }

        [Test]
        public void A_short_screen_with_a_cutout_shrinks_the_layout_to_fit_under_it()
        {
            // 9:16 with 80 pixels of cutout: the safe area is wider than 9:16, so height is matched and it gets all 1920 units.
            var screen = new Vector2(1080f, 1920f);
            var safe = SafeArea.FromInsets(screen, 1f, 80f, 0f);
            SafeArea.Fit(safe, screen, out float match, out var reference);
            Assert.That(match, Is.EqualTo(1f));
            float unitsPerPixel = reference.y / screen.y;
            Assert.That(safe.height * unitsPerPixel, Is.EqualTo(1920f).Within(0.01f));
            Assert.That(screen.x * unitsPerPixel, Is.GreaterThanOrEqualTo(1080f));
        }

        [Test]
        public void An_ipad_fits_the_layout_between_its_bars()
        {
            // 2048 x 2732 at 2 pixels a point, 24 points at the top and 20 at the bottom.
            var screen = new Vector2(2048f, 2732f);
            var safe = SafeArea.FromInsets(screen, 2f, 24f, 20f);
            SafeArea.Fit(safe, screen, out float match, out var reference);
            Assert.That(match, Is.EqualTo(1f));
            Assert.That(safe.height * reference.y / screen.y, Is.EqualTo(1920f).Within(0.01f));
        }
    }
}
