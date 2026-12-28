using System;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// What genes do to the class outfit: a palette shift over the whole
    /// outfit (the family's crest colour, skin and hair never change), a cape
    /// style (short, patched, tattered, charred, torn or grand) applied to
    /// whatever hangs off the back, and overlays that each sit on their own
    /// part of the body (sleeves, knees, chest, neck), so several never fight.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        // ---------- Palettes ----------

        private struct DyeSpec
        {
            public float Hue;
            public float HueAmount;
            public float Sat;
            public float Val;
            public Color Wash;
            public float WashAmount;
            public bool Clash;

            public DyeSpec(float hue, float hueAmount, float sat, float val, int wash, float washAmount, bool clash = false)
            {
                Hue = hue;
                HueAmount = hueAmount;
                Sat = sat;
                Val = val;
                Wash = Palette.Hex(wash);
                WashAmount = washAmount;
                Clash = clash;
            }
        }

        private static DyeSpec SpecFor(Dye dye)
        {
            switch (dye)
            {
                case Dye.Neat: return new DyeSpec(-1f, 0f, 0.8f, 1.02f, 0xE6E4EE, 0.12f);
                case Dye.Sunrise: return new DyeSpec(0.08f, 0.75f, 1.1f, 1.02f, 0xF2BE74, 0.15f);
                case Dye.Bright: return new DyeSpec(-1f, 0f, 1.2f, 1.1f, 0xFFFFFF, 0f);
                case Dye.Earthy: return new DyeSpec(0.09f, 0.8f, 0.75f, 0.88f, 0x7A5A36, 0.12f);
                case Dye.Faded: return new DyeSpec(-1f, 0f, 0.5f, 0.95f, 0xD8D0C0, 0.25f);
                case Dye.Pastel: return new DyeSpec(-1f, 0f, 0.65f, 1.04f, 0xEFC8DC, 0.32f);
                case Dye.Dark: return new DyeSpec(-1f, 0f, 0.7f, 0.6f, 0x41394C, 0.22f);
                case Dye.Fiery: return new DyeSpec(0.06f, 0.9f, 1.3f, 1.04f, 0xC8743E, 0.55f);
                case Dye.Charred: return new DyeSpec(-1f, 0f, 0.6f, 0.5f, 0x41394C, 0.18f);
                case Dye.Pale: return new DyeSpec(-1f, 0f, 0.45f, 1.0f, 0xBFC8E6, 0.4f);
                case Dye.Icy: return new DyeSpec(0.55f, 0.5f, 0.8f, 1.12f, 0xCFEFFF, 0.28f);
                case Dye.Cursed: return new DyeSpec(0.78f, 0.5f, 0.9f, 0.7f, 0x3A1A4A, 0.15f);
                case Dye.Clash: return new DyeSpec(-1f, 0f, 1f, 1.05f, 0xFFFFFF, 0f, true);
                case Dye.Stone: return new DyeSpec(-1f, 0f, 0.3f, 0.95f, 0x8E8B9A, 0.35f);
                case Dye.Sky: return new DyeSpec(0.57f, 0.45f, 0.9f, 1.04f, 0xB4D0EC, 0.2f);
                case Dye.Gilded: return new DyeSpec(0.1f, 0.85f, 1.1f, 1.02f, 0xEDAF44, 0.22f);
                case Dye.Spirit: return new DyeSpec(0.76f, 0.6f, 0.9f, 0.85f, 0xB98CFF, 0.2f);
                case Dye.Fog: return new DyeSpec(-1f, 0f, 0.35f, 1f, 0xC8D0DC, 0.4f);
                case Dye.Blaze: return new DyeSpec(0.04f, 0.9f, 1.3f, 1f, 0xFF6A1A, 0.2f);
                case Dye.Moon: return new DyeSpec(0.64f, 0.55f, 0.7f, 0.65f, 0x1E2A5A, 0.2f);
                case Dye.Ruby: return new DyeSpec(0.98f, 0.85f, 1.2f, 0.85f, 0xC8202E, 0.15f);
                case Dye.Ghost: return new DyeSpec(-1f, 0f, 0.3f, 1f, 0x8FCDE4, 0.35f);
                case Dye.Treasure: return new DyeSpec(0.105f, 0.85f, 1.15f, 1f, 0xEDAF44, 0.15f);
                case Dye.Rose: return new DyeSpec(0.94f, 0.8f, 1.05f, 1.02f, 0xE88AAE, 0.2f);
                case Dye.Ink: return new DyeSpec(-1f, 0f, 0.15f, 0.8f, 0x2A2A3A, 0.25f);
                default: return new DyeSpec(-1f, 0f, 1f, 1f, 0xFFFFFF, 0f);
            }
        }

        /// <summary>The outfit palette filter for this heir, or null. The bloodline's colours are never touched.</summary>
        private static Func<Color, Color> DyeFilter(Frame f)
        {
            if (f.T.Dye == Dye.None) return null;
            var spec = SpecFor(f.T.Dye);
            var keep = new[] { f.Skin, f.SkinShade, f.Blush, f.Hair, f.Brow, f.Crest, f.CrestDark, f.CrestShade, f.Eyes, EyeWhite, Pupil, Mouth };
            return c =>
            {
                for (int i = 0; i < keep.Length; i++)
                {
                    if (Same(keep[i], c)) return c;
                }

                return Recolor(spec, c);
            };
        }

        private static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f && Mathf.Abs(a.b - b.b) < 0.002f;

        private static Color Recolor(DyeSpec spec, Color c)
        {
            float alpha = c.a;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (spec.Clash)
            {
                // Colorblind dresses by brightness alone: the lights turn ochre and the darks cobalt, and
                // every shade keeps its value, so the outfit still reads in grey.
                bool light = v > 0.6f;
                h = light ? 0.087f : 0.64f;
                s = Mathf.Max(s, light ? 0.55f : 0.62f);
            }
            else if (spec.Hue >= 0f && s > 0.08f)
            {
                h = Mathf.Repeat(h + Mathf.DeltaAngle(h * 360f, spec.Hue * 360f) / 360f * spec.HueAmount, 1f);
            }

            s = Mathf.Clamp01(s * spec.Sat);
            v = Mathf.Clamp01(v * spec.Val);
            var result = Color.HSVToRGB(h, s, v);
            if (spec.WashAmount > 0f) result = Color.Lerp(result, spec.Wash, spec.WashAmount);
            result.a = alpha;
            return result;
        }

        // ---------- Capes ----------

        /// <summary>How long capes, coat tails and pelts hang for the composed cape style.</summary>
        private static float CapeLength(Frame f)
        {
            switch (f.T.Cape)
            {
                case CapeStyle.Short: return 0.62f;
                case CapeStyle.Grand: return 1.12f;
                case CapeStyle.Torn: return 0.9f;
                default: return 1f;
            }
        }

        private static float CapeWidth(Frame f) => f.T.Cape == CapeStyle.Grand ? 1.3f : 1f;

        /// <summary>
        /// A folded cape (see <see cref="HeroShapes.Cape"/>) in the composed cape style: the cloth, its darker lining and its lower
        /// edge. Hems, patches, stripes and burns are cut from the same folds, so they lie on the cloth instead of cutting through it.
        /// </summary>
        private static void FoldedCape(Frame f, Transform pivot, Vector3 at, Vector3 size, Vector3 euler, bool split, Color cloth, Color lining)
        {
            var k = f.Kit;
            var turn = Quaternion.Euler(euler);
            bool torn = f.T.Cape == CapeStyle.Tattered || f.T.Cape == CapeStyle.Torn;
            k.Custom(pivot, torn ? HeroShapes.CapeTorn(split, false) : HeroShapes.Cape(split), at, size, cloth, euler);
            k.Custom(pivot, torn ? HeroShapes.CapeTorn(split, true) : HeroShapes.CapeLining(split), at, size, lining, euler);

            Vector3 On(int side, float along, float down, float lift)
            {
                var p = HeroShapes.CapePoint(side, along, down, split, out var normal);
                return at + turn * (Vector3.Scale(p, size) + normal * lift);
            }

            void Band(float from, float to, Color c, float glow) => k.Custom(pivot, HeroShapes.CapeBand(split, from, to), at, size, c, euler, glow);
            void Patch(int side, float along, float wide, float down, float tall, Color c) =>
                k.Custom(pivot, HeroShapes.CapePatch(split, side, along - wide * 0.5f, along + wide * 0.5f, down - tall * 0.5f, down + tall * 0.5f), at, size, c, euler);

            switch (f.T.Cape)
            {
                case CapeStyle.Tattered:
                    k.Ball(pivot, On(1, 0.52f, 0.76f, 0.002f), new Vector3(0.07f, 0.08f, 0.016f), Palette.Night, euler);
                    k.Ball(pivot, On(-1, 0.4f, 0.62f, 0.002f), new Vector3(0.045f, 0.055f, 0.016f), Palette.Night, euler);
                    break;
                case CapeStyle.Torn:
                    // Berserker: the gold hem is gone, the cloth ripped into long points, one long slash on one side only.
                    k.Custom(pivot, ShapeMeshes.Wedge, On(1, 0.5f, 0.76f, 0.003f), new Vector3(0.075f, 0.13f, 0.014f), Palette.Night, euler + new Vector3(0, 0, 24f));
                    break;
                case CapeStyle.Charred:
                    Band(0.88f, 1.012f, Soot, 0f);
                    // The dye that chars the cloth leaves the embers alone.
                    var dye = k.Filter;
                    k.Filter = null;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            float along = 0.2f + i * 0.23f;
                            k.Ball(pivot, On(side, along, 0.885f + (i % 2) * 0.03f, 0.007f), new Vector3(0.05f, 0.034f, 0.024f), Glow(Ember, 2.4f), euler, 2.4f);
                        }
                    }

                    k.Filter = dye;
                    break;
                case CapeStyle.Trimmed:
                    // Silver Tongue: a silver band, a thin line above it and tassels along the hem.
                    Band(0.93f, 1.012f, Glow(Silver, 0.45f), 0.45f);
                    Band(0.865f, 0.885f, Glow(Silver, 0.45f), 0.45f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int i = 0; i < 4; i++) k.Cone(pivot, On(side, 0.17f + i * 0.24f, 1.06f, -0.01f), new Vector3(0.045f, 0.08f, 0.035f), Glow(Silver, 0.4f), euler + new Vector3(0, 0, 180), 0.4f);
                    }

                    break;
                case CapeStyle.Coins:
                    // Magpie: coins and odd shiny things sewn all along the hem.
                    Band(0.95f, 1.012f, Glow(GoldDark, 0.2f), 0.2f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            k.Can(pivot, On(side, 0.14f + i * 0.19f, 0.985f + (i % 2) * 0.05f, 0.016f), new Vector3(0.075f, 0.008f, 0.075f), Glow(i % 3 == 2 ? Silver : Gold, 0.6f), euler + new Vector3(90, 0, 0), 0.6f);
                        }
                    }

                    break;
                case CapeStyle.Patched:
                    Band(0.93f, 1.012f, Gold, 0.1f);
                    Patch(-1, 0.6f, 0.42f, 0.74f, 0.15f, Palette.Hex(0xC9A66B));
                    Patch(1, 0.55f, 0.36f, 0.5f, 0.14f, Palette.Hex(0x5CA0D8));
                    for (int i = 0; i < 4; i++)
                    {
                        k.Box(pivot, On(-1, 0.45f + i * 0.1f, 0.665f, 0.012f), new Vector3(0.008f, 0.034f, 0.008f), Ivory, euler);
                        k.Box(pivot, On(1, 0.42f + i * 0.085f, 0.43f, 0.012f), new Vector3(0.008f, 0.034f, 0.008f), Ivory, euler);
                    }

                    break;
                case CapeStyle.Motley:
                {
                    // Colorblind: stripes on one side, dots on the other, picked by brightness rather than hue,
                    // so the pattern still reads with no colour at all.
                    var deep = Color.Lerp(Cobalt, Navy, 0.35f);
                    var pale = Color.Lerp(Ochre, Color.white, 0.35f);
                    Band(0.93f, 1.012f, deep, 0f);
                    for (int i = 0; i < 3; i++) Patch(-1, 0.3f + i * 0.27f, 0.15f, 0.71f, 0.42f, i % 2 == 0 ? deep : pale);
                    for (int i = 0; i < 5; i++)
                    {
                        float along = i < 3 ? 0.27f + i * 0.28f : i == 3 ? 0.4f : 0.7f;
                        HeroShapes.CapePoint(1, along, i < 3 ? 0.84f : 0.64f, split, out var facing);
                        k.Ball(pivot, On(1, along, i < 3 ? 0.84f : 0.64f, 0.002f), new Vector3(0.068f, 0.068f, 0.03f), pale, (turn * Quaternion.LookRotation(facing)).eulerAngles);
                    }

                    break;
                }

                case CapeStyle.Grand:
                    Band(0.925f, 1.012f, Glow(Gold, 0.4f), 0.4f);
                    Band(0.875f, 0.892f, Glow(Gold, 0.4f), 0.4f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int i = 0; i < 4; i++) k.Pill(pivot, On(side, 0.17f + i * 0.24f, 1.05f, -0.01f), new Vector3(0.03f, 0.045f, 0.03f), Glow(Gold, 0.35f), euler, 0.35f);
                    }

                    break;
                default:
                    Band(0.93f, 1.012f, Gold, 0.1f);
                    break;
            }
        }

        /// <summary>
        /// Decorates the bottom edge of a hanging panel: <paramref name="at"/>
        /// is the middle of the edge in the pivot's space, <paramref name="width"/>
        /// its width, <paramref name="euler"/> the panel's turn.
        /// </summary>
        private static void Hem(Frame f, Transform pivot, Vector3 at, float width, Vector3 euler, Color cloth)
        {
            var k = f.Kit;
            var turn = Quaternion.Euler(euler);
            var dark = Color.Lerp(cloth, Palette.Night, 0.3f);
            switch (f.T.Cape)
            {
                case CapeStyle.Tattered:
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i / 3f - 0.5f) * width * 0.85f;
                        float len = 0.1f + (i % 2) * 0.08f;
                        k.Custom(pivot, ShapeMeshes.Wedge, at + turn * new Vector3(x, -len * 0.5f, 0), new Vector3(width * 0.3f, len, 0.03f), i % 2 == 0 ? cloth : dark, euler + new Vector3(0, 0, 180));
                    }

                    k.Ball(pivot, at + turn * new Vector3(width * 0.15f, 0.2f, -0.02f), new Vector3(0.07f, 0.06f, 0.02f), Palette.Night, euler);
                    break;
                case CapeStyle.Torn:
                {
                    // Berserker: the gold hem is gone, the cloth ripped into long points of uneven length.
                    var points = ShapeMeshes.Wedge;
                    bool right = at.x > 0f;
                    k.Box(pivot, at + turn * new Vector3(0, 0f, -0.014f), new Vector3(width * 1.05f, 0.1f, 0.05f), cloth, euler);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (i - 1) * width * 0.35f;
                        float len = i == 1 ? (right ? 0.22f : 0.33f) : i == 0 ? (right ? 0.33f : 0.24f) : (right ? 0.27f : 0.2f);
                        k.Custom(pivot, points, at + turn * new Vector3(x, 0.04f - len * 0.5f, -0.014f - i * 0.004f), new Vector3(width * (0.44f - i * 0.02f), len, 0.03f),
                            Color.Lerp(cloth, dark, i == 1 ? 0.75f : 0.3f), euler + new Vector3(0, 0, 180f + (i - 1) * 6f));
                    }

                    // One hole, on one side only.
                    if (right) k.Custom(pivot, points, at + turn * new Vector3(width * 0.05f, 0.17f, -0.034f), new Vector3(width * 0.24f, 0.11f, 0.02f), Palette.Night, euler + new Vector3(0, 0, 24f));
                }

                    break;
                case CapeStyle.Charred:
                    k.Box(pivot, at + turn * new Vector3(0, 0.03f, 0.005f), new Vector3(width * 1.02f, 0.1f, 0.05f), Soot, euler);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (i - 1) * width * 0.32f;
                        k.Ball(pivot, at + turn * new Vector3(x, 0.0f + (i % 2) * 0.03f, 0.01f), new Vector3(0.06f, 0.04f, 0.04f), Glow(Ember, 2.4f), euler, 2.4f);
                        k.Custom(pivot, ShapeMeshes.Wedge, at + turn * new Vector3(x + 0.04f, -0.05f, 0), new Vector3(width * 0.24f, 0.1f, 0.03f), Soot, euler + new Vector3(0, 0, 180));
                    }

                    break;
                case CapeStyle.Trimmed:
                    // Silver Tongue: a silver band and tassels along the hem.
                    k.Box(pivot, at + turn * new Vector3(0, 0.02f, -0.01f), new Vector3(width * 1.03f, 0.07f, 0.045f), Glow(Silver, 0.45f), euler, 0.45f);
                    k.Box(pivot, at + turn * new Vector3(0, 0.1f, -0.01f), new Vector3(width * 1.03f, 0.025f, 0.04f), Glow(Silver, 0.45f), euler, 0.45f);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i / 3f - 0.5f) * width * 0.86f;
                        k.Cone(pivot, at + turn * new Vector3(x, -0.06f, -0.01f), new Vector3(0.06f, 0.09f, 0.04f), Glow(Silver, 0.4f), euler + new Vector3(0, 0, 180), 0.4f);
                    }

                    break;
                case CapeStyle.Coins:
                    // Magpie: coins and odd shiny things sewn all along the hem.
                    for (int i = 0; i < 7; i++)
                    {
                        float x = (i / 6f - 0.5f) * width * 0.92f;
                        var c = i % 3 == 2 ? Silver : Gold;
                        k.Can(pivot, at + turn * new Vector3(x, -0.03f - (i % 2) * 0.04f, -0.02f), new Vector3(0.085f, 0.008f, 0.085f), Glow(c, 0.6f), euler + new Vector3(90, 0, 0), 0.6f);
                    }

                    k.Box(pivot, at + turn * new Vector3(0, 0.01f, -0.01f), new Vector3(width * 1.02f, 0.03f, 0.04f), Glow(GoldDark, 0.2f), euler, 0.2f);
                    break;
                case CapeStyle.Patched:
                    k.Box(pivot, at + turn * new Vector3(-width * 0.22f, 0.24f, -0.02f), new Vector3(0.13f, 0.12f, 0.02f), Palette.Hex(0xC9A66B), euler + new Vector3(0, 0, 8));
                    k.Box(pivot, at + turn * new Vector3(width * 0.2f, 0.5f, -0.02f), new Vector3(0.1f, 0.11f, 0.02f), Palette.Hex(0x5CA0D8), euler + new Vector3(0, 0, -12));
                    for (int i = 0; i < 3; i++) k.Box(pivot, at + turn * new Vector3(-width * 0.22f - 0.04f + i * 0.04f, 0.3f, -0.03f), new Vector3(0.008f, 0.03f, 0.01f), Ink, euler + new Vector3(0, 0, 30));
                    break;
                case CapeStyle.Motley:
                {
                    // Colorblind: stripes on one side, dots on the other, picked by brightness rather than hue,
                    // so the pattern still reads with no colour at all. A centred panel gets both.
                    var deep = Color.Lerp(Cobalt, Navy, 0.35f);
                    var pale = Color.Lerp(Ochre, Color.white, 0.35f);
                    bool stripes = at.x < 0.01f;
                    bool dots = at.x > -0.01f;
                    float half = stripes && dots ? 0.5f : 1f;
                    if (stripes)
                    {
                        float cx = dots ? -width * 0.25f : 0f;
                        for (int i = 0; i < 3; i++)
                        {
                            var x = cx + (i - 1) * width * 0.27f * half;
                            k.Box(pivot, at + turn * new Vector3(x, 0.2f, -0.016f), new Vector3(width * 0.1f * half, 0.36f, 0.012f), i % 2 == 0 ? deep : pale, euler);
                        }
                    }

                    if (dots)
                    {
                        float cx = stripes ? width * 0.25f : 0f;
                        float span = width * 0.3f * half;
                        for (int i = 0; i < 5; i++)
                        {
                            float x = cx + (i < 3 ? i - 1 : i == 3 ? -0.5f : 0.5f) * span;
                            float y = i < 3 ? 0.08f : 0.24f;
                            k.Ball(pivot, at + turn * new Vector3(x, y, -0.016f), new Vector3(0.075f, 0.075f, 0.014f), pale, euler);
                        }
                    }

                    k.Box(pivot, at + turn * new Vector3(0, 0.0f, 0.012f), new Vector3(width * (half < 1f ? 0.96f : 1.02f), 0.045f, 0.04f), deep, euler);
                    break;
                }

                case CapeStyle.Grand:
                    k.Box(pivot, at + turn * new Vector3(0, 0.0f, -0.01f), new Vector3(width * 1.04f, 0.06f, 0.05f), Glow(Gold, 0.4f), euler, 0.4f);
                    for (int i = 0; i < 5; i++)
                    {
                        float x = (i / 4f - 0.5f) * width * 0.9f;
                        k.Pill(pivot, at + turn * new Vector3(x, -0.06f, -0.01f), new Vector3(0.03f, 0.05f, 0.03f), Glow(Gold, 0.35f), euler, 0.35f);
                    }

                    break;
            }
        }

        /// <summary>A grand cape's high collar standing up behind the head.</summary>
        private static void GrandCollar(Frame f, Transform pivot, Vector3 at)
        {
            if (f.T.Cape != CapeStyle.Grand) return;
            var k = f.Kit;
            k.Box(pivot, at, new Vector3(0.6f, 0.3f, 0.04f), f.Crest, new Vector3(-24, 0, 0));
            k.Box(pivot, at + new Vector3(0, 0.15f, -0.07f), new Vector3(0.62f, 0.04f, 0.05f), Glow(Gold, 0.4f), new Vector3(-24, 0, 0), 0.4f);
            for (int s = -1; s <= 1; s += 2) k.Box(pivot, at + new Vector3(0.28f * s, 0.0f, 0.04f), new Vector3(0.05f, 0.3f, 0.12f), f.CrestDark, new Vector3(-24, 30f * s, 0));
        }

        /// <summary>Classes without a cape (alchemist, bard) wear a short gold-edged capelet when the composition calls for a grand cape.</summary>
        private static void GrandCapelet(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            k.Ball(b, new Vector3(0, f.ShoulderY + 0.04f, -0.02f), new Vector3(w * 1.35f, 0.26f, d * 1.25f), f.Crest);
            var cape = k.Pivot(b, "Capelet", new Vector3(0, f.ShoulderY + 0.08f, -d * 0.55f));
            k.Box(cape, new Vector3(0, -0.2f, -0.02f), new Vector3(w * 1.25f, 0.4f, 0.04f), f.Crest, new Vector3(-8, 0, 0));
            k.Box(cape, new Vector3(0, -0.4f, -0.05f), new Vector3(w * 1.27f, 0.05f, 0.05f), Glow(Gold, 0.4f), new Vector3(-8, 0, 0), 0.4f);
            Sway(f, cape, 2f, 0.4f, 0.5f);
            GrandCollar(f, b, new Vector3(0, f.NeckY - 0.02f, -0.16f));
        }

        // ---------- Wear overlays ----------

        private static float Front(Frame f) => f.TorsoD * 0.5f + f.Belly * 0.6f + 0.02f;

        private static void ForArms(Frame f, Action<Transform, int> build)
        {
            build(f.WeaponArm, 1);
            build(f.OffArm, -1);
        }

        private static void ForLegs(Frame f, Action<Transform, int> build)
        {
            if (f.Rig.leftLeg != null) build(f.Rig.leftLeg, -1);
            if (f.Rig.rightLeg != null) build(f.Rig.rightLeg, 1);
        }

        /// <summary>Iron Gut: an iron plate riveted over the belly.</summary>
        private static void GutPlate(Frame f)
        {
            var k = f.Kit;
            float z = f.TorsoD * 0.5f + f.Belly * 0.9f;
            k.Ball(f.Body, new Vector3(0, 0.27f, z - 0.06f), new Vector3(f.TorsoW * 0.72f, 0.34f, 0.18f), IronLight);
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                k.Ball(f.Body, new Vector3(Mathf.Cos(a) * f.TorsoW * 0.28f, 0.27f + Mathf.Sin(a) * 0.12f, z + 0.02f), Vector3.one * 0.035f, Iron);
            }
        }

        /// <summary>Silver Tongue: silver cuffs, collar and buttons.</summary>
        private static void SilverTrim(Frame f)
        {
            var k = f.Kit;
            ForArms(f, (arm, s) => k.Ring(arm, new Vector3(0, -f.ArmLen * 2f + 0.06f, 0), new Vector3(f.ArmT * 1.45f, 0.4f, f.ArmT * 1.45f), Glow(Silver, 0.35f), emission: 0.35f));
            for (int i = 0; i < 4; i++) k.Ball(f.Body, new Vector3(0, 0.22f + i * 0.1f, Front(f) + 0.01f), Vector3.one * 0.04f, Glow(Silver, 0.5f), emission: 0.5f);
            k.Ring(f.Body, new Vector3(0, f.NeckY - 0.1f, 0), new Vector3(0.36f, 0.3f, 0.34f), Glow(Silver, 0.3f), emission: 0.3f);
        }

        /// <summary>Bookworm: worn leather patches on both elbows.</summary>
        private static void ElbowPatches(Frame f)
        {
            var k = f.Kit;
            var patch = Palette.Hex(0x7A5232);
            ForArms(f, (arm, s) => k.Ball(arm, new Vector3(0, -f.ArmLen * 1.0f, -f.ArmT * 0.48f), new Vector3(f.ArmT * 0.8f, f.ArmT * 1.1f, 0.05f), patch));
        }

        /// <summary>Beast Friend: a shaggy fur collar.</summary>
        private static void FurCollar(Frame f)
        {
            var k = f.Kit;
            var fur = Palette.Hex(0x8A7055);
            var furLight = Palette.Hex(0xB59A7A);
            for (int i = 0; i < 12; i++)
            {
                float a = (i / 12f) * Mathf.PI * 2f;
                var at = new Vector3(Mathf.Sin(a) * f.TorsoW * 0.42f, f.NeckY - 0.1f + Mathf.Sin(i * 1.9f) * 0.02f, Mathf.Cos(a) * f.TorsoD * 0.45f);
                k.Ball(f.Body, at, new Vector3(0.16f, 0.13f, 0.16f), i % 2 == 0 ? fur : furLight);
            }
        }

        /// <summary>Prodigy: a prize sash across the chest with a medal.</summary>
        private static void PrizeSash(Frame f)
        {
            var k = f.Kit;
            var blue = Palette.Hex(0x3F66C4);
            Sash(f, blue, 34f);
            k.Can(f.Body, new Vector3(-0.08f, 0.38f, Front(f) + 0.03f), new Vector3(0.12f, 0.02f, 0.12f), Glow(Gold, 0.8f), new Vector3(90, 0, 0), 0.8f);
            k.Ball(f.Body, new Vector3(-0.08f, 0.38f, Front(f) + 0.045f), new Vector3(0.05f, 0.05f, 0.02f), Glow(Palette.Hex(0xE2405A), 0.5f), emission: 0.5f);
        }

        /// <summary>A sash from one shoulder to the other hip, front and back.</summary>
        private static void Sash(Frame f, Color color, float tilt)
        {
            var k = f.Kit;
            k.Box(f.Body, new Vector3(0, 0.4f, Front(f) + 0.01f), new Vector3(0.1f, 0.9f, 0.03f), color, new Vector3(0, 0, tilt));
            k.Box(f.Body, new Vector3(0, 0.4f, -f.TorsoD * 0.5f - 0.04f), new Vector3(0.1f, 0.9f, 0.03f), color, new Vector3(0, 0, -tilt));
        }

        /// <summary>Echo Blade: cyan runes glowing on the forearms.</summary>
        private static void RuneTrim(Frame f)
        {
            var k = f.Kit;
            ForArms(f, (arm, s) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    k.Box(arm, new Vector3(f.ArmT * 0.56f * s, -f.ArmLen * (1.3f + i * 0.2f), -0.02f), new Vector3(0.012f, 0.05f, 0.04f), Glow(Spectral, 1.8f), new Vector3(0, 0, i % 2 == 0 ? 20 : -20), 1.8f);
                }
            });
            k.Ring(f.Body, new Vector3(0, f.BeltY + 0.06f, 0), new Vector3(f.BeltRx * 2.1f, 0.1f, f.BeltRz * 2.1f), Glow(Spectral, 1.2f), emission: 1.2f);
        }

        /// <summary>Butterfingers: bandages wound up both forearms.</summary>
        private static void ForearmWraps(Frame f)
        {
            var k = f.Kit;
            var wrap = Palette.Hex(0xD8CCBE);
            ForArms(f, (arm, s) =>
            {
                for (int i = 0; i < 4; i++) k.Ring(arm, new Vector3(0, -f.ArmLen * (1.25f + i * 0.2f), 0), new Vector3(f.ArmT * 1.35f, 0.5f, f.ArmT * 1.35f), wrap, new Vector3(0, 0, i % 2 == 0 ? 12 : -12));
            });
        }

        /// <summary>Optimist: a sun pinned to the chest.</summary>
        private static void SunPin(Frame f)
        {
            var k = f.Kit;
            var sun = Palette.Hex(0xEDAF44);
            var at = new Vector3(0.12f, 0.5f, Front(f) + 0.02f);
            k.Can(f.Body, at, new Vector3(0.1f, 0.02f, 0.1f), Glow(sun, 0.9f), new Vector3(90, 0, 0), 0.9f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                var dir = Quaternion.Euler(0, 0, a) * Vector3.up;
                k.Cone(f.Body, at + dir * 0.075f, new Vector3(0.035f, 0.05f, 0.015f), Glow(sun, 0.9f), new Vector3(0, 0, a), 0.9f);
            }
        }

        /// <summary>Clumsy: patched knees and a bandaged shin.</summary>
        private static void KneePatches(Frame f)
        {
            var k = f.Kit;
            ForLegs(f, (leg, s) =>
            {
                k.Box(leg, new Vector3(0, -f.Hip * 0.45f, f.LegT * 0.5f), new Vector3(f.LegT * 0.85f, 0.11f, 0.03f), s > 0 ? Palette.Hex(0xC9A66B) : Palette.Hex(0x5CA0D8), new Vector3(0, 0, 8f * s));
                k.Box(leg, new Vector3(0, -f.Hip * 0.45f, -f.LegT * 0.5f), new Vector3(f.LegT * 0.85f, 0.1f, 0.03f), Palette.Hex(0xC9A66B), new Vector3(0, 0, -6f * s));
            });
            if (f.Rig.leftLeg != null) k.Ring(f.Rig.leftLeg, new Vector3(0, -f.Hip * 0.68f, 0), new Vector3(f.LegT * 1.3f, 0.5f, f.LegT * 1.3f), Palette.Hex(0xD8CCBE));
        }

        /// <summary>Thin-Skinned: quilted, padded sleeves.</summary>
        private static void QuiltedSleeves(Frame f)
        {
            var k = f.Kit;
            var quilt = Palette.Hex(0xD6C6AC);
            ForArms(f, (arm, s) =>
            {
                for (int i = 0; i < 4; i++) k.Ball(arm, new Vector3(0, -f.ArmLen * (0.15f + i * 0.42f), 0), new Vector3(f.ArmT * 1.6f, f.ArmLen * 0.5f, f.ArmT * 1.6f), quilt);
            });
        }

        /// <summary>Hothead, Restless: sleeves shoved up past the elbow.</summary>
        private static void RolledSleeves(Frame f)
        {
            var k = f.Kit;
            bool bare = f.Spec.HeroClass == HeroClassId.Duelist || f.Spec.HeroClass == HeroClassId.Bard;
            var roll = Color.Lerp(f.Cloth, Color.white, 0.25f);
            ForArms(f, (arm, s) =>
            {
                k.Ring(arm, new Vector3(0, -f.ArmLen * 0.95f, 0), new Vector3(f.ArmT * 1.5f, 0.9f, f.ArmT * 1.5f), roll);
                if (bare) k.Pill(arm, new Vector3(0, -f.ArmLen * 1.5f, 0), new Vector3(f.ArmT * 1.08f, f.ArmLen * 0.5f, f.ArmT * 1.08f), f.Skin);
            });
            if (f.Has(GeneId.Hothead)) SteamPuff(f);
        }

        /// <summary>Hothead: one round puff of steam standing over the hot head, unless something else floats there.</summary>
        private static void SteamPuff(Frame f)
        {
            for (int i = 0; i < f.Placed.Count; i++)
            {
                if (f.Placed[i].Slot == Slot.Above) return;
            }

            var k = f.Kit;
            var filter = k.Filter;
            k.Filter = null;
            float over = f.Gear == Headgear.Helmet && !f.PlumeOff ? 0.44f : 0.26f;
            var puff = k.Pivot(f.Head, "SteamPuff", new Vector3(-0.02f, f.HeadTop + over, -0.05f));
            var shade = Color.Lerp(Wool, WoolShade, 0.75f);
            k.Ball(puff, Vector3.zero, new Vector3(0.24f, 0.2f, 0.17f), Wool);
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                k.Ball(puff, new Vector3(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.07f, 0.01f), new Vector3(0.14f, 0.13f, 0.13f), Mathf.Sin(a) < -0.1f ? shade : Wool);
            }

            k.Ball(puff, new Vector3(0.0f, -0.17f, 0), Vector3.one * 0.06f, shade);
            Float(f, puff);
            k.Filter = filter;
        }

        /// <summary>Giant: clothes made for someone smaller, split at the seams and stitched over.</summary>
        private static void StretchedSeams(Frame f)
        {
            var k = f.Kit;
            for (int s = -1; s <= 1; s += 2)
            {
                var at = new Vector3(f.TorsoW * 0.5f * s, 0.42f, -0.04f);
                k.Box(f.Body, at, new Vector3(0.04f, 0.3f, 0.12f), f.Skin, new Vector3(0, 0, -6f * s));
                for (int i = 0; i < 4; i++) k.Box(f.Body, at + new Vector3(0.012f * s, -0.12f + i * 0.08f, 0), new Vector3(0.015f, 0.012f, 0.14f), Ink);
            }

            var back = new Vector3(0, 0.5f, -f.TorsoD * 0.5f - 0.01f);
            k.Box(f.Body, back, new Vector3(0.05f, 0.3f, 0.03f), f.Skin);
            for (int i = 0; i < 4; i++) k.Box(f.Body, back + new Vector3(0, -0.12f + i * 0.08f, -0.01f), new Vector3(0.12f, 0.014f, 0.015f), Ink);
        }

        /// <summary>Sleepy: pyjama stripes on the legs, as if dressed in a hurry.</summary>
        private static void PyjamaStripes(Frame f)
        {
            var k = f.Kit;
            var stripe = Palette.Hex(0x9AB8FF);
            ForLegs(f, (leg, s) =>
            {
                for (int i = 0; i < 3; i++) k.Ring(leg, new Vector3(0, -f.Hip * (0.2f + i * 0.17f), 0), new Vector3(f.LegT * 1.12f, 0.35f, f.LegT * 1.12f), stripe);
            });
            k.Box(f.Body, new Vector3(0, f.BeltY - 0.12f, -f.BeltRz - 0.02f), new Vector3(0.2f, 0.14f, 0.03f), stripe);
        }

        /// <summary>
        /// Berserker: a collar of teeth round the neck and two leather bindings
        /// crossed over the top of each shoulder, so the shoulders read as
        /// lashed together from behind.
        /// </summary>
        private static void Bindings(Frame f)
        {
            var k = f.Kit;
            var bone = Palette.Hex(0xDFCDAA);
            var strap = Palette.Hex(0x6E4530);
            // The cord lies over the cape, high at the nape and low on the chest, so the teeth hang in a row above the crest and clear of the mouth.
            float rx = Mathf.Min(f.TorsoW * 0.5f + 0.03f, 0.44f);
            float rz = BackZ(f) + 0.05f;
            var dip = Quaternion.Euler(10f, 0, 0);
            var middle = new Vector3(0, f.NeckY - 0.13f, 0);
            k.Ring(f.Body, middle, new Vector3(rx * 2f, 0.4f, rz * 2f), strap, new Vector3(10f, 0, 0));
            for (int i = 0; i < 13; i++)
            {
                float a = i / 13f * Mathf.PI * 2f + Mathf.PI;
                var at = middle + dip * new Vector3(Mathf.Sin(a) * rx * 1.04f, -0.08f, Mathf.Cos(a) * rz * 1.04f);
                float big = 1f + 0.25f * Mathf.Max(0f, -Mathf.Cos(a));
                k.Cone(f.Body, at, new Vector3(0.095f, 0.15f, 0.075f) * big, Glow(i % 2 == 0 ? bone : Ivory, 0.2f), new Vector3(170, a * Mathf.Rad2Deg, 0), 0.2f);
            }

            // Drawn tight over whatever the class wears on its shoulders.
            bool plated = f.Spec.HeroClass == HeroClassId.Knight || f.Spec.HeroClass == HeroClassId.Brute;
            var over = plated ? new Vector2(0.205f, 0.168f) : new Vector2(f.ArmT * 0.82f, 0.15f);
            for (int s = -1; s <= 1; s += 2)
            {
                var top = ShoulderTop(f, s, -0.13f);
                for (int j = -1; j <= 1; j += 2)
                {
                    MArc(f, top, Vector3.zero, over, 5f, 175f, 7, new Vector2(0.04f, 0.075f), strap, new Vector3(0, 90 + 34f * j, 0));
                }

                MBall(f, top, new Vector3(0, over.y + 0.012f, 0), new Vector3(0.09f, 0.045f, 0.09f), Iron);
            }
        }

        /// <summary>
        /// Ember Blood: the seams between the darkened plates glow orange, at the
        /// neck, round the upper arms and elbows, at the waist and the knees.
        /// Drawn with the skin, after the palette shift, so the glow is never dyed.
        /// </summary>
        private static void EmberSeams(Frame f)
        {
            var k = f.Kit;
            const float glow = 0.9f;
            var seam = Palette.Hex(0xF2641E);
            k.Ring(f.Body, new Vector3(0, f.NeckY - 0.15f, 0), new Vector3(0.36f, 0.22f, 0.34f), Glow(seam, glow), emission: glow);
            k.Ring(f.Body, new Vector3(0, f.BeltY + 0.1f, 0), new Vector3(f.BeltRx * 2.06f, 0.18f, f.BeltRz * 2.06f), Glow(seam, glow), emission: glow);
            ForArms(f, (arm, s) =>
            {
                k.Ring(arm, new Vector3(0, -f.ArmLen * 0.4f, 0), new Vector3(f.ArmT * 1.3f, 0.3f, f.ArmT * 1.3f), Glow(seam, glow), emission: glow);
                k.Ring(arm, new Vector3(0, -f.ArmLen * 1.05f, 0), new Vector3(f.ArmT * 1.3f, 0.3f, f.ArmT * 1.3f), Glow(seam, glow), emission: glow);
            });
            ForLegs(f, (leg, s) => k.Ring(leg, new Vector3(0, -f.Hip * 0.5f, 0), new Vector3(f.LegT * 1.3f, 0.3f, f.LegT * 1.3f), Glow(seam, glow), emission: glow));
        }

        /// <summary>Glass Cannon: the shield is a pane of clear glass in a frosted rim; frost cuffs when there is no shield.</summary>
        private static void IcyRim(Frame f)
        {
            var k = f.Kit;
            var filter = k.Filter;
            k.Filter = null;
            var shield = f.Spec.HeroClass == HeroClassId.Knight && f.ShieldPivot != null ? f.ShieldPivot.parent : null;
            if (shield != null)
            {
                const float r = 0.68f;
                k.Can(shield, new Vector3(0, -0.013f, 0), new Vector3(r * 1.15f, 0.045f, r * 1.15f), Glow(Ice, 0.1f), emission: 0.1f);
                k.Ring(shield, new Vector3(0, -0.02f, 0), new Vector3(r * 1.08f, 0.6f, r * 1.08f), Glow(Ice, 0.1f), emission: 0.1f);
                // The back, which the fight camera sees: a clear pane, two bright streaks across it, a crack from the edge.
                k.Can(shield, new Vector3(0, -0.066f, 0), new Vector3(r * 0.94f, 0.021f, r * 0.94f), IceLight);
                k.Box(shield, new Vector3(-0.06f, -0.087f, 0.02f), new Vector3(0.07f, 0.008f, 0.42f), Palette.Hex(0xDCEFF2), new Vector3(0, 38, 0));
                k.Box(shield, new Vector3(0.05f, -0.087f, -0.04f), new Vector3(0.03f, 0.008f, 0.46f), Palette.Hex(0xDCEFF2), new Vector3(0, 38, 0));
                for (int i = 0; i < 3; i++) k.Box(shield, new Vector3(0.2f - i * 0.05f, -0.088f, 0.14f - (i % 2) * 0.04f), new Vector3(0.012f, 0.008f, 0.09f), IceDeep, new Vector3(0, i % 2 == 0 ? 70 : 20, 0));
            }
            else
            {
                ForArms(f, (arm, s) => k.Ring(arm, new Vector3(0, -f.ArmLen * 2f + 0.08f, 0), new Vector3(f.ArmT * 1.6f, 0.65f, f.ArmT * 1.6f), Glow(Ice, 0.2f), emission: 0.2f));
            }

            k.Filter = filter;
        }

        /// <summary>Glutton: a bib tied round the neck.</summary>
        private static void Bib(Frame f)
        {
            var k = f.Kit;
            var z = Front(f) + 0.02f;
            k.Box(f.Body, new Vector3(0, 0.46f, z), new Vector3(0.32f, 0.36f, 0.02f), Wool, new Vector3(-8, 0, 0));
            k.Box(f.Body, new Vector3(0, 0.28f, z + 0.02f), new Vector3(0.33f, 0.03f, 0.025f), Palette.Hex(0xE2405A), new Vector3(-8, 0, 0));
            k.Ball(f.Body, new Vector3(0.06f, 0.4f, z + 0.015f), new Vector3(0.06f, 0.04f, 0.02f), Palette.Hex(0xA0522D));
            k.Ball(f.Body, new Vector3(0, f.NeckY - 0.12f, -0.17f), new Vector3(0.08f, 0.06f, 0.06f), Wool);
            for (int s = -1; s <= 1; s += 2) k.Box(f.Body, new Vector3(0.04f * s, f.NeckY - 0.2f, -0.18f), new Vector3(0.04f, 0.14f, 0.015f), Wool, new Vector3(0, 0, 12f * s));
        }

        /// <summary>Teetotaler: a blue temperance ribbon on the chest and round the arm.</summary>
        private static void TemperanceRibbon(Frame f)
        {
            var k = f.Kit;
            var blue = Palette.Hex(0x3D7BF2);
            var at = new Vector3(-0.12f, 0.52f, Front(f) + 0.02f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                k.Ball(f.Body, at + new Vector3(Mathf.Cos(a) * 0.04f, Mathf.Sin(a) * 0.04f, 0), new Vector3(0.05f, 0.05f, 0.02f), blue);
            }

            k.Ball(f.Body, at + new Vector3(0, 0, 0.01f), new Vector3(0.045f, 0.045f, 0.02f), Glow(Wool, 0.4f), emission: 0.4f);
            for (int s = -1; s <= 1; s += 2) k.Box(f.Body, at + new Vector3(0.025f * s, -0.09f, 0), new Vector3(0.035f, 0.11f, 0.01f), blue, new Vector3(0, 0, 10f * s));
            k.Ring(f.OffArm, new Vector3(0, -f.ArmLen * 0.5f, 0), new Vector3(f.ArmT * 1.25f, 0.5f, f.ArmT * 1.25f), blue);
        }

        /// <summary>Magpie: shiny brooches pinned wherever there was room.</summary>
        private static void Brooches(Frame f)
        {
            var k = f.Kit;
            Color[] gem = { Palette.Hex(0xE2405A), Palette.Hex(0x2FBF71), Palette.Hex(0x3D7BF2) };
            var places = new[]
            {
                new Vector3(0.14f, 0.5f, Front(f) + 0.02f), new Vector3(-0.15f, 0.36f, Front(f) + 0.02f), new Vector3(0.12f, 0.55f, -f.TorsoD * 0.5f - 0.03f),
            };
            for (int i = 0; i < places.Length; i++)
            {
                k.Can(f.Body, places[i], new Vector3(0.08f, 0.015f, 0.08f), Glow(Gold, 0.6f), new Vector3(90, 0, 0), 0.6f);
                k.Ball(f.Body, places[i] + new Vector3(0, 0, places[i].z > 0 ? 0.012f : -0.012f), new Vector3(0.045f, 0.045f, 0.02f), Glow(gem[i], 1f), emission: 1f);
            }
        }

        /// <summary>Paranoid: a heavy dark scarf wound round the neck, and the hood up when nothing else covers the head.</summary>
        private static void Cowl(Frame f)
        {
            var k = f.Kit;
            var filter = k.Filter;
            k.Filter = null;
            var hood = Palette.Hex(0x4A414E);
            var hoodDark = Palette.Hex(0x2E2639);
            var fold = Palette.Hex(0x665A68);
            if (f.Gear == Headgear.None)
            {
                var h = f.Head;
                k.Ball(h, new Vector3(0, 0.17f, -0.05f), new Vector3(0.66f, 0.62f, 0.62f), hood);
                k.Ring(h, new Vector3(0, 0.12f, 0.18f), new Vector3(0.52f, 0.55f, 0.5f), hoodDark, new Vector3(80, 0, 0));
                k.Cone(h, new Vector3(0, 0.36f, -0.3f), new Vector3(0.22f, 0.3f, 0.22f), hood, new Vector3(-120, 0, 0));
                f.HeadTop = Mathf.Max(f.HeadTop, 0.48f);
            }

            // A heavy scarf in two turns over the collar, one short end thrown over the shoulder.
            float rx = Mathf.Min(f.TorsoW, 0.72f);
            float rz = BackZ(f) * 1.7f;
            k.Ring(f.Body, new Vector3(0, f.NeckY - 0.1f, 0), new Vector3(rx * 1.06f, 1.15f, rz * 1.04f), hood);
            k.Ring(f.Body, new Vector3(0, f.NeckY + 0.0f, 0), new Vector3(rx * 0.92f, 0.8f, rz * 0.94f), fold, new Vector3(5, 0, 6));
            var end = new Vector3(f.TorsoW * 0.5f - 0.05f, f.NeckY - 0.26f, -BackZ(f) - 0.03f);
            k.Box(f.Body, end, new Vector3(0.15f, 0.34f, 0.045f), hood, new Vector3(-5, 0, 7));
            k.Box(f.Body, end + new Vector3(0.018f, -0.15f, -0.018f), new Vector3(0.16f, 0.05f, 0.05f), fold, new Vector3(-5, 0, 7));
            k.Filter = filter;
        }

        /// <summary>Collector: a sash covered in badges.</summary>
        private static void BadgeSash(Frame f)
        {
            var k = f.Kit;
            Sash(f, Palette.Hex(0x6E2B3A), -34f);
            Color[] badge = { Palette.Hex(0xF2B632), Palette.Hex(0x2FBF71), Palette.Hex(0x3D7BF2), Palette.Hex(0xF06BA8), Palette.Hex(0xE2405A) };
            var dir = Quaternion.Euler(0, 0, -34f) * Vector3.up;
            for (int i = 0; i < 5; i++)
            {
                float t = -0.3f + i * 0.15f;
                k.Can(f.Body, new Vector3(0, 0.4f, Front(f) + 0.03f) + dir * t, new Vector3(0.07f, 0.015f, 0.07f), Glow(badge[i], 0.5f), new Vector3(90, 0, 0), 0.5f);
                var back = new Vector3(0, 0.4f, -f.TorsoD * 0.5f - 0.06f) + Quaternion.Euler(0, 0, 34f) * Vector3.up * t;
                k.Can(f.Body, back, new Vector3(0.07f, 0.015f, 0.07f), Glow(badge[4 - i], 0.5f), new Vector3(90, 0, 0), 0.5f);
            }
        }

        /// <summary>Late Bloomer: a vine climbing the off arm.</summary>
        private static void Vine(Frame f)
        {
            var k = f.Kit;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.4f;
                var at = new Vector3(Mathf.Cos(a) * f.ArmT * 0.55f, -0.04f - i * f.ArmLen * 0.33f, Mathf.Sin(a) * f.ArmT * 0.55f);
                k.Ball(f.OffArm, at, new Vector3(0.04f, 0.07f, 0.04f), LeafDark);
                if (i % 2 == 0) k.Ball(f.OffArm, at * 1.4f, new Vector3(0.08f, 0.03f, 0.06f), Glow(Leaf, 0.2f), new Vector3(0, a * Mathf.Rad2Deg, 30), 0.2f);
            }

            for (int i = 0; i < 3; i++) k.Ball(f.Body, new Vector3(-f.ShoulderX * 0.9f + i * 0.06f, f.ShoulderY + 0.12f, -0.05f + i * 0.03f), new Vector3(0.1f, 0.04f, 0.07f), Glow(Leaf, 0.2f), new Vector3(0, i * 50f, 25), 0.2f);
        }

        /// <summary>Elder: a starry midnight shawl over the shoulders.</summary>
        private static void StarryShawl(Frame f)
        {
            var k = f.Kit;
            var night = Palette.Hex(0x22305E);
            k.Ball(f.Body, new Vector3(0, f.ShoulderY + 0.06f, -0.04f), new Vector3(f.TorsoW * 1.3f, 0.24f, f.TorsoD * 1.2f), night);
            k.Box(f.Body, new Vector3(0, f.ShoulderY - 0.14f, -f.TorsoD * 0.55f - 0.02f), new Vector3(f.TorsoW * 1.1f, 0.42f, 0.03f), night, new Vector3(-6, 0, 0));
            for (int i = 0; i < 7; i++)
            {
                var at = new Vector3(-f.TorsoW * 0.45f + i * f.TorsoW * 0.15f, f.ShoulderY - 0.05f - (i % 3) * 0.12f, -f.TorsoD * 0.55f - 0.04f);
                k.Ball(f.Body, at, Vector3.one * 0.035f, Glow(Palette.Hex(0xFFF2B0), 2f), emission: 2f);
            }
        }
    }
}
