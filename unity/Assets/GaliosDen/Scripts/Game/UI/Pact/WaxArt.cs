using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The two textures a wax seal is made of, drawn once in grey and tinted: the
    /// lump of wax with the ring the stamp left in it, and the cracks that open
    /// across it and glow once the condition is sworn.
    /// </summary>
    internal static class WaxArt
    {
        private const int Size = 192;

        private static Sprite _lump, _cracks;

        internal static Sprite Lump
        {
            get
            {
                if (_lump != null) return _lump;
                const int wide = Size + 2;
                var relief = new float[wide * wide];
                for (int y = 0; y < wide; y++)
                {
                    for (int x = 0; x < wide; x++) relief[y * wide + x] = Height((x - 0.5f) / Size * 2f - 1f, (y - 0.5f) / Size * 2f - 1f);
                }

                var pixels = new Color32[Size * Size];
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        float px = (x + 0.5f) / Size * 2f - 1f, py = (y + 0.5f) / Size * 2f - 1f;
                        int at = (y + 1) * wide + x + 1;
                        float dx = relief[at + 1] - relief[at - 1], dy = relief[at + wide] - relief[at - wide];
                        float shade = 0.62f + (dx * 0.6f - dy * 0.8f) * 7.5f;
                        // Wax is wet-looking: a small hard glint on the shoulder that faces the light.
                        float glint = Mathf.Clamp01((shade - 0.94f) * 3f) * 0.35f;
                        byte g = (byte)(Mathf.Clamp(shade + glint, 0.16f, 1f) * 255f);
                        float edge = Edge(px, py) - Mathf.Sqrt(px * px + py * py);
                        pixels[y * Size + x] = new Color32(g, g, g, (byte)(Mathf.Clamp01(edge * Size * 0.5f) * 255f));
                    }
                }

                return _lump = Make("WaxLump", pixels);
            }
        }

        internal static Sprite Cracks
        {
            get
            {
                if (_cracks != null) return _cracks;
                var random = new System.Random(17);
                const int arms = 7, steps = 6;
                var from = new Vector2[arms * steps + arms * 2];
                var to = new Vector2[from.Length];
                int n = 0;
                for (int arm = 0; arm < arms; arm++)
                {
                    float angle = (arm + (float)random.NextDouble() * 0.5f) / arms * Mathf.PI * 2f;
                    var at = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.12f;
                    for (int s = 0; s < steps; s++)
                    {
                        float turn = angle + ((float)random.NextDouble() - 0.5f) * 1.5f;
                        var next = at + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 0.145f;
                        from[n] = at;
                        to[n++] = next;
                        if (s == 2 || s == 4)
                        {
                            float off = turn + (s == 2 ? 0.9f : -0.8f);
                            from[n] = next;
                            to[n++] = next + new Vector2(Mathf.Cos(off), Mathf.Sin(off)) * 0.17f;
                        }

                        at = next;
                    }
                }

                // How far each pixel is from the nearest crack; a crack only looks at the pixels its glow can reach.
                const float reach = 0.18f;
                var near = new float[Size * Size];
                for (int i = 0; i < near.Length; i++) near[i] = 1f;
                for (int i = 0; i < n; i++)
                {
                    int x0 = Pixel(Mathf.Min(from[i].x, to[i].x) - reach), x1 = Pixel(Mathf.Max(from[i].x, to[i].x) + reach);
                    int y0 = Pixel(Mathf.Min(from[i].y, to[i].y) - reach), y1 = Pixel(Mathf.Max(from[i].y, to[i].y) + reach);
                    for (int y = y0; y <= y1; y++)
                    {
                        for (int x = x0; x <= x1; x++)
                        {
                            float d = Segment(new Vector2((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f), from[i], to[i]);
                            if (d < near[y * Size + x]) near[y * Size + x] = d;
                        }
                    }
                }

                var pixels = new Color32[Size * Size];
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        float px = (x + 0.5f) / Size * 2f - 1f, py = (y + 0.5f) / Size * 2f - 1f, d = near[y * Size + x];
                        float line = Mathf.Clamp01(1f - d / 0.022f);
                        float bloom = Mathf.Max(0f, Mathf.Exp(-d * 22f) - 0.02f) * 0.42f;
                        float inside = Mathf.Clamp01((Edge(px, py) - 0.03f - Mathf.Sqrt(px * px + py * py)) * 14f);
                        pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(line + bloom) * inside * 255f));
                    }
                }

                return _cracks = Make("WaxCracks", pixels);
            }
        }

        private static int Pixel(float at) => Mathf.Clamp(Mathf.FloorToInt((at + 1f) * 0.5f * Size), 0, Size - 1);

        private static Sprite Make(string name, Color32[] pixels)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            return sprite;
        }

        /// <summary>Where the wax ran to before it set.</summary>
        private static float Edge(float x, float y)
        {
            float a = Mathf.Atan2(y, x);
            return 0.88f + 0.045f * Mathf.Sin(a * 3f + 0.7f) + 0.032f * Mathf.Sin(a * 5f + 2.1f) + 0.02f * Mathf.Sin(a * 9f + 4f);
        }

        private static float Height(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float edge = Edge(x, y);
            // A thick rounded shoulder outside, a flat floor where the stamp stood, and its thin line inside that.
            float shoulder = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Clamp01((r - 0.76f) / Mathf.Max(0.02f, edge - 0.76f)), 2f))) * 0.12f;
            float floor = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((r - 0.6f) / 0.1f));
            float line = Mathf.Clamp01(1f - Mathf.Abs(r - 0.52f) / 0.03f) * 0.016f;
            return shoulder * floor + line;
        }

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.00001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }
    }
}
