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

        private static void Head(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var t = f.T;
            k.Ball(h, new Vector3(0, HeadCentre, 0), Vector3.one * HeadRadius * 2f, f.Skin);
            // Jaw: a softer, slightly wider lower face reads as a face rather than a ball; Stubborn squares it.
            if ((t.Marks & Marks.Jaw) != 0) k.Box(h, new Vector3(0, 0.0f, 0.05f), new Vector3(0.42f, 0.2f, 0.36f), f.Skin);
            else k.Ball(h, new Vector3(0, 0.03f, 0.03f), new Vector3(0.44f, 0.3f, 0.42f), f.Skin);

            // The family's ears: round, large or pointed, the same for every heir of the bloodline.
            for (int s = -1; s <= 1; s += 2)
            {
                switch (f.FamilyEars)
                {
                    case 1:
                        k.Ball(h, new Vector3(0.255f * s, 0.1f, -0.01f), new Vector3(0.09f, 0.14f, 0.09f), f.Skin);
                        break;
                    case 2:
                        k.Cone(h, new Vector3(0.26f * s, 0.14f, -0.02f), new Vector3(0.07f, 0.16f, 0.06f), f.Skin, new Vector3(0, 0, -38f * s));
                        k.Ball(h, new Vector3(0.245f * s, 0.09f, -0.01f), new Vector3(0.07f, 0.09f, 0.07f), f.Skin);
                        break;
                    default:
                        k.Ball(h, new Vector3(0.245f * s, 0.1f, -0.01f), new Vector3(0.07f, 0.11f, 0.08f), f.Skin);
                        break;
                }

                var blush = (t.Marks & Marks.Rosy) != 0 ? Color.Lerp(f.Skin, Palette.Hex(0xFF4A6A), 0.6f) : f.Blush;
                float blushSize = (t.Marks & Marks.Rosy) != 0 ? 1.35f : 1f;
                k.Ball(h, new Vector3(0.135f * s, 0.035f, 0.205f), new Vector3(0.075f, 0.045f, 0.03f) * blushSize, blush);
            }

            Nose(f);
            Eyes(f);
            EyeLids(f);
            EyeBrows(f);
            FaceMarks(f);
            Hair(f);
        }

        /// <summary>The family nose: round, pointed, broad or a button. Red for the sunburnt and the sniffly.</summary>
        private static void Nose(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            bool red = (f.T.Marks & (Marks.RedNose | Marks.Sunburn)) != 0;
            var nose = red ? Color.Lerp(f.Skin, Palette.Hex(0xE8324A), 0.6f) : f.SkinShade;
            float size = red ? 1.3f : 1f;
            switch (f.FamilyNose)
            {
                case 1:
                    k.Cone(h, new Vector3(0, 0.08f, 0.255f), new Vector3(0.06f, 0.1f, 0.06f) * size, nose, new Vector3(70, 0, 0));
                    break;
                case 2:
                    k.Ball(h, new Vector3(0, 0.065f, 0.245f), new Vector3(0.1f, 0.07f, 0.075f) * size, nose);
                    break;
                case 3:
                    k.Ball(h, new Vector3(0, 0.07f, 0.252f), new Vector3(0.055f, 0.05f, 0.055f) * size, nose);
                    break;
                default:
                    k.Ball(h, new Vector3(0, 0.07f, 0.248f), new Vector3(0.075f, 0.07f, 0.075f) * size, nose);
                    break;
            }
        }

        private static void Eyes(Frame f)
        {
            var k = f.Kit;
            var lids = f.T.Lids;
            // Both eyes on one pivot at eye height: the rig blinks them by squashing it.
            f.EyesPivot = k.Pivot(f.Head, "Eyes", new Vector3(0, 0.135f, 0));
            f.Rig.eyes.Add(f.EyesPivot);
            f.Groups.Add(f.EyesPivot);
            float glow = HeroLooks.EyeGlowFor(f.Spec.Genes);
            float e = f.T.Eyes * (lids == Lids.Wide ? 1.12f : 1f);
            float pupil = lids == Lids.Wide ? 0.6f : lids == Lids.Bright ? 1.1f : 1f;
            float look = lids == Lids.Dreamy ? 0.018f : 0f;
            float shine = lids == Lids.Bright ? 1.5f : 1f;
            bool eagle = f.Has(GeneId.EagleEye);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = 0.097f * s;
                k.Ball(f.EyesPivot, new Vector3(x, 0, 0.2f), new Vector3(0.12f, 0.13f, 0.1f) * e, EyeWhite);
                k.Ball(f.EyesPivot, new Vector3(x, -0.004f + look, 0.242f), new Vector3(0.078f, 0.088f, 0.04f) * e, f.Eyes, emission: glow);
                k.Ball(f.EyesPivot, new Vector3(x, -0.004f + look, 0.256f), new Vector3(0.042f * pupil, 0.05f * pupil, 0.02f) * e, Pupil);
                k.Ball(f.EyesPivot, new Vector3(x + 0.016f, 0.02f + look, 0.266f), new Vector3(0.024f, 0.024f, 0.01f) * shine, Color.white, emission: 2.5f);
                // Eagle Eye's gilded irises catch a second, smaller light low in the iris.
                if (eagle) k.Ball(f.EyesPivot, new Vector3(x - 0.018f, -0.024f + look, 0.264f), new Vector3(0.014f, 0.014f, 0.008f), Color.white, emission: 3f);
            }
        }

        /// <summary>Lids over the eyes: how open, how tired, how calm. Built on the head, so blinking does not move them.</summary>
        private static void EyeLids(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            float cover;
            switch (f.T.Lids)
            {
                case Lids.Calm: cover = 0.3f; break;
                case Lids.Dreamy: cover = 0.42f; break;
                case Lids.Squint: cover = 0.55f; break;
                case Lids.Droopy: cover = 0.62f; break;
                case Lids.Wince:
                    // The weapon-side eye screwed shut, the other half closed.
                    k.Ball(h, new Vector3(0.097f, 0.135f, 0.205f), new Vector3(0.135f, 0.14f, 0.11f), f.SkinShade);
                    k.Box(h, new Vector3(0.097f, 0.135f, 0.262f), new Vector3(0.1f, 0.014f, 0.01f), Pupil, new Vector3(0, 0, -14));
                    k.Ball(h, new Vector3(-0.097f, 0.168f, 0.213f), new Vector3(0.13f, 0.075f, 0.1f), f.SkinShade);
                    return;
                default: return;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                float y = 0.2f - cover * 0.09f;
                k.Ball(h, new Vector3(0.097f * s, y, 0.213f), new Vector3(0.132f, 0.04f + cover * 0.09f, 0.102f), f.SkinShade, new Vector3(0, 0, -8f * s));
                if (f.T.Lids == Lids.Squint)
                {
                    // A squint pushes the lower lid up too.
                    k.Ball(h, new Vector3(0.097f * s, 0.085f, 0.214f), new Vector3(0.13f, 0.05f, 0.1f), f.SkinShade, new Vector3(0, 0, 8f * s));
                }
            }
        }

        private static void EyeBrows(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            // The resting brow angle runs in the family, like the nose and the ears.
            float tilt = Mathf.Lerp(-8f, 14f, f.FamilyBrow);
            float y = 0.228f;
            float thick = 0.028f;
            float wide = 0.105f;
            var color = f.Brow;
            switch (f.T.Brows)
            {
                case Brows.Soft: tilt = -6f; y = 0.236f; thick = 0.022f; break;
                case Brows.Calm: tilt = 0f; break;
                case Brows.Bushy: tilt = -4f; y = 0.236f; thick = 0.055f; wide = 0.135f; color = Color.Lerp(f.Brow, HeroLooks.GreyHair, 0.5f); break;
                case Brows.Raised: tilt = -5f; y = 0.258f; break;
                case Brows.Keen: tilt = 13f; y = 0.222f; thick = 0.022f; wide = 0.115f; break;
                case Brows.Worried: tilt = -17f; y = 0.246f; break;
                case Brows.Furrowed: tilt = 10f; y = 0.212f; thick = 0.036f; break;
                case Brows.Angry: tilt = 25f; y = 0.214f; thick = 0.036f; wide = 0.115f; break;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                float side = tilt;
                float sideY = y;
                if (f.T.Brows == Brows.Smug)
                {
                    // One brow up, one down: the look of someone who knows better.
                    side = s > 0 ? -10f : 6f;
                    sideY = s > 0 ? 0.258f : 0.222f;
                }

                k.Box(h, new Vector3(0.1f * s, sideY, 0.214f), new Vector3(wide, thick, 0.04f), color, new Vector3(0, -14f * s, side * s));
            }

            if (f.T.Brows == Brows.Furrowed || f.T.Brows == Brows.Angry)
            {
                // The crease between the brows.
                k.Box(h, new Vector3(0, 0.205f, 0.25f), new Vector3(0.012f, 0.05f, 0.012f), f.SkinShade);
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
                k.Ring(h, new Vector3(0, 0.135f, -0.0f), new Vector3(0.53f, 0.22f, 0.53f), WarRed, new Vector3(0, 0, 0));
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

            if ((m & Marks.Wrinkles) != 0)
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
        /// style shows; under a helmet a fringe under the brim and whatever
        /// hangs below it at the back; hats sit on top of the full style.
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
            // Hair on top of the skull goes under a worn helm; what the knight's helmet leaves showing fits under any helm.
            int top = helmet ? 0 : HideLayer.HairTop;
            k.Layer = top;

            if (!helmet)
            {
                if (style == HairStyle.Shaved)
                {
                    k.Ball(h, new Vector3(0, 0.17f, -0.03f), new Vector3(0.52f, 0.44f, 0.52f), Color.Lerp(hair, f.Skin, 0.45f));
                }
                else if (style == HairStyle.Curly)
                {
                    k.Ball(h, new Vector3(0, 0.2f, -0.05f), new Vector3(0.54f, 0.44f, 0.52f), hair);
                    for (int i = 0; i < 11; i++)
                    {
                        float a = (i / 11f) * Mathf.PI * 2f;
                        var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        // Skip the face: curls only round the sides, the back and the crown.
                        if (dir.z > 0.55f) continue;
                        k.Ball(h, new Vector3(0, 0.22f, -0.06f) + dir * 0.23f + Vector3.up * (0.06f * Mathf.Sin(a * 3f)),
                            Vector3.one * (0.17f + 0.03f * Mathf.Sin(a * 5f)), hair);
                    }

                    if (!hat)
                    {
                        for (int i = -1; i <= 1; i++) k.Ball(h, new Vector3(0.1f * i, 0.4f, -0.04f + 0.04f * Mathf.Abs(i)), Vector3.one * 0.18f, hair);
                    }

                    for (int i = -1; i <= 1; i++) k.Ball(h, new Vector3(0.09f * i, 0.32f, 0.17f), new Vector3(0.12f, 0.1f, 0.1f), hair);
                }
                else
                {
                    k.Ball(h, new Vector3(0, 0.2f, -0.05f), new Vector3(0.54f, 0.44f, 0.52f), hair);
                    if (f.T.Cut == HairCut.SideSwept)
                    {
                        // One big fringe swept across to the weapon side.
                        k.Ball(h, new Vector3(0.05f, 0.31f, 0.16f), new Vector3(0.4f, 0.12f, 0.13f), hair, new Vector3(0, 0, -18));
                        k.Ball(h, new Vector3(0.2f, 0.22f, 0.14f), new Vector3(0.12f, 0.2f, 0.1f), hair, new Vector3(0, 0, 20));
                    }
                    else if (style == HairStyle.Long)
                    {
                        k.Ball(h, new Vector3(0.07f, 0.315f, 0.165f), new Vector3(0.3f, 0.1f, 0.12f), hair, new Vector3(0, 0, -12));
                        k.Ball(h, new Vector3(-0.1f, 0.31f, 0.16f), new Vector3(0.14f, 0.09f, 0.1f), hair, new Vector3(0, 0, 18));
                    }
                    else
                    {
                        for (int i = -1; i <= 1; i++)
                        {
                            k.Ball(h, new Vector3(0.09f * i, 0.315f - 0.01f * Mathf.Abs(i), 0.17f), new Vector3(0.15f, 0.09f, 0.1f), hair,
                                new Vector3(0, 0, -14f * i));
                        }
                    }

                    if (style == HairStyle.Short)
                    {
                        for (int s = -1; s <= 1; s += 2) k.Box(h, new Vector3(0.232f * s, 0.12f, 0.07f), new Vector3(0.04f, 0.09f, 0.05f), hair);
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
                    for (int i = -1; i <= 1; i++)
                    {
                        k.Ball(h, new Vector3(0.095f * i, 0.262f - 0.012f * Mathf.Abs(i), 0.205f), new Vector3(0.12f, 0.075f, 0.07f), hair,
                            new Vector3(0, 0, -16f * i));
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

            // Hanging styles sway; they hang lower when a helmet pushes them down. They show under a worn helm too.
            k.Layer = 0;
            float hang = helmet ? -0.04f : 0f;
            switch (style)
            {
                case HairStyle.Long:
                {
                    var back = k.Pivot(h, "HairBack", new Vector3(0, 0.26f + hang, -0.16f));
                    k.Pill(back, new Vector3(0, -0.16f, -0.035f), new Vector3(0.44f, 0.18f, 0.18f), hair);
                    // Three locks at the ends, so it falls as hair rather than a block.
                    for (int i = -1; i <= 1; i++)
                    {
                        k.Pill(back, new Vector3(0.13f * i, -0.36f + 0.03f * Mathf.Abs(i), -0.04f), new Vector3(0.15f, 0.15f, 0.14f), hair, new Vector3(0, 0, -8f * i));
                    }

                    Sway(f, back, 2.5f, 0.35f, 0.25f);
                    if (!helmet)
                    {
                        k.Layer = top;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            k.Pill(h, new Vector3(0.215f * s, 0.0f, 0.075f), new Vector3(0.09f, 0.15f, 0.1f), hair, new Vector3(0, 0, -6f * s));
                        }

                        k.Layer = 0;
                    }

                    break;
                }

                case HairStyle.Ponytail:
                {
                    float y = helmet ? 0.08f : 0.27f;
                    var tail = k.Pivot(h, "Ponytail", new Vector3(0, y, -0.27f));
                    k.Can(tail, Vector3.zero, new Vector3(0.09f, 0.03f, 0.09f), f.Crest, new Vector3(70, 0, 0));
                    k.Pill(tail, new Vector3(0, -0.14f, -0.07f), new Vector3(0.14f, 0.16f, 0.13f), hair, new Vector3(28, 0, 0));
                    k.Ball(tail, new Vector3(0, -0.3f, -0.08f), new Vector3(0.11f, 0.14f, 0.1f), hair);
                    Sway(f, tail, 4f, 0.5f, 0.45f);
                    break;
                }

                case HairStyle.Braids:
                {
                    var braids = k.Pivot(h, "Braids", new Vector3(0, 0.1f + hang, -0.18f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            float size = 0.095f - i * 0.007f;
                            k.Ball(braids, new Vector3(0.14f * s, -0.07f - i * 0.075f, -0.03f - i * 0.012f), new Vector3(size, size * 0.95f, size), hair);
                        }

                        k.Can(braids, new Vector3(0.14f * s, -0.37f, -0.08f), new Vector3(0.05f, 0.02f, 0.05f), f.Crest);
                        k.Ball(braids, new Vector3(0.14f * s, -0.42f, -0.08f), new Vector3(0.06f, 0.08f, 0.06f), hair);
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
            var tuft = Color.Lerp(hair, Color.white, 0.06f);
            bool covered = f.Gear == Headgear.Helmet || f.Gear == Headgear.Hat;
            // How far below the top tufts start when something covers the crown.
            float under = f.Gear == Headgear.Helmet ? 0.06f : f.Gear == Headgear.Hat ? 0.26f : 0.3f;

            switch (cut)
            {
                case HairCut.Cowlick:
                    if (!covered) k.Cone(h, new Vector3(0.03f, 0.47f, -0.04f), new Vector3(0.09f, 0.2f, 0.06f), tuft, new Vector3(-30, 0, -18));
                    else k.Cone(h, new Vector3(0.05f, under + 0.04f, -0.28f), new Vector3(0.08f, 0.16f, 0.06f), tuft, new Vector3(-120, 0, -20));
                    break;
                case HairCut.Bedhead:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = -150f + i * 75f;
                        var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                        float y = covered ? under : 0.36f;
                        k.Cone(h, new Vector3(dir.x * 0.25f, y + (i % 2) * 0.04f, dir.z * 0.24f - 0.05f), new Vector3(0.1f, 0.18f, 0.07f), tuft,
                            new Vector3(-dir.z * 70f, 0, dir.x * 70f + (i % 2 == 0 ? 15f : -15f)));
                    }

                    break;
                case HairCut.Messy:
                    for (int i = 0; i < 7; i++)
                    {
                        float a = 110f + i * 23f;
                        var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                        float y = covered ? under - 0.02f + (i % 3) * 0.03f : 0.3f + (i % 3) * 0.05f;
                        k.Cone(h, new Vector3(dir.x * 0.26f, y, dir.z * 0.26f - 0.04f), new Vector3(0.09f, 0.17f, 0.07f), tuft,
                            new Vector3(-dir.z * 80f + (i % 2) * 20f, 0, dir.x * 80f - (i % 3 - 1) * 20f));
                    }

                    if (!covered)
                    {
                        for (int i = -1; i <= 1; i++) k.Cone(h, new Vector3(0.1f * i, 0.42f, -0.02f), new Vector3(0.08f, 0.16f, 0.06f), tuft, new Vector3(-10, 0, -30f * i));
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
                            k.Cone(h, new Vector3(x, 0.4f + tall * 0.4f, -0.03f - Mathf.Abs(i - 2) * 0.02f), new Vector3(0.12f, tall, 0.12f), tuft, new Vector3(-8, 0, -(i - 2) * 12f));
                        }
                    }
                    else
                    {
                        for (int s = -1; s <= 1; s += 2)
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                k.Cone(h, new Vector3((0.27f + i * 0.02f) * s, under + 0.02f + i * 0.08f, -0.08f - i * 0.06f), new Vector3(0.08f, 0.2f, 0.07f), tuft, new Vector3(-20, 0, -40f * s));
                            }
                        }
                    }

                    break;
                case HairCut.Wild:
                {
                    // A mane: big locks fanning out round the back and sides, down to the shoulders.
                    float top = covered ? under : 0.3f;
                    for (int i = 0; i < 9; i++)
                    {
                        float a = 95f + i * 21f;
                        var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                        for (int row = 0; row < 2; row++)
                        {
                            float y = top - row * 0.2f;
                            k.Cone(h, new Vector3(dir.x * (0.25f + row * 0.04f), y, dir.z * (0.25f + row * 0.04f) - 0.05f), new Vector3(0.16f, 0.32f, 0.12f), row == 0 ? hair : tuft,
                                new Vector3(-dir.z * (70f + row * 40f), 0, dir.x * (70f + row * 40f)));
                        }
                    }

                    if (!covered)
                    {
                        for (int i = -1; i <= 1; i++) k.Cone(h, new Vector3(0.12f * i, 0.44f, -0.06f), new Vector3(0.13f, 0.24f, 0.1f), hair, new Vector3(-30, 0, -28f * i));
                    }

                    break;
                }
            }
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
                k.Pill(h, new Vector3(-0.14f, 0.0f, -0.25f), new Vector3(0.08f, 0.12f, 0.06f), c, new Vector3(10, 0, 8));
                return;
            }

            k.Ball(h, new Vector3(-0.1f, 0.32f, 0.16f), new Vector3(0.09f, 0.1f, 0.11f), c, new Vector3(0, 0, 20));
            k.Box(h, new Vector3(-0.11f, 0.3f, -0.08f), new Vector3(0.08f, 0.05f, 0.46f), c, new Vector3(0, 0, 8));
            k.Ball(h, new Vector3(-0.11f, 0.17f, -0.29f), new Vector3(0.09f, 0.22f, 0.06f), c);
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
            float mouthZ = 0.212f;
            switch (f.BeardStyle)
            {
                case BeardStyle.Stubble:
                    k.Ball(h, new Vector3(0, -0.005f, 0.045f), new Vector3(0.45f, 0.24f, 0.4f), Color.Lerp(f.Skin, beardColor, 0.42f));
                    mouthZ = 0.228f;
                    break;
                case BeardStyle.Full:
                case BeardStyle.Long:
                    k.Ball(h, new Vector3(0, -0.035f, 0.06f), new Vector3(0.46f, 0.3f, 0.42f), beardColor);
                    k.Ball(h, new Vector3(0, -0.1f, 0.12f), new Vector3(0.3f, 0.2f, 0.24f), beardColor);
                    if (f.BeardStyle == BeardStyle.Long)
                    {
                        k.Cone(h, new Vector3(0, -0.34f, 0.15f), new Vector3(0.32f, 0.44f, 0.22f), beardColor, new Vector3(188, 0, 0));
                        k.Ball(h, new Vector3(0, -0.2f, 0.15f), new Vector3(0.3f, 0.24f, 0.2f), beardColor);
                        // The tip shows past the shoulders from behind.
                        for (int s = -1; s <= 1; s += 2) k.Ball(h, new Vector3(0.2f * s, -0.12f, 0.02f), new Vector3(0.12f, 0.2f, 0.14f), beardColor);
                    }

                    // Moustache.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        k.Pill(h, new Vector3(0.055f * s, 0.018f, 0.248f), new Vector3(0.05f, 0.06f, 0.045f), beardColor, new Vector3(0, 0, 68f * s));
                    }

                    mouthZ = 0.262f;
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
            switch (f.T.Mouth)
            {
                case MouthShape.Smile:
                    k.Arc(h, new Vector3(0, y + 0.03f, z), new Vector2(0.06f, 0.04f), 205, 335, 5, new Vector2(0.016f, 0.02f), Mouth);
                    break;
                case MouthShape.Smirk:
                    k.Arc(h, new Vector3(0.02f, y + 0.025f, z), new Vector2(0.05f, 0.035f), 270, 345, 3, new Vector2(0.016f, 0.02f), Mouth);
                    k.Box(h, new Vector3(-0.03f, y - 0.006f, z), new Vector3(0.05f, 0.016f, 0.02f), Mouth);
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
                    if (f.Expression < 0.4f)
                    {
                        for (int s = -1; s <= 1; s += 2)
                        {
                            k.Box(h, new Vector3(0.025f * s, y + 0.004f, z), new Vector3(0.05f, 0.016f, 0.02f), Mouth, new Vector3(0, 0, 16f * s));
                        }
                    }
                    else
                    {
                        k.Box(h, new Vector3(0, y, z), new Vector3(f.Expression > 0.8f ? 0.08f : 0.065f, 0.016f, 0.02f), Mouth);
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
            // Over the neck guard at the back, in three locks, and a tuft over each ear.
            float y = f.BrimY - 0.12f;
            k.Ball(h, new Vector3(0, y, -0.3f), new Vector3(0.24f, 0.2f, 0.12f), f.Hair);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(h, new Vector3(0.14f * s, y + 0.01f, -0.26f), new Vector3(0.18f, 0.19f, 0.13f), f.Hair, new Vector3(0, -32f * s, 14f * s));
                k.Ball(h, new Vector3(0.25f * s, y + 0.02f, -0.1f), new Vector3(0.09f, 0.17f, 0.14f), f.Hair, new Vector3(0, 0, 10f * s));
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

                k.Box(f.Head, new Vector3(0.1f * s, 0.0f, -0.2f), new Vector3(0.014f, 0.09f, 0.012f), color, new Vector3(-30, 0, 25f * s), glow);
            }

            for (int i = 0; i < 3; i++)
            {
                k.Box(f.Body, new Vector3(0.02f - i * 0.02f, f.NeckY - 0.04f - i * 0.05f, -0.09f - i * 0.01f), new Vector3(0.016f, 0.06f, 0.012f), color,
                    new Vector3(0, 0, i % 2 == 0 ? 25f : -25f), glow);
            }
        }
    }
}
