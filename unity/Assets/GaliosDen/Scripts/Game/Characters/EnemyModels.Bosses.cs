using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Three of the den's bosses, built like the rest of the code-built cast
    /// (Galio has his own builder, the First Keeper its own file): the
    /// Hexmother, two tapered cones and a crescent staff; the Bone Colossus, a
    /// stack of separate rib bars on rounded bone legs; and the Shade Knight,
    /// compact, a dark round helm with amber eyes. Each is modelled at a
    /// person's scale and grown to its boss size by the build, which also sets
    /// the timing ring's size, so the fight spacing is what it was.
    /// <see cref="CastBuilder.Enemy"/> routes the boss kinds here.
    /// </summary>
    public sealed partial class EnemyModels
    {
        public const float HexmotherScale = 1.55f;
        public const float ColossusScale = 1.8f;
        public const float ShadeKnightScale = 1.4f;

        private static readonly Color HexViolet = Palette.Hex(0x713B78);
        private static readonly Color HexVioletDark = Palette.Hex(0x4E2756);
        private static readonly Color HexScarf = Palette.Hex(0xF1CE9D);
        private static readonly Color ColossusBone = Palette.Hex(0xDEC3BB);
        private static readonly Color ColossusBoneShade = Palette.Hex(0xC1A49C);
        private static readonly Color BossJoints = Palette.Hex(0x493D50);
        private static readonly Color ShadeArmour = Palette.Hex(0x282238);
        private static readonly Color Danger = Palette.Hex(0xBD3650);

        // ---------- The Hexmother: two tapered cones, a bent hat, a crescent staff ----------

        private static Mesh HexRobeMesh => ShapeMeshes.Lathe("GD_HexRobe", new[]
        {
            new Vector2(0.5f, 0f), new Vector2(0.47f, 0.1f), new Vector2(0.34f, 0.6f), new Vector2(0.22f, 1.05f),
            new Vector2(0.15f, 1.28f), new Vector2(0f, 1.32f),
        }, 10, true);

        private static Mesh HexHatMesh => ShapeMeshes.Lathe("GD_HexHat", new[]
        {
            new Vector2(0.27f, 0f), new Vector2(0.2f, 0.25f), new Vector2(0.11f, 0.5f), new Vector2(0.05f, 0.68f), new Vector2(0f, 0.7f),
        }, 10, true);

        private static Mesh HexHatTipMesh => ShapeMeshes.Lathe("GD_HexHatTip", new[]
        {
            new Vector2(0.065f, 0f), new Vector2(0.04f, 0.14f), new Vector2(0f, 0.28f),
        }, 8, true);

        /// <summary>The Hexmother: a robe cone, a hat cone bent at the tip with an ivory bead, a crescent staff held clear of the robe.</summary>
        public CharacterRig Hexmother(Transform parent)
        {
            var f = Begin(parent, "Hexmother");
            var k = f.Kit;
            var rig = f.Rig;
            var skin = Hex(0xF2C9A6);
            var skinShade = Hex(0xD9A584);
            var hand = Hex(0xB58AD8);
            var bead = Hex(0x8E4FBF);
            var orb = Hex(0xC59BFF);
            var wood = Hex(0x6B4A2E);
            var gold = Hex(0xE8AA43);
            var ivory = Hex(0xF4E6CC);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.02f, 0));
            rig.body = body;
            k.Custom(body, HexRobeMesh, Vector3.zero, new Vector3(1f, 1f, 0.92f), HexViolet);
            k.Can(body, new Vector3(0, 0.035f, 0), new Vector3(1.0f, 0.03f, 0.93f), HexVioletDark);
            k.Ball(body, new Vector3(0, 1.17f, 0), new Vector3(0.5f, 0.22f, 0.4f), HexViolet);
            // The long scarf: wrapped at the neck, both ends down the front of the robe.
            k.Ring(body, new Vector3(0, 1.24f, 0), new Vector3(0.4f, 0.42f, 0.38f), HexScarf);
            k.Box(body, new Vector3(-0.055f, 0.88f, -0.245f), new Vector3(0.1f, 0.68f, 0.03f), HexScarf, new Vector3(14, 0, 2));
            k.Box(body, new Vector3(0.065f, 0.93f, -0.235f), new Vector3(0.1f, 0.56f, 0.03f), Hex(0xE2BC88), new Vector3(14, 0, -3));

            var head = Part(f, body, "Head", new Vector3(0, 1.44f, -0.02f));
            rig.head = head;
            k.Ball(head, Vector3.zero, new Vector3(0.36f, 0.38f, 0.34f), skin);
            k.Cone(head, new Vector3(0, -0.03f, -0.2f), new Vector3(0.07f, 0.2f, 0.08f), skinShade, new Vector3(-112, 0, 0));
            CartoonEyes(f, head, new Vector3(0, 0.04f, -0.15f), 0.075f, 0.1f, Hex(0x5A3A7A));
            k.Box(head, new Vector3(0, -0.11f, -0.16f), new Vector3(0.1f, 0.018f, 0.02f), Hex(0x6A4050));

            // The hat: a wide brim, a band, the cone, and a tip that bends off on its own pivot.
            k.Can(head, new Vector3(0, 0.15f, 0), new Vector3(0.86f, 0.025f, 0.86f), HexViolet);
            k.Can(head, new Vector3(0, 0.2f, 0), new Vector3(0.43f, 0.05f, 0.43f), HexVioletDark);
            var hatTurn = Quaternion.Euler(-6, 0, 4);
            k.Custom(head, HexHatMesh, new Vector3(0, 0.17f, 0), Vector3.one, HexViolet, hatTurn.eulerAngles);
            var tip = Part(f, head, "HatTip", new Vector3(0, 0.17f, 0) + hatTurn * new Vector3(0, 0.66f, 0));
            var bend = Quaternion.Euler(24, 0, -28);
            k.Custom(tip, HexHatTipMesh, Vector3.zero, Vector3.one, HexViolet, bend.eulerAngles);
            k.Ball(tip, bend * new Vector3(0, 0.29f, 0), Vector3.one * 0.1f, ivory);
            rig.wobblers.Add(tip);

            // The staff hand reaches out to the side, so the crescent staff stands clear of the robe.
            var staffArm = Arm(f, body, "StaffArm", new Vector3(-0.29f, 1.12f, 0), HexViolet, 0.13f, 0.24f, new Vector3(0, 0, -20));
            rig.weaponArm = staffArm;
            rig.weaponRest = new Vector3(0, 0, -20);
            rig.weaponRaised = new Vector3(-120, 0, -14);
            rig.weaponStruck = new Vector3(45, 0, -20);
            k.Cone(staffArm, new Vector3(0, -0.36f, 0), new Vector3(0.22f, 0.26f, 0.22f), HexViolet);
            k.Ball(staffArm, new Vector3(0, -0.52f, 0), Vector3.one * 0.12f, hand);
            var staff = Pivot(f, staffArm, "Staff", new Vector3(0, -0.52f, -0.02f), new Vector3(0, 0, 20));
            // The staff stands on the floor; two oversized beads sit below the crescent.
            k.Can(staff, new Vector3(0, 0.3f, 0), new Vector3(0.055f, 0.94f, 0.055f), wood);
            k.Ball(staff, new Vector3(0, 0.6f, 0), Vector3.one * 0.21f, bead, emission: 0.35f);
            k.Ball(staff, new Vector3(0, 0.82f, 0), Vector3.one * 0.19f, bead, emission: 0.35f);
            k.Arc(staff, new Vector3(0.03f, 1.38f, 0), new Vector2(0.15f, 0.17f), 70f, 300f, 9, new Vector2(0.055f, 0.05f), gold, default, 0.3f);
            k.Ball(staff, new Vector3(0.05f, 1.38f, 0), Vector3.one * 0.13f, orb, emission: 2f);
            Halo(f, staff, new Vector3(0.05f, 1.38f, -0.06f), 0.6f, new Color(0.75f, 0.5f, 1f, 0.45f), 0.25f, 0.8f);
            rig.castOrigin = Anchor(f, staff, "Orb", new Vector3(0.05f, 1.38f, 0));
            rig.weaponTip = rig.castOrigin;

            var hexArm = Arm(f, body, "HexArm", new Vector3(0.27f, 1.12f, 0), HexViolet, 0.13f, 0.24f, new Vector3(24, 0, 14));
            rig.offArm = hexArm;
            k.Cone(hexArm, new Vector3(0, -0.36f, 0), new Vector3(0.22f, 0.26f, 0.22f), HexViolet);
            k.Ball(hexArm, new Vector3(0, -0.52f, 0), Vector3.one * 0.12f, hand);
            k.Ball(hexArm, new Vector3(0, -0.6f, -0.06f), Vector3.one * 0.08f, orb, emission: 2.2f);

            rig.bobSpeed = 1.0f;
            rig.ringScale = 1.3f;
            return Finish(f, 0.6f, new Vector3(0, 1.15f, 0), HexmotherScale);
        }

        // ---------- The Bone Colossus: separate rib bars, a square spine, rounded bone legs ----------

        /// <summary>The Bone Colossus: a wide stack of rib bars with air between them, a soul-light behind them as the weak spot.</summary>
        public CharacterRig BoneColossus(Transform parent)
        {
            var f = Begin(parent, "BoneColossus");
            var k = f.Kit;
            var rig = f.Rig;
            var eye = Hex(0xE8344A);

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(0.17f * side, 0.74f, 0));
                k.Pill(leg, new Vector3(0, -0.17f, 0), new Vector3(0.23f, 0.19f, 0.23f), ColossusBone);
                k.Ball(leg, new Vector3(0, -0.37f, 0), new Vector3(0.19f, 0.14f, 0.19f), ColossusBoneShade);
                k.Pill(leg, new Vector3(0, -0.53f, 0), new Vector3(0.22f, 0.17f, 0.22f), ColossusBone);
                k.Box(leg, new Vector3(0, -0.69f, -0.04f), new Vector3(0.24f, 0.1f, 0.32f), BossJoints);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            // A pelvis with rounded hip joints, on the root so the legs swing beneath it.
            k.Box(f.Root, new Vector3(0, 0.8f, 0), new Vector3(0.46f, 0.14f, 0.24f), ColossusBone);
            for (int s = -1; s <= 1; s += 2) k.Ball(f.Root, new Vector3(0.17f * s, 0.76f, 0), new Vector3(0.2f, 0.18f, 0.2f), ColossusBoneShade);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.86f, 0));
            rig.body = body;
            // A square spine up the back, one block per vertebra.
            for (int i = 0; i < 6; i++)
            {
                k.Box(body, new Vector3(0, 0.04f + i * 0.12f, 0.12f), new Vector3(0.13f, 0.09f, 0.13f), i % 2 == 0 ? ColossusBone : ColossusBoneShade);
            }

            // Four wide rib bars, each its own piece, the background showing between them.
            for (int i = 0; i < 4; i++)
            {
                float y = 0.17f + i * 0.13f;
                k.Box(body, new Vector3(0, y, -0.02f), new Vector3(i == 3 ? 0.68f : 0.62f, 0.085f, 0.3f), ColossusBone);
            }

            k.Box(body, new Vector3(0, 0.66f, 0.02f), new Vector3(0.8f, 0.1f, 0.3f), ColossusBoneShade);
            k.Box(body, new Vector3(0, 0.75f, 0.02f), new Vector3(0.14f, 0.1f, 0.14f), ColossusBoneShade);

            // The weak spot: a red soul-light caged behind the ribs.
            var soul = Part(f, body, "Soul", new Vector3(0, 0.36f, 0.02f));
            k.Ball(soul, Vector3.zero, Vector3.one * 0.17f, Danger, emission: 1.8f);
            f.Life.Pulse(soul, 0.15f, 0.9f);
            rig.weakSpot = soul;

            var head = Part(f, body, "Head", new Vector3(0, 0.82f, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.48f, 0.46f), ColossusBone);
            k.Box(head, new Vector3(0, -0.01f, -0.05f), new Vector3(0.3f, 0.14f, 0.26f), ColossusBone);
            k.Box(head, new Vector3(0, -0.04f, -0.185f), new Vector3(0.2f, 0.014f, 0.02f), BossJoints);
            k.Custom(head, ShapeMeshes.Wedge, new Vector3(0, 0.1f, -0.225f), new Vector3(0.07f, 0.06f, 0.02f), BossJoints, new Vector3(0, 0, 180));
            // Recessed sockets, each with a red pin of light set back inside it.
            for (int s = -1; s <= 1; s += 2) k.Ball(head, new Vector3(0.11f * s, 0.21f, -0.17f), new Vector3(0.16f, 0.16f, 0.1f), BossJoints);
            GlowEyes(f, head, new Vector3(0, 0.21f, -0.215f), 0.11f, new Vector3(0.075f, 0.075f, 0.03f), eye, 1.6f);

            // Heavy block arms hanging clear of the ribs.
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Part(f, body, side < 0 ? "RightArm" : "LeftArm", new Vector3(0.5f * side, 0.62f, 0));
                k.Ball(arm, Vector3.zero, new Vector3(0.26f, 0.22f, 0.28f), ColossusBoneShade);
                k.Box(arm, new Vector3(0, -0.2f, 0), new Vector3(0.2f, 0.34f, 0.22f), ColossusBone);
                k.Ball(arm, new Vector3(0, -0.4f, 0), Vector3.one * 0.15f, ColossusBoneShade);
                k.Box(arm, new Vector3(0, -0.62f, 0), new Vector3(0.26f, 0.42f, 0.28f), ColossusBone);
                k.Box(arm, new Vector3(0, -0.87f, -0.02f), new Vector3(0.24f, 0.1f, 0.26f), BossJoints);
                if (side < 0)
                {
                    rig.weaponArm = arm;
                    rig.weaponTip = Anchor(f, arm, "Tip", new Vector3(0, -0.92f, 0));
                }
                else
                {
                    rig.offArm = arm;
                }
            }

            rig.bobSpeed = 1.4f;
            rig.breathRate = 0.3f;
            rig.breathDepth = 0.02f;
            rig.ringScale = 1.35f;
            return Finish(f, 0.6f, new Vector3(0, 1.2f, 0), ColossusScale);
        }

        // ---------- The Shade Knight: compact, a dark round helm, amber eyes, a short plume ----------

        /// <summary>The Shade Knight: a compact dark knight, amber eyes in an unbroken helm, a sword held level across the belt.</summary>
        public CharacterRig ShadeKnight(Transform parent)
        {
            var f = Begin(parent, "ShadeKnight");
            var k = f.Kit;
            var rig = f.Rig;
            var plate = Hex(0x3A3150);
            var dark = Hex(0x18141F);
            var helm = Hex(0x1C1828);
            var amber = Hex(0xFFB43A);
            var gold = Hex(0xD9A23A);
            var blade = Hex(0xC24A58);

            Legs(f, 0.5f, 0.14f, 0.18f, Hex(0x5A3A30), Hex(0x2A2130), dark);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.5f, 0));
            rig.body = body;
            k.Box(body, new Vector3(0, 0.32f, 0), new Vector3(0.54f, 0.52f, 0.38f), ShadeArmour);
            k.Box(body, new Vector3(0, 0.42f, -0.195f), new Vector3(0.03f, 0.28f, 0.02f), plate);
            k.Box(body, new Vector3(0, 0.05f, 0), new Vector3(0.58f, 0.08f, 0.42f), dark);
            k.Box(body, new Vector3(0, 0.05f, -0.215f), new Vector3(0.1f, 0.07f, 0.02f), gold, emission: 0.2f);
            k.Box(body, new Vector3(0, -0.06f, 0), new Vector3(0.52f, 0.16f, 0.38f), Hex(0x221C2E));
            // Square shoulder pads, each with a dark lower trim.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(body, new Vector3(0.33f * s, 0.55f, 0), new Vector3(0.22f, 0.17f, 0.38f), plate);
                k.Box(body, new Vector3(0.34f * s, 0.455f, 0), new Vector3(0.23f, 0.04f, 0.39f), dark);
            }

            // One unbroken dark helm; only the amber eyes show.
            var head = Part(f, body, "Head", new Vector3(0, 0.8f, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.1f, 0), new Vector3(0.5f, 0.5f, 0.5f), helm);
            k.Ring(head, new Vector3(0, -0.1f, 0), new Vector3(0.44f, 0.2f, 0.44f), dark);
            GlowEyes(f, head, new Vector3(0, 0.1f, -0.235f), 0.1f, new Vector3(0.1f, 0.045f, 0.03f), amber, 1.3f, new Vector3(0, 0, -12));
            // The danger plume: upright, then a short bend back.
            var plume = Part(f, head, "Plume", new Vector3(0, 0.35f, 0.02f));
            k.Box(plume, new Vector3(0, -0.01f, 0), new Vector3(0.07f, 0.05f, 0.12f), gold, emission: 0.2f);
            k.Pill(plume, new Vector3(0, 0.09f, 0), new Vector3(0.08f, 0.1f, 0.12f), Danger);
            k.Pill(plume, new Vector3(0, 0.19f, 0.07f), new Vector3(0.07f, 0.09f, 0.1f), Danger, new Vector3(50, 0, 0));
            rig.wobblers.Add(plume);

            // The sword hand rests at the belt, the blade held level across the front.
            var swordArm = Arm(f, body, "SwordArm", new Vector3(0.34f, 0.48f, 0), ShadeArmour, 0.15f, 0.2f);
            rig.weaponArm = swordArm;
            k.Ball(swordArm, new Vector3(0, -0.42f, 0), Vector3.one * 0.15f, dark);
            var sword = Pivot(f, swordArm, "Sword", new Vector3(0, -0.44f, -0.02f));
            k.Can(sword, new Vector3(0.07f, 0, 0), new Vector3(0.045f, 0.08f, 0.045f), Hex(0x3A2A22), new Vector3(0, 0, 90));
            k.Ball(sword, new Vector3(0.16f, 0, 0), Vector3.one * 0.07f, gold, emission: 0.2f);
            k.Box(sword, new Vector3(-0.03f, 0, 0), new Vector3(0.05f, 0.05f, 0.24f), gold, emission: 0.2f);
            k.Box(sword, new Vector3(-0.38f, 0, 0), new Vector3(0.64f, 0.07f, 0.025f), blade, emission: 0.25f);
            k.Custom(sword, ShapeMeshes.Wedge, new Vector3(-0.74f, 0, 0), new Vector3(0.07f, 0.1f, 0.025f), blade, new Vector3(0, 0, 90), 0.25f);
            rig.weaponTip = Anchor(f, sword, "Tip", new Vector3(-0.78f, 0, 0));
            rig.weaponRest = new Vector3(38, 0, 0);

            var offArm = Arm(f, body, "OffArm", new Vector3(-0.34f, 0.48f, 0), ShadeArmour, 0.15f, 0.2f, new Vector3(6, 0, 0));
            rig.offArm = offArm;
            k.Ball(offArm, new Vector3(0, -0.42f, 0), Vector3.one * 0.15f, dark);

            rig.weightShift = 0.012f;
            rig.ringScale = 1.25f;
            return Finish(f, 0.55f, new Vector3(0, 1.1f, 0), ShadeKnightScale);
        }
    }
}
