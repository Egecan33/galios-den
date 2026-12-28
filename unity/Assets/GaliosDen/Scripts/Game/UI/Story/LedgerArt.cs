using System;
using GaliosDen.Core.Story;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Hexmother's own hand: the torn leaf her pages are written on, and
    /// the small ink drawing she left on each (tallies, a drum, her bird).
    /// The drawings are strokes laid on one white sheet the first time one is
    /// asked for, and take their ink where they are shown.
    /// </summary>
    public static class LedgerArt
    {
        public const int Cell = 160;
        private const int Columns = 6;

        /// <summary>The ink she writes with, and the red she used once.</summary>
        public static readonly Color Ink = new Color(0.2f, 0.13f, 0.1f);
        public static readonly Color RedInk = new Color(0.55f, 0.07f, 0.05f);

        private static Texture2D _sheet;
        private static Sprite[] _sketches;
        private static Texture2D _leafTexture;
        private static Sprite _leaf;
        private static byte[] _ink;
        private static int _width, _left, _bottom;

        /// <summary>The drawing on a page, white for tinting; null for a number that is no page.</summary>
        public static Sprite Sketch(int number)
        {
            if (_sheet == null || _sketches == null) Bake();
            return number >= 1 && number <= _sketches.Length ? _sketches[number - 1] : null;
        }

        public static Color InkOf(int number) => number == 22 ? RedInk : Ink;

        /// <summary>The leaf: old paper, torn along the left where it left the binding.</summary>
        public static Sprite Leaf
        {
            get
            {
                if (_leafTexture == null || _leaf == null) BakeLeaf();
                return _leaf;
            }
        }

        // ---------- The leaf ----------

        private const int LeafWidth = 320, LeafHeight = 400;

        /// <summary>The leaf's own shape: width by height.</summary>
        public const float LeafAspect = (float)LeafWidth / LeafHeight;

        private static void BakeLeaf()
        {
            var pixels = new Color32[LeafWidth * LeafHeight];
            var paper = new Color(0.86f, 0.78f, 0.61f);
            var stain = new Color(0.66f, 0.52f, 0.33f);
            var low = new float[LeafWidth];
            var high = new float[LeafWidth];
            for (int x = 0; x < LeafWidth; x++)
            {
                low[x] = 5f + 3f * Noise(x * 0.028f, 12.5f) + 1.4f * Noise(x * 0.3f, 2.2f);
                high[x] = LeafHeight - 5f - 3f * Noise(x * 0.031f, 21.5f) - 1.4f * Noise(x * 0.28f, 4.2f);
            }

            for (int y = 0; y < LeafHeight; y++)
            {
                // The tear wanders and has teeth; the other three edges are only worn.
                float torn = 4f + 26f * Noise(y * 0.019f, 3.1f) + 9f * Noise(y * 0.1f, 9.4f) + 4f * Noise(y * 0.42f, 1.7f);
                float right = LeafWidth - 5f - 3f * Noise(y * 0.03f, 5.2f) - 1.4f * Noise(y * 0.3f, 7.7f);
                for (int x = 0; x < LeafWidth; x++)
                {
                    float inside = Mathf.Min(Mathf.Min(x - torn, right - x), Mathf.Min(y - low[x], high[x] - y));
                    float alpha = Mathf.Clamp01(inside + 0.5f);
                    if (alpha <= 0f)
                    {
                        pixels[y * LeafWidth + x] = new Color32(220, 199, 156, 0);
                        continue;
                    }

                    float cloud = Noise(x * 0.012f, y * 0.012f) * 0.6f + Noise(x * 0.04f + 7f, y * 0.04f) * 0.4f;
                    float worn = Mathf.Exp(-inside * 0.045f);
                    var c = Color.Lerp(paper, stain, Mathf.Clamp01(cloud * 0.34f + worn * 0.5f - 0.06f));
                    // Fibres, and the light that catches the torn lip.
                    c *= 0.975f + 0.05f * Noise(x * 0.9f, y * 0.16f);
                    if (x - torn < 5f) c = Color.Lerp(c, new Color(0.96f, 0.91f, 0.79f), Mathf.Clamp01(1f - (x - torn) / 5f) * 0.75f);
                    // Folded once, across.
                    float fold = Mathf.Abs(y - LeafHeight * 0.47f);
                    if (fold < 3f) c *= 0.93f + 0.023f * fold;
                    c.a = alpha;
                    pixels[y * LeafWidth + x] = c;
                }
            }

            _leafTexture = new Texture2D(LeafWidth, LeafHeight, TextureFormat.RGBA32, false)
            {
                name = "LedgerLeaf",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };
            _leafTexture.SetPixels32(pixels);
            _leafTexture.Apply(false, true);
            _leaf = Sprite.Create(_leafTexture, new Rect(0, 0, LeafWidth, LeafHeight), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            _leaf.name = "ledger-leaf";
        }

        private static float Noise(float x, float y) => Mathf.Clamp01(Mathf.PerlinNoise(x + 31.7f, y + 17.3f));

        // ---------- The drawings ----------

        private static void Bake()
        {
            int count = LedgerPages.Count;
            int rows = (count + Columns - 1) / Columns;
            _width = Cell * Columns;
            int height = Cell * rows;
            _ink = new byte[_width * height];
            for (int i = 0; i < count; i++)
            {
                _left = i % Columns * Cell;
                _bottom = i / Columns * Cell;
                Draw(i + 1);
            }

            var pixels = new Color32[_ink.Length];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, _ink[i]);
            _ink = null;
            _sheet = new Texture2D(_width, height, TextureFormat.RGBA32, false)
            {
                name = "LedgerDrawings",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };
            _sheet.SetPixels32(pixels);
            _sheet.Apply(false, true);
            _sketches = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                _sketches[i] = Sprite.Create(_sheet, new Rect(i % Columns * Cell, i / Columns * Cell, Cell, Cell), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                _sketches[i].name = "ledger-" + (i + 1);
            }
        }

        private const float Pen = 0.03f, Fine = 0.019f, Broad = 0.046f;

        /// <summary>One drawing, in a square from -1 to 1.</summary>
        private static void Draw(int number)
        {
            switch (number)
            {
                case 1: // The Count: tallies
                    for (int row = 0; row < 2; row++)
                    {
                        float y = row == 0 ? 0.42f : -0.42f;
                        int marks = row == 0 ? 4 : 3;
                        for (int i = 0; i < marks; i++) Line(Broad, -0.52f + i * 0.28f, y + 0.27f, -0.56f + i * 0.28f + 0.03f * (i % 2), y - 0.27f);
                        if (row == 0) Line(Broad, -0.78f, y - 0.2f, 0.62f, y + 0.18f);
                    }

                    break;
                case 2: // Good Manners: a hat, tipped
                    Curve(Pen, -0.72f, -0.2f, -0.3f, -0.12f, 0.2f, 0.06f, 0.7f, 0.36f);
                    Curve(Pen, -0.72f, -0.2f, -0.66f, -0.34f, -0.1f, -0.22f, 0.45f, 0.06f, 0.7f, 0.36f);
                    Curve(Pen, -0.42f, -0.12f, -0.56f, 0.34f, -0.4f, 0.62f, 0.02f, 0.82f, 0.3f, 0.7f, 0.42f, 0.2f);
                    Curve(Fine, -0.47f, 0.04f, -0.05f, 0.12f, 0.38f, 0.34f);
                    Curve(Fine, -0.2f, -0.52f, 0.1f, -0.44f, 0.42f, -0.24f);
                    Curve(Fine, -0.02f, -0.72f, 0.3f, -0.62f, 0.62f, -0.4f);
                    break;
                case 3: // The One at the Gate: his key
                    Arc(Broad, -0.02f, 0.5f, 0.27f, 0f, 360f);
                    Arc(Fine, -0.02f, 0.5f, 0.15f, 0f, 360f);
                    Line(Broad, -0.02f, 0.22f, -0.02f, -0.78f);
                    Line(Pen, -0.12f, 0.16f, 0.08f, 0.16f);
                    Line(Broad, -0.02f, -0.74f, 0.3f, -0.74f);
                    Line(Broad, 0.28f, -0.74f, 0.28f, -0.58f);
                    Line(Broad, -0.02f, -0.5f, 0.24f, -0.5f);
                    Line(Pen, 0.22f, -0.5f, 0.22f, -0.38f);
                    break;
                case 4: // The Laugh: only the mouth
                    Curve(Broad, -0.78f, 0.24f, -0.4f, 0.1f, 0f, 0.06f, 0.4f, 0.1f, 0.78f, 0.24f);
                    Curve(Broad, -0.78f, 0.24f, -0.52f, -0.32f, 0f, -0.56f, 0.52f, -0.32f, 0.78f, 0.24f);
                    Curve(Fine, -0.62f, -0.08f, -0.3f, -0.2f, 0f, -0.24f, 0.3f, -0.2f, 0.62f, -0.08f);
                    for (int i = -2; i <= 2; i++) Line(Fine, i * 0.22f, 0.08f, i * 0.2f, -0.48f + Mathf.Abs(i) * 0.12f);
                    Line(Fine, -0.92f, 0.36f, -0.78f, 0.24f);
                    Line(Fine, 0.92f, 0.36f, 0.78f, 0.24f);
                    break;
                case 5: // Birds: one, going home
                    Bird(0.12f, 0.05f, 0.82f);
                    Curve(Fine, -0.8f, -0.62f, -0.4f, -0.52f, 0f, -0.6f, 0.4f, -0.5f, 0.82f, -0.58f);
                    break;
                case 6: // The Drum
                    Ellipse(Pen, -0.06f, 0.3f, 0.56f, 0.2f);
                    Curve(Pen, -0.62f, 0.3f, -0.64f, -0.1f, -0.6f, -0.42f);
                    Curve(Pen, 0.5f, 0.3f, 0.52f, -0.1f, 0.48f, -0.42f);
                    Curve(Pen, -0.6f, -0.42f, -0.36f, -0.6f, -0.06f, -0.65f, 0.24f, -0.6f, 0.48f, -0.42f);
                    Line(Fine, -0.6f, 0.2f, -0.36f, -0.56f, -0.16f, 0.1f, 0.06f, -0.63f, 0.26f, 0.12f, 0.46f, -0.44f);
                    Line(Broad, 0.12f, 0.38f, 0.74f, 0.8f);
                    Dot(0.08f, 0.35f, 0.075f);
                    break;
                case 7: // One Hand Between Them
                    Curve(Pen, -0.2f, -0.8f, -0.22f, -0.5f, -0.34f, -0.2f, -0.32f, 0.02f);
                    Curve(Pen, 0.2f, -0.8f, 0.2f, -0.52f, 0.34f, -0.26f, 0.32f, 0.02f);
                    Bone(-0.26f, 0.06f, -0.38f, 0.56f);
                    Bone(-0.08f, 0.1f, -0.12f, 0.74f);
                    Bone(0.1f, 0.1f, 0.14f, 0.7f);
                    Bone(0.27f, 0.05f, 0.4f, 0.5f);
                    Bone(-0.32f, -0.24f, -0.72f, 0.12f);
                    Curve(Fine, -0.14f, -0.7f, -0.1f, -0.36f, -0.18f, 0f);
                    Curve(Fine, 0.1f, -0.7f, 0.08f, -0.36f, 0.14f, 0f);
                    break;
                case 8: // That Chin, measured
                    Curve(Pen, 0.18f, 0.84f, 0.02f, 0.62f, -0.02f, 0.4f, -0.06f, 0.26f, -0.3f, 0.02f, -0.12f, -0.02f);
                    Curve(Pen, -0.12f, -0.02f, -0.2f, -0.12f, -0.12f, -0.18f, -0.2f, -0.27f, -0.1f, -0.34f);
                    Curve(Broad, -0.1f, -0.34f, -0.32f, -0.46f, -0.3f, -0.72f, -0.04f, -0.76f, 0.24f, -0.6f, 0.4f, -0.36f);
                    Curve(Fine, 0.1f, 0.34f, 0.2f, 0.4f, 0.3f, 0.34f);
                    Line(Fine, -0.62f, -0.34f, -0.62f, -0.78f);
                    Line(Fine, -0.72f, -0.34f, -0.52f, -0.34f);
                    Line(Fine, -0.72f, -0.78f, -0.52f, -0.78f);
                    break;
                case 9: // At Supper: a place laid
                    Ellipse(Pen, 0f, 0f, 0.42f, 0.42f);
                    Ellipse(Fine, 0f, 0f, 0.27f, 0.27f);
                    Line(Pen, -0.7f, 0.6f, -0.7f, -0.66f);
                    Curve(Fine, -0.84f, 0.62f, -0.84f, 0.3f, -0.7f, 0.2f, -0.56f, 0.3f, -0.56f, 0.62f);
                    Line(Pen, 0.7f, 0.1f, 0.7f, -0.66f);
                    Curve(Pen, 0.7f, 0.66f, 0.84f, 0.4f, 0.8f, 0.12f, 0.7f, 0.08f);
                    Line(Pen, 0.7f, 0.66f, 0.7f, 0.08f);
                    break;
                case 10: // With a Ruler: one line crossed out, very straight
                    Scrawl(0.56f, -0.72f, 0.6f, 3);
                    Scrawl(0.2f, -0.72f, 0.72f, 5);
                    Line(Broad, -0.82f, 0.2f, 0.82f, 0.2f);
                    Scrawl(-0.18f, -0.72f, 0.5f, 7);
                    Scrawl(-0.54f, -0.72f, 0.66f, 11);
                    break;
                case 11: // Two Boys
                    Boy(-0.36f, -0.7f, 0.86f);
                    Boy(0.4f, -0.7f, 1.34f);
                    Line(Fine, -0.84f, -0.72f, 0.88f, -0.72f);
                    break;
                case 12: // The Empty Line, and the sword of the one who would not say
                    Line(Pen, -0.86f, -0.5f, 0.2f, -0.5f);
                    Line(Broad, 0.42f, -0.8f, 0.42f, 0.42f);
                    Line(Fine, 0.42f, -0.8f, 0.36f, -0.66f);
                    Curve(Pen, 0.14f, 0.36f, 0.42f, 0.44f, 0.7f, 0.36f);
                    Line(Broad, 0.42f, 0.44f, 0.42f, 0.7f);
                    Dot(0.42f, 0.78f, 0.075f);
                    break;
                case 13: // One Evening: apart, under a moon
                    Curve(Pen, 0.5f, 0.86f, 0.28f, 0.74f, 0.24f, 0.5f, 0.42f, 0.32f, 0.62f, 0.34f);
                    Curve(Pen, 0.5f, 0.86f, 0.42f, 0.7f, 0.44f, 0.46f, 0.62f, 0.34f);
                    SkullAt(-0.56f, -0.38f, 0.25f);
                    SkullAt(0.06f, -0.52f, 0.21f);
                    SkullAt(0.62f, -0.36f, 0.23f);
                    break;
                case 14: // The Gold, weighed
                    Line(Pen, 0f, 0.66f, 0f, -0.66f);
                    Curve(Pen, -0.34f, -0.72f, 0f, -0.62f, 0.34f, -0.72f);
                    Line(Broad, -0.62f, 0.44f, 0.62f, 0.56f);
                    Line(Fine, -0.62f, 0.44f, -0.84f, -0.06f);
                    Line(Fine, -0.62f, 0.44f, -0.4f, -0.06f);
                    Curve(Pen, -0.86f, -0.06f, -0.62f, -0.26f, -0.38f, -0.06f);
                    Line(Fine, 0.62f, 0.56f, 0.4f, 0.08f);
                    Line(Fine, 0.62f, 0.56f, 0.84f, 0.08f);
                    Curve(Pen, 0.38f, 0.08f, 0.62f, -0.12f, 0.86f, 0.08f);
                    Ellipse(Fine, -0.7f, 0.02f, 0.1f, 0.05f);
                    Ellipse(Fine, -0.54f, 0.03f, 0.1f, 0.05f);
                    Ellipse(Fine, -0.62f, 0.12f, 0.1f, 0.05f);
                    break;
                case 15: // A Chair at Court
                    Chair(0f, -0.72f, 1f, false);
                    break;
                case 16: // Bread
                    Curve(Broad, -0.78f, -0.3f, -0.76f, 0.12f, -0.4f, 0.36f, 0f, 0.42f, 0.4f, 0.36f, 0.76f, 0.12f, 0.78f, -0.3f);
                    Curve(Broad, -0.78f, -0.3f, -0.4f, -0.4f, 0f, -0.42f, 0.4f, -0.4f, 0.78f, -0.3f);
                    for (int i = -1; i <= 1; i++) Curve(Pen, i * 0.36f - 0.12f, 0.24f - Mathf.Abs(i) * 0.06f, i * 0.36f, 0.06f, i * 0.36f + 0.05f, -0.14f);
                    break;
                case 17: // What It Is For: all the way in
                {
                    var spiral = new float[2 * 46];
                    for (int i = 0; i < 46; i++)
                    {
                        float t = i / 45f, a = t * Mathf.PI * 6.4f + 0.6f, r = 0.84f * Mathf.Pow(1f - t, 0.8f);
                        spiral[i * 2] = Mathf.Cos(a) * r;
                        spiral[i * 2 + 1] = Mathf.Sin(a) * r;
                    }

                    Curve(Pen, spiral);
                    Dot(0f, 0f, 0.06f);
                    break;
                }

                case 18: // Soon: another winter
                    for (int i = 0; i < 3; i++)
                    {
                        float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        var n = new Vector2(-d.y, d.x);
                        Line(Pen, -d.x * 0.8f, -d.y * 0.8f, d.x * 0.8f, d.y * 0.8f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            for (int k = 0; k < 2; k++)
                            {
                                var at = d * (side * (0.36f + k * 0.24f));
                                var tip = d * (side * (0.54f + k * 0.22f));
                                float w = 0.2f - k * 0.05f;
                                Line(Fine, tip.x + n.x * w, tip.y + n.y * w, at.x, at.y, tip.x - n.x * w, tip.y - n.y * w);
                            }
                        }
                    }

                    break;
                case 19: // Ours: the lines run together
                    Ellipse(Pen, -0.34f, 0.62f, 0.15f, 0.15f);
                    Ellipse(Pen, 0.34f, 0.62f, 0.15f, 0.15f);
                    Line(Pen, -0.18f, 0.62f, 0.18f, 0.62f);
                    Line(Pen, 0f, 0.62f, 0f, 0.22f);
                    Line(Pen, -0.6f, 0.02f, -0.6f, 0.22f, 0.6f, 0.22f, 0.6f, 0.02f);
                    Ellipse(Pen, -0.6f, -0.12f, 0.13f, 0.13f);
                    Ellipse(Pen, 0.6f, -0.12f, 0.13f, 0.13f);
                    Line(Pen, 0.6f, -0.26f, 0.6f, -0.44f);
                    for (int i = 0; i < 4; i++) Ellipse(Fine, 0.02f + i * 0.27f, -0.6f, 0.09f, 0.09f);
                    Line(Fine, 0.02f, -0.5f, 0.02f, -0.44f, 0.83f, -0.44f, 0.83f, -0.5f);
                    break;
                case 20: // Louder
                    Dot(-0.66f, 0f, 0.09f);
                    for (int i = 0; i < 4; i++) Arc(i == 3 ? Broad : Pen, -0.66f, 0f, 0.34f + i * 0.33f, -38f, 38f);
                    break;
                case 21: // The Chair
                    Chair(0f, -0.8f, 1.02f, true);
                    break;
                case 22: // Red Eyes
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * 0.42f;
                        Curve(Broad, x - 0.3f, 0.02f, x - 0.1f, 0.18f, x + 0.12f, 0.16f, x + 0.3f, 0f);
                        Curve(Pen, x - 0.3f, 0.02f, x - 0.08f, -0.14f, x + 0.12f, -0.14f, x + 0.3f, 0f);
                        Dot(x, 0.02f, 0.1f);
                        Line(Pen, x - side * 0.3f, 0.3f, x + side * 0.22f, 0.44f);
                    }

                    break;
                case 23: // The Stairs, and what she left on them
                    Line(Broad, -0.86f, 0.62f, -0.5f, 0.62f, -0.5f, 0.24f, -0.1f, 0.24f, -0.1f, -0.16f, 0.32f, -0.16f, 0.32f, -0.56f, 0.86f, -0.56f);
                    Line(Fine, -0.42f, 0.3f, -0.3f, 0.36f, -0.14f, 0.3f, -0.26f, 0.25f, -0.42f, 0.3f);
                    Line(Fine, 0f, -0.1f, 0.1f, -0.03f, 0.27f, -0.09f, 0.16f, -0.15f, 0f, -0.1f);
                    Line(Fine, 0.42f, -0.5f, 0.56f, -0.42f, 0.74f, -0.49f, 0.6f, -0.55f, 0.42f, -0.5f);
                    break;
                default: // For You: room for a name, and the bird
                    Bird(0.05f, 0.24f, 0.9f);
                    Line(Pen, -0.72f, -0.62f, 0.72f, -0.62f);
                    break;
            }
        }

        /// <summary>Her bird: two strokes for the wings, one for the body, a tail and an eye. Always the same bird.</summary>
        private static void Bird(float x, float y, float size)
        {
            void Stroke(float width, params float[] points)
            {
                for (int i = 0; i < points.Length; i += 2)
                {
                    points[i] = x + points[i] * size;
                    points[i + 1] = y + points[i + 1] * size;
                }

                Curve(width, points);
            }

            Stroke(Broad, -0.78f, -0.16f, -0.4f, -0.2f, 0f, -0.18f, 0.36f, -0.02f, 0.56f, 0.12f);
            Stroke(Pen, 0.56f, 0.12f, 0.5f, 0.26f, 0.34f, 0.26f, 0.16f, 0.1f);
            Stroke(Pen, 0.55f, 0.2f, 0.66f, 0.18f, 0.76f, 0.12f);
            Stroke(Broad, 0.12f, 0.1f, -0.06f, 0.42f, -0.36f, 0.66f, -0.74f, 0.74f);
            Stroke(Pen, -0.74f, 0.74f, -0.6f, 0.36f, -0.34f, 0.06f, -0.1f, -0.1f);
            Stroke(Fine, -0.78f, -0.16f, -0.86f, -0.04f, -0.92f, 0f);
            Stroke(Fine, -0.78f, -0.16f, -0.9f, -0.24f, -0.98f, -0.24f);
            Dot(x + 0.42f * size, y + 0.17f * size, 0.035f * size);
        }

        private static void Boy(float x, float ground, float size)
        {
            float head = ground + 0.86f * size;
            Ellipse(Pen, x, head, 0.13f * size, 0.14f * size);
            Line(Pen, x, head - 0.14f * size, x, ground + 0.34f * size);
            Line(Pen, x - 0.15f * size, ground, x, ground + 0.34f * size, x + 0.15f * size, ground);
            Line(Pen, x - 0.2f * size, ground + 0.42f * size, x, ground + 0.62f * size, x + 0.2f * size, ground + 0.42f * size);
        }

        private static void Bone(float ax, float ay, float bx, float by)
        {
            float mx = Mathf.Lerp(ax, bx, 0.52f), my = Mathf.Lerp(ay, by, 0.52f);
            Line(Pen, ax, ay, mx, my);
            Line(Pen, Mathf.Lerp(ax, bx, 0.62f), Mathf.Lerp(ay, by, 0.62f), bx, by);
            Dot(mx, my, 0.048f);
            Dot(bx, by, 0.05f);
        }

        private static void SkullAt(float x, float y, float r)
        {
            Arc(Pen, x, y, r, -36f, 216f);
            Line(Pen, x - r * 0.8f, y - r * 0.6f, x - r * 0.42f, y - r * 1.15f, x + r * 0.42f, y - r * 1.15f, x + r * 0.8f, y - r * 0.6f);
            Dot(x - r * 0.4f, y - r * 0.05f, r * 0.24f);
            Dot(x + r * 0.4f, y - r * 0.05f, r * 0.24f);
        }

        private static void Chair(float x, float ground, float size, bool great)
        {
            float w = 0.42f * size, seat = ground + 0.66f * size, top = ground + (great ? 1.5f : 1.36f) * size;
            Line(Broad, x - w, ground, x - w, top);
            Line(Broad, x + w, ground, x + w, top);
            Line(Broad, x - w, seat, x + w, seat);
            Line(Fine, x - w, seat - 0.1f * size, x + w, seat - 0.1f * size);
            if (great)
            {
                // Tall, with points, and a cushion nobody has pressed flat.
                Curve(Pen, x - w, top, x - w * 0.5f, top - 0.14f * size, x, top + 0.1f * size, x + w * 0.5f, top - 0.14f * size, x + w, top);
                Dot(x - w, top + 0.05f, 0.06f);
                Dot(x + w, top + 0.05f, 0.06f);
                Dot(x, top + 0.14f * size, 0.05f);
                Curve(Pen, x - w * 0.8f, seat + 0.04f * size, x - w * 0.5f, seat + 0.18f * size, x + w * 0.5f, seat + 0.18f * size, x + w * 0.8f, seat + 0.04f * size);
                Line(Pen, x - w, seat + 0.36f * size, x - w * 1.5f, seat + 0.36f * size, x - w * 1.5f, ground);
                Line(Pen, x + w, seat + 0.36f * size, x + w * 1.5f, seat + 0.36f * size, x + w * 1.5f, ground);
            }
            else
            {
                Curve(Pen, x - w, top - 0.04f * size, x, top + 0.06f * size, x + w, top - 0.04f * size);
                Line(Pen, x - w, top - 0.26f * size, x + w, top - 0.26f * size);
                Line(Fine, x - w * 0.35f, top - 0.26f * size, x - w * 0.35f, seat);
                Line(Fine, x + w * 0.35f, top - 0.26f * size, x + w * 0.35f, seat);
            }
        }

        /// <summary>A line of writing too small to read.</summary>
        private static void Scrawl(float y, float from, float to, int seed)
        {
            int steps = Mathf.RoundToInt((to - from) / 0.07f);
            var points = new float[steps * 2];
            for (int i = 0; i < steps; i++)
            {
                points[i * 2] = Mathf.Lerp(from, to, i / (steps - 1f));
                points[i * 2 + 1] = y + (i % 2 == 0 ? 1f : -1f) * (0.03f + 0.07f * Noise(i * 0.7f, seed * 3.3f));
            }

            Curve(Fine, points);
        }

        // ---------- The pen ----------

        private static void Dot(float x, float y, float r) => Segment(new Vector2(x, y), new Vector2(x + 0.001f, y), r, r);

        private static void Arc(float width, float cx, float cy, float r, float from, float to) => Oval(width, cx, cy, r, r, from, to);

        private static void Ellipse(float width, float cx, float cy, float rx, float ry) => Oval(width, cx, cy, rx, ry, 8f, 372f);

        private static void Oval(float width, float cx, float cy, float rx, float ry, float from, float to)
        {
            int steps = Mathf.Max(6, Mathf.CeilToInt((to - from) / 14f));
            var points = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
                points[i] = new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
            }

            Stroke(width, points);
        }

        private static void Line(float width, params float[] xy) => Stroke(width, Points(xy));

        /// <summary>A smooth line through the points.</summary>
        private static void Curve(float width, params float[] xy)
        {
            var p = Points(xy);
            const int fine = 7;
            var smooth = new Vector2[(p.Length - 1) * fine + 1];
            for (int i = 0; i < p.Length - 1; i++)
            {
                var a = p[Mathf.Max(0, i - 1)];
                var b = p[i];
                var c = p[i + 1];
                var d = p[Mathf.Min(p.Length - 1, i + 2)];
                for (int k = 0; k < fine; k++)
                {
                    float t = k / (float)fine;
                    smooth[i * fine + k] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
                }
            }

            smooth[smooth.Length - 1] = p[p.Length - 1];
            Stroke(width, smooth);
        }

        private static Vector2[] Points(float[] xy)
        {
            var points = new Vector2[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return points;
        }

        /// <summary>The pen presses and lifts: the line swells a little and ends thinner than it began.</summary>
        private static void Stroke(float width, Vector2[] points)
        {
            float length = 0f;
            for (int i = 1; i < points.Length; i++) length += (points[i] - points[i - 1]).magnitude;
            float run = 0f;
            for (int i = 1; i < points.Length; i++)
            {
                float before = run;
                run += (points[i] - points[i - 1]).magnitude;
                Segment(points[i - 1], points[i], width * Press(before, length, points[0]), width * Press(run, length, points[0]));
            }
        }

        private static float Press(float at, float length, Vector2 seed) =>
            (0.78f + 0.5f * Noise(at * 2.3f + seed.x * 5f, seed.y * 5f)) * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01((at - length + 0.22f) / 0.22f));

        private static void Segment(Vector2 a, Vector2 b, float ra, float rb)
        {
            const float half = Cell * 0.5f;
            const float scale = half * 0.94f;
            float r = Mathf.Max(ra, rb) * scale + 1.5f;
            var pa = new Vector2(half + a.x * scale, half + a.y * scale);
            var pb = new Vector2(half + b.x * scale, half + b.y * scale);
            int x0 = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(pa.x, pb.x) - r)), x1 = Mathf.Min(Cell - 2, Mathf.CeilToInt(Mathf.Max(pa.x, pb.x) + r));
            int y0 = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(pa.y, pb.y) - r)), y1 = Mathf.Min(Cell - 2, Mathf.CeilToInt(Mathf.Max(pa.y, pb.y) + r));
            var along = pb - pa;
            float square = Mathf.Max(1e-5f, along.sqrMagnitude);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f) - pa;
                    float t = Mathf.Clamp01(Vector2.Dot(p, along) / square);
                    float distance = (p - along * t).magnitude - Mathf.Lerp(ra, rb, t) * scale;
                    byte ink = (byte)(Mathf.Clamp01(0.5f - distance) * 255f);
                    int i = (_bottom + y) * _width + _left + x;
                    if (ink > _ink[i]) _ink[i] = ink;
                }
            }
        }
    }
}
