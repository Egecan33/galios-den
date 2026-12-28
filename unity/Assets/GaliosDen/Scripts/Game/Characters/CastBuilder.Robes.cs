using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>Everybody in a robe: four wizards, each on bad terms with his own element, Galio's servant and a monk with one very large opinion.</summary>
    public sealed partial class CastBuilder
    {
        // ---------- Wizards ----------

        /// <summary>
        /// One figure in four tempers. Shock has had a hand in the socket, earth has moss and a tenant, fire keeps a
        /// bucket close by, wind is holding on to his hat. The spell leaves from the head of the staff.
        /// </summary>
        private CharacterRig Caster(Transform parent, string variant)
        {
            Color robe;
            Color robeDark;
            Color trim;
            Color orb;
            Color beard;
            Color beardDark;
            switch (variant)
            {
                case "shock":
                    robe = Palette.Hex(0x3F63E8);
                    robeDark = Palette.Hex(0x263C9E);
                    trim = Palette.Hex(0xFFD84A);
                    orb = Palette.Hex(0xFFF36D);
                    beard = Palette.Hex(0xF4F1EA);
                    beardDark = Palette.Hex(0xBFC4DC);
                    break;
                case "earth":
                    robe = Palette.Hex(0x7C9A3C);
                    robeDark = Palette.Hex(0x4C6426);
                    trim = Palette.Hex(0xC99A5A);
                    orb = Palette.Hex(0x9BE564);
                    beard = Palette.Hex(0xB08A5E);
                    beardDark = Palette.Hex(0x7F9A48);
                    break;
                case "fire":
                    robe = Palette.Hex(0xD6452F);
                    robeDark = Palette.Hex(0x8C2430);
                    trim = Palette.Hex(0xFFB03A);
                    orb = Palette.Hex(0xFF9F1C);
                    beard = Palette.Hex(0xE9E0DC);
                    beardDark = Palette.Hex(0xB8AAB0);
                    break;
                default:
                    robe = Palette.Hex(0x58B5A1);
                    robeDark = Palette.Hex(0x34786C);
                    trim = Palette.Hex(0xF4EBCF);
                    orb = Palette.Hex(0xD8FFF6);
                    beard = Palette.Hex(0xF7F4EE);
                    beardDark = Palette.Hex(0xC5D8DC);
                    break;
            }

            bool shock = variant == "shock";
            bool earth = variant == "earth";
            bool fire = variant == "fire";
            bool wind = !shock && !earth && !fire;
            var f = Begin(parent, "Caster");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.05f, 0));
            rig.body = body;
            var cut = new[]
            {
                new Vector2(0.55f, 0f), new Vector2(0.5f, 0.18f), new Vector2(0.42f, 0.46f), new Vector2(0.345f, 0.72f), new Vector2(0.34f, 0.94f), new Vector2(0.27f, 1.12f), new Vector2(0.13f, 1.25f),
            };
            k.Custom(body, Cloth(fire ? "GD_CasterRobeBurnt" : "GD_CasterRobe", cut, 35, 7, 0.1f, fire ? 0.1f : 0f), Vector3.zero, new Vector3(1f, 1f, 0.94f), robe);
            if (fire) Tatters(k, body, 0.13f, 0.5f, 0.47f, 12, 0.13f, Palette.Hex(0x33202A), Palette.Hex(0x5A2A2E), 8f, 16f);
            for (int s = -1; s <= 1; s += 2)
            {
                // A stole down the front and pointed shoes under the hem.
                Strip(k, body, new Vector3(0.14f * s, 0.12f, -0.51f), new Vector3(0.09f * s, 0.7f, -0.335f), Vector3.back, 0.1f, 0.036f, trim);
                k.Custom(body, DomeMesh, new Vector3(0.15f * s, -0.045f, -0.47f), new Vector3(0.18f, 0.2f, 0.32f), robeDark);
                Lump(k, body, new Vector3(0.155f * s, 0.03f, -0.64f), new Vector3(0.085f, 0.085f, 0.085f), trim);
                Lump(k, body, new Vector3(0.13f * s, 0.19f, -0.51f), new Vector3(0.07f, 0.07f, 0.04f), orb, default, 0.2f);
            }

            k.Custom(body, BandMesh, new Vector3(0, 0.7f, 0), new Vector3(0.74f, 0.085f, 0.7f), earth ? Leather : trim, new Vector3(0, 0, 2));
            k.Custom(body, Cloth(fire ? "GD_CasterMantleBurnt" : "GD_CasterMantle", new[]
            {
                new Vector2(0.45f, 0.82f), new Vector2(0.41f, 0.97f), new Vector2(0.3f, 1.12f), new Vector2(0.16f, 1.24f),
            }, 24, 6, 0.07f, 0.07f), Vector3.zero, new Vector3(1.04f, 1f, 0.92f), robeDark);

            var head = f.Part(body, "Head", new Vector3(0, 1.38f, -0.02f));
            rig.head = head;
            var skin = shock ? Palette.Hex(0xF7D3B4) : fire ? Palette.Hex(0xEFAE8C) : SkinWarm;
            var skinShade = SkinWarmShade;
            k.Ball(head, Vector3.zero, new Vector3(0.46f, 0.48f, 0.44f), skin);
            Lump(k, head, new Vector3(0, -0.035f, -0.25f), new Vector3(earth ? 0.17f : 0.12f, 0.12f, 0.13f), earth || fire ? Palette.Hex(0xE58F78) : skinShade);
            for (int s = -1; s <= 1; s += 2)
            {
                Lump(k, head, new Vector3(0.23f * s, -0.01f, 0.02f), new Vector3(0.07f, 0.13f, 0.1f), skinShade);
                Lump(k, head, new Vector3(0.15f * s, -0.055f, -0.175f), new Vector3(0.1f, 0.07f, 0.06f), Palette.Hex(0xE58AA0), new Vector3(0, -34f * s, 0));
            }

            // Eyes: startled, sleepy, cross and squinting into the gale.
            float left = shock ? 0.21f : 0.155f;
            float right = shock ? 0.155f : 0.155f;
            Eyes(f, head, new Vector3(0, 0.04f, -0.19f), 0.1f, left, right, shock ? Palette.Hex(0x3F63E8) : earth ? Palette.Hex(0x6B8A2A) : fire ? Palette.Hex(0xC8401E) : Palette.Hex(0x34786C), wind ? new Vector2(-0.1f, 0f) : default);
            for (int s = -1; s <= 1; s += 2)
            {
                float tilt = shock ? -16f : earth ? -8f : fire ? 24f : 14f;
                Between(k, head, LockMesh, new Vector3(0.03f * s, 0.135f - tilt * 0.0013f, -0.235f), new Vector3(0.2f * s, 0.14f + tilt * 0.0016f, -0.205f), 0.062f, shock ? beard : beardDark);
                if (earth) Lid(k, head, new Vector3(0.1f * s, 0.04f, -0.187f), 0.155f, skinShade, 12f, -6f);
                if (wind) Lid(k, head, new Vector3(0.1f * s, 0.04f, -0.187f), 0.155f, skinShade, 20f, 8f);
            }

            WizardBeard(k, head, variant, beard, beardDark);

            var hat = f.Hang(head, "Hat", new Vector3(0, 0.215f, 0.03f), wind ? 7f : 3.5f, wind ? 1.7f : 0.8f, 0.4f, new Vector3(9, 0, wind ? -7 : 3));
            k.Custom(hat, BrimMesh, Vector3.zero, new Vector3(0.79f, 0.9f, 0.79f), robe);
            // Hair under the hat, so the crown never floats.
            k.Custom(head, DomeMesh, new Vector3(0, 0.08f, 0.04f), new Vector3(0.48f, 0.34f, 0.43f), beardDark, new Vector3(14, 0, 0));
            k.Custom(hat, BandMesh, new Vector3(0, 0.065f, 0), new Vector3(0.475f, 0.085f, 0.475f), trim);
            var peak = WizardHat(k, hat, variant, robe, robeDark, orb);

            // The staff arm: the staff stands upright at rest, leans back on the wind-up and tips at the hero on the strike.
            var arm = f.Part(body, "Arm", new Vector3(-0.3f, 1.08f, 0));
            rig.weaponArm = arm;
            Between(k, arm, BellMesh, new Vector3(0, 0.05f, 0), new Vector3(0, -0.43f, 0), 0.33f, robe);
            k.Custom(arm, BandMesh, new Vector3(0, -0.38f, 0), new Vector3(0.335f, 0.05f, 0.335f), trim);
            var hand = k.Pivot(arm, "Hand", new Vector3(0, -0.5f, 0));
            var staff = k.Pivot(hand, "Staff", Vector3.zero, new Vector3(-36, 0, 20));
            Fist(k, staff, -1, 0.16f, skin, skinShade);
            rig.castOrigin = WizardStaff(f, staff, variant, orb, trim);
            rig.weaponTip = k.Pivot(staff, "Tip", rig.castOrigin.localPosition);
            rig.weaponRest = new Vector3(36, 0, -20);
            rig.weaponRaised = new Vector3(82, 0, -34);
            rig.weaponStruck = new Vector3(-18, 0, 6);

            // The other hand: a spark, a seedling, the bucket, or the hat.
            arm = f.Part(body, "Arm", new Vector3(0.3f, 1.08f, 0), wind ? new Vector3(152, 0, 12) : fire ? new Vector3(24, 0, 24) : new Vector3(62, 0, 26));
            rig.offArm = arm;
            Between(k, arm, BellMesh, new Vector3(0, 0.05f, 0), new Vector3(0, -0.43f, 0), 0.33f, robe);
            k.Custom(arm, BandMesh, new Vector3(0, -0.38f, 0), new Vector3(0.335f, 0.05f, 0.335f), trim);
            hand = k.Pivot(arm, "Hand", new Vector3(0, -0.46f, 0));
            if (fire) Fist(k, k.Pivot(hand, "Grip", new Vector3(0, -0.04f, 0), new Vector3(-24, 0, -24)), 1, 0.16f, skin, skinShade);
            else Hand(k, hand, 1, 0.16f, skin, skin, 0f, wind ? 34f : -8f);
            if (shock) Bolt(k, k.Pivot(hand, "Spark", new Vector3(0.02f, -0.16f, -0.22f), new Vector3(-62, 0, -26)), orb, 0.32f);
            if (earth) Seedling(k, k.Pivot(hand, "Seedling", new Vector3(0, -0.16f, -0.07f), new Vector3(-62, 0, -26)));
            if (fire) Bucket(k, k.Pivot(hand, "Bucket", new Vector3(0, -0.04f, 0), new Vector3(-24, 0, -24)));

            if (earth)
            {
                // Boulders for shoulders, moss on top, and the gold clasp that is the Weak Spot.
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Block(body, new Vector3(0.36f * s, 1.12f, 0), new Vector3(0.32f, 0.25f, 0.36f), Palette.Hex(0x9C97A6), new Vector3(6, 20f * s, -16f * s), 0f, 0.07f);
                    k.Custom(body, DomeMesh, new Vector3(0.35f * s, 1.17f, 0), new Vector3(0.3f, 0.21f, 0.33f), beardDark, new Vector3(0, 0, -16f * s));
                }

                Mushroom(k, body, new Vector3(0.43f, 1.25f, -0.06f), 0.2f, new Vector3(-6, 0, -20));
                Mushroom(k, body, new Vector3(0.31f, 1.27f, -0.1f), 0.13f, new Vector3(-14, 0, 8));
                k.Can(body, new Vector3(0, 0.82f, -0.415f), new Vector3(0.22f, 0.024f, 0.22f), Palette.Gold, new Vector3(84, 0, 0), 0.2f);
                k.Custom(body, ShapeMeshes.Gem, new Vector3(0, 0.82f, -0.45f), new Vector3(0.12f, 0.14f, 0.07f), orb, default, 0.35f);
                rig.weakSpot = k.Pivot(body, "WeakSpot", new Vector3(0, 0.82f, -0.46f));
            }
            else
            {
                k.Can(body, new Vector3(0, 0.71f, -0.36f), new Vector3(0.15f, 0.02f, 0.15f), Palette.Gold, new Vector3(88, 0, 0), 0.15f);
                k.Custom(body, ShapeMeshes.Gem, new Vector3(0, 0.71f, -0.385f), new Vector3(0.08f, 0.09f, 0.05f), orb, default, 0.4f);
            }

            if (fire)
            {
                // Nobody has told him about the hat.
                var flame = f.Part(hat, "Flame", peak);
                k.Fade(flame, LockMesh, new Vector3(0, -0.03f, 0), new Vector3(0.17f, 0.3f, 0.17f), Palette.Hex(0xFF7A1C), Palette.Hex(0xFFD84A), new Vector3(180, 0, 0), 0.8f, 1.4f);
                k.Fade(flame, LockMesh, new Vector3(0.045f, -0.03f, 0.01f), new Vector3(0.1f, 0.18f, 0.1f), Palette.Hex(0xFF7A1C), Palette.Hex(0xFFD84A), new Vector3(180, 0, -24), 0.8f, 1.4f);
                f.Life.Flicker(flame, 0.22f);
            }

            rig.bobSpeed = wind ? 2.6f : earth ? 1.3f : 1.9f;
            rig.lookAround = earth ? 4f : 7f;
            return Finish(f, 0.55f, new Vector3(0, 1.15f, 0));
        }

        private static void WizardBeard(EnemyKit k, Transform head, string variant, Color light, Color dark)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = (i - 4) * 25f;
                float middle = 4 - Mathf.Abs(i - 4);
                var root = Around(a, 0.215f, 0.2f, -0.07f - middle * 0.018f);
                var color = i % 2 == 0 ? light : dark;
                switch (variant)
                {
                    case "shock":
                        // Every hair for itself.
                        Between(k, head, LockMesh, root, root + new Vector3(Mathf.Sin(a * 0.8f * Mathf.Deg2Rad) * 0.42f, -0.17f - middle * 0.05f + (i % 2) * 0.07f, -0.13f), 0.13f, color);
                        break;
                    case "fire":
                    {
                        // Alight at the ends.
                        var along = Around(a, 0.16f, 0.27f, -0.3f - middle * 0.06f) - root;
                        k.Fade(head, LockMesh, root, new Vector3(0.18f, along.magnitude, 0.18f), color, Palette.Hex(0xFF7A1C), Quaternion.FromToRotation(Vector3.down, along).eulerAngles, 0f, 0.7f);
                        break;
                    }
                    case "earth":
                        Between(k, head, LockMesh, root, Around(a, 0.22f, 0.28f, -0.34f - middle * 0.06f), 0.2f, color);
                        break;
                    default:
                        // Straight out to the side.
                        Between(k, head, LockMesh, root, root + new Vector3(0.34f + middle * 0.03f, -0.1f - middle * 0.03f + (i % 3) * 0.03f, -0.05f), 0.18f, color);
                        break;
                }
            }

            for (int s = -1; s <= 1; s += 2)
            {
                var tip = variant == "shock" ? new Vector3(0.27f * s, 0.04f, -0.24f)
                    : variant == "earth" || variant == "fire" ? new Vector3(0.18f * s, -0.15f, -0.21f)
                    : new Vector3(s > 0 ? 0.32f : 0.1f, s > 0 ? -0.04f : -0.1f, -0.26f);
                Between(k, head, LockMesh, new Vector3((variant == "shock" || s > 0 ? 0.01f : 0.03f) * s, -0.075f, -0.24f), tip, 0.1f, light);
            }

            if (variant == "shock")
            {
                // The hair under the hat has the same idea.
                for (int i = 0; i < 6; i++)
                {
                    float a = 62f + i * 47f;
                    Between(k, head, LockMesh, Around(a, 0.19f, 0.18f, 0.08f), Around(a, 0.47f, 0.4f, 0.12f + (i % 2) * 0.09f), 0.14f, i % 2 == 0 ? light : dark);
                }
            }

            if (variant == "fire")
            {
                Lump(k, head, new Vector3(0.13f, 0.0f, -0.198f), new Vector3(0.12f, 0.075f, 0.04f), Palette.Hex(0x5A3A40), new Vector3(0, -32, 20));
                Lump(k, head, new Vector3(-0.04f, 0.165f, -0.185f), new Vector3(0.11f, 0.06f, 0.04f), Palette.Hex(0x5A3A40), new Vector3(24, 10, -14));
            }
        }

        /// <summary>The crown of the hat, bent as its owner deserves, and what lives on it. Returns the tip.</summary>
        private static Vector3 WizardHat(EnemyKit k, Transform hat, string variant, Color robe, Color robeDark, Color orb)
        {
            switch (variant)
            {
                case "shock":
                {
                    // Zigzag, like the thing that did it.
                    var tip = new Vector3(0.08f, 0.8f, 0.09f);
                    k.Custom(hat, Sweep("GD_ShockHat", new[]
                    {
                        Vector3.zero, new Vector3(0, 0.15f, 0), new Vector3(0.08f, 0.32f, 0.02f), new Vector3(-0.07f, 0.45f, 0.04f), new Vector3(0.09f, 0.62f, 0.07f), tip,
                    }, 0.47f, 0.02f, 14, kinked: true), Vector3.zero, Vector3.one, robe);
                    Bolt(k, k.Pivot(hat, "Tip", tip + new Vector3(0, 0.05f, 0)), orb, 0.2f);
                    Bolt(k, k.Pivot(hat, "Badge", new Vector3(0, 0.12f, -0.225f), new Vector3(8, 0, 0)), orb, 0.13f);
                    return tip;
                }
                case "earth":
                {
                    var tip = new Vector3(-0.2f, 0.4f, 0.12f);
                    k.Custom(hat, Sweep("GD_EarthHat", new[]
                    {
                        Vector3.zero, new Vector3(0, 0.12f, 0.01f), new Vector3(-0.01f, 0.25f, 0.03f), new Vector3(-0.07f, 0.37f, 0.07f), tip, new Vector3(-0.29f, 0.33f, 0.14f),
                    }, 0.47f, 0.05f, 14), Vector3.zero, Vector3.one, robe);
                    // A nest on the fold, a blue tenant, and mushrooms on the brim.
                    var nest = k.Pivot(hat, "Nest", new Vector3(0.0f, 0.385f, 0.04f), new Vector3(-4, 0, 8));
                    k.Custom(nest, BandMesh, new Vector3(0, 0.02f, 0), new Vector3(0.3f, 0.1f, 0.28f), Palette.Hex(0xC99A5A));
                    for (int i = 0; i < 7; i++) k.Box(nest, Around(i * 51f, 0.145f, 0.135f, 0.02f + (i % 2) * 0.03f), new Vector3(0.17f, 0.018f, 0.018f), i % 2 == 0 ? Leather : Palette.Hex(0xE8C98A), new Vector3(0, -i * 51f, i % 2 == 0 ? 14 : -12));
                    var bird = Palette.Hex(0x5AA9E6);
                    Lump(k, nest, new Vector3(0, 0.13f, 0), new Vector3(0.18f, 0.18f, 0.18f), bird);
                    Lump(k, nest, new Vector3(0, 0.1f, -0.045f), new Vector3(0.12f, 0.11f, 0.11f), Palette.Hex(0xF7D9B0));
                    Between(k, nest, ClawMesh, new Vector3(0, 0.145f, -0.08f), new Vector3(0, 0.135f, -0.14f), 0.05f, Palette.Hex(0xFF9F1C));
                    Between(k, nest, LockMesh, new Vector3(0, 0.2f, 0.01f), new Vector3(0, 0.29f, 0.06f), 0.06f, bird);
                    for (int s = -1; s <= 1; s += 2) k.Custom(nest, DotMesh, new Vector3(0.045f * s, 0.165f, -0.075f), Vector3.one * 0.03f, Ink);
                    Mushroom(k, hat, new Vector3(-0.29f, -0.01f, -0.18f), 0.15f, new Vector3(-8, 0, 12));
                    Mushroom(k, hat, new Vector3(-0.36f, -0.02f, -0.08f), 0.1f, new Vector3(0, 0, 18));
                    for (int i = 0; i < 4; i++) Between(k, hat, LockMesh, Around(28f + i * 34f, 0.4f, 0.4f, -0.05f), Around(28f + i * 34f, 0.41f, 0.41f, -0.17f - (i % 2) * 0.05f), 0.07f, robeDark);
                    return tip;
                }
                case "fire":
                {
                    var tip = new Vector3(0.21f, 0.58f, 0.13f);
                    k.Custom(hat, Sweep("GD_FireHat", new[]
                    {
                        Vector3.zero, new Vector3(0, 0.15f, 0.01f), new Vector3(0, 0.31f, 0.03f), new Vector3(0.04f, 0.45f, 0.07f), new Vector3(0.12f, 0.54f, 0.11f), tip,
                    }, 0.47f, 0.05f, 14), Vector3.zero, Vector3.one, robe);
                    k.Custom(hat, LumpMesh, new Vector3(0.18f, 0.565f, 0.125f), new Vector3(0.12f, 0.09f, 0.1f), Palette.Hex(0x33202A));
                    // A hole burnt through, still glowing at the edge.
                    Lump(k, hat, new Vector3(-0.09f, 0.23f, -0.135f), new Vector3(0.12f, 0.13f, 0.05f), orb, new Vector3(-22, 32, 0), 0.6f);
                    Lump(k, hat, new Vector3(-0.092f, 0.232f, -0.146f), new Vector3(0.09f, 0.1f, 0.05f), Palette.Hex(0x33202A), new Vector3(-22, 32, 0));
                    return tip;
                }
                default:
                {
                    var tip = new Vector3(0.66f, 0.3f, 0.05f);
                    k.Custom(hat, Sweep("GD_WindHat", new[]
                    {
                        Vector3.zero, new Vector3(0.01f, 0.14f, 0), new Vector3(0.07f, 0.27f, 0.01f), new Vector3(0.2f, 0.35f, 0.02f), new Vector3(0.37f, 0.33f, 0.03f), new Vector3(0.52f, 0.28f, 0.04f), tip,
                    }, 0.47f, 0.03f, 14), Vector3.zero, Vector3.one, robe);
                    Lump(k, hat, tip, Vector3.one * 0.1f, orb, default, 0.3f);
                    Patch(k, hat, new Vector3(0.03f, 0.18f, -0.2f), 0.11f, Palette.Hex(0xF2C94C), Linen, new Vector3(16, -6, -20));
                    return tip;
                }
            }
        }

        /// <summary>The staff and the element at the head of it. Returns the pivot the spell leaves from.</summary>
        private static Transform WizardStaff(Figure f, Transform staff, string variant, Color orb, Color trim)
        {
            var k = f.Kit;
            var wood = variant == "earth" ? Palette.Hex(0x9A6B42) : Leather;
            k.Custom(staff, Sweep("GD_CasterPole", new[]
            {
                new Vector3(0, -0.58f, 0), new Vector3(0.012f, -0.2f, 0), new Vector3(-0.01f, 0.2f, 0), new Vector3(0.008f, 0.56f, 0), new Vector3(0, 0.8f, 0),
            }, 0.066f, 0.072f, 8), Vector3.zero, Vector3.one, wood);
            for (int i = 0; i < 2; i++) k.Custom(staff, BandMesh, new Vector3(0, 0.74f - i * 0.12f, 0), new Vector3(0.1f, 0.045f, 0.1f), trim);
            var head = k.Pivot(staff, "Orb", new Vector3(0, 0.98f, 0));
            switch (variant)
            {
                case "shock":
                    // A tuning fork with a storm caught between the prongs.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        k.Custom(staff, Sweep(s < 0 ? "GD_ShockForkL" : "GD_ShockForkR", new[]
                        {
                            Vector3.zero, new Vector3(0.09f * s, 0.03f, 0), new Vector3(0.15f * s, 0.12f, 0), new Vector3(0.15f * s, 0.26f, 0), new Vector3(0.14f * s, 0.38f, 0),
                        }, 0.062f, 0.05f, 7), new Vector3(0, 0.79f, 0), Vector3.one, Palette.Hex(0xE0923A));
                        Lump(k, staff, new Vector3(0.14f * s, 1.18f, 0), Vector3.one * 0.085f, Palette.Hex(0xFFD978), default, 0.2f);
                    }

                    var storm = f.Part(staff, "Storm", head.localPosition);
                    k.Ball(storm, Vector3.zero, Vector3.one * 0.15f, orb, default, 1.1f);
                    for (int i = 0; i < 3; i++) Bolt(k, k.Pivot(storm, "Arc", Quaternion.Euler(0, 0, i * 120f) * new Vector3(0, 0.09f, -0.03f), new Vector3(0, 0, i * 120f)), orb, 0.15f);
                    f.Life.Flicker(storm, 0.25f);
                    break;
                case "earth":
                    // Roots that grew round a green stone.
                    for (int i = 0; i < 4; i++)
                    {
                        var side = Quaternion.Euler(0, i * 90f + 45f, 0);
                        k.Custom(staff, Sweep("GD_EarthRoot" + i, Bow(side * new Vector3(0.02f, 0, 0), side * new Vector3(0.21f, 0.13f, 0), side * new Vector3(0.04f, 0.33f + 0.03f * i, 0), 6), 0.066f, 0.02f, 6), new Vector3(0, 0.77f, 0), Vector3.one, wood);
                    }

                    k.Custom(staff, ShapeMeshes.Gem, head.localPosition, new Vector3(0.17f, 0.24f, 0.17f), orb, default, 0.7f);
                    for (int s = -1; s <= 1; s += 2) k.Custom(staff, LockMesh, new Vector3(0.03f * s, 0.66f, 0), new Vector3(0.09f, 0.2f, 0.03f), Palette.Hex(0x9BE564), new Vector3(0, 0, 118f * s));
                    break;
                case "fire":
                {
                    // An iron basket of coals.
                    var iron = Palette.Hex(0x4A4258);
                    k.Custom(staff, CuffMesh, new Vector3(0, 0.88f, 0), new Vector3(0.24f, 0.17f, 0.24f), iron);
                    k.Custom(staff, BandMesh, new Vector3(0, 0.965f, 0), new Vector3(0.27f, 0.05f, 0.27f), iron);
                    for (int i = 0; i < 5; i++) Lump(k, staff, Around(i * 72f, 0.07f, 0.07f, 0.98f), Vector3.one * 0.1f, i % 2 == 0 ? orb : Palette.Hex(0x7A2A24), default, i % 2 == 0 ? 0.8f : 0f);
                    var fire = f.Part(staff, "Fire", new Vector3(0, 0.98f, 0));
                    for (int i = 0; i < 4; i++)
                    {
                        k.Fade(fire, LockMesh, i == 0 ? Vector3.zero : Around(i * 120f, 0.06f, 0.06f, 0), new Vector3(0.17f, i == 0 ? 0.36f : 0.23f, 0.17f), Palette.Hex(0xFF7A1C), Palette.Hex(0xFFD84A), new Vector3(180f, 0, i * 120f == 0 ? 0 : (i - 2) * 16f), 0.8f, 1.4f);
                    }

                    f.Life.Flicker(fire, 0.2f);
                    break;
                }
                default:
                {
                    // A child's windmill, and the best conductor of wind there is.
                    var mill = f.Part(staff, "Pinwheel", head.localPosition + new Vector3(0, -0.02f, -0.07f));
                    var paper = new[] { Palette.Hex(0xFF7A8A), Palette.Hex(0xF7F4EE), Palette.Hex(0xFFD84A), Palette.Hex(0xF7F4EE) };
                    for (int i = 0; i < 8; i++)
                    {
                        var turn = Quaternion.Euler(0, 0, i * 45f);
                        k.Custom(mill, ShapeMeshes.Wedge, turn * new Vector3(0.05f, 0.145f, 0) + new Vector3(0, 0, i % 2 * 0.012f), new Vector3(0.12f, 0.22f, 0.024f), paper[i / 2 % 2 * 2 + i % 2], new Vector3(0, 0, i * 45f - 12f));
                    }

                    Lump(k, mill, new Vector3(0, 0, -0.03f), new Vector3(0.1f, 0.1f, 0.07f), orb, default, 0.4f);
                    k.Can(staff, head.localPosition + new Vector3(0, -0.02f, -0.02f), new Vector3(0.04f, 0.04f, 0.04f), Palette.Gold, new Vector3(90, 0, 0));
                    k.Custom(staff, LimbMesh, new Vector3(0, 0.98f, 0), new Vector3(0.07f, 0.2f, 0.07f), wood);
                    f.Life.Spin(mill, new Vector3(0, 0, 210));
                    break;
                }
            }

            return head;
        }

        /// <summary>A bolt of lightning, <paramref name="size"/> tall, standing on its pivot's centre.</summary>
        private static void Bolt(EnemyKit k, Transform at, Color color, float size)
        {
            Strip(k, at, new Vector3(0.12f, 0.5f, 0) * size, new Vector3(-0.17f, -0.02f, 0) * size, Vector3.back, 0.2f * size, 0.12f * size, color, 0.9f);
            Strip(k, at, new Vector3(-0.2f, 0.02f, 0) * size, new Vector3(0.2f, 0.06f, 0) * size, Vector3.back, 0.15f * size, 0.12f * size, color, 0.9f);
            Between(k, at, ClawMesh, new Vector3(0.16f, 0.1f, 0) * size, new Vector3(-0.14f, -0.56f, 0) * size, 0.24f * size, color, 0.9f, 0.5f);
        }

        private static void Mushroom(EnemyKit k, Transform on, Vector3 at, float size, Vector3 euler)
        {
            var stand = k.Pivot(on, "Mushroom", at, euler);
            Between(k, stand, DigitMesh, new Vector3(0, 0.62f * size, 0), new Vector3(0, -0.1f * size, 0), 0.42f * size, Linen);
            k.Custom(stand, DomeMesh, new Vector3(0, 0.5f * size, 0), new Vector3(1.15f, 1.1f, 1.15f) * size, Palette.Hex(0xE0483E));
            for (int i = 0; i < 4; i++) k.Custom(stand, DotMesh, Around(i * 80f - 40f, 0.42f * size, 0.42f * size, 0.79f * size), Vector3.one * (0.24f * size), Linen);
        }

        private static void Seedling(EnemyKit k, Transform at)
        {
            var leaf = Palette.Hex(0x9BE564);
            k.Custom(at, CuffMesh, new Vector3(0, 0.05f, 0), new Vector3(0.19f, 0.16f, 0.19f), Palette.Hex(0xD9784A));
            k.Custom(at, BandMesh, new Vector3(0, 0.125f, 0), new Vector3(0.215f, 0.05f, 0.215f), Palette.Hex(0xE8935F));
            k.Custom(at, DomeMesh, new Vector3(0, 0.125f, 0), new Vector3(0.18f, 0.07f, 0.18f), Palette.Hex(0x553424));
            Between(k, at, DigitMesh, new Vector3(0.01f, 0.31f, 0), new Vector3(0, 0.13f, 0), 0.036f, leaf);
            for (int s = -1; s <= 1; s += 2) k.Custom(at, LockMesh, new Vector3(0.01f, 0.29f, 0), new Vector3(0.1f, 0.17f, 0.036f), leaf, new Vector3(0, 0, 118f * s), 0.12f);
        }

        /// <summary>A pail of water, hung from the fist by its handle.</summary>
        private static void Bucket(EnemyKit k, Transform at)
        {
            var tin = Palette.Hex(0xB9C6DA);
            k.Arc(at, new Vector3(0, -0.17f, 0), new Vector2(0.13f, 0.17f), 0f, 180f, 8, new Vector2(0.024f, 0.024f), Palette.Hex(0x6B7488));
            k.Custom(at, CuffMesh, new Vector3(0, -0.29f, 0), new Vector3(0.28f, 0.25f, 0.28f), tin);
            k.Custom(at, BandMesh, new Vector3(0, -0.17f, 0), new Vector3(0.3f, 0.045f, 0.3f), Palette.Hex(0xE4EBF5));
            k.Custom(at, BandMesh, new Vector3(0, -0.34f, 0), new Vector3(0.275f, 0.036f, 0.275f), Palette.Hex(0x6B7488));
            k.Custom(at, DomeMesh, new Vector3(0, -0.175f, 0), new Vector3(0.265f, 0.06f, 0.265f), Palette.Hex(0x4FB3F0), default, 0.25f);
            for (int s = -1; s <= 1; s += 2) k.Custom(at, ClawMesh, new Vector3(0.1f * s, -0.12f, -0.06f), new Vector3(0.05f, 0.07f, 0.05f), Palette.Hex(0x8FD6FF), new Vector3(180, 0, 0), 0.25f);
        }

        // ---------- Galio's servant: worship, and light dusting ----------

        private CharacterRig Cultist(Transform parent)
        {
            var robe = Palette.Hex(0x33487A);
            var robeDark = Palette.Hex(0x1E2A44);
            var stone = Palette.Hex(0x9C97A6);
            var stoneDark = Palette.Hex(0x6B6678);
            var rope = Palette.Hex(0xE8C98A);
            var night = Palette.Hex(0x120E1C);
            var f = Begin(parent, "Servant");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.05f, 0));
            rig.body = body;
            k.Custom(body, Cloth("GD_ServantRobe", new[]
            {
                new Vector2(0.56f, 0f), new Vector2(0.5f, 0.2f), new Vector2(0.42f, 0.48f), new Vector2(0.36f, 0.72f), new Vector2(0.37f, 0.94f), new Vector2(0.28f, 1.12f), new Vector2(0.13f, 1.25f),
            }, 35, 7, 0.1f, 0.05f), Vector3.zero, new Vector3(1f, 1f, 0.94f), robe);
            for (int s = -1; s <= 1; s += 2) k.Custom(body, DomeMesh, new Vector3(0.14f * s, -0.045f, -0.48f), new Vector3(0.19f, 0.2f, 0.28f), LeatherDark);
            // A tabard with his mark on it, a rope belt, a yoke of worked stone like the gate's own.
            k.Block(body, new Vector3(0, 0.84f, -0.355f), new Vector3(0.33f, 0.36f, 0.045f), robeDark, new Vector3(-2, 0, 0), 0f, 0.014f);
            k.Block(body, new Vector3(0, 0.38f, -0.44f), new Vector3(0.3f, 0.56f, 0.045f), robeDark, new Vector3(16, 0, 0), 0f, 0.014f);
            k.Box(body, new Vector3(0, 0.15f, -0.512f), new Vector3(0.31f, 0.05f, 0.05f), Palette.GalioGlow, new Vector3(16, 0, 0), 0.25f);
            for (int i = 0; i < 2; i++) k.Custom(body, BandMesh, new Vector3(0, 0.62f + i * 0.055f, -0.01f), new Vector3(0.8f, 0.06f, 0.78f), i == 0 ? rope : Palette.Hex(0xBF9A5E), new Vector3(0, 0, i * 3 - 1));
            for (int s = 0; s < 2; s++) Between(k, body, DigitMesh, new Vector3(0.17f + s * 0.05f, 0.62f, -0.385f), new Vector3(0.18f + s * 0.09f, 0.32f + s * 0.06f, -0.46f), 0.05f, rope);
            GateMark(body, new Vector3(0, 0.85f, -0.395f), 0.26f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(body, new Vector3(0.34f * s, 1.13f, 0), new Vector3(0.33f, 0.2f, 0.46f), stone, new Vector3(0, 0, -17f * s), 0f, 0.05f);
                k.Block(body, new Vector3(0.44f * s, 1.02f, 0), new Vector3(0.19f, 0.16f, 0.4f), stoneDark, new Vector3(0, 0, -30f * s), 0f, 0.04f);
                k.Box(body, new Vector3(0.35f * s, 1.17f, -0.234f), new Vector3(0.05f, 0.09f, 0.02f), Palette.GalioGlow, new Vector3(0, 0, -17f * s), 0.7f);
                k.Block(body, new Vector3(0.13f * s, 1.11f, -0.235f), new Vector3(0.24f, 0.11f, 0.12f), stoneDark, new Vector3(0, -8f * s, 20f * s), 0f, 0.03f);
            }

            var head = f.Part(body, "Head", new Vector3(0, 1.4f, 0));
            rig.head = head;
            k.Custom(head, HeroShapes.Shell("GD_ServantHood", new[]
            {
                new Vector2(0.27f, -0.24f), new Vector2(0.31f, -0.08f), new Vector2(0.315f, 0.08f), new Vector2(0.27f, 0.22f), new Vector2(0.16f, 0.33f), new Vector2(0.02f, 0.37f),
            }, 140f, 0.036f, 18), Vector3.zero, Vector3.one, robe, new Vector3(0, 180, 0));
            Lump(k, head, new Vector3(0, 0.02f, 0.02f), new Vector3(0.52f, 0.54f, 0.48f), night);
            k.Arc(head, new Vector3(0, 0.02f, -0.13f), new Vector2(0.24f, 0.29f), -50f, 230f, 14, new Vector2(0.066f, 0.08f), Palette.Hex(0x5470B0));
            Lights(f, head, new Vector3(0, 0.03f, -0.21f), 0.092f, new Vector3(0.115f, 0.085f, 0.05f), Palette.Hex(0xFFA63A), 1.4f, 10f);
            // Two ember freckles and a polite smile in the dark.
            k.Arc(head, new Vector3(0, -0.06f, -0.21f), new Vector2(0.07f, 0.045f), 200f, 340f, 5, new Vector2(0.018f, 0.018f), Palette.Hex(0xFFA63A), default, 0.8f);
            // The candle on his hood has been there long enough to run.
            var wax = Palette.Hex(0xF7EFD8);
            k.Custom(head, DomeMesh, new Vector3(0, 0.325f, 0.0f), new Vector3(0.27f, 0.14f, 0.27f), wax);
            for (int i = 0; i < 5; i++) Between(k, head, DigitMesh, Around(i * 72f - 20f, 0.1f, 0.1f, 0.375f), Around(i * 72f - 20f, 0.19f, 0.19f, 0.27f - (i % 2) * 0.05f), 0.062f, wax);
            k.Custom(head, CuffMesh, new Vector3(0, 0.45f, 0), new Vector3(0.14f, 0.2f, 0.14f), wax, new Vector3(180, 0, 0));
            k.Box(head, new Vector3(0, 0.565f, 0), new Vector3(0.016f, 0.05f, 0.016f), Ink);
            var flame = f.Part(head, "Flame", new Vector3(0, 0.575f, 0));
            k.Fade(flame, LockMesh, Vector3.zero, new Vector3(0.1f, 0.19f, 0.1f), Palette.Hex(0xFF8A2A), Palette.Hex(0xFFE27A), new Vector3(180, 0, 0), 0.9f, 1.4f);
            f.Life.Flicker(flame, 0.2f);

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = f.Part(body, "Arm", new Vector3(0.32f * side, 1.06f, 0), side > 0 ? new Vector3(46, 0, 24) : Vector3.zero);
                Between(k, arm, BellMesh, new Vector3(0, 0.05f, 0), new Vector3(0, -0.43f, 0), 0.33f, robe);
                k.Custom(arm, BandMesh, new Vector3(0, -0.385f, 0), new Vector3(0.335f, 0.045f, 0.335f), rope);
                var hand = k.Pivot(arm, "Hand", new Vector3(0, -0.47f, 0));
                if (side < 0)
                {
                    // An ember from the gate, carried in the open hand.
                    Hand(k, hand, side, 0.17f, stone, stoneDark, 0f, -4f);
                    Lump(k, hand, new Vector3(0, -0.13f, -0.14f), new Vector3(0.19f, 0.19f, 0.19f), Palette.GalioGlow, default, 0.9f);
                    for (int i = 0; i < 3; i++) Between(k, hand, LockMesh, new Vector3(0.05f * (i - 1), -0.13f, -0.16f), new Vector3(0.08f * (i - 1), -0.02f + 0.02f * i, -0.4f + Mathf.Abs(i - 1) * 0.09f), 0.12f, Palette.Hex(0xFFC24A), 1.1f);
                    rig.weaponArm = arm;
                    continue;
                }

                // Somebody has to keep the gate clean.
                Fist(k, hand, side, 0.155f, stone, stoneDark);
                var duster = k.Pivot(hand, "Duster", Vector3.zero, new Vector3(-64, 0, -16));
                Between(k, duster, DigitMesh, new Vector3(0, 0.26f, 0), new Vector3(0, -0.16f, 0), 0.05f, Palette.Wood);
                k.Custom(duster, BandMesh, new Vector3(0, 0.26f, 0), new Vector3(0.1f, 0.07f, 0.1f), Brass);
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 40f;
                    float lift = i % 2 == 0 ? 0.5f : 0.38f;
                    Between(k, duster, LockMesh, Around(a, 0.03f, 0.03f, 0.28f), Around(a, 0.17f, 0.17f, lift), 0.13f, i % 3 == 0 ? Palette.Hex(0xFF9EC0) : i % 3 == 1 ? Palette.Hex(0xF7F4EE) : Palette.Hex(0xE86A9A));
                }

                Between(k, duster, LockMesh, new Vector3(0, 0.28f, 0), new Vector3(0, 0.6f, 0), 0.17f, Palette.Hex(0xFF9EC0));
                rig.offArm = arm;
            }

            rig.weaponTip = k.Pivot(rig.weaponArm, "Tip", new Vector3(0, -0.6f, -0.16f));
            rig.weaponRest = new Vector3(66, 0, -24);
            rig.weaponRaised = new Vector3(140, 0, -34);
            rig.weaponStruck = new Vector3(84, 0, 8);
            Halo(f, rig.weaponArm, new Vector3(0, -0.6f, -0.2f), 0.95f, new Color(1f, 0.5f, 0.14f, 0.42f), 0.22f, 1.1f);
            rig.bobSpeed = 1.6f;
            rig.lookAround = 5f;
            return Finish(f, 0.55f, new Vector3(0, 1.15f, 0));
        }

        // ---------- Monk: perfect balance, one enormous fist ----------

        private CharacterRig Monk(Transform parent)
        {
            var robe = Palette.Hex(0xF79A32);
            var robeDark = Palette.Hex(0xC96A1C);
            var red = Palette.Hex(0xC9303A);
            var redDark = Palette.Hex(0x8A1F30);
            var bead = Palette.Hex(0x8A4A34);
            var skin = SkinWarm;
            var skinShade = SkinWarmShade;
            var f = Begin(parent, "Monk");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.7f, 0));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.06f, 0), new Vector3(0.68f, 0.78f, 0.5f), skin);
            k.Ball(body, new Vector3(0, 0.16f, -0.05f), new Vector3(0.6f, 0.46f, 0.5f), robe);
            // The robe leaves one shoulder bare and runs into a wide skirt.
            for (int i = 0; i < 4; i++)
            {
                Strip(k, body, new Vector3(-0.27f + i * 0.045f, 0.17f - i * 0.02f, -0.235f + i * -0.012f), new Vector3(0.13f + i * 0.06f, 0.66f - i * 0.045f, -0.13f - i * 0.02f), new Vector3(-0.1f, 0.25f, -1f), 0.13f, 0.06f, i % 2 == 0 ? robe : robeDark);
            }

            k.Ball(body, new Vector3(0.27f, 0.54f, 0), new Vector3(0.3f, 0.28f, 0.42f), robe);
            k.Custom(body, Cloth("GD_MonkSkirt", new[] { new Vector2(0.6f, -0.4f), new Vector2(0.53f, -0.2f), new Vector2(0.45f, 0.08f) }, 28, 7, 0.09f), Vector3.zero, new Vector3(0.78f, 1f, 0.62f), robe);
            k.Custom(body, BandMesh, new Vector3(0, 0.06f, 0), new Vector3(0.67f, 0.16f, 0.53f), red, new Vector3(0, 0, -3));
            k.Custom(body, BandMesh, new Vector3(0, 0.06f, 0), new Vector3(0.685f, 0.036f, 0.545f), redDark, new Vector3(0, 0, 3));
            Lump(k, body, new Vector3(0.17f, 0.05f, -0.25f), new Vector3(0.14f, 0.13f, 0.1f), red);
            var sash = f.Hang(body, "Sash", new Vector3(0.18f, 0.01f, -0.28f), 6f, 0.8f, 0.6f, new Vector3(10, 0, 6));
            for (int s = -1; s <= 1; s += 2) k.Box(sash, new Vector3(0.045f * s, -0.18f + 0.03f * s, -0.006f * s), new Vector3(0.09f, 0.36f, 0.024f), s < 0 ? red : redDark, new Vector3(0, 0, 6f * s));
            // Beads the size of plums.
            for (int i = 0; i < 13; i++)
            {
                float a = -150f + i * 25f;
                float front = Mathf.Cos(a * Mathf.Deg2Rad);
                Lump(k, body, Around(a, 0.285f, 0.305f, 0.645f - 0.19f * Mathf.Max(0f, front)), Vector3.one * (i == 6 ? 0.155f : 0.12f), i == 6 ? Palette.Gold : bead, default, i == 6 ? 0.1f : 0f);
            }

            var head = f.Part(body, "Head", new Vector3(0, 0.86f, -0.01f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.08f, 0), new Vector3(0.5f, 0.5f, 0.47f), skin);
            for (int s = -1; s <= 1; s += 2)
            {
                // Eyes closed, long ears, a smile. He has already forgiven you.
                k.Arc(head, new Vector3(0.105f * s, 0.105f, -0.228f), new Vector2(0.055f, 0.045f), 195f, 345f, 6, new Vector2(0.024f, 0.024f), Ink, new Vector3(0, -20f * s, 0));
                k.Arc(head, new Vector3(0.11f * s, 0.17f, -0.215f), new Vector2(0.07f, 0.05f), 25f, 155f, 5, new Vector2(0.026f, 0.03f), Palette.Hex(0x6B4030), new Vector3(0, -20f * s, 0));
                Lump(k, head, new Vector3(0.25f * s, 0.03f, 0.02f), new Vector3(0.08f, 0.25f, 0.11f), skinShade);
                k.Custom(head, DotMesh, new Vector3(0.262f * s, -0.075f, 0.01f), Vector3.one * 0.055f, Palette.Gold, default, 0.1f);
                Lump(k, head, new Vector3(0.155f * s, 0.01f, -0.19f), new Vector3(0.12f, 0.08f, 0.06f), Palette.Hex(0xE58AA0), new Vector3(0, -34f * s, 0));
            }

            Lump(k, head, new Vector3(0, 0.045f, -0.24f), new Vector3(0.1f, 0.09f, 0.09f), skinShade);
            k.Arc(head, new Vector3(0, -0.035f, -0.222f), new Vector2(0.08f, 0.05f), 200f, 340f, 6, new Vector2(0.022f, 0.022f), Palette.Hex(0x8A3B2A));
            k.Custom(head, DotMesh, new Vector3(0, 0.225f, -0.19f), Vector3.one * 0.05f, red);
            // A cup of tea on his head. It has not spilled in nine years.
            var cup = k.Pivot(head, "Cup", new Vector3(0, 0.325f, 0));
            k.Custom(cup, DomeMesh, new Vector3(0, 0.0f, 0), new Vector3(0.27f, 0.045f, 0.27f), Palette.Hex(0xF7F4EE));
            k.Custom(cup, CuffMesh, new Vector3(0, 0.09f, 0), new Vector3(0.19f, 0.15f, 0.19f), Palette.Hex(0xF7F4EE));
            k.Custom(cup, BandMesh, new Vector3(0, 0.1f, 0), new Vector3(0.195f, 0.036f, 0.195f), Palette.Hex(0x3F7FD0));
            k.Custom(cup, DomeMesh, new Vector3(0, 0.145f, 0), new Vector3(0.17f, 0.036f, 0.17f), Palette.Hex(0x9BC04A));
            k.Arc(cup, new Vector3(0.1f, 0.09f, 0), new Vector2(0.05f, 0.045f), -90f, 90f, 6, new Vector2(0.022f, 0.022f), Palette.Hex(0xF7F4EE));
            var steam = f.Part(cup, "Steam", new Vector3(0, 0.17f, 0));
            k.Custom(steam, Sweep("GD_MonkSteam", new[] { Vector3.zero, new Vector3(0.036f, 0.07f, 0), new Vector3(-0.02f, 0.15f, 0), new Vector3(0.024f, 0.23f, 0), new Vector3(0f, 0.3f, 0) }, 0.05f, 0f, 6), Vector3.zero, Vector3.one, Color.white, default, 0.25f);
            f.Life.Swing(steam, new Vector3(0, 60, 6), 0.4f);

            // The argument: a fist wrapped until it no longer fits through doors.
            var arm = f.Part(body, "Arm", new Vector3(-0.38f, 0.56f, 0));
            rig.weaponArm = arm;
            Lump(k, arm, Vector3.zero, new Vector3(0.25f, 0.24f, 0.25f), skin);
            Between(k, arm, LimbMesh, Vector3.zero, new Vector3(0, -0.32f, 0), 0.2f, skin);
            Bandage(k, arm, -0.18f, -0.32f, 0.21f, 3, Linen, LinenShade, -1);
            var fist = k.Pivot(arm, "Hand", new Vector3(0, -0.5f, 0));
            k.Ball(fist, new Vector3(0, 0.01f, 0), new Vector3(0.5f, 0.46f, 0.49f), Linen);
            for (int i = 0; i < 4; i++)
            {
                // Four bare knuckles along the front edge; the rest is bandage.
                Lump(k, fist, new Vector3((i - 1.5f) * 0.094f, -0.135f, -0.135f + 0.012f * Mathf.Abs(i - 1.5f)), new Vector3(0.115f, 0.16f, 0.17f), i % 2 == 0 ? skin : skinShade);
            }

            Between(k, fist, DigitMesh, new Vector3(0.21f, 0.05f, 0.0f), new Vector3(0.03f, 0.03f, -0.245f), 0.14f, skin);
            for (int i = 0; i < 3; i++) k.Custom(fist, BandMesh, new Vector3(0, 0.15f - i * 0.075f, 0), new Vector3(1f, 0f, 0.98f) * (i == 0 ? 0.445f : i == 1 ? 0.515f : 0.535f) + new Vector3(0, 0.07f, 0), i == 1 ? red : LinenShade, new Vector3(6 - i * 5, 0, 8 - i * 7));
            rig.weaponTip = k.Pivot(fist, "Tip", new Vector3(0, -0.2f, 0));
            rig.weaponRest = new Vector3(38, 0, -20);
            rig.weaponRaised = new Vector3(-28, 0, -52);
            rig.weaponStruck = new Vector3(85, 0, 0);

            // The other hand is still bowing.
            arm = f.Part(body, "Arm", new Vector3(0.36f, 0.54f, -0.02f), new Vector3(34, 0, -14));
            rig.offArm = arm;
            Between(k, arm, BellMesh, new Vector3(0, 0.04f, 0), new Vector3(0, -0.3f, 0), 0.3f, robe);
            Between(k, arm, LimbMesh, new Vector3(0, -0.24f, 0), new Vector3(-0.17f, -0.27f, -0.18f), 0.14f, skin);
            var palm = k.Pivot(arm, "Hand", new Vector3(-0.17f, -0.27f, -0.18f), new Vector3(150, 90, 0));
            Hand(k, palm, 1, 0.15f, skin, skin, 0f, 0f, 4);

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = f.Part(f.Root, "Leg", new Vector3(0.15f * side, 0.7f, 0));
                Between(k, leg, LimbMesh, new Vector3(0, -0.2f, 0), new Vector3(0, -0.62f, 0), 0.19f, skin);
                BareFoot(k, leg, -0.665f, side, 0.19f, 0.32f, skin, skinShade);
                k.Custom(leg, BandMesh, new Vector3(0, -0.68f, -0.064f), new Vector3(0.23f, 0.04f, 0.36f), LeatherDark);
                for (int s = -1; s <= 1; s += 2) Strip(k, leg, new Vector3(0.095f * s, -0.62f, -0.06f), new Vector3(0, -0.585f, -0.17f), Vector3.up, 0.036f, 0.024f, LeatherDark);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            rig.bobSpeed = 1.1f;
            return Finish(f, 0.55f, new Vector3(0, 1.15f, 0));
        }
    }
}
