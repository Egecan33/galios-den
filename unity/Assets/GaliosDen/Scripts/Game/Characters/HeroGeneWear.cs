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
                case Dye.Neat: return new DyeSpec(-1f, 0f, 0.8f, 1.1f, 0xF4F6FA, 0.12f);
                case Dye.Sunrise: return new DyeSpec(0.08f, 0.75f, 1.15f, 1.12f, 0xFFD27A, 0.15f);
                case Dye.Bright: return new DyeSpec(-1f, 0f, 1.45f, 1.2f, 0xFFFFFF, 0f);
                case Dye.Earthy: return new DyeSpec(0.09f, 0.8f, 0.75f, 0.88f, 0x7A5A36, 0.12f);
                case Dye.Faded: return new DyeSpec(-1f, 0f, 0.5f, 0.95f, 0xD8D0C0, 0.25f);
                case Dye.Pastel: return new DyeSpec(-1f, 0f, 0.6f, 1.15f, 0xFFE4F0, 0.32f);
                case Dye.Dark: return new DyeSpec(-1f, 0f, 0.7f, 0.6f, 0x41394C, 0.22f);
                case Dye.Fiery: return new DyeSpec(0.06f, 0.85f, 1.1f, 1f, 0xAA6546, 0.35f);
                case Dye.Charred: return new DyeSpec(-1f, 0f, 0.6f, 0.5f, 0x41394C, 0.18f);
                case Dye.Pale: return new DyeSpec(-1f, 0f, 0.4f, 1.1f, 0xDCE8FF, 0.42f);
                case Dye.Icy: return new DyeSpec(0.55f, 0.5f, 0.8f, 1.12f, 0xCFEFFF, 0.28f);
                case Dye.Cursed: return new DyeSpec(0.78f, 0.5f, 0.9f, 0.7f, 0x3A1A4A, 0.15f);
                case Dye.Clash: return new DyeSpec(-1f, 0f, 1f, 1.05f, 0xFFFFFF, 0f, true);
                case Dye.Stone: return new DyeSpec(-1f, 0f, 0.3f, 0.95f, 0x8E8B9A, 0.35f);
                case Dye.Sky: return new DyeSpec(0.57f, 0.45f, 0.9f, 1.15f, 0xCDE9FF, 0.2f);
                case Dye.Gilded: return new DyeSpec(0.12f, 0.85f, 1.1f, 1.1f, 0xFFD23F, 0.22f);
                case Dye.Spirit: return new DyeSpec(0.76f, 0.6f, 0.9f, 0.85f, 0xB98CFF, 0.2f);
                case Dye.Fog: return new DyeSpec(-1f, 0f, 0.35f, 1f, 0xC8D0DC, 0.4f);
                case Dye.Blaze: return new DyeSpec(0.04f, 0.9f, 1.3f, 1f, 0xFF6A1A, 0.2f);
                case Dye.Moon: return new DyeSpec(0.64f, 0.55f, 0.7f, 0.65f, 0x1E2A5A, 0.2f);
                case Dye.Ruby: return new DyeSpec(0.98f, 0.85f, 1.2f, 0.85f, 0xC8202E, 0.15f);
                case Dye.Ghost: return new DyeSpec(-1f, 0f, 0.3f, 1.1f, 0x9FE8FF, 0.35f);
                case Dye.Treasure: return new DyeSpec(0.13f, 0.85f, 1.2f, 1.05f, 0xFFD23F, 0.15f);
                case Dye.Rose: return new DyeSpec(0.94f, 0.8f, 1.1f, 1.1f, 0xFF8AB8, 0.2f);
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
                        k.Cone(pivot, at + turn * new Vector3(x, -len * 0.5f, 0), new Vector3(width * 0.26f, len, 0.03f), i % 2 == 0 ? cloth : dark, euler + new Vector3(0, 0, 180));
                    }

                    k.Ball(pivot, at + turn * new Vector3(width * 0.15f, 0.2f, -0.02f), new Vector3(0.07f, 0.06f, 0.02f), Palette.Night, euler);
                    break;
                case CapeStyle.Torn:
                    // Berserker: the hem ripped into a row of sharp triangles of uneven length.
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i / 3f - 0.5f) * width * 0.78f;
                        float len = i % 2 == 0 ? 0.2f : 0.12f;
                        k.Cone(pivot, at + turn * new Vector3(x, -len * 0.5f + 0.01f, 0), new Vector3(width * 0.3f, len, 0.035f), i % 2 == 0 ? cloth : dark, euler + new Vector3(0, 0, 180 + (i - 1.5f) * 5f));
                    }

                    k.Cone(pivot, at + turn * new Vector3(width * 0.12f, 0.08f, -0.012f), new Vector3(width * 0.16f, 0.12f, 0.02f), Palette.Night, euler);
                    break;
                case CapeStyle.Charred:
                    k.Box(pivot, at + turn * new Vector3(0, 0.03f, 0.005f), new Vector3(width * 1.02f, 0.1f, 0.05f), Soot, euler);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (i - 1) * width * 0.32f;
                        k.Ball(pivot, at + turn * new Vector3(x, 0.0f + (i % 2) * 0.03f, 0.01f), new Vector3(0.06f, 0.04f, 0.04f), Ember, euler, 2.4f);
                        k.Cone(pivot, at + turn * new Vector3(x + 0.04f, -0.05f, 0), new Vector3(width * 0.18f, 0.08f, 0.03f), Soot, euler + new Vector3(0, 0, 180));
                    }

                    break;
                case CapeStyle.Trimmed:
                    // Silver Tongue: a silver band and tassels along the hem.
                    k.Box(pivot, at + turn * new Vector3(0, 0.02f, -0.01f), new Vector3(width * 1.03f, 0.07f, 0.045f), Silver, euler, 0.45f);
                    k.Box(pivot, at + turn * new Vector3(0, 0.1f, -0.01f), new Vector3(width * 1.03f, 0.025f, 0.04f), Silver, euler, 0.45f);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i / 3f - 0.5f) * width * 0.86f;
                        k.Cone(pivot, at + turn * new Vector3(x, -0.06f, -0.01f), new Vector3(0.06f, 0.09f, 0.04f), Silver, euler + new Vector3(0, 0, 180), 0.4f);
                    }

                    break;
                case CapeStyle.Coins:
                    // Magpie: coins and odd shiny things sewn all along the hem.
                    for (int i = 0; i < 7; i++)
                    {
                        float x = (i / 6f - 0.5f) * width * 0.92f;
                        var c = i % 3 == 2 ? Silver : Gold;
                        k.Can(pivot, at + turn * new Vector3(x, -0.03f - (i % 2) * 0.04f, -0.02f), new Vector3(0.085f, 0.008f, 0.085f), c, euler + new Vector3(90, 0, 0), 0.6f);
                    }

                    k.Box(pivot, at + turn * new Vector3(0, 0.01f, -0.01f), new Vector3(width * 1.02f, 0.03f, 0.04f), GoldDark, euler, 0.2f);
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

                    k.Box(pivot, at + turn * new Vector3(0, 0.01f, -0.012f), new Vector3(width * 1.02f, 0.045f, 0.04f), deep, euler);
                    break;
                }

                case CapeStyle.Grand:
                    k.Box(pivot, at + turn * new Vector3(0, 0.0f, -0.01f), new Vector3(width * 1.04f, 0.06f, 0.05f), Gold, euler, 0.4f);
                    for (int i = 0; i < 5; i++)
                    {
                        float x = (i / 4f - 0.5f) * width * 0.9f;
                        k.Pill(pivot, at + turn * new Vector3(x, -0.06f, -0.01f), new Vector3(0.03f, 0.05f, 0.03f), Gold, euler, 0.35f);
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
            k.Box(pivot, at + new Vector3(0, 0.15f, -0.07f), new Vector3(0.62f, 0.04f, 0.05f), Gold, new Vector3(-24, 0, 0), 0.4f);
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
            k.Box(cape, new Vector3(0, -0.4f, -0.05f), new Vector3(w * 1.27f, 0.05f, 0.05f), Gold, new Vector3(-8, 0, 0), 0.4f);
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
            ForArms(f, (arm, s) => k.Ring(arm, new Vector3(0, -f.ArmLen * 2f + 0.06f, 0), new Vector3(f.ArmT * 1.45f, 0.4f, f.ArmT * 1.45f), Silver, emission: 0.35f));
            for (int i = 0; i < 4; i++) k.Ball(f.Body, new Vector3(0, 0.22f + i * 0.1f, Front(f) + 0.01f), Vector3.one * 0.04f, Silver, emission: 0.5f);
            k.Ring(f.Body, new Vector3(0, f.NeckY - 0.1f, 0), new Vector3(0.36f, 0.3f, 0.34f), Silver, emission: 0.3f);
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
            var blue = Palette.Hex(0x2F6FE0);
            Sash(f, blue, 34f);
            k.Can(f.Body, new Vector3(-0.08f, 0.38f, Front(f) + 0.03f), new Vector3(0.12f, 0.02f, 0.12f), Gold, new Vector3(90, 0, 0), 0.8f);
            k.Ball(f.Body, new Vector3(-0.08f, 0.38f, Front(f) + 0.045f), new Vector3(0.05f, 0.05f, 0.02f), Palette.Hex(0xE2405A), emission: 0.5f);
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
                    k.Box(arm, new Vector3(f.ArmT * 0.56f * s, -f.ArmLen * (1.3f + i * 0.2f), -0.02f), new Vector3(0.012f, 0.05f, 0.04f), Spectral, new Vector3(0, 0, i % 2 == 0 ? 20 : -20), 1.8f);
                }
            });
            k.Ring(f.Body, new Vector3(0, f.BeltY + 0.06f, 0), new Vector3(f.BeltRx * 2.1f, 0.1f, f.BeltRz * 2.1f), Spectral, emission: 1.2f);
        }

        /// <summary>Butterfingers: bandages wound up both forearms.</summary>
        private static void ForearmWraps(Frame f)
        {
            var k = f.Kit;
            var wrap = Palette.Hex(0xEFE8D8);
            ForArms(f, (arm, s) =>
            {
                for (int i = 0; i < 4; i++) k.Ring(arm, new Vector3(0, -f.ArmLen * (1.25f + i * 0.2f), 0), new Vector3(f.ArmT * 1.35f, 0.5f, f.ArmT * 1.35f), wrap, new Vector3(0, 0, i % 2 == 0 ? 12 : -12));
            });
        }

        /// <summary>Optimist: a sun pinned to the chest.</summary>
        private static void SunPin(Frame f)
        {
            var k = f.Kit;
            var sun = Palette.Hex(0xFFC51F);
            var at = new Vector3(0.12f, 0.5f, Front(f) + 0.02f);
            k.Can(f.Body, at, new Vector3(0.1f, 0.02f, 0.1f), sun, new Vector3(90, 0, 0), 0.9f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                var dir = Quaternion.Euler(0, 0, a) * Vector3.up;
                k.Cone(f.Body, at + dir * 0.075f, new Vector3(0.035f, 0.05f, 0.015f), sun, new Vector3(0, 0, a), 0.9f);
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
            if (f.Rig.leftLeg != null) k.Ring(f.Rig.leftLeg, new Vector3(0, -f.Hip * 0.68f, 0), new Vector3(f.LegT * 1.3f, 0.5f, f.LegT * 1.3f), Palette.Hex(0xEFE8D8));
        }

        /// <summary>Thin-Skinned: quilted, padded sleeves.</summary>
        private static void QuiltedSleeves(Frame f)
        {
            var k = f.Kit;
            var quilt = Palette.Hex(0xEDE2C8);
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
            var bone = Palette.Hex(0xF1E6CF);
            var strap = Palette.Hex(0x4A2F24);
            float ny = f.NeckY - 0.1f;
            k.Ring(f.Body, new Vector3(0, ny, 0), new Vector3(0.44f, 0.35f, 0.42f), strap);
            for (int i = 0; i < 10; i++)
            {
                float a = (i + 0.5f) / 10f * Mathf.PI * 2f;
                var at = new Vector3(Mathf.Sin(a) * 0.235f, ny - 0.06f, Mathf.Cos(a) * 0.225f);
                k.Cone(f.Body, at, new Vector3(0.06f, 0.13f, 0.045f), bone, new Vector3(0, a * Mathf.Rad2Deg, 180 - 14));
            }

            for (int s = -1; s <= 1; s += 2)
            {
                var top = ShoulderTop(f, s, -0.13f);
                for (int j = -1; j <= 1; j += 2)
                {
                    MArc(f, top, Vector3.zero, new Vector2(0.21f, 0.16f), 15f, 165f, 5, new Vector2(0.035f, 0.07f), strap, new Vector3(0, 90 + 34f * j, 0));
                }

                MBall(f, top, new Vector3(0, 0.165f, 0), new Vector3(0.07f, 0.035f, 0.07f), Iron);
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
            k.Ring(f.Body, new Vector3(0, f.NeckY - 0.15f, 0), new Vector3(0.36f, 0.22f, 0.34f), seam, emission: glow);
            k.Ring(f.Body, new Vector3(0, f.BeltY + 0.1f, 0), new Vector3(f.BeltRx * 2.06f, 0.18f, f.BeltRz * 2.06f), seam, emission: glow);
            ForArms(f, (arm, s) =>
            {
                k.Ring(arm, new Vector3(0, -f.ArmLen * 0.4f, 0), new Vector3(f.ArmT * 1.3f, 0.3f, f.ArmT * 1.3f), seam, emission: glow);
                k.Ring(arm, new Vector3(0, -f.ArmLen * 1.05f, 0), new Vector3(f.ArmT * 1.3f, 0.3f, f.ArmT * 1.3f), seam, emission: glow);
            });
            ForLegs(f, (leg, s) => k.Ring(leg, new Vector3(0, -f.Hip * 0.5f, 0), new Vector3(f.LegT * 1.3f, 0.3f, f.LegT * 1.3f), seam, emission: glow));
        }

        /// <summary>Glass Cannon: frost round the shield rim, spikes of ice standing off its edge; frost cuffs when there is no shield.</summary>
        private static void IcyRim(Frame f)
        {
            var k = f.Kit;
            var filter = k.Filter;
            k.Filter = null;
            var ice = Palette.Hex(0xC4E9F3);
            var iceLight = Palette.Hex(0xEAF8FC);
            var shield = f.Spec.HeroClass == HeroClassId.Knight && f.ShieldPivot != null ? f.ShieldPivot.parent : null;
            if (shield != null)
            {
                const float r = 0.68f;
                k.Ring(shield, new Vector3(0, -0.01f, 0), new Vector3(r * 1.14f, 0.75f, r * 1.14f), ice, emission: 0.5f);
                for (int i = 0; i < 5; i++)
                {
                    float a = (20f + i * 72f) * Mathf.Deg2Rad;
                    float len = i % 2 == 0 ? 0.17f : 0.11f;
                    var at = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (r * 0.66f + len * 0.45f);
                    k.Cone(shield, at, new Vector3(0.07f, len, 0.06f), i % 2 == 0 ? iceLight : ice, new Vector3(0, -a * Mathf.Rad2Deg, -90), 0.6f);
                }
            }
            else
            {
                ForArms(f, (arm, s) => k.Ring(arm, new Vector3(0, -f.ArmLen * 2f + 0.08f, 0), new Vector3(f.ArmT * 1.55f, 0.55f, f.ArmT * 1.55f), ice, emission: 0.5f));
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

            k.Ball(f.Body, at + new Vector3(0, 0, 0.01f), new Vector3(0.045f, 0.045f, 0.02f), Wool, emission: 0.4f);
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
                k.Can(f.Body, places[i], new Vector3(0.08f, 0.015f, 0.08f), Gold, new Vector3(90, 0, 0), 0.6f);
                k.Ball(f.Body, places[i] + new Vector3(0, 0, places[i].z > 0 ? 0.012f : -0.012f), new Vector3(0.045f, 0.045f, 0.02f), gem[i], emission: 1f);
            }
        }

        /// <summary>Paranoid: the hood is up when nothing else covers the head; otherwise a heavy cowl round the neck.</summary>
        private static void Cowl(Frame f)
        {
            var k = f.Kit;
            var hood = Palette.Hex(0x3A3346);
            var hoodDark = Palette.Hex(0x262130);
            if (f.Gear == Headgear.None)
            {
                var h = f.Head;
                k.Ball(h, new Vector3(0, 0.17f, -0.05f), new Vector3(0.66f, 0.62f, 0.62f), hood);
                k.Ring(h, new Vector3(0, 0.12f, 0.18f), new Vector3(0.52f, 0.55f, 0.5f), hoodDark, new Vector3(80, 0, 0));
                k.Cone(h, new Vector3(0, 0.36f, -0.3f), new Vector3(0.22f, 0.3f, 0.22f), hood, new Vector3(-120, 0, 0));
                f.HeadTop = Mathf.Max(f.HeadTop, 0.48f);
            }
            else
            {
                k.Ball(f.Body, new Vector3(0, f.NeckY - 0.06f, -0.12f), new Vector3(0.46f, 0.3f, 0.3f), hood);
            }

            k.Ring(f.Body, new Vector3(0, f.NeckY - 0.1f, 0), new Vector3(0.44f, 0.6f, 0.42f), hood);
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
                k.Can(f.Body, new Vector3(0, 0.4f, Front(f) + 0.03f) + dir * t, new Vector3(0.07f, 0.015f, 0.07f), badge[i], new Vector3(90, 0, 0), 0.5f);
                var back = new Vector3(0, 0.4f, -f.TorsoD * 0.5f - 0.06f) + Quaternion.Euler(0, 0, 34f) * Vector3.up * t;
                k.Can(f.Body, back, new Vector3(0.07f, 0.015f, 0.07f), badge[4 - i], new Vector3(90, 0, 0), 0.5f);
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
                if (i % 2 == 0) k.Ball(f.OffArm, at * 1.4f, new Vector3(0.08f, 0.03f, 0.06f), Leaf, new Vector3(0, a * Mathf.Rad2Deg, 30), 0.2f);
            }

            for (int i = 0; i < 3; i++) k.Ball(f.Body, new Vector3(-f.ShoulderX * 0.9f + i * 0.06f, f.ShoulderY + 0.12f, -0.05f + i * 0.03f), new Vector3(0.1f, 0.04f, 0.07f), Leaf, new Vector3(0, i * 50f, 25), 0.2f);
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
                k.Ball(f.Body, at, Vector3.one * 0.035f, Palette.Hex(0xFFF2B0), emission: 2f);
            }
        }
    }
}
