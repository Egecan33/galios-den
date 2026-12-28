using System;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Every sprite of the new UI, drawn in code into two atlases (chrome and
    /// icons) so panels, buttons and medallions batch instead of each owning a
    /// texture. Built once behind the opening fade; nothing is downloaded.
    /// Panel pieces are white or luminance-only so one sprite takes any tint;
    /// the medallion rim is the one piece with its gold baked in.
    /// </summary>
    public static class UiArt
    {
        private const int AtlasSize = 1024;
        private const int IconSize = 96;
        private const int Pad = 3;

        private static Texture2D _chrome;
        private static Texture2D _icons;
        private static Color32[] _pixels;
        private static Sprite[] _iconSprites;
        private static int _x, _y, _row;

        /// <summary>Rounded rectangle (radius 28) for panel fills, sliced.</summary>
        public static Sprite Fill { get; private set; }

        /// <summary>Rounded rectangle (radius 14) for chips, bars and small cards, sliced.</summary>
        public static Sprite FillSmall { get; private set; }

        /// <summary>The face of a big card: <see cref="Fill"/> with its edges turned down into shade, so the frame stands proud of it.</summary>
        public static Sprite CardFace { get; private set; }

        /// <summary>The face of a row: a raised slab with a lit upper edge and a dark lower lip, all in the one picture.</summary>
        public static Sprite RowFace { get; private set; }

        /// <summary>Light falling in from the top edge of a card.</summary>
        public static Sprite Sheen { get; private set; }

        /// <summary>What lies outside a rounded picture: solid in the four corners and along a hair's breadth of edge.</summary>
        public static Sprite Mat { get; private set; }

        /// <summary>The shade inside a button's face while it is held down.</summary>
        public static Sprite Well { get; private set; }

        /// <summary>A fully rounded end cap (radius 30), sliced: pills and tab highlights.</summary>
        public static Sprite Pill { get; private set; }

        /// <summary>Soft outer shadow around a radius-28 rectangle, sliced; size it 2 x 44 px bigger than the panel.</summary>
        public static Sprite Shadow { get; private set; }

        /// <summary>
        /// The carved frame of a big panel, sliced: a gold line whose corners are scooped
        /// inward round a diamond, a faint second line inside it and a bead where the scoop
        /// ends. One sprite, so a framed panel costs one image, not five.
        /// </summary>
        public static Sprite Trim { get; private set; }

        /// <summary>Thin trim on a radius-12 rectangle, sliced.</summary>
        public static Sprite TrimSmall { get; private set; }

        /// <summary>Thin trim on a pill (radius 30 in a 64 px sprite), sliced.</summary>
        public static Sprite TrimPill { get; private set; }

        /// <summary>Carved button face: radius 22, a bright bevel along the top and a dark one along the bottom (luminance), sliced.</summary>
        public static Sprite ButtonFace { get; private set; }

        /// <summary>The button's outline without its bevel: a face that cannot be pressed now, sliced.</summary>
        public static Sprite ButtonFlat { get; private set; }

        /// <summary>Ornamental corner flourish for the top-left corner; rotate for the others.</summary>
        public static Sprite Corner { get; private set; }

        /// <summary>A 1-2 px line that fades out at both ends: inner highlights.</summary>
        public static Sprite Highlight { get; private set; }

        /// <summary>Gold divider: a hairline with a diamond in the middle.</summary>
        public static Sprite Divider { get; private set; }

        public static Sprite Diamond { get; private set; }
        public static Sprite Disc { get; private set; }
        public static Sprite Ring { get; private set; }
        public static Sprite RingThick { get; private set; }

        /// <summary>A soft radial glow (white centre to clear).</summary>
        public static Sprite Glow { get; private set; }

        /// <summary>A four-point spark for letters and unlocks.</summary>
        public static Sprite Spark { get; private set; }

        /// <summary>Gold medallion rim with rim light baked in (no tint needed).</summary>
        public static Sprite MedallionRim { get; private set; }

        /// <summary>The medallion's face: a disc with a soft inner shade, white for tinting.</summary>
        public static Sprite MedallionFace { get; private set; }

        /// <summary>A vertical gradient (opaque bottom, clear top) for scrims.</summary>
        public static Sprite Fade { get; private set; }

        public static Sprite Head { get; private set; }
        public static Sprite Shoulders { get; private set; }
        public static Sprite HairShort { get; private set; }
        public static Sprite HairLong { get; private set; }
        public static Sprite HairTied { get; private set; }
        public static Sprite Beard { get; private set; }

        /// <summary>The hair that lies on the forehead, over the face (the other hair sprites sit behind the head).</summary>
        public static Sprite HairFront { get; private set; }

        /// <summary>Eyes with their whites, brows, nose and mouth in their own colours: they show on every skin and over a beard.</summary>
        public static Sprite Features { get; private set; }

        /// <summary>The two irises of a portrait, tinted with the heir's own eye colour; their pupils and glints are part of the sprite.</summary>
        public static Sprite Irises { get; private set; }

        /// <summary>Tileable film grain (wrap: repeat) for panel fills.</summary>
        public static Texture2D Grain { get; private set; }

        public static bool Built => _chrome != null;

        public static Sprite Icon(IconId id)
        {
            Build();
            int i = (int)id;
            return i >= 0 && i < _iconSprites.Length ? _iconSprites[i] : null;
        }

        /// <summary>Draws both atlases; cheap to call again.</summary>
        public static void Build()
        {
            if (_chrome != null) return;
            BuildChrome();
            BuildIcons();
            BuildGrain();
        }

        // ---------- Chrome ----------

        private static void BuildChrome()
        {
            _chrome = NewAtlas("UI Chrome");
            _pixels = new Color32[AtlasSize * AtlasSize];
            _x = Pad;
            _y = Pad;
            _row = 0;

            Fill = RoundedSprite("fill", 64, 28, 0f, 30);
            FillSmall = RoundedSprite("fill-small", 36, 14, 0f, 16);
            Pill = RoundedSprite("pill", 64, 31, 0f, 31);
            ButtonFace = ButtonSprite();
            ButtonFlat = RoundedSprite("button-flat", 64, 22, 0f, 26);
            Shadow = ShadowSprite();
            Trim = FrameSprite();
            TrimSmall = TrimSprite("trim-small", 40, 12, 1.4f, 16);
            TrimPill = TrimSprite("trim-pill", 64, 29, 1.6f, 31);
            Corner = CornerSprite();
            Highlight = Draw("highlight", 256, 8, (x, y) =>
            {
                float across = Mathf.Sin(Mathf.Clamp01(x / 256f) * Mathf.PI);
                float core = Mathf.Clamp01(1.6f - Mathf.Abs(y - 4f));
                return new Color(1, 1, 1, across * across * core);
            }, Vector4.zero);
            Divider = Draw("divider", 512, 40, DividerPixel, Vector4.zero);
            Diamond = Shape("diamond", 40, p => Sdf.Diamond(p, Vector2.zero, 0.9f));
            Disc = Shape("disc", 128, p => Sdf.Circle(p, 0.96f));
            Ring = Shape("ring", 128, p => Sdf.Ring(p, Vector2.zero, 0.92f, 0.035f));
            RingThick = Shape("ring-thick", 128, p => Sdf.Ring(p, Vector2.zero, 0.88f, 0.08f));
            Glow = Draw("glow", 128, 128, (x, y) =>
            {
                float dx = (x + 0.5f) / 64f - 1f, dy = (y + 0.5f) / 64f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                return new Color(1, 1, 1, a * a * (3f - 2f * a));
            }, Vector4.zero);
            Spark = Shape("spark", 48, p => Sdf.Union(Sdf.Star(p, Vector2.zero, 0.95f, 4, 0.18f), Sdf.Circle(p, 0.18f)));
            MedallionRim = Draw("medallion-rim", 160, 160, RimPixel, Vector4.zero);
            MedallionFace = Draw("medallion-face", 160, 160, FacePixel, Vector4.zero);
            Fade = Draw("fade", 8, 128, (x, y) =>
            {
                float t = y / 127f;
                return new Color(1, 1, 1, 1f - t * t * (3f - 2f * t));
            }, Vector4.zero);
            // Stretched across a screen, the edge pixels would blend with the empty atlas beside them and leave the ends bright.
            var band = Fade.rect;
            Fade = Sprite.Create(_chrome, new Rect(band.x + 2f, band.y + 1f, band.width - 4f, band.height - 2f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            Fade.name = "fade";
            Fade.hideFlags = HideFlags.DontUnloadUnusedAsset;

            BuildPortrait();
            CardFace = CardSprite();
            RowFace = RowSprite();
            Sheen = Draw("sheen", 128, 64, (x, y) =>
            {
                // Half an ellipse hanging from the top edge, soft all the way out.
                float dx = (x + 0.5f) / 64f - 1f, dy = 1f - (y + 0.5f) / 64f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                return new Color(1, 1, 1, a * a * (3f - 2f * a));
            }, Vector4.zero);
            Well = WellSprite();
            Mat = Draw("mat", 60, 60, (x, y) =>
                new Color(1, 1, 1, Mathf.Clamp01(0.5f + Sdf.RoundBox(new Vector2(x + 0.5f - 30f, y + 0.5f - 30f), Vector2.zero, new Vector2(27f, 27f), 18f))), new Vector4(24, 24, 24, 24));

            _chrome.SetPixels32(_pixels);
            _chrome.Apply(false, true);
            _pixels = null;
        }

        /// <summary>Portrait layers share the medallion face's frame (160 px, face radius 0.86) so they stack exactly.</summary>
        private static void BuildPortrait()
        {
            Shoulders = Lit("shoulders", p => Sdf.Intersect(Sdf.Circle(new Vector2(p.x * 0.66f, p.y), new Vector2(0, -0.99f), 0.58f), Sdf.Circle(p, 0.855f)),
                p => Mathf.Lerp(1f, 0.72f, Mathf.Clamp01((-0.42f - p.y) * 1.8f)));
            Head = Lit("head", p => Sdf.Union(
                    Skull(Face(p), 0.34f),
                    Sdf.Union(
                        Sdf.RoundBox(Face(p), new Vector2(0, -0.3f), new Vector2(0.1f, 0.14f), 0.08f),
                        Sdf.Union(Sdf.Circle(Face(p), new Vector2(-0.295f, 0.04f), 0.055f), Sdf.Circle(Face(p), new Vector2(0.295f, 0.04f), 0.055f)))),
                p =>
                {
                    var f = Face(p);
                    if (Skull(f, 0.34f) > 0f && Mathf.Abs(f.x) < 0.2f && f.y < 0f) return 0.68f; // the neck, in the chin's shade
                    return Mathf.Lerp(1f, 0.8f, Mathf.Clamp01((f - new Vector2(-0.08f, 0.16f)).magnitude * 1.7f - 0.25f));
                });
            HairShort = Lit("hair-short", p => Sdf.Intersect(Skull(Face(p), 0.375f), 0.02f - Face(p).y), p => 0.7f);
            HairLong = Lit("hair-long", p => Sdf.Intersect(
                Sdf.Union(Skull(Face(p), 0.4f), Sdf.RoundBox(Face(p), new Vector2(0, -0.12f), new Vector2(0.37f, 0.28f), 0.13f)), Sdf.Circle(p, 0.855f)), p => 0.66f);
            HairTied = Lit("hair-tied", p => Sdf.Union(
                Sdf.Intersect(Skull(Face(p), 0.375f), 0.02f - Face(p).y), Sdf.Circle(Face(p), new Vector2(0.03f, 0.53f), 0.125f)), p => 0.8f);
            HairFront = Lit("hair-front", p =>
            {
                var f = Face(p);
                float cap = Sdf.Intersect(Skull(f, 0.375f), 0.02f - f.y);
                // The parting sits left of the middle, so the fringe sweeps to one side.
                float opening = Sdf.Circle(new Vector2(f.x * 0.98f, f.y), new Vector2(0.045f, 0.0f), 0.262f);
                float sweep = Sdf.Circle(f, new Vector2(-0.15f, 0.36f), 0.14f);
                return Sdf.Union(Sdf.Subtract(cap, opening), Sdf.Intersect(sweep, Skull(f, 0.375f)));
            }, p => Mathf.Lerp(1f, 0.78f, Mathf.Clamp01((Face(p) - new Vector2(-0.1f, 0.44f)).magnitude * 2f)));
            Beard = Lit("beard", p =>
            {
                var f = Face(p);
                float jaw = Sdf.Intersect(Skull(f, 0.362f), f.y - 0.03f);
                float cheeks = Sdf.Circle(new Vector2(f.x * 0.9f, f.y), new Vector2(0, 0.1f), 0.19f);
                return Sdf.Union(Sdf.Subtract(jaw, cheeks), Sdf.RoundBox(f, new Vector2(0, -0.05f), new Vector2(0.11f, 0.028f), 0.026f));
            }, p => Mathf.Lerp(0.95f, 0.75f, Mathf.Clamp01(-Face(p).y * 3f)));
            Features = Draw("features", 160, 160, FeaturePixel, Vector4.zero);
            Irises = Draw("irises", 160, 160, IrisPixel, Vector4.zero);
        }

        /// <summary>From the medallion's frame to the head's own: a little larger and a little lower.</summary>
        private static Vector2 Face(Vector2 p) => new Vector2(p.x / 1.22f, (p.y + 0.08f) / 1.22f);

        private static float Skull(Vector2 f, float radius) => Sdf.Circle(new Vector2(f.x * 1.14f, f.y), new Vector2(0, 0.08f), radius);

        private static Color FeaturePixel(int x, int y)
        {
            var f = Face(new Vector2((x + 0.5f) / 80f - 1f, (y + 0.5f) / 80f - 1f));
            const float soft = 80f * 1.22f;
            var m = new Vector2(Mathf.Abs(f.x), f.y); // both sides alike
            var c = new Color(0, 0, 0, 0);
            Over(ref c, new Color(0.2f, 0.08f, 0.05f, 0.35f), Sdf.RoundBox(f, new Vector2(0, 0.012f), new Vector2(0.03f, 0.016f), 0.015f), soft);
            Over(ref c, new Color(0.32f, 0.08f, 0.08f, 0.9f), Sdf.Segment(f, new Vector2(-0.05f, -0.112f), new Vector2(0.05f, -0.112f), 0.013f), soft);
            Over(ref c, new Color(0.97f, 0.95f, 0.9f, 1f), Sdf.Circle(new Vector2(m.x, (m.y - 0.095f) * 0.92f), new Vector2(0.12f, 0f), 0.056f), soft);
            Over(ref c, new Color(0.12f, 0.07f, 0.09f, 1f), Sdf.Circle(m, new Vector2(0.112f, 0.092f), 0.036f), soft);
            Over(ref c, new Color(1f, 1f, 1f, 0.95f), Sdf.Circle(f, new Vector2(-0.1f, 0.108f), 0.012f), soft);
            Over(ref c, new Color(1f, 1f, 1f, 0.95f), Sdf.Circle(f, new Vector2(0.124f, 0.108f), 0.012f), soft);
            Over(ref c, new Color(0.16f, 0.08f, 0.06f, 0.9f), Sdf.Segment(m, new Vector2(0.068f, 0.182f), new Vector2(0.172f, 0.176f), 0.015f), soft);
            return c;
        }

        /// <summary>The coloured ring of each eye: white where the tint shows, lighter below, dark at the rim and in the pupil.</summary>
        private static Color IrisPixel(int x, int y)
        {
            var f = Face(new Vector2((x + 0.5f) / 80f - 1f, (y + 0.5f) / 80f - 1f));
            const float soft = 80f * 1.22f;
            var m = new Vector2(Mathf.Abs(f.x), f.y);
            var eye = new Vector2(0.112f, 0.092f);
            var c = new Color(0, 0, 0, 0);
            float light = Mathf.Lerp(1f, 0.66f, Mathf.Clamp01((m.y - eye.y + 0.03f) / 0.06f));
            Over(ref c, new Color(light, light, light, 1f), Sdf.Circle(m, eye, 0.03f), soft);
            Over(ref c, new Color(0.06f, 0.05f, 0.08f, 1f), Sdf.Circle(m, eye, 0.016f), soft);
            Over(ref c, new Color(1f, 1f, 1f, 1f), Sdf.Circle(f, new Vector2(-0.1f, 0.108f), 0.012f), soft);
            Over(ref c, new Color(1f, 1f, 1f, 1f), Sdf.Circle(f, new Vector2(0.124f, 0.108f), 0.012f), soft);
            return c;
        }

        private static void Over(ref Color under, Color ink, float distance, float pixelsPerUnit)
        {
            float a = Mathf.Clamp01(0.5f - distance * pixelsPerUnit) * ink.a;
            if (a <= 0f) return;
            float total = a + under.a * (1f - a);
            float keep = under.a * (1f - a) / total;
            float take = a / total;
            under = new Color(under.r * keep + ink.r * take, under.g * keep + ink.g * take, under.b * keep + ink.b * take, total);
        }

        /// <summary>A 160 px portrait layer with its light baked in as brightness, so one tint gives it depth.</summary>
        private static Sprite Lit(string name, Func<Vector2, float> sdf, Func<Vector2, float> light)
        {
            return Draw(name, 160, 160, (x, y) =>
            {
                var p = new Vector2((x + 0.5f) / 80f - 1f, (y + 0.5f) / 80f - 1f);
                float l = light(p);
                return new Color(l, l, l, Mathf.Clamp01(0.5f - sdf(p) * 73f));
            }, Vector4.zero);
        }

        private static Sprite RoundedSprite(string name, int size, float radius, float inset, int border)
        {
            return Draw(name, size, size, (x, y) =>
            {
                float half = size * 0.5f;
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = Sdf.RoundBox(p, Vector2.zero, new Vector2(half - 1f - inset, half - 1f - inset), radius);
                return new Color(1, 1, 1, Mathf.Clamp01(0.5f - d));
            }, new Vector4(border, border, border, border));
        }

        private static Sprite ButtonSprite()
        {
            const int size = 64;
            const float radius = 22f;
            return Draw("button-face", size, size, (x, y) =>
            {
                float half = size * 0.5f;
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = Sdf.RoundBox(p, Vector2.zero, new Vector2(half - 1f, half - 1f), radius);
                float a = Mathf.Clamp01(0.5f - d);
                // Luminance bevel that follows the outline: a lit edge above, a shaded one
                // below, and a thin crease where the edge meets the flat of the face.
                float inside = -d;
                float up = Mathf.Clamp(p.y / (half - 1f), -1f, 1f);
                float edge = Mathf.Clamp01(1f - inside / 6f);
                float lum = 0.92f + edge * (up > 0f ? 0.08f * up : 0.36f * up);
                lum -= 0.07f * Mathf.Clamp01(1f - Mathf.Abs(inside - 7f));
                return new Color(lum, lum, lum, a);
            }, new Vector4(26, 26, 26, 26));
        }

        private static Sprite CardSprite()
        {
            const int size = 96;
            const float radius = 28f;
            return Draw("card-face", size, size, (x, y) =>
            {
                float half = size * 0.5f;
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = Sdf.RoundBox(p, Vector2.zero, new Vector2(half - 1f, half - 1f), radius);
                float shade = Mathf.Clamp01(1f + d / 30f);
                float up = Mathf.Clamp(p.y / half, -1f, 1f);
                float lum = 1f - shade * shade * (up > 0f ? 0.2f : 0.34f);
                return new Color(lum, lum, lum, Mathf.Clamp01(0.5f - d));
            }, new Vector4(44, 44, 44, 44));
        }

        private static Sprite RowSprite()
        {
            const int size = 60;
            const float radius = 14f;
            return Draw("row-face", size, size, (x, y) =>
            {
                float half = size * 0.5f;
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                var box = new Vector2(half - 1f, half - 1f);
                float d = Sdf.RoundBox(p, Vector2.zero, box, radius);
                // The same outline moved down and up a little gives the two edges light and shade of their own.
                float under = Sdf.RoundBox(p + new Vector2(0f, 2.4f), Vector2.zero, box, radius);
                float over = Sdf.RoundBox(p - new Vector2(0f, 4.5f), Vector2.zero, box, radius);
                float lit = Mathf.Clamp01(0.5f + under) * Mathf.Clamp01(0.5f - d);
                float lip = Mathf.Clamp01(0.5f + over);
                float round = Mathf.Clamp01(1f + d / 16f);
                float lum = 0.74f - 0.1f * round * round;
                lum = Mathf.Lerp(lum, 1f, lit * 0.85f);
                lum = Mathf.Lerp(lum, 0.3f, lip * 0.8f);
                return new Color(lum, lum, lum, Mathf.Clamp01(0.5f - d));
            }, new Vector4(24, 24, 24, 24));
        }

        private static Sprite WellSprite()
        {
            const int size = 64;
            const float radius = 22f;
            return Draw("button-well", size, size, (x, y) =>
            {
                float half = size * 0.5f;
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = Sdf.RoundBox(p, Vector2.zero, new Vector2(half - 1f, half - 1f), radius);
                // Shade falls from the upper edge: the face has gone down behind its own rim.
                float drop = Sdf.RoundBox(p + new Vector2(0f, 9f), Vector2.zero, new Vector2(half - 1f, half - 1f), radius);
                float a = Mathf.Clamp01((drop + 12f) / 16f);
                return new Color(0f, 0f, 0f, a * a * Mathf.Clamp01(0.5f - d));
            }, new Vector4(26, 26, 26, 26));
        }

        private static Sprite ShadowSprite()
        {
            const int size = 160;
            const float radius = 28f;
            const float blur = 40f;
            return Draw("shadow", size, size, (x, y) =>
            {
                float half = size * 0.5f;
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = Sdf.RoundBox(p, Vector2.zero, new Vector2(half - blur - 4f, half - blur - 4f), radius);
                float t = Mathf.Clamp01(1f - d / blur);
                t = Mathf.Clamp01(t);
                float a = t * t * (3f - 2f * t);
                return new Color(1, 1, 1, a);
            }, new Vector4(76, 76, 76, 76));
        }

        private static Sprite TrimSprite(string name, int size, float radius, float width, int border)
        {
            return Draw(name, size, size, (x, y) =>
            {
                float half = size * 0.5f;
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = Sdf.RoundBox(p, Vector2.zero, new Vector2(half - 2f, half - 2f), radius);
                float a = Mathf.Clamp01(width + 0.5f - Mathf.Abs(d));
                return new Color(1, 1, 1, a);
            }, new Vector4(border, border, border, border));
        }

        private static Sprite FrameSprite()
        {
            const int size = 132;
            const float scoop = 21f;
            return Draw("trim", size, size, (x, y) =>
            {
                float half = size * 0.5f;
                // One corner, mirrored: q runs from the corner (0, 0) inwards.
                var q = new Vector2(half - Mathf.Abs(x + 0.5f - half), half - Mathf.Abs(y + 0.5f - half));
                float box = 2f - Mathf.Min(q.x, q.y);
                float d = Mathf.Max(box, scoop + 2f - (q - new Vector2(2f, 2f)).magnitude);
                float line = Mathf.Clamp01(1.7f - Mathf.Abs(d));
                float hair = Mathf.Clamp01(1.05f - Mathf.Abs(d + 7f)) * 0.42f;
                float diamond = Mathf.Clamp01(0.5f - (Mathf.Abs(q.x - 9.5f) + Mathf.Abs(q.y - 9.5f) - 6.5f) * 0.7071f);
                float bead = Mathf.Min((q - new Vector2(34f, 2.6f)).magnitude, (q - new Vector2(2.6f, 34f)).magnitude) - 3f;
                float a = Mathf.Max(Mathf.Max(line, hair), Mathf.Max(diamond, Mathf.Clamp01(0.5f - bead)));
                return new Color(1, 1, 1, a);
            }, new Vector4(50, 50, 50, 50));
        }

        private static Sprite CornerSprite()
        {
            const int size = 72;
            return Draw("corner", size, size, (x, y) =>
            {
                // Top-left corner: pixel (0, size) is the outer corner.
                float px = x + 0.5f, py = size - (y + 0.5f);
                var p = new Vector2(px, py);
                float lineTop = Sdf.Segment(p, new Vector2(10, 6), new Vector2(64, 6), 1.1f);
                float lineLeft = Sdf.Segment(p, new Vector2(6, 10), new Vector2(6, 64), 1.1f);
                float diamond = Sdf.Diamond(p, new Vector2(7, 7), 6.5f) * 1.4142f;
                float curl = Mathf.Max(Mathf.Abs((p - new Vector2(20, 20)).magnitude - 9f) - 1.1f, Mathf.Min(p.x - 20f, p.y - 20f));
                float dotA = (p - new Vector2(40, 13)).magnitude - 2.2f;
                float dotB = (p - new Vector2(13, 40)).magnitude - 2.2f;
                float inner = Sdf.Segment(p, new Vector2(14, 13), new Vector2(30, 13), 0.8f);
                float inner2 = Sdf.Segment(p, new Vector2(13, 14), new Vector2(13, 30), 0.8f);
                float d = Mathf.Min(Mathf.Min(lineTop, lineLeft), Mathf.Min(diamond, Mathf.Min(dotA, dotB)));
                d = Mathf.Min(d, Mathf.Min(inner, inner2));
                d = Mathf.Min(d, curl);
                float fade = Mathf.Clamp01((64f - Mathf.Max(px, py)) / 22f);
                return new Color(1, 1, 1, Mathf.Clamp01(0.5f - d) * Mathf.Lerp(0.25f, 1f, fade));
            }, Vector4.zero);
        }

        private static Color DividerPixel(int x, int y)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            const float cx = 256f, cy = 20f;
            float along = Mathf.Abs(p.x - cx) / cx;
            float line = Mathf.Clamp01(1.5f - Mathf.Abs(p.y - cy)) * Mathf.Clamp01((1f - along) * 1.9f);
            line *= Mathf.Clamp01(Mathf.Abs(p.x - cx) - 22f);
            float outer = Mathf.Abs((Mathf.Abs(p.x - cx) + Mathf.Abs(p.y - cy)) - 13f) - 1.2f;
            float inner = (Mathf.Abs(p.x - cx) + Mathf.Abs(p.y - cy)) - 6.5f;
            float dots = Mathf.Min((p - new Vector2(cx - 30f, cy)).magnitude - 2.2f, (p - new Vector2(cx + 30f, cy)).magnitude - 2.2f);
            float shape = Mathf.Clamp01(0.5f - Mathf.Min(outer * 0.7071f, Mathf.Min(inner * 0.7071f, dots)));
            return new Color(1, 1, 1, Mathf.Max(line, shape));
        }

        private static Color RimPixel(int x, int y)
        {
            var p = new Vector2((x + 0.5f) / 80f - 1f, (y + 0.5f) / 80f - 1f);
            float r = p.magnitude;
            float outer = r - 0.97f;
            float inner = 0.81f - r;
            float a = Mathf.Clamp01(0.5f - Mathf.Max(outer, inner) * 80f);
            if (a <= 0f) return new Color(0, 0, 0, 0);
            // Gold, lit from above: pale at the top, deep amber at the bottom, a glint at 11 o'clock.
            float up = (p.y / Mathf.Max(0.01f, r)) * 0.5f + 0.5f;
            var deep = new Color(0.55f, 0.33f, 0.08f);
            var mid = new Color(0.88f, 0.66f, 0.26f);
            var pale = new Color(1f, 0.92f, 0.66f);
            var c = up < 0.5f ? Color.Lerp(deep, mid, up * 2f) : Color.Lerp(mid, pale, (up - 0.5f) * 2f);
            float band = 1f - Mathf.Abs((r - 0.89f) / 0.08f);
            c *= Mathf.Lerp(0.78f, 1.08f, Mathf.Clamp01(band));
            var glint = new Vector2(-0.45f, 0.72f);
            float g = Mathf.Exp(-((p - glint).sqrMagnitude) * 18f);
            c = Color.Lerp(c, Color.white, g * 0.7f);
            float lip = Mathf.Clamp01(1f - Mathf.Abs(r - 0.815f) * 90f);
            c = Color.Lerp(c, new Color(0.18f, 0.1f, 0.03f), lip * 0.8f);
            c.a = a;
            return c;
        }

        private static Color FacePixel(int x, int y)
        {
            var p = new Vector2((x + 0.5f) / 80f - 1f, (y + 0.5f) / 80f - 1f);
            float r = p.magnitude;
            float a = Mathf.Clamp01(0.5f - (r - 0.86f) * 80f);
            float light = Mathf.Lerp(1f, 0.62f, Mathf.Clamp01((p - new Vector2(0, 0.35f)).magnitude / 1.3f));
            float inner = Mathf.Clamp01((r - 0.6f) / 0.26f);
            light *= Mathf.Lerp(1f, 0.7f, inner * inner);
            return new Color(light, light, light, a);
        }

        // ---------- Icons ----------

        private static void BuildIcons()
        {
            _icons = NewAtlas("UI Icons");
            _pixels = new Color32[AtlasSize * AtlasSize];
            var ids = (IconId[])Enum.GetValues(typeof(IconId));
            _iconSprites = new Sprite[ids.Length];
            int perRow = AtlasSize / (IconSize + Pad * 2);
            for (int i = 0; i < ids.Length; i++)
            {
                int col = i % perRow;
                int row = i / perRow;
                int ox = Pad + col * (IconSize + Pad * 2);
                int oy = Pad + row * (IconSize + Pad * 2);
                var id = ids[i];
                float pixel = 2f / IconSize;
                for (int y = 0; y < IconSize; y++)
                {
                    for (int x = 0; x < IconSize; x++)
                    {
                        var p = new Vector2((x + 0.5f) / IconSize * 2f - 1f, (y + 0.5f) / IconSize * 2f - 1f);
                        float d = Icons.Shape(id, p * 1.04f);
                        float a = Mathf.Clamp01(0.5f - d / (pixel * 1.1f));
                        _pixels[(oy + y) * AtlasSize + ox + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }

                var sprite = Sprite.Create(_icons, new Rect(ox, oy, IconSize, IconSize), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                sprite.name = "icon-" + id;
                sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
                _iconSprites[(int)id] = sprite;
            }

            _icons.SetPixels32(_pixels);
            _icons.Apply(false, true);
            _pixels = null;
        }

        private static void BuildGrain()
        {
            const int size = 128;
            Grain = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI Grain",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };
            // Three octaves: fine tooth, a softer fleck, and a slow stain that keeps a big card from looking printed.
            var fine = Noise(size, size, 2166136261u);
            var fleck = Noise(32, size, 40503u);
            var stain = Noise(6, size, 9176u);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float v = fine[i] * 0.4f + fleck[i] * 0.3f + stain[i] * 0.3f;
                v = Mathf.Clamp01((v - 0.5f) * 1.7f + 0.5f);
                byte tone = v > 0.5f ? (byte)255 : (byte)0;
                byte alpha = (byte)(Mathf.Abs(v - 0.5f) * 2f * (v > 0.5f ? 150f : 255f));
                pixels[i] = new Color32(tone, tone, tone, alpha);
            }

            Grain.SetPixels32(pixels);
            Grain.Apply(false, true);
        }

        /// <summary>Smooth value noise of <paramref name="cells"/> cells across, tiling, one value a pixel.</summary>
        private static float[] Noise(int cells, int size, uint seed)
        {
            var knots = new float[cells * cells];
            for (int i = 0; i < knots.Length; i++)
            {
                seed ^= (uint)i;
                seed *= 16777619u;
                seed ^= seed >> 13;
                knots[i] = (seed & 0xFFFF) / 65535f;
            }

            var values = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float fy = (float)y / size * cells;
                int y0 = (int)fy;
                float ty = fy - y0;
                ty = ty * ty * (3f - 2f * ty);
                for (int x = 0; x < size; x++)
                {
                    float fx = (float)x / size * cells;
                    int x0 = (int)fx;
                    float tx = fx - x0;
                    tx = tx * tx * (3f - 2f * tx);
                    int x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
                    float low = Mathf.Lerp(knots[y0 * cells + x0], knots[y0 * cells + x1], tx);
                    float high = Mathf.Lerp(knots[y1 * cells + x0], knots[y1 * cells + x1], tx);
                    values[y * size + x] = Mathf.Lerp(low, high, ty);
                }
            }

            return values;
        }

        // ---------- Atlas plumbing ----------

        private static Texture2D NewAtlas(string name) =>
            new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };

        private static Sprite Shape(string name, int size, Func<Vector2, float> sdf)
        {
            float pixel = 2f / size;
            return Draw(name, size, size, (x, y) =>
            {
                var p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                float a = Mathf.Clamp01(0.5f - sdf(p) / (pixel * 1.1f));
                return new Color(1, 1, 1, a);
            }, Vector4.zero);
        }

        private static Sprite Draw(string name, int w, int h, Func<int, int, Color> pixel, Vector4 border)
        {
            if (_x + w + Pad > AtlasSize)
            {
                _x = Pad;
                _y += _row + Pad * 2;
                _row = 0;
            }

            if (_y + h + Pad > AtlasSize) throw new InvalidOperationException("UI chrome atlas is full at " + name);
            int ox = _x, oy = _y;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    _pixels[(oy + y) * AtlasSize + ox + x] = pixel(x, y);
                }
            }

            _x += w + Pad * 2;
            _row = Mathf.Max(_row, h);
            var sprite = Sprite.Create(_chrome, new Rect(ox, oy, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }
    }
}
