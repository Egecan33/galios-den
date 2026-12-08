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

        /// <summary>A fully rounded end cap (radius 30), sliced: pills and tab highlights.</summary>
        public static Sprite Pill { get; private set; }

        /// <summary>Soft outer shadow around a radius-28 rectangle, sliced; size it 2 x 44 px bigger than the panel.</summary>
        public static Sprite Shadow { get; private set; }

        /// <summary>Thin gold trim line on a radius-24 rectangle, sliced.</summary>
        public static Sprite Trim { get; private set; }

        /// <summary>Thin trim on a radius-12 rectangle, sliced.</summary>
        public static Sprite TrimSmall { get; private set; }

        /// <summary>Thin trim on a pill (radius 30 in a 64 px sprite), sliced.</summary>
        public static Sprite TrimPill { get; private set; }

        /// <summary>Carved button face: radius 22, a bright bevel along the top and a dark one along the bottom (luminance), sliced.</summary>
        public static Sprite ButtonFace { get; private set; }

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
            Shadow = ShadowSprite();
            Trim = TrimSprite("trim", 64, 24, 1.6f, 28);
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

            // Portrait layers share the medallion face's frame (160 px, face radius 0.86) so they stack exactly.
            Head = Shape("head", 160, p => Sdf.Circle(new Vector2(p.x * 1.14f, p.y), new Vector2(0, 0.1f), 0.33f));
            Shoulders = Shape("shoulders", 160, p => Sdf.Intersect(
                Sdf.Union(Sdf.Circle(new Vector2(p.x * 0.62f, p.y), new Vector2(0, -0.86f), 0.56f), Sdf.Box(p, new Vector2(0, -0.36f), new Vector2(0.07f, 0.12f))),
                Sdf.Circle(p, 0.855f)));
            HairShort = Shape("hair-short", 160, p =>
            {
                float cap = Sdf.Intersect(Sdf.Circle(new Vector2(p.x * 1.08f, p.y), new Vector2(0, 0.14f), 0.36f), 0.14f - p.y);
                float fringe = Sdf.Intersect(Sdf.Circle(p, new Vector2(-0.12f, 0.3f), 0.2f), 0.2f - p.y);
                return Sdf.Union(cap, fringe);
            });
            HairLong = Shape("hair-long", 160, p =>
            {
                float back = Sdf.Union(Sdf.Circle(new Vector2(p.x * 1.05f, p.y), new Vector2(0, 0.14f), 0.4f), Sdf.RoundBox(p, new Vector2(0, -0.1f), new Vector2(0.36f, 0.26f), 0.12f));
                float face = Sdf.Intersect(Sdf.Circle(new Vector2(p.x * 1.25f, p.y), new Vector2(0, 0.04f), 0.32f), p.y - 0.2f);
                return Sdf.Intersect(Sdf.Subtract(back, face), Sdf.Circle(p, 0.855f));
            });
            HairTied = Shape("hair-tied", 160, p =>
            {
                float cap = Sdf.Intersect(Sdf.Circle(new Vector2(p.x * 1.08f, p.y), new Vector2(0, 0.13f), 0.355f), 0.18f - p.y);
                float bun = Sdf.Circle(p, new Vector2(0, 0.52f), 0.13f);
                return Sdf.Union(cap, bun);
            });
            Beard = Shape("beard", 160, p =>
            {
                float beard = Sdf.Intersect(Sdf.Circle(new Vector2(p.x * 1.1f, p.y), new Vector2(0, 0.06f), 0.32f), p.y - 0.04f);
                float mouth = Sdf.RoundBox(p, new Vector2(0, -0.06f), new Vector2(0.08f, 0.025f), 0.02f);
                return Sdf.Subtract(beard, mouth);
            });

            _chrome.SetPixels32(_pixels);
            _chrome.Apply(false, true);
            _pixels = null;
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
                // Luminance bevel: brighter rim along the top, darker along the bottom, flat centre.
                float fromTop = (size - 1 - y) - 1f;
                float fromBottom = y - 1f;
                float lum = 0.86f;
                if (fromTop < 5f) lum = Mathf.Lerp(1f, 0.86f, fromTop / 5f);
                if (fromBottom < 6f) lum = Mathf.Lerp(0.62f, 0.86f, fromBottom / 6f);
                float edge = Mathf.Clamp01(1f + d * 0.6f);
                lum = Mathf.Lerp(lum, lum * 0.82f, edge * 0.5f);
                return new Color(lum, lum, lum, a);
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
            float line = Mathf.Clamp01(1.1f - Mathf.Abs(p.y - cy)) * Mathf.Clamp01((1f - along) * 1.6f);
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
            var pixels = new Color32[size * size];
            uint seed = 2166136261u;
            for (int i = 0; i < pixels.Length; i++)
            {
                seed ^= (uint)i;
                seed *= 16777619u;
                seed ^= seed >> 13;
                byte v = (byte)(seed & 0xFF);
                pixels[i] = new Color32(v, v, v, (byte)(40 + (seed >> 8 & 0x3F)));
            }

            Grain.SetPixels32(pixels);
            Grain.Apply(false, true);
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
