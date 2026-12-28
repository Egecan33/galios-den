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

        private static readonly Color HexViolet = Palette.Hex(0x66307A);
        private static readonly Color HexVioletDark = Palette.Hex(0x3A1C4A);
        private static readonly Color HexScarf = Palette.Hex(0xF1CE9D);
        private static readonly Color ColossusBone = Palette.Hex(0xE2CC9C);
        private static readonly Color ColossusBoneShade = Palette.Hex(0xAD8E68);
        private static readonly Color BossJoints = Palette.Hex(0x35283A);
        private static readonly Color ShadeArmour = Palette.Hex(0x282238);
        private static readonly Color Danger = Palette.Hex(0xBD3650);
        private static readonly Color BossGold = Palette.Hex(0xE2A03A);
        private static readonly Color BossIron = Palette.Hex(0x4A4456);

        /// <summary>
        /// A straight strip from <paramref name="a"/> to <paramref name="b"/> with its flat side turned to
        /// <paramref name="outward"/>: a fold in cloth, a strap, a crack, a seam.
        /// </summary>
        private static void Strip(EnemyKit k, Transform pivot, Vector3 a, Vector3 b, Vector3 outward, float width, float depth, Color color, float emission = 0f)
        {
            var along = b - a;
            var turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(outward, along).normalized, along.normalized);
            k.Box(pivot, (a + b) * 0.5f, new Vector3(width, along.magnitude, depth), color, turn.eulerAngles, emission);
        }

        /// <summary>A point on a round, slightly flattened body: <paramref name="degrees"/> counted from the front, positive to +X.</summary>
        private static Vector3 Around(float degrees, float radius, float y, float flatten = 0.92f)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * radius, y, -Mathf.Cos(a) * radius * flatten);
        }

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

        private static Mesh HexHemMesh => ShapeMeshes.Lathe("GD_HexHem", new[]
        {
            new Vector2(0.515f, 0f), new Vector2(0.52f, 0.055f), new Vector2(0.488f, 0.085f), new Vector2(0.4f, 0.086f),
        }, 10, true);

        private static Mesh HexMantleMesh => ShapeMeshes.Lathe("GD_HexMantle", new[]
        {
            new Vector2(0.3f, 0f), new Vector2(0.37f, 0.03f), new Vector2(0.33f, 0.16f), new Vector2(0.21f, 0.27f), new Vector2(0f, 0.3f),
        }, 10, true);

        private static Mesh HexMantleTrimMesh => ShapeMeshes.Lathe("GD_HexMantleTrim", new[]
        {
            new Vector2(0.36f, 0.005f), new Vector2(0.385f, 0.012f), new Vector2(0.378f, 0.048f), new Vector2(0.35f, 0.055f),
        }, 10, true);

        private static Mesh HexBrimMesh => ShapeMeshes.Lathe("GD_HexBrim", new[]
        {
            new Vector2(0.4f, -0.02f), new Vector2(0.445f, -0.012f), new Vector2(0.44f, 0.012f), new Vector2(0.26f, 0.05f), new Vector2(0f, 0.06f),
        }, 18, false);

        private static Mesh HexSleeveMesh => ShapeMeshes.Lathe("GD_HexSleeve", new[]
        {
            new Vector2(0.09f, 0f), new Vector2(0.135f, 0.01f), new Vector2(0.125f, 0.05f), new Vector2(0.075f, 0.24f), new Vector2(0f, 0.27f),
        }, 10, true);

        /// <summary>A bell sleeve with a gold edge and a dark mouth, the hand coming out of it.</summary>
        private static void Sleeve(EnemyKit k, Transform arm)
        {
            k.Custom(arm, HexSleeveMesh, new Vector3(0, -0.485f, 0), Vector3.one, HexViolet);
            k.Ring(arm, new Vector3(0, -0.462f, 0), new Vector3(0.24f, 0.2f, 0.24f), BossGold);
            k.Can(arm, new Vector3(0, -0.482f, 0), new Vector3(0.21f, 0.008f, 0.21f), Hex(0x24102E));
        }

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
            // Folds run down the corners of the cone, every other one in shade, and end in a gold hem.
            for (int i = 0; i < 10; i++)
            {
                float turn = 18f + i * 36f;
                var fold = i % 2 == 0 ? HexVioletDark : Hex(0x7C4092);
                Strip(k, body, Around(turn, 0.478f, 0.06f), Around(turn, 0.342f, 0.6f), Around(turn, 1f, 0f), 0.075f, 0.05f, fold);
                Strip(k, body, Around(turn, 0.342f, 0.6f), Around(turn, 0.24f, 0.98f), Around(turn, 1f, 0f), 0.05f, 0.045f, fold);
            }

            k.Custom(body, HexHemMesh, Vector3.zero, new Vector3(1f, 1f, 0.92f), BossGold);
            k.Can(body, new Vector3(0, 0.012f, 0), new Vector3(0.94f, 0.012f, 0.87f), Hex(0x24102E));
            // The hex signs: small violet lights sewn above the hem.
            for (int i = -1; i <= 1; i++)
            {
                k.Custom(body, ShapeMeshes.Gem, Around(i * 36f, 0.462f, 0.2f), new Vector3(0.075f, 0.11f, 0.035f), Hex(0xA56CF0), new Vector3(0, -i * 36f, 0), 0.6f);
            }

            // A short mantle over the shoulders, its edge trimmed in gold.
            k.Custom(body, HexMantleMesh, new Vector3(0, 0.98f, 0), new Vector3(1f, 1f, 0.84f), HexVioletDark);
            k.Custom(body, HexMantleTrimMesh, new Vector3(0, 0.98f, 0), new Vector3(1f, 1f, 0.84f), BossGold);
            // A belt of beads with one hex charm hanging from it.
            k.Ring(body, new Vector3(0, 0.76f, 0), new Vector3(0.6f, 0.3f, 0.555f), Hex(0x2C1638));
            k.Custom(body, ShapeMeshes.Gem, new Vector3(0.2f, 0.69f, -0.245f), new Vector3(0.09f, 0.13f, 0.06f), Hex(0x6FE0B4), new Vector3(180, 0, 0), 0.5f);
            // The long scarf: wrapped at the neck, both ends down the front of the robe, fringed.
            k.Ring(body, new Vector3(0, 1.24f, 0), new Vector3(0.4f, 0.5f, 0.38f), HexScarf);
            k.Ring(body, new Vector3(0, 1.2f, 0), new Vector3(0.45f, 0.36f, 0.42f), Hex(0xD0A46E));
            k.Box(body, new Vector3(-0.055f, 0.88f, -0.29f), new Vector3(0.11f, 0.68f, 0.03f), HexScarf, new Vector3(12, 0, 2));
            k.Box(body, new Vector3(0.068f, 0.93f, -0.275f), new Vector3(0.1f, 0.56f, 0.03f), Hex(0xDDB47E), new Vector3(12, 0, -3));
            for (int i = 0; i < 2; i++)
            {
                k.Box(body, new Vector3(-0.056f, 0.62f + i * 0.05f, -0.352f + i * 0.011f), new Vector3(0.112f, 0.018f, 0.02f), Danger, new Vector3(12, 0, 2));
                k.Box(body, new Vector3(0.078f, 0.72f + i * 0.05f, -0.328f + i * 0.011f), new Vector3(0.102f, 0.018f, 0.02f), Danger, new Vector3(12, 0, -3));
            }

            var head = Part(f, body, "Head", new Vector3(0, 1.44f, -0.02f));
            rig.head = head;
            k.Ball(head, Vector3.zero, new Vector3(0.36f, 0.38f, 0.34f), skin);
            k.Ball(head, new Vector3(0, -0.15f, -0.07f), new Vector3(0.17f, 0.13f, 0.16f), skin);
            // A long nose with a bend in it, sharp cheeks, brows that meet.
            k.Cone(head, new Vector3(0, -0.02f, -0.22f), new Vector3(0.085f, 0.2f, 0.09f), skinShade, new Vector3(-104, 0, 0));
            k.Ball(head, new Vector3(0, -0.055f, -0.3f), new Vector3(0.055f, 0.055f, 0.06f), skinShade);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(head, new Vector3(0.105f * s, -0.055f, -0.125f), new Vector3(0.09f, 0.06f, 0.07f), Hex(0xE2917C));
                k.Box(head, new Vector3(0.078f * s, 0.112f, -0.185f), new Vector3(0.115f, 0.03f, 0.04f), HexVioletDark, new Vector3(0, 0, 20f * s));
                // Grey locks either side of the face, tucked under the hat.
                k.Pill(head, new Vector3(0.175f * s, -0.03f, -0.04f), new Vector3(0.09f, 0.17f, 0.12f), Hex(0xCFC4D8), new Vector3(6, 0, 7f * s));
                k.Pill(head, new Vector3(0.165f * s, -0.08f, 0.05f), new Vector3(0.1f, 0.19f, 0.13f), Hex(0xA89AB8), new Vector3(-4, 0, 9f * s));
                // The back of the head: hair to the collar, so nothing bald shows under the hat from behind.
                k.Pill(head, new Vector3(0.09f * s, -0.07f, 0.12f), new Vector3(0.13f, 0.2f, 0.13f), Hex(0xA89AB8), new Vector3(-8, 0, 5f * s));
            }

            k.Pill(head, new Vector3(0, -0.09f, 0.145f), new Vector3(0.12f, 0.22f, 0.11f), Hex(0xBFB2CC), new Vector3(-9, 0, 0));
            CartoonEyes(f, head, new Vector3(0, 0.045f, -0.152f), 0.078f, 0.105f, Hex(0x7A3FC0), 0.4f);
            k.Box(head, new Vector3(0, -0.125f, -0.155f), new Vector3(0.1f, 0.02f, 0.02f), Hex(0x5A2438));

            // The hat: a wide brim with a dark underside, a gold band with a moon on it, the cone, and a tip that bends off on its own pivot.
            k.Custom(head, HexBrimMesh, new Vector3(0, 0.15f, 0), Vector3.one, HexViolet, new Vector3(-3, 0, 2));
            k.Can(head, new Vector3(0, 0.137f, 0), new Vector3(0.8f, 0.01f, 0.8f), Hex(0x24102E), new Vector3(-3, 0, 2));
            k.Can(head, new Vector3(0, 0.205f, 0), new Vector3(0.485f, 0.04f, 0.485f), BossGold);
            k.Arc(head, new Vector3(0.0f, 0.215f, -0.262f), new Vector2(0.05f, 0.055f), 60f, 300f, 7, new Vector2(0.028f, 0.03f), Hex(0xFFE3A0), default, 0.5f);
            var hatTurn = Quaternion.Euler(-6, 0, 4);
            k.Custom(head, HexHatMesh, new Vector3(0, 0.17f, 0), Vector3.one, HexViolet, hatTurn.eulerAngles);
            // Two creases where the felt has folded, and a patch.
            k.Ring(head, new Vector3(0, 0.17f, 0) + hatTurn * new Vector3(0, 0.34f, 0), new Vector3(0.325f, 0.16f, 0.325f), HexVioletDark, (hatTurn * Quaternion.Euler(9, 0, 7)).eulerAngles);
            k.Ring(head, new Vector3(0, 0.17f, 0) + hatTurn * new Vector3(0, 0.53f, 0), new Vector3(0.19f, 0.13f, 0.19f), HexVioletDark, (hatTurn * Quaternion.Euler(-8, 0, -9)).eulerAngles);
            k.Box(head, new Vector3(0.115f, 0.36f, -0.142f), new Vector3(0.09f, 0.09f, 0.03f), Hex(0x8E4FA0), new Vector3(20, -40, 12));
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
            Sleeve(k, staffArm);
            k.Ball(staffArm, new Vector3(0, -0.52f, 0), Vector3.one * 0.13f, hand);
            var staff = Pivot(f, staffArm, "Staff", new Vector3(0, -0.52f, -0.02f), new Vector3(0, 0, 20));
            // The staff stands on the floor; two oversized beads sit below the crescent.
            k.Can(staff, new Vector3(0, 0.3f, 0), new Vector3(0.055f, 0.94f, 0.055f), wood);
            k.Ball(staff, new Vector3(0, 0.6f, 0), Vector3.one * 0.21f, bead, emission: 0.35f);
            k.Ball(staff, new Vector3(0, 0.82f, 0), Vector3.one * 0.19f, bead, emission: 0.35f);
            foreach (float y in new[] { 0.48f, 0.712f, 0.935f, 1.16f }) k.Can(staff, new Vector3(0, y, 0), new Vector3(0.1f, 0.018f, 0.1f), gold);
            k.Can(staff, new Vector3(0, -0.6f, 0), new Vector3(0.075f, 0.045f, 0.075f), gold);
            k.Box(staff, new Vector3(0, 1.05f, 0), new Vector3(0.075f, 0.09f, 0.075f), Hex(0x4A3020), new Vector3(0, 45, 0));
            k.Arc(staff, new Vector3(0.03f, 1.38f, 0), new Vector2(0.15f, 0.17f), 62f, 308f, 13, new Vector2(0.062f, 0.075f), gold, default, 0.15f);
            k.Arc(staff, new Vector3(0.03f, 1.38f, 0), new Vector2(0.192f, 0.212f), 90f, 280f, 11, new Vector2(0.026f, 0.05f), Hex(0xA8662A));
            k.Ball(staff, new Vector3(0.05f, 1.38f, 0), Vector3.one * 0.14f, orb, emission: 1.2f);
            k.Ball(staff, new Vector3(0.035f, 1.405f, -0.045f), Vector3.one * 0.05f, Color.white, emission: 1.6f);
            Halo(f, staff, new Vector3(0.05f, 1.38f, -0.06f), 0.6f, new Color(0.75f, 0.5f, 1f, 0.36f), 0.25f, 0.8f);
            rig.castOrigin = Anchor(f, staff, "Orb", new Vector3(0.05f, 1.38f, 0));
            rig.weaponTip = rig.castOrigin;

            var hexArm = Arm(f, body, "HexArm", new Vector3(0.27f, 1.12f, 0), HexViolet, 0.13f, 0.24f, new Vector3(24, 0, 14));
            rig.offArm = hexArm;
            Sleeve(k, hexArm);
            k.Ball(hexArm, new Vector3(0, -0.52f, 0), Vector3.one * 0.13f, hand);
            for (int i = -1; i <= 1; i++) k.Pill(hexArm, new Vector3(0.035f * i, -0.585f, -0.02f), new Vector3(0.03f, 0.04f, 0.03f), hand, new Vector3(-18, 0, 16f * i));
            k.Ball(hexArm, new Vector3(0, -0.66f, -0.07f), Vector3.one * 0.1f, orb, emission: 1.5f);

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

            var crack = Hex(0x5E4238);
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(0.17f * side, 0.74f, 0));
                k.Pill(leg, new Vector3(0, -0.17f, 0), new Vector3(0.22f, 0.19f, 0.22f), ColossusBone);
                k.Ball(leg, new Vector3(0, -0.37f, 0), new Vector3(0.21f, 0.15f, 0.21f), ColossusBoneShade);
                k.Block(leg, new Vector3(0, -0.365f, -0.1f), new Vector3(0.15f, 0.13f, 0.06f), ColossusBone, bevel: 0.03f);
                k.Pill(leg, new Vector3(0, -0.53f, 0), new Vector3(0.21f, 0.17f, 0.21f), ColossusBone);
                k.Can(leg, new Vector3(0, -0.53f, 0), new Vector3(0.235f, 0.035f, 0.235f), BossIron);
                k.Ball(leg, new Vector3(0, -0.53f, -0.12f), Vector3.one * 0.04f, BossGold);
                k.Block(leg, new Vector3(0, -0.685f, -0.03f), new Vector3(0.25f, 0.11f, 0.28f), BossJoints, bevel: 0.03f);
                for (int t = -1; t <= 1; t++) k.Block(leg, new Vector3(0.08f * t, -0.7f, -0.2f), new Vector3(0.07f, 0.075f, 0.12f), ColossusBoneShade, bevel: 0.02f);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            // A pelvis with flared hips and rounded joints, on the root so the legs swing beneath it.
            k.Block(f.Root, new Vector3(0, 0.8f, 0), new Vector3(0.34f, 0.16f, 0.24f), ColossusBone, bevel: 0.035f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(f.Root, new Vector3(0.18f * s, 0.835f, 0), new Vector3(0.16f, 0.17f, 0.26f), ColossusBone, new Vector3(0, 0, 14f * s), bevel: 0.035f);
                k.Ball(f.Root, new Vector3(0.17f * s, 0.75f, 0), new Vector3(0.2f, 0.18f, 0.2f), ColossusBoneShade);
            }

            k.Custom(f.Root, ShapeMeshes.Wedge, new Vector3(0, 0.71f, -0.02f), new Vector3(0.14f, 0.12f, 0.16f), ColossusBoneShade, new Vector3(0, 0, 180));

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.86f, 0));
            rig.body = body;
            // A square spine up the back, one block per vertebra, each with a spur.
            for (int i = 0; i < 6; i++)
            {
                k.Block(body, new Vector3(0, 0.04f + i * 0.12f, 0.12f), new Vector3(0.15f, 0.09f, 0.14f), i % 2 == 0 ? ColossusBone : ColossusBoneShade, bevel: 0.022f);
                k.Cone(body, new Vector3(0, 0.05f + i * 0.12f, 0.2f), new Vector3(0.07f, 0.12f, 0.07f), ColossusBoneShade, new Vector3(68, 0, 0));
            }

            // Four wide rib bars, each its own piece and bent back at the ends, dark air between them.
            for (int i = 0; i < 4; i++)
            {
                float y = 0.17f + i * 0.13f;
                float half = (0.235f + i * 0.028f);
                // The two middle ribs are broken through: the soul-light shows in the gap.
                if (i == 1 || i == 2)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        k.Block(body, new Vector3((half * 0.405f + 0.052f) * s, y, -0.12f), new Vector3(half * 0.81f - 0.104f, 0.092f, 0.1f), ColossusBone, new Vector3(0, 0, (i == 1 ? 5f : -5f) * s), bevel: 0.024f);
                    }
                }
                else
                {
                    k.Block(body, new Vector3(0, y, -0.12f), new Vector3(half * 1.62f, 0.092f, 0.1f), ColossusBone, bevel: 0.024f);
                }

                for (int s = -1; s <= 1; s += 2)
                {
                    k.Block(body, new Vector3((half + 0.012f) * s, y + 0.006f, -0.055f), new Vector3(0.17f, 0.088f, 0.095f), ColossusBone, new Vector3(0, -48f * s, 4f * s), bevel: 0.024f);
                    k.Block(body, new Vector3((half + 0.03f) * s, y + 0.018f, 0.075f), new Vector3(0.09f, 0.08f, 0.19f), ColossusBoneShade, new Vector3(-6, -10f * s, 0), bevel: 0.022f);
                }
            }

            // The breast bone that ties them, with an iron clasp, and old cracks.
            k.Block(body, new Vector3(0, 0.555f, -0.175f), new Vector3(0.12f, 0.17f, 0.05f), ColossusBoneShade, bevel: 0.02f);
            k.Box(body, new Vector3(0, 0.585f, -0.205f), new Vector3(0.18f, 0.05f, 0.03f), BossIron);
            for (int s = -1; s <= 1; s += 2) k.Ball(body, new Vector3(0.065f * s, 0.585f, -0.222f), Vector3.one * 0.032f, BossGold);
            Strip(k, body, new Vector3(0.12f, 0.52f, -0.172f), new Vector3(0.17f, 0.6f, -0.172f), Vector3.back, 0.014f, 0.01f, crack);
            Strip(k, body, new Vector3(0.17f, 0.53f, -0.172f), new Vector3(0.145f, 0.565f, -0.172f), Vector3.back, 0.012f, 0.01f, crack);
            Strip(k, body, new Vector3(-0.15f, 0.27f, -0.172f), new Vector3(-0.11f, 0.335f, -0.172f), Vector3.back, 0.013f, 0.01f, crack);

            // Collar bones and a neck in two blocks.
            k.Block(body, new Vector3(0, 0.665f, 0.02f), new Vector3(0.5f, 0.11f, 0.26f), ColossusBoneShade, bevel: 0.03f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(body, new Vector3(0.23f * s, 0.69f, -0.07f), new Vector3(0.38f, 0.085f, 0.13f), ColossusBone, new Vector3(0, 12f * s, 7f * s), bevel: 0.026f);
            }

            k.Block(body, new Vector3(0, 0.75f, 0.02f), new Vector3(0.17f, 0.07f, 0.17f), ColossusBone, bevel: 0.02f);
            k.Block(body, new Vector3(0, 0.81f, 0.02f), new Vector3(0.14f, 0.07f, 0.14f), ColossusBoneShade, bevel: 0.02f);

            // The weak spot: a red soul-light caged behind the ribs.
            var soul = Part(f, body, "Soul", new Vector3(0, 0.365f, -0.06f));
            k.Ball(soul, Vector3.zero, Vector3.one * 0.2f, Danger, emission: 0.9f);
            k.Ball(soul, new Vector3(0, 0.01f, -0.05f), Vector3.one * 0.125f, Hex(0xFF9A7A), emission: 1.1f);
            f.Life.Pulse(soul, 0.15f, 0.9f);
            rig.weakSpot = soul;

            var head = Part(f, body, "Head", new Vector3(0, 0.82f, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.22f, 0.01f), new Vector3(0.52f, 0.48f, 0.48f), ColossusBone);
            // Cheeks, upper jaw with teeth, and a heavy lower jaw hanging a little open.
            k.Block(head, new Vector3(0, 0.05f, -0.09f), new Vector3(0.3f, 0.12f, 0.24f), ColossusBone, bevel: 0.03f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(head, new Vector3(0.17f * s, 0.095f, -0.13f), new Vector3(0.12f, 0.07f, 0.16f), ColossusBone, new Vector3(0, -24f * s, -8f * s), bevel: 0.025f);
                k.Block(head, new Vector3(0.16f * s, -0.03f, -0.03f), new Vector3(0.06f, 0.16f, 0.12f), ColossusBoneShade, new Vector3(10, 0, 4f * s), bevel: 0.02f);
            }

            k.Box(head, new Vector3(0, -0.025f, -0.1f), new Vector3(0.24f, 0.06f, 0.2f), Hex(0x1E1218));
            for (int i = 0; i < 5; i++)
            {
                float x = -0.1f + i * 0.05f;
                k.Block(head, new Vector3(x, -0.012f, -0.2f), new Vector3(0.04f, 0.055f, 0.035f), Hex(0xF3E7C8), bevel: 0.01f);
                if (i != 3) k.Block(head, new Vector3(x, -0.062f, -0.196f), new Vector3(0.038f, 0.04f, 0.032f), Hex(0xDCC79A), bevel: 0.01f);
            }

            k.Block(head, new Vector3(0, -0.105f, -0.09f), new Vector3(0.29f, 0.08f, 0.24f), ColossusBoneShade, bevel: 0.03f);
            k.Custom(head, ShapeMeshes.Wedge, new Vector3(0, 0.125f, -0.224f), new Vector3(0.08f, 0.075f, 0.03f), Hex(0x1E1218));
            // Deep sockets under a brow, each with a red coal of light set back inside it.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(head, new Vector3(0.115f * s, 0.215f, -0.175f), new Vector3(0.175f, 0.17f, 0.12f), Hex(0x1E1218));
                k.Block(head, new Vector3(0.118f * s, 0.305f, -0.19f), new Vector3(0.2f, 0.055f, 0.1f), ColossusBone, new Vector3(14, -18f * s, 13f * s), bevel: 0.02f);
            }

            GlowEyes(f, head, new Vector3(0, 0.21f, -0.228f), 0.112f, new Vector3(0.085f, 0.085f, 0.03f), eye, 1.1f);
            // The split in the crown of the skull and the iron staple that holds it.
            Strip(k, head, new Vector3(0.05f, 0.35f, -0.205f), new Vector3(0.09f, 0.43f, -0.12f), new Vector3(0.2f, 0.6f, -1f), 0.02f, 0.03f, crack);
            Strip(k, head, new Vector3(0.09f, 0.43f, -0.12f), new Vector3(0.06f, 0.462f, -0.03f), new Vector3(0.2f, 1f, -0.4f), 0.018f, 0.03f, crack);
            k.Box(head, new Vector3(0.09f, 0.425f, -0.135f), new Vector3(0.12f, 0.035f, 0.04f), BossIron, new Vector3(-48, 0, -14));

            // Heavy block arms hanging clear of the ribs.
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Part(f, body, side < 0 ? "RightArm" : "LeftArm", new Vector3(0.5f * side, 0.62f, 0));
                k.Block(arm, new Vector3(0.01f * side, 0.02f, 0), new Vector3(0.28f, 0.2f, 0.3f), ColossusBoneShade, new Vector3(0, 0, -10f * side), bevel: 0.05f);
                k.Block(arm, new Vector3(0.015f * side, 0.1f, 0), new Vector3(0.22f, 0.07f, 0.24f), BossIron, new Vector3(0, 0, -10f * side), bevel: 0.022f);
                k.Cone(arm, new Vector3(0.03f * side, 0.2f, 0), new Vector3(0.1f, 0.18f, 0.1f), ColossusBone, new Vector3(0, 0, -14f * side));
                k.Block(arm, new Vector3(0, -0.2f, 0), new Vector3(0.18f, 0.32f, 0.2f), ColossusBone, bevel: 0.04f);
                k.Ball(arm, new Vector3(0, -0.39f, 0), Vector3.one * 0.18f, BossJoints);
                k.Block(arm, new Vector3(0, -0.6f, 0), new Vector3(0.27f, 0.38f, 0.29f), ColossusBone, bevel: 0.05f);
                // An iron cuff with bolts, a crack above it, and a fist of four knuckles.
                k.Block(arm, new Vector3(0, -0.7f, 0), new Vector3(0.295f, 0.08f, 0.315f), BossIron, bevel: 0.018f);
                for (int i = -1; i <= 1; i += 2) k.Ball(arm, new Vector3(0.08f * i, -0.7f, -0.16f), Vector3.one * 0.045f, BossGold);
                Strip(k, arm, new Vector3(-0.05f, -0.46f, -0.147f), new Vector3(0.01f, -0.55f, -0.147f), Vector3.back, 0.014f, 0.01f, crack);
                Strip(k, arm, new Vector3(0.01f, -0.55f, -0.147f), new Vector3(-0.02f, -0.61f, -0.147f), Vector3.back, 0.012f, 0.01f, crack);
                k.Block(arm, new Vector3(0, -0.85f, 0), new Vector3(0.23f, 0.13f, 0.25f), BossJoints, bevel: 0.03f);
                for (int i = 0; i < 4; i++) k.Block(arm, new Vector3(-0.0825f + i * 0.055f, -0.875f, -0.13f), new Vector3(0.05f, 0.1f, 0.07f), ColossusBoneShade, bevel: 0.016f);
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

        /// <summary>A black glove under a flared steel-edged cuff.</summary>
        private static void Gauntlet(EnemyKit k, Transform arm, Color plate, Color edge, Color glove)
        {
            k.Block(arm, new Vector3(0, -0.3f, 0), new Vector3(0.18f, 0.16f, 0.19f), plate, bevel: 0.03f);
            k.Box(arm, new Vector3(0, -0.225f, 0), new Vector3(0.195f, 0.026f, 0.205f), edge);
            k.Ball(arm, new Vector3(0, -0.42f, 0), Vector3.one * 0.16f, glove);
        }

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
            var steel = Hex(0x8E88AC);
            // Greaves over the legs: steel edge on black.
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = s < 0 ? rig.leftLeg : rig.rightLeg;
                k.Block(leg, new Vector3(0, -0.3f, -0.02f), new Vector3(0.21f, 0.26f, 0.23f), plate, bevel: 0.035f);
                k.Block(leg, new Vector3(0, -0.17f, -0.07f), new Vector3(0.17f, 0.11f, 0.15f), steel, new Vector3(-12, 0, 0), bevel: 0.03f);
                k.Box(leg, new Vector3(0, -0.425f, -0.02f), new Vector3(0.225f, 0.03f, 0.245f), steel);
            }

            // A breastplate that comes to a ridge, trimmed in steel, the court's crescent on it.
            k.Block(body, new Vector3(0, 0.32f, 0.01f), new Vector3(0.52f, 0.5f, 0.36f), ShadeArmour, bevel: 0.05f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(body, new Vector3(0.125f * s, 0.38f, -0.175f), new Vector3(0.26f, 0.32f, 0.07f), plate, new Vector3(-4, -16f * s, 0), bevel: 0.02f);
                Strip(k, body, new Vector3(0.235f * s, 0.55f, -0.168f), new Vector3(0.02f * s, 0.2f, -0.228f), Vector3.back, 0.026f, 0.02f, steel);
            }

            k.Arc(body, new Vector3(0.012f, 0.42f, -0.232f), new Vector2(0.06f, 0.065f), 55f, 305f, 9, new Vector2(0.026f, 0.02f), gold, default, 0.35f);
            k.Box(body, new Vector3(0, 0.05f, 0), new Vector3(0.57f, 0.085f, 0.41f), dark);
            k.Box(body, new Vector3(0, 0.05f, -0.215f), new Vector3(0.12f, 0.09f, 0.03f), gold, emission: 0.15f);
            // Tassets: four plates in steel edging, a crimson cloth between them.
            k.Box(body, new Vector3(0, -0.07f, 0), new Vector3(0.44f, 0.16f, 0.32f), Hex(0x221C2E));
            k.Box(body, new Vector3(0, -0.12f, -0.2f), new Vector3(0.12f, 0.28f, 0.02f), Hex(0x8E2340), new Vector3(3, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(body, new Vector3(0.165f * s, -0.075f, -0.185f), new Vector3(0.19f, 0.2f, 0.05f), plate, new Vector3(8, 0, 6f * s), bevel: 0.018f);
                k.Box(body, new Vector3(0.175f * s, -0.168f, -0.2f), new Vector3(0.195f, 0.026f, 0.055f), steel, new Vector3(8, 0, 6f * s));
                k.Block(body, new Vector3(0.275f * s, -0.075f, 0), new Vector3(0.05f, 0.2f, 0.28f), plate, new Vector3(0, 0, 10f * s), bevel: 0.018f);
            }

            // Shoulders in two plates, the upper one swept up to a point.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(body, new Vector3(0.345f * s, 0.47f, 0), new Vector3(0.2f, 0.13f, 0.34f), ShadeArmour, new Vector3(0, 0, -12f * s), bevel: 0.03f);
                k.Block(body, new Vector3(0.33f * s, 0.57f, 0), new Vector3(0.25f, 0.14f, 0.38f), plate, new Vector3(0, 0, 10f * s), bevel: 0.04f);
                k.Box(body, new Vector3(0.338f * s, 0.506f, 0), new Vector3(0.262f, 0.028f, 0.392f), steel, new Vector3(0, 0, 10f * s));
                k.Cone(body, new Vector3(0.43f * s, 0.68f, 0), new Vector3(0.12f, 0.18f, 0.14f), steel, new Vector3(0, 0, -34f * s));
            }

            // A torn crimson cloak from the shoulders: the outline that lifts him off a dark hall.
            var cloak = Hang(f, body, "Cloak", new Vector3(0, 0.6f, 0.225f), 3f, 0.5f, 0.6f, new Vector3(-9, 0, 0));
            for (int i = -2; i <= 2; i++)
            {
                float length = 0.92f - 0.05f * Mathf.Abs(i) - (i == -1 ? 0.1f : 0f) - (i == 2 ? 0.08f : 0f);
                k.Box(cloak, new Vector3(0.165f * i, -length * 0.5f, 0.02f * (i % 2 == 0 ? 1 : 0)), new Vector3(0.19f, length, 0.045f), i % 2 == 0 ? Hex(0x9C2745) : Hex(0x74192F), new Vector3(0, 0, 2.6f * i));
                k.Custom(cloak, ShapeMeshes.Wedge, new Vector3(0.165f * i + 0.045f * i * length * 0.5f, -length - 0.045f, 0.02f * (i % 2 == 0 ? 1 : 0)), new Vector3(0.17f, 0.11f, 0.04f), i % 2 == 0 ? Hex(0x9C2745) : Hex(0x74192F), new Vector3(0, 0, 180f + 2.6f * i));
            }

            k.Box(cloak, new Vector3(0, 0.0f, -0.005f), new Vector3(0.74f, 0.07f, 0.09f), Hex(0x5A1226));

            // A round dark helm: a brow, a steel ridge over the crown, a slot with the amber eyes in it, breath holes.
            var head = Part(f, body, "Head", new Vector3(0, 0.8f, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.1f, 0), new Vector3(0.5f, 0.5f, 0.5f), helm);
            k.Ring(head, new Vector3(0, -0.1f, 0), new Vector3(0.46f, 0.26f, 0.46f), plate);
            k.Ring(head, new Vector3(0, -0.075f, 0), new Vector3(0.44f, 0.1f, 0.44f), steel);
            k.Arc(head, new Vector3(0, 0.1f, 0), new Vector2(0.255f, 0.255f), 10f, 172f, 13, new Vector2(0.03f, 0.06f), steel, new Vector3(0, 90, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(head, new Vector3(0.105f * s, 0.168f, -0.225f), new Vector3(0.21f, 0.045f, 0.08f), steel, new Vector3(18, -24f * s, 12f * s), bevel: 0.014f);
                k.Block(head, new Vector3(0.105f * s, 0.005f, -0.215f), new Vector3(0.2f, 0.12f, 0.06f), plate, new Vector3(-14, -26f * s, -6f * s), bevel: 0.02f);
                for (int i = 0; i < 2; i++) k.Box(head, new Vector3((0.07f + i * 0.055f) * s, 0.0f, -0.258f + i * 0.026f), new Vector3(0.016f, 0.06f, 0.02f), dark, new Vector3(-14, -26f * s, 0));
            }

            k.Ball(head, new Vector3(0, 0.1f, -0.15f), new Vector3(0.36f, 0.1f, 0.2f), Hex(0x08060C));
            GlowEyes(f, head, new Vector3(0, 0.098f, -0.245f), 0.1f, new Vector3(0.125f, 0.055f, 0.03f), amber, 1.1f, new Vector3(0, 0, -14));
            // The danger plume: upright, then a short bend back.
            var plume = Part(f, head, "Plume", new Vector3(0, 0.35f, 0.02f));
            k.Box(plume, new Vector3(0, -0.01f, 0), new Vector3(0.07f, 0.05f, 0.12f), gold, emission: 0.2f);
            k.Pill(plume, new Vector3(0, 0.1f, 0), new Vector3(0.1f, 0.11f, 0.15f), Danger);
            k.Pill(plume, new Vector3(0, 0.21f, 0.06f), new Vector3(0.1f, 0.11f, 0.15f), Danger, new Vector3(48, 0, 0));
            k.Pill(plume, new Vector3(0, 0.2f, 0.2f), new Vector3(0.09f, 0.11f, 0.13f), Hex(0x9C2745), new Vector3(100, 0, 0));
            k.Pill(plume, new Vector3(0, 0.12f, 0.3f), new Vector3(0.07f, 0.09f, 0.1f), Hex(0x74192F), new Vector3(150, 0, 0));
            rig.wobblers.Add(plume);

            // The sword hand rests at the belt, the blade held level across the front.
            var swordArm = Arm(f, body, "SwordArm", new Vector3(0.34f, 0.48f, 0), ShadeArmour, 0.15f, 0.2f);
            rig.weaponArm = swordArm;
            Gauntlet(k, swordArm, plate, steel, dark);
            var sword = Pivot(f, swordArm, "Sword", new Vector3(0, -0.44f, -0.02f));
            k.Can(sword, new Vector3(0.07f, 0, 0), new Vector3(0.045f, 0.08f, 0.045f), Hex(0x3A2A22), new Vector3(0, 0, 90));
            k.Ball(sword, new Vector3(0.16f, 0, 0), Vector3.one * 0.07f, gold, emission: 0.2f);
            k.Box(sword, new Vector3(-0.03f, 0, 0), new Vector3(0.05f, 0.05f, 0.24f), gold, emission: 0.2f);
            k.Box(sword, new Vector3(-0.38f, 0, 0), new Vector3(0.64f, 0.1f, 0.028f), blade, emission: 0.25f);
            k.Box(sword, new Vector3(-0.36f, 0, 0), new Vector3(0.6f, 0.032f, 0.036f), Hex(0x5E1428), emission: 0.1f);
            k.Box(sword, new Vector3(-0.38f, 0.048f, 0), new Vector3(0.64f, 0.014f, 0.02f), Hex(0xFFB0A8), emission: 0.5f);
            k.Custom(sword, ShapeMeshes.Wedge, new Vector3(-0.765f, 0, 0), new Vector3(0.1f, 0.13f, 0.028f), blade, new Vector3(0, 0, 90), 0.25f);
            rig.weaponTip = Anchor(f, sword, "Tip", new Vector3(-0.78f, 0, 0));
            rig.weaponRest = new Vector3(38, 0, 0);

            var offArm = Arm(f, body, "OffArm", new Vector3(-0.34f, 0.48f, 0), ShadeArmour, 0.15f, 0.2f, new Vector3(6, 0, 0));
            rig.offArm = offArm;
            Gauntlet(k, offArm, plate, steel, dark);

            rig.weightShift = 0.012f;
            rig.ringScale = 1.25f;
            return Finish(f, 0.55f, new Vector3(0, 1.1f, 0), ShadeKnightScale);
        }
    }
}
