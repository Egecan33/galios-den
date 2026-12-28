using System;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The part of the screen clear of the notch, the Dynamic Island, the home
    /// indicator and Android's cutouts. Screens read it through here, so a
    /// test (or the editor) can pretend to be any phone with
    /// <see cref="Simulate"/>. In the web build and on desktop it is the
    /// whole screen.
    /// On a window wider than a phone the interface keeps to the
    /// <see cref="Column"/>: the 9:16 strip in the middle it was drawn for,
    /// while the world and every backdrop fill the whole window.
    /// </summary>
    public static class SafeArea
    {
        /// <summary>
        /// How far, in canvas units, a background reaches past a fitted root.
        /// More than any phone's inset (an iPhone's notch is about 160 units
        /// of the 1080 wide canvas), so scrims and edge shades still cover
        /// the glass under the cutouts.
        /// </summary>
        public const float Bleed = 400f;

        /// <summary>
        /// The same to the left and right: from the interface's column to the
        /// edges of any window (a 32:9 screen is 6830 units wide, 2880 of them
        /// on each side of the column, and some 4080 to the left of one that
        /// stands <see cref="Aside"/>).
        /// </summary>
        public const float SideBleed = 4400f;

        /// <summary>The width of a centred band that crosses the whole of any window, for the shades along the top and bottom edges.</summary>
        public const float Across = 1080f + 2f * SideBleed;

        /// <summary>The widest the interface gets, as width over height. Wider windows show the world beside it.</summary>
        public const float ColumnAspect = ReferenceWidth / ReferenceHeight;

        private const float ReferenceWidth = 1080f;
        private const float ReferenceHeight = 1920f;

        private static Func<Vector2> _screen;
        private static Func<Rect> _rect;

        /// <summary>Pretends the screen has this size and safe rectangle, both in pixels with the origin at the bottom left.</summary>
        public static void Simulate(Vector2 screen, Rect safe)
        {
            _screen = () => screen;
            _rect = () => safe;
        }

        /// <summary>Back to the real device.</summary>
        public static void Reset()
        {
            _screen = null;
            _rect = null;
        }

        /// <summary>The safe rectangle and the screen it belongs to, in pixels.</summary>
        public static Rect Read(out Vector2 screen)
        {
            if (_rect != null && _screen != null)
            {
                screen = _screen();
                return _rect();
            }

            screen = new Vector2(Screen.width, Screen.height);
            return Screen.safeArea;
        }

        /// <summary>
        /// The same for one canvas: a canvas that draws into a texture (the
        /// galleries and layout tests) has the texture for its whole screen,
        /// with no cutouts.
        /// </summary>
        public static Rect Read(Canvas canvas, out Vector2 screen)
        {
            var camera = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera ? canvas.worldCamera : null;
            var texture = camera != null ? camera.targetTexture : null;
            if (texture == null) return Read(out screen);
            screen = new Vector2(texture.width, texture.height);
            return new Rect(0f, 0f, screen.x, screen.y);
        }

        /// <summary>
        /// The part of the safe rectangle the interface lives in: all of it on
        /// a screen up to 9:16, else a 9:16 column in the middle of the
        /// screen (moved over only when a cutout at one side is in the way).
        /// </summary>
        public static Rect Column(Rect safe, Vector2 screen)
        {
            if (screen.x <= 0f || screen.y <= 0f) return safe;
            if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, screen.x, screen.y);
            float width = safe.height * ColumnAspect;
            // Half a pixel is rounding, not room beside the interface.
            if (safe.width <= width + 0.5f) return safe;
            float x = Mathf.Clamp((screen.x - width) * 0.5f, safe.xMin, safe.xMax - width);
            return new Rect(x, safe.y, width, safe.height);
        }

        /// <summary>Width over height from which the Hall's column steps aside for the scene (a tablet on its side is 1.33).</summary>
        public const float AsideAspect = 1.25f;

        /// <summary>
        /// The Hall's column: the same 9:16 strip, but in a window with room
        /// beside it at the right hand, a little off the edge, so the den, the
        /// fire and the heir stand in the open and not behind the cards.
        /// </summary>
        public static Rect Aside(Rect safe, Vector2 screen)
        {
            var column = Column(safe, screen);
            if (screen.y <= 0f || screen.x / screen.y < AsideAspect) return column;
            // Past 21:9 the world itself ends in the dark (SideShade): the column stays with it.
            float seen = Mathf.Min(screen.x, screen.y * SideShade.WidestWorld);
            float right = (screen.x + seen) * 0.5f - (seen - column.width) * 0.12f;
            column.x = Mathf.Clamp(right - column.width, column.x, Mathf.Max(column.x, safe.xMax - column.width));
            return column;
        }

        /// <summary>
        /// The ground left open beside the Hall's column, on a window of this
        /// shape: its middle from the window's middle (-1 at the left edge, 0
        /// in the middle) and its own width over height.
        /// </summary>
        public static void Open(float aspect, out float middle, out float shape)
        {
            var screen = new Vector2(aspect, 1f);
            float left = (aspect - Mathf.Min(aspect, SideShade.WidestWorld)) * 0.5f;
            float right = Aside(new Rect(0f, 0f, aspect, 1f), screen).xMin;
            shape = Mathf.Max(0.01f, right - left);
            middle = (left + right) / aspect - 1f;
        }

        /// <summary>
        /// A screen of <paramref name="screen"/> pixels whose safe rectangle
        /// is inset by these amounts, given in points at <paramref name="scale"/>
        /// pixels per point (how Apple's and Android's tables list them).
        /// </summary>
        public static Rect FromInsets(Vector2 screen, float scale, float top, float bottom, float left = 0f, float right = 0f) =>
            Rect.MinMaxRect(left * scale, bottom * scale, screen.x - right * scale, screen.y - top * scale);

        /// <summary>
        /// The safe rectangle as anchors (0 to 1) of a full-screen rect. A
        /// missing or senseless rectangle gives the whole screen, so a bad
        /// reading can never fold the interface away.
        /// </summary>
        public static void Anchors(Rect safe, Vector2 screen, out Vector2 min, out Vector2 max)
        {
            min = Vector2.zero;
            max = Vector2.one;
            if (screen.x <= 0f || screen.y <= 0f || safe.width <= 0f || safe.height <= 0f) return;

            var low = new Vector2(Mathf.Clamp01(safe.xMin / screen.x), Mathf.Clamp01(safe.yMin / screen.y));
            var high = new Vector2(Mathf.Clamp01(safe.xMax / screen.x), Mathf.Clamp01(safe.yMax / screen.y));
            if (high.x <= low.x || high.y <= low.y) return;
            min = low;
            max = high;
        }

        /// <summary>
        /// How a canvas scaler fits the 1080 x 1920 layout inside the safe
        /// rectangle: match width (0) when the safe area is taller than
        /// 9:16, height (1) when it is wider, with the reference resolution
        /// grown by what the cutouts take, so the layout's own 1080 x 1920
        /// always lands on glass the player can see and touch. With no
        /// insets this is the plain 1080 x 1920 rule.
        /// </summary>
        public static void Fit(Rect safe, Vector2 screen, out float match, out Vector2 reference)
        {
            reference = new Vector2(ReferenceWidth, ReferenceHeight);
            if (screen.x <= 0f || screen.y <= 0f)
            {
                match = 0f;
                return;
            }

            if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, screen.x, screen.y);
            float width = Mathf.Min(safe.width, screen.x);
            float height = Mathf.Min(safe.height, screen.y);
            bool tall = width / height < ReferenceWidth / ReferenceHeight;
            match = tall ? 0f : 1f;
            if (tall) reference.x = ReferenceWidth * screen.x / width;
            else reference.y = ReferenceHeight * screen.y / height;
        }

        /// <summary>Stretches a background past its (fitted) parent on every side, so it still covers the screen's edges.</summary>
        public static RectTransform BleedOut(RectTransform background)
        {
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = new Vector2(-SideBleed, -Bleed);
            background.offsetMax = new Vector2(SideBleed, Bleed);
            return background;
        }

        /// <summary>
        /// A solid band outside a fitted root's top or bottom edge, in the
        /// colour of the edge shade that ends there, so the shade carries on
        /// under the notch or the home indicator instead of stopping short.
        /// Off screen when there is no inset.
        /// </summary>
        public static UnityEngine.UI.Image EdgeCap(RectTransform root, string name, bool top, Color color)
        {
            var rt = UiKit.Rect(root, name, new Vector2(0.5f, top ? 1f : 0f), new Vector2(0f, top ? Bleed * 0.5f : -Bleed * 0.5f), new Vector2(Across, Bleed));
            return UiKit.Image(rt, null, color);
        }
    }

    /// <summary>
    /// Keeps a full-screen root inside the safe area by moving its anchors,
    /// so everything laid out against its edges clears the notch and the
    /// home indicator, and inside the interface's column on a wide window
    /// (<see cref="SafeArea.Column"/>). Backgrounds reach back out with
    /// <see cref="SafeArea.BleedOut"/>. It looks again every frame (a
    /// compare, no allocation) because a screen can change its mind: a
    /// folding phone, split-screen on Android, a turned tablet, a window
    /// dragged by its corner.
    /// </summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Canvas _canvas;
        private bool _underCutouts;
        private bool _aside;
        private Rect _safe;
        private Vector2 _screen;
        private bool _applied;

        public static SafeAreaFitter Fit(RectTransform root)
        {
            var fitter = root.gameObject.GetComponent<SafeAreaFitter>();
            if (fitter == null) fitter = root.gameObject.AddComponent<SafeAreaFitter>();
            fitter.Apply();
            return fitter;
        }

        /// <summary>For a layer that runs under the cutouts (floating numbers, the credits): only the wide window's column holds it.</summary>
        public static SafeAreaFitter FitColumn(RectTransform root)
        {
            var fitter = root.gameObject.AddComponent<SafeAreaFitter>();
            fitter._underCutouts = true;
            fitter._applied = false;
            fitter.Apply();
            return fitter;
        }

        /// <summary>For the Hall: its column steps aside for the scene where the window has room (<see cref="SafeArea.Aside"/>).</summary>
        public static SafeAreaFitter FitAside(RectTransform root)
        {
            var fitter = root.gameObject.AddComponent<SafeAreaFitter>();
            fitter._aside = true;
            fitter._applied = false;
            fitter.Apply();
            return fitter;
        }

        private void OnEnable() => Apply();

        private void Update() => Apply();

        public void Apply()
        {
            if (_canvas == null)
            {
                var canvas = GetComponentInParent<Canvas>(true);
                if (canvas != null) _canvas = canvas.rootCanvas;
            }

            var safe = SafeArea.Read(_canvas, out var screen);
            if (_applied && safe == _safe && screen == _screen) return;
            if (_rect == null) _rect = (RectTransform)transform;
            _applied = true;
            _safe = safe;
            _screen = screen;
            if (_underCutouts) safe = new Rect(0f, 0f, screen.x, screen.y);
            SafeArea.Anchors(_aside ? SafeArea.Aside(safe, screen) : SafeArea.Column(safe, screen), screen, out var min, out var max);
            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
