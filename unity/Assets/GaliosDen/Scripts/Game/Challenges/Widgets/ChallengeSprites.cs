using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The shapes the challenge views draw, rendered once from signed distance
    /// functions like the rest of the interface art. Every sprite is white, so
    /// a view tints it (and the Colorblind palette can take the colour away
    /// while the shape stays). Shapes are in [-1, 1] icon space, y up.
    /// </summary>
    public static class ChallengeSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Arrow => Get("cs-arrow", 128, p => Mathf.Min(
            Box(p - new Vector2(0, -0.28f), new Vector2(0.17f, 0.5f)) - 0.04f,
            Triangle(p, new Vector2(0, 0.9f), new Vector2(-0.62f, 0.12f), new Vector2(0.62f, 0.12f)) - 0.05f));

        public static Sprite Chevron => Get("cs-chevron", 128, p => Mathf.Min(
            Segment(p, new Vector2(-0.6f, -0.2f), new Vector2(0, 0.4f)),
            Segment(p, new Vector2(0.6f, -0.2f), new Vector2(0, 0.4f))) - 0.16f);

        public static Sprite Diamond => Get("cs-diamond", 64, p => (Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.9f) * 0.7071f);

        /// <summary>A four-point sparkle.</summary>
        public static Sprite Sparkle => Get("cs-sparkle", 96, p => Mathf.Min(Rhombus(p, 0.2f, 0.95f), Rhombus(p, 0.95f, 0.2f)), 0.03f);

        public static Sprite Spike => Get("cs-spike", 96, p =>
            Triangle(p, new Vector2(0, 0.92f), new Vector2(-0.6f, -0.8f), new Vector2(0.6f, -0.8f)) - 0.03f);

        public static Sprite Bomb => Get("cs-bomb", 128, p => Mathf.Min(
            Circle(p - new Vector2(0, -0.14f), 0.7f),
            Box(Rotate(p - new Vector2(0.36f, 0.6f), -35f), new Vector2(0.14f, 0.16f)) - 0.03f));

        public static Sprite Flask => Get("cs-flask", 128, p =>
        {
            float bulb = Circle(p - new Vector2(0, -0.28f), 0.6f);
            float neck = Box(p - new Vector2(0, 0.38f), new Vector2(0.17f, 0.3f));
            float lip = Box(p - new Vector2(0, 0.74f), new Vector2(0.28f, 0.08f)) - 0.03f;
            return Mathf.Min(bulb, Mathf.Min(neck, lip));
        });

        public static Sprite Rat => Get("cs-rat", 128, p =>
        {
            float head = Ellipse(p - new Vector2(0, -0.12f), new Vector2(0.62f, 0.52f));
            float earL = Circle(p - new Vector2(-0.48f, 0.42f), 0.3f);
            float earR = Circle(p - new Vector2(0.48f, 0.42f), 0.3f);
            float snout = Circle(p - new Vector2(0, -0.56f), 0.2f);
            return Mathf.Min(Mathf.Min(head, snout), Mathf.Min(earL, earR));
        });

        public static Sprite Shield => Get("cs-shield", 128, p =>
        {
            float top = Box(p - new Vector2(0, 0.28f), new Vector2(0.62f, 0.5f)) - 0.08f;
            float point = Triangle(p, new Vector2(-0.7f, 0.1f), new Vector2(0.7f, 0.1f), new Vector2(0, -0.92f)) - 0.06f;
            return Mathf.Min(top, point);
        });

        public static Sprite Hammer => Get("cs-hammer", 128, p => Mathf.Min(
            Box(Rotate(p, 30f) - new Vector2(0, 0.42f), new Vector2(0.5f, 0.2f)) - 0.05f,
            Box(Rotate(p, 30f) - new Vector2(0, -0.22f), new Vector2(0.08f, 0.55f)) - 0.03f));

        public static Sprite Keyhole => Get("cs-keyhole", 128, p => Mathf.Min(
            Circle(p - new Vector2(0, 0.22f), 0.3f),
            Triangle(p, new Vector2(0, 0.25f), new Vector2(-0.28f, -0.7f), new Vector2(0.28f, -0.7f)) - 0.02f));

        public static Sprite Link => Get("cs-link", 128, p => Mathf.Abs(Ellipse(p, new Vector2(0.5f, 0.85f))) - 0.14f);

        public static Sprite Drum => Get("cs-drum", 96, p => Mathf.Min(
            Ellipse(p - new Vector2(0, 0.42f), new Vector2(0.8f, 0.28f)),
            Box(p - new Vector2(0, -0.12f), new Vector2(0.72f, 0.5f)) - 0.06f));

        /// <summary>A skull turned over as a cup: the cranium on top, the cheeks and jaw as its foot.</summary>
        public static Sprite SkullCup => Get("cs-skullcup", 160, p => Mathf.Min(
            Ellipse(p - new Vector2(0, 0.16f), new Vector2(0.8f, 0.72f)),
            Box(p - new Vector2(0, -0.52f), new Vector2(0.46f, 0.3f)) - 0.1f));

        /// <summary>The hollows of a <see cref="SkullCup"/>, tinted dark over it: sockets, nose and the gaps between teeth.</summary>
        public static Sprite SkullFace => Get("cs-skullface", 160, p =>
        {
            float sockets = Mathf.Min(
                Ellipse(p - new Vector2(-0.32f, 0.06f), new Vector2(0.21f, 0.24f)),
                Ellipse(p - new Vector2(0.32f, 0.06f), new Vector2(0.21f, 0.24f)));
            float nose = Triangle(p, new Vector2(0, -0.14f), new Vector2(-0.1f, -0.36f), new Vector2(0.1f, -0.36f)) - 0.02f;
            float teeth = Mathf.Min(
                Box(p - new Vector2(0, -0.56f), new Vector2(0.44f, 0.018f)),
                Mathf.Min(Box(p - new Vector2(-0.22f, -0.68f), new Vector2(0.018f, 0.14f)),
                    Mathf.Min(Box(p - new Vector2(0, -0.68f), new Vector2(0.018f, 0.14f)), Box(p - new Vector2(0.22f, -0.68f), new Vector2(0.018f, 0.14f)))));
            return Mathf.Min(sockets, Mathf.Min(nose, teeth));
        });

        /// <summary>A dart flying up: a barbed head, a thin shaft and two vanes.</summary>
        public static Sprite Dart => Get("cs-dart", 128, p => Mathf.Min(
            Triangle(p, new Vector2(0, 0.95f), new Vector2(-0.26f, 0.38f), new Vector2(0.26f, 0.38f)) - 0.03f,
            Mathf.Min(Box(p - new Vector2(0, -0.1f), new Vector2(0.06f, 0.56f)),
                Mathf.Min(Triangle(p, new Vector2(0, -0.42f), new Vector2(-0.3f, -0.92f), new Vector2(0, -0.78f)),
                    Triangle(p, new Vector2(0, -0.42f), new Vector2(0.3f, -0.92f), new Vector2(0, -0.78f))) - 0.02f)));

        /// <summary>A treasure chest seen from the front: a box under a rounded lid.</summary>
        public static Sprite Chest => Get("cs-chest", 160, p => Mathf.Min(
            Box(p - new Vector2(0, -0.34f), new Vector2(0.78f, 0.38f)) - 0.06f,
            Mathf.Max(Ellipse(p - new Vector2(0, 0.06f), new Vector2(0.84f, 0.62f)), -(p.y - 0.1f))));

        /// <summary>The ironwork of a <see cref="Chest"/>, tinted over it: two straps, the seam under the lid and a lock plate.</summary>
        public static Sprite ChestBands => Get("cs-chestbands", 160, p =>
        {
            float straps = Mathf.Min(Box(p - new Vector2(-0.5f, -0.06f), new Vector2(0.07f, 0.74f)), Box(p - new Vector2(0.5f, -0.06f), new Vector2(0.07f, 0.74f)));
            float seam = Box(p - new Vector2(0, 0.07f), new Vector2(0.82f, 0.035f));
            float plate = Box(p - new Vector2(0, -0.1f), new Vector2(0.13f, 0.17f)) - 0.03f;
            float inside = Mathf.Min(
                Box(p - new Vector2(0, -0.34f), new Vector2(0.78f, 0.38f)) - 0.06f,
                Mathf.Max(Ellipse(p - new Vector2(0, 0.06f), new Vector2(0.84f, 0.62f)), -(p.y - 0.1f)));
            return Mathf.Max(Mathf.Min(straps, Mathf.Min(seam, plate)), inside);
        });

        /// <summary>A bubble: a thin ring with a glint.</summary>
        public static Sprite Bubble => Get("cs-bubble", 64, p => Mathf.Min(
            Mathf.Abs(Circle(p, 0.74f)) - 0.09f,
            Circle(p - new Vector2(-0.28f, 0.3f), 0.13f)));

        /// <summary>Diagonal stripes, tileable: the Charge bar's shape cue for colourblind heirs.</summary>
        public static Sprite Stripes
        {
            get
            {
                const string key = "cs-stripes";
                if (Cache.TryGetValue(key, out var cached)) return cached;
                const int size = 64;
                var texture = NewTexture(size, TextureWrapMode.Repeat);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float phase = ((x + y) % 32) / 32f;
                        float d = Mathf.Abs(phase - 0.5f) * 32f - 8f;
                        float a = Mathf.Clamp01(0.5f - d);
                        pixels[y * size + x] = new Color(1, 1, 1, a);
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64, 0, SpriteMeshType.FullRect);
                sprite.name = key;
                Cache[key] = sprite;
                return sprite;
            }
        }

        /// <summary>A soft vertical gradient, opaque at the bottom: haze and fades.</summary>
        public static Sprite Gradient
        {
            get
            {
                const string key = "cs-gradient";
                if (Cache.TryGetValue(key, out var cached)) return cached;
                const int size = 64;
                var texture = NewTexture(size, TextureWrapMode.Clamp);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    float a = 1f - Mathf.SmoothStep(0f, 1f, y / (size - 1f));
                    for (int x = 0; x < size; x++) pixels[y * size + x] = new Color(1, 1, 1, a);
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64);
                sprite.name = key;
                Cache[key] = sprite;
                return sprite;
            }
        }

        /// <summary>A soft smear of shade, dense in the middle: stretched wide behind a judgement word.</summary>
        public static Sprite Smear => Painted("cs-smear", 64, p =>
        {
            float k = Mathf.Clamp01(1f - p.sqrMagnitude);
            return k * k * (3f - 2f * k);
        });

        /// <summary>A burst of tapered rays, long and short by turns, clear in the middle: behind a Perfect.</summary>
        public static Sprite Rays => Painted("cs-rays", 192, p =>
        {
            float r = p.magnitude;
            if (r > 1f || r < 0.05f) return 0f;
            float turn = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) * 16f;
            float cell = Mathf.Abs(turn - Mathf.Round(turn)) * 2f;
            bool longer = Mathf.Abs(Mathf.RoundToInt(turn)) % 2 == 0;
            float reach = longer ? 1f : 0.72f;
            float width = 0.42f * Mathf.Clamp01(1f - r / reach);
            float edge = Mathf.Max(0.04f, 0.02f / r);
            float body = Mathf.Clamp01((width - cell) / edge + 0.5f) * (width > 0f ? 1f : 0f);
            return body * Mathf.Clamp01((r - 0.12f) / 0.2f) * Mathf.Clamp01(1.25f - r);
        });

        /// <summary>A glow that hugs the screen's edges and corners and leaves the middle clear: the flash of a failed answer or a Perfect.</summary>
        public static Sprite EdgeGlow => Painted("cs-edgeglow", 128, p =>
        {
            float x = p.x * p.x;
            float y = p.y * p.y;
            float d = Mathf.Sqrt(Mathf.Sqrt(x * x + y * y));
            float k = Mathf.Clamp01((d - 0.66f) / 0.42f);
            return k * k * (3f - 2f * k);
        });

        private static Sprite Painted(string key, int size, Func<Vector2, float> alpha)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var texture = NewTexture(size, TextureWrapMode.Clamp);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size * 2 - 1, (y + 0.5f) / size * 2 - 1);
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha(p)));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = key;
            Cache[key] = sprite;
            return sprite;
        }

        // ---------- What is printed on keys and pad buttons ----------

        /// <summary>The four arrow keys in one drawing.</summary>
        public static Sprite FourArrows => Get("cs-k-arrows", 96, p =>
        {
            // One arrowhead, met four times by folding the plane onto its upper quarter.
            var q = Mathf.Abs(p.x) > Mathf.Abs(p.y) ? new Vector2(p.y, Mathf.Abs(p.x)) : new Vector2(p.x, Mathf.Abs(p.y));
            return Triangle(q, new Vector2(0f, 0.96f), new Vector2(-0.38f, 0.42f), new Vector2(0.38f, 0.42f)) - 0.02f;
        });

        public static Sprite UpDown => Get("cs-k-updown", 96, p => Triangle(new Vector2(p.x, Mathf.Abs(p.y)), new Vector2(0f, 0.9f), new Vector2(-0.45f, 0.2f), new Vector2(0.45f, 0.2f)) - 0.02f);

        public static Sprite Dpad => Get("cs-k-dpad", 96, p => Mathf.Min(Box(p, new Vector2(0.28f, 0.84f)), Box(p, new Vector2(0.84f, 0.28f))) - 0.06f);

        /// <summary>The Menu button: three lines.</summary>
        public static Sprite PadMenu => Get("cs-k-menu", 96, p => Box(new Vector2(p.x, Mathf.Abs(p.y) < 0.24f ? p.y : Mathf.Abs(p.y) - 0.48f), new Vector2(0.62f, 0.06f)) - 0.05f);

        /// <summary>The View button: one window behind another.</summary>
        public static Sprite PadView => Get("cs-k-view", 96, p =>
        {
            float front = Box(p - new Vector2(0.18f, -0.18f), new Vector2(0.42f, 0.36f));
            float back = Mathf.Abs(Box(p - new Vector2(-0.18f, 0.18f), new Vector2(0.42f, 0.36f))) - 0.07f;
            return Mathf.Min(Mathf.Abs(front) - 0.07f, Mathf.Max(back, -(front - 0.14f)));
        });

        public static Sprite PadCross => Get("cs-k-cross", 96, p => Mathf.Min(
            Segment(p, new Vector2(-0.52f, -0.52f), new Vector2(0.52f, 0.52f)), Segment(p, new Vector2(-0.52f, 0.52f), new Vector2(0.52f, -0.52f))) - 0.1f);

        public static Sprite PadCircle => Get("cs-k-circle", 96, p => Mathf.Abs(Circle(p, 0.6f)) - 0.1f);

        public static Sprite PadSquare => Get("cs-k-square", 96, p => Mathf.Abs(Box(p, new Vector2(0.52f, 0.52f))) - 0.1f);

        public static Sprite PadTriangle => Get("cs-k-triangle", 96, p => Mathf.Abs(Triangle(p, new Vector2(0f, 0.68f), new Vector2(-0.66f, -0.46f), new Vector2(0.66f, -0.46f))) - 0.1f);

        // ---------- Verb icons, one per way of answering ----------

        public static Sprite Icon(InputKind input)
        {
            switch (input)
            {
                case InputKind.Tap: return Get("cs-i-tap", 96, p => Mathf.Min(Circle(p, 0.3f), Mathf.Abs(Circle(p, 0.72f)) - 0.09f));
                case InputKind.Hold: return Get("cs-i-hold", 96, p => Mathf.Min(Circle(p, 0.5f), Mathf.Abs(Circle(p, 0.82f)) - 0.07f));
                case InputKind.Swipe: return Get("cs-i-swipe", 96, p => Mathf.Min(
                    Segment(p, new Vector2(-0.75f, 0), new Vector2(0.5f, 0)) - 0.12f,
                    Triangle(p, new Vector2(0.9f, 0), new Vector2(0.35f, 0.45f), new Vector2(0.35f, -0.45f))));
                case InputKind.Mash: return Get("cs-i-mash", 96, p => Mathf.Min(Circle(p - new Vector2(0, 0.42f), 0.26f),
                    Mathf.Min(Circle(p - new Vector2(-0.45f, -0.32f), 0.26f), Circle(p - new Vector2(0.45f, -0.32f), 0.26f))));
                case InputKind.Wiggle: return Get("cs-i-wiggle", 96, p => Mathf.Min(
                    Segment(p, new Vector2(-0.5f, 0), new Vector2(0.5f, 0)) - 0.1f,
                    Mathf.Min(Triangle(p, new Vector2(-0.95f, 0), new Vector2(-0.45f, 0.42f), new Vector2(-0.45f, -0.42f)),
                        Triangle(p, new Vector2(0.95f, 0), new Vector2(0.45f, 0.42f), new Vector2(0.45f, -0.42f)))));
                case InputKind.Trace: return Get("cs-i-trace", 96, p => Mathf.Min(
                    Mathf.Min(Segment(p, new Vector2(-0.8f, -0.4f), new Vector2(-0.3f, 0.45f)), Segment(p, new Vector2(-0.3f, 0.45f), new Vector2(0.2f, -0.4f))),
                    Segment(p, new Vector2(0.2f, -0.4f), new Vector2(0.75f, 0.45f))) - 0.11f);
                case InputKind.Rhythm: return Get("cs-i-rhythm", 96, p => Mathf.Min(Circle(p - new Vector2(-0.6f, 0), 0.22f),
                    Mathf.Min(Circle(p - new Vector2(0, 0), 0.3f), Circle(p - new Vector2(0.6f, 0), 0.22f))));
                case InputKind.Drag: return Get("cs-i-drag", 96, p => Mathf.Min(Circle(p - new Vector2(0, -0.35f), 0.3f), Mathf.Min(
                    Segment(p, new Vector2(-0.55f, 0.35f), new Vector2(0.55f, 0.35f)) - 0.08f,
                    Mathf.Min(Triangle(p, new Vector2(-0.95f, 0.35f), new Vector2(-0.5f, 0.68f), new Vector2(-0.5f, 0.02f)),
                        Triangle(p, new Vector2(0.95f, 0.35f), new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.02f))))));
                case InputKind.Flick: return Get("cs-i-flick", 96, p => Mathf.Min(Circle(p - new Vector2(0, -0.55f), 0.32f), Mathf.Min(
                    Segment(p, new Vector2(0, -0.15f), new Vector2(0, 0.45f)) - 0.1f,
                    Triangle(p, new Vector2(0, 0.95f), new Vector2(-0.4f, 0.4f), new Vector2(0.4f, 0.4f)))));
                case InputKind.Target: return Get("cs-i-target", 96, p => Mathf.Min(Mathf.Abs(Circle(p, 0.6f)) - 0.08f, Mathf.Min(Circle(p, 0.18f),
                    Mathf.Min(Box(p, new Vector2(0.95f, 0.05f)), Box(p, new Vector2(0.05f, 0.95f))))));
                case InputKind.Memory: return Get("cs-i-memory", 96, p => Mathf.Min(
                    Mathf.Min(Circle(p - new Vector2(-0.42f, 0.42f), 0.28f), Circle(p - new Vector2(0.42f, 0.42f), 0.28f)),
                    Mathf.Min(Circle(p - new Vector2(-0.42f, -0.42f), 0.28f), Circle(p - new Vector2(0.42f, -0.42f), 0.28f))));
                default: return SoftDot;
            }
        }

        public static Sprite SoftDot => Get("cs-softdot", 64, p => Circle(p, 0.5f), 0.5f);

        public static Sprite Dot => Get("cs-dot", 64, p => Circle(p, 0.92f));

        public static Sprite Rounded => Art.SpriteFactory.Rounded(28);

        public static Sprite Get(string key, int size, Func<Vector2, float> shape, float softness = 0f)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var texture = NewTexture(size, TextureWrapMode.Clamp);
            var pixels = new Color32[size * size];
            float pixel = 2f / size;
            float soft = Mathf.Max(pixel, softness);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size * 2 - 1, (y + 0.5f) / size * 2 - 1);
                    float a = Mathf.Clamp01(0.5f - shape(p) / soft);
                    pixels[y * size + x] = new Color(1, 1, 1, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = key;
            Cache[key] = sprite;
            return sprite;
        }

        private static Texture2D NewTexture(int size, TextureWrapMode wrap) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = wrap, filterMode = FilterMode.Bilinear };

        private static float Circle(Vector2 p, float r) => p.magnitude - r;

        private static float Ellipse(Vector2 p, Vector2 r)
        {
            // A cheap ellipse bound: exact enough for icons.
            float k = new Vector2(p.x / r.x, p.y / r.y).magnitude;
            return (k - 1f) * Mathf.Min(r.x, r.y);
        }

        private static float Box(Vector2 p, Vector2 half)
        {
            var d = new Vector2(Mathf.Abs(p.x) - half.x, Mathf.Abs(p.y) - half.y);
            return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0);
        }

        private static float Rhombus(Vector2 p, float w, float h) => (Mathf.Abs(p.x) / w + Mathf.Abs(p.y) / h - 1f) * Mathf.Min(w, h) * 0.7f;

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        private static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            // Inigo Quilez's exact triangle distance.
            var e0 = b - a;
            var e1 = c - b;
            var e2 = a - c;
            var v0 = p - a;
            var v1 = p - b;
            var v2 = p - c;
            var pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            var pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            var pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            var d = Vector2.Min(Vector2.Min(
                    new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private static Vector2 Rotate(Vector2 p, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(a);
            float s = Mathf.Sin(a);
            return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y);
        }
    }
}
