using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Shadow Court's four: black lacquer, blood red and moonlight silver.</summary>
    public sealed partial class EnemyModels
    {
        private static readonly Color CourtBlack = Palette.Hex(0x1C1626);
        private static readonly Color CourtBlackSoft = Palette.Hex(0x3A3048);
        private static readonly Color CourtRed = Palette.Hex(0xB41C38);
        private static readonly Color CourtRedDark = Palette.Hex(0x6E1024);
        private static readonly Color Moon = Palette.Hex(0xD0D4E2);
        private static readonly Color Silver = Palette.Hex(0xA9AFC4);
        private static readonly Color CourtGold = Palette.Hex(0xD9A93A);
        private static readonly Color RedEye = Palette.Hex(0xFF2440);

        // ---------- Masked Courtier: a slim noble with a porcelain mask and a fan ----------

        private static Mesh FrockMesh => ShapeMeshes.Lathe("GD_Frock", new[]
        {
            new Vector2(0.4f, 0f), new Vector2(0.32f, 0.2f), new Vector2(0.22f, 0.44f), new Vector2(0.2f, 0.6f),
            new Vector2(0.24f, 0.78f), new Vector2(0.27f, 0.9f), new Vector2(0.2f, 0.98f), new Vector2(0.07f, 1.02f), new Vector2(0f, 1.02f),
        }, 14, false);

        private static Mesh FanMesh
        {
            get
            {
                var points = new List<Vector2> { Vector2.zero };
                ShapeMeshes.Arc(points, Vector2.zero, new Vector2(0.34f, 0.34f), 10f, 170f, 10);
                return ShapeMeshes.Slab("GD_Fan", points.ToArray());
            }
        }

        private CharacterRig MaskedCourtier(Transform parent)
        {
            var f = Begin(parent, "MaskedCourtier");
            var k = f.Kit;
            var rig = f.Rig;
            var porcelain = Palette.Hex(0xE9DFD6);
            var wig = Palette.Hex(0xD6CEDC);
            var wigShade = Palette.Hex(0xA79CB6);
            var glove = Palette.Hex(0xEDEAF0);

            Legs(f, 0.62f, 0.1f, 0.12f, Palette.Hex(0xD9D5E2), Palette.Hex(0x141016), CourtRed);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.62f, 0));
            rig.body = body;
            k.Custom(body, FrockMesh, new Vector3(0, -0.4f, 0), new Vector3(1f, 1f, 0.78f), CourtBlack);
            // The coat hangs open over a red waistcoat; the lining shows at the front.
            k.Box(body, new Vector3(0, -0.2f, -0.205f), new Vector3(0.2f, 0.4f, 0.04f), CourtRed, new Vector3(8, 0, 0));
            k.Box(body, new Vector3(0, 0.22f, -0.17f), new Vector3(0.2f, 0.42f, 0.04f), CourtRedDark);
            for (int i = 0; i < 4; i++) k.Ball(body, new Vector3(0, 0.36f - i * 0.1f, -0.195f), Vector3.one * 0.042f, CourtGold);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(body, new Vector3(0.12f * s, 0.24f, -0.19f), new Vector3(0.09f, 0.46f, 0.035f), CourtBlackSoft, new Vector3(0, 12 * s, -8 * s));
                Strip(k, body, new Vector3(0.082f * s, 0.46f, -0.2f), new Vector3(0.115f * s, 0.02f, -0.215f), Vector3.back, 0.016f, 0.03f, CourtGold);
                // The coat's front edges below the waist, turned back to the red lining, piped in gold.
                Strip(k, body, new Vector3(0.115f * s, -0.02f, -0.2f), new Vector3(0.2f * s, -0.385f, -0.27f), Vector3.back, 0.075f, 0.03f, CourtRed);
                Strip(k, body, new Vector3(0.155f * s, -0.02f, -0.195f), new Vector3(0.245f * s, -0.385f, -0.262f), Vector3.back, 0.018f, 0.04f, CourtGold);
                k.Box(body, new Vector3(0.15f * s, 0.0f, -0.2f), new Vector3(0.1f, 0.05f, 0.03f), CourtGold);
                k.Ball(body, new Vector3(0.21f * s, 0.48f, 0), new Vector3(0.2f, 0.14f, 0.22f), CourtBlack);
                k.Box(body, new Vector3(0.22f * s, 0.54f, -0.02f), new Vector3(0.18f, 0.035f, 0.16f), CourtGold);
                for (int i = -2; i <= 2; i++) k.Pill(body, new Vector3(0.295f * s, 0.505f, -0.02f + i * 0.034f), new Vector3(0.026f, 0.035f, 0.026f), CourtGold, new Vector3(0, 0, 12f * s));
            }

            // A lace jabot spilling down the chest.
            for (int i = 0; i < 3; i++)
            {
                k.Cone(body, new Vector3(0, 0.5f - i * 0.075f, -0.205f - i * 0.006f), new Vector3(0.19f - i * 0.03f, 0.11f, 0.08f), i == 1 ? wigShade : Moon, new Vector3(180, 0, 0));
            }

            k.Can(body, new Vector3(0, 0.57f, 0), new Vector3(0.18f, 0.04f, 0.18f), Moon);
            k.Custom(body, ShapeMeshes.Gem, new Vector3(0, 0.545f, -0.232f), new Vector3(0.07f, 0.07f, 0.05f), CourtRed, new Vector3(-90, 0, 0), 0.4f);
            var tails = Hang(f, body, "CoatTails", new Vector3(0, -0.1f, 0.2f), 9f, 1f, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(tails, new Vector3(0.09f * s, -0.24f, 0.03f), new Vector3(0.15f, 0.5f, 0.03f), CourtBlack, new Vector3(14, 0, 6 * s));
                k.Box(tails, new Vector3(0.09f * s, -0.24f, 0.012f), new Vector3(0.13f, 0.48f, 0.01f), CourtRed, new Vector3(14, 0, 6 * s));
            }

            // A tall powdered wig and a porcelain mask: red eyes, a gold tear.
            var head = Part(f, body, "Head", new Vector3(0, 0.74f, -0.02f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.0f, 0), new Vector3(0.3f, 0.34f, 0.3f), Palette.Hex(0xE0D8D2));
            k.Ball(head, new Vector3(0, 0.22f, 0.04f), new Vector3(0.42f, 0.4f, 0.4f), wig);
            k.Ball(head, new Vector3(0, 0.39f, 0.05f), new Vector3(0.33f, 0.28f, 0.32f), wig);
            k.Ball(head, new Vector3(0.02f, 0.535f, 0.05f), new Vector3(0.2f, 0.17f, 0.2f), wig);
            // Rolled curls stacked up the front, and a black ribbon with a red stone.
            k.Ring(head, new Vector3(0, 0.3f, 0.045f), new Vector3(0.345f, 0.26f, 0.335f), wigShade, new Vector3(-6, 0, 0));
            k.Ring(head, new Vector3(0.01f, 0.475f, 0.05f), new Vector3(0.23f, 0.22f, 0.23f), CourtBlack, new Vector3(-4, 0, 5));
            k.Custom(head, ShapeMeshes.Gem, new Vector3(0.01f, 0.477f, -0.09f), new Vector3(0.075f, 0.075f, 0.05f), CourtRed, new Vector3(-90, 0, 0), 0.4f);
            for (int i = -1; i <= 1; i++) k.Pill(head, new Vector3(0.105f * i, 0.205f, -0.135f + 0.022f * Mathf.Abs(i)), new Vector3(0.09f, 0.058f, 0.1f), i == 0 ? wig : wigShade, new Vector3(0, 0, 90));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Pill(head, new Vector3(0.2f * s, 0.06f, 0.03f), new Vector3(0.12f, 0.08f, 0.14f), wigShade, new Vector3(0, 0, 90));
                k.Pill(head, new Vector3(0.21f * s, -0.06f, 0.04f), new Vector3(0.11f, 0.075f, 0.13f), wig, new Vector3(0, 0, 90));
            }

            k.Pill(head, new Vector3(0, 0.02f, 0.22f), new Vector3(0.1f, 0.12f, 0.1f), wig, new Vector3(30, 0, 0));
            k.Box(head, new Vector3(0, 0.1f, 0.2f), new Vector3(0.18f, 0.08f, 0.03f), CourtBlack, new Vector3(-20, 0, 0));
            k.Ball(head, new Vector3(0, 0.02f, -0.12f), new Vector3(0.27f, 0.32f, 0.14f), porcelain);
            k.Box(head, new Vector3(0, -0.09f, -0.185f), new Vector3(0.07f, 0.03f, 0.025f), CourtRed);
            k.Cone(head, new Vector3(0, -0.02f, -0.2f), new Vector3(0.04f, 0.08f, 0.05f), porcelain, new Vector3(-20, 0, 0));
            k.Cone(head, new Vector3(-0.07f, -0.02f, -0.18f), new Vector3(0.025f, 0.05f, 0.015f), CourtGold, new Vector3(180, 0, 0), 0.2f);
            k.Ball(head, new Vector3(0.07f, -0.07f, -0.175f), Vector3.one * 0.018f, CourtBlack);
            for (int s = -1; s <= 1; s += 2) k.Box(head, new Vector3(0.07f * s, 0.1f, -0.18f), new Vector3(0.09f, 0.02f, 0.02f), CourtBlack, new Vector3(0, 0, 18 * s));
            for (int s = -1; s <= 1; s += 2) k.Ball(head, new Vector3(0.07f * s, 0.04f, -0.166f), new Vector3(0.1f, 0.07f, 0.05f), Palette.Hex(0x3A0A18), new Vector3(0, 0, 12 * s));
            for (int s = -1; s <= 1; s += 2) k.Ball(head, new Vector3(0.095f * s, -0.035f, -0.16f), new Vector3(0.06f, 0.04f, 0.03f), Palette.Hex(0xE08C96));
            GlowEyes(f, head, new Vector3(0, 0.04f, -0.188f), 0.07f, new Vector3(0.07f, 0.038f, 0.025f), RedEye, 0.9f, new Vector3(0, 0, -12));

            // The fan hand flutters by the face; the other hand stays behind the back.
            var fanArm = Arm(f, body, "FanArm", new Vector3(-0.24f, 0.46f, 0), CourtBlack, 0.1f, 0.22f);
            k.Cone(fanArm, new Vector3(0, -0.46f, 0), new Vector3(0.14f, 0.08f, 0.14f), Moon, new Vector3(180, 0, 0));
            k.Ball(fanArm, new Vector3(0, -0.52f, 0), Vector3.one * 0.09f, glove);
            var fan = Pivot(f, fanArm, "Fan", new Vector3(0, -0.55f, -0.02f), new Vector3(-90, 0, -10));
            k.Custom(fan, FanMesh, Vector3.zero, new Vector3(1.12f, 1.12f, 0.02f), CourtRed);
            // Folded leaves: every other one in shade, a gold moon painted across them.
            for (int i = 0; i < 7; i++)
            {
                float a = (30f + i * 20f) * Mathf.Deg2Rad;
                if (i % 2 == 0) k.Box(fan, new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0f), new Vector3(0.06f, 0.29f, 0.034f), CourtRedDark, new Vector3(0, 0, a * Mathf.Rad2Deg - 90f));
            }

            foreach (float face in new[] { -0.026f, 0.026f }) k.Arc(fan, new Vector3(0, 0.23f, face), new Vector2(0.06f, 0.06f), 60f, 300f, 7, new Vector2(0.024f, 0.012f), CourtGold);
            k.Ball(fan, Vector3.zero, new Vector3(0.06f, 0.06f, 0.05f), CourtGold);
            for (int i = 0; i < 7; i++)
            {
                float a = (18f + i * 24f) * Mathf.Deg2Rad;
                k.Box(fan, new Vector3(Mathf.Cos(a) * 0.19f, Mathf.Sin(a) * 0.19f, 0f), new Vector3(0.018f, 0.38f, 0.045f), CourtGold,
                    new Vector3(0, 0, a * Mathf.Rad2Deg - 90f));
            }

            k.Arc(fan, Vector3.zero, new Vector2(0.385f, 0.385f), 10f, 170f, 12, new Vector2(0.03f, 0.04f), CourtGold);
            rig.weaponArm = fanArm;
            rig.weaponRest = new Vector3(62, 0, -26);
            rig.weaponRaised = new Vector3(140, 0, -20);
            rig.weaponStruck = new Vector3(70, 0, -10);
            rig.weaponTip = Anchor(f, fan, "Tip", new Vector3(0, 0.34f, 0));
            rig.castOrigin = rig.weaponTip;

            var offArm = Arm(f, body, "OffArm", new Vector3(0.24f, 0.46f, 0), CourtBlack, 0.1f, 0.22f, new Vector3(-32, 0, -16));
            k.Cone(offArm, new Vector3(0, -0.46f, 0), new Vector3(0.14f, 0.08f, 0.14f), Moon, new Vector3(180, 0, 0));
            k.Ball(offArm, new Vector3(0, -0.52f, 0), Vector3.one * 0.09f, glove);
            rig.offArm = offArm;

            rig.hunch = -5f;
            rig.lookAround = 7f;
            rig.breathRate = 0.32f;
            rig.breathDepth = 0.025f;
            rig.weightShift = 0.014f;
            rig.ringScale = 0.85f;
            return Finish(f, 0.38f, new Vector3(0, 1.2f, 0));
        }

        // ---------- Royal Executioner: hooded brute, a great axe on the shoulder ----------

        private static Mesh HoodMesh => ShapeMeshes.Lathe("GD_PointHood", new[]
        {
            new Vector2(0.25f, 0f), new Vector2(0.27f, 0.16f), new Vector2(0.23f, 0.32f), new Vector2(0.14f, 0.5f),
            new Vector2(0.05f, 0.66f), new Vector2(0f, 0.72f),
        }, 12, false);

        private static Mesh AxeBladeMesh
        {
            get
            {
                var points = new List<Vector2> { new Vector2(0f, -0.2f), new Vector2(0f, 0.2f) };
                ShapeMeshes.Arc(points, new Vector2(0.06f, 0f), new Vector2(0.34f, 0.4f), 62f, -62f, 9);
                return ShapeMeshes.Slab("GD_AxeBlade", points.ToArray());
            }
        }

        private CharacterRig RoyalExecutioner(Transform parent)
        {
            var f = Begin(parent, "RoyalExecutioner");
            var k = f.Kit;
            var rig = f.Rig;
            var pale = Palette.Hex(0xC2ACA0);
            var paleShade = Palette.Hex(0xB09488);
            var wood = Palette.Hex(0x3A2A22);
            var steel = Palette.Hex(0x9EA4B8);
            var steelDark = Palette.Hex(0x5F6078);

            Legs(f, 0.64f, 0.22f, 0.23f, Palette.Hex(0x1A1418), Palette.Hex(0x0E0A0C), Palette.Hex(0x08060A));

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.64f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.44f, 0), new Vector3(1.04f, 0.92f, 0.72f), pale);
            k.Ball(body, new Vector3(0, 0.16f, -0.08f), new Vector3(0.9f, 0.6f, 0.66f), pale);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(body, new Vector3(0.18f * s, 0.56f, -0.27f), new Vector3(0.38f, 0.26f, 0.16f), paleShade);
                // Steel pauldrons in two laps with a riveted lip.
                k.Custom(body, DomeMesh, new Vector3(0.47f * s, 0.71f, 0), new Vector3(0.52f, 0.46f, 0.54f), steel, new Vector3(0, 0, -34 * s));
                k.Ring(body, new Vector3(0.475f * s, 0.7f, 0), new Vector3(0.5f, 0.26f, 0.52f), steelDark, new Vector3(0, 0, -34 * s));
                for (int i = -1; i <= 1; i++) k.Ball(body, new Vector3((0.505f + 0.02f * Mathf.Abs(i)) * s, 0.735f - 0.02f * Mathf.Abs(i), -0.245f + 0.245f * (i + 1) * 0.35f), Vector3.one * 0.05f, CourtGold);
                k.Ball(body, new Vector3(0.44f * s, 0.7f, 0), new Vector3(0.42f, 0.36f, 0.42f), pale);
            }

            // A red sash across the chest, a black belt with a gold buckle.
            k.Ring(body, new Vector3(0, 0.42f, 0), new Vector3(1.02f, 0.7f, 0.74f), CourtRed, new Vector3(0, 0, 32));
            k.Ring(body, new Vector3(0.01f, 0.4f, 0), new Vector3(1.0f, 0.5f, 0.74f), CourtRedDark, new Vector3(0, 0, 35));
            // Navel, belly shade: skin and not snow.
            k.Ball(body, new Vector3(0.02f, 0.2f, -0.405f), new Vector3(0.05f, 0.06f, 0.03f), Palette.Hex(0x7A5450));
            k.Ring(body, new Vector3(0, 0.05f, -0.02f), new Vector3(0.94f, 0.62f, 0.72f), CourtBlack);
            k.Box(body, new Vector3(0, 0.05f, -0.37f), new Vector3(0.19f, 0.16f, 0.05f), CourtGold);
            k.Box(body, new Vector3(0, 0.05f, -0.396f), new Vector3(0.09f, 0.07f, 0.02f), CourtRedDark);
            k.Box(body, new Vector3(0, -0.2f, -0.32f), new Vector3(0.34f, 0.4f, 0.04f), CourtRed, new Vector3(-6, 0, 0));
            for (int s = -1; s <= 1; s += 2) k.Box(body, new Vector3(0.155f * s, -0.2f, -0.326f), new Vector3(0.03f, 0.4f, 0.05f), CourtGold, new Vector3(-6, 0, 0));
            k.Box(body, new Vector3(0, -0.375f, -0.302f), new Vector3(0.34f, 0.035f, 0.05f), CourtGold, new Vector3(-6, 0, 0));

            // The black pointed hood with a short cape over the shoulders.
            var head = Part(f, body, "Head", new Vector3(0, 0.96f, -0.08f));
            rig.head = head;
            k.Cone(head, new Vector3(0, -0.04f, 0.04f), new Vector3(0.86f, 0.26f, 0.7f), CourtBlack);
            k.Custom(head, HoodMesh, new Vector3(0, -0.06f, 0), new Vector3(1f, 1f, 0.96f), CourtBlack, new Vector3(-8, 0, 0));
            // Seams down the hood, a stitched brow over the eye slot, a red hem on the short cape.
            k.Ball(head, new Vector3(0, 0.12f, -0.265f), new Vector3(0.32f, 0.15f, 0.07f), Palette.Hex(0x060408));
            for (int s = -1; s <= 1; s += 2) k.Box(head, new Vector3(0.075f * s, 0.195f, -0.262f), new Vector3(0.16f, 0.035f, 0.05f), CourtBlackSoft, new Vector3(-12, 0, 16f * s));
            Strip(k, head, new Vector3(0, 0.24f, -0.262f), new Vector3(0, 0.5f, -0.18f), Vector3.back, 0.022f, 0.03f, CourtBlackSoft);
            k.Ring(head, new Vector3(0, -0.13f, 0.04f), new Vector3(0.78f, 0.24f, 0.63f), CourtRed);
            GlowEyes(f, head, new Vector3(0, 0.12f, -0.3f), 0.078f, new Vector3(0.095f, 0.055f, 0.03f), RedEye, 1.0f, new Vector3(0, 0, -10));

            // The axe rests on the shoulder, blade high behind it.
            var axeArm = Arm(f, body, "AxeArm", new Vector3(-0.52f, 0.7f, 0), pale, 0.2f, 0.27f);
            k.Can(axeArm, new Vector3(0, -0.42f, 0), new Vector3(0.25f, 0.11f, 0.25f), steelDark);
            foreach (float y in new[] { -0.32f, -0.52f }) k.Ring(axeArm, new Vector3(0, y, 0), new Vector3(0.25f, 0.24f, 0.25f), steel);
            k.Ball(axeArm, new Vector3(0, -0.6f, 0), Vector3.one * 0.2f, pale);
            var axe = Pivot(f, axeArm, "Axe", new Vector3(0, -0.6f, 0), new Vector3(24, 0, 20));
            k.Can(axe, new Vector3(0, 0.52f, 0), new Vector3(0.07f, 0.78f, 0.07f), wood);
            for (int i = 0; i < 3; i++) k.Ring(axe, new Vector3(0, 0.1f + i * 0.08f, 0), new Vector3(0.11f, 0.3f, 0.11f), CourtBlackSoft);
            k.Box(axe, new Vector3(0, 1.2f, 0), new Vector3(0.12f, 0.24f, 0.14f), CourtBlackSoft);
            k.Custom(axe, AxeBladeMesh, new Vector3(-0.06f, 1.16f, 0), new Vector3(1.15f, 1.15f, 0.045f), steel, new Vector3(0, 180, 0));
            k.Custom(axe, AxeBladeMesh, new Vector3(-0.05f, 1.16f, 0), new Vector3(0.78f, 0.86f, 0.07f), steelDark, new Vector3(0, 180, 0));
            k.Arc(axe, new Vector3(-0.13f, 1.16f, 0), new Vector2(0.39f, 0.46f), -62f, 62f, 9, new Vector2(0.036f, 0.05f), Moon,
                new Vector3(0, 180, 0), 0.12f);
            foreach (float face in new[] { -0.045f, 0.045f }) k.Custom(axe, ShapeMeshes.Gem, new Vector3(-0.2f, 1.16f, face), new Vector3(0.13f, 0.07f, 0.13f), CourtRed, new Vector3(face < 0 ? -90 : 90, 0, 0), 0.45f);
            k.Cone(axe, new Vector3(0.14f, 1.2f, 0), new Vector3(0.07f, 0.2f, 0.07f), steel, new Vector3(0, 0, -90));
            k.Cone(axe, new Vector3(0, 1.42f, 0), new Vector3(0.06f, 0.14f, 0.06f), steel);
            rig.weaponArm = axeArm;
            rig.weaponRest = new Vector3(6, 0, -6);
            rig.weaponTip = Anchor(f, axe, "Tip", new Vector3(-0.52f, 1.16f, 0));

            var offArm = Arm(f, body, "OffArm", new Vector3(0.52f, 0.7f, 0), pale, 0.2f, 0.27f, new Vector3(6, 0, 10));
            k.Can(offArm, new Vector3(0, -0.42f, 0), new Vector3(0.25f, 0.11f, 0.25f), steelDark);
            foreach (float y in new[] { -0.32f, -0.52f }) k.Ring(offArm, new Vector3(0, y, 0), new Vector3(0.25f, 0.24f, 0.25f), steel);
            k.Ball(offArm, new Vector3(0, -0.6f, 0), Vector3.one * 0.2f, pale);
            rig.offArm = offArm;

            var cape = Hang(f, body, "Cape", new Vector3(0, 0.86f, 0.3f), 7f, 0.8f, 0.5f);
            k.Box(cape, new Vector3(0, -0.46f, 0.02f), new Vector3(0.86f, 0.92f, 0.03f), CourtBlack, new Vector3(8, 0, 0));
            k.Box(cape, new Vector3(0, -0.46f, 0.0f), new Vector3(0.82f, 0.88f, 0.01f), CourtRedDark, new Vector3(8, 0, 0));
            k.Box(cape, new Vector3(0, -0.92f, 0.08f), new Vector3(0.86f, 0.05f, 0.03f), CourtRed, new Vector3(8, 0, 0));

            rig.hunch = 10f;
            rig.breathRate = 0.26f;
            rig.breathDepth = 0.045f;
            rig.lookAround = 5f;
            rig.ringScale = 1.15f;
            rig.bobSpeed = 1.5f;
            return Finish(f, 0.62f, new Vector3(0, 1.25f, 0), 1.1f);
        }

        // ---------- Twin Shadows: two mirrored wraiths that move as one ----------

        private static Mesh WispMesh => ShapeMeshes.Lathe("GD_Wisp", new[]
        {
            new Vector2(0f, -0.62f), new Vector2(0.05f, -0.5f), new Vector2(0.13f, -0.3f), new Vector2(0.2f, -0.06f),
            new Vector2(0.24f, 0.16f), new Vector2(0.22f, 0.3f), new Vector2(0.12f, 0.38f), new Vector2(0f, 0.4f),
        }, 12, false);

        private CharacterRig TwinShadows(Transform parent)
        {
            var f = Begin(parent, "TwinShadows");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;
            var shade = Palette.Hex(0x261A34);
            var edge = Palette.Hex(0xC83A52);
            var shadeSoft = Palette.Hex(0x4A3460);

            var pair = Part(f, f.Root, "Pair", new Vector3(0, 0.95f, 0));
            rig.body = pair;
            Transform armA = null;
            for (int t = 0; t < 2; t++)
            {
                float s = t == 0 ? -1f : 1f;
                // Set wide apart, so clear air shows between the two at the fight camera.
                var twin = Part(f, pair, t == 0 ? "TwinA" : "TwinB", new Vector3(0.54f * s, 0, 0), new Vector3(0, 12 * s, 4 * s));
                k.Custom(twin, WispMesh, Vector3.zero, new Vector3(1f, 1.1f, 0.9f), shade);
                k.Custom(twin, WispMesh, new Vector3(0.0f, -0.06f, -0.03f), new Vector3(0.8f, 1f, 0.8f), shadeSoft);
                // Torn folds that catch the red light on one side, so the drop reads as cloth.
                for (int i = 0; i < 5; i++)
                {
                    float deg = -64f + 32f * i;
                    Strip(k, twin, Around(deg, 0.236f, 0.18f), Around(deg, 0.075f, -0.5f), Around(deg, 1f, 0.2f), 0.04f, 0.045f, i % 2 == 0 ? shade : (i == 1 ? edge : shadeSoft));
                }

                for (int i = 0; i < 3; i++)
                {
                    float a = (i - 1) * 0.6f;
                    k.Cone(twin, new Vector3(Mathf.Sin(a) * 0.14f, -0.58f, Mathf.Cos(a) * 0.04f), new Vector3(0.08f, 0.24f, 0.06f), shade,
                        new Vector3(180, 0, (i - 1) * 25f));
                }

                // Hood with a point that leans outward, the twins as a pair of bookends.
                k.Ball(twin, new Vector3(0, 0.5f, 0), new Vector3(0.32f, 0.34f, 0.32f), shade);
                k.Arc(twin, new Vector3(0, 0.49f, -0.125f), new Vector2(0.125f, 0.135f), -20f, 200f, 10, new Vector2(0.034f, 0.05f), shadeSoft);
                k.Cone(twin, new Vector3(0.08f * s, 0.72f, 0.06f), new Vector3(0.22f, 0.3f, 0.22f), shade, new Vector3(-20, 0, -28 * s));
                k.Ball(twin, new Vector3(0, 0.48f, -0.1f), new Vector3(0.22f, 0.23f, 0.14f), Palette.Hex(0x050308));
                GlowEyes(f, twin, new Vector3(0, 0.5f, -0.17f), 0.056f, new Vector3(0.08f, 0.045f, 0.024f), RedEye, 1.1f, new Vector3(0, 0, -14 * s));

                var scarf = Hang(f, twin, "Scarf", new Vector3(0, 0.32f, 0), 14f, 0.9f, 0.6f);
                k.Ring(scarf, Vector3.zero, new Vector3(0.52f, 0.66f, 0.47f), CourtRed);
                k.Ring(scarf, new Vector3(0, -0.055f, 0), new Vector3(0.5f, 0.4f, 0.45f), CourtRedDark, new Vector3(5, 0, 6 * s));
                k.Ball(scarf, new Vector3(0.1f * s, -0.02f, -0.255f), new Vector3(0.1f, 0.09f, 0.07f), CourtGold);
                k.Box(scarf, new Vector3(0.12f * s, -0.15f, -0.25f), new Vector3(0.09f, 0.22f, 0.03f), CourtRed, new Vector3(-8, 0, 10 * s));
                k.Box(scarf, new Vector3(-0.08f * s, -0.04f, 0.22f), new Vector3(0.09f, 0.04f, 0.3f), CourtRed, new Vector3(-30, -20 * s, 0));
                k.Box(scarf, new Vector3(-0.12f * s, -0.14f, 0.4f), new Vector3(0.08f, 0.03f, 0.2f), CourtRedDark, new Vector3(-50, -20 * s, 0));

                var arm = Part(f, twin, t == 0 ? "ArmA" : "ArmB", new Vector3(0.2f * s, 0.24f, -0.02f), new Vector3(30, 0, 0));
                k.Cone(arm, new Vector3(0, -0.18f, 0), new Vector3(0.14f, 0.38f, 0.14f), shade, new Vector3(180, 0, 0));
                k.Ball(arm, new Vector3(0, -0.36f, 0), Vector3.one * 0.08f, shadeSoft);
                var dagger = Pivot(f, arm, "Sickle", new Vector3(0, -0.38f, -0.02f), new Vector3(-70, 0, 0));
                k.Can(dagger, new Vector3(0, 0.02f, 0), new Vector3(0.035f, 0.06f, 0.035f), CourtRedDark);
                k.Arc(dagger, new Vector3(0, 0.08f, -0.14f), new Vector2(0.14f, 0.15f), -30f, 180f, 10, new Vector2(0.046f, 0.032f), Silver,
                    new Vector3(0, 90, 0), 0.15f);
                k.Cone(dagger, new Vector3(0, -0.01f, -0.26f), new Vector3(0.05f, 0.13f, 0.03f), Moon, new Vector3(200, 0, 0), 0.2f);
                if (t == 0)
                {
                    armA = arm;
                    rig.weaponArm = arm;
                    rig.weaponTip = Anchor(f, dagger, "Tip", new Vector3(0, 0.22f, -0.14f));
                }
                else
                {
                    f.Life.Mirror(arm, armA);
                }

                f.Life.Hover(twin, new Vector3(0, 0.07f, 0), 0.6f, t * 0.5f);
                f.Life.Swing(twin, new Vector3(0, 0, 4f * s), 0.6f, t * 0.5f);
            }

            rig.weaponRest = new Vector3(30, 0, 0);
            rig.weaponRaised = new Vector3(-120, 0, 0);
            rig.weaponStruck = new Vector3(80, 0, 0);
            rig.castOrigin = Anchor(f, pair, "Cast", new Vector3(0, 0.35f, -0.2f));
            Halo(f, pair, new Vector3(0, 0.15f, 0.3f), 2.3f, new Color(0.42f, 0.03f, 0.14f, 0.55f), 0.15f, 0.5f, false);
            rig.ringScale = 1.05f;
            rig.bobSpeed = 1.2f;
            return Finish(f, 0.6f, new Vector3(0, 1.2f, 0));
        }

        // ---------- Crossbow Guard: black lacquer, red tabard, crossbow levelled ----------

        private static Mesh CrestMesh
        {
            get
            {
                var points = new List<Vector2>();
                ShapeMeshes.Arc(points, Vector2.zero, new Vector2(0.2f, 0.17f), 0f, 180f, 9);
                return ShapeMeshes.Slab("GD_Crest", points.ToArray());
            }
        }

        private CharacterRig CrossbowGuard(Transform parent)
        {
            var f = Begin(parent, "CrossbowGuard");
            var k = f.Kit;
            var rig = f.Rig;
            var skin = Palette.Hex(0xCFA58C);
            var wood = Palette.Hex(0x8A5A38);
            var steelDark = Palette.Hex(0x5F6078);

            Legs(f, 0.62f, 0.14f, 0.16f, Palette.Hex(0x1C1820), Palette.Hex(0x100C12), Palette.Hex(0x08060A));

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.62f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.34f, 0), new Vector3(0.6f, 0.68f, 0.46f), CourtBlack);
            k.Box(body, new Vector3(0, 0.36f, -0.215f), new Vector3(0.04f, 0.42f, 0.04f), Silver);
            // Lames across the breastplate, each with a steel lip.
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++) k.Box(body, new Vector3(0.17f * s, 0.48f - i * 0.13f, -0.19f), new Vector3(0.12f, 0.022f, 0.06f), i == 0 ? Silver : steelDark, new Vector3(0, -34f * s, 5f * s));
            }

            k.Ring(body, new Vector3(0, 0.6f, 0), new Vector3(0.44f, 0.3f, 0.36f), Silver);
            k.Ring(body, new Vector3(0, 0.02f, 0), new Vector3(0.44f, 0.24f, 0.37f), CourtBlackSoft);
            k.Box(body, new Vector3(0, 0.02f, -0.19f), new Vector3(0.08f, 0.07f, 0.03f), Silver);
            // Red tabard with a silver crescent.
            k.Box(body, new Vector3(0, 0.1f, -0.235f), new Vector3(0.3f, 0.7f, 0.03f), CourtRed);
            for (int s = -1; s <= 1; s += 2) k.Box(body, new Vector3(0.14f * s, 0.1f, -0.238f), new Vector3(0.024f, 0.7f, 0.036f), CourtGold);
            k.Box(body, new Vector3(0, -0.25f, -0.24f), new Vector3(0.3f, 0.04f, 0.036f), CourtGold);
            k.Arc(body, new Vector3(0, 0.24f, -0.255f), new Vector2(0.08f, 0.08f), 60f, 300f, 10, new Vector2(0.034f, 0.016f), Moon, emission: 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(body, new Vector3(0.16f * s, -0.16f, -0.05f), new Vector3(0.16f, 0.2f, 0.36f), CourtBlack, new Vector3(0, 0, 8 * s));
                k.Custom(body, DomeMesh, new Vector3(0.3f * s, 0.5f, 0), new Vector3(0.32f, 0.3f, 0.34f), CourtBlackSoft, new Vector3(0, 0, -30 * s));
                k.Custom(body, DomeMesh, new Vector3(0.355f * s, 0.41f, 0), new Vector3(0.24f, 0.22f, 0.28f), CourtBlack, new Vector3(0, 0, -38 * s));
                // Steel knees and shins on the black legs.
                var leg = s < 0 ? rig.leftLeg : rig.rightLeg;
                k.Block(leg, new Vector3(0, -0.29f, -0.075f), new Vector3(0.13f, 0.12f, 0.08f), Silver, bevel: 0.026f);
                k.Block(leg, new Vector3(0, -0.42f, -0.07f), new Vector3(0.12f, 0.17f, 0.07f), CourtBlackSoft, bevel: 0.024f);
                k.Ring(body, new Vector3(0.31f * s, 0.49f, 0), new Vector3(0.31f, 0.16f, 0.33f), Silver, new Vector3(0, 0, -30 * s));
            }

            // A quiver across the back.
            k.Can(body, new Vector3(0.1f, 0.36f, 0.26f), new Vector3(0.12f, 0.2f, 0.12f), Palette.Hex(0x3A2418), new Vector3(0, 0, -25));
            for (int i = 0; i < 3; i++) k.Cone(body, new Vector3(0.18f + i * 0.03f, 0.58f + i * 0.015f, 0.24f + i * 0.02f), new Vector3(0.05f, 0.08f, 0.02f), CourtRed, new Vector3(0, 0, -25));

            // A morion: a crested helmet with an upswept brim and a red plume.
            var head = Part(f, body, "Head", new Vector3(0, 0.78f, -0.03f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0, 0), new Vector3(0.28f, 0.3f, 0.28f), skin);
            k.Box(head, new Vector3(0, -0.06f, -0.14f), new Vector3(0.13f, 0.03f, 0.03f), Palette.Hex(0x2A1A16), new Vector3(0, 0, 0));
            for (int s = -1; s <= 1; s += 2) k.Box(head, new Vector3(0.05f * s, -0.065f, -0.145f), new Vector3(0.06f, 0.02f, 0.03f), Palette.Hex(0x2A1A16), new Vector3(0, 0, 20 * s));
            CartoonEyes(f, head, new Vector3(0, 0.03f, -0.12f), 0.065f, 0.075f, Palette.Hex(0x5A6A8A));
            k.Box(head, new Vector3(0, 0.08f, -0.14f), new Vector3(0.22f, 0.025f, 0.03f), Palette.Hex(0x2A1A16), new Vector3(0, 0, 0));
            k.Custom(head, DomeMesh, new Vector3(0, 0.07f, 0.01f), new Vector3(0.36f, 0.42f, 0.36f), CourtBlackSoft);
            for (int s = -1; s <= 1; s += 2) k.Block(head, new Vector3(0.14f * s, -0.045f, -0.01f), new Vector3(0.035f, 0.16f, 0.14f), Silver, new Vector3(0, 0, 5f * s), bevel: 0.012f);
            k.Custom(head, CrestMesh, new Vector3(0, 0.25f, 0.01f), new Vector3(1.05f, 1f, 0.025f), CourtBlack, new Vector3(0, 90, 0));
            k.Arc(head, new Vector3(0, 0.25f, 0.01f), new Vector2(0.21f, 0.18f), 0f, 180f, 9, new Vector2(0.026f, 0.045f), Silver, new Vector3(0, 90, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(head, new Vector3(0, 0.1f, 0.2f * s), new Vector3(0.26f, 0.02f, 0.18f), CourtBlack, new Vector3(30 * s, 0, 0));
                k.Box(head, new Vector3(0, 0.12f, 0.29f * s), new Vector3(0.28f, 0.036f, 0.036f), Silver, new Vector3(30 * s, 0, 0));
            }

            k.Box(head, new Vector3(0, 0.075f, 0), new Vector3(0.4f, 0.036f, 0.28f), Silver);
            var plume = Hang(f, head, "Plume", new Vector3(0, 0.36f, 0.15f), 12f, 1.1f, 0.5f);
            k.Ball(plume, new Vector3(0, 0.05f, 0.0f), new Vector3(0.12f, 0.15f, 0.2f), CourtRed, new Vector3(-10, 0, 0));
            k.Ball(plume, new Vector3(0, 0.05f, 0.11f), new Vector3(0.13f, 0.16f, 0.24f), Palette.Hex(0xD03A50), new Vector3(-25, 0, 0));
            k.Ball(plume, new Vector3(0, -0.04f, 0.2f), new Vector3(0.1f, 0.13f, 0.24f), CourtRed, new Vector3(-45, 0, 0));
            k.Ball(plume, new Vector3(0, -0.13f, 0.27f), new Vector3(0.07f, 0.1f, 0.17f), CourtRedDark, new Vector3(-62, 0, 0));

            // The crossbow is built down the arm, so the levelled arm levels the bow.
            var bowArm = Arm(f, body, "BowArm", new Vector3(-0.3f, 0.52f, 0), CourtBlack, 0.13f, 0.21f);
            k.Ball(bowArm, new Vector3(0, -0.44f, 0), Vector3.one * 0.12f, Palette.Hex(0x2A1A16));
            var bow = Pivot(f, bowArm, "Crossbow", new Vector3(0.1f, -0.46f, -0.06f), new Vector3(0, 0, 0));
            k.Box(bow, new Vector3(0, -0.2f, 0), new Vector3(0.07f, 0.66f, 0.08f), wood);
            k.Box(bow, new Vector3(0, 0.12f, 0.02f), new Vector3(0.08f, 0.14f, 0.12f), wood);
            k.Box(bow, new Vector3(0, -0.5f, 0), new Vector3(0.1f, 0.06f, 0.1f), Silver);
            foreach (float y in new[] { -0.3f, -0.06f }) k.Box(bow, new Vector3(0, y, 0), new Vector3(0.082f, 0.035f, 0.092f), CourtGold);
            k.Arc(bow, new Vector3(0, -0.42f, -0.02f), new Vector2(0.3f, 0.12f), 200f, 340f, 10, new Vector2(0.045f, 0.05f), Silver);
            for (int s = -1; s <= 1; s += 2)
            {
                var from = new Vector3(0.28f * s, -0.46f, -0.02f);
                var to = new Vector3(0, -0.22f, -0.04f);
                var mid = (from + to) * 0.5f;
                float angle = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
                k.Box(bow, mid, new Vector3((to - from).magnitude, 0.012f, 0.012f), Palette.Hex(0xF2E6C8), new Vector3(0, 0, angle));
            }

            k.Can(bow, new Vector3(0, -0.4f, -0.06f), new Vector3(0.022f, 0.18f, 0.022f), Palette.Hex(0x6A4A2A));
            k.Cone(bow, new Vector3(0, -0.62f, -0.06f), new Vector3(0.05f, 0.08f, 0.04f), Silver, new Vector3(180, 0, 0), 0.1f);
            k.Box(bow, new Vector3(0, -0.24f, -0.06f), new Vector3(0.05f, 0.04f, 0.005f), CourtRed);
            // Held level at the hero: the bow is a height cue at chest height.
            rig.weaponArm = bowArm;
            rig.weaponRest = new Vector3(88, 0, 0);
            rig.weaponRaised = new Vector3(96, 0, 0);
            rig.weaponStruck = new Vector3(78, 0, 0);
            rig.weaponTip = Anchor(f, bow, "Tip", new Vector3(0, -0.66f, -0.06f));
            rig.castOrigin = rig.weaponTip;

            var offArm = Arm(f, body, "OffArm", new Vector3(0.3f, 0.52f, 0), CourtBlack, 0.13f, 0.21f, new Vector3(58, 0, -24));
            k.Ball(offArm, new Vector3(0, -0.44f, 0), Vector3.one * 0.12f, Palette.Hex(0x2A1A16));
            rig.offArm = offArm;

            rig.lookAround = 6f;
            rig.breathRate = 0.3f;
            rig.breathDepth = 0.03f;
            rig.weightShift = 0.012f;
            rig.ringScale = 0.95f;
            return Finish(f, 0.42f, new Vector3(0, 1.2f, 0));
        }
    }
}
