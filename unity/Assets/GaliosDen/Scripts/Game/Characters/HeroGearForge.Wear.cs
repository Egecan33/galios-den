using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The smaller pieces: four helms on the head, five pairs of boots on the
    /// legs, eight charms hanging off the weapon-side hip and the ring on the
    /// weapon hand.
    /// </summary>
    internal static partial class HeroGearForge
    {
        // Bone, iron and gold for a crown; gold, silver and iron for a ring.
        private static readonly Color[] CrownBand = { Palette.Hex(0xA89A6E), Palette.Hex(0x7C8498), Palette.Hex(0xB57E26) };
        private static readonly Color[] CrownPoint = { Palette.Hex(0xF1E9D2), Palette.Hex(0xBFC6D6), Palette.Hex(0xEDAF44) };
        private static readonly Color[] RingBand = { Palette.Hex(0xEDAF44), Palette.Hex(0xD3D8E4), Palette.Hex(0x8A93A6) };

        private static readonly Color Teal = Palette.Hex(0x47D6D6);
        private static readonly Color Glass = Palette.Hex(0xBFE3E8);
        private static readonly Color Leaf = Palette.Hex(0x5DA04A);
        private static readonly Color LeafDark = Palette.Hex(0x3C7436);
        private static readonly Color Ember = Palette.Hex(0xFF8A2E);
        private static readonly Color EmberCore = Palette.Hex(0xFFE08A);
        private static readonly Color BeadBlue = Palette.Hex(0x4A7BD6);
        private static readonly Color Sand = Palette.Hex(0xE2C27A);

        // ---------- Helms ----------

        private static void Helm(GearBuild b)
        {
            var head = b.Fit.Head;
            if (head == null) return;
            switch (b.Look.Key)
            {
                case "helm": Barbute(b, head); break;
                case "hood": Hood(b, head); break;
                case "crown": Crown(b, head); break;
                default: Cap(b, head); break;
            }
        }

        /// <summary>A fringe under the brim, so a head of hair does not look shaved under a helm.</summary>
        private static void Fringe(GearBuild b, Transform head)
        {
            var fit = b.Fit;
            if (fit.Prop || fit.Shaved || fit.ClassHelmet) return;
            b.Keep = true;
            for (int i = -1; i <= 1; i++)
            {
                b.Ball(head, V(0.095f * i, 0.262f - 0.012f * Mathf.Abs(i), 0.205f), V(0.12f, 0.075f, 0.07f), fit.Hair, new Vector3(0, 0, -16f * i));
            }

            b.Keep = false;
        }

        // A soft leather cap with a turned-up band, ear flaps and a button on top.
        private static void Cap(GearBuild b, Transform head)
        {
            int t = b.Look.Tone;
            Fringe(b, head);
            b.Ball(head, V(0, 0.275f, -0.04f), V(0.585f, 0.47f, 0.61f), Hide[t]);
            b.Ring(head, V(0, 0.268f, -0.03f), V(0.6f, 0.78f, 0.625f), HideLight[t], new Vector3(-8, 0, 0));
            b.Ball(head, V(0, 0.08f, -0.17f), V(0.5f, 0.28f, 0.32f), HideDark[t]);
            for (int s = -1; s <= 1; s += 2)
            {
                if (b.Look.Broken && s < 0) continue;
                b.Box(head, V(0.25f * s, 0.09f, 0.0f), V(0.05f, 0.25f, 0.17f), Hide[t], new Vector3(0, 0, 7f * s));
                b.Ball(head, V(0.262f * s, -0.04f, 0.0f), V(0.05f), b.Trim, default, TrimGlow(b));
            }

            // Four seams from the button down to the band.
            for (int i = 0; i < 2; i++)
            {
                b.Arc(head, V(0, 0.275f, -0.04f), new Vector2(0.297f, 0.24f), 12f, 168f, 8, new Vector2(0.02f, 0.03f), HideDark[t], new Vector3(0, 45f + i * 90f, 0));
            }

            b.Ball(head, V(0, 0.505f, -0.04f), V(0.085f, 0.06f, 0.085f), b.Trim, default, TrimGlow(b));
            b.Crack(head, V(0.1f, 0.47f, -0.04f), 0.2f, new Vector3(90, 0, 0));
            b.Glint(head, V(0, 0.5f, -0.04f), 0.05f);
            b.Middle(head, V(0, 0.28f, -0.04f));
        }

        // A steel helmet: cheek plates, a bar down the nose, a flared neck guard and a comb over the top in the rarity's colour.
        private static void Barbute(GearBuild b, Transform head)
        {
            int t = b.Look.Tone;
            Fringe(b, head);
            b.Ball(head, V(0, 0.28f, -0.05f), V(0.6f, 0.54f, 0.63f), Metal[t], default, 0.05f);
            b.Ring(head, V(0, 0.255f, -0.03f), V(0.62f, 0.85f, 0.64f), MetalDark[t], new Vector3(-8, 0, 0));
            b.Ball(head, V(0, 0.05f, -0.19f), V(0.56f, 0.3f, 0.36f), Metal[t]);
            b.Ball(head, V(0, -0.05f, -0.24f), V(0.6f, 0.1f, 0.36f), MetalDark[t]);
            b.Box(head, V(0, 0.2f, 0.268f), V(0.05f, 0.22f, 0.045f), MetalLight[t]);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(head, V(0.242f * s, 0.06f, 0.07f), V(0.06f, 0.27f, 0.22f), Metal[t], new Vector3(0, 0, 8f * s));
                b.Ball(head, V(0.275f * s, 0.19f, 0.01f), V(0.07f), Fitting[t]);
            }

            // The comb runs from above the brow over the top to the nape.
            float from = b.Look.Broken ? 95f : 22f;
            b.Arc(head, V(0, 0.28f, -0.05f), new Vector2(0.335f, 0.3f), from, 172f, 9, new Vector2(0.085f, 0.055f), b.Trim, new Vector3(0, -90, 0), TrimGlow(b));
            b.Crack(head, V(-0.12f, 0.5f, 0.02f), 0.22f, new Vector3(90, 0, 0));
            b.Glint(head, V(0, 0.57f, -0.05f), 0.06f);
            b.Glint(head, V(0, 0.36f, -0.36f), 0.05f);
            b.Middle(head, V(0, 0.28f, -0.05f));
        }

        // A cloth hood drawn up over the head, its point falling back, a cowl on the shoulders, piping over the brow and round the cowl.
        private static void Hood(GearBuild b, Transform head)
        {
            int t = b.Look.Tone;
            b.Ball(head, V(0, 0.27f, -0.08f), V(0.63f, 0.54f, 0.65f), Cloth[t]);
            b.Ball(head, V(0, 0.07f, -0.14f), V(0.6f, 0.34f, 0.44f), Cloth[t]);
            b.Ball(head, V(0, -0.1f, -0.05f), V(0.7f, 0.2f, 0.58f), ClothDark[t]);
            Hoop(b, head, V(0, -0.12f, -0.05f), 0.36f, 0.3f, b.Trim, TrimGlow(b), 0.2f);
            // The point stands up and back off the crown, and its tail hangs down behind.
            b.Cone(head, V(0, 0.46f, -0.27f), V(0.36f, 0.5f, 0.36f), Cloth[t], new Vector3(-66, 0, 0));
            b.Cone(head, V(0, 0.44f, -0.52f), V(0.13f, 0.26f, 0.13f), ClothDark[t], new Vector3(172, 0, 0));
            if (!b.Look.Broken) b.Ball(head, V(0, 0.3f, -0.535f), V(0.085f), b.Trim, default, TrimGlow(b));
            b.Arc(head, V(0, 0.12f, 0.13f), new Vector2(0.2f, 0.138f), 52f, 128f, 5, new Vector2(0.035f, 0.04f), b.Trim, new Vector3(58.7f, 0, 0), TrimGlow(b));
            b.Crack(head, V(0.12f, 0.49f, -0.05f), 0.2f, new Vector3(90, 0, 0));
            b.Glint(head, V(0, 0.3f, -0.535f), 0.05f);
            b.Glint(head, V(0.3f, -0.1f, -0.05f), 0.05f);
            b.Middle(head, V(0, 0.27f, -0.08f));
        }

        // A circlet with eight points, the front ones taller, and stones in the rarity's colour. On the knight it rides the helmet.
        private static void Crown(GearBuild b, Transform head)
        {
            var fit = b.Fit;
            int t = b.Look.Tone;
            float y = fit.ClassHelmet ? 0.41f : 0.305f;
            float rx = fit.ClassHelmet ? 0.262f : 0.272f;
            float rz = fit.ClassHelmet ? 0.268f : 0.262f;
            var centre = V(0, y, -0.05f);
            Hoop(b, head, centre, rx, rz, CrownBand[t], 0.1f, 0.38f);
            const int points = 8;
            for (int i = 0; i < points; i++)
            {
                float degrees = i * 360f / points;
                float a = degrees * Mathf.Deg2Rad;
                // One point has snapped off a broken crown.
                if (b.Look.Broken && i == 3) continue;
                float tall = i == 0 ? 0.2f : i == 1 || i == points - 1 ? 0.16f : 0.13f;
                var at = centre + V(Mathf.Sin(a) * rx * 0.93f, 0.03f + tall * 0.5f, Mathf.Cos(a) * rz * 0.93f);
                b.Cone(head, at, V(0.085f, tall, 0.05f), CrownPoint[t], new Vector3(0, degrees, 0), 0.15f);
                if (i % 2 == 0) b.Shape(head, ShapeMeshes.Gem, centre + V(Mathf.Sin(a) * (rx + 0.012f), 0.0f, Mathf.Cos(a) * (rz + 0.012f)), V(0.075f), b.Trim,
                    new Vector3(90, degrees, 0), 0.35f + TrimGlow(b));
            }

            b.Crack(head, centre + V(-rx * 0.6f, 0.0f, rz * 0.78f), 0.14f, new Vector3(0, -38, 0));
            b.Glint(head, centre + V(0, 0.16f, rz), 0.05f);
            b.Glint(head, centre + V(0, 0.1f, -rz), 0.05f);
            b.Middle(head, centre + V(0, 0.06f, 0));
        }

        // ---------- Boots ----------

        private static void Boots(GearBuild b)
        {
            var fit = b.Fit;
            bool any = false;
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = side < 0 ? fit.LeftLeg : fit.RightLeg;
                if (leg == null) continue;
                switch (b.Look.Key)
                {
                    case "sandals": Sandal(b, leg, side); break;
                    case "slippers": Slipper(b, leg, side); break;
                    case "greaves": Greave(b, leg, side); break;
                    case "wraps": Wrap(b, leg, side); break;
                    default: Boot(b, leg, side); break;
                }

                b.Mount(Vector3.zero);
                if (!any) b.Middle(leg, V(0, 0.12f - fit.Hip, 0.04f));
                any = true;
            }
        }

        /// <summary>Puts the pen on the foot: level, or pointed down on tiptoe and adrift. +Z is the toe, +Y the instep.</summary>
        private static void OnFoot(GearBuild b)
        {
            var fit = b.Fit;
            if (fit.FootPitch > 0f) b.Mount(V(0, 0.1f - fit.Hip, 0.06f), new Vector3(fit.FootPitch, 0, 0));
            else b.Mount(V(0, 0.075f - fit.Hip, 0.05f));
        }

        /// <summary>Puts the pen on the shin: the floor under the leg is the origin.</summary>
        private static void OnShin(GearBuild b) => b.Mount(V(0, -b.Fit.Hip, 0));

        private static void Worn(GearBuild b, Transform leg, float w)
        {
            if (!b.Look.Broken) return;
            // The toe has split open.
            b.Ball(leg, V(0, 0.02f, w * 0.72f), V(w * 0.62f, 0.07f, w * 0.5f), Palette.Night);
            b.Crack(leg, V(0, 0.085f, w * 0.1f), w * 1.2f, new Vector3(90, 0, 0));
        }

        // Tall leather boots: a folded cuff, a strap and a buckle on the outside.
        private static void Boot(GearBuild b, Transform leg, int side)
        {
            int t = b.Look.Tone;
            float w = b.Fit.LegT;
            OnFoot(b);
            b.Ball(leg, V(0, 0, 0), V(w * 1.36f, 0.17f, w * 1.92f), Hide[t]);
            b.Ball(leg, V(0, -0.01f, w * 0.52f), V(w * 1.22f, 0.13f, w * 0.9f), HideDark[t]);
            b.Box(leg, V(0, -0.058f, -0.01f), V(w * 1.32f, 0.045f, w * 1.88f), Cord);
            b.Box(leg, V(0, -0.05f, -w * 0.72f), V(w * 1.1f, 0.07f, w * 0.42f), Cord);
            Worn(b, leg, w);
            b.Glint(leg, V(0, 0.06f, w * 0.5f), 0.04f);

            OnShin(b);
            b.Can(leg, V(0, 0.21f, 0), V(w * 1.3f, 0.14f, w * 1.3f), Hide[t]);
            b.Can(leg, V(0, 0.36f, 0), V(w * 1.6f, 0.05f, w * 1.6f), HideLight[t]);
            b.Can(leg, V(0, 0.325f, 0), V(w * 1.52f, 0.02f, w * 1.52f), HideDark[t]);
            b.Can(leg, V(0, 0.19f, 0), V(w * 1.37f, 0.024f, w * 1.37f), b.Trim, default, TrimGlow(b));
            b.Box(leg, V(w * 0.69f * side, 0.19f, 0.01f), V(0.03f, 0.07f, 0.075f), Fitting[t], default, 0.15f);
        }

        // An open sandal: a thick sole, two straps over a bare foot and laces round the ankle.
        private static void Sandal(GearBuild b, Transform leg, int side)
        {
            int t = b.Look.Tone;
            var fit = b.Fit;
            float w = fit.LegT;
            OnFoot(b);
            b.Keep = true;
            b.Ball(leg, V(0, 0.005f, 0), V(w * 1.14f, 0.13f, w * 1.72f), fit.Skin);
            b.Keep = false;
            b.Box(leg, V(0, -0.062f, -0.005f), V(w * 1.36f, 0.05f, w * 1.96f), HideDark[t]);
            b.Box(leg, V(0, -0.035f, -0.005f), V(w * 1.4f, 0.014f, w * 2f), Hide[t]);
            b.Box(leg, V(0, 0.045f, w * 0.44f), V(w * 1.26f, 0.05f, 0.055f), Hide[t], new Vector3(18, 0, 0));
            b.Box(leg, V(0, 0.06f, w * 0.02f), V(w * 1.26f, 0.05f, 0.055f), Hide[t]);
            b.Ball(leg, V(0, 0.075f, w * 0.44f), V(0.055f), b.Trim, default, TrimGlow(b));
            Worn(b, leg, w);
            b.Glint(leg, V(0, 0.08f, w * 0.44f), 0.03f);

            OnShin(b);
            b.Keep = true;
            b.Can(leg, V(0, 0.22f, 0), V(w * 1.07f, 0.11f, w * 1.07f), fit.Skin);
            b.Keep = false;
            for (int i = 0; i < 3; i++)
            {
                b.Ring(leg, V(0, 0.15f + i * 0.07f, 0), V(w * 1.07f / 0.62f * 0.52f, 0.13f, w * 1.07f / 0.62f * 0.52f), Hide[t], new Vector3(i % 2 == 0 ? 14 : -14, 0, 0));
            }

            b.Box(leg, V(w * 0.58f * side, 0.33f, -0.01f), V(0.025f, 0.08f, 0.04f), b.Trim, new Vector3(0, 0, -14f * side), TrimGlow(b));
        }

        // Soft cloth shoes with a pointed toe that curls up to a bead.
        private static void Slipper(GearBuild b, Transform leg, int side)
        {
            int t = b.Look.Tone;
            float w = b.Fit.LegT;
            OnFoot(b);
            b.Ball(leg, V(0, 0, -0.01f), V(w * 1.32f, 0.16f, w * 1.8f), Cloth[t]);
            b.Box(leg, V(0, -0.062f, -0.01f), V(w * 1.22f, 0.03f, w * 1.7f), ClothDark[t]);
            b.Cone(leg, V(0, 0.0f, w * 1.02f), V(w * 0.86f, w * 1.1f, 0.11f), Cloth[t], new Vector3(64, 0, 0));
            b.Cone(leg, V(0, 0.085f, w * 1.42f), V(w * 0.5f, w * 0.7f, 0.075f), ClothLight[t], new Vector3(8, 0, 0));
            if (!b.Look.Broken) b.Ball(leg, V(0, 0.18f, w * 1.44f), V(0.07f), b.Trim, default, 0.3f + TrimGlow(b));
            b.Ball(leg, V(0, 0.055f, w * 0.2f), V(w * 0.8f, 0.06f, w * 0.7f), ClothLight[t]);
            Worn(b, leg, w);
            b.Glint(leg, V(0, 0.18f, w * 1.44f), 0.03f);

            OnShin(b);
            Hoop(b, leg, V(0, 0.15f, 0), w * 0.66f, w * 0.66f, ClothLight[t], 0f, 0.34f);
            Hoop(b, leg, V(0, 0.19f, 0), w * 0.67f, w * 0.67f, b.Trim, TrimGlow(b), 0.14f);
        }

        // Plate to the knee: a jointed shoe, a ridged shin and a knee cop.
        private static void Greave(GearBuild b, Transform leg, int side)
        {
            int t = b.Look.Tone;
            var fit = b.Fit;
            float w = fit.LegT;
            float knee = Mathf.Max(0.34f, fit.Hip * 0.52f);
            OnFoot(b);
            b.Ball(leg, V(0, 0.005f, 0), V(w * 1.4f, 0.19f, w * 1.98f), Metal[t], default, 0.05f);
            b.Box(leg, V(0, -0.06f, -0.01f), V(w * 1.34f, 0.045f, w * 1.9f), MetalDark[t]);
            for (int i = 0; i < 2; i++)
            {
                b.Box(leg, V(0, 0.055f - i * 0.012f, w * (0.2f + i * 0.36f)), V(w * 1.3f - i * 0.03f, 0.06f, 0.035f), MetalDark[t], new Vector3(20 + i * 14, 0, 0));
            }

            b.Cone(leg, V(0, -0.005f, w * 1.0f), V(w * 0.8f, w * 0.6f, 0.1f), MetalLight[t], new Vector3(90, 0, 0));
            Worn(b, leg, w);
            b.Glint(leg, V(0, 0.07f, w * 0.5f), 0.04f);

            OnShin(b);
            b.Can(leg, V(0, 0.08f + (knee - 0.08f) * 0.5f, 0), V(w * 1.34f, (knee - 0.08f) * 0.5f, w * 1.34f), Metal[t], default, 0.05f);
            b.Box(leg, V(0, 0.08f + (knee - 0.08f) * 0.5f, w * 0.66f), V(0.045f, knee - 0.1f, 0.05f), MetalLight[t]);
            b.Can(leg, V(0, 0.115f, 0), V(w * 1.42f, 0.025f, w * 1.42f), b.Trim, default, TrimGlow(b));
            b.Ball(leg, V(0, knee + 0.02f, w * 0.18f), V(w * 1.58f, 0.2f, w * 1.5f), MetalDark[t]);
            b.Ball(leg, V(0, knee + 0.03f, w * 0.52f), V(w * 0.8f, 0.12f, w * 0.7f), MetalLight[t], default, 0.1f);
            b.Can(leg, V(0, knee - 0.05f, 0), V(w * 1.44f, 0.02f, w * 1.44f), b.Trim, default, TrimGlow(b));
            b.Glint(leg, V(0, knee + 0.04f, w * 0.6f), 0.04f);
        }

        // Linen wound round the foot and up the shin, the toes left bare, a knot on the outside.
        private static void Wrap(GearBuild b, Transform leg, int side)
        {
            var fit = b.Fit;
            float w = fit.LegT;
            OnFoot(b);
            b.Ball(leg, V(0, 0, -0.03f), V(w * 1.26f, 0.15f, w * 1.6f), Linen);
            b.Keep = true;
            b.Ball(leg, V(0, -0.015f, w * 0.66f), V(w * 1.08f, 0.09f, w * 0.62f), fit.Skin);
            b.Keep = false;
            for (int i = 0; i < 2; i++)
            {
                b.Box(leg, V(0, 0.05f - i * 0.02f, w * (0.0f + i * 0.34f)), V(w * 1.3f, 0.06f, 0.05f), LinenDark, new Vector3(16 + i * 10, i == 0 ? 12 : -12, 0));
            }

            b.Box(leg, V(0, -0.066f, -0.02f), V(w * 1.2f, 0.025f, w * 1.5f), LinenDark);
            Worn(b, leg, w);
            b.Glint(leg, V(0, 0.07f, w * 0.2f), 0.04f);

            OnShin(b);
            b.Can(leg, V(0, 0.26f, 0), V(w * 1.16f, 0.17f, w * 1.16f), Linen);
            for (int i = 0; i < 4; i++)
            {
                b.Ring(leg, V(0, 0.14f + i * 0.08f, 0), V(w * 1.16f / 0.62f * 0.515f, 0.16f, w * 1.16f / 0.62f * 0.515f), LinenDark, new Vector3(i % 2 == 0 ? 15 : -15, 0, 0));
            }

            b.Ball(leg, V(w * 0.62f * side, 0.41f, 0), V(0.065f), b.Trim, default, TrimGlow(b));
            b.Box(leg, V(w * 0.7f * side, 0.34f, -0.01f), V(0.022f, 0.13f, 0.05f), b.Trim, new Vector3(0, 0, -12f * side), TrimGlow(b));
        }

        // ---------- Charms ----------

        private static void Charm(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            if (body == null) return;
            if (fit.Prop)
            {
                b.Mount(Vector3.zero);
            }
            else
            {
                // Off the weapon-side hip toward the back, where the fight camera sees past the arm; further back when a gene's prop hangs there.
                float degrees = fit.HipTaken ? 136f : 110f;
                b.Mount(OnHips(fit, degrees, fit.BeltY - 0.04f, 0.085f), new Vector3(0, degrees, 0), 1.55f);
            }

            // A loop on the belt in the rarity's colour and a cord down to the charm.
            b.Ring(body, V(0, 0, 0), V(0.07f, 0.24f, 0.07f), b.Trim, new Vector3(90, 0, 0), TrimGlow(b));
            b.Box(body, V(0, -0.06f, 0), V(0.016f, 0.09f, 0.016f), Cord);
            b.Ball(body, V(0, -0.085f, 0), V(0.04f), b.Trim, default, TrimGlow(b));
            switch (b.Look.Key)
            {
                case "coin": Coin(b, body); break;
                case "vial": Vial(b, body); break;
                case "herb": Herb(b, body); break;
                case "flame": Flame(b, body); break;
                case "bead": Beads(b, body); break;
                case "hourglass": Hourglass(b, body); break;
                case "metronome": Metronome(b, body); break;
                default: Tooth(b, body); break;
            }

            b.Crack(body, V(0, -0.2f, 0.07f), 0.13f);
            b.Glint(body, V(0, -0.2f, 0.04f), 0.07f);
            b.Middle(body, V(0, -0.18f, 0));
        }

        // A long curved fang in a gold cap.
        private static void Tooth(GearBuild b, Transform p)
        {
            b.Can(p, V(0, -0.115f, 0), V(0.1f, 0.024f, 0.085f), Gold, default, 0.2f);
            b.Cone(p, V(0, -0.2f, 0), V(0.095f, 0.15f, 0.08f), Ivory, new Vector3(180, 0, 0));
            b.Cone(p, V(0.018f, -0.29f, 0), V(0.06f, 0.11f, 0.055f), Ivory, new Vector3(180, 0, 20));
            b.Ball(p, V(-0.02f, -0.17f, 0.03f), V(0.03f, 0.06f, 0.02f), Color.white);
        }

        // A big coin on its edge, a square hole through it.
        private static void Coin(GearBuild b, Transform p)
        {
            b.Can(p, V(0, -0.2f, 0), V(0.21f, 0.016f, 0.21f), Gold, new Vector3(90, 0, 0), 0.25f);
            b.Can(p, V(0, -0.2f, 0), V(0.15f, 0.022f, 0.15f), GoldDark, new Vector3(90, 0, 0));
            b.Box(p, V(0, -0.2f, 0), V(0.05f, 0.05f, 0.05f), Palette.Night);
        }

        // A stoppered glass vial, the draught in it glowing.
        private static void Vial(GearBuild b, Transform p)
        {
            b.Can(p, V(0, -0.115f, 0), V(0.05f, 0.018f, 0.05f), Wood);
            b.Can(p, V(0, -0.145f, 0), V(0.045f, 0.02f, 0.045f), Glass);
            b.Pill(p, V(0, -0.235f, 0), V(0.11f, 0.08f, 0.11f), Teal, default, 1.1f);
            b.Ball(p, V(-0.025f, -0.21f, 0.04f), V(0.025f, 0.05f, 0.02f), Color.white, default, 0.6f);
            b.Can(p, V(0, -0.165f, 0), V(0.075f, 0.01f, 0.075f), Gold, default, 0.2f);
        }

        // A linen sachet tied shut, sprigs of thyme standing out of it.
        private static void Herb(GearBuild b, Transform p)
        {
            b.Ball(p, V(0, -0.245f, 0), V(0.16f, 0.15f, 0.13f), Linen);
            b.Can(p, V(0, -0.17f, 0), V(0.075f, 0.014f, 0.075f), Cord);
            for (int i = -1; i <= 1; i++)
            {
                b.Cone(p, V(0.045f * i, -0.12f + 0.012f * Mathf.Abs(i), 0.01f), V(0.055f, 0.11f, 0.03f), i == 0 ? Leaf : LeafDark, new Vector3(0, 0, -26f * i), 0.12f);
            }

            b.Box(p, V(0, -0.25f, 0.066f), V(0.05f, 0.05f, 0.01f), LeafDark);
        }

        // A little iron cage with a live ember in it.
        private static void Flame(GearBuild b, Transform p)
        {
            b.Can(p, V(0, -0.125f, 0), V(0.12f, 0.014f, 0.12f), MetalDark[1]);
            b.Can(p, V(0, -0.3f, 0), V(0.13f, 0.016f, 0.13f), MetalDark[1]);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                b.Box(p, V(Mathf.Sin(a) * 0.055f, -0.21f, Mathf.Cos(a) * 0.055f), V(0.016f, 0.17f, 0.016f), MetalDark[1]);
            }

            b.Cone(p, V(0, -0.2f, 0), V(0.085f, 0.15f, 0.085f), Ember, default, 1.8f);
            b.Ball(p, V(0, -0.25f, 0), V(0.07f), EmberCore, default, 2.2f);
        }

        // Three glass beads on a wick with a tuft below.
        private static void Beads(GearBuild b, Transform p)
        {
            b.Ball(p, V(0, -0.135f, 0), V(0.09f), BeadBlue, default, 0.35f);
            b.Ball(p, V(0, -0.21f, 0), V(0.075f), Ivory);
            b.Ball(p, V(0, -0.285f, 0), V(0.09f), BeadBlue, default, 0.35f);
            b.Cone(p, V(0, -0.37f, 0), V(0.06f, 0.1f, 0.06f), Linen, new Vector3(180, 0, 0));
        }

        // Two glass bulbs point to point between wooden ends, sand in the lower one.
        private static void Hourglass(GearBuild b, Transform p)
        {
            b.Can(p, V(0, -0.12f, 0), V(0.15f, 0.014f, 0.15f), Wood);
            b.Can(p, V(0, -0.33f, 0), V(0.15f, 0.014f, 0.15f), Wood);
            b.Cone(p, V(0, -0.175f, 0), V(0.12f, 0.1f, 0.12f), Glass, new Vector3(180, 0, 0), 0.15f);
            b.Cone(p, V(0, -0.275f, 0), V(0.12f, 0.1f, 0.12f), Sand, default, 0.3f);
            for (int s = -1; s <= 1; s += 2) b.Box(p, V(0.065f * s, -0.225f, 0), V(0.014f, 0.2f, 0.014f), WoodDark);
        }

        // A wooden pyramid with its arm stopped mid-swing.
        private static void Metronome(GearBuild b, Transform p)
        {
            b.Box(p, V(0, -0.335f, 0), V(0.18f, 0.03f, 0.13f), WoodDark);
            b.Cone(p, V(0, -0.215f, 0), V(0.17f, 0.22f, 0.12f), Wood);
            b.Box(p, V(0, -0.24f, 0.045f), V(0.05f, 0.13f, 0.02f), Ivory);
            b.Box(p, V(0.028f, -0.2f, 0.062f), V(0.014f, 0.23f, 0.014f), Metal[0], new Vector3(0, 0, -17));
            b.Box(p, V(0.045f, -0.145f, 0.066f), V(0.04f, 0.035f, 0.02f), Gold, new Vector3(0, 0, -17), 0.25f);
        }

        // ---------- Ring ----------

        // A band round the fist of the weapon hand with a stone on the outside, where a swing shows it.
        private static void Ring(GearBuild b)
        {
            var fit = b.Fit;
            var hand = fit.WeaponHand;
            if (hand == null) return;
            int t = b.Look.Tone;
            float s = fit.Hand;
            b.Ring(hand, V(0, 0, 0.012f), V(s * 0.9f, 0.26f, s * 0.9f), RingBand[t], new Vector3(90, 0, 0), 0.2f);
            var stone = V(s * 0.57f, 0, 0.012f);
            b.Can(hand, V(s * 0.53f, 0, 0.012f), V(0.07f, 0.012f, 0.07f), RingBand[t], new Vector3(0, 0, 90), 0.2f);
            if (b.Look.Broken) b.Ball(hand, stone, V(0.05f), Palette.Night);
            else b.Shape(hand, ShapeMeshes.Gem, stone, V(0.1f), b.Trim, new Vector3(0, 0, -90), 0.35f + TrimGlow(b));
            b.Glint(hand, stone, 0.03f);
            b.Middle(hand, stone);
        }
    }
}
