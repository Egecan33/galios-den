using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The head: the family's face (nose and ears run in the bloodline), the
    /// eyes, lids, brows and mouth the genes compose, the marks on the skin,
    /// the inherited hair with a gene's cut over it, and the beard. Hair that
    /// shows from behind matters most: cuts spill out under helmets and hats.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        private static readonly Color Freckle = Palette.Hex(0xA0603A);
        private static readonly Color Bruise = Palette.Hex(0x5A3A66);
        private static readonly Color WarRed = Palette.Hex(0xC8303A);
        private static readonly Color SweatDrop = Palette.Hex(0xBFEFFF);
        private static readonly Color Soot = Palette.Hex(0x2A2226);
        private static readonly Color Tooth = Palette.Hex(0xF7F4EE);

        /// <summary>A breath of the skin's own colour in its light: it keeps faces warm under the den's violet lamps.</summary>
        private const float SkinGlow = 0.23f;

        /// <summary>The skin in its own shade: lids, ears, the side of the nose. Warm, never grey.</summary>
        private static Color SkinDeep(Frame f) => Color.Lerp(f.Skin, Palette.Hex(0x7E3A22), 0.24f);

        private static void Head(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var t = f.T;
            // One surface from the crown to the chin; Stubborn squares the jaw.
            bool square = (t.Marks & Marks.Jaw) != 0;
            k.Custom(h, HeroFaceMeshes.Head(square), Vector3.zero, Vector3.one, f.Skin, emission: SkinGlow);

            // The family's ears: round, large or pointed, the same for every heir of the bloodline.
            var deep = SkinDeep(f);
            for (int s = -1; s <= 1; s += 2)
            {
                switch (f.FamilyEars)
                {
                    case 1:
                        k.Ball(h, new Vector3(0.262f * s, 0.1f, -0.01f), new Vector3(0.08f, 0.15f, 0.1f), f.Skin, new Vector3(0, -14f * s, 0), SkinGlow);
                        k.Ball(h, new Vector3(0.281f * s, 0.103f, 0.016f), new Vector3(0.05f, 0.09f, 0.05f), deep);
                        break;
                    case 2:
                        k.Cone(h, new Vector3(0.27f * s, 0.15f, -0.02f), new Vector3(0.075f, 0.16f, 0.055f), f.Skin, new Vector3(0, 0, -36f * s), SkinGlow);
                        k.Ball(h, new Vector3(0.252f * s, 0.095f, -0.01f), new Vector3(0.075f, 0.11f, 0.08f), f.Skin, default, SkinGlow);
                        k.Ball(h, new Vector3(0.27f * s, 0.11f, 0.014f), new Vector3(0.036f, 0.07f, 0.036f), deep, new Vector3(0, 0, -24f * s));
                        break;
                    default:
                        k.Ball(h, new Vector3(0.255f * s, 0.1f, -0.01f), new Vector3(0.075f, 0.12f, 0.085f), f.Skin, new Vector3(0, -14f * s, 0), SkinGlow);
                        k.Ball(h, new Vector3(0.272f * s, 0.102f, 0.012f), new Vector3(0.042f, 0.07f, 0.042f), deep);
                        break;
                }

                Cheek(f, s);
            }

            Nose(f);
            Eyes(f);
            EyeLids(f);
            EyeBrows(f);
            FaceMarks(f);
            Hair(f);
        }

        /// <summary>A soft blush in two steps, lying on the cheek; Rosy ones glow.</summary>
        private static void Cheek(Frame f, int s)
        {
            bool rosy = (f.T.Marks & Marks.Rosy) != 0;
            var red = Palette.Hex(0xFF5A50);
            float size = rosy ? 1.25f : 1f;
            var turn = new Vector3(8f, 36f * s, 0);
            var out1 = new Vector3(0.136f * s, 0.042f, 0.196f);
            var dir = Quaternion.Euler(turn) * Vector3.forward;
            f.Kit.Custom(f.Head, HeroFaceMeshes.Dab, out1, new Vector3(0.1f, 0.062f, 0.02f) * size, Color.Lerp(f.Skin, red, rosy ? 0.3f : 0.16f), turn, SkinGlow);
            f.Kit.Custom(f.Head, HeroFaceMeshes.Dab, out1 + dir * 0.006f, new Vector3(0.064f, 0.038f, 0.016f) * size, Color.Lerp(f.Skin, red, rosy ? 0.5f : 0.3f), turn, SkinGlow);
        }

        /// <summary>The family nose: round, pointed, broad or a button. Red for the sunburnt and the sniffly.</summary>
        private static void Nose(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            bool red = (f.T.Marks & (Marks.RedNose | Marks.Sunburn)) != 0;
            var nose = Color.Lerp(f.Skin, red ? Palette.Hex(0xE8324A) : Palette.Hex(0xC2502E), red ? 0.6f : 0.2f);
            float size = red ? 1.3f : 1f;
            switch (f.FamilyNose)
            {
                case 1:
                    // Long and turned down a little at the tip.
                    Bridge(0.044f, 0.268f, 0.008f);
                    k.Ball(h, new Vector3(0, 0.074f, 0.258f), new Vector3(0.056f, 0.056f, 0.1f) * size, nose, new Vector3(24, 0, 0), SkinGlow);
                    break;
                case 2:
                    Bridge(0.05f, 0.262f, 0f);
                    // Broad: the wings are half sunk into the tip, so it stays one nose.
                    k.Ball(h, new Vector3(0, 0.066f, 0.25f), new Vector3(0.09f, 0.066f, 0.074f) * size, nose, emission: SkinGlow);
                    for (int s = -1; s <= 1; s += 2) k.Ball(h, new Vector3(0.033f * s * size, 0.058f, 0.24f), new Vector3(0.052f, 0.044f, 0.054f) * size, nose, emission: SkinGlow);
                    break;
                case 3:
                    k.Ball(h, new Vector3(0, 0.07f, 0.252f), new Vector3(0.058f, 0.052f, 0.056f) * size, nose, emission: SkinGlow);
                    break;
                default:
                    Bridge(0.04f, 0.26f, 0f);
                    k.Ball(h, new Vector3(0, 0.07f, 0.25f), new Vector3(0.075f, 0.068f, 0.075f) * size, nose, emission: SkinGlow);
                    break;
            }

            // The bridge between the eyes runs into the tip.
            void Bridge(float wide, float reach, float up)
            {
                k.Fade(h, new[]
                {
                    new Vector4(0, 0.15f, 0.216f, wide * 0.4f), new Vector4(0, 0.12f + up, 0.232f, wide * 0.7f), new Vector4(0, 0.09f + up, reach - 0.024f, wide), new Vector4(0, 0.068f, reach - 0.024f, wide),
                }, 0.8f, Vector3.forward, f.Skin, nose, SkinGlow, 2, 6);
            }
        }

        /// <summary>How far an eye is turned out, so it lies on the curve of the face.</summary>
        private const float EyeTurn = 17f;

        /// <summary>A point on an eye: across, up and out of the face, from the eye's centre, in the space of the eyes' pivot.</summary>
        private static Vector3 OnEye(int s, float x, float y, float z) =>
            new Vector3(0.099f * s, 0, 0.226f) + Quaternion.Euler(0, EyeTurn * s, 0) * new Vector3(x, y, z);

        private static void Eyes(Frame f)
        {
            var k = f.Kit;
            var lids = f.T.Lids;
            // Both eyes on one pivot at eye height: the rig blinks them by squashing it.
            f.EyesPivot = k.Pivot(f.Head, "Eyes", new Vector3(0, 0.135f, 0));
            f.Rig.eyes.Add(f.EyesPivot);
            f.Groups.Add(f.EyesPivot);
            float glow = HeroLooks.EyeGlowFor(f.Spec.Genes);
            float e = f.T.Eyes * (lids == Lids.Wide ? 1.1f : 1f);
            float iris = lids == Lids.Wide ? 0.84f : lids == Lids.Bright ? 1.05f : 1f;
            float pupil = lids == Lids.Wide ? 0.62f : lids == Lids.Bright ? 1.1f : 1f;
            float look = lids == Lids.Dreamy ? 0.014f : 0f;
            float shine = lids == Lids.Bright ? 1.35f : 1f;
            bool eagle = f.Has(GeneId.EagleEye);
            var dab = HeroFaceMeshes.Dab;
            var ring = Color.Lerp(f.Eyes, Pupil, 0.6f);
            var low = Color.Lerp(f.Eyes, Palette.Hex(0xFFE9C4), 0.3f);
            var lash = Color.Lerp(f.Brow, Pupil, 0.65f);
            for (int s = -1; s <= 1; s += 2)
            {
                var turn = new Vector3(0, EyeTurn * s, 0);
                // The irises sit a little towards the nose, so both look at the same thing.
                float inX = -0.005f * s;
                k.Custom(f.EyesPivot, HeroFaceMeshes.EyeWhite, OnEye(s, 0, 0, 0), new Vector3(0.126f, 0.13f, 0.042f) * e, EyeWhite, turn, 0.24f);
                k.Custom(f.EyesPivot, dab, OnEye(s, inX, 0.003f + look, 0.0165f * e), new Vector3(0.09f * iris, 0.114f * iris, 0.018f) * e, ring, turn, glow * 0.4f);
                k.Custom(f.EyesPivot, HeroFaceMeshes.Iris, OnEye(s, inX, 0.0f + look, 0.0215f * e), new Vector3(0.077f * iris, 0.096f * iris, 0.013f) * e, f.Eyes, turn, 0.12f + glow);
                k.Custom(f.EyesPivot, dab, OnEye(s, inX, -0.026f * iris + look, 0.0245f * e), new Vector3(0.05f * iris, 0.03f * iris, 0.01f) * e, low, turn, 0.15f + glow);
                k.Custom(f.EyesPivot, dab, OnEye(s, inX, 0.003f + look, 0.0265f * e), new Vector3(0.046f * pupil, 0.056f * pupil, 0.011f) * e, Pupil, turn);
                k.Custom(f.EyesPivot, HeroFaceMeshes.Dot, OnEye(s, inX + 0.017f, 0.026f + look, 0.031f * e), new Vector3(0.028f, 0.03f, 0.01f) * shine, Color.white, turn, 1.6f);
                // Eagle Eye's gilded irises catch a second, smaller light low in the iris; everyone has a trace of it.
                float second = eagle ? 0.016f : 0.011f;
                k.Custom(f.EyesPivot, HeroFaceMeshes.Dot, OnEye(s, inX - 0.019f, -0.022f + look, 0.03f * e), new Vector3(second, second, 0.008f), Color.white, turn, eagle ? 2.5f : 0.7f);

                // The upper lash line, with a flick at the outer corner: it closes to a line when the eye blinks.
                bool flick = f.BeardStyle < BeardStyle.Full;
                Vector4 On(float deg, float width)
                {
                    var p = OnEye(s, Mathf.Cos(deg * Mathf.Deg2Rad) * 0.061f * s * e, Mathf.Sin(deg * Mathf.Deg2Rad) * 0.067f * e, 0.014f);
                    return new Vector4(p.x, p.y, p.z, width);
                }

                var end = OnEye(s, (flick ? 0.08f : 0.062f) * s * e, (flick ? 0.037f : 0.004f) * e, 0.008f);
                k.Stroke(f.EyesPivot, new[] { On(168, 0.006f), On(130, 0.016f), On(90, 0.02f), On(52, 0.021f), On(22, 0.019f), new Vector4(end.x, end.y, end.z, 0.005f) },
                    0.8f, Quaternion.Euler(turn) * Vector3.forward, lash, 0f, 2, 6);
            }
        }

        /// <summary>Lids over the eyes: how open, how tired, how calm. Built on the head, so blinking does not move them.</summary>
        private static void EyeLids(Frame f)
        {
            float cover;
            switch (f.T.Lids)
            {
                case Lids.Calm: cover = 0.2f; break;
                case Lids.Dreamy: cover = 0.36f; break;
                case Lids.Squint: cover = 0.38f; break;
                case Lids.Droopy: cover = 0.5f; break;
                case Lids.Wince:
                    // The weapon-side eye screwed shut, the other half closed.
                    Lid(f, 1, 1f, -12f);
                    Lid(f, -1, 0.42f, 6f);
                    return;
                default: return;
            }

            float slant = f.T.Lids == Lids.Droopy ? -9f : f.T.Lids == Lids.Squint ? 6f : -4f;
            for (int s = -1; s <= 1; s += 2)
            {
                Lid(f, s, cover, slant * s);
                if (f.T.Lids != Lids.Squint) continue;
                // A squint pushes the lower lid up too.
                f.Kit.Custom(f.Head, HeroFaceMeshes.Dab, OnEye(s, 0, 0.135f - 0.072f, 0.018f), new Vector3(0.134f, 0.075f, 0.052f), SkinDeep(f), new Vector3(0, EyeTurn * s, 5f * s), SkinGlow);
            }
        }

        /// <summary>One upper lid drawn down over part of the eye, with the lashes on its edge.</summary>
        private static void Lid(Frame f, int s, float cover, float slant)
        {
            float e = f.T.Eyes * (f.T.Lids == Lids.Wide ? 1.1f : 1f);
            const float top = 0.076f;
            float edge = Mathf.Lerp(0.066f, -0.028f, cover);
            float middle = (top + edge) * 0.5f;
            var turn = new Vector3(0, EyeTurn * s, slant);
            var lash = Color.Lerp(f.Brow, Pupil, 0.65f);
            f.Kit.Custom(f.Head, HeroFaceMeshes.Dab, OnEye(s, 0, 0.135f + middle * e, 0.014f), new Vector3(0.138f * e, (top - edge) * 1.12f * e, 0.066f), SkinDeep(f), turn, SkinGlow);
            // One stroke along the lid's edge, thin at both corners.
            float reach = Mathf.Lerp(0.03f, 0.04f, cover) * e;
            var edges = new Vector4[5];
            for (int i = 0; i < 5; i++)
            {
                float j = (i - 2) * 0.78f;
                var at = Quaternion.Euler(0, 0, slant) * new Vector3(reach * j, (edge - middle) * e + 0.007f * j * j, 0);
                var p = OnEye(s, at.x, 0.135f + middle * e + at.y, 0.044f - 0.008f * j * j);
                edges[i] = new Vector4(p.x, p.y, p.z, i == 0 || i == 4 ? 0.005f : 0.016f);
            }

            f.Kit.Stroke(f.Head, edges, 0.9f, Quaternion.Euler(0, EyeTurn * s, 0) * Vector3.forward, lash, 0f, 2, 6);
        }

        private static void EyeBrows(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            // The resting brow angle runs in the family, like the nose and the ears.
            float tilt = Mathf.Lerp(-8f, 11f, f.FamilyBrow);
            float y = 0.238f;
            float thick = 0.032f;
            float wide = 0.106f;
            var color = f.Brow;
            switch (f.T.Brows)
            {
                case Brows.Soft: tilt = -6f; y = 0.244f; thick = 0.026f; break;
                case Brows.Calm: tilt = 0f; break;
                case Brows.Bushy: tilt = -4f; y = 0.242f; thick = 0.055f; wide = 0.135f; color = Color.Lerp(f.Brow, HeroLooks.GreyHair, 0.5f); break;
                case Brows.Raised: tilt = -5f; y = 0.262f; break;
                case Brows.Keen: tilt = 13f; y = 0.23f; thick = 0.026f; wide = 0.115f; break;
                case Brows.Worried: tilt = -17f; y = 0.252f; break;
                case Brows.Furrowed: tilt = 12f; y = 0.222f; thick = 0.038f; break;
                case Brows.Angry: tilt = 25f; y = 0.224f; thick = 0.038f; wide = 0.115f; break;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                float side = tilt;
                float sideY = y;
                if (f.T.Brows == Brows.Smug)
                {
                    // One brow up, one down: the look of someone who knows better.
                    side = s > 0 ? -10f : 6f;
                    sideY = s > 0 ? 0.264f : 0.232f;
                }

                // One stroke of the brush: full towards the nose, bending down to a point at the temple.
                var turn = Quaternion.Euler(0, 20f * s, side * s);
                var middle = new Vector3(0.1f * s, sideY, 0.21f);
                Vector4 On(float across, float up, float back, float width)
                {
                    var p = middle + turn * new Vector3(wide * across * s, thick * up, back);
                    return new Vector4(p.x, p.y, p.z, thick * width);
                }

                k.Stroke(h, new[] { On(-0.54f, -0.2f, 0f, 0.62f), On(-0.24f, 0.05f, 0.004f, 1.12f), On(0.14f, 0.12f, 0.001f, 1f), On(0.42f, -0.18f, -0.01f, 0.66f), On(0.62f, -0.62f, -0.024f, 0.14f) },
                    Mathf.Clamp(0.034f / thick, 0.6f, 1.2f), turn * Vector3.forward, color, 0f, 2, 6);
            }

            if (f.T.Brows == Brows.Furrowed || f.T.Brows == Brows.Angry)
            {
                // The crease between the brows.
                k.Box(h, new Vector3(0, 0.212f, 0.238f), new Vector3(0.01f, 0.045f, 0.012f), SkinDeep(f), new Vector3(-20, 0, 0));
            }
        }

        /// <summary>Every mark the genes leave, each in its own place so they never cover each other.</summary>
        private static void FaceMarks(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var m = f.T.Marks;
            if ((m & Marks.Freckles) != 0)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var at = new Vector3((0.09f + (i % 2) * 0.04f + i * 0.012f) * s, 0.07f - (i / 2) * 0.03f + (i % 2) * 0.012f, 0.232f - i * 0.006f);
                        k.Ball(h, at, Vector3.one * 0.018f, Freckle);
                    }
                }
            }

            if ((m & Marks.EyeBags) != 0)
            {
                for (int s = -1; s <= 1; s += 2) k.Ball(h, new Vector3(0.097f * s, 0.075f, 0.218f), new Vector3(0.11f, 0.035f, 0.03f), Bruise);
            }

            if ((m & Marks.Scar) != 0)
            {
                var scar = Palette.Hex(0xC8606A);
                k.Box(h, new Vector3(-0.1f, 0.15f, 0.258f), new Vector3(0.03f, 0.24f, 0.014f), scar, new Vector3(-8, 0, -12));
                for (int i = 0; i < 3; i++) k.Box(h, new Vector3(-0.1f + 0.008f * (i - 1), 0.1f + i * 0.05f, 0.262f), new Vector3(0.05f, 0.012f, 0.01f), scar, new Vector3(0, 0, 10));
            }

            if ((m & Marks.WarPaint) != 0)
            {
                // A red band across the eyes that wraps round to the back of the head, and stripes down the arms.
                k.Custom(h, HeroFaceMeshes.WarBand, Vector3.zero, Vector3.one, WarRed, emission: 0.25f);
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        k.Box(h, new Vector3((0.13f + i * 0.04f) * s, 0.0f - i * 0.01f, 0.2f - i * 0.03f), new Vector3(0.026f, 0.11f, 0.03f), WarRed, new Vector3(0, 22f * s, -10f * s));
                    }

                    var arm = s > 0 ? f.WeaponArm : f.OffArm;
                    for (int i = 0; i < 3; i++)
                    {
                        k.Ring(arm, new Vector3(0, -f.ArmLen * (0.45f + i * 0.22f), 0), new Vector3(f.ArmT * 1.12f, 0.12f, f.ArmT * 1.12f), WarRed, new Vector3(0, 0, 14f * s));
                    }
                }
            }

            if ((m & Marks.Sweat) != 0)
            {
                k.Ball(h, new Vector3(-0.16f, 0.27f, 0.18f), new Vector3(0.04f, 0.06f, 0.03f), SweatDrop, emission: 0.9f);
                k.Ball(h, new Vector3(0.22f, 0.2f, 0.12f), new Vector3(0.035f, 0.05f, 0.03f), SweatDrop, emission: 0.9f);
            }

            if ((m & Marks.Wrinkles) != 0 || f.Spec.Age >= HeroLooks.LinedAge)
            {
                for (int i = 0; i < 2; i++) k.Box(h, new Vector3(0, 0.27f + i * 0.03f, 0.205f - i * 0.012f), new Vector3(0.16f, 0.01f, 0.01f), f.SkinShade, new Vector3(-30, 0, 0));
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = -1; i <= 1; i++) k.Box(h, new Vector3(0.175f * s, 0.135f + i * 0.018f, 0.19f), new Vector3(0.04f, 0.008f, 0.01f), f.SkinShade, new Vector3(0, 40f * s, i * 18f * s));
                }
            }

            if ((m & Marks.Cracks) != 0)
            {
                var crack = Palette.Hex(0xBDEBFF);
                for (int i = 0; i < 3; i++)
                {
                    k.Box(h, new Vector3(-0.15f + i * 0.015f, 0.21f - i * 0.045f, 0.19f), new Vector3(0.012f, 0.055f, 0.012f), crack, new Vector3(0, -30, i % 2 == 0 ? 30 : -30), 1.4f);
                    k.Box(h, new Vector3(0.12f - i * 0.03f, 0.33f - i * 0.02f, -0.1f - i * 0.05f), new Vector3(0.012f, 0.06f, 0.012f), crack, new Vector3(-50, 0, i % 2 == 0 ? 35 : -35), 1.4f);
                }
            }

            if ((m & Marks.Soot) != 0)
            {
                k.Ball(h, new Vector3(-0.14f, 0.0f, 0.2f), new Vector3(0.08f, 0.05f, 0.03f), Soot);
                k.Ball(h, new Vector3(0.08f, 0.27f, 0.2f), new Vector3(0.07f, 0.035f, 0.03f), Soot);
            }

            if ((m & Marks.Ink) != 0)
            {
                k.Ball(h, new Vector3(0.15f, 0.01f, 0.2f), new Vector3(0.05f, 0.03f, 0.03f), Palette.Hex(0x1A2240));
                for (int s = -1; s <= 1; s += 2)
                {
                    var hand = s > 0 ? f.WeaponHand : f.OffHand;
                    k.Ball(hand, new Vector3(0.02f, -0.07f, 0.04f), new Vector3(0.09f, 0.05f, 0.08f), Palette.Hex(0x1A2240));
                }
            }

            if ((m & Marks.Bump) != 0)
            {
                k.Ball(h, new Vector3(-0.08f, 0.3f, 0.19f), new Vector3(0.09f, 0.08f, 0.07f), Color.Lerp(f.Skin, Palette.Hex(0xE8324A), 0.35f));
            }

            if ((m & Marks.Sunburn) != 0)
            {
                k.Box(h, new Vector3(0, 0.07f, 0.235f), new Vector3(0.3f, 0.05f, 0.03f), Color.Lerp(f.Skin, Palette.Hex(0xE8324A), 0.45f));
            }

            if ((m & Marks.Vein) != 0)
            {
                // The anger mark at the temple: four little bars in a cross.
                var vein = Palette.Hex(0xB0203A);
                var at = new Vector3(0.18f, 0.27f, 0.13f);
                for (int i = 0; i < 4; i++)
                {
                    var dir = Quaternion.Euler(0, 0, 45f + i * 90f) * Vector3.right;
                    k.Box(h, at + dir * 0.025f + new Vector3(0, 0, 0.02f), new Vector3(0.035f, 0.014f, 0.014f), vein, new Vector3(0, 40, 45f + i * 90f), 0.3f);
                }
            }
        }

        // ---------- Hair ----------

        /// <summary>
        /// The hair the headgear leaves visible. Without headgear the whole
        /// style shows; under a helmet a fringe under the brim and loose
        /// hair below it at the back (tied hair is tucked up inside); hats sit on top of the full style.
        /// Then the gene's cut, a streak (a fright or the other parent's
        /// colour) and glowing tips.
        /// </summary>
        private static void Hair(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var hair = f.Hair;
            var style = f.Style;
            bool helmet = f.Gear == Headgear.Helmet;
            bool hat = f.Gear == Headgear.Hat;
            // Three values of one colour: the locks that catch the light, the hair, the shade under it.
            var light = Color.Lerp(hair, Palette.Hex(0xFFD9A0), 0.19f);
            var dark = Color.Lerp(hair, Palette.Hex(0x1C1020), 0.34f);
            // Hair stays under a hat: whatever would stand through the brim comes down to just below it.
            var brim = Quaternion.Euler(HatTurn(f)) * Vector3.up;
            Vector3 UnderBrim(Vector3 p, float clear)
            {
                if (!hat) return p;
                var from = p - HatAt(f);
                p.y = Mathf.Min(p.y, HatAt(f).y - (brim.x * from.x + brim.z * from.z) / brim.y - clear);
                return p;
            }

            // A lock lying on the hair: points by the degrees over the crown (the brow is low, the nape high) and to the side.
            // Neighbours lie at different heights, so one passes over the next instead of running through it.
            void OverBrow(int layer, Color color, float wide, params Vector2[] over)
            {
                float lift = 0.004f + 0.012f * layer;
                var points = new Vector3[over.Length];
                for (int i = 0; i < over.Length; i++) points[i] = UnderBrim(HeroFaceMeshes.OnHair(over[i].x, over[i].y, i == over.Length - 1 ? -0.012f : i == 0 ? -0.01f : lift), 0.034f);
                Strand(k, h, wide, 0.4f, points[1] - new Vector3(0, 0.1f, 0), color, dark, points);
            }

            // Hair on top of the skull goes under a worn helm; what the knight's helmet leaves showing fits under any helm.
            int top = helmet ? 0 : HideLayer.HairTop;
            k.Layer = top;

            if (!helmet)
            {
                if (style == HairStyle.Shaved)
                {
                    k.Custom(h, HeroFaceMeshes.Crop, Vector3.zero, Vector3.one, Color.Lerp(hair, f.Skin, 0.35f));
                }
                else if (style == HairStyle.Curly)
                {
                    // The Alchemist's cap sits on the curls: they spring out below its brim, never through the felt.
                    bool capped = f.Spec.HeroClass == HeroClassId.Alchemist && !f.HatOff;
                    float ringY = capped ? 0.15f : 0.22f;
                    k.Custom(h, HeroFaceMeshes.HairUnder, Vector3.zero, Vector3.one, dark);
                    k.Custom(h, HeroFaceMeshes.Hair, Vector3.zero, Vector3.one, dark);
                    for (int i = 0; i < 11; i++)
                    {
                        float a = (i / 11f) * Mathf.PI * 2f;
                        var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        // Skip the face: curls only round the sides, the back and the crown.
                        if (dir.z > 0.55f) continue;
                        k.Ball(h, UnderBrim(new Vector3(0, ringY, -0.06f) + dir * 0.23f + Vector3.up * ((capped ? 0.02f : 0.06f) * Mathf.Sin(a * 3f)), 0.095f),
                            Vector3.one * (0.17f + 0.03f * Mathf.Sin(a * 5f)), i % 2 == 0 ? hair : light);
                    }

                    if (!hat && !capped)
                    {
                        for (int i = -1; i <= 1; i++) k.Ball(h, new Vector3(0.1f * i, 0.4f, -0.04f + 0.04f * Mathf.Abs(i)), Vector3.one * 0.18f, hair);
                    }

                    // Curls along the brow and down to the nape, each a clear round lump.
                    for (int i = -2; i <= 2; i++)
                    {
                        float a = i * 27f * Mathf.Deg2Rad;
                        k.Ball(h, UnderBrim(new Vector3(Mathf.Sin(a) * 0.225f, (capped ? 0.285f : 0.318f) - 0.012f * Mathf.Abs(i), Mathf.Cos(a) * 0.215f - 0.02f), 0.06f), new Vector3(0.115f, 0.1f, 0.1f), i % 2 == 0 ? hair : light);
                    }

                    for (int i = -2; i <= 2; i++)
                    {
                        float a = i * 30f * Mathf.Deg2Rad;
                        k.Ball(h, new Vector3(Mathf.Sin(a) * 0.24f, 0.075f + 0.012f * Mathf.Abs(i), -Mathf.Cos(a) * 0.24f), Vector3.one * (0.125f - 0.008f * Mathf.Abs(i)), i % 2 == 0 ? light : hair);
                    }
                }
                else
                {
                    k.Custom(h, HeroFaceMeshes.HairUnder, Vector3.zero, Vector3.one, dark);
                    k.Custom(h, HeroFaceMeshes.Hair, Vector3.zero, Vector3.one, hair);
                    if (f.T.Cut == HairCut.SideSwept)
                    {
                        // One big fringe swept across to the weapon side.
                        for (int i = 0; i < 4; i++)
                        {
                            float o = i * 9f;
                            OverBrow(i, i % 2 == 0 ? hair : light, 0.17f, new Vector2(88 - o, -0.62f + i * 0.1f), new Vector2(66 - o, -0.18f + i * 0.08f), new Vector2(46 - o * 0.7f, 0.34f + i * 0.06f), new Vector2(26 - o * 0.4f, 0.86f));
                        }
                    }
                    else if (style == HairStyle.Long)
                    {
                        // Parted: long sweeps to the weapon side, shorter ones to the other.
                        for (int i = 0; i < 3; i++)
                        {
                            OverBrow(i, i == 1 ? light : hair, 0.15f, new Vector2(84, -0.2f), new Vector2(64 - i * 7, 0.12f + i * 0.02f), new Vector2(45 - i * 8, 0.52f), new Vector2(24 - i * 8, 0.98f));
                            if (i < 2) OverBrow(i, i == 0 ? light : hair, 0.14f, new Vector2(84, -0.22f), new Vector2(62 - i * 8, -0.46f), new Vector2(42 - i * 9, -0.76f), new Vector2(20 - i * 8, -1.05f));
                        }
                    }
                    else
                    {
                        // A fringe of five locks that lap over each other, combed to one side.
                        for (int i = 0; i < 5; i++)
                        {
                            float a = -0.78f + i * 0.34f;
                            OverBrow(i % 2, i % 2 == 0 ? hair : light, 0.16f, new Vector2(82, a * 0.7f - 0.12f), new Vector2(58, a - 0.02f), new Vector2(40, a + 0.1f), new Vector2(i == 0 || i == 4 ? 19 : 25, a + 0.24f));
                        }
                    }

                    if (style == HairStyle.Short)
                    {
                        // Locks down the back that end in points over the nape, the shade of the layer below between them.
                        for (int i = -2; i <= 2; i++)
                        {
                            float a = i * 0.4f;
                            OverBrow(i & 1, i % 2 == 0 ? Color.Lerp(hair, light, 0.5f) : hair, 0.17f, new Vector2(118, a * 0.7f), new Vector2(146, a), new Vector2(170, a * 1.02f), new Vector2(194 - Mathf.Abs(i) * 5, a * 0.9f));
                        }
                    }
                }

                if (f.T.Cut == HairCut.Neat && !hat)
                {
                    // A sharp parting and a slick shine.
                    k.Box(h, new Vector3(-0.08f, 0.42f, 0.0f), new Vector3(0.015f, 0.02f, 0.4f), f.SkinShade, new Vector3(0, 0, 14));
                    k.Ball(h, new Vector3(0.06f, 0.4f, 0.04f), new Vector3(0.16f, 0.04f, 0.24f), Color.Lerp(hair, Color.white, 0.35f));
                }
            }
            else
            {
                // Under the helmet: a fringe of locks under the brim, unless shaved.
                if (style != HairStyle.Shaved)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -0.13f + i * 0.075f;
                        Strand(k, h, 0.1f, 0.5f, Vector3.forward, i % 2 == 0 ? hair : light, hair, new Vector3(x, 0.32f, 0.19f), new Vector3(x + 0.012f, 0.275f, 0.224f), new Vector3(x + 0.045f, 0.236f - 0.008f * (i % 2), 0.222f));
                    }
                }

                if (style == HairStyle.Short || style == HairStyle.Curly)
                {
                    for (int s = -1; s <= 1; s += 2) k.Ball(h, new Vector3(0.215f * s, 0.06f, 0.1f), new Vector3(0.05f, 0.11f, 0.06f), hair);
                }

                if (style == HairStyle.Curly)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float x = (i - 2) * 0.085f;
                        k.Ball(h, new Vector3(x, -0.06f - 0.015f * Mathf.Abs(i - 2), -0.2f + 0.02f * Mathf.Abs(i - 2)), Vector3.one * 0.12f, hair);
                    }
                }
            }

            // Hanging styles sway; under the knight's helmet only loose hair is left out. They show under a worn helm too.
            k.Layer = 0;
            switch (style)
            {
                case HairStyle.Long when helmet:
                {
                    // What the neck guard leaves: a hem of short locks from under its lip, lying on the cape.
                    var back = k.Pivot(h, "HairBack", new Vector3(0, -0.1f, -0.27f));
                    for (int i = -2; i <= 2; i++)
                    {
                        float reach = 0.2f - 0.028f * Mathf.Abs(i);
                        Strand(k, back, 0.125f, 0.6f, Vector3.back, i % 2 == 0 ? hair : light, dark, new Vector3(0.06f * i, 0.05f, -0.03f), new Vector3(0.068f * i, -0.05f, -0.07f + 0.01f * Mathf.Abs(i)),
                            new Vector3(0.072f * i, -0.03f - reach * 0.6f, -0.066f), new Vector3(0.066f * i + 0.012f, -0.03f - reach, -0.045f));
                    }

                    Sway(f, back, 2.5f, 0.35f, 0.25f);
                    break;
                }

                case HairStyle.Long:
                {
                    var back = k.Pivot(h, "HairBack", new Vector3(0, 0.26f, -0.16f));
                    k.Stroke(back, new[] { new Vector4(0, 0.06f, 0.0f, 0.36f), new Vector4(0, -0.12f, -0.03f, 0.46f), new Vector4(0, -0.3f, -0.02f, 0.44f), new Vector4(0, -0.4f, 0f, 0.3f) }, 0.36f, Vector3.back, dark, 0f, 2, 10);
                    // Seven locks over it, each ending in its own point, so it falls as hair rather than a block.
                    for (int i = -3; i <= 3; i++)
                    {
                        float out1 = 0.012f * i * i;
                        float len = 0.5f - 0.02f * i * i + 0.03f * (i % 2 == 0 ? 1f : 0f);
                        Strand(k, back, 0.14f, 0.55f, new Vector3(0.12f * i, 0, -1), i % 2 == 0 ? hair : light, dark, new Vector3(0.05f * i, 0.09f, -0.045f + out1 * 0.4f), new Vector3(0.068f * i, -0.1f, -0.095f + out1),
                            new Vector3(0.07f * i, -len * 0.62f, -0.095f + out1), new Vector3(0.06f * i + 0.02f, -len, -0.05f + out1));
                    }

                    Sway(f, back, 2.5f, 0.35f, 0.25f);
                    k.Layer = top;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Strand(k, h, 0.12f, 0.7f, new Vector3(s, 0, 0.5f), s > 0 ? hair : light, dark, new Vector3(0.2f * s, 0.2f, 0.1f), new Vector3(0.24f * s, 0.06f, 0.09f), new Vector3(0.235f * s, -0.06f, 0.08f), new Vector3(0.205f * s, -0.17f, 0.095f));
                    }

                    k.Layer = 0;
                    break;
                }

                // Tied hair is tucked up inside a helmet: down the back it ran through the neck guard, the cape and the family mark.
                case HairStyle.Ponytail when helmet:
                case HairStyle.Braids when helmet:
                    break;

                case HairStyle.Ponytail:
                {
                    var tail = k.Pivot(h, "Ponytail", new Vector3(0, 0.27f, -0.27f));
                    k.Can(tail, Vector3.zero, new Vector3(0.09f, 0.03f, 0.09f), f.Crest, new Vector3(70, 0, 0));
                    // A full tail that swings out from its band and falls to a point, two lighter locks lying on it.
                    Strand(k, tail, 0.16f, 0.85f, Vector3.back, hair, dark, new Vector3(0, 0.01f, -0.01f), new Vector3(0, -0.02f, -0.075f), new Vector3(0, -0.16f, -0.125f), new Vector3(0, -0.31f, -0.105f), new Vector3(0.012f, -0.43f, -0.06f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Strand(k, tail, 0.085f, 0.7f, new Vector3(0.6f * s, 0, -1), s > 0 ? light : hair, hair, new Vector3(0.01f * s, 0.01f, -0.02f), new Vector3(0.035f * s, -0.035f, -0.11f), new Vector3(0.045f * s, -0.17f, -0.165f), new Vector3(0.026f * s, -0.33f - 0.02f * s, -0.12f));
                    }

                    Sway(f, tail, 4f, 0.5f, 0.45f);
                    break;
                }

                case HairStyle.Braids:
                {
                    var braids = k.Pivot(h, "Braids", new Vector3(0, 0.1f, -0.18f));
                    const float apart = 0.14f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            float size = 0.095f - i * 0.007f;
                            k.Ball(braids, new Vector3(apart * s, -0.07f - i * 0.075f, -0.03f - i * 0.012f), new Vector3(size * 1.1f, size * 0.95f, size), i % 2 == 0 ? hair : light);
                        }

                        k.Can(braids, new Vector3(apart * s, -0.37f, -0.08f), new Vector3(0.05f, 0.02f, 0.05f), f.Crest);
                        Strand(k, braids, 0.07f, 0.9f, Vector3.back, hair, dark, new Vector3(apart * s, -0.375f, -0.08f), new Vector3(apart * s, -0.42f, -0.085f), new Vector3(apart * s, -0.49f, -0.07f));
                    }

                    Sway(f, braids, 3f, 0.45f, 0.35f);
                    break;
                }
            }

            k.Layer = top;
            Cut(f);
            Streak(f);
            Tips(f);
            k.Layer = 0;
        }

        /// <summary>
        /// The gene's haircut over the inherited style. What shows depends on
        /// the headgear: a bare head shows the whole cut; under a helmet or a
        /// hat the cut spills out at the sides and the back, where the fight
        /// camera sees it.
        /// </summary>
        private static void Cut(Frame f)
        {
            var cut = f.T.Cut;
            if (cut <= HairCut.SideSwept) return;
            var k = f.Kit;
            var h = f.Head;
            var hair = f.Hair;
            var tuft = Color.Lerp(hair, Palette.Hex(0xFFD9A0), 0.13f);
            bool helmet = f.Gear == Headgear.Helmet;
            bool covered = helmet || f.Gear == Headgear.Hat;
            // How far below the top tufts start when something covers the crown.
            float under = f.Gear == Headgear.Helmet ? 0.06f : f.Gear == Headgear.Hat ? 0.26f : 0.3f;

            switch (cut)
            {
                case HairCut.Cowlick:
                    if (!covered) Tuft(k, h, new Vector3(0.03f, 0.47f, -0.04f), new Vector3(0.09f, 0.2f, 0.06f), tuft, new Vector3(-30, 0, -18));
                    else Tuft(k, h, new Vector3(0.05f, under + 0.04f, -0.28f), new Vector3(0.08f, 0.16f, 0.06f), tuft, new Vector3(-120, 0, -20));
                    break;
                case HairCut.Bedhead when helmet:
                case HairCut.Messy when helmet:
                    // Pressed flat under the steel; the fringe at the front shows enough.
                    break;
                case HairCut.Bedhead:
                    // Slept on: a few flat tufts stick out, each its own way.
                    for (int i = 0; i < 6; i++)
                    {
                        float a = 80f + i * 40f;
                        Lock(f, a, (covered ? under : 0.3f) + (i % 2) * 0.05f, 0.24f, i % 2 == 0 ? 20f : covered ? 45f : -35f, 0.17f, 0.12f, i % 2 == 0 ? tuft : hair);
                    }

                    break;
                case HairCut.Messy:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = 96f + i * 24f;
                        Lock(f, a, (covered ? under : 0.24f) + (i % 3) * 0.035f, 0.24f, covered ? 30f + (i % 3) * 16f : 10f + (i % 3 - 1) * 28f, 0.17f, 0.115f, i % 2 == 0 ? tuft : hair);
                    }

                    if (!covered)
                    {
                        for (int i = -1; i <= 1; i++) Tuft(k, h, new Vector3(0.1f * i, 0.42f, -0.02f), new Vector3(0.09f, 0.16f, 0.07f), tuft, new Vector3(-22, 0, -30f * i));
                    }

                    break;
                case HairCut.Upswept:
                    if (!covered)
                    {
                        // Flames of hair standing straight up.
                        for (int i = 0; i < 5; i++)
                        {
                            float x = (i - 2) * 0.09f;
                            float tall = 0.3f - Mathf.Abs(i - 2) * 0.06f;
                            Tuft(k, h, new Vector3(x, 0.4f + tall * 0.4f, -0.03f - Mathf.Abs(i - 2) * 0.02f), new Vector3(0.12f, tall, 0.12f), tuft, new Vector3(-8, 0, -(i - 2) * 12f));
                        }
                    }
                    else
                    {
                        for (int s = -1; s <= 1; s += 2)
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                Tuft(k, h, new Vector3((0.27f + i * 0.02f) * s, under + 0.02f + i * 0.08f, -0.08f - i * 0.06f), new Vector3(0.08f, 0.2f, 0.07f), tuft, new Vector3(-20, 0, -40f * s));
                            }
                        }
                    }

                    break;
                case HairCut.Wild:
                {
                    // A mane: big locks swept back and down round the sides and the back, ending above the collar.
                    float top = helmet ? 0.1f : covered ? 0.24f : 0.27f;
                    int rows = helmet ? 1 : 2;
                    for (int row = 0; row < rows; row++)
                    {
                        int count = 7 + row;
                        for (int i = 0; i < count; i++)
                        {
                            float a = 180f + (i - (count - 1) * 0.5f) * (helmet ? 27f : 28f);
                            bool odd = (i + row) % 2 == 1;
                            Lock(f, a, top + (1 - row) * (helmet ? 0f : 0.02f) - row * 0.15f, helmet ? 0.28f : 0.22f, (odd ? 34f : 50f) + row * 6f, helmet && (i == 0 || i == count - 1) ? 0.12f : odd ? 0.2f : 0.24f, 0.17f, odd ? tuft : hair);
                        }
                    }

                    if (!covered)
                    {
                        for (int i = -1; i <= 1; i++) Tuft(k, h, new Vector3(0.12f * i, 0.43f, -0.08f), new Vector3(0.14f, 0.22f, 0.11f), i == 0 ? tuft : hair, new Vector3(-42, 0, -30f * i));
                    }

                    break;
                }
            }
        }

        /// <summary>
        /// A lock of hair or fur swept through <paramref name="points"/> from its root to its tip: it swells after the
        /// root and runs out to a point. <paramref name="flat"/> is its thickness against its width, across <paramref name="facing"/>.
        /// </summary>
        private static void Strand(HeroKit k, Transform pivot, float wide, float flat, Vector3 facing, Color color, Color tip, params Vector3[] points)
        {
            var keys = new Vector4[points.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float t = i / (keys.Length - 1f);
                float w = Mathf.Min(Mathf.Lerp(0.6f, 1f, t * 2.5f), Mathf.Max(0.05f, 1.35f * Mathf.Pow(1f - t, 0.55f)));
                keys[i] = new Vector4(points[i].x, points[i].y, points[i].z, wide * w);
            }

            k.Fade(pivot, keys, flat, facing.normalized, color, Color.Lerp(color, tip, 0.6f), 0f, 2, 6);
        }

        /// <summary>A tuft that stands where a cone of this size would, bent a little at the tip.</summary>
        private static void Tuft(HeroKit k, Transform pivot, Vector3 center, Vector3 size, Color color, Vector3 euler)
        {
            var turn = Quaternion.Euler(euler);
            var up = turn * Vector3.up * size.y;
            var bend = turn * Vector3.back * (size.y * 0.16f);
            Strand(k, pivot, size.x * 1.1f, size.z / size.x, turn * Vector3.forward, color, Color.Lerp(color, Palette.Hex(0x1C1020), 0.3f), center - up * 0.55f, center - up * 0.1f - bend * 0.5f, center + up * 0.28f, center + up * 0.6f + bend);
        }

        /// <summary>
        /// One pointed lock growing out of the head: <paramref name="around"/>
        /// degrees from the nose, <paramref name="down"/> degrees below level.
        /// </summary>
        private static void Lock(Frame f, float around, float y, float radius, float down, float length, float wide, Color color)
        {
            var side = Quaternion.Euler(0, around, 0) * Vector3.forward;
            var along = side * Mathf.Cos(down * Mathf.Deg2Rad) + Vector3.down * Mathf.Sin(down * Mathf.Deg2Rad);
            // It leaves the head along its own way and curls up a little at the end.
            var root = side * radius + new Vector3(0, y, -0.03f) - along * (length * 0.12f);
            var lift = Vector3.Cross(Vector3.Cross(side, Vector3.up), along).normalized;
            if (lift.y < 0f) lift = -lift;
            Strand(f.Kit, f.Head, wide * 1.15f, 0.62f, lift, color, Color.Lerp(color, Palette.Hex(0x1C1020), 0.34f), root, root + along * (length * 0.45f) - lift * (length * 0.06f), root + along * (length * 0.8f), root + along * (length * 1.1f) + lift * (length * 0.14f));
        }

        /// <summary>
        /// A lock of another colour at the front and down the back: Haunted's
        /// fright-white, or the other parent's hair, so a child still shows
        /// where it came from.
        /// </summary>
        private static void Streak(Frame f)
        {
            Color? streak = f.T.Streak;
            if (!streak.HasValue && f.Spec.ParentLook.HasValue && f.Style != HairStyle.Shaved)
            {
                var parent = f.Spec.ParentLook.Value;
                if (parent.hairColor != f.Spec.Look.hairColor) streak = HeroLooks.Hair(parent);
            }

            if (!streak.HasValue) return;
            var k = f.Kit;
            var h = f.Head;
            var c = streak.Value;
            if (f.Gear == Headgear.Helmet)
            {
                k.Ball(h, new Vector3(-0.1f, 0.255f, 0.215f), new Vector3(0.09f, 0.08f, 0.07f), c, new Vector3(0, 0, 18));
                // At the back only where hair comes out below the neck guard; else it is a scrap stuck to the cape.
                if (f.Style == HairStyle.Long) k.Pill(h, new Vector3(-0.115f, -0.165f, -0.335f), new Vector3(0.07f, 0.075f, 0.07f), c, new Vector3(4, 0, 5));
                return;
            }

            // It lies on the hair from the brow over the crown to the nape, thinner at both ends.
            const int pieces = 9;
            for (int i = 0; i < pieces; i++)
            {
                float over = Mathf.Lerp(46f, 186f, i / (pieces - 1f));
                var at = HeroFaceMeshes.OnHair(over, -0.44f, -0.004f);
                var along = HeroFaceMeshes.OnHair(over + 6f, -0.44f, 0f) - HeroFaceMeshes.OnHair(over - 6f, -0.44f, 0f);
                float wide = i == 0 || i == pieces - 1 ? 0.055f : 0.075f;
                k.Ball(h, at, new Vector3(wide, 0.045f, 0.128f), c, Quaternion.LookRotation(along, at - new Vector3(0, 0.1f, 0)).eulerAngles);
            }
        }

        /// <summary>Ember Blood: the hair smoulders at the ends, and the plume or feather burns.</summary>
        private static void Tips(Frame f)
        {
            if (!f.T.Tips.HasValue) return;
            var k = f.Kit;
            var h = f.Head;
            var c = f.T.Tips.Value;
            var hot = Color.Lerp(c, Palette.Hex(0xFFE08A), 0.4f);
            bool covered = f.Gear == Headgear.Helmet || f.Gear == Headgear.Hat;
            if (!covered)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = (i / 6f) * Mathf.PI * 2f;
                    k.Cone(h, new Vector3(Mathf.Cos(a) * 0.17f, 0.4f, Mathf.Sin(a) * 0.16f - 0.04f), new Vector3(0.07f, 0.12f, 0.07f), i % 2 == 0 ? c : hot,
                        new Vector3(Mathf.Sin(a) * -25f, 0, Mathf.Cos(a) * 25f), 1.6f);
                }
            }

            // Under a helmet's neck guard no hair shows; the outer two ends came through the steel and read as a pair of eyes.
            if (f.Gear == Headgear.Helmet) return;
            for (int i = -1; i <= 1; i++)
            {
                k.Cone(h, new Vector3(0.11f * i, covered ? 0.03f : 0.12f, -0.27f), new Vector3(0.07f, 0.1f, 0.06f), i == 0 ? hot : c, new Vector3(-150, 0, 0), 1.6f);
            }
        }

        // ---------- Beard and mouth ----------

        /// <summary>Beards and the mouth the genes give the heir on top of them.</summary>
        private static void Beard(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var beardColor = f.Hair;
            var light = Color.Lerp(beardColor, Palette.Hex(0xFFD9A0), 0.13f);
            bool square = (f.T.Marks & Marks.Jaw) != 0;
            float mouthZ = 0.232f;
            switch (f.BeardStyle)
            {
                case BeardStyle.Stubble:
                    k.Custom(h, HeroFaceMeshes.Stubble(square), Vector3.zero, Vector3.one, Color.Lerp(f.Skin, beardColor, 0.2f), emission: SkinGlow);
                    mouthZ = 0.236f;
                    break;
                case BeardStyle.Full:
                case BeardStyle.Long:
                    k.Custom(h, HeroFaceMeshes.Beard(square), Vector3.zero, Vector3.one, beardColor);
                    // The chin in locks that hang from the jaw to their own points, the middle one catching the light.
                    var shade = Color.Lerp(beardColor, Palette.Hex(0x1C1020), 0.34f);
                    bool full = f.BeardStyle == BeardStyle.Long;
                    float long1 = full ? 0.46f : 0.13f;
                    k.Ball(h, new Vector3(0, full ? -0.13f : -0.075f, 0.14f), new Vector3(0.33f, full ? 0.3f : 0.2f, 0.2f), beardColor);
                    for (int i = -2; i <= 2; i++)
                    {
                        float side = i * 0.068f;
                        float end = long1 * (1f - 0.11f * i * i);
                        Strand(k, h, full ? 0.15f : 0.12f, 0.75f, new Vector3(side * 3f, 0, 1), i % 2 == 0 ? light : beardColor, shade, new Vector3(side, -0.03f, 0.2f - 0.012f * i * i), new Vector3(side * 1.12f, -0.07f - end * 0.35f, 0.222f - 0.014f * i * i),
                            new Vector3(side * 0.9f, -0.07f - end * 0.72f, 0.2f - 0.01f * i * i), new Vector3(side * 0.5f + 0.012f, -0.07f - end, 0.17f));
                    }

                    if (full)
                    {
                        // It shows past the jaw from behind.
                        for (int s = -1; s <= 1; s += 2) Strand(k, h, 0.15f, 0.8f, new Vector3(s, 0, 0.4f), beardColor, shade, new Vector3(0.18f * s, 0.0f, 0.06f), new Vector3(0.215f * s, -0.1f, 0.05f), new Vector3(0.2f * s, -0.2f, 0.06f), new Vector3(0.15f * s, -0.3f, 0.1f));
                    }

                    // Moustache: two locks from under the nose that turn up at the ends.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        k.Stroke(h, new[]
                        {
                            new Vector4(0.002f * s, 0.042f, 0.256f, 0.03f), new Vector4(0.045f * s, 0.03f, 0.272f, 0.054f), new Vector4(0.092f * s, 0.008f, 0.252f, 0.036f), new Vector4(0.128f * s, 0.02f, 0.224f, 0.007f),
                        }, 0.8f, Vector3.forward, light, 0f, 2, 6);
                    }

                    mouthZ = 0.268f;
                    break;
            }

            float y = f.BeardStyle >= BeardStyle.Full ? -0.025f : -0.02f;
            MouthFor(f, y, mouthZ);
            if ((f.T.Marks & Marks.Crumbs) != 0)
            {
                for (int i = 0; i < 5; i++) k.Ball(h, new Vector3(-0.08f + i * 0.04f, y - 0.05f - (i % 2) * 0.02f, mouthZ - 0.005f), Vector3.one * 0.018f, Palette.Hex(0xD9A45A));
            }
        }

        private static void MouthFor(Frame f, float y, float z)
        {
            var k = f.Kit;
            var h = f.Head;
            // A closed mouth is a soft line in the skin's own deep tone, not a black bar.
            var line = f.BeardStyle >= BeardStyle.Full ? Mouth : Color.Lerp(f.Skin, Mouth, 0.72f);
            switch (f.T.Mouth)
            {
                case MouthShape.Smile:
                    k.Arc(h, new Vector3(0, y + 0.035f, z), new Vector2(0.066f, 0.044f), 200, 340, 7, new Vector2(0.015f, 0.018f), line);
                    break;
                case MouthShape.Smirk:
                    k.Arc(h, new Vector3(0.01f, y + 0.03f, z), new Vector2(0.056f, 0.038f), 262, 350, 5, new Vector2(0.015f, 0.018f), line);
                    k.Box(h, new Vector3(-0.022f, y - 0.007f, z), new Vector3(0.05f, 0.014f, 0.018f), line, new Vector3(0, 0, -4));
                    break;
                case MouthShape.Pursed:
                    k.Ball(h, new Vector3(0, y, z), new Vector3(0.045f, 0.035f, 0.03f), Palette.Hex(0xB04A5A));
                    break;
                case MouthShape.Clenched:
                    k.Box(h, new Vector3(0, y, z - 0.004f), new Vector3(0.12f, 0.04f, 0.02f), Mouth);
                    k.Box(h, new Vector3(0, y, z + 0.004f), new Vector3(0.105f, 0.028f, 0.02f), Tooth);
                    k.Box(h, new Vector3(0, y, z + 0.012f), new Vector3(0.105f, 0.005f, 0.01f), Mouth);
                    break;
                case MouthShape.Wavy:
                    for (int i = -1; i <= 1; i++) k.Box(h, new Vector3(i * 0.032f, y + (i == 0 ? 0.006f : -0.002f), z), new Vector3(0.04f, 0.014f, 0.02f), Mouth, new Vector3(0, 0, i == 0 ? 0 : 28f * i));
                    break;
                case MouthShape.Puffed:
                    for (int s = -1; s <= 1; s += 2) k.Ball(h, new Vector3(0.12f * s, 0.0f, 0.17f), new Vector3(0.13f, 0.12f, 0.12f), f.Skin);
                    k.Ball(h, new Vector3(0, y, z + 0.01f), new Vector3(0.035f, 0.03f, 0.03f), Mouth);
                    break;
                case MouthShape.Chew:
                    k.Ball(h, new Vector3(0.13f, 0.0f, 0.16f), new Vector3(0.13f, 0.12f, 0.12f), f.Skin);
                    k.Ball(h, new Vector3(0.02f, y, z), new Vector3(0.07f, 0.035f, 0.03f), Mouth);
                    break;
                case MouthShape.Open:
                    k.Ball(h, new Vector3(0, y - 0.01f, z - 0.01f), new Vector3(0.07f, 0.07f, 0.04f), Mouth);
                    break;
                case MouthShape.Grin:
                    // A wide open grin with teeth: the one face that reads from across the room.
                    k.Ball(h, new Vector3(0, y - 0.016f, z - 0.012f), new Vector3(0.17f, 0.085f, 0.05f), Mouth);
                    k.Box(h, new Vector3(0, y + 0.008f, z + 0.006f), new Vector3(0.13f, 0.024f, 0.02f), EyeWhite);
                    if ((f.T.Marks & Marks.GoldTooth) != 0) k.Box(h, new Vector3(0.035f, y + 0.008f, z + 0.012f), new Vector3(0.026f, 0.026f, 0.02f), Gold, emission: 0.8f);
                    break;
                case MouthShape.Snarl:
                    k.Ball(h, new Vector3(0, y - 0.012f, z - 0.012f), new Vector3(0.16f, 0.07f, 0.05f), Mouth);
                    k.Box(h, new Vector3(0, y + 0.01f, z + 0.006f), new Vector3(0.12f, 0.018f, 0.02f), Tooth);
                    k.Box(h, new Vector3(0, y - 0.03f, z + 0.002f), new Vector3(0.1f, 0.016f, 0.02f), Tooth);
                    for (int s = -1; s <= 1; s += 2) k.Cone(h, new Vector3(0.04f * s, y - 0.0f, z + 0.008f), new Vector3(0.02f, 0.03f, 0.015f), Tooth, new Vector3(0, 0, 180));
                    break;
                default:
                    // At rest: a small smile for the friendly, a level line with one corner up for the stern.
                    if (f.Expression < 0.2f)
                    {
                        k.Box(h, new Vector3(-0.012f, y, z), new Vector3(0.056f, 0.013f, 0.018f), line);
                        k.Box(h, new Vector3(0.026f, y + 0.004f, z), new Vector3(0.028f, 0.013f, 0.018f), line, new Vector3(0, 0, 24));
                    }
                    else
                    {
                        float wide = f.Expression > 0.8f ? 0.062f : 0.05f;
                        k.Arc(h, new Vector3(0, y + 0.028f, z), new Vector2(wide, 0.034f), 212, 328, 6, new Vector2(0.013f, 0.018f), line);
                    }

                    break;
            }

            if ((f.T.Marks & Marks.GoldTooth) != 0 && f.T.Mouth != MouthShape.Grin)
            {
                k.Box(h, new Vector3(0.03f, y - 0.004f, z + 0.008f), new Vector3(0.024f, 0.022f, 0.015f), Gold, emission: 0.8f);
            }
        }

        // ---------- Skin overlays ----------

        /// <summary>Stonehide: grey plates where the skin shows; the shoulder crags are its prop.</summary>
        private static void StoneSkin(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            k.Box(h, new Vector3(-0.165f, 0.03f, 0.17f), new Vector3(0.14f, 0.11f, 0.06f), Stone, new Vector3(0, -38, 18));
            k.Box(h, new Vector3(-0.2f, 0.11f, 0.12f), new Vector3(0.08f, 0.07f, 0.05f), StoneLight, new Vector3(0, -50, -12));
            k.Box(h, new Vector3(0.17f, 0.21f, 0.15f), new Vector3(0.1f, 0.07f, 0.05f), Stone, new Vector3(0, 38, 24));
            k.Box(h, new Vector3(0.06f, 0.12f, -0.24f), new Vector3(0.16f, 0.12f, 0.06f), Stone, new Vector3(0, 0, 12));
            for (int s = -1; s <= 1; s += 2)
            {
                var hand = s > 0 ? f.WeaponHand : f.OffHand;
                k.Box(hand, new Vector3(0.06f * s, 0.01f, 0.0f), new Vector3(0.08f, 0.14f, 0.14f), Stone, new Vector3(0, 0, 10f * s));
                var arm = s > 0 ? f.WeaponArm : f.OffArm;
                k.Box(arm, new Vector3(f.ArmT * 0.5f * s, -f.ArmLen * 1.25f, -0.02f), new Vector3(0.1f, 0.18f, 0.15f), Stone, new Vector3(0, 0, -8f * s));
                k.Box(arm, new Vector3(f.ArmT * 0.45f * s, -f.ArmLen * 1.55f, -0.06f), new Vector3(0.08f, 0.09f, 0.09f), StoneLight, new Vector3(20, 0, 12f * s));
            }

            k.Box(f.Body, new Vector3(0.02f, f.NeckY - 0.06f, -0.085f), new Vector3(0.14f, 0.09f, 0.06f), Stone, new Vector3(10, 0, 15));
        }

        /// <summary>Old Soul: silver hair showing under the helmet or hat, over the ears and at the nape.</summary>
        private static void SilverNape(Frame f)
        {
            if (f.Gear != Headgear.Helmet && f.Gear != Headgear.Hat) return;
            var k = f.Kit;
            var h = f.Head;
            // Thick locks from under the brim, round the back from ear to ear, each a little longer or shorter than the next.
            var light = Color.Lerp(f.Hair, Color.white, 0.2f);
            var dark = Color.Lerp(f.Hair, Palette.Night, 0.22f);
            bool helmet = f.Gear == Headgear.Helmet;
            float out1 = helmet ? 0.3f : 0.25f;
            float top = f.BrimY - (helmet ? 0.05f : 0.1f);
            for (int i = 0; i < 7; i++)
            {
                float around = 180f + (i - 3) * 31f;
                var side = Quaternion.Euler(0, around, 0) * Vector3.forward;
                bool odd = i % 2 == 1;
                float drop = odd ? 0.17f : 0.21f;
                var at = new Vector3(0, top, -0.03f);
                Strand(k, h, 0.18f, 0.6f, side, odd ? light : f.Hair, dark, side * (out1 - 0.03f) + at + Vector3.up * 0.04f, side * (out1 + 0.03f) + at + Vector3.down * (drop * 0.4f), side * (out1 + 0.035f) + at + Vector3.down * (drop * 0.9f), side * (out1 + 0.01f) + at + Vector3.down * (drop * 1.4f));
            }
        }

        private static void EmberVeins(Frame f)
        {
            Veins(f, Ember, 2.2f);
            EmberSeams(f);
        }

        private static void CursedVeins(Frame f) => Veins(f, Curse, 0.6f);

        /// <summary>Zig-zag veins on the cheeks, the back of the neck, the arms and the hands.</summary>
        private static void Veins(Frame f, Color color, float glow)
        {
            var k = f.Kit;
            color = Glow(color, glow);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    k.Box(f.Head, new Vector3((0.205f - i * 0.012f) * s, 0.06f - i * 0.045f, 0.14f + i * 0.02f), new Vector3(0.014f, 0.06f, 0.012f), color,
                        new Vector3(0, 40f * s, (i % 2 == 0 ? 28f : -28f) * s), glow);
                }

                var hand = s > 0 ? f.WeaponHand : f.OffHand;
                k.Box(hand, new Vector3(0.06f * s, 0.03f, 0.0f), new Vector3(0.012f, 0.07f, 0.012f), color, new Vector3(0, 0, 25), glow);
                k.Box(hand, new Vector3(0.062f * s, -0.02f, 0.02f), new Vector3(0.012f, 0.05f, 0.012f), color, new Vector3(0, 0, -25), glow);
                var arm = s > 0 ? f.WeaponArm : f.OffArm;
                for (int i = 0; i < 3; i++)
                {
                    k.Box(arm, new Vector3(f.ArmT * 0.52f * s, -f.ArmLen * (0.9f + i * 0.3f), -0.02f), new Vector3(0.016f, 0.1f, 0.016f), color, new Vector3(0, 0, (i % 2 == 0 ? 25f : -25f) * s), glow);
                }

                // On the bare nape only: on a helmet two lit strokes read as a pair of eyes.
                if (f.Gear != Headgear.Helmet && f.Gear != Headgear.Hat) k.Box(f.Head, new Vector3(0.1f * s, 0.0f, -0.2f), new Vector3(0.014f, 0.09f, 0.012f), color, new Vector3(-30, 0, 25f * s), glow);
            }

            for (int i = 0; i < 3; i++)
            {
                k.Box(f.Body, new Vector3(0.02f - i * 0.02f, f.NeckY - 0.04f - i * 0.05f, -0.09f - i * 0.01f), new Vector3(0.016f, 0.06f, 0.012f), color,
                    new Vector3(0, 0, i % 2 == 0 ? 25f : -25f), glow);
            }
        }
    }
}
