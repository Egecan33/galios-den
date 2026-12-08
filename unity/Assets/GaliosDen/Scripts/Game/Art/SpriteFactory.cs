using System;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Interface art drawn from signed distance functions at start-up:
    /// crisp at any size, no image files, and every icon in the palette.
    /// </summary>
    public static class SpriteFactory
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Disc => Get("disc", 128, p => Circle(p, 0.96f), Color.white);

        public static Sprite SoftDisc => Get("softdisc", 128, p => Circle(p, 0.6f), Color.white, edge: 0.4f);

        public static Sprite Ring => Get("ring", 256, p => Mathf.Abs(Circle(p, 0.9f)) - 0.07f, Color.white);

        public static Sprite ThinRing => Get("thinring", 256, p => Mathf.Abs(Circle(p, 0.93f)) - 0.035f, Color.white);

        public static Sprite Coin => Get("coin", 128, p => Circle(p, 0.9f), Palette.Gold, Palette.GoldDark, 0.14f,
            inner: p => Diamond(p, 0.34f), innerColor: Palette.GoldDark);

        public static Sprite Heart => Get("heart", 128, p => HeartShape(p), Palette.Health, Palette.Night, 0.1f);

        public static Sprite HealthFlask => Get("flask-health", 128, Flask, Palette.Health, Palette.Night, 0.1f,
            inner: p => Circle(p - new Vector2(-0.16f, -0.22f), 0.1f), innerColor: new Color(1, 1, 1, 0.8f));

        public static Sprite RageFlask => Get("flask-rage", 128, Flask, Palette.Rage, Palette.Night, 0.1f,
            inner: p => Circle(p - new Vector2(-0.16f, -0.22f), 0.1f), innerColor: new Color(1, 1, 1, 0.8f));

        public static Sprite Sword => Get("sword", 128, SwordShape, Palette.Steel, Palette.Night, 0.09f);

        public static Sprite Pause => Get("pause", 96, p => Mathf.Min(
            Box(p - new Vector2(-0.3f, 0), new Vector2(0.14f, 0.6f)),
            Box(p - new Vector2(0.3f, 0), new Vector2(0.14f, 0.6f))), Color.white);

        public static Sprite Skull => Get("skull", 128, SkullShape, Palette.Steel, Palette.Night, 0.1f);

        public static Sprite Hand => Get("hand", 128, p => Mathf.Min(
            Circle(p - new Vector2(0, -0.25f), 0.42f),
            Box(p - new Vector2(-0.05f, 0.35f), new Vector2(0.13f, 0.45f)) - 0.08f), Color.white, Palette.Night, 0.1f);

        /// <summary>A rounded rectangle for 9-sliced panels and buttons.</summary>
        public static Sprite Rounded(int radius = 28)
        {
            string key = "rounded" + radius;
            if (Cache.TryGetValue(key, out var cached)) return cached;

            int size = radius * 2 + 4;
            var texture = NewTexture(size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = Box(p, new Vector2(half - 1 - radius, half - 1 - radius)) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color(1, 1, 1, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            int border = radius + 1;
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = key;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>Dark edges that frame the screen; tinted red when the hero is hurt.</summary>
        public static Sprite Vignette
        {
            get
            {
                if (Cache.TryGetValue("vignette", out var cached)) return cached;
                const int size = 256;
                var texture = NewTexture(size);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2 - 1;
                        float dy = (y + 0.5f) / size * 2 - 1;
                        float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 0.8f);
                        float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1.25f, d));
                        pixels[y * size + x] = new Color(1, 1, 1, a);
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
                sprite.name = "vignette";
                Cache["vignette"] = sprite;
                return sprite;
            }
        }

        private static Sprite Get(string key, int size, Func<Vector2, float> shape, Color fill,
            Color? outline = null, float outlineWidth = 0f, float edge = 0f,
            Func<Vector2, float> inner = null, Color? innerColor = null)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;

            var texture = NewTexture(size);
            var pixels = new Color32[size * size];
            float pixel = 2f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size * 2 - 1, (y + 0.5f) / size * 2 - 1);
                    float d = shape(p);
                    float soft = Mathf.Max(pixel, edge);
                    float body = Mathf.Clamp01(0.5f - d / soft);
                    Color color = fill;

                    if (inner != null)
                    {
                        float k = Mathf.Clamp01(0.5f - inner(p) / pixel);
                        color = Color.Lerp(color, innerColor ?? Color.white, k * (innerColor?.a ?? 1));
                        color.a = fill.a;
                    }

                    if (outline.HasValue && outlineWidth > 0)
                    {
                        float ring = Mathf.Clamp01(0.5f - (d + outlineWidth) / pixel);
                        color = Color.Lerp(outline.Value, color, ring);
                        body = Mathf.Clamp01(0.5f - (d - 0.0f) / pixel);
                    }

                    color.a *= body;
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = key;
            Cache[key] = sprite;
            return sprite;
        }

        private static Texture2D NewTexture(int size) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

        // Signed distance functions: negative inside, in [-1, 1] icon space (y up).
        private static float Circle(Vector2 p, float r) => p.magnitude - r;

        private static float Box(Vector2 p, Vector2 half)
        {
            var d = new Vector2(Mathf.Abs(p.x) - half.x, Mathf.Abs(p.y) - half.y);
            var outside = new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude;
            return outside + Mathf.Min(Mathf.Max(d.x, d.y), 0);
        }

        private static float Diamond(Vector2 p, float r) => (Mathf.Abs(p.x) + Mathf.Abs(p.y) - r) * 0.7071f;

        private static Vector2 Rotate(Vector2 p, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(a);
            float s = Mathf.Sin(a);
            return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y);
        }

        private static float HeartShape(Vector2 p)
        {
            // Inigo Quilez's heart, scaled to fill the icon.
            p = new Vector2(Mathf.Abs(p.x), p.y + 0.78f) / 1.45f;
            if (p.y + p.x > 1.0f)
            {
                return ((p - new Vector2(0.25f, 0.75f)).magnitude - Mathf.Sqrt(2f) / 4f) * 1.45f;
            }

            float a = (p - new Vector2(0, 1)).sqrMagnitude;
            float m = Mathf.Max(p.x + p.y, 0) * 0.5f;
            float b = (p - new Vector2(m, m)).sqrMagnitude;
            return Mathf.Sqrt(Mathf.Min(a, b)) * Mathf.Sign(p.x - p.y) * 1.45f;
        }

        private static float Flask(Vector2 p)
        {
            float bulb = Circle(p - new Vector2(0, -0.28f), 0.56f);
            float neck = Box(p - new Vector2(0, 0.38f), new Vector2(0.17f, 0.3f));
            float lip = Box(p - new Vector2(0, 0.72f), new Vector2(0.27f, 0.08f)) - 0.03f;
            return Mathf.Min(bulb, Mathf.Min(neck, lip));
        }

        private static float SwordShape(Vector2 p)
        {
            p = Rotate(p, -45);
            float blade = Box(p - new Vector2(0, 0.22f), new Vector2(0.1f, 0.62f));
            float tip = Diamond(p - new Vector2(0, 0.84f), 0.1f);
            float guard = Box(p - new Vector2(0, -0.44f), new Vector2(0.32f, 0.07f)) - 0.02f;
            float grip = Box(p - new Vector2(0, -0.66f), new Vector2(0.06f, 0.16f));
            float pommel = Circle(p - new Vector2(0, -0.86f), 0.09f);
            return Mathf.Min(Mathf.Min(blade, tip), Mathf.Min(guard, Mathf.Min(grip, pommel)));
        }

        private static float SkullShape(Vector2 p)
        {
            float head = Circle(p - new Vector2(0, 0.12f), 0.66f);
            float jaw = Box(p - new Vector2(0, -0.5f), new Vector2(0.34f, 0.2f)) - 0.06f;
            float skull = Mathf.Min(head, jaw);
            float eyes = Mathf.Min(Circle(p - new Vector2(-0.25f, 0.05f), 0.17f), Circle(p - new Vector2(0.25f, 0.05f), 0.17f));
            float nose = Diamond(p - new Vector2(0, -0.2f), 0.08f);
            return Mathf.Max(skull, -Mathf.Min(eyes, nose));
        }
    }
}
